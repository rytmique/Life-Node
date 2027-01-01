using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    public sealed class Spawn
    {
        public double Time, Azimuth, RangeKm, Spread = 4, PassAzimuth = double.NaN;
        public string Type, Goal, Announce, Voice;
        public int Count = 1;
    }

    public enum Weather { Clear, Cloudy, Overcast }

    public sealed class Mission
    {
        public string Id, Title, Brief, WinText = "Усі цілі закрито. Гарна робота.";
        /// <summary>Година доби, 0..24: сонце, зорі, колір неба.</summary>
        public double Hour = 12;
        public Weather Weather = Weather.Cloudy;
        public double StartAzimuth = 30, HitFactor = 1;
        public bool Allies, Endless, Tutorial;
        public List<Spawn> Spawns = new List<Spawn>();
    }

    public static class Missions
    {
        public static readonly List<Mission> All = Build();

        private static Spawn S(double t, string type, int n, double az, double km, string goal, string say = null, string voice = "new_targets", double spread = 4) =>
            new Spawn { Time = t, Type = type, Count = n, Azimuth = az, RangeKm = km, Goal = goal, Announce = say, Voice = say == null ? null : voice, Spread = spread };

        private static List<Mission> Build()
        {
            var list = new List<Mission>();

            list.Add(new Mission
            {
                Id = "training", Title = "Полігон", Hour = 10.5, Weather = Weather.Clear, Tutorial = true, HitFactor = 1.3, StartAzimuth = 20,
                Brief = "Навчальний день. Увімкнеш установку, знайдеш дві мішені й зіб'єш їх. Підказки підуть по кроках, поспішати нікуди.",
                WinText = "Мішені збито. До роботи готовий.",
                Spawns = { S(20, "recon", 1, 28, 27, null), S(95, "shahed", 1, 12, 24, "substation") }
            });
            list.Add(new Mission
            {
                Id = "night_drones", Title = "Нічні шахеди", Hour = 2.3, Weather = Weather.Clear, StartAzimuth = 40,
                Brief = "Ніч, група шахедів іде на підстанцію і ТЕЦ. Летять низько й повільно. Ракет у тебе чотири, далі перезарядка 45 секунд, тож рахуй.",
                Spawns =
                {
                    S(6, "shahed", 3, 42, 30, "substation", "Шахеди з північного сходу"),
                    S(95, "shahed", 3, 335, 31, "plant", "Ще група, північний захід"),
                    S(210, "shahed", 2, 75, 29, "city", "Двоє обходять зі сходу")
                }
            });
            list.Add(new Mission
            {
                Id = "friends", Title = "Свій чи чужий", Hour = 17.8, Weather = Weather.Cloudy, StartAzimuth = 10,
                Brief = "У небі й наші, й чужі. Перед кожним пуском тисни «Запит». Зіб'єш свого, і місії кінець.",
                Spawns =
                {
                    new Spawn { Time = 5, Type = "friend_cargo", Azimuth = 300, RangeKm = 46, PassAzimuth = 110 },
                    S(14, "recon", 1, 22, 30, null, "Розвідник над районом"),
                    new Spawn { Time = 40, Type = "friend_jet", Count = 2, Azimuth = 190, RangeKm = 40, PassAzimuth = 15, Announce = "Пара наших піде на північ", Voice = "friends_air" },
                    S(70, "bomber", 1, 18, 60, "city", "Швидка ціль з півночі"),
                    new Spawn { Time = 130, Type = "friend_jet", Azimuth = 20, RangeKm = 52, PassAzimuth = 200 },
                    S(150, "cruise", 2, 50, 42, "plant", "Крилаті ракети!")
                }
            });
            list.Add(new Mission
            {
                Id = "cruise", Title = "Крилаті на світанку", Hour = 5.6, Weather = Weather.Cloudy, StartAzimuth = 60,
                Brief = "Крилаті ракети йдуть над самим полем. На екрані з'являться пізно, долетять швидко. Повертай башту назустріч і не тягни.",
                Spawns =
                {
                    S(8, "cruise", 2, 62, 46, "plant", "Крилаті ракети зі сходу"),
                    S(75, "cruise", 2, 20, 46, "city", "Ще дві, з півночі"),
                    S(165, "cruise", 3, 340, 48, "substation", "Три ракети, північний захід")
                }
            });
            list.Add(new Mission
            {
                Id = "hunter", Title = "Полювання на радар", Hour = 13.2, Weather = Weather.Clear, StartAzimuth = 30,
                Brief = "Мисливець чекає, поки ти світиш. Довго тримаєш радар увімкненим, і він пускає ракету. Почув «вимикай», вимикай радар і чекай.",
                Spawns =
                {
                    S(6, "hunter", 1, 32, 58, null, "Мисливець на підході"),
                    S(60, "shahed", 2, 350, 30, "plant", "Шахеди під прикриттям"),
                    S(150, "hunter", 1, 65, 58, null, "Ще один мисливець"),
                    S(190, "cruise", 2, 15, 44, "city", "Крилаті ракети!")
                }
            });
            list.Add(new Mission
            {
                Id = "bombers", Title = "Бомбардувальники", Hour = 15.5, Weather = Weather.Overcast, StartAzimuth = 15, Allies = true,
                Brief = "Бомбардувальники йдуть високо й скидають бомби здалеку. Тепер з тобою ще дві установки: признач їм цілі на планшеті КП (F2).",
                Spawns =
                {
                    S(5, "bomber", 2, 12, 62, "city", "Пара бомбардувальників", "new_targets", 9),
                    S(100, "bomber", 2, 50, 62, "plant", "Друга пара, зі сходу", "new_targets", 9),
                    S(140, "helicopter", 2, 330, 20, "plant", "Вертольоти, дуже низько!"),
                    S(200, "bomber", 1, 340, 62, "substation", "Ще один, північний захід")
                }
            });
            list.Add(new Mission
            {
                Id = "massive", Title = "Масований удар", Hour = 4.2, Weather = Weather.Cloudy, StartAzimuth = 25, Allies = true,
                Brief = "Усе одразу: шахеди, крилаті, бомбардувальники, мисливець. Роздавай цілі сусідам, сам бери найшвидше.",
                Spawns =
                {
                    S(5, "shahed", 4, 35, 31, "substation", "Шахеди, чотири штуки"),
                    S(60, "cruise", 3, 10, 48, "plant", "Крилаті ракети!"),
                    S(85, "hunter", 1, 55, 60, null, "Мисливець у повітрі"),
                    new Spawn { Time = 110, Type = "friend_jet", Count = 2, Azimuth = 200, RangeKm = 40, PassAzimuth = 30, Announce = "Наша пара в повітрі", Voice = "friends_air" },
                    S(150, "bomber", 2, 345, 62, "city", "Бомбардувальники", "new_targets", 8),
                    S(200, "cruise", 3, 70, 48, "city", "Ще ракети, зі сходу"),
                    S(240, "shahed", 4, 320, 31, "plant", "Шахеди з півночі")
                }
            });
            list.Add(new Mission
            {
                Id = "endless", Title = "Нескінченна зміна", Hour = 20.3, Weather = Weather.Cloudy, StartAzimuth = 30, Allies = true, Endless = true,
                Brief = "Хвиля за хвилею, кожна важча. Тримайся, поки стоять ТЕЦ і місто. Рахується найкращий результат."
            });
            return list;
        }

        public static List<Spawn> EndlessWave(int n, Rng rng)
        {
            var list = new List<Spawn>();
            double budget = 2 + n * 0.9;
            double az = rng.Range(-60, 80);
            while (budget > 0 && list.Count < 6)
            {
                double roll = rng.Value, side = az + rng.Gauss(25);
                if (roll < 0.42 || n < 2) { int c = rng.Int(1, 4); list.Add(S(0, "shahed", c, side, 31, null)); budget -= c * 0.8; }
                else if (roll < 0.68) { int c = rng.Int(1, 3); list.Add(S(0, "cruise", c, side, 46, null)); budget -= c * 1.5; }
                else if (roll < 0.80) { list.Add(S(0, "recon", 1, side, 31, null)); budget -= 1; }
                else if (roll < 0.90 && n > 2) { list.Add(S(0, "bomber", 1, side, 62, null)); budget -= 2.5; }
                else if (n > 3) { list.Add(S(0, "hunter", 1, side, 58, null)); budget -= 2.5; }
                else budget -= 0.5;
            }
            if (rng.Chance(0.35)) list.Add(new Spawn { Type = "friend_jet", Count = 1, Azimuth = rng.Range(0, 360), RangeKm = 45 });
            return list;
        }
    }
}
