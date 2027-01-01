namespace BukSim.Core
{
    /// <summary>
    /// Ігрова ракета: розганяється, повертає до цілі, а чи влучила, вирішує кидок кубика з балансу.
    /// </summary>
    public sealed class Missile
    {
        public const double TopSpeed = 850, MaxLife = 62, TurnRate = 48;

        public readonly int Id;
        public readonly Launcher Owner;
        public readonly AirTarget Target;
        public readonly int Rail;
        public Vec3 Pos, Dir;
        public double Speed = 30, Age;
        public bool Gone;
        /// <summary>Втратила ціль і летить прямо.</summary>
        public bool Lost;
        private double lostTime;

        public Missile(int id, Launcher owner, AirTarget target, int rail, Vec3 pos, Vec3 dir)
        {
            Id = id; Owner = owner; Target = target; Rail = rail; Pos = pos; Dir = dir;
        }

        public bool Burning => Age < 14;

        public void Step(GameWorld w, double dt)
        {
            if (Gone) return;
            Age += dt;
            Speed = Burning ? MathEx.MoveTowards(Speed, TopSpeed, 230 * dt) : MathEx.MoveTowards(Speed, 420, 9 * dt);

            bool guided = Target.InFight && (!(Owner is PlayerStation p) || p.Locked == Target);
            if (!guided) { Lost = true; lostTime += dt; }
            else { Lost = false; lostTime = 0; }

            if (Age > 0.7 && !Lost)
            {
                // цілиться трохи на випередження, щоб траєкторія була гарною
                double eta = Vec3.Distance(Pos, Target.Pos) / System.Math.Max(Speed, 200);
                Vec3 aim = Target.Pos + Target.Velocity * (eta * 0.8);
                Dir = Vec3.RotateTowards(Dir, (aim - Pos).Normalized, TurnRate * MathEx.Smooth(0.7, 2.2, Age) * MathEx.Deg2Rad * dt);
            }
            Pos += Dir * (Speed * dt);

            if (!Lost && Vec3.Distance(Pos, Target.Pos) < 18 + Speed * dt) { w.ResolveHit(this); return; }
            if (Age > MaxLife || lostTime > 3.5 || (Age > 1 && w.Terrain.Agl(Pos) < 1)) w.MissileWasted(this);
        }
    }
}
