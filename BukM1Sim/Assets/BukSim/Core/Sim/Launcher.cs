using System;

namespace BukSim.Core
{
    /// <summary>Пускова установка: башта, чотири ракети, перезарядка. Спільна для гравця і союзників.</summary>
    public class Launcher
    {
        public const int Rails = 4;
        public const double MinRange = 3000, MaxRange = 35000;
        public const double ReloadSeconds = 45, ShotGap = 2.2;

        public readonly string Name;
        public readonly Vec3 Pos;
        public double TurretAz, ArmPitch;
        public double WantAz, WantPitch;
        public double TurretSpeed = 28;
        public readonly bool[] Loaded = { true, true, true, true };
        public double ReloadLeft, GapLeft;
        public double Health = 100;
        public AirTarget Target;

        public Launcher(string name, Vec3 pos, double az)
        {
            Name = name; Pos = pos; TurretAz = WantAz = az;
        }

        public bool Alive => Health > 0;
        public bool Reloading => ReloadLeft > 0;
        public int Ready { get { int n = 0; foreach (bool b in Loaded) if (b) n++; return n; } }

        public double RangeTo(AirTarget t) => Vec3.Distance(Pos, t.Pos);
        public bool InZone(AirTarget t) { double r = RangeTo(t); return r >= MinRange && r <= MaxRange; }

        public virtual void Step(GameWorld w, double dt)
        {
            if (!Alive) return;
            TurretAz = MathEx.MoveTowardsAngle(TurretAz, WantAz, TurretSpeed * dt);
            ArmPitch = MathEx.MoveTowards(ArmPitch, WantPitch, 14 * dt);
            if (GapLeft > 0) GapLeft -= dt;
            if (ReloadLeft > 0)
            {
                ReloadLeft -= dt;
                if (ReloadLeft <= 0)
                {
                    ReloadLeft = 0;
                    for (int i = 0; i < Rails; i++) Loaded[i] = true;
                    w.Emit(EventKind.Reloaded, Pos, Name + ": ракети на місці", this is PlayerStation ? "reloaded" : null);
                }
            }
        }

        public bool StartReload(GameWorld w)
        {
            if (Reloading || Ready == Rails || !Alive) return false;
            for (int i = 0; i < Rails; i++) Loaded[i] = false;
            ReloadLeft = ReloadSeconds;
            w.Emit(EventKind.Info, Pos, Name + ": перезаряджаємо, " + (int)ReloadSeconds + " с", this is PlayerStation ? "reloading" : null);
            return true;
        }

        /// <summary>Розміри напрямних, спільні з 3D-моделлю (TelarModel).</summary>
        public const double PivotUp = 2.95, PivotBack = 1.6, MissileAhead = 2.2, MissileUp = 0.36, RailStep = 0.62;

        /// <summary>Де стоїть ракета на напрямній і куди дивиться.</summary>
        public void RailPose(int rail, out Vec3 pos, out Vec3 dir)
        {
            dir = Vec3.FromAngles(TurretAz, ArmPitch);
            Vec3 forward = Vec3.FromAngles(TurretAz, 0), right = Vec3.FromAngles(TurretAz + 90, 0), up = Vec3.Cross(dir, right);
            pos = Pos + new Vec3(0, PivotUp, 0) - forward * PivotBack + dir * MissileAhead + up * MissileUp + right * ((rail - 1.5) * RailStep);
        }

        protected Missile Shoot(GameWorld w, AirTarget target)
        {
            int rail = Array.IndexOf(Loaded, true);
            if (rail < 0) return null;
            Loaded[rail] = false;
            GapLeft = ShotGap;
            RailPose(rail, out Vec3 p, out Vec3 d);
            return w.SpawnMissile(this, target, rail, p, d);
        }

        protected void AimAt(AirTarget t)
        {
            Vec3 to = t.Pos - Pos;
            WantAz = to.Azimuth;
            WantPitch = MathEx.Clamp(to.Elevation + 14, 18, 62);
        }
    }

    /// <summary>Союзна установка: стріляє по цілі, яку призначив гравець на планшеті КП.</summary>
    public sealed class AllyLauncher : Launcher
    {
        private double think;

        public AllyLauncher(string name, Vec3 pos, double az) : base(name, pos, az) { }

        public override void Step(GameWorld w, double dt)
        {
            base.Step(w, dt);
            if (!Alive) return;
            if (Ready == 0 && !Reloading) StartReload(w);
            if (Target != null && !Target.InFight) { Target = null; WantPitch = 0; }
            if (Target == null) return;
            AimAt(Target);
            think -= dt;
            if (think > 0 || GapLeft > 0 || Ready == 0 || !InZone(Target)) return;
            if (Math.Abs(MathEx.DeltaAngle(WantAz, TurretAz)) > 4 || ArmPitch < WantPitch - 6) return;
            if (w.MissilesAt(Target) > 0) return;
            think = 3;
            Shoot(w, Target);
            w.Emit(EventKind.Info, Pos, Name + ": пуск по " + Target.Label, "ally_launch");
        }

        public bool Assign(GameWorld w, AirTarget t)
        {
            if (!Alive || t == null) return false;
            Target = t; think = 1.5;
            w.Emit(EventKind.Info, Pos, Name + ": прийняв " + t.Label, "ally_ack");
            return true;
        }
    }
}
