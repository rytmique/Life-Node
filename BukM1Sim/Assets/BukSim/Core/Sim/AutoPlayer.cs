using System;

namespace BukSim.Core
{
    /// <summary>Бот, що грає за гравця: для автотестів і для «живого» тла в меню.</summary>
    public sealed class AutoPlayer
    {
        private double wait, quiet;

        public void Step(GameWorld w, double dt)
        {
            PlayerStation p = w.Player;
            if (!p.Alive || w.Outcome != Outcome.Running) return;
            wait -= dt;

            bool seeker = false;
            foreach (AirTarget t in w.Targets) if (t.InFight && t.Goal != null && t.Goal.Id == "player" && !t.Blinded) seeker = true;
            if (seeker) quiet = 9;
            quiet -= dt;

            foreach (Sw s in new[] { Sw.Generator, Sw.Screens, Sw.Drive, Sw.Radar })
            {
                bool want = s != Sw.Radar || quiet <= 0;
                if (p.Switches[(int)s] != want && (s == Sw.Generator || p.On(Sw.Generator))) p.Toggle(w, s);
            }

            foreach (AllyLauncher a in w.Allies)
                if (a.Alive && a.Target == null && a.Ready > 0)
                {
                    AirTarget t = Best(w, a, x => w.MissilesAt(x) == 0 && x != p.Locked && !Taken(w, x));
                    if (t != null) a.Assign(w, t);
                }

            if (p.Ready == 0) { p.StartReload(w); }
            AirTarget best = Best(w, p, x => !Taken(w, x));
            p.HoldAsk = p.HoldLock = false; p.TurnInput = 0;
            if (best == null || !p.RadarOn) return;

            if (p.Locked != null)
            {
                if (p.Locked.Identity == Identity.Friend) { p.DropLock(w); return; }
                if (wait <= 0 && p.WhyNot() == null && w.MissilesAt(p.Locked) == 0) { p.Fire(w); wait = 2.5; }
                return;
            }
            double rel = MathEx.DeltaAngle((best.Pos - p.Pos).Azimuth, p.TurretAz);
            if (Math.Abs(rel) > 30) p.TurnInput = Math.Sign(rel);
            if (p.Screen.Find(best) == null) return;
            p.Selected = best;
            if (best.Identity == Identity.Unknown) p.HoldAsk = true;
            else if (best.Identity == Identity.Enemy) p.HoldLock = true;
        }

        private static bool Taken(GameWorld w, AirTarget t)
        {
            foreach (AllyLauncher a in w.Allies) if (a.Target == t) return true;
            return false;
        }

        private static AirTarget Best(GameWorld w, Launcher l, Predicate<AirTarget> ok)
        {
            AirTarget best = null; double bestScore = 1e9;
            foreach (AirTarget t in w.Targets)
            {
                if (!t.InFight || t.Identity == Identity.Friend || (l is AllyLauncher && t.Type.Side == Side.Friend) || t.Blinded) continue;
                double r = l.RangeTo(t);
                if (r > 42000 || r > t.Type.SeeKm * 900 || !ok(t)) continue;
                double eta = (t.Goal != null ? Vec3.Distance(t.Goal.Pos, t.Pos) : r) / t.Type.Speed;
                if (eta < bestScore) { bestScore = eta; best = t; }
            }
            return best;
        }
    }
}
