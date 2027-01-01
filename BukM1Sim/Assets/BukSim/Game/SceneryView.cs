using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Об'єкти, які бороним: місто, ТЕЦ, підстанція, лінія електропередачі. Плюс сусідні машини.</summary>
    public sealed class SceneryView : MonoBehaviour
    {
        private GameWorld world;
        private Effects fx;
        private Transform antenna;
        private readonly Dictionary<Objective, double> shown = new Dictionary<Objective, double>();
        private readonly List<LauncherView> allies = new List<LauncherView>();

        public void Init(GameWorld w, Effects effects)
        {
            world = w; fx = effects;
            foreach (Objective o in w.Objectives) shown[o] = o.Health;
            Vector3 plant = w.Find("plant").Pos.V(), sub = w.Find("substation").Pos.V(), city = w.Find("city").Pos.V();

            GameObject p = MeshFactory.Spawn("plant", SceneryModels.PowerPlant, transform); p.transform.position = Ground(plant.x, plant.z) - Vector3.up * 1.5f; p.transform.rotation = Quaternion.Euler(0, 24, 0);
            foreach (float x in new[] { -42f, 6, 50 }) fx.AddPlume(p.transform.TransformPoint(new Vector3(x, 122, -44)), 1.6f, 9, 1e9f, true);
            foreach (float x in new[] { -125f, -190 }) fx.AddPlume(p.transform.TransformPoint(new Vector3(x, 84, 10)), 1.5f, 26, 1e9f, true);
            GameObject s = MeshFactory.Spawn("substation", SceneryModels.Substation, transform); s.transform.position = Ground(sub.x, sub.z); s.transform.rotation = Quaternion.Euler(0, -18, 0);

            Town(city);
            for (int i = 1; i < 22; i++)
            {
                Vector3 q = Vector3.Lerp(plant, sub, i / 22f); GameObject y = MeshFactory.Spawn("pylon", SceneryModels.Pylon, transform);
                y.transform.position = Ground(q.x, q.z); y.transform.rotation = Quaternion.LookRotation(new Vector3(sub.x - plant.x, 0, sub.z - plant.z));
            }

            Vehicle("kupol", VehicleModels.KupolHull, -74, -96, 40, out Transform k);
            antenna = MeshFactory.Spawn("kupolAntenna", VehicleModels.KupolAntenna, k).transform; antenna.localPosition = new Vector3(0, 2.77f, -2.3f);
            Vehicle("commandPost", VehicleModels.CommandPost, 66, -118, -30, out Transform _);
            foreach (AllyLauncher a in w.Allies)
            {
                var v = new GameObject(a.Name).AddComponent<LauncherView>(); v.transform.SetParent(transform, false); v.Init(a, false); allies.Add(v);
            }
        }

        private Vector3 Ground(float x, float z) => new Vector3(x, (float)world.Terrain.Height(x, z), z);

        private void Vehicle(string key, System.Func<MeshData> build, float x, float z, float yaw, out Transform t)
        {
            t = MeshFactory.Spawn(key, build, transform).transform;
            t.position = Ground(x, z); t.rotation = Quaternion.Euler(0, yaw, 0);
        }

        private void Town(Vector3 c)
        {
            var rng = new Rng(404);
            for (int gz = -6; gz <= 6; gz++)
                for (int gx = -5; gx <= 5; gx++)
                {
                    float x = gx * 128 + (float)rng.Gauss(9), z = gz * 92 + (float)rng.Gauss(7), r = Mathf.Sqrt(x * x + z * z);
                    if (r > 760 || rng.Chance(0.16)) continue;
                    bool tall = rng.Chance(r < 380 ? 0.5 : 0.2); int floors = tall ? 9 : 5, sections = rng.Int(2, tall ? 4 : 5), kind = rng.Int(0, 2);
                    GameObject b = MeshFactory.Spawn($"block{floors}_{sections}_{kind}", () => SceneryModels.Block(floors, sections, kind), transform);
                    Vector3 at = Ground(c.x + x, c.z + z); at.y -= 1; b.transform.position = at;
                    b.transform.rotation = Quaternion.Euler(0, 12 + (rng.Chance(0.3) ? 90 : 0) + (float)rng.Gauss(1.5), 0);
                }
        }

        public void Sync()
        {
            antenna.localRotation = Quaternion.Euler(0, (float)world.Board.Sweep - 40, 0);
            foreach (LauncherView v in allies) v.Sync();
            foreach (Objective o in world.Objectives)
            {
                if (o.Health >= shown[o]) continue;
                shown[o] = o.Health;
                Vector2 d = Random.insideUnitCircle * (float)o.Radius * 0.5f;
                fx.AddPlume(Ground((float)o.Pos.x + d.x, (float)o.Pos.z + d.y) + Vector3.up * 6, 5, 12, 240, false);
            }
        }
    }
}
