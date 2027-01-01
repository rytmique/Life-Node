using System;

namespace BukSim.Core
{
    public enum Identity { Unknown, Enemy, Friend }

    /// <summary>Повітряна ціль: рухається за простими правилами «лети до точки».</summary>
    public sealed class AirTarget
    {
        public readonly int Id;
        public readonly TargetType Type;
        public Vec3 Pos, Dir;
        public double Speed;
        public bool Alive = true;
        /// <summary>Збита й падає (ще видно в небі).</summary>
        public bool Falling;
        public double FallTime;
        /// <summary>Вийшла з бою: долетіла, втекла або впала.</summary>
        public bool Gone;
        public Identity Identity = Identity.Unknown;
        public Objective Goal;
        public Vec3 Waypoint;
        public bool Leaving, Blinded;
        public int BombsLeft = 2;
        public double Timer, Age;
        public bool Evading;
        /// <summary>Крен для моделі, градуси.</summary>
        public double Bank;

        public AirTarget(int id, TargetType type, Vec3 pos, Vec3 dir)
        {
            Id = id; Type = type; Pos = pos; Dir = dir.Normalized; Speed = type.Speed;
        }

        public string Label => "Ц-" + Id.ToString("00");
        public Vec3 Velocity => Dir * Speed;
        public bool InFight => Alive && !Gone;

        public void Step(GameWorld w, double dt)
        {
            Age += dt;
            if (Falling) { Fall(w, dt); return; }
            if (!InFight) return;

            switch (Type.Behaviour)
            {
                case Behaviour.Strike: Strike(w, dt); break;
                case Behaviour.Bomber: Bomb(w, dt); break;
                case Behaviour.Recon: Recon(w, dt); break;
                case Behaviour.Hunter: Hunt(w, dt); break;
                default: Cruise(w, dt, Waypoint); break;
            }

            if (Pos.Horizontal > GameWorld.EdgeMeters && (Leaving || Type.Behaviour == Behaviour.Transit || Age > 30) && Vec3.Dot(Pos, Dir) > 0)
                w.TargetEscaped(this);
        }

        private void Strike(GameWorld w, double dt)
        {
            if (Goal == null) { Leaving = true; Cruise(w, dt, Dir * 1e6); return; }
            Vec3 to = Goal.Pos - Pos;
            if (Blinded)
            {
                // радар вимкнули: ракета летить у порожнє поле
                Steer(Waypoint - Pos, dt, 1);
                Move(dt);
                if (w.Terrain.Agl(Pos) < 4) w.TargetCrashed(this);
                return;
            }
            double diveAt = Type.HugsGround ? 900 + Speed * 3 : Math.Max(Pos.y * 1.6, 2500);
            if (to.Horizontal < diveAt) { Steer(to, dt, 3); Move(dt); }
            else Cruise(w, dt, Goal.Pos);

            if (to.Magnitude < 22 + Speed * dt * 1.5 || (to.Horizontal < 300 && w.Terrain.Agl(Pos) < 3)) w.TargetReachedGoal(this);
            else if (w.Terrain.Agl(Pos) < 2 && to.Horizontal >= 300) Pos.y = w.Terrain.Height(Pos.x, Pos.z) + 25;
        }

        private void Bomb(GameWorld w, double dt)
        {
            if (Leaving || Goal == null) { Leaving = true; Cruise(w, dt, Waypoint); return; }
            Cruise(w, dt, Goal.Pos);
            if ((Goal.Pos - Pos).Horizontal > 21000) return;
            Timer -= dt;
            if (Timer > 0) return;
            if (BombsLeft-- > 0) { Timer = 1.6; w.DropBomb(this); }
            else { Leaving = true; Waypoint = new Vec3(Pos.x * 8, 0, Pos.z * 8); }
        }

        private void Recon(GameWorld w, double dt)
        {
            Timer += dt;
            if (!Leaving && Timer > 260) { Leaving = true; Waypoint = new Vec3(Pos.x * 12, 0, Pos.z * 12); }
            if (!Leaving)
            {
                // кружляє над районом
                double a = Timer * 0.011 + Id;
                Waypoint = new Vec3(Math.Sin(a) * 9500, 0, Math.Cos(a) * 9500);
            }
            Cruise(w, dt, Waypoint);
        }

        private void Hunt(GameWorld w, double dt)
        {
            if (Leaving) { Cruise(w, dt, Waypoint); return; }
            double d = Pos.Horizontal;
            // тримається на межі й чекає, поки радар світить
            if (d > 30000) Cruise(w, dt, Vec3.Zero);
            else
            {
                double a = (Pos.Azimuth + 18) * MathEx.Deg2Rad;
                Cruise(w, dt, new Vec3(Math.Sin(a) * 29000, 0, Math.Cos(a) * 29000));
            }
            if (d > 33000) return;
            Timer += w.Player.RadarOn ? dt : -dt * 0.5;
            if (Timer < 0) Timer = 0;
            if (Timer < 14) return;
            Timer = 0;
            w.LaunchSeeker(this);
            if (--BombsLeft <= 0) { Leaving = true; Waypoint = new Vec3(Pos.x * 8, 0, Pos.z * 8); }
        }

        private void Cruise(GameWorld w, double dt, Vec3 point)
        {
            Vec3 flat = point - Pos; flat.y = 0;
            if (flat.Horizontal < 1) flat = new Vec3(Dir.x, 0, Dir.z);
            flat = flat.Normalized;
            if (Evading)
            {
                double s = Math.Sin(Age * 1.5) > 0 ? 1 : -1;
                flat = Vec3.FromAngles(flat.Azimuth + 70 * s, 0);
            }
            double wantY = Type.Altitude;
            if (Type.HugsGround)
            {
                double ahead = Math.Max(
                    w.Terrain.Height(Pos.x, Pos.z),
                    w.Terrain.Height(Pos.x + Dir.x * Speed * 3, Pos.z + Dir.z * Speed * 3));
                wantY += ahead;
            }
            if (Evading) wantY -= Type.HugsGround ? 0 : 1500;
            double climb = MathEx.Clamp((wantY - Pos.y) / Math.Max(Speed * 5, 60), -0.45, 0.45);
            flat.y = climb;
            Steer(flat, dt, Evading ? 2.2 : 1);
            Move(dt);
        }

        private void Steer(Vec3 want, double dt, double boost)
        {
            double before = Dir.Azimuth;
            Dir = Vec3.RotateTowards(Dir, want.Normalized, Type.TurnRate * boost * MathEx.Deg2Rad * dt);
            double rate = MathEx.DeltaAngle(Dir.Azimuth, before) / Math.Max(dt, 1e-4);
            Bank = MathEx.Lerp(Bank, MathEx.Clamp(-rate * 6, -65, 65), Math.Min(1, dt * 1.6));
        }

        private void Move(double dt) => Pos += Dir * (Speed * dt);

        private void Fall(GameWorld w, double dt)
        {
            FallTime += dt;
            Speed = Math.Max(Speed - 12 * dt, 55);
            Dir = Vec3.RotateTowards(Dir, new Vec3(Dir.x * 0.3, -1, Dir.z * 0.3).Normalized, 16 * MathEx.Deg2Rad * dt);
            Bank += 190 * dt;
            Move(dt);
            if (w.Terrain.Agl(Pos) < 2) w.TargetCrashed(this);
        }
    }

    /// <summary>Об'єкт, який треба вберегти.</summary>
    public sealed class Objective
    {
        public string Id, Name;
        public Vec3 Pos;
        public double Health = 100;
        /// <summary>Радіус, у якому розкидаються влучання, м.</summary>
        public double Radius = 120;
        public bool Alive => Health > 0;
        /// <summary>Втрата об'єкта завершує місію.</summary>
        public bool Vital;
    }
}
