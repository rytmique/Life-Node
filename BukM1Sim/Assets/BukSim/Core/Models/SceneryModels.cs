using System;

namespace BukSim.Core
{
    /// <summary>Місто, ТЕЦ, підстанція, хати, дерева.</summary>
    public static class SceneryModels
    {
        /// <summary>Панелька. UV рахують вікна: одна комірка текстури = одне вікно.</summary>
        public static MeshData Block(int floors, int sections, int seed)
        {
            var k = new MeshKit(); double w = sections * 18, d = 12, h = floors * 2.9 + 1.2; int cols = sections * 6;
            Walls(k, Mat.Panels, w, d, h, cols, floors, 4);
            k.Use(Mat.Roof); k.Box(0, h + 0.1, 0, w + 0.4, 0.5, d + 0.4, 0.05);
            for (int i = 0; i < sections; i++) { k.Use(Mat.Concrete); k.Box(-w / 2 + 9 + i * 18, h + 1.3, 1, 3.2, 2.2, 3, 0.05); k.Box(-w / 2 + 9 + i * 18, 2.7, d / 2 + 0.9, 3, 0.2, 1.8, 0.03); }
            var r = new Rng((ulong)seed + 9); k.Use(Mat.DarkMetal); for (int i = 0; i < 4; i++) { double x = r.Range(-w * 0.4, w * 0.4); k.Cyl(x, h, -2, x, h + r.Range(2, 4.5), -2, 0.04, 0.03, 5); }
            return k.M;
        }

        private static void Walls(MeshKit k, Mat m, double w, double d, double h, int cols, int rows, int side)
        {
            k.Use(m); double a = w / 2, b = d / 2;
            k.Quad(new Vec3(-a, 0, b), new Vec3(a, 0, b), new Vec3(a, h, b), new Vec3(-a, h, b), new Vec3(0, 0, 1), 0, 0, cols, rows);
            k.Quad(new Vec3(a, 0, -b), new Vec3(-a, 0, -b), new Vec3(-a, h, -b), new Vec3(a, h, -b), new Vec3(0, 0, -1), 0, 0, cols, rows);
            k.Quad(new Vec3(a, 0, b), new Vec3(a, 0, -b), new Vec3(a, h, -b), new Vec3(a, h, b), new Vec3(1, 0, 0), 0, 0, side, rows);
            k.Quad(new Vec3(-a, 0, -b), new Vec3(-a, 0, b), new Vec3(-a, h, b), new Vec3(-a, h, -b), new Vec3(-1, 0, 0), 0, 0, side, rows);
        }

        public static MeshData House(int seed)
        {
            var r = new Rng((ulong)seed * 7 + 1); var k = new MeshKit(); double w = r.Range(8, 12), d = r.Range(6.5, 8.5), h = 2.9, t = h + r.Range(2.2, 3.2);
            Walls(k, Mat.Brick, w, d, h, 3, 1, 2);
            k.Use(Mat.Roof); k.Extrude(-w / 2 - 0.5, w / 2 + 0.5, -d / 2 - 0.6, h - 0.15, d / 2 + 0.6, h - 0.15, 0, t);
            k.Use(Mat.Concrete); k.Box(w * 0.25, t - 0.2, 0.9, 0.6, 1.9, 0.6, 0.03);
            return k.M;
        }

        public static MeshData PowerPlant()
        {
            var k = new MeshKit();
            k.Push(Xf.Move(0, 0, 0)); Walls(k, Mat.Panels, 120, 34, 32, 30, 5, 8); k.Use(Mat.Roof).Box(0, 32.3, 0, 121, 0.9, 35, 0.1); k.Pop();
            k.Push(Xf.Move(18, 0, 30)); Walls(k, Mat.Concrete, 84, 26, 20, 20, 3, 6); k.Use(Mat.Roof).Box(0, 20.3, 0, 85, 0.8, 27, 0.1); k.Pop();
            foreach (double x in new[] { -42.0, 6, 50 })
            {
                k.Use(Mat.Stripes); k.Push(Xf.Move(x, 0, -44) * Xf.RotX(-90)); k.Lathe(28, 0, 5.2, 120, 3.1); k.Use(Mat.DarkMetal); k.Lathe(28, 120, 3.1, 120, 2.5, 112, 2.5); k.Pop();
                for (int i = 1; i < 5; i++) { k.Use(Mat.DarkMetal); k.Push(Xf.Move(x, i * 24, -44) * Xf.RotX(-90)); double r = MathEx.Lerp(5.2, 3.1, i / 5.0); k.Lathe(28, 0, r, 0, r + 0.9, 0.25, r + 0.9, 0.25, r); k.Pop(); }
            }
            foreach (double x in new[] { -125.0, -190 })
            {
                k.Use(Mat.Concrete); k.Push(Xf.Move(x, 0, 10) * Xf.RotX(-90));
                var p = new double[22]; for (int i = 0; i <= 10; i++) { double t = i / 10.0; p[i * 2] = 4 + t * 76; p[i * 2 + 1] = 17 + 13 * Math.Pow(Math.Abs(t - 0.78) / 0.78, 1.8) ; }
                k.Lathe(44, p); k.Use(Mat.DarkMetal); k.Lathe(44, 78, 17.0, 70, 16.6); k.Pop();
                for (int i = 0; i < 22; i++) { double a = i * 2 * Math.PI / 22, c = Math.Cos(a), s = Math.Sin(a); k.Use(Mat.Concrete); k.Cyl(x + c * 31, 0, 10 + s * 31, x + c * 29.5, 4.4, 10 + s * 29.5, 0.4, 0.4, 6); }
            }
            k.Use(Mat.Metal); for (int i = 0; i < 6; i++) { k.Cyl(-50 + i * 14, 0, 62, -50 + i * 14, 9, 62, 5.4, 5.4, 26); }
            k.Use(Mat.DarkMetal); for (int i = 0; i < 3; i++) k.Cyl(-60, 9 + i * 1.3, 48, 62, 9 + i * 1.3, 48, 0.45, 0.45, 10);
            return k.M;
        }

        public static MeshData Substation()
        {
            var k = new MeshKit();
            k.Use(Mat.Concrete); k.Box(0, 0.05, 0, 90, 0.2, 64, 0.05);
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 5; i++)
                {
                    double x = -34 + i * 17, z = -22 + r * 20;
                    k.Use(Mat.Metal); Lattice(k, x - 5, z, 12); Lattice(k, x + 5, z, 12); k.Box(x, 12, z, 11, 0.5, 0.5, 0.05);
                    for (int q = -1; q <= 1; q++) { k.Use(Mat.Brick); k.Cyl(x + q * 3, 11.7, z, x + q * 3, 10.2, z, 0.13, 0.13, 8); k.Use(Mat.Cable); if (r < 2) k.Cyl(x + q * 3, 10.2, z, x + q * 3, 10.2, z + 20, 0.03, 0.03, 4); }
                    if (i % 2 != 0) continue;
                    k.Use(Mat.PlainGreen); k.Box(x, 2.2, z + 8, 4.6, 3.6, 3.2, 0.1); for (int q = 0; q < 6; q++) k.Box(x - 2 + q * 0.8, 2, z + 10.1, 0.15, 2.8, 0.9, 0.02); k.Cyl(x - 2, 4.9, z + 8, x + 2, 4.9, z + 8, 0.5, 0.5, 14);
                    k.Use(Mat.Brick); for (int q = -1; q <= 1; q++) k.Cyl(x + q * 1.3, 4, z + 7.2, x + q * 1.5, 6.4, z + 7, 0.2, 0.12, 10);
                }
            k.Use(Mat.Concrete); k.Box(38, 2, 26, 12, 4, 8, 0.1); return k.M;
        }

        private static void Lattice(MeshKit k, double x, double z, double h)
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl(x + a * 0.6, 0, z + b * 0.6, x + a * 0.25, h, z + b * 0.25, 0.06, 0.05, 5);
            for (int i = 0; i < 6; i++) { double t0 = i / 6.0, t1 = (i + 1) / 6.0, r0 = MathEx.Lerp(0.6, 0.25, t0), r1 = MathEx.Lerp(0.6, 0.25, t1); foreach (int b in new[] { -1, 1 }) { k.Cyl(x - r0, h * t0, z + b * r0, x + r1, h * t1, z + b * r1, 0.035, 0.035, 4); k.Cyl(x + b * r0, h * t0, z - r0, x + b * r1, h * t1, z + r1, 0.035, 0.035, 4); } }
        }

        public static MeshData Pylon()
        {
            var k = new MeshKit().Use(Mat.Metal); k.Push(Xf.Scale(3.2, 1, 3.2)); Lattice(k, 0, 0, 30); k.Pop();
            foreach (double y in new[] { 20.0, 24.5, 29 }) { k.Box(0, y, 0, y > 22 && y < 27 ? 13 : 9, 0.3, 0.3, 0.03); foreach (int s in new[] { -1, 1 }) k.Cyl(s * (y > 22 && y < 27 ? 6.3 : 4.3), y, 0, s * (y > 22 && y < 27 ? 6.3 : 4.3), y - 1.8, 0, 0.1, 0.1, 6); }
            return k.M;
        }

        /// <summary>Дерево: стовбур і кілька площин з листям. Розмір 1 = метр.</summary>
        public static MeshData Tree(int seed)
        {
            var r = new Rng((ulong)seed * 31 + 5); var k = new MeshKit();
            double h = r.Range(8, 12), cw = h * r.Range(0.56, 0.8);
            k.Use(Mat.Wood); k.Cyl(0, -0.3, 0, r.Gauss(0.15), h * 0.55, r.Gauss(0.15), 0.2, 0.08, 7);
            k.Use(Mat.Foliage);
            for (int i = 0; i < 3; i++)
            {
                k.Push(Xf.RotY(i * 60 + r.Range(-8, 8)));
                k.Quad(new Vec3(-cw / 2, h * 0.1, 0), new Vec3(cw / 2, h * 0.1, 0), new Vec3(cw / 2, h, 0), new Vec3(-cw / 2, h, 0), new Vec3(0, 0.55, 1)); k.Pop();
            }
            for (int i = 0; i < 2; i++) { double y = h * (0.42 + i * 0.24), q = cw * (0.5 - i * 0.1); k.Push(Xf.Move(0, y, 0) * Xf.RotX(r.Range(-14, 14)) * Xf.RotY(i * 45)); k.Quad(new Vec3(-q, 0, -q), new Vec3(q, 0, -q), new Vec3(q, 0, q), new Vec3(-q, 0, q), Vec3.Up); k.Pop(); }
            return k.M;
        }
    }
}
