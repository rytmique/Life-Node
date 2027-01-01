using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    public enum EventKind
    {
        Info, Denied, Switch, Locked, LockLost, Launch, Hit, Miss, Wasted, Impact, Crash,
        ObjectiveLost, Reloaded, Alarm, Identified, Escaped, Won, Lost
    }

    public sealed class SimEvent
    {
        public EventKind Kind;
        public Vec3 Pos;
        public string Text, Voice;
        public AirTarget Target;
        public Missile Missile;
        public double Time;
    }

    public enum Outcome { Running, Won, Lost }

    public sealed class Stats
    {
        public int Score, Kills, FriendKills, Shots, Leaked, Escaped;
        public double Accuracy => Shots == 0 ? 0 : (double)Kills / Shots;
    }

    /// <summary>Уся гра без графіки: крок за кроком, однаково для однакового зерна.</summary>
    public sealed class GameWorld
    {
        public const double EdgeMeters = 64000;

        public readonly TerrainField Terrain;
        public readonly Rng Rng;
        public readonly Mission Mission;
        public readonly PlayerStation Player;
        public readonly List<AllyLauncher> Allies = new List<AllyLauncher>();
        public readonly List<Objective> Objectives = new List<Objective>();
        public readonly List<AirTarget> Targets = new List<AirTarget>();
        public readonly List<Missile> Missiles = new List<Missile>();
        public readonly RadarPicture Board = new RadarPicture(true, 5, 1.0);
        public readonly Queue<SimEvent> Events = new Queue<SimEvent>();
        public readonly Stats Stats = new Stats();
        public Outcome Outcome = Outcome.Running;
        public string OutcomeReason = "";
        public double Time;
        public bool BoardOn = true;

        private readonly List<Spawn> pending = new List<Spawn>();
        private int nextTarget = 1, nextMissile = 1, endlessWave;
        private double endDelay, endlessTimer = 8;

        public GameWorld(Mission mission, ulong seed)
        {
            Mission = mission;
            Rng = new Rng(seed);
            Terrain = new TerrainField();
            Player = new PlayerStation(Ground(0, 0, 0), mission.StartAzimuth);
            AddObjective("plant", "ТЕЦ", -5200, -5400, 190, true);
            AddObjective("substation", "Підстанція", 4300, -3900, 90, false);
            AddObjective("city", "Місто", 1200, -9600, 900, true);
            if (mission.Allies)
            {
                Allies.Add(new AllyLauncher("СОУ-2", Ground(-7400, 900, 0), mission.StartAzimuth));
                Allies.Add(new AllyLauncher("СОУ-3", Ground(7800, 300, 0), mission.StartAzimuth));
            }
            pending.AddRange(mission.Spawns);
        }

        public Vec3 Ground(double x, double z, double up) => new Vec3(x, Terrain.Height(x, z) + up, z);

        private void AddObjective(string id, string name, double x, double z, double r, bool vital) =>
            Objectives.Add(new Objective { Id = id, Name = name, Pos = Ground(x, z, 8), Radius = r, Vital = vital });

        public Objective Find(string id)
        {
            foreach (Objective o in Objectives) if (o.Id == id) return o;
            return null;
        }

        public void Emit(EventKind kind, Vec3 pos, string text, string voice, AirTarget target = null, Missile missile = null) =>
            Events.Enqueue(new SimEvent { Kind = kind, Pos = pos, Text = text, Voice = voice, Target = target, Missile = missile, Time = Time });

        public void Step(double dt)
        {
            Time += dt;
            SpawnDue(dt);
            Player.Step(this, dt);
            foreach (AllyLauncher a in Allies) a.Step(this, dt);
            Board.Step(this, Vec3.Zero, 0, BoardOn, dt);

            for (int i = 0; i < Targets.Count; i++)
            {
                AirTarget t = Targets[i];
                t.Evading = t.Type.Evades && t.InFight && NearestMissile(t) < 7500;
                t.Step(this, dt);
            }
            for (int i = 0; i < Missiles.Count; i++) Missiles[i].Step(this, dt);
            Targets.RemoveAll(t => t.Gone);
            Missiles.RemoveAll(m => m.Gone);
            CheckOutcome(dt);
        }

        // ---------- хвилі ----------

        private void SpawnDue(double dt)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].Time > Time) continue;
                Spawn s = pending[i];
                pending.RemoveAt(i);
                Create(s);
            }
            if (!Mission.Endless || Outcome != Outcome.Running) return;
            endlessTimer -= dt;
            if (endlessTimer > 0) return;
            endlessWave++;
            endlessTimer = Math.Max(48, 100 - endlessWave * 3);
            foreach (Spawn s in Missions.EndlessWave(endlessWave, Rng)) Create(s);
            Emit(EventKind.Alarm, Vec3.Zero, "Хвиля " + endlessWave, "new_targets");
        }

        public int WaveNumber => endlessWave;

        private void Create(Spawn s)
        {
            TargetType type = TargetTypes.Get(s.Type);
            for (int i = 0; i < s.Count; i++)
            {
                double az = s.Azimuth + (i - (s.Count - 1) * 0.5) * s.Spread + Rng.Gauss(0.6);
                double r = s.RangeKm * 1000 + i * 900 + Rng.Range(-400, 400);
                Vec3 p = Vec3.FromAngles(az, 0, r);
                p.y = (type.HugsGround ? Terrain.Height(p.x, p.z) : 0) + type.Altitude + Rng.Range(-0.08, 0.08) * type.Altitude;
                AddTarget(type, p, PickGoal(s.Goal), s.PassAzimuth);
            }
            if (s.Announce != null) Emit(type.Side == Side.Friend ? EventKind.Info : EventKind.Alarm, Vec3.Zero, s.Announce, s.Voice);
        }

        private Objective PickGoal(string id)
        {
            Objective o = id == null ? null : Find(id);
            if (o != null && o.Alive) return o;
            var alive = Objectives.FindAll(q => q.Alive);
            return alive.Count == 0 ? null : alive[Rng.Int(0, alive.Count)];
        }

        private AirTarget AddTarget(TargetType type, Vec3 pos, Objective goal, double passAz = double.NaN)
        {
            Vec3 aim = goal != null ? goal.Pos : Vec3.Zero;
            var t = new AirTarget(nextTarget++, type, pos, new Vec3(aim.x - pos.x, 0, aim.z - pos.z)) { Goal = goal };
            if (type.Behaviour == Behaviour.Transit)
            {
                t.Waypoint = Vec3.FromAngles(double.IsNaN(passAz) ? pos.Azimuth + 180 : passAz, 0, 90000);
                t.Dir = new Vec3(t.Waypoint.x - pos.x, 0, t.Waypoint.z - pos.z).Normalized;
            }
            Targets.Add(t);
            return t;
        }

        public void DropBomb(AirTarget from)
        {
            AirTarget b = AddTarget(TargetTypes.Get("bomb"), from.Pos - new Vec3(0, 12, 0), from.Goal);
            b.Dir = from.Dir;
            if (from.BombsLeft == 1) Emit(EventKind.Alarm, from.Pos, "Скид бомб!", "bombs");
        }

        public void LaunchSeeker(AirTarget from)
        {
            AirTarget b = AddTarget(TargetTypes.Get("seeker"), from.Pos - new Vec3(0, 12, 0), null);
            b.Goal = new Objective { Id = "player", Name = "СОУ-1", Pos = Player.Pos, Radius = 10 };
            b.Dir = (Player.Pos - b.Pos).Normalized;
            Emit(EventKind.Alarm, from.Pos, "Ракета йде на наш радар! Вимикай!", "seeker");
        }

        // ---------- результати ----------

        private double NearestMissile(AirTarget t)
        {
            double best = 1e9;
            foreach (Missile m in Missiles) if (m.Target == t && !m.Gone) best = Math.Min(best, Vec3.Distance(m.Pos, t.Pos));
            return best;
        }

        public int MissilesAt(AirTarget t)
        {
            int n = 0;
            foreach (Missile m in Missiles) if (m.Target == t && !m.Gone && !m.Lost) n++;
            return n;
        }

        public Missile SpawnMissile(Launcher owner, AirTarget target, int rail, Vec3 pos, Vec3 dir)
        {
            var m = new Missile(nextMissile++, owner, target, rail, pos, dir);
            Missiles.Add(m);
            Stats.Shots++;
            Emit(EventKind.Launch, pos, null, null, target, m);
            return m;
        }

        public double HitChance(AirTarget t)
        {
            double c = t.Type.HitChance;
            if (t.Evading) c -= 0.08;
            return MathEx.Clamp(c * Mission.HitFactor, 0.05, 0.97);
        }

        public void ResolveHit(Missile m)
        {
            m.Gone = true;
            AirTarget t = m.Target;
            if (!Rng.Chance(HitChance(t)))
            {
                Emit(EventKind.Miss, m.Pos, t.Label + ": промах", m.Owner is PlayerStation ? "miss" : null, t, m);
                return;
            }
            t.Alive = false; t.Falling = true;
            if (t.Type.Length < 8 && Rng.Chance(0.6)) t.Gone = true; // дрібне розлітається в повітрі
            Stats.Score += t.Type.Score;
            if (t.Type.Side == Side.Friend)
            {
                Stats.FriendKills++;
                Emit(EventKind.Hit, t.Pos, "Збито свого!", "friend_down", t, m);
                Finish(Outcome.Lost, "Збито свій літак. Спершу «Запит», потім пуск.");
                return;
            }
            Stats.Kills++;
            Emit(EventKind.Hit, t.Pos, t.Label + ": ціль знищено, " + t.Type.Name.ToLowerInvariant(), "kill", t, m);
        }

        public void MissileWasted(Missile m)
        {
            m.Gone = true;
            Emit(EventKind.Wasted, m.Pos, m.Owner is PlayerStation ? "Ракета самоліквідувалась" : null, null, null, m);
        }

        public void Identify(AirTarget t)
        {
            t.Identity = t.Type.Side == Side.Friend ? Identity.Friend : Identity.Enemy;
            bool friend = t.Identity == Identity.Friend;
            Emit(EventKind.Identified, t.Pos, t.Label + (friend ? ": свій" : ": чужий"), friend ? "friend" : "foe", t);
        }

        public void TargetReachedGoal(AirTarget t)
        {
            t.Alive = false; t.Gone = true;
            if (t.Goal.Id == "player")
            {
                Emit(EventKind.Impact, t.Pos, "Пряме влучання в установку", null, t);
                Player.Health = 0;
                Finish(Outcome.Lost, "Ракета знайшла твій радар. Почув попередження: вимикай радар.");
                return;
            }
            Objective o = t.Goal;
            bool was = o.Alive;
            o.Health = Math.Max(0, o.Health - t.Type.Damage);
            Stats.Leaked++;
            Stats.Score -= 50;
            Emit(EventKind.Impact, t.Pos, "Влучання: " + o.Name.ToLowerInvariant(), "impact", t);
            if (!was || o.Alive) return;
            Stats.Score -= 300;
            Emit(EventKind.ObjectiveLost, o.Pos, "Втрачено: " + o.Name.ToLowerInvariant(), "objective_lost", t);
            if (o.Vital) Finish(Outcome.Lost, "Не вберегли об'єкт: " + o.Name.ToLowerInvariant() + ".");
        }

        public void TargetCrashed(AirTarget t)
        {
            t.Alive = false; t.Gone = true;
            Emit(EventKind.Crash, t.Pos, null, null, t);
        }

        public void TargetEscaped(AirTarget t)
        {
            t.Gone = true;
            if (t.Type.Side == Side.Friend) { Stats.Score += 50; return; }
            Stats.Escaped++;
            Emit(EventKind.Escaped, t.Pos, t.Label + ": вийшла із зони", null, t);
        }

        private void BlindSeekers()
        {
            foreach (AirTarget t in Targets)
            {
                if (t.Blinded || !t.InFight || t.Goal == null || t.Goal.Id != "player") continue;
                if (Player.Switches[(int)Sw.Radar]) continue;
                t.Timer += 1;
                if (t.Timer < 2) { continue; }
                t.Blinded = true;
                double a = Rng.Range(0, 360);
                t.Waypoint = Ground(Math.Sin(a) * Rng.Range(350, 700), Math.Cos(a) * Rng.Range(350, 700), 0);
                Emit(EventKind.Info, t.Pos, "Ракета втратила нас", "seeker_lost", t);
            }
        }

        private double blindTick;

        private void CheckOutcome(double dt)
        {
            blindTick += dt;
            if (blindTick > 0.5) { blindTick = 0; BlindSeekers(); }
            if (Outcome != Outcome.Running || Mission.Endless) return;
            if (pending.Count > 0) { endDelay = 0; return; }
            foreach (AirTarget t in Targets) if (t.InFight && t.Type.Side == Side.Enemy) { endDelay = 0; return; }
            endDelay += dt;
            if (endDelay > 4) Finish(Outcome.Won, Mission.WinText);
        }

        private void Finish(Outcome o, string reason)
        {
            if (Outcome != Outcome.Running) return;
            Outcome = o; OutcomeReason = reason;
            if (o == Outcome.Won)
            {
                foreach (Objective q in Objectives) Stats.Score += (int)(q.Health * 2);
                Emit(EventKind.Won, Vec3.Zero, "Небо чисте", "mission_won");
            }
            else Emit(EventKind.Lost, Vec3.Zero, reason, "mission_lost");
        }

        /// <summary>Зірки 0..3: вижив, вберіг об'єкти, не марнував ракет.</summary>
        public int Stars()
        {
            if (Outcome != Outcome.Won) return 0;
            int s = 1;
            bool whole = true;
            foreach (Objective o in Objectives) if (o.Health < 75) whole = false;
            if (whole) s++;
            if (Stats.Kills > 0 && Stats.Accuracy >= 0.55 && Stats.Escaped == 0) s++;
            return s;
        }
    }
}
