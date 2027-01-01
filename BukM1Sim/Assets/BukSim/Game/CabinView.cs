using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Кабіна: екрани, тумблери, лампи, стрілки. Стоїть глибоко під землею, щоб не заважати світу.</summary>
    public sealed class CabinView : MonoBehaviour
    {
        public static readonly Vector3 Place = new Vector3(0, -3000, 0);

        private sealed class Part { public ConsoleControl C; public Transform T; public Material Glow; public float State, Press; public Vector3 Home; public Quaternion Turn; }

        private readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        private AimScreen aim;
        private BoardScreen board;
        private SightOverlay sight;
        private Texture2D aimTex, boardTex, sightTex;
        private Material aimMat, boardMat, sightMat;
        private float drawTimer, lamps = 0.3f;
        private int turn;
        public AirTarget Picked;
        public float Zoom = 1;

        public void Init(RenderTexture sightRt)
        {
            transform.position = Place;
            aim = new AimScreen(Lib.CrtFont); board = new BoardScreen(Lib.CrtFont); sight = new SightOverlay(Lib.CrtFont);
            GameObject room = MeshFactory.Spawn("cabin", CabinModel.Static, transform, true);
            MeshFactory.Get("cabin", CabinModel.Static, out Mat[] kinds);
            Material[] ms = room.GetComponent<MeshRenderer>().sharedMaterials;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] != Mat.ConsoleWall && kinds[i] != Mat.ConsoleDesk) continue;
                ColorCanvas c = PanelPainter.Draw(kinds[i] == Mat.ConsoleWall ? 0 : 1, Lib.LabelFont);
                Material m = Lib.Indoor(Lib.NewMaterial("Lit"));
                m.SetColor("_BaseColor", Color.white); m.SetTexture("_MainTex", Upload(c.Px, c.W, c.H)); m.SetFloat("_UseTex", 1); m.SetFloat("_Wear", 0.12f); m.SetFloat("_Smoothness", 0.4f);
                ms[i] = m;
            }
            room.GetComponent<MeshRenderer>().sharedMaterials = ms;

            ColorCanvas caps = PanelPainter.DrawCaps(Lib.LabelFont);
            Texture2D capTex = Upload(caps.Px, caps.W, caps.H);
            aimTex = Gray(AimScreen.Size); boardTex = Gray(BoardScreen.Size); sightTex = Gray(SightOverlay.W);

            List<ConsoleControl> buttons = PanelPainter.Buttons();
            foreach (ConsoleControl c in ConsoleLayout.All)
            {
                CabinModel.Frame f = CabinModel.Panel(c.Panel);
                var holder = new GameObject(c.Id).transform; holder.SetParent(transform, false);
                holder.localPosition = f.At(c.X, c.Y).V(); holder.localRotation = Quaternion.LookRotation(f.Normal.V(), (-f.Down).V());
                // LookRotation дає вісь x ліворуч від гравця, а деталі змодельовані з x праворуч: Spawn віддзеркалює їх
                var p = new Part { C = c, T = holder };
                switch (c.Kind)
                {
                    case ControlKind.Screen:
                        Material s = Lib.NewMaterial("Screen");
                        Spawn(c.Id, () => CabinModel.ScreenGlass(c), holder, s);
                        if (c.Id == "aim") { aimMat = s; s.SetTexture("_MainTex", aimTex); }
                        else if (c.Id == "board") { boardMat = s; s.SetTexture("_MainTex", boardTex); }
                        else { sightMat = s; s.SetTexture("_MainTex", sightRt); s.SetTexture("_Overlay", sightTex); s.SetFloat("_Camera", 1); }
                        s.SetColor("_Phosphor", Lib.Rgb(c.Color));
                        break;
                    case ControlKind.Toggle: Spawn("toggle", CabinModel.ToggleHandle, holder, null); p.State = -1; break;
                    case ControlKind.Lamp: p.Glow = Spawn("lamp" + c.W, () => CabinModel.LampDome(c.W), holder, LampMat(c.Color)); break;
                    case ControlKind.Gauge: Spawn("needle" + c.W, () => CabinModel.Needle(c.W), holder, LampMat(0xFFE9C0)).SetColor("_Emission", new Color(0.5f, 0.42f, 0.3f)); break;
                    case ControlKind.BigButton: p.Glow = Spawn("fire", CabinModel.FireCap, holder, LampMat(c.Color)); break;
                    case ControlKind.Button:
                        int cell = buttons.IndexOf(c);
                        p.Glow = Spawn("cap_" + c.Id, () => CabinModel.ButtonCap(c, cell), holder, LampMat(0xFFFFFF));
                        p.Glow.SetColor("_BaseColor", Color.white); p.Glow.SetTexture("_MainTex", capTex); p.Glow.SetFloat("_UseTex", 1);
                        break;
                }
                p.Home = holder.localPosition; p.Turn = holder.localRotation;
                parts[c.Id] = p;
            }
        }

        private static Material LampMat(int color)
        {
            Material m = Lib.Indoor(Lib.NewMaterial("Lit"));
            m.SetColor("_BaseColor", Lib.Rgb(color) * 0.55f); m.SetFloat("_Smoothness", 0.7f); m.SetFloat("_Wear", 0);
            return m;
        }

        /// <summary>Ставить деталь; свій матеріал іде на частину «Lamp» або «Glass».</summary>
        private static Material Spawn(string key, System.Func<MeshData> build, Transform parent, Material own)
        {
            GameObject g = MeshFactory.Spawn(key, build, parent, true);
            // деталі змодельовані в осях «x праворуч, y вгору, z до гравця»
            g.transform.localRotation = Quaternion.identity; g.transform.localScale = new Vector3(-1, 1, 1);
            if (own == null) return null;
            var r = g.GetComponent<MeshRenderer>(); Material[] ms = r.sharedMaterials; MeshFactory.Get(key, build, out Mat[] kinds);
            for (int i = 0; i < ms.Length; i++) if (kinds[i] == Mat.Lamp || kinds[i] == Mat.Glass) ms[i] = own;
            r.sharedMaterials = ms;
            return own;
        }

        private static Texture2D Upload(byte[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8, filterMode = FilterMode.Trilinear };
            t.SetPixelData(px, 0); t.Apply(true, true);
            return t;
        }

        private static Texture2D Gray(int size) => new Texture2D(size, size, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        private static void Send(Texture2D t, GlowCanvas c) { t.SetPixelData(c.Px, 0); t.Apply(false); }

        public void Press(string id) { if (parts.TryGetValue(id, out Part p)) p.Press = 1; }

        private void Lamp(string id, bool on, float level = 0.8f)
        {
            Part p = parts[id];
            p.State = Mathf.Lerp(p.State, on ? 1 : 0, Time.deltaTime * 18);
            p.Glow.SetColor("_Emission", Lib.Rgb(p.C.Color).linear * (p.State * level));
        }

        public void Sync(GameWorld w, float sightAz, float sightEl, float sightZoom, bool visible)
        {
            PlayerStation s = w.Player;
            if (Picked != null && !Picked.InFight) Picked = null;
            float dt = Time.deltaTime; bool power = s.On(Sw.Generator), blink = Mathf.Repeat(Time.time * 2.5f, 1) < 0.5f;

            // екрани перемальовуються по черзі, щоб не робити все в одному кадрі
            drawTimer -= dt;
            if (visible && drawTimer <= 0)
            {
                drawTimer = 0.016f; turn = (turn + 1) % 3;
                if (turn == 0) { aim.Draw(w); Send(aimTex, aim.Px); }
                else if (turn == 1) { board.Draw(w, Picked); Send(boardTex, board.Px); }
                else { sight.Draw(w, sightAz, sightEl, sightZoom); Send(sightTex, sight.Px); }
            }
            float warm = (float)s.Ready01[(int)Sw.Screens];
            foreach (Material m in new[] { aimMat, boardMat, sightMat }) m.SetFloat("_Power", warm * warm);

            lamps = Mathf.MoveTowards(lamps, power ? 1 : 0.3f, dt * 1.5f);
            float flick = power ? 1 : 0.92f + 0.08f * Mathf.PerlinNoise(Time.time * 7, 0);
            Shader.SetGlobalVectorArray("_BukLampPos", new[] { L(-0.42f, 0.5f, 0.1f), L(0.42f, 0.5f, 0.1f) });
            Shader.SetGlobalVector("_BukLampCol", new Color(1, 0.86f, 0.64f) * (0.34f * lamps * flick));
            Shader.SetGlobalVector("_BukScreenPos", L(0, -0.05f, 0.62f));
            Shader.SetGlobalVector("_BukScreenCol", new Color(0.35f, 0.62f, 0.36f) * (0.05f * warm));

            string[] ids = { "gen", "screens", "radar", "drive" };
            for (int i = 0; i < 4; i++)
            {
                Part p = parts[ids[i]];
                p.State = Mathf.MoveTowards(p.State, s.Switches[i] ? 1 : -1, dt * 14);
                p.T.localRotation = p.Turn * Quaternion.Euler(p.State * -24, 0, 0);
                Lamp("lamp_" + ids[i], s.Ready01[i] >= 1 || (s.Switches[i] && blink));
            }
            Needle("volt", -120 + 190 * (float)s.Ready01[0] + (power ? Mathf.PerlinNoise(Time.time * 2, 3) * 4 - 2 : 0));
            Needle("compass", (float)s.TurretAz);

            AirTarget t = s.Locked ?? s.Selected;
            bool seeker = false;
            foreach (AirTarget q in w.Targets) if (q.InFight && q.Goal != null && q.Goal.Id == "player" && !q.Blinded) seeker = true;
            Lamp("alarm", power && seeker && blink, 3);
            Lamp("lampLock", power && (s.Locked != null || (s.LockProgress > 0 && blink)));
            Lamp("lampFriend", power && t != null && t.Identity == Identity.Friend);
            Lamp("lampFoe", power && t != null && t.Identity == Identity.Enemy);
            for (int i = 0; i < 4; i++) Lamp("rail" + (i + 1), power && (s.Loaded[i] || (s.Reloading && blink)));
            bool ready = power && s.WhyNot() == null;
            Lamp("ready", ready && blink, 1.8f); Lamp("fire", ready, 0.8f);

            foreach (Part p in parts.Values)
            {
                if (p.C.Kind != ControlKind.Button && p.C.Kind != ControlKind.BigButton) continue;
                p.Press = Mathf.MoveTowards(p.Press, 0, dt * 7);
                p.T.localPosition = p.Home - p.T.localRotation * Vector3.forward * (p.Press * (p.C.Kind == ControlKind.BigButton ? 0.01f : 0.005f));
                if (p.C.Kind == ControlKind.Button) p.Glow.SetColor("_Emission", new Color(1, 0.93f, 0.78f) * (power ? 0.035f + p.Press * 0.3f : 0));
            }
        }

        private static Vector4 L(float x, float y, float z) => new Vector4(Place.x + x, Place.y + y, Place.z + z, 5);

        private void Needle(string id, float angle)
        {
            Part p = parts[id];
            p.State = Mathf.LerpAngle(p.State, angle, Time.deltaTime * 9);
            p.T.localRotation = p.Turn * Quaternion.Euler(0, 0, p.State);
        }

        private void OnDestroy() { Destroy(aimTex); Destroy(boardTex); Destroy(sightTex); }
    }
}
