using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Дим, вогонь, іскри, вибухи. Чотири спільні системи частинок на всю гру.</summary>
    public sealed class Effects : MonoBehaviour
    {
        private ParticleSystem trail, smoke, fire, sparks;
        private sealed class Plume { public Vector3 Pos; public float Rate, Size, Left, Next; public bool Steam, Burning; }
        private readonly List<Plume> plumes = new List<Plume>();

        private void Awake()
        {
            Material soft = Lib.NewMaterial("Smoke"); soft.SetTexture("_MainTex", Lib.Get<Texture2D>("Textures/puffs"));
            Material glow = Lib.NewMaterial("Glow"); glow.SetTexture("_MainTex", Lib.Get<Texture2D>("Textures/glow")); glow.SetColor("_Tint", new Color(7, 7, 7));
            trail = Make("Слід", soft, 9000, true, 1.1f, 4.6f);
            smoke = Make("Дим", soft, 2500, true, 0.5f, 2.3f);
            fire = Make("Вогонь", glow, 2500, false, 1, 0.25f);
            sparks = Make("Іскри", glow, 1200, false, 1, 0.2f);
            ParticleSystem.MainModule m = sparks.main; m.gravityModifier = 1;
            var r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1;
        }

        private ParticleSystem Make(string title, Material mat, int max, bool puffs, float from, float to)
        {
            var go = new GameObject(title); go.transform.SetParent(transform, false); go.SetActive(false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = ps.main;
            m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0;
            ParticleSystem.EmissionModule e = ps.emission; e.enabled = false;
            ParticleSystem.ShapeModule s = ps.shape; s.enabled = false;
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime; z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(Mathf.Max(from, to), new AnimationCurve(new Keyframe(0, from / Mathf.Max(from, to), 0, puffs ? 3.4f : 0), new Keyframe(1, to / Mathf.Max(from, to), puffs ? 0.3f : -1, 0)));
            ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                puffs ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.04f), new GradientAlphaKey(0.55f, 0.35f), new GradientAlphaKey(0, 1) }
                      : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.7f, 0.3f), new GradientAlphaKey(0, 1) });
            c.color = g;
            if (puffs)
            {
                ParticleSystem.TextureSheetAnimationModule t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
                t.startFrame = new ParticleSystem.MinMaxCurve(0, 0.999f); t.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                ParticleSystem.LimitVelocityOverLifetimeModule l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 1.5f; l.dampen = 0.08f;
                ParticleSystem.NoiseModule n = ps.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.05f; n.scrollSpeed = 0.1f; n.quality = ParticleSystemNoiseQuality.Medium;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 6; r.sortMode = puffs ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            go.SetActive(true); ps.Play();
            return ps;
        }

        private static void Put(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color color)
        {
            var p = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = color, rotation = Random.Range(0f, 360f), applyShapeToPosition = false };
            ps.Emit(p, 1);
        }

        public void Clear() { trail.Clear(); smoke.Clear(); fire.Clear(); sparks.Clear(); plumes.Clear(); }

        /// <summary>Димний слід ракети на відрізку польоту за кадр.</summary>
        public void RocketTrail(Vector3 from, Vector3 to, Vector3 dir, float speed, bool burning, ref float carry)
        {
            float dist = Vector3.Distance(from, to), step = burning ? Mathf.Lerp(0.9f, 4.4f, speed / 850) : 30;
            carry += dist;
            while (carry > step)
            {
                carry -= step;
                Vector3 p = Vector3.Lerp(to, from, dist > 0 ? carry / dist : 0) - dir * 2.9f;
                Put(trail, p + Random.insideUnitSphere * 0.25f, -dir * 6 + Random.insideUnitSphere * 1.2f, burning ? Random.Range(1.7f, 2.6f) : 0.9f, burning ? Random.Range(15f, 24f) : 5, new Color(0.92f, 0.9f, 0.87f, burning ? 0.5f : 0.14f));
            }
        }

        /// <summary>Полум'я двигуна. Це частина ракети, а не частинка: інакше на такій швидкості воно відстає або випереджає.</summary>
        public static Transform MakeFlame(Transform missile)
        {
            if (flameMat == null) { flameMat = Lib.NewMaterial("Glow"); flameMat.SetTexture("_MainTex", Lib.Get<Texture2D>("Textures/glow")); flameMat.SetColor("_Tint", new Color(16, 8.5f, 3.6f)); }
            Mesh m = MeshFactory.Get("flame", () =>
            {
                var k = new MeshKit().Use(Mat.Lamp);
                for (int i = 0; i < 3; i++) { k.Push(Xf.RotZ(i * 60)); k.Quad(new Vec3(-0.5, 0, 0.9), new Vec3(0.5, 0, 0.9), new Vec3(0.5, 0, -3.6), new Vec3(-0.5, 0, -3.6), Vec3.Up); k.Pop(); }
                k.Quad(new Vec3(-0.75, -0.75, -0.1), new Vec3(0.75, -0.75, -0.1), new Vec3(0.75, 0.75, -0.1), new Vec3(-0.75, 0.75, -0.1), new Vec3(0, 0, -1));
                return k.M;
            }, out Mat[] _);
            if (m.colors.Length == 0) { var white = new Color[m.vertexCount]; for (int i = 0; i < white.Length; i++) white[i] = Color.white; m.colors = white; }
            var go = new GameObject("Факел"); go.transform.SetParent(missile, false); go.transform.localPosition = new Vector3(0, 0, -2.75f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = flameMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        private static Material flameMat;

        /// <summary>Пуск: газ б'є назад і стелиться по землі.</summary>
        public void LaunchBlast(Vector3 pos, Vector3 dir, float groundY)
        {
            for (int i = 0; i < 46; i++)
            {
                Vector3 v = -dir * Random.Range(8f, 42f) + Random.insideUnitSphere * 9; if (v.y < 0) { v.x *= 1.5f; v.z *= 1.5f; v.y *= 0.25f; }
                Vector3 p = pos - dir * Random.Range(2f, 6f) + Random.insideUnitSphere; p.y = Mathf.Max(p.y, groundY + 0.6f);
                Put(smoke, p, v, Random.Range(2.2f, 5f), Random.Range(4f, 9f), new Color(0.84f, 0.79f, 0.7f, Random.Range(0.55f, 0.9f)));
            }
            for (int i = 0; i < 22; i++)
            {
                Vector2 c = Random.insideUnitCircle.normalized * Random.Range(1f, 4f);
                Put(smoke, new Vector3(pos.x + c.x, groundY + 0.5f, pos.z + c.y), new Vector3(c.x, 0.1f, c.y) * Random.Range(3f, 7f), Random.Range(2f, 4f), Random.Range(5f, 10f), new Color(0.55f, 0.46f, 0.35f, 0.5f));
            }
            for (int i = 0; i < 60; i++) Put(sparks, pos - dir * 3, -dir * Random.Range(15f, 60f) + Random.insideUnitSphere * 12, Random.Range(0.06f, 0.16f), Random.Range(0.3f, 1.1f), new Color(1, 0.7f, 0.35f, 1));
            for (int i = 0; i < 8; i++) Put(fire, pos - dir * (2.5f + i * 0.5f), -dir * 14, Random.Range(3f, 6f), Random.Range(0.1f, 0.22f), new Color(1, 0.66f, 0.3f, 0.9f));
            SkyController.I.Flash(0, pos - dir * 3 + Vector3.up, new Color(1, 0.66f, 0.36f) * 220, 130, 0.9f);
        }

        /// <summary>Вибух у повітрі або на землі. size близько 1 для малого дрона.</summary>
        public void Explosion(Vector3 pos, float size, Vector3 drift, bool ground)
        {
            for (int i = 0; i < 10; i++) Put(fire, pos + Random.insideUnitSphere * 2 * size, drift * 0.3f + Random.insideUnitSphere * 14 * size, Random.Range(6f, 13f) * size, Random.Range(0.12f, 0.5f), new Color(1, Random.Range(0.45f, 0.7f), 0.24f, 1));
            Put(fire, pos, Vector3.zero, 48 * size, 0.14f, new Color(1, 0.86f, 0.66f, 1));
            for (int i = 0; i < 30; i++)
            {
                Vector3 v = Random.insideUnitSphere * (ground ? 16 : 11) * size + drift * 0.25f; if (ground) v.y = Mathf.Abs(v.y) * 1.8f;
                float d = Random.Range(0.1f, 0.34f);
                Put(smoke, pos + Random.insideUnitSphere * 2 * size, v, Random.Range(5f, 10f) * size, Random.Range(5f, 13f), new Color(d, d * 0.95f, d * 0.9f, Random.Range(0.5f, 0.85f)));
            }
            for (int i = 0; i < 70; i++) { Vector3 v = Random.insideUnitSphere * 75 * size + drift * 0.5f; if (ground) v.y = Mathf.Abs(v.y); Put(sparks, pos, v, Random.Range(0.2f, 0.55f) * size, Random.Range(0.6f, 2.4f), new Color(1, 0.62f, 0.28f, 1)); }
            SkyController.I.Flash(1, pos, new Color(1, 0.72f, 0.45f) * 5200 * size, 900 * size, 0.55f);
        }

        /// <summary>Чорний дим за підбитою ціллю.</summary>
        public void BurnTrail(Vector3 pos, Vector3 vel)
        {
            float d = Random.Range(0.05f, 0.16f);
            Put(smoke, pos, vel * 0.15f + Random.insideUnitSphere * 2, Random.Range(3f, 5f), Random.Range(7f, 12f), new Color(d, d, d, 0.75f));
            Put(fire, pos, vel * 0.5f, Random.Range(3f, 5f), 0.2f, new Color(1, 0.5f, 0.18f, 1));
        }

        public void AddPlume(Vector3 pos, float rate, float size, float seconds, bool steam) =>
            plumes.Add(new Plume { Pos = pos, Rate = rate, Size = size, Left = seconds, Steam = steam, Burning = !steam });

        private void Update()
        {
            for (int i = plumes.Count - 1; i >= 0; i--)
            {
                Plume p = plumes[i];
                p.Left -= Time.deltaTime; p.Next -= Time.deltaTime;
                if (p.Left <= 0) { plumes.RemoveAt(i); continue; }
                if (p.Next > 0) continue;
                p.Next = 1 / p.Rate;
                float d = p.Steam ? Random.Range(0.75f, 0.92f) : Random.Range(0.05f, 0.15f);
                Put(smoke, p.Pos + Random.insideUnitSphere * p.Size * 0.2f, new Vector3(3.5f, p.Steam ? 5 : 8, 1.5f) + Random.insideUnitSphere, p.Size * Random.Range(0.8f, 1.2f), Random.Range(14f, 22f), new Color(d, d, d, p.Steam ? 0.3f : 0.75f));
                if (p.Burning) Put(fire, p.Pos + Random.insideUnitSphere * p.Size * 0.3f, Vector3.up * 6, p.Size * Random.Range(0.5f, 0.9f), 0.5f, new Color(1, 0.48f, 0.16f, 0.7f));
            }
        }
    }
}
