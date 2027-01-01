using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    /// <summary>Позначка на екрані. Згасає, поки промінь не пройде знову.</summary>
    public sealed class Blip
    {
        public AirTarget Target;
        public Vec3 Pos;
        public double Age;
        public bool Ghost;
        public int Hits;
        public readonly List<Vec3> Trail = new List<Vec3>();
    }

    /// <summary>
    /// Картинка на екрані: промінь біжить, цілі спалахують, коли він їх торкається.
    /// Правило гри просте: ціль видно, якщо вона ближче за свою відстань видимості.
    /// </summary>
    public sealed class RadarPicture
    {
        public readonly List<Blip> Blips = new List<Blip>();
        /// <summary>Повний круг (планшет КП) чи сектор попереду башти.</summary>
        public readonly bool Round;
        public readonly double Period, SeeFactor;
        public const double SectorHalf = 45;
        public const double FadeSeconds = 9;

        /// <summary>Положення променя: азимут для круга, зсув від центру для сектора.</summary>
        public double Sweep;
        private int dir = 1;
        private readonly Rng rng = new Rng(77);

        public RadarPicture(bool round, double period, double seeFactor)
        {
            Round = round; Period = period; SeeFactor = seeFactor;
            Sweep = round ? 0 : -SectorHalf;
        }

        public void Clear() => Blips.Clear();

        public Blip Find(AirTarget t)
        {
            foreach (Blip b in Blips) if (!b.Ghost && b.Target == t) return b;
            return null;
        }

        public void Step(GameWorld w, Vec3 origin, double centerAz, bool on, double dt)
        {
            for (int i = Blips.Count - 1; i >= 0; i--)
            {
                Blips[i].Age += dt;
                double keep = Blips[i].Ghost ? Period : FadeSeconds;
                if (Blips[i].Age > keep || (!Blips[i].Ghost && !Blips[i].Target.InFight && Blips[i].Age > 1.5)) Blips.RemoveAt(i);
            }
            if (!on) return;

            double before = Sweep;
            if (Round) Sweep = MathEx.Wrap360(Sweep + 360 / Period * dt);
            else
            {
                Sweep += dir * 2 * SectorHalf / Period * dt;
                if (Sweep > SectorHalf) { Sweep = SectorHalf; dir = -1; }
                if (Sweep < -SectorHalf) { Sweep = -SectorHalf; dir = 1; }
            }

            foreach (AirTarget t in w.Targets)
            {
                if (!t.InFight) continue;
                Vec3 d = t.Pos - origin;
                if (d.Magnitude > t.Type.SeeKm * 1000 * SeeFactor) continue;
                if (!Crossed(d.Azimuth, centerAz, before)) continue;
                Touch(t);
                if (t.Type.Jams && d.Magnitude > 16000) AddGhosts(t, origin);
            }
        }

        private bool Crossed(double az, double centerAz, double before)
        {
            if (Round)
            {
                double step = MathEx.Wrap360(Sweep - before);
                return MathEx.Wrap360(az - before) <= step;
            }
            double rel = MathEx.DeltaAngle(az, centerAz);
            return Math.Abs(rel) <= SectorHalf && rel >= Math.Min(before, Sweep) - 1e-6 && rel <= Math.Max(before, Sweep) + 1e-6;
        }

        private void Touch(AirTarget t)
        {
            Blip b = Find(t);
            if (b == null) { b = new Blip { Target = t }; Blips.Add(b); }
            else
            {
                b.Trail.Add(b.Pos);
                if (b.Trail.Count > 6) b.Trail.RemoveAt(0);
            }
            b.Pos = t.Pos + new Vec3(rng.Gauss(70), 0, rng.Gauss(70));
            b.Age = 0; b.Hits++;
        }

        private void AddGhosts(AirTarget t, Vec3 origin)
        {
            Vec3 d = t.Pos - origin;
            for (int i = 0; i < 2; i++)
            {
                if (!rng.Chance(0.7)) continue;
                Vec3 p = origin + Vec3.FromAngles(d.Azimuth + rng.Gauss(3.5), 0, rng.Range(0.45, 1.35) * d.Horizontal);
                p.y = t.Pos.y;
                Blips.Add(new Blip { Target = t, Pos = p, Ghost = true });
            }
        }
    }
}
