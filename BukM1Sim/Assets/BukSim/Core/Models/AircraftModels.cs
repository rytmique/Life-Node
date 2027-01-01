using System;

namespace BukSim.Core
{
    /// <summary>Літаки й ракети. Ніс дивиться вперед по z, початок координат у центрі.</summary>
    public static class AircraftModels
    {
        public static MeshData Build(string id)
        {
            switch (id)
            {
                case "shahed": return Shahed();
                case "cruise": return Cruise();
                case "recon": return Recon();
                case "bomber": return Jet(23.3, 14.7, true, Mat.Jet);
                case "fighter": return Jet(21.9, 14.7, false, Mat.JetDark);
                case "friend_jet": return Jet(17.3, 11.4, false, Mat.Jet);
                case "friend_cargo": return Cargo();
                case "helicopter": return Helicopter();
                case "bomb": return Bomb();
                case "seeker": return Seeker();
                default: throw new ArgumentException("нема моделі " + id);
            }
        }

        private static MeshData Shahed()
        {
            var k = new MeshKit().Use(Mat.Drone);
            k.Loft(20, new[] { 1.72, 0, 0, 0.01, 0.01, 2 }, new[] { 1.55, 0, 0.0, 0.12, 0.1, 2.2 }, new[] { 1.1, 0, 0.02, 0.21, 0.18, 2.3 }, new[] { 0.2, 0, 0.03, 0.25, 0.2, 2.4 }, new[] { -1.2, 0, 0.03, 0.24, 0.19, 2.4 }, new[] { -1.55, 0, 0.03, 0.16, 0.14, 2.2 });
            k.Wing(new Vec3(0.1, 0, 1.25), 2.55, new Vec3(1.25, 0, -0.78), 0.56, 0.07, true);
            foreach (int s in new[] { -1, 1 }) { k.Wing(new Vec3(s * 1.25, 0, -0.72), 0.66, new Vec3(s * 1.25, 0.42, -1.05), 0.38, 0.05); k.Wing(new Vec3(s * 1.25, 0, -0.72), 0.66, new Vec3(s * 1.25, -0.3, -1.0), 0.38, 0.05); }
            k.Use(Mat.DarkMetal); k.Cyl(0, 0.03, -1.5, 0, 0.03, -1.74, 0.09, 0.05, 14); foreach (int s in new[] { -1, 1 }) k.Cyl(s * 0.1, 0.03, -1.45, s * 0.27, 0.03, -1.45, 0.06, 0.06, 10);
            Prop(k, 0, 0.03, -1.72, 0.42, 2);
            return k.M;
        }

        /// <summary>Диск гвинта: тонка напівпрозора площина.</summary>
        private static void Prop(MeshKit k, double x, double y, double z, double r, int blades)
        {
            Mat m = k.Mat; k.Use(Mat.Blade);
            for (int i = 0; i < blades; i++) { k.Push(Xf.Move(x, y, z) * Xf.RotZ(i * 360.0 / blades)); k.Box(0, r / 2, 0, r * 0.12, r, 0.015, 0.004); k.Pop(); }
            k.Use(m);
        }

        private static MeshData Cruise()
        {
            var k = new MeshKit().Use(Mat.Drone);
            k.Loft(24, new[] { 3.7, 0, 0, 0.01, 0.01, 2 }, new[] { 3.5, 0, 0, 0.14, 0.11, 2.2 }, new[] { 3.0, 0, 0, 0.27, 0.22, 2.6 }, new[] { 2.2, 0, 0, 0.35, 0.29, 3 }, new[] { -2.4, 0, 0, 0.35, 0.29, 3 }, new[] { -3.3, 0, 0, 0.24, 0.22, 2.4 }, new[] { -3.72, 0, 0, 0.13, 0.13, 2 });
            k.Wing(new Vec3(0.3, 0.05, 0.55), 0.72, new Vec3(2.15, 0.05, 0.2), 0.42, 0.09, true);
            k.Wing(new Vec3(0.15, 0, -2.9), 0.62, new Vec3(0.9, 0.05, -3.2), 0.36, 0.08, true); k.Wing(new Vec3(0, 0.15, -2.9), 0.62, new Vec3(0, 0.82, -3.25), 0.34, 0.08);
            k.Use(Mat.DarkMetal); k.Box(0, -0.38, -2.0, 0.06, 0.2, 0.5); k.Push(Xf.Move(0, -0.6, -2.0)); k.Lathe(18, 0.62, 0.0, 0.62, 0.11, 0.56, 0.16, -0.4, 0.17, -0.65, 0.11, -0.65, 0.0); k.Pop();
            return k.M;
        }

        private static MeshData Recon()
        {
            var k = new MeshKit().Use(Mat.Drone);
            k.Loft(18, new[] { 0.95, 0, 0, 0.05, 0.05, 2 }, new[] { 0.75, 0, 0, 0.11, 0.12, 2.4 }, new[] { 0.1, 0, 0.01, 0.12, 0.13, 2.8 }, new[] { -0.4, 0, 0.03, 0.07, 0.08, 2.4 }, new[] { -0.95, 0, 0.05, 0.03, 0.03, 2 });
            k.Wing(new Vec3(0, 0.15, 0.28), 0.34, new Vec3(1.55, 0.2, 0.22), 0.2, 0.11, true);
            k.Wing(new Vec3(0, 0.05, -0.72), 0.2, new Vec3(0.42, 0.06, -0.76), 0.13, 0.08, true); k.Wing(new Vec3(0, 0.05, -0.7), 0.22, new Vec3(0, 0.34, -0.8), 0.13, 0.08);
            k.Use(Mat.DarkMetal); k.Ball(0, -0.13, 0.35, 0.07, 0.07, 0.07, 12); k.Cyl(0, 0, 0.95, 0, 0, 1.02, 0.04, 0.02, 10); Prop(k, 0, 0, 1.0, 0.22, 2);
            return k.M;
        }

        /// <summary>Двомоторний реактивний літак. flat = плаский ніс із широкою кабіною.</summary>
        private static MeshData Jet(double len, double span, bool flat, Mat skin)
        {
            var k = new MeshKit().Use(skin);
            double h = len / 2, w = span / 2, u = len / 22;
            double nose = flat ? 1.05 : 0.55, ny = flat ? 0.42 : 0.5;
            // носова частина
            k.Loft(28, new[] { h, 0, 0.1 * u, 0.02, 0.02, 2 }, new[] { h - 0.6 * u, 0, 0.1 * u, 0.3 * nose * u, 0.22 * u, 2 }, new[] { h - 1.9 * u, 0, 0.14 * u, 0.78 * nose * u, ny * u, 2.2 },
                new[] { h - 3.6 * u, 0, 0.25 * u, 0.98 * nose * u + 0.15, 0.78 * u, 2.3 }, new[] { h - 5.6 * u, 0, 0.3 * u, 1.02 * nose * u + 0.18, 0.92 * u, 2.4 }, new[] { h - 8.5 * u, 0, 0.28 * u, 1.05 * u, 0.78 * u, 2.5 },
                new[] { h - 13 * u, 0, 0.2 * u, 0.9 * u, 0.5 * u, 2.5 }, new[] { h - 18.5 * u, 0, 0.1 * u, 0.42 * u, 0.3 * u, 2.2 }, new[] { -h + (flat ? 0 : 1.5 * u), 0, 0.08 * u, 0.1 * u, 0.1 * u, 2 });
            // центроплан і мотогондоли
            k.Loft(24, new[] { h - 6 * u, 0, 0.12 * u, 0.9 * u, 0.06 * u, 2.2 }, new[] { h - 8.6 * u, 0, 0.08 * u, 1.9 * u, 0.3 * u, 2.6 }, new[] { h - 13 * u, 0, 0.05 * u, 2.1 * u, 0.34 * u, 3 }, new[] { h - 18.8 * u, 0, 0.02 * u, 1.75 * u, 0.16 * u, 3 });
            foreach (int s in new[] { -1, 1 })
            {
                double x = s * 1.18 * u;
                k.Use(skin); k.Loft(20, new[] { h - 8.2 * u, x, -0.42 * u, 0.5 * u, 0.5 * u, 5 }, new[] { h - 11 * u, x, -0.36 * u, 0.56 * u, 0.56 * u, 3.4 }, new[] { h - 15 * u, x, -0.2 * u, 0.62 * u, 0.6 * u, 2.2 }, new[] { h - 19 * u, x, -0.1 * u, 0.56 * u, 0.56 * u, 2 });
                k.Use(Mat.DarkMetal); k.Box(x, -0.42 * u, h - 8.18 * u, 0.82 * u, 0.82 * u, 0.04, 0.01);
                k.Push(Xf.Move(x, -0.1 * u, h - 19 * u)); k.Lathe(22, 0.1, 0.55 * u, -0.6 * u, 0.5 * u, -1.25 * u, 0.38 * u, -1.2 * u, 0.32 * u, -0.2 * u, 0.36 * u, -0.2 * u, 0); k.Pop();
                k.Use(skin);
                k.Wing(new Vec3(s * 1.5 * u, 0.1 * u, h - 8.6 * u), 7.2 * u, new Vec3(s * w, 0.02 * u, h - 14.2 * u), 1.7 * u, 0.05);
                k.Wing(new Vec3(s * 1.5 * u, 0.02 * u, h - 17.3 * u), 3.3 * u, new Vec3(s * 4.6 * u, -0.05 * u, h - 20.0 * u), 1.4 * u, 0.04);
                k.Wing(new Vec3(s * 1.72 * u, 0.3 * u, h - 15.4 * u), 3.7 * u, new Vec3(s * 1.9 * u, 3.5 * u, h - 18.6 * u), 1.5 * u, 0.04);
                if (flat) k.Wing(new Vec3(s * 1.0 * u, 0.2 * u, h - 5.4 * u), 2.0 * u, new Vec3(s * 3.1 * u, 0.28 * u, h - 6.9 * u), 0.8 * u, 0.05);
                // підвіски
                k.Use(Mat.White); foreach (double q in new[] { 0.45, 0.66 }) { double px = s * w * q, pz = h - MathEx.Lerp(9.5, 13.6, q) * u; k.Push(Xf.Move(px, -0.42 * u, pz - 1.2 * u)); k.Lathe(12, 1.9 * u, 0, 1.55 * u, 0.1, -1.5 * u, 0.1, -1.5 * u, 0); k.Pop(); }
            }
            k.Use(Mat.Glass);
            k.Loft(18, new[] { h - 2.7 * u, 0, 0.68 * u, 0.06, 0.04, 2 }, new[] { h - 3.6 * u, 0, 0.86 * u, 0.46 * nose * u + 0.12, 0.42 * u, 2.2 }, new[] { h - 4.9 * u, 0, 0.98 * u, 0.5 * nose * u + 0.14, 0.5 * u, 2.2 }, new[] { h - 6.5 * u, 0, 0.95 * u, 0.3 * u, 0.26 * u, 2 }, new[] { h - 7.3 * u, 0, 0.9 * u, 0.05, 0.05, 2 });
            return k.M;
        }

        private static MeshData Cargo()
        {
            var k = new MeshKit().Use(Mat.Jet);
            k.Loft(26, new[] { 11.9, 0, -0.1, 0.1, 0.1, 2 }, new[] { 11.2, 0, 0, 0.75, 0.7, 2 }, new[] { 9.8, 0, 0.15, 1.3, 1.25, 2.1 }, new[] { 8, 0, 0.2, 1.45, 1.45, 2.1 }, new[] { -3.5, 0, 0.2, 1.45, 1.45, 2.1 }, new[] { -8, 0, 0.75, 0.9, 0.95, 2.1 }, new[] { -11.9, 0, 1.4, 0.15, 0.3, 2 });
            k.Wing(new Vec3(0, 1.6, 2.2), 3.5, new Vec3(14.6, 1.3, 1.3), 1.1, 0.13, true);
            k.Wing(new Vec3(0, 1.4, -8.9), 2.3, new Vec3(4.9, 1.6, -9.6), 1.2, 0.1, true); k.Wing(new Vec3(0, 1.5, -7.2), 4, new Vec3(0, 6.3, -10.1), 1.6, 0.1);
            foreach (int s in new[] { -1, 1 })
            {
                k.Push(Xf.Move(s * 3.95, 1.2, 1.5)); k.Lathe(20, 2.9, 0.1, 2.7, 0.42, 1.6, 0.6, -1.5, 0.55, -3.2, 0.2); k.Use(Mat.DarkMetal); k.Ball(0, 0, 2.9, 0.22, 0.22, 0.35, 12); Prop(k, 0, 0, 2.95, 1.9, 4); k.Use(Mat.Jet); k.Pop();
            }
            k.Use(Mat.Glass); k.Loft(16, new[] { 10.7, 0, 0.7, 0.3, 0.1, 2.4 }, new[] { 10.1, 0, 0.98, 0.95, 0.36, 2.8 }, new[] { 9.2, 0, 1.2, 0.95, 0.26, 2.6 });
            return k.M;
        }

        private static MeshData Helicopter()
        {
            var k = new MeshKit().Use(Mat.JetDark);
            k.Loft(22, new[] { 6.2, 0, -0.3, 0.1, 0.1, 2 }, new[] { 5.6, 0, -0.25, 0.55, 0.45, 2.3 }, new[] { 4.2, 0, 0, 0.9, 0.85, 2.6 }, new[] { 2.2, 0, 0.1, 0.95, 1.05, 2.8 }, new[] { -1.2, 0, 0.15, 0.85, 0.95, 2.6 }, new[] { -3.6, 0, 0.35, 0.4, 0.5, 2.3 }, new[] { -7.2, 0, 0.6, 0.15, 0.2, 2 });
            k.Wing(new Vec3(0.7, 0.2, 0.7), 1.7, new Vec3(3.6, 0.05, 0.35), 1.1, 0.13, true); k.Wing(new Vec3(0, 0.5, -5.9), 1.7, new Vec3(0, 2.3, -6.7), 1, 0.1); k.Wing(new Vec3(0, 0.5, -5.8), 1.1, new Vec3(1.6, 0.5, -6), 0.8, 0.1, true);
            foreach (int s in new[] { -1, 1 }) { k.Use(Mat.JetDark); k.Push(Xf.Move(s * 0.95, 0.85, -0.1)); k.Lathe(16, 1.3, 0.2, 1.2, 0.36, -1.1, 0.36, -1.6, 0.24); k.Pop(); k.Use(Mat.DarkMetal); foreach (double x in new[] { 1.9, 2.9 }) k.Cyl(s * x, -0.25, 1.1, s * x, -0.25, -0.8, 0.2, 0.2, 14); }
            k.Use(Mat.DarkMetal); k.Cyl(0, 1, 0.1, 0, 3.1, 0.1, 0.16, 0.12, 14);
            k.Use(Mat.Blade); foreach (double y in new[] { 2.0, 3.05 }) for (int i = 0; i < 3; i++) { k.Push(Xf.Move(0, y, 0.1) * Xf.RotY(i * 120 + y * 40)); k.Box(0, 0, 3.7, 0.5, 0.04, 6.9, 0.01); k.Pop(); }
            k.Use(Mat.Glass); k.Loft(16, new[] { 5.1, 0, 0.3, 0.1, 0.05, 2 }, new[] { 4.2, 0, 0.75, 0.7, 0.45, 2.4 }, new[] { 3.0, 0, 1.0, 0.72, 0.42, 2.4 }, new[] { 2.1, 0, 1.05, 0.3, 0.15, 2 });
            return k.M;
        }

        private static MeshData Bomb()
        {
            var k = new MeshKit().Use(Mat.Drone);
            k.Lathe(20, 1.6, 0, 1.45, 0.1, 1.1, 0.18, 0.4, 0.24, -0.7, 0.24, -1.4, 0.15, -1.6, 0.12, -1.6, 0);
            k.Wing(new Vec3(0.1, 0.28, 0.35), 0.34, new Vec3(1.35, 0.28, -0.05), 0.22, 0.1, true); k.Box(0, 0.28, 0.05, 0.22, 0.1, 1.5, 0.02);
            for (int i = 0; i < 4; i++) { k.Push(Xf.Move(0, 0, 0) * Xf.RotZ(45 + i * 90)); k.Wing(new Vec3(0.12, 0, -1.1), 0.5, new Vec3(0.36, 0, -1.25), 0.35, 0.04); k.Pop(); }
            return k.M;
        }

        private static MeshData Seeker()
        {
            var k = new MeshKit().Use(Mat.White);
            k.Lathe(20, 2.35, 0, 2.0, 0.1, 1.5, 0.17, 1.2, 0.18, -2.3, 0.18, -2.35, 0.12, -2.35, 0);
            for (int i = 0; i < 4; i++)
            {
                k.Push(Xf.RotZ(45 + i * 90)); k.Use(Mat.White); k.Push(Xf.Move(0.27, 0, 0)); k.Lathe(12, 0.5, 0.0, 0.2, 0.08, -2.1, 0.085, -2.2, 0.07, -2.2, 0); k.Pop();
                k.Use(Mat.JetDark); k.Wing(new Vec3(0.18, 0, -0.2), 0.9, new Vec3(0.55, 0, -0.75), 0.3, 0.03); k.Wing(new Vec3(0.2, 0, -1.85), 0.42, new Vec3(0.48, 0, -2.0), 0.28, 0.04); k.Pop();
            }
            return k.M;
        }
    }
}
