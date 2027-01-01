using System.Collections.Generic;

namespace BukSim.Core
{
    public enum Side { Enemy, Friend }

    public enum Behaviour
    {
        /// <summary>Летить до об'єкта і вибухає на ньому.</summary>
        Strike,
        /// <summary>Підлітає, скидає бомби, йде додому.</summary>
        Bomber,
        /// <summary>Літає над районом і псує рахунок, поки живий.</summary>
        Recon,
        /// <summary>Полює на ввімкнений радар гравця.</summary>
        Hunter,
        /// <summary>Просто пролітає повз.</summary>
        Transit
    }

    /// <summary>Картка цілі. Усі числа ігрові, підібрані під баланс.</summary>
    public sealed class TargetType
    {
        public string Id, Name, Model;
        public Side Side = Side.Enemy;
        public Behaviour Behaviour;
        /// <summary>Швидкість, м/с.</summary>
        public double Speed;
        /// <summary>Висота польоту, м.</summary>
        public double Altitude;
        /// <summary>Тримається рельєфу (висота рахується від землі).</summary>
        public bool HugsGround;
        /// <summary>З якої відстані її видно на екрані, км.</summary>
        public double SeeKm;
        /// <summary>Базовий шанс влучання однієї ракети.</summary>
        public double HitChance;
        /// <summary>Скільки здоров'я знімає з об'єкта.</summary>
        public double Damage;
        public int Score;
        /// <summary>Поворот, градусів за секунду.</summary>
        public double TurnRate = 6;
        /// <summary>Маневрує, коли ракета близько.</summary>
        public bool Evades;
        /// <summary>Малює на екрані фальшиві позначки.</summary>
        public bool Jams;
        /// <summary>Довжина моделі, м.</summary>
        public double Length = 10;
    }

    public static class TargetTypes
    {
        private static readonly Dictionary<string, TargetType> all = new Dictionary<string, TargetType>();

        public static TargetType Get(string id) => all[id];
        public static IEnumerable<TargetType> All => all.Values;

        private static void Add(TargetType t) { all[t.Id] = t; }

        static TargetTypes()
        {
            Add(new TargetType { Id = "shahed", Name = "Шахед", Model = "shahed", Behaviour = Behaviour.Strike, Speed = 62, Altitude = 420, HugsGround = true, SeeKm = 34, HitChance = 0.82, Damage = 14, Score = 60, TurnRate = 10, Length = 3.5 });
            Add(new TargetType { Id = "cruise", Name = "Крилата ракета", Model = "cruise", Behaviour = Behaviour.Strike, Speed = 235, Altitude = 95, HugsGround = true, SeeKm = 30, HitChance = 0.68, Damage = 34, Score = 150, TurnRate = 9, Length = 7.4 });
            Add(new TargetType { Id = "recon", Name = "Розвідник", Model = "recon", Behaviour = Behaviour.Recon, Speed = 42, Altitude = 2600, SeeKm = 32, HitChance = 0.8, Score = 90, TurnRate = 12, Length = 3.1 });
            Add(new TargetType { Id = "bomber", Name = "Бомбардувальник", Model = "bomber", Behaviour = Behaviour.Bomber, Speed = 270, Altitude = 8200, SeeKm = 60, HitChance = 0.78, Score = 400, TurnRate = 5, Evades = true, Jams = true, Length = 23.3 });
            Add(new TargetType { Id = "hunter", Name = "Мисливець на радари", Model = "fighter", Behaviour = Behaviour.Hunter, Speed = 300, Altitude = 7000, SeeKm = 58, HitChance = 0.7, Score = 350, TurnRate = 8, Evades = true, Jams = true, Length = 21.9 });
            Add(new TargetType { Id = "helicopter", Name = "Ударний вертоліт", Model = "helicopter", Behaviour = Behaviour.Strike, Speed = 72, Altitude = 60, HugsGround = true, SeeKm = 18, HitChance = 0.65, Damage = 30, Score = 220, TurnRate = 18, Evades = true, Length = 14 });
            Add(new TargetType { Id = "bomb", Name = "Планерна бомба", Model = "bomb", Behaviour = Behaviour.Strike, Speed = 240, Altitude = 7600, SeeKm = 24, HitChance = 0.5, Damage = 30, Score = 120, TurnRate = 4, Length = 3.3 });
            Add(new TargetType { Id = "seeker", Name = "Ракета по радару", Model = "seeker", Behaviour = Behaviour.Strike, Speed = 560, Altitude = 7000, SeeKm = 36, HitChance = 0.4, Damage = 100, Score = 200, TurnRate = 14, Length = 4.7 });
            Add(new TargetType { Id = "friend_jet", Name = "Наш винищувач", Model = "friend_jet", Side = Side.Friend, Behaviour = Behaviour.Transit, Speed = 250, Altitude = 4200, SeeKm = 55, HitChance = 0.8, Score = -800, TurnRate = 8, Length = 17.3 });
            Add(new TargetType { Id = "friend_cargo", Name = "Наш транспортник", Model = "friend_cargo", Side = Side.Friend, Behaviour = Behaviour.Transit, Speed = 130, Altitude = 3400, SeeKm = 60, HitChance = 0.95, Score = -1000, TurnRate = 4, Length = 24 });
        }
    }
}
