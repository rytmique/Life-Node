using System.Collections.Generic;

namespace BukSim.Core
{
    public enum ControlKind { Toggle, Button, BigButton, Lamp, Screen, Gauge }

    /// <summary>Орган керування на пульті. Координати центра в міліметрах від лівого верхнього кута панелі.</summary>
    public sealed class ConsoleControl
    {
        public string Id, Label, Hint;
        public ControlKind Kind;
        public int Panel;
        public double X, Y, W, H;
        public int Color = 0xFFFFFF;
    }

    /// <summary>
    /// Розкладка пульта. Одна на всіх: з неї малюється текстура, будується 3D і ловляться кліки.
    /// Панель 0 стоїть вертикально (екрани), панель 1 лежить перед гравцем (тумблери).
    /// </summary>
    public static class ConsoleLayout
    {
        public const double Width = 1480, WallHeight = 560, DeskHeight = 330;
        public const int Green = 0x58FF7A, Amber = 0xFFB238, Red = 0xFF4030, White = 0xFFF2D8, Blue = 0x78B8FF;

        public static readonly List<ConsoleControl> All = Build();

        public static ConsoleControl Find(string id) => All.Find(c => c.Id == id);
        public static double PanelHeight(int panel) => panel == 0 ? WallHeight : DeskHeight;

        private static List<ConsoleControl> Build()
        {
            var l = new List<ConsoleControl>();
            void Add(string id, ControlKind k, int panel, double x, double y, double w, double h, string label, string hint = null, int color = 0xFFFFFF) =>
                l.Add(new ConsoleControl { Id = id, Kind = k, Panel = panel, X = x, Y = y, W = w, H = h, Label = label, Hint = hint, Color = color });

            Add("board", ControlKind.Screen, 0, 262, 250, 400, 400, "ПЛАНШЕТ КП", "Клік по цілі вибирає її для сусідньої установки", Amber);
            Add("aim", ControlKind.Screen, 0, 740, 246, 416, 416, "ЕКРАН НАВЕДЕННЯ", "Клік по позначці вибирає ціль", Green);
            Add("sight", ControlKind.Screen, 0, 1218, 250, 400, 400, "ТЕЛЕКАМЕРА", "Показує вибрану ціль", White);
            Add("ally1", ControlKind.Button, 0, 180, 505, 74, 36, "СОУ-2", "Віддати вибрану на планшеті ціль СОУ-2 (F)", Amber);
            Add("ally2", ControlKind.Button, 0, 344, 505, 74, 36, "СОУ-3", "Віддати вибрану на планшеті ціль СОУ-3 (G)", Amber);
            Add("alarm", ControlKind.Lamp, 0, 620, 512, 26, 26, "УВАГА", null, Red);
            Add("lampLock", ControlKind.Lamp, 0, 700, 512, 26, 26, "ЗАХВАТ", null, Green);
            Add("lampFriend", ControlKind.Lamp, 0, 780, 512, 26, 26, "СВІЙ", null, Blue);
            Add("lampFoe", ControlKind.Lamp, 0, 860, 512, 26, 26, "ЧУЖИЙ", null, Amber);
            Add("zoomOut", ControlKind.Button, 0, 1150, 505, 60, 36, "ДАЛІ", "Ширший кадр телекамери (−)", White);
            Add("zoomIn", ControlKind.Button, 0, 1286, 505, 60, 36, "БЛИЖЧЕ", "Ближчий кадр телекамери (+)", White);

            string[] sw = { "gen", "screens", "radar", "drive" };
            string[] swName = { "ГЕНЕРАТОР", "ЕКРАНИ", "РАДАР", "БАШТА" };
            string[] swHint = { "Живлення установки (1)", "Увімкнути екрани (2)", "Увімкнути радар (3). Вимикай, коли летить ракета по радару", "Привід башти (4)" };
            for (int i = 0; i < 4; i++)
            {
                double x = 92 + i * 88;
                Add("lamp_" + sw[i], ControlKind.Lamp, 1, x, 76, 18, 18, null, null, i == 2 ? Amber : Green);
                Add(sw[i], ControlKind.Toggle, 1, x, 142, 34, 56, swName[i], swHint[i]);
            }
            Add("volt", ControlKind.Gauge, 1, 140, 262, 76, 76, "НАПРУГА");
            Add("compass", ControlKind.Gauge, 1, 316, 262, 76, 76, "АЗИМУТ");

            Add("left", ControlKind.Button, 1, 530, 130, 62, 62, "◄", "Башта ліворуч (A)", White);
            Add("right", ControlKind.Button, 1, 950, 130, 62, 62, "►", "Башта праворуч (D)", White);
            Add("next", ControlKind.Button, 1, 635, 130, 84, 50, "ЦІЛЬ", "Наступна ціль (Tab)", White);
            Add("ask", ControlKind.Button, 1, 740, 130, 84, 50, "ЗАПИТ", "Тримай: свій чи чужий (E)", Blue);
            Add("lock", ControlKind.Button, 1, 845, 130, 84, 50, "ЗАХВАТ", "Тримай, поки візьме захват (Пробіл)", Green);
            Add("drop", ControlKind.Button, 1, 740, 240, 100, 44, "СКИД", "Зняти захват (X)", White);

            for (int i = 0; i < 4; i++) Add("rail" + (i + 1), ControlKind.Lamp, 1, 1092 + i * 46, 84, 22, 22, (i + 1).ToString(), null, Green);
            Add("reload", ControlKind.Button, 1, 1160, 224, 120, 50, "ЗАРЯДКА", "Перезарядити всі чотири ракети (R)", Amber);
            Add("ready", ControlKind.Lamp, 1, 1364, 62, 30, 30, "МОЖНА ПУСК", null, Green);
            Add("fire", ControlKind.BigButton, 1, 1364, 200, 104, 104, "ПУСК", "Пуск ракети (Enter)", Red);
            return l;
        }
    }

    /// <summary>Малює фарбу, гравіювання, гвинти й рамки пульта.</summary>
    public static class PanelPainter
    {
        private const int Paint = 0x74837A, Plate = 0x67766D, Ink = 0xEDEBDD, Dark = 0x1B1E1C;
        public const int TexWidth = 2048;
        public const double Scale = TexWidth / ConsoleLayout.Width;

        public static ColorCanvas Draw(int panel, BakedFont font)
        {
            double k = Scale, hmm = ConsoleLayout.PanelHeight(panel);
            var c = new ColorCanvas(TexWidth, (int)(hmm * k));
            c.Ink(Paint).Fill(0, 0, c.W, c.H);
            // нерівна молоткова фарба
            var rng = new Rng(5 + (ulong)panel);
            for (int i = 0; i < 260; i++) { c.Ink(rng.Chance(0.5) ? 0x7F8E85 : 0x69776E, 0.10); c.Glow(rng.Range(0, c.W), rng.Range(0, c.H), rng.Range(20, 130), rng.Range(20, 110)); }

            if (panel == 0)
            {
                Group(c, font, 36, 18, 452, 530, null); Group(c, font, 500, 18, 480, 530, null); Group(c, font, 992, 18, 452, 530, null);
            }
            else
            {
                Group(c, font, 34, 22, 388, 292, "ЖИВЛЕННЯ"); Group(c, font, 452, 22, 576, 292, "ЦІЛЬ"); Group(c, font, 1058, 22, 388, 292, "РАКЕТИ");
            }
            foreach (ConsoleControl q in ConsoleLayout.All) if (q.Panel == panel) Control(c, font, q);

            // потертості по краях і дрібні подряпини
            for (int i = 0; i < 240; i++)
            {
                double x = rng.Range(0, c.W), y = rng.Chance(0.6) ? (rng.Chance(0.5) ? rng.Range(0, 16) : c.H - rng.Range(0, 16)) : rng.Range(0, c.H);
                double a = rng.Range(0, 6.28), len = rng.Range(3, 22);
                c.Ink(rng.Chance(0.5) ? 0xA9B2AC : 0x4B544E, rng.Range(0.12, 0.4)); c.Line(x, y, x + System.Math.Cos(a) * len, y + System.Math.Sin(a) * len, 1);
            }
            c.Noise(5, 9);
            return c;
        }

        private static void Group(ColorCanvas c, BakedFont f, double x, double y, double w, double h, string title)
        {
            double k = Scale; x *= k; y *= k; w *= k; h *= k;
            c.Ink(0x000000, 0.35).RoundRect(x - 2, y - 1, w + 7, h + 8, 12);
            c.Ink(0x8E9C93).RoundRect(x - 2, y - 2, w + 3, h + 3, 11);
            c.Ink(Plate).RoundRect(x, y, w, h, 10);
            foreach (int i in new[] { 0, 1 }) foreach (int j in new[] { 0, 1 }) Screw(c, x + 17 + i * (w - 34), y + 17 + j * (h - 34), i * 50 + j * 31 + x);
            if (title == null) return;
            double tw = f.Width(title, 26) + 28;
            c.Ink(Plate).Fill(x + w / 2 - tw / 2, y + 6, tw, 26);
            c.Ink(Ink, 0.5).Line(x + 44, y + 20, x + w / 2 - tw / 2, y + 20, 1.6); c.Line(x + w / 2 + tw / 2, y + 20, x + w - 44, y + 20, 1.6);
            c.Ink(Ink).Text(f, title, x + w / 2, y + 2, 26, Align.Center);
        }

        private static void Screw(ColorCanvas c, double x, double y, double seed)
        {
            c.Ink(0x000000, 0.45).Disc(x + 1.5, y + 2, 9.5);
            c.Ink(0x9AA39D).Disc(x, y, 8.5); c.Ink(0xC4CBC6, 0.7).Disc(x - 1.5, y - 2, 4.5);
            double dx = System.Math.Cos(seed) * 7, dy = System.Math.Sin(seed) * 7;
            c.Ink(0x2B302D).Line(x - dx, y - dy, x + dx, y + dy, 2.4);
        }

        private static void Control(ColorCanvas c, BakedFont f, ConsoleControl q)
        {
            double k = Scale, x = q.X * k, y = q.Y * k, w = q.W * k, h = q.H * k;
            switch (q.Kind)
            {
                case ControlKind.Screen:
                    c.Ink(0x000000, 0.4).RoundRect(x - w / 2 - 16, y - h / 2 - 14, w + 36, h + 36, 30);
                    c.Ink(Dark).RoundRect(x - w / 2 - 18, y - h / 2 - 18, w + 36, h + 36, 28);
                    c.Ink(0x050606).RoundRect(x - w / 2, y - h / 2, w, h, 20);
                    break;
                case ControlKind.Gauge: Gauge(c, f, q, x, y, w / 2); break;
                case ControlKind.Lamp:
                    c.Ink(0x000000, 0.4).Disc(x + 2, y + 2, w / 2 + 6); c.Ink(0x2A2E2B).Disc(x, y, w / 2 + 5);
                    if (q.Label != null) c.Ink(Ink).Text(f, q.Label, x, y + h / 2 + 7, 19, Align.Center);
                    break;
                case ControlKind.Toggle:
                    c.Ink(0x000000, 0.35).Disc(x + 2, y + 3, 24); c.Ink(0x343A36).Disc(x, y, 22);
                    c.Ink(Ink).Text(f, q.Label, x, y + h / 2 + 2, 20, Align.Center);
                    c.Ink(Ink, 0.75).Text(f, "УВІМК", x, y - h / 2 - 17, 14, Align.Center);
                    break;
                case ControlKind.BigButton:
                    // смугаста рамка навколо пуску
                    double r = w / 2 + 16;
                    c.Ink(0xD8B22C).RoundRect(x - r, y - r, r * 2, r * 2, 12);
                    c.Ink(0x1A1A18);
                    for (double d0 = -r * 2; d0 < r * 2; d0 += 34)
                    {
                        // смуга x - y = d0, обрізана квадратом
                        double a0 = System.Math.Max(-r + 5, d0 - r + 5), a1 = System.Math.Min(r - 5, d0 + r - 5);
                        if (a1 > a0) c.Line(x + a0, y + a0 - d0, x + a1, y + a1 - d0, 11);
                    }
                    c.Ink(0x202421).RoundRect(x - w / 2 - 2, y - h / 2 - 2, w + 4, h + 4, 14);
                    c.Ink(Ink).Text(f, q.Label, x, y + r + 2, 30, Align.Center);
                    break;
                default:
                    c.Ink(0x000000, 0.35).RoundRect(x - w / 2 - 3, y - h / 2 - 2, w + 10, h + 11, 9);
                    c.Ink(0x272B28).RoundRect(x - w / 2 - 5, y - h / 2 - 5, w + 10, h + 10, 9);
                    break;
            }
        }

        public const int CapCols = 4, CapRows = 4, CapW = 256, CapH = 128;

        /// <summary>Атлас написів на кнопках: комірка i відповідає i-й кнопці з Buttons().</summary>
        public static ColorCanvas DrawCaps(BakedFont font)
        {
            var c = new ColorCanvas(CapCols * CapW, CapRows * CapH);
            List<ConsoleControl> b = Buttons();
            for (int i = 0; i < b.Count; i++)
            {
                double x = i % CapCols * CapW, y = i / CapCols * CapH, aspect = b[i].W / b[i].H;
                c.Ink(0xD9D5C4).Fill(x, y, CapW, CapH);
                c.Ink(b[i].Color, 0.28).Fill(x, y, CapW, CapH);
                c.Ink(0xFFFFFF, 0.25).Glow(x + CapW / 2, y + CapH * 0.3, 110, 40);
                // літери стискаються на комірці так, щоб на самій кнопці були нормальні
                double size = System.Math.Min(58, 218 / font.Width(b[i].Label, 1) * System.Math.Min(1, aspect / 1.5));
                c.Ink(0x161816);
                if (b[i].Label.Length == 1)
                {
                    // стрілок у шрифті нема, малюємо трикутник
                    double s = b[i].Id == "left" ? -1 : 1, mx = x + CapW / 2, my = y + CapH / 2;
                    c.Polygon(mx + s * 44, my, mx - s * 34, my - 34, mx - s * 34, my + 34);
                    continue;
                }
                c.Text(font, b[i].Label, x + CapW / 2, y + CapH / 2 - size * 0.62, size, Align.Center);
            }
            return c;
        }

        public static List<ConsoleControl> Buttons() => ConsoleLayout.All.FindAll(q => q.Kind == ControlKind.Button);

        private static void Gauge(ColorCanvas c, BakedFont f, ConsoleControl q, double x, double y, double r)
        {
            c.Ink(0x000000, 0.4).Disc(x + 3, y + 4, r + 8); c.Ink(Dark).Disc(x, y, r + 7); c.Ink(0x10120F).Disc(x, y, r);
            c.Ink(0xE8E4D0);
            if (q.Id == "compass")
            {
                for (int a = 0; a < 360; a += 15)
                {
                    Vec3 d = Vec3.FromAngles(a, 0); double k0 = a % 90 == 0 ? 0.72 : a % 45 == 0 ? 0.8 : 0.87;
                    c.Line(x + d.x * r * k0, y - d.z * r * k0, x + d.x * r * 0.95, y - d.z * r * 0.95, a % 90 == 0 ? 3 : 1.6);
                }
                string[] n = { "ПН", "СХ", "ПД", "ЗХ" };
                for (int i = 0; i < 4; i++) { Vec3 d = Vec3.FromAngles(i * 90, 0); c.Text(f, n[i], x + d.x * r * 0.54, y - d.z * r * 0.54 - 10, 16, Align.Center); }
            }
            else
            {
                c.Arc(x, y, r * 0.84, -120, 120, 2.4);
                for (int a = -120; a <= 120; a += 20) { Vec3 d = Vec3.FromAngles(a, 0); c.Line(x + d.x * r * 0.7, y - d.z * r * 0.7, x + d.x * r * 0.84, y - d.z * r * 0.84, 2); }
                c.Ink(0x58C070).Arc(x, y, r * 0.91, 20, 90, 4); c.Ink(0xD04030).Arc(x, y, r * 0.91, 92, 120, 4);
                c.Ink(0xE8E4D0).Text(f, "В", x, y + r * 0.4, 20, Align.Center);
            }
            c.Ink(Ink).Text(f, q.Label, x, y - r - 30, 18, Align.Center);
        }
    }
}
