using System;

namespace BukSim.Core
{
    /// <summary>Бойові машини: шасі спільне, надбудови різні.</summary>
    public static class VehicleModels
    {
        public const double DeckY = 1.72;

        // ---------- гусеничне шасі ----------

        public static void Chassis(MeshKit k, double zBack = -3.95, double zFront = 4.15)
        {
            // корпус: днище, вертикальні борти, скошений ніс
            k.Use(Mat.Camo);
            k.Extrude(-1.06, 1.06, zBack + 0.15, 0.55, zFront - 0.9, 0.48, zFront - 0.12, 0.92, zFront - 0.25, 1.22, zFront - 1.55, DeckY, zBack + 0.1, DeckY, zBack, 1.3);
            // полиці над гусеницями
            foreach (int s in new[] { -1, 1 })
            {
                double x0 = s * 1.05, x1 = s * 1.62;
                k.Use(Mat.Camo);
                k.Extrude(Math.Min(x0, x1), Math.Max(x0, x1), zBack + 0.05, 1.2, zFront - 0.75, 1.2, zFront - 0.55, 1.27, zFront - 1.62, DeckY, zBack + 0.05, DeckY);
                // ящики ЗІП і решітки на полицях
                for (int i = 0; i < 5; i++)
                {
                    double z = zBack + 0.75 + i * 1.22;
                    k.Box(s * 1.635, 1.47, z, 0.05, 0.36, 1.06, 0.015);
                    k.Use(Mat.DarkMetal); k.Box(s * 1.668, 1.52, z - 0.3, 0.02, 0.05, 0.12, 0.004); k.Box(s * 1.668, 1.52, z + 0.3, 0.02, 0.05, 0.12, 0.004); k.Use(Mat.Camo);
                }
                // гумовий фартух
                k.Use(Mat.Rubber); k.Box(s * 1.625, 1.1, (zBack + zFront) / 2 - 0.35, 0.02, 0.22, zFront - zBack - 1.0, 0.004);
                // бризковики
                k.Push(Xf.Move(s * 1.34, 1.13, zFront - 0.42) * Xf.RotX(-35)); k.Box(0, 0, 0, 0.55, 0.02, 0.42, 0.004); k.Pop();
                k.Box(s * 1.34, 1.05, zBack - 0.02, 0.55, 0.36, 0.02, 0.004);
                Track(k, s, zBack, zFront);
                // фари з захистом
                k.Use(Mat.DarkMetal); k.Cyl(s * 0.86, 1.3, zFront - 0.42, s * 0.86, 1.3, zFront - 0.22, 0.1, 0.12, 16);
                k.Use(Mat.Glass); k.Cyl(s * 0.86, 1.3, zFront - 0.221, s * 0.86, 1.3, zFront - 0.205, 0.108, 0.1, 16);
                k.Use(Mat.Camo); k.Tube(0.012, 6, s * 0.72, 1.18, zFront - 0.3, s * 0.72, 1.3, zFront - 0.1, s * 0.72, 1.44, zFront - 0.42); k.Tube(0.012, 6, s * 1.0, 1.18, zFront - 0.3, s * 1.0, 1.3, zFront - 0.1, s * 1.0, 1.44, zFront - 0.42);
                // буксирні гаки
                k.Use(Mat.DarkMetal); k.Box(s * 0.6, 0.86, zFront - 0.12, 0.1, 0.16, 0.16, 0.02); k.Tube(0.025, 8, s * 0.6, 0.78, zFront - 0.04, s * 0.6, 0.72, zFront + 0.03, s * 0.6, 0.84, zFront + 0.05, s * 0.6, 0.9, zFront - 0.03);
            }
            // хвилевідбивач і трос
            k.Use(Mat.Camo); k.Push(Xf.Move(0, 1.5, zFront - 0.86) * Xf.RotX(-20)); k.Box(0, 0.06, 0, 1.9, 0.16, 0.03); k.Pop();
            k.Use(Mat.DarkMetal); k.Tube(0.018, 6, -0.9, 1.05, zFront - 0.13, -0.3, 0.98, zFront - 0.08, 0.3, 0.98, zFront - 0.08, 0.9, 1.05, zFront - 0.13);
            // люки механіка
            k.Use(Mat.Camo);
            foreach (int s in new[] { -1, 1 })
            {
                k.Cyl(s * 0.55, DeckY, zFront - 2.05, s * 0.55, DeckY + 0.07, zFront - 2.05, 0.3, 0.28, 22);
                k.Box(s * 0.55, DeckY + 0.09, zFront - 1.72, 0.4, 0.14, 0.12, 0.02);
                k.Use(Mat.Glass); k.Box(s * 0.55, DeckY + 0.1, zFront - 1.657, 0.32, 0.08, 0.01, 0.002); k.Use(Mat.Camo);
            }
            // корма: жалюзі двигуна, вихлоп, ліхтарі
            for (int i = 0; i < 9; i++) { k.Push(Xf.Move(0, DeckY + 0.025, zBack + 0.35 + i * 0.1) * Xf.RotX(30)); k.Use(Mat.DarkMetal).Box(0, 0, 0, 1.5, 0.015, 0.08, 0.003); k.Pop(); }
            k.Use(Mat.DarkMetal); k.Cyl(1.2, 1.5, zBack + 0.1, 1.2, 1.5, zBack - 0.22, 0.13, 0.13, 16);
            k.Use(Mat.Lamp); k.Box(-1.35, 1.48, zBack + 0.03, 0.12, 0.07, 0.03, 0.01); k.Box(1.48, 1.48, zBack + 0.03, 0.1, 0.07, 0.03, 0.01);
        }

        private static void Track(MeshKit k, int s, double zBack, double zFront)
        {
            double x = s * 1.34;
            double zi = zFront - 0.72, zs = zBack + 0.52, zw0 = zi - 0.78, zw1 = zs + 0.72;
            // сім котків, зірочка, лінивець, підтримувальні ролики
            for (int i = 0; i < 7; i++) Wheel(k, x, 0.42, MathEx.Lerp(zw0, zw1, i / 6.0), 0.36, s);
            for (int i = 0; i < 4; i++) { double z = MathEx.Lerp(zw0 - 0.4, zw1 + 0.4, i / 3.0); k.Use(Mat.Rubber); k.Cyl(x - 0.16, 1.06, z, x + 0.16, 1.06, z, 0.11, 0.11, 14); }
            Wheel(k, x, 0.74, zi, 0.3, s);
            k.Use(Mat.DarkMetal); k.Cyl(x - 0.17, 0.76, zs, x + 0.17, 0.76, zs, 0.25, 0.25, 20); k.Cyl(x + s * 0.17, 0.76, zs, x + s * 0.24, 0.76, zs, 0.13, 0.09, 14);
            for (int i = 0; i < 13; i++) foreach (int q in new[] { -1, 1 }) { k.Push(Xf.Move(x + q * 0.13, 0.76, zs) * Xf.RotX(i * 360 / 13.0)); k.Box(0, 0.28, 0, 0.05, 0.1, 0.07, 0.01); k.Pop(); }

            // стрічка: контур навколо котків, траки окремими коробками
            double[] path = { zw0, 0.06, zi - 0.05, 0.385, zi + 0.26, 0.5, zi + 0.35, 0.74, zi + 0.25, 0.99, zi, 1.09, (zi + zs) / 2, 1.16, zs, 1.1, zs - 0.27, 0.98, zs - 0.35, 0.76, zs - 0.26, 0.52, zw1, 0.06 };
            int n = path.Length / 2; double total = 0;
            var len = new double[n];
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; len[i] = Math.Sqrt(Sq(path[j * 2] - path[i * 2]) + Sq(path[j * 2 + 1] - path[i * 2 + 1])); total += len[i]; }
            int links = (int)(total / 0.155); double step = total / links;
            k.Use(Mat.Metal);
            for (int i = 0; i < links; i++)
            {
                double d = i * step; int e = 0;
                while (d > len[e]) { d -= len[e]; e++; }
                int j = (e + 1) % n; double t = d / len[e];
                double z = MathEx.Lerp(path[e * 2], path[j * 2], t), y = MathEx.Lerp(path[e * 2 + 1], path[j * 2 + 1], t);
                double a = Math.Atan2(path[j * 2 + 1] - path[e * 2 + 1], path[j * 2] - path[e * 2]) * MathEx.Rad2Deg;
                k.Push(Xf.Move(x, y, z) * Xf.RotX(-a));
                k.Box(0, 0, 0, 0.48, 0.045, 0.125, 0.008); k.Box(0, -0.035, 0, 0.44, 0.035, 0.03, 0.006); k.Box(0, 0.05, 0, 0.05, 0.08, 0.06, 0.01);
                k.Pop();
            }
        }

        private static double Sq(double v) => v * v;

        private static void Wheel(MeshKit k, double x, double y, double z, double r, int side)
        {
            k.Push(Xf.Move(x, y, z) * Xf.RotY(90 * side));
            foreach (double c in new[] { -0.11, 0.11 })
            {
                k.Use(Mat.Rubber); k.Push(Xf.Move(0, 0, c)); k.Lathe(26, -0.075, r - 0.06, -0.075, r - 0.01, -0.06, r, 0.06, r, 0.075, r - 0.01, 0.075, r - 0.06); k.Pop();
                k.Use(Mat.Camo); k.Push(Xf.Move(0, 0, c)); k.Lathe(26, -0.05, 0.05, -0.05, r - 0.06, 0.05, r - 0.06, 0.05, r - 0.085, 0.0, r - 0.11, 0.01, 0.12, 0.07, 0.1, 0.07, 0); k.Pop();
            }
            k.Use(Mat.DarkMetal);
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; k.Cyl(Math.Cos(a) * 0.145, Math.Sin(a) * 0.145, 0.1, Math.Cos(a) * 0.145, Math.Sin(a) * 0.145, 0.145, 0.014, 0.012, 6); }
            k.Pop();
        }

        // ---------- СОУ: корпус, башта, стріла, ракета ----------

        public static MeshData TelarHull()
        {
            var k = new MeshKit();
            Chassis(k);
            k.Use(Mat.Camo); k.Cyl(0, DeckY, 0, 0, DeckY + 0.06, 0, 1.32, 1.32, 40);
            return k.M;
        }

        /// <summary>Башта, початок координат на погоні (висота палуби), дивиться вперед по z.</summary>
        public static MeshData TelarTurret()
        {
            var k = new MeshKit();
            k.Use(Mat.DarkMetal); k.Cyl(0, 0.04, 0, 0, 0.14, 0, 1.28, 1.28, 40);
            k.Use(Mat.Camo);
            // нижня платформа і бокові апаратні відсіки
            k.Extrude(-1.38, 1.38, -2.35, 0.14, 1.0, 0.14, 1.15, 0.3, 1.1, 0.52, -2.45, 0.52);
            foreach (int s in new[] { -1, 1 })
            {
                double a = s * 0.86, b = s * 1.42;
                k.Extrude(Math.Min(a, b), Math.Max(a, b), -2.3, 0.5, 0.95, 0.5, 1.02, 0.66, 0.62, 1.16, -2.2, 1.16, -2.42, 0.9);
                for (int i = 0; i < 3; i++)
                {
                    double z = -1.72 + i * 0.96;
                    k.Box(s * 1.432, 0.83, z, 0.03, 0.5, 0.84, 0.012);
                    k.Use(Mat.DarkMetal); foreach (double q in new[] { -0.3, 0.3 }) k.Box(s * 1.452, 0.83, z + q, 0.016, 0.12, 0.035, 0.004);
                    k.Use(Mat.Camo); k.Box(s * 1.13, 1.17, z, 0.42, 0.025, 0.7, 0.008);
                }
                // поручні
                k.Use(Mat.DarkMetal); k.Tube(0.014, 6, s * 1.3, 1.16, -1.9, s * 1.3, 1.28, -1.9, s * 1.3, 1.28, -0.9, s * 1.3, 1.16, -0.9); k.Use(Mat.Camo);
                // опори стріли
                k.Extrude(Math.Min(s * 0.62, s * 0.78), Math.Max(s * 0.62, s * 0.78), -2.25, 0.5, -1.05, 0.5, -1.42, 1.3, -1.78, 1.3);
                k.Use(Mat.Metal); k.Cyl(s * 0.6, 1.23, -1.6, s * 0.84, 1.23, -1.6, 0.1, 0.1, 18); k.Use(Mat.Camo);
            }
            // корпус антени: широкий круглий «лоб» під світлим обтікачем
            k.Use(Mat.Camo);
            k.Loft(36, new[] { -1.0, 0, 0.72, 0.76, 0.36, 4.5 }, new[] { -0.5, 0, 0.8, 0.84, 0.46, 4.2 }, new[] { 0.7, 0, 0.84, 0.86, 0.5, 3.6 }, new[] { 1.28, 0, 0.84, 0.86, 0.52, 3.2 });
            k.Use(Mat.DarkMetal);
            k.Loft(36, new[] { 1.26, 0, 0.84, 0.885, 0.545, 3.2 }, new[] { 1.34, 0, 0.84, 0.885, 0.545, 3.2 });
            k.Use(Mat.Radome);
            k.Loft(36, new[] { 1.33, 0, 0.84, 0.86, 0.52, 3.1 }, new[] { 1.62, 0, 0.84, 0.85, 0.51, 2.9 }, new[] { 1.86, 0, 0.84, 0.79, 0.465, 2.6 }, new[] { 2.03, 0, 0.84, 0.64, 0.37, 2.35 }, new[] { 2.12, 0, 0.84, 0.42, 0.24, 2.15 }, new[] { 2.16, 0, 0.84, 0.16, 0.09, 2 }, new[] { 2.165, 0, 0.84, 0.01, 0.01, 2 });
            // планка запитувача над обтікачем
            k.Use(Mat.Camo); k.Box(0, 1.46, 1.02, 1.5, 0.1, 0.14, 0.02); foreach (int s in new[] { -1, 1 }) k.Box(s * 0.5, 1.39, 1.02, 0.06, 0.1, 0.08);
            k.Use(Mat.Radome); k.Box(0, 1.46, 1.096, 1.44, 0.075, 0.02, 0.005);
            // телекамера зліва, оптичний прилад командира справа
            k.Use(Mat.Camo); k.Box(-1.08, 1.3, 0.3, 0.34, 0.3, 0.52, 0.03); k.Cyl(-1.08, 1.3, 0.55, -1.08, 1.3, 0.66, 0.12, 0.13, 20);
            k.Use(Mat.Glass); k.Cyl(-1.08, 1.3, 0.655, -1.08, 1.3, 0.668, 0.11, 0.1, 20);
            k.Use(Mat.Camo); k.Cyl(1.08, 1.16, 0.1, 1.08, 1.27, 0.1, 0.27, 0.25, 24); k.Cyl(1.08, 1.27, 0.1, 1.08, 1.31, 0.1, 0.23, 0.18, 24);
            k.Use(Mat.Glass); for (int i = 0; i < 5; i++) { k.Push(Xf.Move(1.08, 1.22, 0.1) * Xf.RotY(-70 + i * 35)); k.Box(0, 0, 0.265, 0.12, 0.05, 0.02, 0.003); k.Pop(); }
            // антени зв'язку
            k.Use(Mat.DarkMetal); k.Cyl(1.25, 1.16, -2.0, 1.25, 1.34, -2.0, 0.035, 0.03, 10); k.Cyl(1.25, 1.34, -2.0, 1.25, 3.3, -2.0, 0.011, 0.005, 6);
            // задній лист, драбинка, кабелі
            k.Use(Mat.Camo); k.Box(0, 0.78, -2.3, 1.2, 0.5, 0.12, 0.02);
            k.Use(Mat.Cable); k.Tube(0.022, 7, 0.4, 0.95, -2.2, 0.42, 1.12, -2.05, 0.4, 1.2, -1.75); k.Tube(0.022, 7, 0.5, 0.95, -2.2, 0.52, 1.1, -2.05, 0.5, 1.2, -1.75); k.Tube(0.022, 7, -0.45, 0.95, -2.2, -0.47, 1.1, -2.05, -0.45, 1.2, -1.75);
            k.Use(Mat.Metal); k.Cyl(0, 0.66, -0.7, 0, 1.13, -0.95, 0.07, 0.07, 14);
            return k.M;
        }

        /// <summary>Стріла з напрямними. Початок координат на осі підйому.</summary>
        public static MeshData TelarArm()
        {
            var k = new MeshKit().Use(Mat.Camo);
            k.Cyl(-0.62, 0, 0, 0.62, 0, 0, 0.1, 0.1, 18);
            foreach (double x in new[] { -0.93, -0.31, 0.31, 0.93 })
            {
                k.Extrude(x - 0.055, x + 0.055, -0.95, 0.0, 2.55, 0.0, 2.75, 0.07, 2.75, 0.12, -1.0, 0.12);
                k.Use(Mat.Metal); k.Box(x, 0.135, 0.9, 0.05, 0.03, 3.6, 0.006); k.Use(Mat.Camo);
                k.Box(x, 0.1, -0.85, 0.16, 0.2, 0.22, 0.02); k.Box(x, 0.1, 2.2, 0.14, 0.14, 0.16, 0.02);
            }
            foreach (double z in new[] { -0.7, 0.25, 1.3, 2.35 }) k.Box(0, -0.03, z, 2.0, 0.11, 0.16, 0.02);
            foreach (int s in new[] { -1, 1 }) k.Extrude(Math.Min(s * 0.5, s * 0.58), Math.Max(s * 0.5, s * 0.58), -0.3, -0.1, 0.35, -0.1, 1.3, -0.03, 1.3, 0.02, -0.3, 0.02);
            k.Use(Mat.Cable); foreach (double x in new[] { -0.75, -0.13, 0.5, 1.1 }) k.Tube(0.014, 6, x, -0.02, -0.7, x - 0.05, 0.14, -0.98, x - 0.16, 0.25, -0.92);
            return k.M;
        }

        /// <summary>Ракета комплексу, довжина 5.55 м, початок координат посередині.</summary>
        public static MeshData BukMissile()
        {
            var k = new MeshKit();
            k.Use(Mat.Radome); k.Lathe(28, 2.775, 0.0, 2.72, 0.03, 2.55, 0.075, 2.3, 0.118, 2.05, 0.146, 1.82, 0.16);
            k.Use(Mat.MissileBody); k.Lathe(28, 1.82, 0.165, 1.2, 0.17, 0.9, 0.2, -2.6, 0.2, -2.72, 0.185);
            k.Use(Mat.DarkMetal); k.Lathe(28, -2.72, 0.185, -2.74, 0.12, -2.6, 0.09, -2.6, 0.0);
            k.Use(Mat.White); k.Lathe(28, 1.24, 0.172, 1.18, 0.174); k.Lathe(28, 0.5, 0.2025, 0.44, 0.2025); k.Lathe(28, -0.9, 0.2025, -0.96, 0.2025);
            k.Use(Mat.MissileBody);
            for (int i = 0; i < 4; i++)
            {
                k.Push(Xf.RotZ(45 + i * 90));
                k.Wing(new Vec3(0.19, 0, 0.75), 2.55, new Vec3(0.43, 0, -0.1), 1.62, 0.012);
                k.Wing(new Vec3(0.18, 0, -2.0), 0.66, new Vec3(0.43, 0, -2.18), 0.42, 0.03);
                k.Pop();
            }
            return k.M;
        }

        /// <summary>Ящики й сітка навколо позиції, щоб машина не стояла в голому полі.</summary>
        public static MeshData PositionProps()
        {
            var k = new MeshKit();
            // обвалування підковою
            k.Use(Mat.Soil);
            int n = 44; Vec3 pa = Vec3.Zero, pb = Vec3.Zero, pc = Vec3.Zero, pd = Vec3.Zero;
            for (int i = 0; i <= n; i++)
            {
                double a = MathEx.Lerp(215, 505, i / (double)n) * MathEx.Deg2Rad, end = Math.Min(1, Math.Min(i, n - i) / 5.0);
                double wob = 0.18 * Math.Sin(i * 1.7) + 0.12 * Math.Sin(i * 3.1), h = (1.35 + wob) * end;
                Vec3 dir = new Vec3(Math.Sin(a), 0, Math.Cos(a));
                Vec3 qa = dir * (7.2 + wob * 0.5), qb = dir * (8.9 + wob) + Vec3.Up * h, qc = dir * (9.7 + wob) + Vec3.Up * h * 0.96, qd = dir * (12.4 + wob * 2);
                qa.y = qd.y = -0.1;
                if (i > 0)
                {
                    Strip(k, pa, pb, qa, qb, i); Strip(k, pb, pc, qb, qc, i); Strip(k, pc, pd, qc, qd, i);
                }
                pa = qa; pb = qb; pc = qc; pd = qd;
            }
            // ящики, бочки, намет
            k.Use(Mat.Wood);
            var rng = new Rng(3);
            for (int i = 0; i < 9; i++) { k.Push(Xf.Move(-5.6 + i % 3 * 0.15, 0.16 + i / 3 * 0.32, -3.6 - i % 3 * 0.55) * Xf.RotY(90 + rng.Gauss(4))); k.Box(0, 0, 0, 0.45, 0.3, 1.3, 0.01); k.Use(Mat.DarkMetal).Box(0.23, 0, 0.35, 0.01, 0.2, 0.03, 0.002); k.Box(0.23, 0, -0.35, 0.01, 0.2, 0.03, 0.002); k.Use(Mat.Wood); k.Pop(); }
            k.Use(Mat.PlainGreen); for (int i = 0; i < 4; i++) k.Cyl(5.6 + i * 0.64, 0, -4.8 + i % 2 * 0.5, 5.6 + i * 0.64, 0.88, -4.8 + i % 2 * 0.5, 0.29, 0.29, 22);
            k.Use(Mat.Canvas); k.Push(Xf.Move(-10.5, 0, -14.5) * Xf.RotY(24));
            k.Extrude(-3.2, 3.2, -2.1, 0, 2.1, 0, 2.1, 1.35, 0, 2.55, -2.1, 1.35); k.Pop();
            return k.M;
        }

        private static void Strip(MeshKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, int i)
        {
            Vec3 n = Vec3.Cross(b - a, c - a); if (n.y < 0) n = -n;
            k.Quad(a, b, d, c, n.Normalized, i * 0.7, 0, i * 0.7 + 0.7, 1);
        }

        // ---------- інші машини ----------

        /// <summary>Радар «Купол»: корпус без антени.</summary>
        public static MeshData KupolHull()
        {
            var k = new MeshKit();
            Chassis(k, -4.6, 4.6);
            k.Use(Mat.Camo);
            k.Extrude(-1.45, 1.45, -0.4, DeckY, 2.75, DeckY, 2.3, 2.72, -0.4, 2.78);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Box(s * 1.46, 2.22, 0.15 + i * 0.85, 0.03, 0.72, 0.72, 0.012);
            k.Cyl(0, DeckY, -2.3, 0, 2.5, -2.3, 0.95, 0.85, 30); k.Box(0, 2.62, -2.3, 1.1, 0.3, 1.2, 0.04);
            foreach (int s in new[] { -1, 1 }) { k.Use(Mat.Metal); k.Cyl(s * 1.3, DeckY, -3.9, s * 1.75, 0.05, -3.9, 0.06, 0.06, 12); k.Cyl(s * 1.75, 0, -3.9, s * 1.75, 0.06, -3.9, 0.2, 0.18, 16); }
            return k.M;
        }

        /// <summary>Антена «Купола», обертається. Початок координат на осі обертання.</summary>
        public static MeshData KupolAntenna()
        {
            var k = new MeshKit().Use(Mat.Camo);
            k.Cyl(0, 0, 0, 0, 1.15, 0, 0.34, 0.28, 22); k.Box(0, 1.2, 0.05, 1.5, 0.3, 0.5, 0.04);
            k.Push(Xf.Move(0, 1.35, 0.35) * Xf.RotX(-9));
            k.Box(0, 1.95, 0, 2.3, 3.9, 0.14, 0.03);
            k.Use(Mat.Radome);
            for (int i = 0; i < 46; i++) k.Box(0, 0.12 + i * 0.0815, 0.09, 2.16, 0.045, 0.05, 0.006);
            k.Use(Mat.DarkMetal); foreach (int s in new[] { -1, 1 }) { k.Box(s * 1.12, 1.95, 0.05, 0.08, 3.9, 0.2, 0.01); k.Tube(0.04, 8, s * 0.9, 3.2, -0.07, s * 0.55, 1.2, -0.62, s * 0.55, -0.1, -0.3); }
            for (int i = 0; i < 6; i++) k.Box(0, 0.35 + i * 0.64, -0.1, 2.1, 0.06, 0.08, 0.01);
            k.Use(Mat.Camo); k.Box(0, 4.05, 0.02, 2.5, 0.22, 0.2, 0.03); k.Use(Mat.Radome); k.Box(0, 4.05, 0.13, 2.42, 0.15, 0.03, 0.005);
            k.Pop();
            return k.M;
        }

        /// <summary>Машина командного пункту.</summary>
        public static MeshData CommandPost()
        {
            var k = new MeshKit();
            Chassis(k, -4.4, 4.5);
            k.Use(Mat.Camo);
            k.Extrude(-1.52, 1.52, -4.2, DeckY, 2.4, DeckY, 1.9, 2.95, -4.2, 2.95);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++) { k.Box(s * 1.53, 2.34, -3.55 + i * 1.12, 0.03, 0.95, 0.96, 0.012); k.Use(Mat.DarkMetal); k.Box(s * 1.552, 2.34, -3.2 + i * 1.12, 0.02, 0.14, 0.04, 0.004); k.Use(Mat.Camo); }
                k.Cyl(s * 1.1, 2.95, -3.6, s * 1.1, 3.25, -3.6, 0.16, 0.14, 16); k.Use(Mat.Metal); k.Cyl(s * 1.1, 3.25, -3.6, s * 1.1, 8.2, -3.6, 0.07, 0.04, 12);
                k.Cyl(s * 1.1 - 0.5, 8.0, -3.6, s * 1.1 + 0.5, 8.0, -3.6, 0.02, 0.02, 6); k.Cyl(s * 1.1, 8.1, -4.1, s * 1.1, 8.1, -3.1, 0.02, 0.02, 6); k.Use(Mat.Camo);
            }
            k.Box(0, 3.06, -0.2, 1.5, 0.22, 2.2, 0.04); k.Box(0.5, 3.1, -2.5, 1.0, 0.3, 1.0, 0.04);
            k.Use(Mat.DarkMetal); k.Cyl(0.5, 3.24, -2.5, 0.5, 3.28, -2.5, 0.36, 0.36, 24);
            return k.M;
        }

        /// <summary>Машина заряджання: підвозить ракети.</summary>
        public static MeshData LoaderTruck()
        {
            var k = new MeshKit();
            Chassis(k, -4.2, 4.3);
            k.Use(Mat.Camo); k.Extrude(-1.2, 1.2, 1.1, DeckY, 2.6, DeckY, 2.3, 2.6, 1.1, 2.6);
            k.Box(0, DeckY + 0.2, -1.6, 2.5, 0.3, 4.6, 0.03);
            foreach (int s in new[] { -1, 1 }) k.Extrude(Math.Min(s * 0.05, s * 0.18), Math.Max(s * 0.05, s * 0.18), -3.6, 2.0, 0.4, 2.0, 0.3, 2.9, -3.5, 2.9);
            k.Use(Mat.Metal); k.Tube(0.1, 12, 0, 2.9, 0.6, 0, 3.9, 0.4, 0, 4.1, -2.6); k.Cyl(0, 4.1, -2.6, 0, 3.5, -2.6, 0.02, 0.02, 6);
            MeshData m = BukMissile();
            foreach (double x in new[] { -0.9, -0.42, 0.42, 0.9 }) Append(k, m, Xf.Move(x, DeckY + 0.62, -1.3));
            return k.M;
        }

        public static void Append(MeshKit k, MeshData m, Xf at)
        {
            Xf full = k.T * at; int s = k.M.Pos.Count;
            for (int i = 0; i < m.Pos.Count; i++) { k.M.Pos.Add(full.Point(m.Pos[i])); k.M.Nrm.Add(full.Dir(m.Nrm[i]).Normalized); k.M.Uv.Add(m.Uv[i * 2]); k.M.Uv.Add(m.Uv[i * 2 + 1]); }
            foreach (var p in m.Parts)
            {
                if (!k.M.Parts.TryGetValue(p.Key, out var l)) k.M.Parts[p.Key] = l = new System.Collections.Generic.List<int>();
                foreach (int q in p.Value) l.Add(q + s);
            }
        }
    }
}
