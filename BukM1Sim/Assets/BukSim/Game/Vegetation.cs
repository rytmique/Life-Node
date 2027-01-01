using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Ліс, сади й хати навколо камери за маскою полів; трава на майданчику.</summary>
    public sealed class Vegetation : MonoBehaviour
    {
        private const int MaskSize = 2048, Batch = 400, Kinds = 3;
        private const float Tile = 16000, ChunkSize = 256, TreeRadius = 2300;

        private sealed class Chunk { public Bounds Box; public Matrix4x4[][] Trees, Houses; }

        private readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        private readonly List<Vector2Int> stale = new List<Vector2Int>();
        private readonly Plane[] planes = new Plane[6];
        private readonly Mesh[] trees = new Mesh[Kinds], houses = new Mesh[Kinds];
        private readonly Mat[][] treeMats = new Mat[Kinds][], houseMats = new Mat[Kinds][];
        private byte[] mask;
        private TerrainField field;
        private GameWorld world;
        private Matrix4x4[][] grass;
        private Mesh grassMesh;
        private Material grassMat;

        public void Init(GameWorld w)
        {
            world = w; field = w.Terrain;
            mask = Lib.Get<TextAsset>("Display/landmask").bytes;
            for (int i = 0; i < Kinds; i++)
            {
                int s = i;
                trees[i] = MeshFactory.Get("tree" + i, () => SceneryModels.Tree(s), out treeMats[i]);
                houses[i] = MeshFactory.Get("house" + i, () => SceneryModels.House(s), out houseMats[i]);
            }
            MakeGrass();
        }

        // та сама розворотка, що в BukTerrain.shader
        private int Land(float x, float z)
        {
            float u = (x * 0.9205f - z * 0.3907f) / Tile + 0.31f, v = (x * 0.3907f + z * 0.9205f) / Tile + 0.31f;
            int i = (int)((u - Mathf.Floor(u)) * MaskSize) & (MaskSize - 1), j = (int)((v - Mathf.Floor(v)) * MaskSize) & (MaskSize - 1);
            return (mask[j * (MaskSize / 4) + i / 4] >> (i % 4 * 2)) & 3;
        }

        private static float Rand(int x, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + salt * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }

        private bool Cleared(float x, float z)
        {
            if (x * x + z * z < 190 * 190) return true;
            foreach (Objective o in world.Objectives)
            {
                float dx = x - (float)o.Pos.x, dz = z - (float)o.Pos.z, r = (float)o.Radius * 1.05f + 20;
                if (dx * dx + dz * dz < r * r) return true;
            }
            foreach (AllyLauncher a in world.Allies)
            {
                float dx = x - (float)a.Pos.x, dz = z - (float)a.Pos.z;
                if (dx * dx + dz * dz < 1600) return true;
            }
            return false;
        }

        private Chunk Build(Vector2Int at)
        {
            var t = new List<Matrix4x4>[Kinds]; var h = new List<Matrix4x4>[Kinds];
            for (int i = 0; i < Kinds; i++) { t[i] = new List<Matrix4x4>(); h[i] = new List<Matrix4x4>(); }
            const float step = Tile / MaskSize;
            int n = Mathf.CeilToInt(ChunkSize / step);
            float x0 = at.x * ChunkSize, z0 = at.y * ChunkSize, lo = 1e9f, hi = -1e9f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int gx = at.x * n + i, gz = at.y * n + j;
                    float x = x0 + (i + Rand(gx, gz, 1)) * step, z = z0 + (j + Rand(gx, gz, 2)) * step;
                    int land = Land(x, z);
                    if (land == 0 || Cleared(x, z)) continue;
                    if (land == 1 && Rand(gx, gz, 3) > 0.7f) continue;
                    float y = (float)field.Height(x, z); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                    int k = (int)(Rand(gx, gz, 4) * Kinds); float s = 1, tall = 1;
                    if (land == 1)
                    {
                        // третина це підлісок: низький і широкий
                        bool bush = Rand(gx, gz, 7) < 0.36f;
                        s = bush ? 0.38f + Rand(gx, gz, 5) * 0.25f : 0.75f + Rand(gx, gz, 5) * 0.65f; tall = bush ? 0.85f : 0.8f + Rand(gx, gz, 8) * 0.5f;
                    }
                    var m = Matrix4x4.TRS(new Vector3(x, y - (land == 1 ? 0.25f * s * 4 * (tall < 0.86f && s < 0.64f ? 1 : 0.2f) : 0.1f), z), Quaternion.Euler(0, Rand(gx, gz, 6) * 360, 0), new Vector3(s, s * tall, s));
                    (land == 1 ? t : h)[k].Add(m);
                }
            return new Chunk
            {
                Box = new Bounds(new Vector3(x0 + ChunkSize / 2, (lo + hi) / 2 + 8, z0 + ChunkSize / 2), new Vector3(ChunkSize + 14, Mathf.Max(hi - lo, 0) + 30, ChunkSize + 14)),
                Trees = Split(t), Houses = Split(h)
            };
        }

        private static Matrix4x4[][] Split(List<Matrix4x4>[] l)
        {
            var r = new Matrix4x4[l.Length][];
            for (int i = 0; i < l.Length; i++) r[i] = l[i].ToArray();
            return r;
        }

        private void MakeGrass()
        {
            var k = new MeshKit().Use(Mat.Foliage);
            for (int i = 0; i < 2; i++)
            {
                k.Push(Xf.RotY(i * 90 + 20));
                k.Quad(new Vec3(-0.75, -0.04, 0), new Vec3(0.75, -0.04, 0), new Vec3(0.75, 0.62, 0), new Vec3(-0.75, 0.62, 0), new Vec3(0, 0.8, 0.6));
                k.Pop();
            }
            MeshData d = k.M;
            grassMesh = MeshFactory.Get("grass", () => d, out Mat[] _);
            grassMat = Lib.NewMaterial("Foliage");
            grassMat.SetTexture("_MainTex", Lib.Get<Texture2D>("Textures/grass_blades"));
            grassMat.SetFloat("_Wind", 0.1f); grassMat.SetFloat("_Cutoff", 0.35f);
            grassMat.SetColor("_Tint", new Color(0.86f, 0.86f, 0.68f));

            var all = new List<Matrix4x4>();
            for (int z = -62; z <= 62; z++)
                for (int x = -62; x <= 62; x++)
                {
                    float px = (x + Rand(x, z, 11)) * 1.05f, pz = (z + Rand(x, z, 12)) * 1.05f, r = Mathf.Sqrt(px * px + pz * pz);
                    if (r < 11.5f || r > 64 || Rand(x, z, 13) < Mathf.InverseLerp(40, 64, r)) continue;
                    if (Mathf.Abs(px) < 4 && pz < 0) continue;
                    float s = 0.55f + Rand(x, z, 14) * 0.75f;
                    all.Add(Matrix4x4.TRS(new Vector3(px, (float)field.Height(px, pz), pz), Quaternion.Euler(0, Rand(x, z, 15) * 360, 0), new Vector3(s, s * (0.7f + Rand(x, z, 16) * 0.6f), s)));
                }
            grass = new Matrix4x4[(all.Count + Batch - 1) / Batch][];
            for (int i = 0; i < grass.Length; i++) grass[i] = all.GetRange(i * Batch, Mathf.Min(Batch, all.Count - i * Batch)).ToArray();
        }

        /// <summary>Малює все видиме для цієї камери. Викликається щокадру.</summary>
        public void Draw(Camera cam, bool quality)
        {
            if (mask == null) return;
            Vector3 eye = cam.transform.position;
            float above = eye.y - (float)field.Height(eye.x, eye.z);
            GeometryUtility.CalculateFrustumPlanes(cam, planes);

            float radius = quality ? TreeRadius : TreeRadius * 0.55f;
            if (above < 3500)
            {
                int r = Mathf.CeilToInt(radius / ChunkSize), budget = 5;
                var c = new Vector2Int(Mathf.FloorToInt(eye.x / ChunkSize), Mathf.FloorToInt(eye.z / ChunkSize));
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        if (i * i + j * j > r * r) continue;
                        var key = new Vector2Int(c.x + i, c.y + j);
                        if (!chunks.TryGetValue(key, out Chunk q))
                        {
                            // шукаємо лише те, що в кадрі, і потроху
                            var guess = new Bounds(new Vector3((key.x + 0.5f) * ChunkSize, 140, (key.y + 0.5f) * ChunkSize), new Vector3(ChunkSize, 180, ChunkSize));
                            if (budget <= 0 || !GeometryUtility.TestPlanesAABB(planes, guess)) continue;
                            budget--; chunks[key] = q = Build(key);
                        }
                        if (!GeometryUtility.TestPlanesAABB(planes, q.Box)) continue;
                        bool close = i * i + j * j <= 2;
                        for (int k = 0; k < Kinds; k++) { Instanced(trees[k], treeMats[k], q.Trees[k], close, quality); Instanced(houses[k], houseMats[k], q.Houses[k], close, quality); }
                    }
                if (chunks.Count > 900) Trim(c, r + 3);
            }
            if (new Vector2(eye.x, eye.z).magnitude < 260 && above < 120)
                foreach (Matrix4x4[] b in grass)
                    Graphics.RenderMeshInstanced(new RenderParams(grassMat) { worldBounds = new Bounds(new Vector3(0, (float)field.SiteHeight, 0), new Vector3(140, 30, 140)), receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }, grassMesh, 0, b);
        }

        private void Trim(Vector2Int c, int keep)
        {
            stale.Clear();
            foreach (Vector2Int k in chunks.Keys) if ((k - c).sqrMagnitude > keep * keep) stale.Add(k);
            foreach (Vector2Int k in stale) chunks.Remove(k);
        }

        private static void Instanced(Mesh mesh, Mat[] mats, Matrix4x4[] m, bool shadows, bool quality)
        {
            if (m.Length == 0) return;
            for (int s = 0; s < mats.Length; s++)
            {
                var p = new RenderParams(Lib.Of(mats[s]))
                {
                    worldBounds = new Bounds(m[0].GetColumn(3), new Vector3(800, 400, 800)), receiveShadows = true,
                    shadowCastingMode = shadows && quality ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off
                };
                for (int i = 0; i < m.Length; i += Batch) Graphics.RenderMeshInstanced(p, mesh, s, m, Mathf.Min(Batch, m.Length - i), i);
            }
        }
    }
}
