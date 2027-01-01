using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    public enum Sw { Generator, Screens, Radar, Drive }

    /// <summary>Установка гравця: тумблери, екран, захват, пуск.</summary>
    public sealed class PlayerStation : Launcher
    {
        public readonly bool[] Switches = new bool[4];
        /// <summary>Готовність системи 0..1: після вмикання розганяється кілька секунд.</summary>
        public readonly double[] Ready01 = new double[4];
        private static readonly double[] spinUp = { 4.5, 2.5, 3.0, 1.5 };

        public readonly RadarPicture Screen = new RadarPicture(false, 2.4, 0.9);
        public AirTarget Selected, Locked;
        public double LockProgress, AskProgress;
        public const double LockSeconds = 1.6, AskSeconds = 1.2;
        public bool HoldLock, HoldAsk;
        /// <summary>-1 ліворуч, 1 праворуч.</summary>
        public double TurnInput;
        private double unseen;

        public PlayerStation(Vec3 pos, double az) : base("СОУ-1", pos, az) { TurretSpeed = 32; }

        public bool On(Sw s) => Ready01[(int)s] >= 1;
        public bool RadarOn => On(Sw.Radar);
        public bool ScreensOn => On(Sw.Screens);
        public int SalvoLeft => Ready;

        public void Toggle(GameWorld w, Sw s)
        {
            if (!Alive) return;
            int i = (int)s;
            if (!Switches[i] && s != Sw.Generator && !On(Sw.Generator))
            {
                w.Emit(EventKind.Denied, Pos, "Спершу увімкни генератор", "no_power");
                return;
            }
            Switches[i] = !Switches[i];
            w.Emit(EventKind.Switch, Pos, null, null);
            if (s == Sw.Radar && !Switches[i]) w.Emit(EventKind.Info, Pos, "Радар вимкнено, мовчимо", "radar_off");
        }

        public override void Step(GameWorld w, double dt)
        {
            bool radarBefore = RadarOn, genBefore = On(Sw.Generator);
            for (int i = 0; i < 4; i++)
            {
                bool want = Switches[i] && (i == 0 || Ready01[0] >= 1) && Alive;
                Ready01[i] = want ? Math.Min(1, Ready01[i] + dt / spinUp[i]) : 0;
                if (i > 0 && !Switches[0]) Switches[i] = false;
            }
            if (!genBefore && On(Sw.Generator)) w.Emit(EventKind.Info, Pos, "Живлення є", "power_on");
            if (!radarBefore && RadarOn) w.Emit(EventKind.Info, Pos, "Радар працює", "radar_on");

            bool drive = On(Sw.Drive);
            if (drive)
            {
                if (Locked != null) AimAt(Locked);
                else
                {
                    WantAz = MathEx.Wrap360(TurretAz + TurnInput * TurretSpeed * 0.9 * dt * 1.2);
                    WantPitch = Selected != null ? 18 : 0;
                }
            }
            else { WantAz = TurretAz; WantPitch = ArmPitch; }

            base.Step(w, dt);
            Screen.Step(w, Pos, TurretAz, RadarOn && Alive, dt);

            if (Selected != null && !Selected.InFight) Selected = null;
            if (Selected != null && Selected != Locked && Screen.Find(Selected) == null) Selected = null;
            StepAsk(w, dt);
            StepLock(w, dt);
        }

        private void StepAsk(GameWorld w, double dt)
        {
            if (!HoldAsk || Selected == null || !RadarOn) { AskProgress = 0; return; }
            if (Selected.Identity != Identity.Unknown) return;
            AskProgress += dt / AskSeconds;
            if (AskProgress < 1) return;
            AskProgress = 0;
            w.Identify(Selected);
        }

        private void StepLock(GameWorld w, double dt)
        {
            if (Locked != null)
            {
                bool seen = RadarOn && Locked.InFight && RangeTo(Locked) < Locked.Type.SeeKm * 1000;
                unseen = seen ? 0 : unseen + dt;
                if (!Locked.InFight) { Locked = null; LockProgress = 0; }
                else if (!RadarOn || unseen > 2) DropLock(w, true);
                return;
            }
            bool can = HoldLock && Selected != null && RadarOn && On(Sw.Drive);
            if (!can) { LockProgress = Math.Max(0, LockProgress - dt); return; }
            LockProgress += dt / (LockSeconds * (Selected.Type.Jams ? 1.6 : 1));
            if (LockProgress < 1) return;
            Locked = Selected; LockProgress = 1; unseen = 0;
            w.Emit(EventKind.Locked, Pos, "Є захват, " + Locked.Label, "locked");
        }

        public void DropLock(GameWorld w, bool forced = false)
        {
            if (Locked == null) return;
            Locked = null; LockProgress = 0;
            w.Emit(EventKind.LockLost, Pos, forced ? "Захват зірвано" : "Захват знято", forced ? "lock_lost" : null);
        }

        /// <summary>Вибрати наступну ціль на екрані (ближчі першими).</summary>
        public void SelectNext()
        {
            var seen = new List<AirTarget>();
            foreach (Blip b in Screen.Blips) if (!b.Ghost && b.Target.InFight) seen.Add(b.Target);
            if (seen.Count == 0) { Selected = null; return; }
            seen.Sort((a, b) => RangeTo(a).CompareTo(RangeTo(b)));
            int i = seen.IndexOf(Selected);
            Selected = seen[(i + 1) % seen.Count];
        }

        /// <summary>Вибрати найближчу до точки екрана ціль: зсув азимута в градусах і дальність.</summary>
        public AirTarget SelectAt(double relAz, double range)
        {
            AirTarget best = null; double bestD = 1;
            foreach (Blip b in Screen.Blips)
            {
                if (b.Ghost || !b.Target.InFight) continue;
                Vec3 d = b.Pos - Pos;
                double da = (MathEx.DeltaAngle(d.Azimuth, TurretAz) - relAz) / 5.0, dr = (d.Horizontal - range) / 4000.0;
                double m = da * da + dr * dr;
                if (m < bestD) { bestD = m; best = b.Target; }
            }
            if (best != null) Selected = best;
            return best;
        }

        public Missile Fire(GameWorld w)
        {
            string why = WhyNot();
            if (why != null) { w.Emit(EventKind.Denied, Pos, why, "denied"); return null; }
            Missile m = Shoot(w, Locked);
            w.Emit(EventKind.Info, Pos, "Пуск!", "launch");
            return m;
        }

        /// <summary>Чому зараз не можна стріляти. null = можна.</summary>
        public string WhyNot()
        {
            if (!Alive) return "Установку знищено";
            if (!On(Sw.Generator)) return "Нема живлення";
            if (Reloading) return "Йде перезарядка";
            if (Ready == 0) return "Ракет нема, перезарядись (R)";
            if (Locked == null || !Locked.InFight) return "Нема захвату";
            if (Locked.Identity == Identity.Friend) return "Це свій! Пуск заблоковано";
            if (RangeTo(Locked) > MaxRange) return "Задалеко, чекай";
            if (RangeTo(Locked) < MinRange) return "Заблизько";
            if (Math.Abs(MathEx.DeltaAngle(WantAz, TurretAz)) > 6 || ArmPitch < WantPitch - 5) return "Башта ще наводиться";
            if (GapLeft > 0) return "Секунду";
            return null;
        }
    }
}
