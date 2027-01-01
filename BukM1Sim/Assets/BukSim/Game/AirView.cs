using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Показує цілі й ракети між кроками симуляції плавно.</summary>
    public sealed class AirView : MonoBehaviour
    {
        private sealed class Body { public Transform T; public Vector3 Last; public float Carry; public Transform Flame; public bool Seen; public float Smoke; }

        private readonly Dictionary<AirTarget, Body> air = new Dictionary<AirTarget, Body>();
        private readonly Dictionary<Missile, Body> missiles = new Dictionary<Missile, Body>();
        private readonly List<object> gone = new List<object>();
        private GameWorld world;
        private Effects fx;

        public void Init(GameWorld w, Effects e) { world = w; fx = e; }

        public Vector3 PosOf(AirTarget t) => air.TryGetValue(t, out Body b) ? b.T.position : t.Pos.V();
        public Transform Of(Missile m) => m != null && missiles.TryGetValue(m, out Body b) ? b.T : null;

        public void Sync(float ahead)
        {
            foreach (Body b in air.Values) b.Seen = false;
            foreach (AirTarget t in world.Targets)
            {
                if (!air.TryGetValue(t, out Body b))
                {
                    string m = t.Type.Model;
                    b = new Body { T = MeshFactory.Spawn("air_" + m, () => AircraftModels.Build(m), transform).transform };
                    air[t] = b;
                }
                b.Seen = true;
                Vector3 d = t.Dir.V();
                b.T.position = (t.Pos + t.Velocity * ahead).V();
                b.T.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, (float)t.Bank);
                if (!t.Falling) continue;
                b.Smoke -= Time.deltaTime;
                if (b.Smoke <= 0) { b.Smoke = 0.045f; fx.BurnTrail(b.T.position, d * (float)t.Speed); }
            }
            Sweep(air);

            foreach (Body b in missiles.Values) b.Seen = false;
            foreach (Missile m in world.Missiles)
            {
                Vector3 d = m.Dir.V(), p = (m.Pos + m.Dir * (m.Speed * ahead)).V();
                if (!missiles.TryGetValue(m, out Body b))
                {
                    b = new Body { T = MeshFactory.Spawn("missile", VehicleModels.BukMissile, transform).transform, Last = p };
                    b.Flame = Effects.MakeFlame(b.T);
                    missiles[m] = b;
                }
                b.Seen = true;
                b.T.position = p; b.T.rotation = Quaternion.LookRotation(d);
                fx.RocketTrail(b.Last, p, d, (float)m.Speed, m.Burning, ref b.Carry);
                if (m.Burning && m.Age > 0.4) SkyController.I.Flash(0, p - d * 4, new Color(1, 0.7f, 0.4f) * 160, 160, 0.12f);
                if (b.Flame.gameObject.activeSelf != m.Burning) b.Flame.gameObject.SetActive(m.Burning);
                float f = Random.Range(0.85f, 1.2f); b.Flame.localScale = new Vector3(f, f, Random.Range(0.8f, 1.35f));
                b.Last = p;
            }
            Sweep(missiles);
        }

        private void Sweep<TKey>(Dictionary<TKey, Body> map)
        {
            gone.Clear();
            foreach (KeyValuePair<TKey, Body> p in map) if (!p.Value.Seen) gone.Add(p.Key);
            foreach (object k in gone) { Destroy(map[(TKey)k].T.gameObject); map.Remove((TKey)k); }
        }
    }
}
