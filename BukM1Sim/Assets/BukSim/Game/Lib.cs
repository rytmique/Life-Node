using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Завантажені ресурси й матеріали. Усе лежить у Resources, сцена лишається порожньою.</summary>
    public static class Lib
    {
        public const int CabinLayer = 8;
        private static readonly Dictionary<Mat, Material> mats = new Dictionary<Mat, Material>();
        private static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();

        public static BakedFont CrtFont, LabelFont;
        public static Font Body, Title;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { mats.Clear(); cache.Clear(); CrtFont = LabelFont = null; Body = Title = null; }

        public static void Load()
        {
            if (CrtFont != null) return;
            CrtFont = new BakedFont(Get<TextAsset>("Display/font_crt").bytes);
            LabelFont = new BakedFont(Get<TextAsset>("Display/font_label").bytes);
            Body = Get<Font>("Fonts/FiraSansCondensed-Medium");
            Title = Get<Font>("Fonts/Oswald-SemiBold");
            Shader.SetGlobalTexture("_BukNoise", Get<Texture2D>("Textures/noise"));
            Shader.SetGlobalTexture("_BukClouds", Get<Texture2D>("Textures/clouds"));
        }

        public static T Get<T>(string path) where T : Object
        {
            if (cache.TryGetValue(path, out Object o) && o != null) return (T)o;
            T r = Resources.Load<T>(path);
            if (r == null) Debug.LogError("БУК: нема ресурсу " + path);
            cache[path] = r;
            return r;
        }

        public static Material NewMaterial(string shader)
        {
            return new Material(Get<Shader>("Shaders/Buk" + shader)) { name = "Buk" + shader, enableInstancing = true };
        }

        public static Vector3 V(this Vec3 v) => new Vector3((float)v.x, (float)v.y, (float)v.z);
        public static Vec3 ToCore(this Vector3 v) => new Vec3(v.x, v.y, v.z);
        public static Color Rgb(int hex, float a = 1) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);

        public static Material Of(Mat m)
        {
            if (mats.TryGetValue(m, out Material r) && r != null) return r;
            return mats[m] = Make(m);
        }

        private static Material Lit(int color, float metal, float smooth, float wear = 0.5f)
        {
            Material m = NewMaterial("Lit");
            m.SetColor("_BaseColor", Rgb(color));
            m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Wear", wear);
            return m;
        }

        private static Material Make(Mat kind)
        {
            Material m;
            switch (kind)
            {
                case Mat.Camo:
                    m = Lit(0x5C6646, 0.05f, 0.3f, 0.7f);
                    m.SetColor("_Color2", Rgb(0x2C3326)); m.SetColor("_Color3", Rgb(0x8A7B57));
                    m.SetFloat("_Camo", 1); m.SetFloat("_Mud", 0.85f); return m;
                case Mat.CamoUpper: m = new Material(Of(Mat.Camo)); m.SetFloat("_Mud", 0); m.SetFloat("_Wear", 0.6f); return m;
                case Mat.PlainGreen: return Lit(0x566343, 0.1f, 0.32f);
                case Mat.Metal: return Lit(0x9A9C9B, 0.85f, 0.55f, 0.6f);
                case Mat.Rubber: m = Lit(0x2A2A29, 0, 0.18f, 0.8f); m.SetFloat("_Mud", 0.7f); return m;
                case Mat.DarkMetal: return Lit(0x3A3C3D, 0.7f, 0.42f);
                case Mat.Radome: return Lit(0xD8D2B8, 0, 0.42f, 0.3f);
                case Mat.MissileBody: return Lit(0x76805C, 0.1f, 0.45f, 0.3f);
                case Mat.Glass: return Lit(0x10181C, 0.2f, 0.94f, 0);
                case Mat.Jet: return Lit(0x94A2AE, 0.25f, 0.5f, 0.35f);
                case Mat.JetDark: return Lit(0x5D6872, 0.25f, 0.48f, 0.35f);
                case Mat.Drone: return Lit(0xC2BFB0, 0, 0.35f, 0.3f);
                case Mat.White: return Lit(0xE6E4DC, 0, 0.45f, 0.25f);
                case Mat.Concrete: return Lit(0xA3A199, 0, 0.12f, 0.9f);
                case Mat.Roof: return Lit(0x6A5A52, 0, 0.15f, 0.9f);
                case Mat.Stripes: m = Lit(0xB04A3A, 0, 0.2f, 0.7f); m.SetFloat("_Stripes", 16); return m;
                case Mat.Canvas: m = Lit(0x626950, 0, 0.1f, 0.8f); m.SetColor("_Color2", Rgb(0x3B4331)); m.SetColor("_Color3", Rgb(0x857A5A)); m.SetFloat("_Camo", 1); return m;
                case Mat.Wood: return Lit(0x7A6748, 0, 0.15f, 1);
                case Mat.Soil: return Lit(0x5A4934, 0, 0.06f, 1.6f);
                case Mat.Panels: case Mat.Brick:
                    m = Lit(0xFFFFFF, 0, 0.18f, 0.2f);
                    m.SetTexture("_MainTex", Get<Texture2D>(kind == Mat.Panels ? "Textures/panels" : "Textures/house"));
                    m.SetFloat("_UseTex", 1); m.SetFloat("_NightGlow", 1.6f);
                    if (kind == Mat.Panels) m.SetTextureScale("_MainTex", new Vector2(0.25f, 0.25f));
                    return m;
                case Mat.Foliage:
                    m = NewMaterial("Foliage");
                    m.SetTexture("_MainTex", Get<Texture2D>("Textures/trees")); m.SetFloat("_Variants", 2); m.SetFloat("_Wind", 0.22f);
                    return m;
                case Mat.Blade: return Lit(0x262626, 0, 0.3f);
                case Mat.CabinPaint: return Indoor(Lit(0x8FA096, 0.05f, 0.42f, 0.45f));
                case Mat.CabinDark: return Indoor(Lit(0x2A2E2C, 0.15f, 0.45f, 0.5f));
                case Mat.Cable: return Indoor(Lit(0x1C1C1C, 0, 0.35f));
                case Mat.Lamp: m = Lit(0xE9DEC2, 0, 0.5f, 0); return m;
                default: return Lit(0x808080, 0, 0.3f);
            }
        }

        public static Material Indoor(Material m) { m.SetFloat("_Indoor", 1); return m; }

        /// <summary>Копія матеріалу для кабіни: світиться плафонами, а не сонцем.</summary>
        private static readonly Dictionary<Mat, Material> indoor = new Dictionary<Mat, Material>();
        public static Material OfCabin(Mat m)
        {
            if (indoor.TryGetValue(m, out Material r) && r != null) return r;
            return indoor[m] = Indoor(new Material(Of(m)));
        }
    }

    /// <summary>Перетворює MeshData з ядра на Unity Mesh.</summary>
    public static class MeshFactory
    {
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mat[]> parts = new Dictionary<string, Mat[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { meshes.Clear(); parts.Clear(); }

        public static Mesh Get(string key, System.Func<MeshData> build, out Mat[] mats)
        {
            if (meshes.TryGetValue(key, out Mesh m) && m != null) { mats = parts[key]; return m; }
            MeshData d = build();
            int n = d.Pos.Count;
            var p = new Vector3[n]; var q = new Vector3[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i++) { p[i] = d.Pos[i].V(); q[i] = d.Nrm[i].V(); uv[i] = new Vector2(d.Uv[i * 2], d.Uv[i * 2 + 1]); }
            m = new Mesh { name = key, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.vertices = p; m.normals = q; m.uv = uv; m.subMeshCount = d.Parts.Count;
            mats = new Mat[d.Parts.Count]; int s = 0;
            foreach (KeyValuePair<Mat, List<int>> k in d.Parts) { m.SetTriangles(k.Value, s, false); mats[s++] = k.Key; }
            m.RecalculateBounds();
            meshes[key] = m; parts[key] = mats;
            return m;
        }

        public static GameObject Spawn(string key, System.Func<MeshData> build, Transform parent, bool cabin = false)
        {
            Mesh mesh = Get(key, build, out Mat[] kinds);
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var ms = new Material[kinds.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = cabin ? Lib.OfCabin(kinds[i]) : Lib.Of(kinds[i]);
            r.sharedMaterials = ms;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (cabin) { go.layer = Lib.CabinLayer; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            return go;
        }
    }
}
