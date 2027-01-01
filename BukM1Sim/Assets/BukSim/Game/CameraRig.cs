using BukSim.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BukSim.Game
{
    public enum View { Cabin, Board, Outside, Missile, Demo }

    /// <summary>Головна камера (кабіна, ззовні, за ракетою) і телекамера, що знімає на третій екран.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Main { get; private set; }
        public Camera Sight { get; private set; }
        public RenderTexture SightRt { get; private set; }
        public View View = View.Cabin;
        public float SightAz, SightEl = 4, Shake;
        public bool InCabin => View == View.Cabin || View == View.Board;

        private GameWorld world;
        private AirView air;
        private float yaw, pitch, fov = 64, orbitYaw = 215, orbitPitch = 9, orbitDist = 17, demoTime, sightTick;
        private Missile follow;
        private Vector3 lastMissile, lastDir = Vector3.forward, chase;
        private float afterMissile;

        private void Awake()
        {
            var go = new GameObject("Камера"); go.transform.SetParent(transform, false); go.tag = "MainCamera";
            Main = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            UniversalAdditionalCameraData d = Main.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High;
            Main.allowHDR = true;

            SightRt = new RenderTexture(512, 512, 24, RenderTextureFormat.DefaultHDR) { name = "Телекамера" };
            var s = new GameObject("Телекамера"); s.transform.SetParent(transform, false);
            Sight = s.AddComponent<Camera>(); Sight.targetTexture = SightRt; Sight.enabled = false;
            Sight.nearClipPlane = 1; Sight.farClipPlane = 70000; Sight.cullingMask = ~(1 << Lib.CabinLayer);
            UniversalAdditionalCameraData e = Sight.GetUniversalAdditionalCameraData(); e.renderPostProcessing = false; e.renderShadows = false;
        }

        private void OnDestroy() { if (SightRt != null) SightRt.Release(); }

        public void Init(GameWorld w, AirView a) { world = w; air = a; follow = null; yaw = pitch = 0; fov = 64; demoTime = 0; }

        public void Watch(Missile m) { follow = m; afterMissile = 0; chase = Vector3.zero; }
        public Missile Followed => follow;

        private void Lens(bool cabin)
        {
            Main.nearClipPlane = cabin ? 0.03f : 0.3f; Main.farClipPlane = cabin ? 12 : 75000;
            Main.cullingMask = cabin ? 1 << Lib.CabinLayer : ~(1 << Lib.CabinLayer);
            Main.clearFlags = cabin ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            Main.backgroundColor = Color.black;
        }

        /// <summary>Звідки дивиться гравець у просторі кабіни (для кліків).</summary>
        public Ray CabinRay(Vector3 mouse)
        {
            Ray r = Main.ScreenPointToRay(mouse);
            return new Ray(r.origin - CabinView.Place, r.direction);
        }

        public void Tick(float dt, bool input, float zoomSight, float sensitivity)
        {
            if (world == null) return;
            Shake = Mathf.MoveTowards(Shake, 0, dt * 1.1f);
            bool drag = input && Input.GetMouseButton(1);
            float mx = drag ? Input.GetAxis("Mouse X") * sensitivity : 0, my = drag ? Input.GetAxis("Mouse Y") * sensitivity : 0, wheel = input ? Input.mouseScrollDelta.y : 0;
            Transform t = Main.transform;
            Lens(InCabin);

            switch (View)
            {
                case View.Cabin:
                    yaw = Mathf.Clamp(yaw + mx * 2.2f, -95, 95); pitch = Mathf.Clamp(pitch - my * 2.2f, -45, 50);
                    fov = Mathf.Clamp(fov - wheel * 4, 24, 70);
                    Main.fieldOfView = Mathf.Lerp(Main.fieldOfView, fov, dt * 12);
                    Pose(Vector3.zero, Quaternion.Euler(11f + pitch, yaw, 0), dt);
                    break;
                case View.Board:
                    Vector3 c = CabinModel.Panel(0).At(ConsoleLayout.Find("board").X, ConsoleLayout.Find("board").Y).V();
                    Main.fieldOfView = Mathf.Lerp(Main.fieldOfView, 54, dt * 12);
                    Pose(c + Vector3.up * 0.025f + CabinModel.Panel(0).Normal.V() * 0.5f, Quaternion.LookRotation(-CabinModel.Panel(0).Normal.V(), Vector3.up), dt);
                    break;
                case View.Outside:
                    orbitYaw += mx * 3; orbitPitch = Mathf.Clamp(orbitPitch - my * 2, -3, 80); orbitDist = Mathf.Clamp(orbitDist * (1 - wheel * 0.1f), 7, 260);
                    Main.fieldOfView = 50;
                    Orbit(t, world.Player.Pos.V() + Vector3.up * 2.4f, orbitYaw, orbitPitch, orbitDist);
                    break;
                case View.Missile: Chase(t, dt); break;
                default:
                    demoTime += dt; Main.fieldOfView = 42;
                    Orbit(t, world.Player.Pos.V() + Vector3.up * 2.6f, 205 + demoTime * 2.4f, 5 + Mathf.Sin(demoTime * 0.07f) * 3, 15 + Mathf.Sin(demoTime * 0.05f) * 3);
                    break;
            }
            if (!InCabin && Shake > 0) t.position += Random.insideUnitSphere * (Shake * Shake * 0.12f);
            AimSight(dt, zoomSight);
        }

        private void Pose(Vector3 local, Quaternion look, float dt)
        {
            Transform t = Main.transform; float k = 1 - Mathf.Exp(-dt * 14);
            Vector3 want = CabinView.Place + local; if ((t.position - want).sqrMagnitude > 9) { t.position = want; t.rotation = look; }
            Vector3 idle = new Vector3(Mathf.PerlinNoise(Time.time * 0.5f, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 0.6f) - 0.5f, 0) * 0.004f;
            t.position = Vector3.Lerp(t.position, want + idle, k) + Random.insideUnitSphere * (Shake * Shake * 0.008f);
            t.rotation = Quaternion.Slerp(t.rotation, look, k);
        }

        private void Orbit(Transform t, Vector3 center, float y, float p, float dist)
        {
            Vector3 pos = center + Quaternion.Euler(p, y, 0) * Vector3.back * dist;
            pos.y = Mathf.Max(pos.y, (float)world.Terrain.Height(pos.x, pos.z) + 0.8f);
            t.position = pos; t.rotation = Quaternion.LookRotation(center - pos);
        }

        private void Chase(Transform t, float dt)
        {
            Transform m = air.Of(follow);
            if (m == null && follow == null)
            {
                foreach (Missile q in world.Missiles) if (q.Owner == world.Player) { Watch(q); break; }
                m = air.Of(follow);
            }
            Main.fieldOfView = 55;
            if (m != null)
            {
                lastMissile = m.position; lastDir = m.forward; afterMissile = 0;
                if (chase == Vector3.zero) chase = lastDir;
                chase = Vector3.Slerp(chase, lastDir, dt * 2.5f).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, chase).normalized;
                t.position = lastMissile - chase * 13 + Vector3.up * 2.6f + right * 3.2f;
                t.rotation = Quaternion.LookRotation(lastMissile + lastDir * 30 - t.position);
                return;
            }
            if (follow == null) { View = View.Outside; return; }
            // ракети вже нема: ще трохи дивимось на місце зустрічі
            afterMissile += dt;
            t.position += lastDir * (26 * dt * Mathf.Exp(-afterMissile));
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(lastMissile + lastDir * 20 - t.position), dt * 2);
            if (afterMissile < 5) return;
            follow = null; View = View.Outside;
        }

        /// <summary>Телекамера дивиться на вибрану ціль, інакше вперед по башті.</summary>
        private void AimSight(float dt, float zoom)
        {
            PlayerStation p = world.Player; AirTarget q = p.Locked ?? p.Selected;
            Vector3 eye = p.Pos.V() + Vector3.up * 3.1f;
            float az = (float)p.TurretAz, el = 4;
            if (q != null) { Vec3 d = (air.PosOf(q) - eye).ToCore(); az = (float)d.Azimuth; el = (float)d.Elevation; }
            float k = 1 - Mathf.Exp(-dt * (q != null && Mathf.Abs(Mathf.DeltaAngle(az, SightAz)) < 1.5f ? 30 : 3.5f));
            SightAz = Mathf.Repeat(Mathf.LerpAngle(SightAz, az, k), 360); SightEl = Mathf.Lerp(SightEl, el, k);
            Quaternion look = Quaternion.Euler(-SightEl, SightAz, 0);
            Sight.transform.SetPositionAndRotation(eye + look * Vector3.forward * 4, look);
            // кадр сам підлаштовується під розмір і відстань цілі, кнопки БЛИЖЧЕ/ДАЛІ множать
            float want = q != null ? Mathf.Rad2Deg * (float)q.Type.Length * 2.3f / Mathf.Max((float)p.RangeTo(q), 200) : 24;
            Sight.fieldOfView = Mathf.Lerp(Sight.fieldOfView, Mathf.Clamp(want / zoom, 0.012f, 46), 1 - Mathf.Exp(-dt * 4));
            // третій екран оновлюється 30 разів на секунду і лише коли його видно
            sightTick -= dt;
            bool on = InCabin && p.ScreensOn && sightTick <= 0;
            if (on) sightTick = 1 / 30f;
            Sight.enabled = on;
        }
    }
}
