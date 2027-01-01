using System;

namespace BukSim.Core
{
    /// <summary>Вектор подвійної точності. Осі як в Unity: x на схід, y вгору, z на північ. Метри.</summary>
    public struct Vec3
    {
        public double x, y, z;

        public Vec3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.x, -a.y, -a.z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.x * k, a.y * k, a.z * k);
        public static Vec3 operator *(double k, Vec3 a) => a * k;
        public static Vec3 operator /(Vec3 a, double k) => a * (1.0 / k);

        public double SqrMagnitude => x * x + y * y + z * z;
        public double Magnitude => Math.Sqrt(SqrMagnitude);

        /// <summary>Горизонтальна довжина (без висоти).</summary>
        public double Horizontal => Math.Sqrt(x * x + z * z);

        public Vec3 Normalized
        {
            get { double m = Magnitude; return m > 1e-9 ? this / m : new Vec3(0, 0, 1); }
        }

        /// <summary>Азимут за годинниковою стрілкою від півночі, градуси 0..360.</summary>
        public double Azimuth => MathEx.Wrap360(Math.Atan2(x, z) * MathEx.Rad2Deg);

        /// <summary>Кут місця, градуси.</summary>
        public double Elevation => Math.Atan2(y, Horizontal) * MathEx.Rad2Deg;

        public static double Dot(Vec3 a, Vec3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        public static Vec3 Cross(Vec3 a, Vec3 b) =>
            new Vec3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

        public static double Distance(Vec3 a, Vec3 b) => (a - b).Magnitude;

        public static Vec3 Lerp(Vec3 a, Vec3 b, double t) => a + (b - a) * t;

        public static Vec3 FromAngles(double azDeg, double elDeg, double length = 1)
        {
            double a = azDeg * MathEx.Deg2Rad, e = elDeg * MathEx.Deg2Rad, c = Math.Cos(e);
            return new Vec3(Math.Sin(a) * c, Math.Sin(e), Math.Cos(a) * c) * length;
        }

        /// <summary>Повертає напрямок cur у бік want не більше ніж на maxRad.</summary>
        public static Vec3 RotateTowards(Vec3 cur, Vec3 want, double maxRad)
        {
            double d = MathEx.Clamp(Dot(cur, want), -1, 1);
            double ang = Math.Acos(d);
            if (ang <= maxRad || ang < 1e-7) return want;
            Vec3 side = want - cur * d;
            if (side.SqrMagnitude < 1e-12)
                side = Cross(cur, Math.Abs(cur.y) < 0.9 ? Up : new Vec3(1, 0, 0));
            return (cur * Math.Cos(maxRad) + side.Normalized * Math.Sin(maxRad)).Normalized;
        }

        public override string ToString() => $"({x:0.0}, {y:0.0}, {z:0.0})";
    }

    public static class MathEx
    {
        public const double Deg2Rad = Math.PI / 180.0;
        public const double Rad2Deg = 180.0 / Math.PI;
        public const double G = 9.80665;

        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
        public static double Clamp01(double v) => Clamp(v, 0, 1);
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double InverseLerp(double a, double b, double v) => Clamp01((v - a) / (b - a));

        public static double Smooth(double a, double b, double v)
        {
            double t = InverseLerp(a, b, v);
            return t * t * (3 - 2 * t);
        }

        public static double Wrap360(double a) { a %= 360.0; return a < 0 ? a + 360.0 : a; }
        public static double Wrap180(double a) { a = Wrap360(a); return a > 180.0 ? a - 360.0 : a; }

        /// <summary>Найкоротша різниця a - b у градусах, -180..180.</summary>
        public static double DeltaAngle(double a, double b) => Wrap180(a - b);

        public static double MoveTowards(double cur, double want, double step) =>
            Math.Abs(want - cur) <= step ? want : cur + Math.Sign(want - cur) * step;

        public static double MoveTowardsAngle(double cur, double want, double step)
        {
            double d = DeltaAngle(want, cur);
            return Math.Abs(d) <= step ? Wrap360(want) : Wrap360(cur + Math.Sign(d) * step);
        }

        public static double Db(double linear) => 10.0 * Math.Log10(Math.Max(linear, 1e-30));
        public static double FromDb(double db) => Math.Pow(10.0, db / 10.0);
    }

    /// <summary>Власний генератор: однаковий результат з однаковим зерном на всіх платформах.</summary>
    public sealed class Rng
    {
        private ulong s;
        private double spare;
        private bool hasSpare;

        public Rng(ulong seed) { s = seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL; for (int i = 0; i < 4; i++) NextU(); }

        private ulong NextU()
        {
            s ^= s << 13; s ^= s >> 7; s ^= s << 17;
            return s * 0x2545F4914F6CDD1DUL;
        }

        public double Value => (NextU() >> 11) * (1.0 / 9007199254740992.0);
        public double Range(double a, double b) => a + (b - a) * Value;
        public int Int(int loInclusive, int hiExclusive) => loInclusive + (int)(Value * (hiExclusive - loInclusive));
        public bool Chance(double p) => Value < p;

        public double Gauss(double sigma = 1)
        {
            if (hasSpare) { hasSpare = false; return spare * sigma; }
            double u, v, q;
            do { u = Value * 2 - 1; v = Value * 2 - 1; q = u * u + v * v; } while (q >= 1 || q < 1e-12);
            double m = Math.Sqrt(-2.0 * Math.Log(q) / q);
            spare = v * m; hasSpare = true;
            return u * m * sigma;
        }

        public Vec3 GaussVec(double sigma) => new Vec3(Gauss(sigma), Gauss(sigma), Gauss(sigma));
    }

    /// <summary>Стандартна атмосфера до 25 км.</summary>
    public static class Atmosphere
    {
        public static double Temperature(double h) => h < 11000 ? 288.15 - 0.0065 * Math.Max(h, 0) : 216.65;

        public static double Density(double h)
        {
            h = Math.Max(h, 0);
            if (h < 11000) return 1.225 * Math.Pow(1 - 2.25577e-5 * h, 4.25588);
            return 0.36391 * Math.Exp(-(h - 11000) / 6341.6);
        }

        public static double SpeedOfSound(double h) => Math.Sqrt(1.4 * 287.05 * Temperature(h));
    }
}
