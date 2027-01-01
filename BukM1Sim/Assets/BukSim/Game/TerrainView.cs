using System.Threading.Tasks;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>
    /// Земля до горизонту: вкладені сітки, кожна наступна вдвічі грубша. Вершини рахує фоновий потік,
    /// тому політ за ракетою не смикається.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        private const int N = 128, Levels = 9, Snap = 16;
        private const float Cell0 = 4;

        private sealed class Level
        {
            public float Cell;
            public Mesh Mesh;
            public Material Mat;
            public MeshRenderer Rend;
            public Vector2Int At;
            public bool Ready;
            public Task<Built> Job;
        }

        private sealed class Built { public Vector2Int At; public Vector3[] P, Nrm; public Bounds Box; }

        private readonly Level[] levels = new Level[Levels];
        private TerrainField field;

        public void Init(TerrainField f)
        {
            field = f;
            var idx = new int[N * N * 6];
            for (int z = 0, k = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int a = z * (N + 1) + x, b = a + 1, c = a + N + 1, d = c + 1;
                    idx[k++] = a; idx[k++] = c; idx[k++] = b; idx[k++] = b; idx[k++] = c; idx[k++] = d;
                }
            for (int i = 0; i < Levels; i++)
            {
                var go = new GameObject("Земля " + i);
                go.transform.SetParent(transform, false);
                var l = new Level { Cell = Cell0 * (1 << i), Mesh = new Mesh { name = "terrain" + i }, Mat = Lib.NewMaterial("Terrain"), At = new Vector2Int(int.MinValue, 0) };
                l.Mesh.MarkDynamic();
                l.Mesh.vertices = new Vector3[(N + 1) * (N + 1)]; l.Mesh.triangles = idx;
                l.Mat.SetTexture("_Fields", Lib.Get<Texture2D>("Textures/fields"));
                l.Mat.SetTexture("_Grass", Lib.Get<Texture2D>("Textures/grass_detail"));
                l.Mat.SetTexture("_Soil", Lib.Get<Texture2D>("Textures/soil_detail"));
                l.Mat.SetVector("_Hole", new Vector4(1, 1, -1, -1));
                go.AddComponent<MeshFilter>().sharedMesh = l.Mesh;
                l.Rend = go.AddComponent<MeshRenderer>(); l.Rend.sharedMaterial = l.Mat;
                l.Rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.Rend.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                levels[i] = l;
            }
            Focus(Vector3.zero, true);
        }

        /// <summary>Тримає дрібні сітки біля глядача.</summary>
        public void Focus(Vector3 eye, bool now = false)
        {
            if (field == null) return;
            bool changed = false;
            foreach (Level l in levels)
            {
                float s = l.Cell * Snap;
                var want = new Vector2Int(Mathf.RoundToInt(eye.x / s), Mathf.RoundToInt(eye.z / s));
                if (l.Job != null && (now || l.Job.IsCompleted))
                {
                    Use(l, l.Job.Result); l.Job = null; changed = true;
                }
                if (l.Job != null || (l.Ready && want == l.At)) continue;
                float cell = l.Cell; TerrainField f = field;
                if (now || !l.Ready) { Use(l, Build(f, cell, want)); changed = true; }
                else l.Job = Task.Run(() => Build(f, cell, want));
            }
            if (changed) Holes();
        }

        private static Built Build(TerrainField f, float cell, Vector2Int at)
        {
            int w = N + 3; var h = new float[w * w];
            float x0 = at.x * cell * Snap - N * cell / 2, z0 = at.y * cell * Snap - N * cell / 2;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int z = 0; z < w; z++)
                for (int x = 0; x < w; x++)
                {
                    float y = (float)f.Height(x0 + (x - 1) * cell, z0 + (z - 1) * cell);
                    h[z * w + x] = y; if (y < lo) lo = y; if (y > hi) hi = y;
                }
            var b = new Built { At = at, P = new Vector3[(N + 1) * (N + 1)], Nrm = new Vector3[(N + 1) * (N + 1)] };
            for (int z = 0, k = 0; z <= N; z++)
                for (int x = 0; x <= N; x++, k++)
                {
                    int c = (z + 1) * w + x + 1;
                    b.P[k] = new Vector3(x0 + x * cell, h[c], z0 + z * cell);
                    b.Nrm[k] = new Vector3(h[c - 1] - h[c + 1], 2 * cell, h[c - w] - h[c + w]).normalized;
                }
            b.Box = new Bounds(new Vector3(x0 + N * cell / 2, (lo + hi) / 2, z0 + N * cell / 2), new Vector3(N * cell, hi - lo + 2, N * cell));
            return b;
        }

        private static void Use(Level l, Built b)
        {
            l.Mesh.vertices = b.P; l.Mesh.normals = b.Nrm; l.Mesh.bounds = b.Box;
            l.At = b.At; l.Ready = true;
        }

        /// <summary>У грубшій сітці вирізає місце, яке вже закриває дрібніша.</summary>
        private void Holes()
        {
            for (int i = 1; i < Levels; i++)
            {
                Level f = levels[i - 1], l = levels[i];
                float half = f.Cell * N / 2 - l.Cell, cx = f.At.x * f.Cell * Snap, cz = f.At.y * f.Cell * Snap;
                l.Mat.SetVector("_Hole", new Vector4(cx - half, cz - half, cx + half, cz + half));
            }
        }

        private void OnDestroy()
        {
            foreach (Level l in levels) if (l != null) { Destroy(l.Mesh); Destroy(l.Mat); }
        }
    }
}
