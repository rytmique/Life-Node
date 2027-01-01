using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    /// <summary>Кабіна оператора. Початок координат в очах гравця, метри.</summary>
    public static class CabinModel
    {
        /// <summary>Площина панелі: лівий верхній кут, напрямки вправо й вниз, нормаль до гравця.</summary>
        public struct Frame
        {
            public Vec3 Origin, Right, Down, Normal;
            /// <summary>Точка за координатами розкладки (мм) і висотою над панеллю (м).</summary>
            public Vec3 At(double xMm, double yMm, double up = 0) => Origin + Right * (xMm * 0.001) + Down * (yMm * 0.001) + Normal * up;
        }

        public static Frame Panel(int panel)
        {
            double tilt = (panel == 0 ? 7 : 52) * MathEx.Deg2Rad;
            var down = new Vec3(0, -Math.Cos(tilt), -Math.Sin(tilt)); var normal = new Vec3(0, Math.Sin(tilt), -Math.Cos(tilt));
            Vec3 top = panel == 0 ? new Vec3(-0.74, 0.235, 0.93) : new Vec3(-0.74, 0, 0);
            if (panel == 1) { Frame w = Panel(0); top = w.At(0, ConsoleLayout.WallHeight + 12, 0.012); }
            return new Frame { Origin = top, Right = new Vec3(1, 0, 0), Down = down, Normal = normal };
        }

        private static Xf On(Frame f, double x, double y, double up) => new Xf { X = f.Right, Y = -f.Down, Z = f.Normal, O = f.At(x, y, up) };

        /// <summary>Усе нерухоме: пульт, стіни, стійки, труби.</summary>
        public static MeshData Static()
        {
            var k = new MeshKit();
            for (int p = 0; p < 2; p++)
            {
                Frame f = Panel(p); double h = ConsoleLayout.PanelHeight(p);
                k.Use(p == 0 ? Mat.ConsoleWall : Mat.ConsoleDesk);
                k.Quad(f.At(0, 0), f.At(ConsoleLayout.Width, 0), f.At(ConsoleLayout.Width, h), f.At(0, h), f.Normal);
                k.Use(Mat.CabinPaint);
                k.Push(On(f, ConsoleLayout.Width / 2, h / 2, -0.03)); double w = ConsoleLayout.Width * 0.001, hh = h * 0.001;
                k.Box(0, hh / 2 + 0.009, 0.012, w + 0.05, 0.02, 0.085); k.Box(0, -hh / 2 - 0.009, 0.012, w + 0.05, 0.02, 0.085);
                foreach (int s in new[] { -1, 1 }) k.Box(s * (w / 2 + 0.012), 0, 0.012, 0.024, hh, 0.085);
                k.Pop();
            }
            foreach (ConsoleControl c in ConsoleLayout.All)
            {
                Frame f = Panel(c.Panel); double w = c.W * 0.001, h = c.H * 0.001;
                k.Push(On(f, c.X, c.Y, 0));
                switch (c.Kind)
                {
                    case ControlKind.Screen:
                        k.Use(Mat.CabinDark);
                        foreach (int s in new[] { -1, 1 }) { k.Box(s * (w / 2 + 0.008), 0, 0.012, 0.016, h + 0.032, 0.03, 0.006); k.Box(0, s * (h / 2 + 0.008), 0.012, w + 0.032, 0.016, 0.03, 0.006); }
                        k.Use(Mat.Metal); foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Cyl(s * (w / 2 + 0.008), q * (h / 2 + 0.008), 0.027, s * (w / 2 + 0.008), q * (h / 2 + 0.008), 0.03, 0.005, 0.004, 10);
                        break;
                    case ControlKind.Lamp: k.Use(Mat.Metal); k.Lathe(18, 0, w / 2 + 0.004, 0.006, w / 2 + 0.003, 0.006, w / 2 - 0.001, 0.002, w / 2 - 0.001); break;
                    case ControlKind.Toggle: k.Use(Mat.Metal); k.Lathe(6, 0, 0.0115, 0.006, 0.0115, 0.006, 0.007); k.Lathe(16, 0.006, 0.0085, 0.013, 0.0075, 0.013, 0); break;
                    case ControlKind.Gauge: k.Use(Mat.CabinDark); k.Lathe(36, 0, w / 2 + 0.007, 0.014, w / 2 + 0.005, 0.014, w / 2 - 0.001, 0, w / 2 - 0.001); k.Use(Mat.Metal); k.Lathe(12, 0, 0.005, 0.009, 0.004, 0.009, 0); break;
                    case ControlKind.Button: k.Use(Mat.CabinDark); foreach (int s in new[] { -1, 1 }) { k.Box(s * (w / 2 + 0.002), 0, 0.003, 0.004, h + 0.008, 0.008, 0.001); k.Box(0, s * (h / 2 + 0.002), 0.003, w + 0.008, 0.004, 0.008, 0.001); } break;
                    case ControlKind.BigButton:
                        k.Use(Mat.CabinDark); k.Lathe(36, 0, 0.046, 0.012, 0.043, 0.012, 0.034); k.Use(Mat.Metal);
                        foreach (int s in new[] { -1, 1 }) k.Tube(0.003, 8, s * 0.05, -0.05, 0, s * 0.05, -0.05, 0.028, s * 0.05, 0.05, 0.028, s * 0.05, 0.05, 0);
                        break;
                }
                k.Pop();
            }
            Shell(k);
            return k.M;
        }

        private static void Shell(MeshKit k)
        {
            const double L = -1.15, R = 1.15, top = 0.62, bottom = -1.15, back = -1.1, front = 1.3;
            k.Use(Mat.CabinPaint);
            k.Quad(new Vec3(L, bottom, back), new Vec3(L, bottom, front), new Vec3(L, top, front), new Vec3(L, top, back), new Vec3(1, 0, 0), 0, 0, 2.4, 1.8);
            k.Quad(new Vec3(R, bottom, back), new Vec3(R, bottom, front), new Vec3(R, top, front), new Vec3(R, top, back), new Vec3(-1, 0, 0), 0, 0, 2.4, 1.8);
            k.Quad(new Vec3(L, bottom, front), new Vec3(R, bottom, front), new Vec3(R, top, front), new Vec3(L, top, front), new Vec3(0, 0, -1), 0, 0, 2.3, 1.8);
            k.Quad(new Vec3(L, bottom, back), new Vec3(R, bottom, back), new Vec3(R, top, back), new Vec3(L, top, back), new Vec3(0, 0, 1), 0, 0, 2.3, 1.8);
            k.Quad(new Vec3(L, top, back), new Vec3(R, top, back), new Vec3(R, top, front), new Vec3(L, top, front), new Vec3(0, -1, 0), 0, 0, 2.3, 2.4);
            k.Use(Mat.CabinDark); k.Quad(new Vec3(L, bottom, back), new Vec3(R, bottom, back), new Vec3(R, bottom, front), new Vec3(L, bottom, front), Vec3.Up, 0, 0, 2.3, 2.4);
            k.Use(Mat.CabinPaint);
            // ребра стелі й стін
            for (int i = 0; i < 4; i++) { double z = -0.85 + i * 0.62; k.Box(0, top - 0.03, z, R - L, 0.06, 0.05); foreach (int s in new[] { -1, 1 }) k.Box(s * (R - 0.02), (top + bottom) / 2, z, 0.05, top - bottom, 0.05); }
            // верхня полиця з блоками над екранами
            k.Box(0, 0.43, 1.06, 1.62, 0.24, 0.26, 0.015);
            var rng = new Rng(21);
            for (int i = 0; i < 6; i++)
            {
                double x = -0.66 + i * 0.264; k.Use(Mat.CabinPaint); k.Box(x, 0.43, 0.925, 0.24, 0.2, 0.02, 0.006);
                k.Use(Mat.Metal); foreach (int s in new[] { -1, 1 }) k.Cyl(x + s * 0.1, 0.5, 0.914, x + s * 0.1, 0.5, 0.908, 0.006, 0.005, 10);
                k.Tube(0.004, 8, x - 0.05, 0.365, 0.915, x - 0.05, 0.365, 0.89, x + 0.05, 0.365, 0.89, x + 0.05, 0.365, 0.915);
                k.Use(Mat.CabinDark); for (int q = 0; q < 6; q++) k.Box(x, 0.415 + q * 0.011, 0.914, 0.12, 0.004, 0.003, 0);
            }
            // бокові стійки з апаратурою
            foreach (int s in new[] { -1, 1 })
            {
                k.Use(Mat.CabinPaint); k.Box(s * 0.99, -0.25, 0.42, 0.28, 1.5, 0.95, 0.012);
                for (int i = 0; i < 4; i++)
                {
                    double y = -0.78 + i * 0.35; k.Use(Mat.CabinPaint); k.Box(s * 0.843, y, 0.42, 0.02, 0.31, 0.86, 0.008);
                    k.Use(Mat.Metal); foreach (double z in new[] { 0.03, 0.81 }) k.Tube(0.006, 8, s * 0.832, y - 0.06, z, s * 0.8, y - 0.06, z, s * 0.8, y + 0.06, z, s * 0.832, y + 0.06, z);
                    for (int q = 0; q < 7; q++) { double z = 0.14 + q * 0.09; if (rng.Chance(0.55)) { k.Use(Mat.CabinDark); k.Cyl(s * 0.833, y + 0.07, z, s * 0.812, y + 0.07, z, 0.019, 0.016, 16); k.Use(Mat.White); k.Box(s * 0.811, y + 0.078, z, 0.002, 0.014, 0.003, 0); } else { k.Use(rng.Chance(0.5) ? Mat.Lamp : Mat.Metal); k.Cyl(s * 0.833, y + 0.07, z, s * 0.824, y + 0.07, z, 0.008, 0.007, 10); } }
                    k.Use(Mat.CabinDark); for (int q = 0; q < 9; q++) k.Box(s * 0.832, y - 0.11 + q * 0.014, 0.42, 0.003, 0.006, 0.34, 0);
                }
                k.Use(Mat.Cable); for (int i = 0; i < 4; i++) k.Tube(0.011 + 0.003 * (i % 2), 8, s * (0.9 + i * 0.045), 0.56, 1.25, s * (0.9 + i * 0.045), 0.55, 0.5, s * (0.91 + i * 0.045), 0.56, -0.3, s * (0.95 + i * 0.04), 0.5, -1.05);
            }
            // плафони й тумба під пультом
            k.Use(Mat.Metal); k.Box(-0.42, 0.585, 0.3, 0.34, 0.03, 0.1, 0.01); k.Box(0.42, 0.585, 0.3, 0.34, 0.03, 0.1, 0.01);
            k.Use(Mat.Lamp); k.Box(-0.42, 0.567, 0.3, 0.3, 0.012, 0.07, 0.004); k.Box(0.42, 0.567, 0.3, 0.3, 0.012, 0.07, 0.004);
            k.Use(Mat.CabinPaint); k.Box(0, -0.9, 0.98, 1.5, 0.6, 0.5, 0.01); k.Box(0, -1.08, 0.45, 1.5, 0.04, 0.5, 0.01);
            foreach (int s in new[] { -1, 1 }) k.Extrude(Math.Min(s * 0.72, s * 0.76), Math.Max(s * 0.72, s * 0.76), 0.6, -0.6, 0.93, -0.36, 1.2, -0.36, 1.2, -1.15, 0.9, -1.15);
        }

        // ---------- рухомі частини, початок координат у точці кріплення ----------

        public static MeshData ToggleHandle()
        {
            var k = new MeshKit().Use(Mat.Metal); k.Lathe(14, 0.008, 0.0035, 0.032, 0.0058, 0.036, 0.0048, 0.038, 0.002, 0.038, 0); return k.M;
        }

        public static MeshData LampDome(double size)
        {
            var k = new MeshKit().Use(Mat.Lamp); double r = size * 0.0005 - 0.0012; k.Lathe(20, 0.001, r, 0.005, r, 0.0085, r * 0.8, 0.0105, r * 0.45, 0.011, 0); return k.M;
        }

        public static MeshData Needle(double size)
        {
            var k = new MeshKit().Use(Mat.Lamp); double r = size * 0.0005; k.Box(0, r * 0.32, 0.007, 0.0022, r * 1.02, 0.001, 0); return k.M;
        }

        /// <summary>Ковпачок кнопки; cell вказує комірку атласу з написом.</summary>
        public static MeshData ButtonCap(ConsoleControl c, int cell)
        {
            var k = new MeshKit(); double w = c.W * 0.0005 - 0.001, h = c.H * 0.0005 - 0.001; const double t = 0.011, b = 0.0016;
            k.Use(Mat.CabinDark); k.Box(0, 0, t / 2 - 0.001, w * 2, h * 2, t - 0.001, b);
            double u0 = cell % PanelPainter.CapCols / (double)PanelPainter.CapCols, v0 = cell / PanelPainter.CapCols / (double)PanelPainter.CapRows, du = 1.0 / PanelPainter.CapCols, dv = 1.0 / PanelPainter.CapRows;
            k.Use(Mat.Lamp); k.Quad(new Vec3(-w + b, h - b, t), new Vec3(w - b, h - b, t), new Vec3(w - b, -h + b, t), new Vec3(-w + b, -h + b, t), new Vec3(0, 0, 1), u0 + 0.004, v0 + 0.008, u0 + du - 0.004, v0 + dv - 0.008);
            return k.M;
        }

        public static MeshData FireCap()
        {
            var k = new MeshKit().Use(Mat.Lamp); k.Lathe(36, 0.004, 0.0325, 0.02, 0.0325, 0.0245, 0.031, 0.027, 0.026, 0.0285, 0.015, 0.029, 0); return k.M;
        }

        /// <summary>Скло екрана, трохи опукле. UV: (0,0) у лівому верхньому куті.</summary>
        public static MeshData ScreenGlass(ConsoleControl c)
        {
            var k = new MeshKit().Use(Mat.Glass); double w = c.W * 0.0005, h = c.H * 0.0005; const int n = 10;
            Vec3 P(double u, double v) { double a = u * 2 - 1, b = v * 2 - 1; return new Vec3(a * w, -b * h, 0.004 + 0.012 * (1 - a * a) * (1 - b * b)); }
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                double u = i / (double)n, v = j / (double)n, d = 1.0 / n; var nn = new Vec3((u + d / 2 - 0.5) * 0.25, -(v + d / 2 - 0.5) * 0.25, 1).Normalized;
                k.Quad(P(u, v), P(u + d, v), P(u + d, v + d), P(u, v + d), nn, u, v, u + d, v + d);
            }
            return k.M;
        }

        /// <summary>Промінь з очей: в який орган він влучив. Повертає координати всередині нього 0..1.</summary>
        public static ConsoleControl Raycast(Vec3 from, Vec3 dir, out double u, out double v)
        {
            ConsoleControl best = null; double bestT = 1e9; u = v = 0;
            for (int p = 0; p < 2; p++)
            {
                Frame f = Panel(p); double dn = Vec3.Dot(dir, f.Normal);
                if (dn > -1e-6) continue;
                double t = Vec3.Dot(f.At(0, 0, 0.008) - from, f.Normal) / dn;
                if (t <= 0 || t >= bestT) continue;
                Vec3 q = from + dir * t - f.Origin; double x = Vec3.Dot(q, f.Right) * 1000, y = Vec3.Dot(q, f.Down) * 1000;
                if (x < 0 || y < 0 || x > ConsoleLayout.Width || y > ConsoleLayout.PanelHeight(p)) continue;
                bestT = t; best = null;
                foreach (ConsoleControl c in ConsoleLayout.All)
                {
                    if (c.Panel != p) continue;
                    double pad = c.Kind == ControlKind.Toggle ? 14 : c.Kind == ControlKind.Lamp || c.Kind == ControlKind.Gauge ? 0 : 3;
                    if (Math.Abs(x - c.X) > c.W / 2 + pad || Math.Abs(y - c.Y) > c.H / 2 + pad) continue;
                    best = c; u = (x - c.X) / c.W + 0.5; v = (y - c.Y) / c.H + 0.5; break;
                }
            }
            return best;
        }
    }
}
