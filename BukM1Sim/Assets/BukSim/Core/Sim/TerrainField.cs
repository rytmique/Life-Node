using System;

namespace BukSim.Core
{
    /// <summary>
    /// Рельєф степу: пологі пагорби, балки, майданчик позиції на висотці.
    /// Той самий рельєф бачить і радар (затінення), і очі гравця (меш).
    /// </summary>
    public sealed class TerrainField
    {
        /// <summary>Радіус Землі з урахуванням рефракції радіохвиль (4/3).</summary>
        public const double RadarEarthRadius = 6371000.0 * 4.0 / 3.0;

        private readonly int seed;
        private readonly double siteHeight;

        public TerrainField(int seed = 1986)
        {
            this.seed = seed;
            siteHeight = Raw(0, 0) + 34;
        }

        public double SiteHeight => siteHeight;

        public double Height(double x, double z)
        {
            double h = Raw(x, z);
            double r = Math.Sqrt(x * x + z * z);
            if (r < 5200)
            {
                // позиційний район стоїть на пологій висотці, сам майданчик рівний
                double hill = h + 34 * Math.Exp(-r * r / (1900.0 * 1900.0));
                double flat = MathEx.Smooth(620, 150, r);
                h = MathEx.Lerp(hill, siteHeight, flat);
            }
            return h;
        }

        private double Raw(double x, double z)
        {
            double h = 138;
            h += 42 * Noise(x / 11800, z / 11800, 11);
            h += 21 * Noise(x / 4300, z / 4300, 23);
            h += 7.5 * Noise(x / 1500, z / 1500, 37);
            h += 1.8 * Noise(x / 420, z / 420, 51);
            // балки: вузькі зарізи там, де шум проходить через нуль
            double b = Math.Abs(Noise(x / 6100 + 7.3, z / 6100 - 2.1, 71));
            double depth = MathEx.Smooth(0.085, 0.0, b) * MathEx.Smooth(-0.35, 0.25, Noise(x / 9000, z / 9000, 83));
            return h - 24 * depth;
        }

        private double Noise(double x, double z, int salt)
        {
            int xi = (int)Math.Floor(x), zi = (int)Math.Floor(z);
            double fx = x - xi, fz = z - zi;
            double ux = fx * fx * fx * (fx * (fx * 6 - 15) + 10), uz = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
            double a = Grad(xi, zi, salt, fx, fz), b = Grad(xi + 1, zi, salt, fx - 1, fz);
            double c = Grad(xi, zi + 1, salt, fx, fz - 1), d = Grad(xi + 1, zi + 1, salt, fx - 1, fz - 1);
            return 1.5 * MathEx.Lerp(MathEx.Lerp(a, b, ux), MathEx.Lerp(c, d, ux), uz);
        }

        private double Grad(int xi, int zi, int salt, double fx, double fz)
        {
            unchecked
            {
                uint h = (uint)(xi * 374761393 + zi * 668265263 + (salt + seed) * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                switch (h & 7)
                {
                    case 0: return fx + fz;
                    case 1: return fx - fz;
                    case 2: return -fx + fz;
                    case 3: return -fx - fz;
                    case 4: return 1.4142 * fx;
                    case 5: return -1.4142 * fx;
                    case 6: return 1.4142 * fz;
                    default: return -1.4142 * fz;
                }
            }
        }

        /// <summary>Висота точки над локальною поверхнею.</summary>
        public double Agl(Vec3 p) => p.y - Height(p.x, p.z);

        /// <summary>
        /// Чи бачить радар точку: рельєф плюс кривина Землі.
        /// Повертає запас кута над найвищою перешкодою, градуси (від'ємне = закрито).
        /// </summary>
        public double MaskClearance(Vec3 antenna, Vec3 target)
        {
            Vec3 d = target - antenna;
            double range = d.Horizontal;
            if (range < 50) return 10;
            double targetTan = (d.y - range * range / (2 * RadarEarthRadius)) / range;
            double ux = d.x / range, uz = d.z / range, worst = -1;
            double step = 90;
            for (double s = 250; s < range - 60; s += step)
            {
                double h = Height(antenna.x + ux * s, antenna.z + uz * s) - s * s / (2 * RadarEarthRadius);
                double tan = (h - antenna.y) / s;
                if (tan > worst) worst = tan;
                step = Math.Min(90 + s * 0.02, 600);
            }
            return (targetTan - worst) * MathEx.Rad2Deg;
        }
    }
}
