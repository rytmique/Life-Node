namespace BukSim.Core
{
    /// <summary>Підказка «що робити далі» за станом гри. Одна дія за раз.</summary>
    public static class Tutorial
    {
        public static string Hint(GameWorld w)
        {
            PlayerStation p = w.Player;
            if (!p.Alive || w.Outcome != Outcome.Running) return null;

            foreach (AirTarget t in w.Targets)
                if (t.InFight && !t.Blinded && t.Goal != null && t.Goal.Id == "player")
                    return p.Switches[(int)Sw.Radar] ? "Ракета летить на твій радар. Вимкни РАДАР (3)" : "Радар мовчить. Чекай, поки ракета загубить нас";

            if (!p.Switches[0]) return "Увімкни ГЕНЕРАТОР (1)";
            if (!p.On(Sw.Generator)) return "Генератор розкручується…";
            if (!p.Switches[1]) return "Увімкни ЕКРАНИ (2)";
            if (!p.Switches[3]) return "Увімкни привід: тумблер БАШТА (4)";
            if (!p.Switches[2]) return "Увімкни РАДАР (3)";
            if (!p.RadarOn) return "Радар прогрівається…";
            if (p.Reloading) return "Йде зарядка, " + (int)p.ReloadLeft + " с. Дивись на планшет, хто наступний";
            if (p.Ready == 0) return "Ракети скінчились. Перезарядись (R)";

            if (p.Locked != null)
            {
                if (p.Locked.Identity == Identity.Friend) return "Це свій. Зніми захват (X)";
                if (w.MissilesAt(p.Locked) > 0) return "Ракета в повітрі. Тримай захват, радар не вимикай. F4 покаже політ";
                if (p.Locked.Identity == Identity.Unknown) return "Спершу перевір: тримай ЗАПИТ (E)";
                if (p.RangeTo(p.Locked) > Launcher.MaxRange) return "Ціль задалеко. Чекай, поки зайде за пунктир 35 км";
                return p.WhyNot() == null ? "ПУСК! (Enter)" : "Башта наводиться…";
            }
            if (p.Selected != null)
            {
                if (p.Selected.Identity == Identity.Unknown) return "Тримай ЗАПИТ (E): свій чи чужий";
                if (p.Selected.Identity == Identity.Friend) return "Це свій, не чіпай. Вибери іншу ціль (Tab)";
                return "Чужий. Тримай ЗАХВАТ (Пробіл)";
            }
            foreach (Blip b in p.Screen.Blips) if (!b.Ghost && b.Target.InFight && b.Target.Identity != Identity.Friend) return "Є позначка на екрані. Вибери її: клік або Tab";

            AirTarget near = null; double best = 1e9;
            foreach (Blip b in w.Board.Blips)
                if (!b.Ghost && b.Target.InFight && b.Target.Identity != Identity.Friend && p.RangeTo(b.Target) < best) { best = p.RangeTo(b.Target); near = b.Target; }
            if (near == null) return "Поки чисто. Стеж за планшетом";
            double rel = MathEx.DeltaAngle((near.Pos - p.Pos).Azimuth, p.TurretAz);
            if (System.Math.Abs(rel) > RadarPicture.SectorHalf - 4) return rel > 0 ? "Ціль праворуч від сектора. Крути башту: D" : "Ціль ліворуч від сектора. Крути башту: A";
            return "Ціль попереду, ще задалеко для нашого екрана";
        }
    }
}
