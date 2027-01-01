using System;

namespace BukSim.Core
{
    /// <summary>Розсуває підписи цілей, щоб не лягали один на одного.</summary>
    internal sealed class LabelSlots
    {
        private readonly System.Collections.Generic.List<double> used = new System.Collections.Generic.List<double>();
        public void Reset() => used.Clear();

        public double Place(double x, double y, double w, double h)
        {
            for (int guard = 0; guard < 8; guard++)
            {
                bool hit = false;
                for (int i = 0; i < used.Count; i += 2)
                    if (Math.Abs(used[i] - x) < w && Math.Abs(used[i + 1] - y) < h) { y = used[i + 1] + h; hit = true; }
                if (!hit) break;
            }
            used.Add(x); used.Add(y);
            return y;
        }
    }

    /// <summary>Екран наведення: по горизонталі напрямок від башти, по вертикалі дальність.</summary>
    public sealed class AimScreen
    {
        public const int Size = 768;
        public const double MaxRange = 60000;
        private const double L = 62, R = 744, T = 66, B = 642;

        public readonly GlowCanvas Px = new GlowCanvas(Size, Size);
        private readonly GlowCanvas grid = new GlowCanvas(Size, Size);
        private readonly BakedFont font;
        private readonly LabelSlots slots = new LabelSlots();

        public AimScreen(BakedFont font) { this.font = font; DrawGrid(); }

        public static double X(double relAz) => MathEx.Lerp(L, R, (relAz + RadarPicture.SectorHalf) / (2 * RadarPicture.SectorHalf));
        public static double Y(double range) => MathEx.Lerp(B, T, range / MaxRange);

        /// <summary>Клік по екрану (0..1 зліва-згори) у напрямок і дальність.</summary>
        public static bool Pick(double u, double v, out double relAz, out double range)
        {
            double x = u * Size, y = v * Size;
            relAz = ((x - L) / (R - L) * 2 - 1) * RadarPicture.SectorHalf;
            range = (B - y) / (B - T) * MaxRange;
            return x > L - 15 && x < R + 15 && y > T - 15 && y < B + 15;
        }

        private void DrawGrid()
        {
            grid.Ink = 0.16;
            for (int a = -45; a <= 45; a += 15) grid.Line(X(a), T, X(a), B, a == 0 ? 1.8 : 1.1);
            for (int km = 0; km <= 60; km += 10)
            {
                grid.Ink = 0.16; grid.Line(L, Y(km * 1000), R, Y(km * 1000), 1.1);
                grid.Ink = 0.5; grid.Text(font, km.ToString(), L - 10, Y(km * 1000) - 13, 20, Align.Right);
            }
            // зона пуску
            grid.Ink = 0.34;
            foreach (double r in new[] { Launcher.MinRange, Launcher.MaxRange })
                for (double x = L; x < R; x += 18) grid.Line(x, Y(r), x + 10, Y(r), 2);
            grid.Ink = 0.035; grid.Fill(L, Y(Launcher.MaxRange), R - L, Y(Launcher.MinRange) - Y(Launcher.MaxRange));
        }

        public void Draw(GameWorld w)
        {
            PlayerStation p = w.Player;
            if (!p.ScreensOn) { Px.Clear(); return; }
            Px.CopyFrom(grid);

            Px.Ink = 0.9;
            Px.Text(font, "НАВЕДЕННЯ", L, 16, 24);
            for (int a = -30; a <= 30; a += 30)
                Px.Text(font, ((int)MathEx.Wrap360(Math.Round(p.TurretAz) + a)).ToString("000") + "°", X(a), T - 26, 20, Align.Center, 0.7);

            if (!p.RadarOn)
            {
                Px.Ink = p.Switches[(int)Sw.Radar] ? 0.9 : 0.6;
                string s = p.Switches[(int)Sw.Radar] ? "РАДАР ПРОГРІВАЄТЬСЯ" : "РАДАР ВИМКНЕНО";
                Px.Text(font, s, Size / 2 + 20, 330, 32, Align.Center);
            }
            else DrawAir(w, p);
            DrawStatus(w, p);
        }

        private void DrawAir(GameWorld w, PlayerStation p)
        {
            double sx = X(p.Screen.Sweep);
            for (int i = 0; i < 9; i++) { Px.Ink = 0.16 * (1 - i / 9.0); Px.Line(sx - i * 3, T, sx - i * 3, B, 3); Px.Line(sx + i * 3, T, sx + i * 3, B, 3); }
            Px.Ink = 0.4; Px.Line(sx, T, sx, B, 2);

            slots.Reset();
            foreach (Blip b in p.Screen.Blips)
            {
                Vec3 d = b.Pos - p.Pos;
                double rel = MathEx.DeltaAngle(d.Azimuth, p.TurretAz), r = d.Magnitude;
                if (Math.Abs(rel) > 45 || r > MaxRange) continue;
                double x = X(rel), y = Y(r), fade = MathEx.Clamp01(1 - b.Age / RadarPicture.FadeSeconds);
                Px.Ink = (b.Ghost ? 0.55 : 1) * (0.25 + 0.75 * fade);
                Px.Glow(x, y, b.Ghost ? 11 : 9, 4.2);
                if (b.Ghost) continue;
                AirTarget t = b.Target;
                Px.Ink = 0.85;
                if (t.Identity == Identity.Friend) Px.Circle(x, y, 15, 2);
                if (t.Identity == Identity.Enemy) { Px.Line(x - 13, y - 13, x - 5, y - 5, 2); Px.Line(x + 13, y - 13, x + 5, y - 5, 2); Px.Line(x - 13, y + 13, x - 5, y + 5, 2); Px.Line(x + 13, y + 13, x + 5, y + 5, 2); }
                if (t == p.Selected || t == p.Locked) Bracket(x, y, t == p.Locked, p.LockProgress);
                Px.Ink = t == p.Selected || t == p.Locked ? 0.95 : 0.55;
                Px.Text(font, t.Label, x + 28, slots.Place(x, y - 24, 66, 21), 20);
            }

            foreach (Missile m in w.Missiles)
            {
                Vec3 d = m.Pos - p.Pos;
                double rel = MathEx.DeltaAngle(d.Azimuth, p.TurretAz);
                if (Math.Abs(rel) > 45 || d.Magnitude > MaxRange) continue;
                Px.Ink = 1; double x = X(rel), y = Y(d.Magnitude);
                Px.Line(x - 5, y + 5, x, y - 4, 2); Px.Line(x + 5, y + 5, x, y - 4, 2);
            }
        }

        private void Bracket(double x, double y, bool locked, double progress)
        {
            Px.Ink = 1;
            double s = locked ? 24 : 24 + 22 * (1 - MathEx.Clamp01(progress));
            if (locked) { Px.Box(x - s, y - s, s * 2, s * 2, 2.6); return; }
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
            {
                Px.Line(x + i * s, y + j * s, x + i * (s - 10), y + j * s, 2.2);
                Px.Line(x + i * s, y + j * s, x + i * s, y + j * (s - 10), 2.2);
            }
        }

        private void DrawStatus(GameWorld w, PlayerStation p)
        {
            AirTarget t = p.Locked ?? p.Selected;
            Px.Ink = 0.95;
            if (t != null)
            {
                string who = t.Identity == Identity.Friend ? "СВІЙ" : t.Identity == Identity.Enemy ? "ЧУЖИЙ" : p.AskProgress > 0 ? "ЗАПИТ…" : "НЕВІДОМО";
                Px.Text(font, $"{t.Label}  {who}", L, 656, 26);
                Px.Text(font, $"ДАЛ {p.RangeTo(t) / 1000:0.0}  ВИС {t.Pos.y / 1000:0.0}  ШВ {t.Speed:0}", L, 690, 24, Align.Left, 0.8);
            }
            else Px.Text(font, "ЦІЛЬ НЕ ВИБРАНО", L, 656, 26, Align.Left, 0.6);

            string why = p.WhyNot();
            bool blink = (int)(w.Time * 3) % 2 == 0;
            if (why == null)
            {
                Px.Ink = blink ? 1 : 0.45;
                Px.Box(R - 210, 654, 210, 40, 3); Px.Text(font, "МОЖНА ПУСК", R - 105, 655, 28, Align.Center);
                Px.Ink = 0.95;
            }
            else Px.Text(font, p.Locked != null ? "ЗАХВАТ" : "", R, 656, 26, Align.Right);
            Px.Text(font, p.Reloading ? $"ЗАРЯДКА {p.ReloadLeft:0} С" : $"РАКЕТ {p.Ready}", R, 700, 24, Align.Right, 0.85);
        }
    }

    /// <summary>Планшет командного пункту: кругова карта, об'єкти, союзні установки.</summary>
    public sealed class BoardScreen
    {
        public const int Size = 768;
        public const double MaxRange = 64000;
        private const double C = Size / 2.0, Rad = 340;

        public readonly GlowCanvas Px = new GlowCanvas(Size, Size);
        private readonly GlowCanvas grid = new GlowCanvas(Size, Size);
        private readonly BakedFont font;
        private readonly LabelSlots slots = new LabelSlots();

        public BoardScreen(BakedFont font)
        {
            this.font = font;
            grid.Ink = 0.17;
            for (int km = 15; km <= 60; km += 15) grid.Circle(C, C, km * 1000 / MaxRange * Rad, 1.3);
            grid.Ink = 0.12;
            for (int a = 0; a < 360; a += 30) { Vec3 d = Vec3.FromAngles(a, 0); grid.Line(C + d.x * 10, C - d.z * 10, C + d.x * Rad, C - d.z * Rad, 1.1); }
            grid.Ink = 0.42; grid.Circle(C, C, Rad, 2);
            for (int a = 0; a < 360; a += 10)
            {
                Vec3 d = Vec3.FromAngles(a, 0); double k = a % 30 == 0 ? 12 : 6;
                grid.Line(C + d.x * Rad, C - d.z * Rad, C + d.x * (Rad + k), C - d.z * (Rad + k), 1.6);
            }
            grid.Ink = 0.7;
            grid.Text(font, "ПН", C, 2, 24, Align.Center); grid.Text(font, "ПД", C, Size - 32, 24, Align.Center);
            grid.Text(font, "СХ", Size - 4, C - 16, 24, Align.Right); grid.Text(font, "ЗХ", 4, C - 16, 24);
        }

        public static void Map(Vec3 p, out double x, out double y) { x = C + p.x / MaxRange * Rad; y = C - p.z / MaxRange * Rad; }

        /// <summary>Найближча до кліку ціль на карті.</summary>
        public static AirTarget Pick(GameWorld w, double u, double v)
        {
            AirTarget best = null; double bestD = 34 * 34;
            foreach (Blip b in w.Board.Blips)
            {
                if (b.Ghost || !b.Target.InFight) continue;
                Map(b.Pos, out double x, out double y);
                double d = (x - u * Size) * (x - u * Size) + (y - v * Size) * (y - v * Size);
                if (d < bestD) { bestD = d; best = b.Target; }
            }
            return best;
        }

        public void Draw(GameWorld w, AirTarget picked)
        {
            PlayerStation p = w.Player;
            if (!p.ScreensOn) { Px.Clear(); return; }
            Px.CopyFrom(grid);

            for (int i = 0; i < 26; i++)
            {
                Vec3 d = Vec3.FromAngles(w.Board.Sweep - i * 0.9, 0);
                Px.Ink = 0.11 * (1 - i / 26.0); Px.Line(C, C, C + d.x * Rad, C - d.z * Rad, 5);
            }

            Px.Ink = 0.13;
            foreach (int s in new[] { -1, 1 })
            {
                Vec3 d = Vec3.FromAngles(p.TurretAz + s * RadarPicture.SectorHalf, 0);
                Px.Line(C, C, C + d.x * Rad * 0.94, C - d.z * Rad * 0.94, 2);
            }

            foreach (Objective o in w.Objectives)
            {
                Map(o.Pos, out double x, out double y);
                Px.Ink = o.Alive ? 0.75 : 0.25;
                Px.Box(x - 6, y - 6, 12, 12, 2);
                if (!o.Alive) { Px.Line(x - 9, y - 9, x + 9, y + 9, 2); Px.Line(x + 9, y - 9, x - 9, y + 9, 2); }
                Px.Text(font, o.Name.ToUpperInvariant(), x + 12, y - 2, 16, Align.Left, 0.85);
            }
            Unit(p.Pos, "1", p.TurretAz, p.Alive);
            foreach (AllyLauncher a in w.Allies)
            {
                Unit(a.Pos, a.Name.Substring(a.Name.Length - 1), a.TurretAz, a.Alive);
                if (a.Target == null) continue;
                Map(a.Pos, out double ax, out double ay); Map(a.Target.Pos, out double tx, out double ty);
                Px.Ink = 0.3; Px.Line(ax, ay, tx, ty, 1.5);
            }

            slots.Reset();
            foreach (Blip b in w.Board.Blips)
            {
                Map(b.Pos, out double x, out double y);
                double fade = MathEx.Clamp01(1 - b.Age / RadarPicture.FadeSeconds);
                Px.Ink = (b.Ghost ? 0.4 : 1) * (0.3 + 0.7 * fade);
                Px.Glow(x, y, 4.5, 4.5);
                if (b.Ghost) continue;
                for (int i = 0; i < b.Trail.Count; i++) { Map(b.Trail[i], out double hx, out double hy); Px.Ink = 0.1 + 0.06 * i; Px.Disc(hx, hy, 1.4); }
                AirTarget t = b.Target;
                Px.Ink = 0.8;
                if (t.Identity == Identity.Friend) Px.Circle(x, y, 11, 2);
                if (t.Identity == Identity.Enemy) { Px.Line(x, y - 13, x + 12, y + 8, 2); Px.Line(x + 12, y + 8, x - 12, y + 8, 2); Px.Line(x - 12, y + 8, x, y - 13, 2); }
                if (t == picked) { Px.Ink = 1; Px.Box(x - 17, y - 17, 34, 34, 2.4); }
                Px.Ink = t == picked ? 1 : 0.6;
                Px.Text(font, t.Id.ToString("00"), x + 19, slots.Place(x, y - 20, 34, 18), 18);
            }
            foreach (Missile m in w.Missiles) { Map(m.Pos, out double x, out double y); Px.Ink = 0.9; Px.Disc(x, y, 2); }

            Px.Ink = 0.85;
            Px.Text(font, "ПЛАНШЕТ КП", 8, 6, 22);
            if (w.Mission.Endless) Px.Text(font, "ХВИЛЯ " + w.WaveNumber, Size - 8, 6, 22, Align.Right);
            if (picked != null)
            {
                string who = picked.Identity == Identity.Friend ? "СВІЙ" : picked.Identity == Identity.Enemy ? "ЧУЖИЙ" : "НЕВІДОМО";
                Px.Text(font, picked.Label, 8, Size - 58, 22); Px.Text(font, who, 8, Size - 32, 20, Align.Left, 0.8);
            }
            double ly = Size - 58;
            foreach (AllyLauncher a in w.Allies)
            {
                Px.Text(font, a.Name + " " + (a.Reloading ? "ЗАР" : a.Ready.ToString()), Size - 8, ly, 20, Align.Right, 0.85); ly += 26;
            }
        }

        private void Unit(Vec3 pos, string n, double az, bool alive)
        {
            Map(pos, out double x, out double y);
            Vec3 d = Vec3.FromAngles(az, 0);
            Px.Ink = alive ? 0.9 : 0.25;
            Px.Circle(x, y, 7, 2); Px.Line(x + d.x * 7, y - d.z * 7, x + d.x * 19, y - d.z * 19, 2);
            Px.Text(font, n, x - 12, y - 26, 16, Align.Right);
        }
    }

    /// <summary>Сітка поверх зображення телекамери.</summary>
    public sealed class SightOverlay
    {
        public const int W = 768, H = 768;
        public readonly GlowCanvas Px = new GlowCanvas(W, H);
        private readonly BakedFont font;
        public SightOverlay(BakedFont font) { this.font = font; }

        public void Draw(GameWorld w, double az, double el, double zoom)
        {
            PlayerStation p = w.Player;
            Px.Clear();
            if (!p.ScreensOn) return;
            const double c = W / 2.0;
            Px.Ink = 0.85;
            Px.Line(c - 150, c, c - 26, c, 2); Px.Line(c + 26, c, c + 150, c, 2);
            Px.Line(c, c - 150, c, c - 26, 2); Px.Line(c, c + 26, c, c + 150, 2);
            for (int i = 1; i <= 4; i++) { double k = 26 + i * 28; Px.Line(c - k, c - 6, c - k, c + 6, 1.6); Px.Line(c + k, c - 6, c + k, c + 6, 1.6); }
            AirTarget t = p.Locked ?? p.Selected;
            Px.Text(font, "ТЕЛЕКАМЕРА  ×" + zoom.ToString("0"), 26, 20, 24);
            Px.Text(font, $"АЗ {az:000}  КУТ {el:00}", 26, H - 50, 24);
            if (t != null) Px.Text(font, $"{t.Label}  {p.RangeTo(t) / 1000:0.0} КМ", W - 26, H - 50, 24, Align.Right);
            if (p.Locked != null) { Px.Box(c - 58, c - 58, 116, 116, 2.4); Px.Text(font, "ЗАХВАТ", W - 26, 20, 24, Align.Right); }
        }
    }
}
