using System;

namespace BukSim.Core
{
    public enum Align { Left, Center, Right }

    /// <summary>Полотно для малювання пікселями. Початок координат у лівому верхньому куті, y вниз.</summary>
    public abstract class Canvas
    {
        public readonly int W, H;
        protected Canvas(int w, int h) { W = w; H = h; }

        /// <summary>Кладе поточну фарбу в піксель із покриттям a (0..1). Координати вже в межах.</summary>
        protected abstract void Put(int i, double a);

        private void Plot(int x, int y, double a)
        {
            if (a <= 0.003 || (uint)x >= (uint)W || (uint)y >= (uint)H) return;
            Put(y * W + x, a > 1 ? 1 : a);
        }

        public void Line(double x0, double y0, double x1, double y1, double width = 1.4)
        {
            double r = width * 0.5, dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy;
            if (len2 < 1e-9) { Disc(x0, y0, r); return; }
            // іде вздовж довшої осі, щоб не перебирати весь прямокутник довгих навскісних ліній
            bool steep = Math.Abs(dy) > Math.Abs(dx);
            double a0 = steep ? y0 : x0, a1 = steep ? y1 : x1, b0 = steep ? x0 : y0, slope = steep ? dx / dy : dy / dx;
            double half = (r + 1) * Math.Sqrt(1 + slope * slope);
            int lo = (int)Math.Floor(Math.Min(a0, a1) - r - 1), hi = (int)Math.Ceiling(Math.Max(a0, a1) + r + 1);
            lo = Math.Max(lo, 0); hi = Math.Min(hi, (steep ? H : W) - 1);
            for (int a = lo; a <= hi; a++)
            {
                double c = b0 + (a - a0) * slope;
                for (int b = (int)Math.Floor(c - half); b <= (int)Math.Ceiling(c + half); b++)
                {
                    double px = steep ? b : a, py = steep ? a : b;
                    double t = MathEx.Clamp01(((px - x0) * dx + (py - y0) * dy) / len2);
                    double ex = px - x0 - t * dx, ey = py - y0 - t * dy;
                    Plot((int)px, (int)py, r + 0.5 - Math.Sqrt(ex * ex + ey * ey));
                }
            }
        }

        public void Disc(double cx, double cy, double r)
        {
            for (int y = (int)(cy - r - 1); y <= (int)(cy + r + 2); y++)
                for (int x = (int)(cx - r - 1); x <= (int)(cx + r + 2); x++)
                    Plot(x, y, r + 0.5 - Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)));
        }

        /// <summary>М'яка пляма: світлова пляма на екрані чи тінь на пульті.</summary>
        public void Glow(double cx, double cy, double rx, double ry, double strength = 1)
        {
            for (int y = (int)(cy - ry * 2.4); y <= cy + ry * 2.4; y++)
                for (int x = (int)(cx - rx * 2.4); x <= cx + rx * 2.4; x++)
                {
                    double u = (x - cx) / rx, v = (y - cy) / ry;
                    Plot(x, y, strength * Math.Exp(-(u * u + v * v)));
                }
        }

        public void Arc(double cx, double cy, double r, double fromDeg, double toDeg, double width = 1.4)
        {
            int n = Math.Max(6, (int)(Math.Abs(toDeg - fromDeg) * MathEx.Deg2Rad * r / 7));
            double px = 0, py = 0;
            for (int i = 0; i <= n; i++)
            {
                double a = MathEx.Lerp(fromDeg, toDeg, i / (double)n) * MathEx.Deg2Rad;
                double x = cx + Math.Sin(a) * r, y = cy - Math.Cos(a) * r;
                if (i > 0) Line(px, py, x, y, width);
                px = x; py = y;
            }
        }

        public void Circle(double cx, double cy, double r, double width = 1.4)
        {
            int y0 = (int)Math.Floor(cy - r - width - 1), y1 = (int)Math.Ceiling(cy + r + width + 1);
            for (int y = Math.Max(0, y0); y <= Math.Min(H - 1, y1); y++)
            {
                double dy = y - cy, outer = r + width + 1, inner = r - width - 1;
                double o = outer * outer - dy * dy;
                if (o <= 0) continue;
                double xo = Math.Sqrt(o), q = inner * inner - dy * dy, xi = inner > 0 && q > 0 ? Math.Sqrt(q) : 0;
                for (int x = (int)(cx - xo); x <= (int)(cx - xi) + 1; x++) Ring(x, y, cx, cy, r, width);
                for (int x = Math.Max((int)(cx + xi) - 1, (int)(cx - xi) + 2); x <= (int)(cx + xo) + 1; x++) Ring(x, y, cx, cy, r, width);
            }
        }

        private void Ring(int x, int y, double cx, double cy, double r, double width)
        {
            double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            Plot(x, y, width * 0.5 + 0.5 - Math.Abs(d - r));
        }

        public void Fill(double x, double y, double w, double h, double a = 1)
        {
            int x0 = Math.Max(0, (int)Math.Round(x)), y0 = Math.Max(0, (int)Math.Round(y));
            int x1 = Math.Min(W, (int)Math.Round(x + w)), y1 = Math.Min(H, (int)Math.Round(y + h));
            for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) Put(j * W + i, a);
        }

        public void RoundRect(double x, double y, double w, double h, double r, double a = 1)
        {
            double cx = x + w / 2, cy = y + h / 2, hx = w / 2 - r, hy = h / 2 - r;
            for (int j = Math.Max(0, (int)y - 1); j <= Math.Min(H - 1, (int)(y + h) + 1); j++)
                for (int i = Math.Max(0, (int)x - 1); i <= Math.Min(W - 1, (int)(x + w) + 1); i++)
                {
                    double qx = Math.Max(Math.Abs(i - cx) - hx, 0), qy = Math.Max(Math.Abs(j - cy) - hy, 0);
                    Plot(i, j, a * MathEx.Clamp01(r + 0.5 - Math.Sqrt(qx * qx + qy * qy)));
                }
        }

        public void Box(double x, double y, double w, double h, double width = 1.4)
        {
            Line(x, y, x + w, y, width); Line(x + w, y, x + w, y + h, width);
            Line(x + w, y + h, x, y + h, width); Line(x, y + h, x, y, width);
        }

        public void Polygon(params double[] p)
        {
            double y0 = 1e9, y1 = -1e9;
            for (int i = 1; i < p.Length; i += 2) { y0 = Math.Min(y0, p[i]); y1 = Math.Max(y1, p[i]); }
            var xs = new double[p.Length / 2];
            for (int y = Math.Max(0, (int)y0); y <= Math.Min(H - 1, (int)y1); y++)
            {
                int n = 0;
                for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                    if (p[i + 1] > y != p[j + 1] > y) xs[n++] = p[i] + (y - p[i + 1]) / (p[j + 1] - p[i + 1]) * (p[j] - p[i]);
                Array.Sort(xs, 0, n);
                for (int k = 0; k + 1 < n; k += 2)
                    for (int x = (int)Math.Ceiling(xs[k]); x <= xs[k + 1]; x++) Plot(x, y, 1);
            }
        }

        public double Text(BakedFont f, string text, double x, double y, double size, Align align = Align.Left, double a = 1)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            double k = size / f.Size, width = f.Width(text, size);
            if (align == Align.Center) x -= width / 2;
            if (align == Align.Right) x -= width;
            double pen = x;
            foreach (char c in text)
            {
                BakedFont.Glyph g = f.Get(c);
                if (g.W > 0) Stamp(f, g, pen + g.X * k, y + g.Y * k, k, a);
                pen += g.Advance * k;
            }
            return width;
        }

        private void Stamp(BakedFont f, BakedFont.Glyph g, double x, double y, double k, double a)
        {
            int x0 = (int)Math.Floor(x), x1 = (int)Math.Ceiling(x + g.W * k), y0 = (int)Math.Floor(y), y1 = (int)Math.Ceiling(y + g.H * k);
            double inv = 1 / k;
            int n = k < 0.75 ? 2 : 1; // зменшені літери усереднюються, щоб не рвались
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    double sum = 0;
                    for (int v = 0; v < n; v++) for (int u = 0; u < n; u++)
                        sum += Sample(f, g, (i + (u + 0.5) / n - x) * inv - 0.5, (j + (v + 0.5) / n - y) * inv - 0.5);
                    Plot(i, j, a * sum / (n * n));
                }
        }

        private static double Sample(BakedFont f, BakedFont.Glyph g, double x, double y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            double fx = x - xi, fy = y - yi;
            return ((At(f, g, xi, yi) * (1 - fx) + At(f, g, xi + 1, yi) * fx) * (1 - fy)
                  + (At(f, g, xi, yi + 1) * (1 - fx) + At(f, g, xi + 1, yi + 1) * fx) * fy) / 255.0;
        }

        private static int At(BakedFont f, BakedFont.Glyph g, int x, int y) =>
            (uint)x >= (uint)g.W || (uint)y >= (uint)g.H ? 0 : f.Data[f.DataStart + g.Offset + y * g.W + x];
    }

    /// <summary>Яскравість екрана, один байт на піксель. Колір люмінофора додає шейдер.</summary>
    public sealed class GlowCanvas : Canvas
    {
        public readonly byte[] Px;
        /// <summary>Поточна яскравість фарби 0..1.</summary>
        public double Ink = 1;

        public GlowCanvas(int w, int h) : base(w, h) { Px = new byte[w * h]; }
        protected override void Put(int i, double a)
        {
            int v = Px[i] + (int)(a * Ink * 255);
            Px[i] = (byte)(v > 255 ? 255 : v);
        }
        public void CopyFrom(GlowCanvas src) => Buffer.BlockCopy(src.Px, 0, Px, 0, Px.Length);
        public void Clear() => Array.Clear(Px, 0, Px.Length);
    }

    /// <summary>Кольорове полотно RGBA для пульта.</summary>
    public sealed class ColorCanvas : Canvas
    {
        public readonly byte[] Px;
        private double r, g, b, opacity = 1;

        public ColorCanvas(int w, int h) : base(w, h) { Px = new byte[w * h * 4]; }

        public ColorCanvas Ink(int rgb, double alpha = 1)
        {
            r = (rgb >> 16) & 255; g = (rgb >> 8) & 255; b = rgb & 255; opacity = alpha;
            return this;
        }

        protected override void Put(int i, double a)
        {
            a *= opacity; i *= 4;
            Px[i] = (byte)(Px[i] + (r - Px[i]) * a + 0.5);
            Px[i + 1] = (byte)(Px[i + 1] + (g - Px[i + 1]) * a + 0.5);
            Px[i + 2] = (byte)(Px[i + 2] + (b - Px[i + 2]) * a + 0.5);
            Px[i + 3] = 255;
        }

        public void Noise(int amount, ulong seed)
        {
            var rng = new Rng(seed);
            for (int i = 0; i < Px.Length; i += 4)
            {
                int n = (int)(rng.Value * amount * 2) - amount;
                for (int c = 0; c < 3; c++) Px[i + c] = (byte)MathEx.Clamp(Px[i + c] + n, 0, 255);
            }
        }
    }
}
