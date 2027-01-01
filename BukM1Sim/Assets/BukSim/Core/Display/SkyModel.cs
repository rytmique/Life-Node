using System;

namespace BukSim.Core
{
    /// <summary>Кольори неба, сонця й серпанку за годиною та погодою. Числа лінійні, для HDR.</summary>
    public sealed class SkyModel
    {
        public double[] Top = new double[3], Horizon = new double[3], Ground = new double[3], Sun = new double[3];
        public Vec3 SunDir;
        public double Night, Cloud, HazeDensity, Exposure;

        //                     висота сонця,  зеніт,            горизонт,          сонце,            земля
        private static readonly double[][] keys =
        {
            new[] { -12.0, 0.006, 0.010, 0.022, 0.016, 0.023, 0.040, 0.050, 0.066, 0.100, 0.006, 0.007, 0.009 },
            new[] {  -5.0, 0.022, 0.040, 0.090, 0.110, 0.085, 0.100, 0.060, 0.060, 0.080, 0.016, 0.016, 0.018 },
            new[] {   1.0, 0.090, 0.150, 0.290, 0.560, 0.330, 0.210, 1.100, 0.420, 0.140, 0.060, 0.050, 0.044 },
            new[] {  10.0, 0.130, 0.240, 0.480, 0.640, 0.540, 0.440, 2.500, 1.650, 0.950, 0.110, 0.095, 0.075 },
            new[] {  40.0, 0.120, 0.270, 0.580, 0.520, 0.640, 0.760, 3.300, 3.000, 2.600, 0.150, 0.140, 0.110 },
            new[] {  90.0, 0.110, 0.250, 0.560, 0.500, 0.630, 0.770, 3.500, 3.250, 2.900, 0.160, 0.150, 0.120 }
        };

        public static SkyModel At(double hour, Weather weather)
        {
            var s = new SkyModel();
            double t = (hour - 6) / 12 * Math.PI, el = Math.Sin(t) * 54 + 2, az = 90 + (hour - 6) * 15;
            s.Night = MathEx.Smooth(1, -9, el);
            // уночі світить місяць
            s.SunDir = el > -5 ? Vec3.FromAngles(az, Math.Max(el, 1.5)) : Vec3.FromAngles(148, 36);

            int i = 0;
            while (i < keys.Length - 2 && el > keys[i + 1][0]) i++;
            double k = MathEx.InverseLerp(keys[i][0], keys[i + 1][0], el);
            double V(int c) => MathEx.Lerp(keys[i][c], keys[i + 1][c], k);
            s.Cloud = weather == Weather.Clear ? 0.16 : weather == Weather.Cloudy ? 0.5 : 1.0;
            double over = weather == Weather.Overcast ? 0.8 : 0;
            for (int c = 0; c < 3; c++)
            {
                s.Top[c] = V(1 + c); s.Horizon[c] = V(4 + c); s.Sun[c] = V(7 + c); s.Ground[c] = V(10 + c);
            }
            double grey = (s.Horizon[0] + s.Horizon[1] + s.Horizon[2]) / 3;
            for (int c = 0; c < 3; c++)
            {
                s.Top[c] = MathEx.Lerp(s.Top[c], grey * (0.62 + 0.03 * c), over);
                s.Horizon[c] = MathEx.Lerp(s.Horizon[c], grey * (0.96 + 0.03 * c), over);
                s.Sun[c] *= 1 - over * 0.72;
            }
            s.HazeDensity = (weather == Weather.Overcast ? 1.15e-4 : weather == Weather.Cloudy ? 7.5e-5 : 5.5e-5) * (1 + 0.6 * MathEx.Smooth(25, 2, Math.Abs(el)));
            s.Exposure = MathEx.Lerp(0.15, 1.5, s.Night);
            return s;
        }
    }
}
