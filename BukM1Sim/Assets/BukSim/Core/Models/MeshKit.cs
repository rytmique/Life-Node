using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    /// <summary>Матеріали моделей. У Unity кожен стає окремим Material.</summary>
    public enum Mat
    {
        Camo, CamoUpper, PlainGreen, Metal, Rubber, DarkMetal, Radome, MissileBody, Glass, Jet, JetDark, Drone, White,
        Concrete, Panels, Brick, Roof, Stripes, Canvas, Wood, Soil, Lamp, CabinPaint, CabinDark, Cable, ConsoleWall, ConsoleDesk, Foliage, Blade
    }

    public struct Xf
    {
        public Vec3 X, Y, Z, O;
        public static readonly Xf Id = new Xf { X = new Vec3(1, 0, 0), Y = new Vec3(0, 1, 0), Z = new Vec3(0, 0, 1) };
        public Vec3 Point(Vec3 p) => O + X * p.x + Y * p.y + Z * p.z;
        public Vec3 Dir(Vec3 p) => X * p.x + Y * p.y + Z * p.z;

        public static Xf operator *(Xf a, Xf b) => new Xf { X = a.Dir(b.X), Y = a.Dir(b.Y), Z = a.Dir(b.Z), O = a.Point(b.O) };
        public static Xf Move(double x, double y, double z) { Xf r = Id; r.O = new Vec3(x, y, z); return r; }

        public static Xf RotX(double deg) { double c = Math.Cos(deg * MathEx.Deg2Rad), s = Math.Sin(deg * MathEx.Deg2Rad); return new Xf { X = new Vec3(1, 0, 0), Y = new Vec3(0, c, s), Z = new Vec3(0, -s, c) }; }
        public static Xf RotY(double deg) { double c = Math.Cos(deg * MathEx.Deg2Rad), s = Math.Sin(deg * MathEx.Deg2Rad); return new Xf { X = new Vec3(c, 0, -s), Y = new Vec3(0, 1, 0), Z = new Vec3(s, 0, c) }; }
        public static Xf RotZ(double deg) { double c = Math.Cos(deg * MathEx.Deg2Rad), s = Math.Sin(deg * MathEx.Deg2Rad); return new Xf { X = new Vec3(c, s, 0), Y = new Vec3(-s, c, 0), Z = new Vec3(0, 0, 1) }; }
        public static Xf Scale(double x, double y, double z) => new Xf { X = new Vec3(x, 0, 0), Y = new Vec3(0, y, 0), Z = new Vec3(0, 0, z) };
    }

    /// <summary>Меш у вигляді масивів: вершини, нормалі, UV, індекси по матеріалах.</summary>
    public sealed class MeshData
    {
        public readonly List<Vec3> Pos = new List<Vec3>(), Nrm = new List<Vec3>();
        public readonly List<float> Uv = new List<float>();
        public readonly SortedDictionary<Mat, List<int>> Parts = new SortedDictionary<Mat, List<int>>();
        public int Triangles { get { int n = 0; foreach (var p in Parts.Values) n += p.Count / 3; return n; } }
    }

    /// <summary>Конструктор моделей: коробки, циліндри, крила, фюзеляжі. Обхід вершин як в Unity.</summary>
    public sealed class MeshKit
    {
        public readonly MeshData M = new MeshData();
        private readonly Stack<Xf> stack = new Stack<Xf>();
        public Xf T = Xf.Id;
        public Mat Mat = Mat.PlainGreen;

        public MeshKit Use(Mat m) { Mat = m; return this; }
        public void Push(Xf x) { stack.Push(T); T = T * x; }
        public void Pop() { T = stack.Pop(); }

        private int Vert(Vec3 p, Vec3 n, double u, double v)
        {
            M.Pos.Add(T.Point(p)); M.Nrm.Add(T.Dir(n).Normalized); M.Uv.Add((float)u); M.Uv.Add((float)v);
            return M.Pos.Count - 1;
        }

        private void Tri(int a, int b, int c)
        {
            if (!M.Parts.TryGetValue(Mat, out List<int> l)) M.Parts[Mat] = l = new List<int>();
            Vec3 g = Vec3.Cross(M.Pos[b] - M.Pos[a], M.Pos[c] - M.Pos[a]);
            if (g.SqrMagnitude < 1e-16) return;
            bool flip = Vec3.Dot(g, M.Nrm[a] + M.Nrm[b] + M.Nrm[c]) < 0;
            l.Add(a); l.Add(flip ? c : b); l.Add(flip ? b : c);
        }

        /// <summary>Плоский чотирикутник, вершини по колу.</summary>
        public void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 n, double u0 = 0, double v0 = 0, double u1 = 1, double v1 = 1)
        {
            int i = Vert(a, n, u0, v0); Vert(b, n, u1, v0); Vert(c, n, u1, v1); Vert(d, n, u0, v1);
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        public void Box(double cx, double cy, double cz, double sx, double sy, double sz, double bevel = 0.012)
        {
            double b = Math.Min(bevel, Math.Min(sx, Math.Min(sy, sz)) * 0.45), hx = sx / 2, hy = sy / 2, hz = sz / 2;
            Push(Xf.Move(cx, cy, cz));
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vec3 P(double u, double v, double w) => axis == 0 ? new Vec3(w, u, v) : axis == 1 ? new Vec3(u, w, v) : new Vec3(u, v, w);
                    double hu = axis == 0 ? hy : hx, hv = axis == 2 ? hy : hz, hw = axis == 0 ? hx : axis == 1 ? hy : hz;
                    Quad(P(-hu + b, -hv + b, s * hw), P(hu - b, -hv + b, s * hw), P(hu - b, hv - b, s * hw), P(-hu + b, hv - b, s * hw), P(0, 0, s), 0, 0, hu * 2, hv * 2);
                }
            if (b > 0)
            {
                // фаски вздовж дванадцяти ребер
                for (int axis = 0; axis < 3; axis++)
                    for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2)
                    {
                        Vec3 P(double l, double u, double v) => axis == 0 ? new Vec3(l, u, v) : axis == 1 ? new Vec3(u, l, v) : new Vec3(u, v, l);
                        double hl = (axis == 0 ? hx : axis == 1 ? hy : hz) - b, hu = axis == 0 ? hy : hx, hv = axis == 2 ? hy : hz;
                        Quad(P(-hl, s * hu, t * (hv - b)), P(hl, s * hu, t * (hv - b)), P(hl, s * (hu - b), t * hv), P(-hl, s * (hu - b), t * hv), P(0, s, t), 0, 0, 1, 0.05);
                    }
                for (int i = 0; i < 8; i++)
                {
                    double x = (i & 1) * 2 - 1, y = (i >> 1 & 1) * 2 - 1, z = (i >> 2 & 1) * 2 - 1;
                    var n = new Vec3(x, y, z);
                    int q = Vert(new Vec3(x * hx, y * (hy - b), z * (hz - b)), n, 0, 0); Vert(new Vec3(x * (hx - b), y * hy, z * (hz - b)), n, 0, 0); Vert(new Vec3(x * (hx - b), y * (hy - b), z * hz), n, 0, 0);
                    Tri(q, q + 1, q + 2);
                }
            }
            Pop();
        }

        /// <summary>Профіль у площині (z, y), витягнутий уздовж x. Опуклий, точки по колу.</summary>
        public void Extrude(double x0, double x1, params double[] zy)
        {
            int n = zy.Length / 2;
            double cz = 0, cy = 0;
            for (int i = 0; i < n; i++) { cz += zy[i * 2] / n; cy += zy[i * 2 + 1] / n; }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double z0 = zy[i * 2], y0 = zy[i * 2 + 1], z1 = zy[j * 2], y1 = zy[j * 2 + 1];
                var nn = new Vec3(0, z1 - z0, -(y1 - y0)).Normalized;
                if (nn.y * ((y0 + y1) / 2 - cy) + nn.z * ((z0 + z1) / 2 - cz) < 0) nn = -nn;
                double len = Math.Sqrt((z1 - z0) * (z1 - z0) + (y1 - y0) * (y1 - y0));
                Quad(new Vec3(x0, y0, z0), new Vec3(x1, y0, z0), new Vec3(x1, y1, z1), new Vec3(x0, y1, z1), nn, 0, 0, x1 - x0, len);
            }
            foreach (double x in new[] { x0, x1 })
            {
                var nn = new Vec3(x == Math.Max(x0, x1) ? 1 : -1, 0, 0);
                int s = M.Pos.Count;
                for (int i = 0; i < n; i++) Vert(new Vec3(x, zy[i * 2 + 1], zy[i * 2]), nn, zy[i * 2], zy[i * 2 + 1]);
                for (int i = 1; i + 1 < n; i++) Tri(s, s + i, s + i + 1);
            }
        }

        /// <summary>Опукле скло екрана. UV (0,0) у лівому верхньому куті.</summary>
        public void GlassPane(double w, double h, double lift, double bulge, int n)
        {
            int s = M.Pos.Count;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    double u = i / (double)n, v = j / (double)n, a = u * 2 - 1, b = v * 2 - 1;
                    Vert(new Vec3(a * w, -b * h, lift + bulge * (1 - a * a) * (1 - b * b)), new Vec3(a * 0.14, -b * 0.14, 1), u, v);
                }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int q = s + j * (n + 1) + i; Tri(q, q + 1, q + n + 2); Tri(q, q + n + 2, q + n + 1); }
        }

        /// <summary>Сітка точок зі спільними згладженими нормалями: вали, насипи.</summary>
        public void Grid(int nu, int nv, Func<int, int, Vec3> at, double uvU, double uvV)
        {
            int s = M.Pos.Count;
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    Vec3 du = at(Math.Min(i + 1, nu), j) - at(Math.Max(i - 1, 0), j), dv = at(i, Math.Min(j + 1, nv)) - at(i, Math.Max(j - 1, 0));
                    Vec3 n = Vec3.Cross(du, dv); if (n.y < 0) n = -n;
                    Vert(at(i, j), n.SqrMagnitude > 1e-12 ? n : Vec3.Up, i * uvU / nu, j * uvV / nv);
                }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int b = s + j * (nu + 1) + i; Tri(b, b + 1, b + nu + 2); Tri(b, b + nu + 2, b + nu + 1); }
        }

        /// <summary>Тіло обертання навколо осі z: пари (z, радіус). Різкі злами робляться повтором точки.</summary>
        public void Lathe(int seg, params double[] zr)
        {
            int n = zr.Length / 2;
            for (int i = 0; i + 1 < n; i++)
            {
                double z0 = zr[i * 2], r0 = zr[i * 2 + 1], z1 = zr[i * 2 + 2], r1 = zr[i * 2 + 3];
                if (Math.Abs(z0 - z1) < 1e-9 && Math.Abs(r0 - r1) < 1e-9) continue;
                Vec3 n0 = LatheNormal(zr, i, i - 1), n1 = LatheNormal(zr, i, i + 1);
                int s = M.Pos.Count;
                for (int k = 0; k <= seg; k++)
                {
                    double a = k * 2 * Math.PI / seg, c = Math.Cos(a), q = Math.Sin(a);
                    Vert(new Vec3(c * r0, q * r0, z0), new Vec3(c * n0.x, q * n0.x, n0.z), k / (double)seg, z0);
                    Vert(new Vec3(c * r1, q * r1, z1), new Vec3(c * n1.x, q * n1.x, n1.z), k / (double)seg, z1);
                }
                for (int k = 0; k < seg; k++) { int b = s + k * 2; Tri(b, b + 1, b + 3); Tri(b, b + 3, b + 2); }
            }
        }

        private static Vec3 LatheNormal(double[] zr, int i, int other)
        {
            Vec3 Seg(int k)
            {
                double dz = zr[k * 2 + 2] - zr[k * 2], dr = zr[k * 2 + 3] - zr[k * 2 + 1];
                return Math.Abs(dz) + Math.Abs(dr) < 1e-9 ? Vec3.Zero : new Vec3(Math.Abs(dz) < 1e-9 ? 0 : Math.Sign(dz) * dz, 0, -dr * (Math.Abs(dz) < 1e-9 ? 0 : Math.Sign(dz)) + (Math.Abs(dz) < 1e-9 ? -dr * FaceSign(zr, k) : 0)).Normalized;
            }
            Vec3 me = Seg(i);
            int seg = other < i ? i - 1 : i + 1;
            if (seg < 0 || seg * 2 + 3 >= zr.Length) return me;
            Vec3 o = Seg(seg);
            if (o.SqrMagnitude < 0.5 || Vec3.Dot(me, o) < 0.75) return me; // різкий злам лишається різким
            return (me + o).Normalized;
        }

        /// <summary>Для плоского кільця: в який бік дивиться торець (назовні від сусідньої частини).</summary>
        private static double FaceSign(double[] zr, int k)
        {
            double dr = zr[k * 2 + 3] - zr[k * 2 + 1], z = zr[k * 2], side = 0;
            for (int i = 0; i < zr.Length; i += 2) side += zr[i] - z;
            // торець дивиться від решти тіла
            double want = side > 0 ? -1 : 1;
            return -want * Math.Sign(dr);
        }

        /// <summary>Циліндр або конус між двома точками з кришками.</summary>
        public void Cyl(Vec3 a, Vec3 b, double ra, double rb = -1, int seg = 14)
        {
            if (rb < 0) rb = ra;
            Vec3 z = b - a; double len = z.Magnitude; z = z.Normalized;
            Vec3 x = Vec3.Cross(Math.Abs(z.y) < 0.95 ? Vec3.Up : new Vec3(1, 0, 0), z).Normalized, y = Vec3.Cross(z, x);
            Push(new Xf { X = x, Y = y, Z = z, O = a });
            Lathe(seg, 0, 0, 0, ra, 0, ra, len, rb, len, rb, len, 0);
            Pop();
        }

        public void Cyl(double x0, double y0, double z0, double x1, double y1, double z1, double ra, double rb = -1, int seg = 14) =>
            Cyl(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1), ra, rb, seg);

        public void Tube(double r, int seg, params double[] xyz)
        {
            for (int i = 0; i + 5 < xyz.Length; i += 3)
            {
                Cyl(xyz[i], xyz[i + 1], xyz[i + 2], xyz[i + 3], xyz[i + 4], xyz[i + 5], r, r, seg);
                if (i > 0) Ball(xyz[i], xyz[i + 1], xyz[i + 2], r, r, r, seg);
            }
        }

        public void Ball(double cx, double cy, double cz, double rx, double ry, double rz, int seg = 14)
        {
            int rings = Math.Max(4, seg / 2), s = M.Pos.Count;
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    double a = i * 2 * Math.PI / seg, e = (j / (double)rings - 0.5) * Math.PI;
                    double x = Math.Cos(e) * Math.Cos(a), y = Math.Sin(e), z = Math.Cos(e) * Math.Sin(a);
                    Vert(new Vec3(cx + x * rx, cy + y * ry, cz + z * rz), new Vec3(x / rx, y / ry, z / rz), i / (double)seg, j / (double)rings);
                }
            for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++) { int b = s + j * (seg + 1) + i; Tri(b, b + 1, b + seg + 2); Tri(b, b + seg + 2, b + seg + 1); }
        }

        /// <summary>Фюзеляж: перерізи (z, центрX, центрY, півширина, піввисота, квадратність 2..6).</summary>
        public void Loft(int seg, params double[][] sec)
        {
            int s = M.Pos.Count, n = sec.Length;
            var ring = new Vec3[n, seg + 1];
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    double a = i * 2 * Math.PI / seg, c = Math.Cos(a), q = Math.Sin(a), p = 2 / sec[j][5];
                    ring[j, i] = new Vec3(sec[j][1] + Math.Sign(c) * Math.Pow(Math.Abs(c), p) * sec[j][3], sec[j][2] + Math.Sign(q) * Math.Pow(Math.Abs(q), p) * sec[j][4], sec[j][0]);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    int i0 = i == 0 ? seg - 1 : i - 1, i1 = i == seg ? 1 : i + 1;
                    Vec3 du = ring[j, i1] - ring[j, i0], dz = ring[Math.Min(j + 1, n - 1), i] - ring[Math.Max(j - 1, 0), i];
                    Vec3 nn = Vec3.Cross(du, dz), outw = ring[j, i] - new Vec3(sec[j][1], sec[j][2], sec[j][0]);
                    if (nn.SqrMagnitude < 1e-14) nn = outw.SqrMagnitude > 1e-9 ? outw : new Vec3(0, 0, j == 0 ? sec[0][0] - sec[1][0] : 1);
                    if (Vec3.Dot(nn, outw) < 0) nn = -nn;
                    Vert(ring[j, i], nn, i / (double)seg, sec[j][0]);
                }
            for (int j = 0; j + 1 < n; j++) for (int i = 0; i < seg; i++) { int b = s + j * (seg + 1) + i; Tri(b, b + 1, b + seg + 2); Tri(b, b + seg + 2, b + seg + 1); }
            foreach (int j in new[] { 0, n - 1 })
            {
                if (sec[j][3] < 0.02) continue;
                int q = Vert(new Vec3(sec[j][1], sec[j][2], sec[j][0]), new Vec3(0, 0, j == 0 ? sec[0][0] - sec[1][0] : sec[n - 1][0] - sec[n - 2][0]), 0.5, 0.5);
                for (int i = 0; i <= seg; i++) Vert(ring[j, i], new Vec3(0, 0, j == 0 ? sec[0][0] - sec[1][0] : sec[n - 1][0] - sec[n - 2][0]), 0, 0);
                for (int i = 1; i <= seg; i++) Tri(q, q + i, q + i + 1);
            }
        }

        /// <summary>
        /// Площина крила: корінь і кінець задані передньою кромкою та хордою (хорда йде назад, по -z), товщина відносна.
        /// </summary>
        public void Wing(Vec3 rootLE, double rootChord, Vec3 tipLE, double tipChord, double thick = 0.05, bool mirror = false)
        {
            WingHalf(rootLE, rootChord, tipLE, tipChord, thick);
            if (mirror) WingHalf(new Vec3(-rootLE.x, rootLE.y, rootLE.z), rootChord, new Vec3(-tipLE.x, tipLE.y, tipLE.z), tipChord, thick);
        }

        private void WingHalf(Vec3 r, double rc, Vec3 t, double tc, double thick)
        {
            Vec3 span = t - r, back = new Vec3(0, 0, -1), up = Vec3.Cross(back, span).Normalized;
            double[] cx = { 0, 0.12, 0.4, 1 }, cy = { 0, 0.75, 1, 0.06 };
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    Vec3 a = r + back * (rc * cx[i]) + up * (s * rc * thick * 0.5 * cy[i]), b = r + back * (rc * cx[i + 1]) + up * (s * rc * thick * 0.5 * cy[i + 1]);
                    Vec3 c = t + back * (tc * cx[i + 1]) + up * (s * tc * thick * 0.5 * cy[i + 1]), d = t + back * (tc * cx[i]) + up * (s * tc * thick * 0.5 * cy[i]);
                    Vec3 n = Vec3.Cross(b - a, span); if (Vec3.Dot(n, up * s) < 0) n = -n;
                    Quad(a, b, c, d, n, cx[i], 0, cx[i + 1], 1);
                }
            Vec3 tu = up * (tc * thick * 0.5), e = span.Normalized;
            Quad(t, t + back * (tc * 0.4) + tu, t + back * tc, t + back * (tc * 0.4) - tu, e);
            Quad(r, r + back * (rc * 0.4) + up * (rc * thick * 0.5), r + back * rc, r + back * (rc * 0.4) - up * (rc * thick * 0.5), -e);
        }
    }
}
