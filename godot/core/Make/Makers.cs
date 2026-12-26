using System;
using System.Collections.Generic;

namespace Making;

/// <summary>A shape that can be drawn at three levels: 0 from close by, 1 across the street, 2 far away. A shape is only numbers; Draw gives it points around its own middle.</summary>
public abstract class Shape
{
    public abstract void Draw(Mesh m, int level);
    /// <summary>Half the size of a box round it, and where the middle of that box is.</summary>
    public abstract (V Half, V Middle) Bounds { get; }
    /// <summary>Walls so many metres thick, hollow inside; 0: solid.</summary>
    public float Wall;
    /// <summary>A line with fewer points that nowhere leaves the old one by more than so many metres (Douglas and Peucker, 1973).</summary>
    protected static List<T> Fewer<T>(List<T> p, Func<T, V> at, float off)
    {
        var keep = new bool[p.Count]; keep[0] = keep[^1] = true; void Between(int a, int b)
        {
            V from = at(p[a]), way = at(p[b]) - from; float l = V.Dot(way, way), most = off; int who = -1; for (int i = a + 1; i < b; i++) { V d = at(p[i]) - from; float t = l > 1e-12f ? Math.Clamp(V.Dot(d, way) / l, 0, 1) : 0, h = (d - way * t).Length; if (h > most) { most = h; who = i; } }
            if (who < 0) return; keep[who] = true; Between(a, who); Between(who, b);
        }
        Between(0, p.Count - 1); var o = new List<T>(); for (int i = 0; i < p.Count; i++) if (keep[i]) o.Add(p[i]); return o;
    }
}

/// <summary>A box whose edges are taken off. The faces keep their own way of shining and the slope between them runs over from one to the next: 44 triangles look like a rounded edge.</summary>
public sealed class Box : Shape
{
    public readonly V Half; public readonly float Bevel;
    /// <param name="taper">how much smaller the top is than the foot, as a share (x, z)</param>
    public Box(V size, float bevel = 0.01f, float taperX = 0, float taperZ = 0) { Half = size * 0.5f; float least = MathF.Min(Half.X, MathF.Min(Half.Y, Half.Z)); Bevel = MathF.Min(bevel, 0.9f * least); tx = taperX; tz = taperZ; }
    readonly float tx, tz; public override (V, V) Bounds => (Half, V.Zero);
    V Taper(V p) { float t = (p.Y / MathF.Max(1e-6f, Half.Y) + 1) * 0.5f; return new(p.X * (1 - tx * t), p.Y, p.Z * (1 - tz * t)); }
    public override void Draw(Mesh m, int level)
    {
        float b = level == 0 ? Bevel : 0; Span<int> v = stackalloc int[24];   // for each of the 8 corners the points of its x, y and z face
        for (int k = 0; k < 8; k++)
        {
            float x = (k & 1) != 0 ? 1 : -1, y = (k & 2) != 0 ? 1 : -1, z = (k & 4) != 0 ? 1 : -1;
            v[k * 3] = m.Point(Taper(new(x * Half.X, y * (Half.Y - b), z * (Half.Z - b))), new V(x, 0, 0)); v[k * 3 + 1] = m.Point(Taper(new(x * (Half.X - b), y * Half.Y, z * (Half.Z - b))), new V(0, y, 0)); v[k * 3 + 2] = m.Point(Taper(new(x * (Half.X - b), y * (Half.Y - b), z * Half.Z)), new V(0, 0, z), z > 0 ? (x + 1) / 2 : -1, z > 0 ? (1 - y) / 2 : -1);
        }
        int A(Span<int> q, int corner, int axis) => q[corner * 3 + axis];
        for (int side = 0; side < 2; side++)
        {
            int s = side; void Face(Span<int> q, int axis, int a, int b1, int c, int d) { if (s == 1) m.Four(A(q, a, axis), A(q, b1, axis), A(q, c, axis), A(q, d, axis)); else m.Four(A(q, d, axis), A(q, c, axis), A(q, b1, axis), A(q, a, axis)); }
            Face(v, 0, s, s + 4, s + 6, s + 2); Face(v, 1, 2 * s, 2 * s + 1, 2 * s + 5, 2 * s + 4); Face(v, 2, 4 * s, 4 * s + 2, 4 * s + 3, 4 * s + 1);
        }
        if (b <= 0) return;
        void Strip(Span<int> q, int c0, int c1, int a0, int a1) { V outward = m.Normal[A(q, c0, a0)] + m.Normal[A(q, c0, a1)]; int p = A(q, c0, a0), r = A(q, c1, a0), t = A(q, c1, a1), u = A(q, c0, a1); if (V.Dot(V.Cross(m.At[r] - m.At[p], m.At[t] - m.At[p]), outward) > 0) m.Four(p, u, t, r); else m.Four(p, r, t, u); }
        for (int k = 0; k < 8; k++)
        {
            if ((k & 1) == 0) Strip(v, k, k | 1, 1, 2); if ((k & 2) == 0) Strip(v, k, k | 2, 0, 2); if ((k & 4) == 0) Strip(v, k, k | 4, 0, 1);
            int x = A(v, k, 0), y = A(v, k, 1), z = A(v, k, 2); V o = m.Normal[x] + m.Normal[y] + m.Normal[z]; if (V.Dot(V.Cross(m.At[y] - m.At[x], m.At[z] - m.At[x]), o) > 0) m.Three(x, z, y); else m.Three(x, y, z);
        }
    }
}

/// <summary>A profile turned about the upright axis: bottles, posts, lamps, wheels, domes, pots. Where the profile bends by more than Sharp the edge stays an edge.</summary>
public sealed class Turned : Shape
{
    readonly (float R, float Y)[] p; readonly int sides; readonly bool cap; readonly float squash; readonly V half, middle; const float Sharp = 0.72f;   // cosine of 44 degrees
    /// <param name="profile">radius and height, from the foot to the top</param> <param name="sides">round about, from close by</param> <param name="squash">depth as a share of the width</param>
    public Turned((float R, float Y)[] profile, int sides = 20, bool closed = true, float squash = 1)
    {
        p = profile; this.sides = sides; cap = closed && profile[0] != profile[^1]; /* a profile that comes back to its beginning is a ring */ this.squash = squash; float r = 0, lo = 1e9f, hi = -1e9f; foreach (var q in p) { r = MathF.Max(r, q.R); lo = MathF.Min(lo, q.Y); hi = MathF.Max(hi, q.Y); } half = new(r, (hi - lo) / 2, r * squash); middle = new(0, (hi + lo) / 2, 0);
    }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        int n = level == 0 ? sides : level == 1 ? Math.Max(6, sides / 2) : Math.Max(5, sides / 4); var q = new List<(float R, float Y)>(p);
        if (level > 0) q = Fewer(q, a => new V(a.R, a.Y, 0), (level == 1 ? 0.03f : 0.12f) * MathF.Max(half.X, half.Y));
        if (cap) { if (q[0].R > 1e-5f) q.Insert(0, (0, q[0].Y)); if (q[^1].R > 1e-5f) q.Add((0, q[^1].Y)); }
        int k = q.Count - 1; var way = new (float R, float Y)[k]; for (int i = 0; i < k; i++) { float dr = q[i + 1].R - q[i].R, dy = q[i + 1].Y - q[i].Y, l = MathF.Sqrt(dr * dr + dy * dy) + 1e-9f; way[i] = (dy / l, -dr / l); }
        var foot = new int[n + 1]; var top = new int[n + 1]; for (int i = 0; i < k; i++)
        {
            (float R, float Y) a = way[i], b = way[i]; if (i > 0 && way[i - 1].R * a.R + way[i - 1].Y * a.Y > Sharp) a = (a.R + way[i - 1].R, a.Y + way[i - 1].Y); if (i < k - 1 && way[i + 1].R * b.R + way[i + 1].Y * b.Y > Sharp) b = (b.R + way[i + 1].R, b.Y + way[i + 1].Y);
            for (int s = 0; s <= n; s++) { float t = s * MathF.Tau / n, c = MathF.Cos(t), z = MathF.Sin(t); bool lid = way[i].Y > 0.99f; float f0 = q[i].R / half.X, f1 = q[i + 1].R / half.X; /* a level top can be printed on */ foot[s] = m.Point(new(q[i].R * c, q[i].Y, q[i].R * z * squash), new V(a.R * c * squash, a.Y * squash, a.R * z).Unit, lid ? (f0 * c + 1) / 2 : -1, lid ? (f0 * z + 1) / 2 : -1); top[s] = m.Point(new(q[i + 1].R * c, q[i + 1].Y, q[i + 1].R * z * squash), new V(b.R * c * squash, b.Y * squash, b.R * z).Unit, lid ? (f1 * c + 1) / 2 : -1, lid ? (f1 * z + 1) / 2 : -1); }
            for (int s = 0; s < n; s++) { if (q[i].R < 1e-5f) m.Three(foot[s], top[s + 1], top[s]); else if (q[i + 1].R < 1e-5f) m.Three(foot[s], foot[s + 1], top[s]); else m.Four(foot[s], foot[s + 1], top[s + 1], top[s]); }
        }
    }
}

/// <summary>A round pipe along a path, thick or thin where one wants it. The rings do not twist: their frames follow Wang, Juettler, Zheng, Liu, "Computation of Rotation Minimizing Frames" (2008), the double reflection.</summary>
public sealed class Pipe : Shape
{
    readonly V[] path; readonly float[] r; readonly int sides; readonly bool ring; /// <summary>Its points and how thick it is there.</summary>
    internal V[] Path => path; internal float[] Thick => r; internal bool Ring => ring;
    readonly float flat; readonly V half, middle; /// <summary>Laid like a rope: every corner carries how many turns along (of 256) and where round it lies, for the drawing.</summary>
    public bool Laid;
    /// <param name="ring">the end meets the beginning</param> <param name="flat">height across as a share of the width: a strap, a rail</param>
    public Pipe(V[] path, float radius, int sides = 10, bool ring = false, float flat = 1, float end = -1)
    {
        this.path = path; this.sides = sides; this.ring = ring; this.flat = flat; r = new float[path.Length]; for (int i = 0; i < r.Length; i++) r[i] = end < 0 ? radius : radius + (end - radius) * i / MathF.Max(1, r.Length - 1);
        V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; for (int i = 0; i + 1 < path.Length || ring && i < path.Length; i++) { V a = path[i], b = path[(i + 1) % path.Length], d = (b - a).Unit; float w = MathF.Max(r[i], r[(i + 1) % r.Length]); V o = new(w * MathF.Sqrt(MathF.Max(0, 1 - d.X * d.X)), w * MathF.Sqrt(MathF.Max(0, 1 - d.Y * d.Y)), w * MathF.Sqrt(MathF.Max(0, 1 - d.Z * d.Z))); lo = V.Least(lo, V.Least(a, b) - o); hi = V.Most(hi, V.Most(a, b) + o); }
        half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f;
    }
    public override (V, V) Bounds => (half, middle);
    /// <summary>A soft curve through the given corners.</summary>
    public static V[] Curve(int steps, params V[] p)
    {
        var o = new List<V>(); for (int i = 0; i + 1 < p.Length; i++) { V a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; for (int k = 0; k < steps; k++) { float t = k / (float)steps, u = t * t, w = u * t; o.Add(b * (1 - 2.5f * u + 1.5f * w) + a * (-0.5f * t + u - 0.5f * w) + c * (0.5f * t + 2 * u - 1.5f * w) + d * (-0.5f * u + 0.5f * w)); } } o.Add(p[^1]); return o.ToArray();
    }
    /// <summary>Straight pieces with round corners, as a bent pipe has them.</summary>
    public static V[] Bent(float radius, params V[] p)
    {
        var o = new List<V> { p[0] }; for (int i = 1; i + 1 < p.Length; i++) { V a = p[i - 1] - p[i], b = p[i + 1] - p[i]; float cut = MathF.Min(radius, 0.48f * MathF.Min(a.Length, b.Length)); V from = p[i] + a.Unit * cut, to = p[i] + b.Unit * cut; for (int k = 0; k <= 4; k++) { float t = k / 4f; o.Add(V.Mix(V.Mix(from, p[i], t), V.Mix(p[i], to, t), t)); } } o.Add(p[^1]); return o.ToArray();
    }
    public override void Draw(Mesh m, int level)
    {
        var q = new List<V>(path); var w = new List<float>(r); if (level > 0 && !ring) { var both = new List<(V At, float R)>(); for (int i = 0; i < q.Count; i++) both.Add((q[i], r[i])); both = Fewer(both, a => a.At, (level == 1 ? 0.02f : 0.07f) * half.Length); q.Clear(); w.Clear(); foreach (var a in both) { q.Add(a.At); w.Add(a.R); } } else if (level > 0) for (int i = q.Count - 1; i > 0 && q.Count > 8; i -= 2) { q.RemoveAt(i); w.RemoveAt(i); }
        int n = level == 0 ? sides : level == 1 ? Math.Max(4, sides / 2) : 3, k = q.Count; V Dir(int i) => ring ? (q[(i + 1) % k] - q[(i + k - 1) % k]).Unit : (q[Math.Min(k - 1, i + 1)] - q[Math.Max(0, i - 1)]).Unit;
        V t0 = Dir(0), side = MathF.Abs(t0.Y) > 0.9f ? V.Cross(t0, V.Ahead).Unit : V.Cross(V.Up, t0).Unit; int rings = ring ? k + 1 : k; var last = new int[n + 1]; var now = new int[n + 1]; V tl = t0, pl = q[0]; float along = 0;
        for (int i = 0; i < rings; i++)
        {
            V at = q[i % k], t = Dir(i % k); if (i > 0) { along += (at - pl).Length / MathF.Max(1e-4f, 6 * w[i % k] * 256); V v1 = at - pl; float c1 = V.Dot(v1, v1); if (c1 > 1e-12f) { V sl = side - v1 * (2 / c1 * V.Dot(v1, side)), tt = tl - v1 * (2 / c1 * V.Dot(v1, tl)), v2 = t - tt; float c2 = V.Dot(v2, v2); side = c2 > 1e-12f ? sl - v2 * (2 / c2 * V.Dot(v2, sl)) : sl; } }
            tl = t; pl = at; V up = V.Cross(t, side); float bend = 1; if (i > 0 && i < k - 1 || ring) { float c = V.Dot((at - q[(i % k + k - 1) % k]).Unit, t); bend = 1 / MathF.Max(0.6f, c); }
            for (int s = 0; s <= n; s++) { float a = s * MathF.Tau / n, c = MathF.Cos(a), z = MathF.Sin(a); now[s] = m.Point(at + (side * c + up * (z * flat)) * (w[i % k] * bend), (side * (c * flat) + up * z).Unit); if (Laid) m.Print[^1] = (MathF.Min(1, along), s / (float)n); }
            if (i > 0) for (int s = 0; s < n; s++) m.Four(last[s], now[s], now[s + 1], last[s + 1]); (last, now) = (now, last);
            if (!ring && (i == 0 || i == k - 1)) { V face = i == 0 ? -t : t; int mid = m.Point(at, face), first = m.At.Count; for (int s = 0; s <= n; s++) { float a = s * MathF.Tau / n; m.Point(at + (side * MathF.Cos(a) + up * (MathF.Sin(a) * flat)) * (w[i] * bend), face); } for (int s = 0; s < n; s++) if (i == 0) m.Three(mid, first + s, first + s + 1); else m.Three(mid, first + s + 1, first + s); }
        }
    }
}

/// <summary>A skin over a grid of points, so thick: seats, awnings, hulls, roofs, cloth. Seen from both sides.</summary>
public sealed class Shell : Shape
{
    readonly V[,] g; readonly V half, middle; readonly bool sharp;
    /// <param name="grid">rows from front to back, in each the points from left to right</param> <param name="edges">every field keeps its own face (corrugated sheet, slats) instead of running over into the next</param>
    public Shell(V[,] grid, float thick, bool edges = false) { g = grid; Wall = thick; sharp = edges; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var q in g) { lo = V.Least(lo, q); hi = V.Most(hi, q); } half = (hi - lo) * 0.5f + new V(thick, thick, thick) * 0.5f; middle = (hi + lo) * 0.5f; }
    /// <summary>A grid from a rule: u from left to right and v from front to back, both 0 to 1.</summary>
    public static V[,] Grid(int across, int along, Func<float, float, V> rule) { var g = new V[along + 1, across + 1]; for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++) g[j, i] = rule(i / (float)across, j / (float)along); return g; }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        int rows = g.GetLength(0), cols = g.GetLength(1), step = level == 0 ? 1 : level == 1 ? 2 : 4; var a = Steps(rows, step); var b = Steps(cols, step); static List<int> Steps(int n, int s) { var l = new List<int>(); for (int i = 0; i < n - 1; i += s) l.Add(i); l.Add(n - 1); return l; }
        V N(int j, int i) { V x = g[j, Math.Min(cols - 1, i + 1)] - g[j, Math.Max(0, i - 1)], z = g[Math.Min(rows - 1, j + 1), i] - g[Math.Max(0, j - 1), i]; return V.Cross(z, x).Unit; }
        for (int side = 1; side >= -1; side -= 2)
        {
            if (sharp) { for (int j = 0; j + 1 < a.Count; j++) for (int i = 0; i + 1 < b.Count; i++) { V p = g[a[j], b[i]], q = g[a[j], b[i + 1]], r = g[a[j + 1], b[i + 1]], s = g[a[j + 1], b[i]], n = V.Cross(r - p, q - p).Unit * -1; n = V.Cross(s - p, q - p).Unit; V o = n * (side * Wall / 2); Quad(p + o, q + o, r + o, s + o, n * side, side > 0); } continue; }
            var id = new int[a.Count, b.Count]; for (int j = 0; j < a.Count; j++) for (int i = 0; i < b.Count; i++) { V n = N(a[j], b[i]) * side; id[j, i] = m.Point(g[a[j], b[i]] + n * (Wall / 2), n, side > 0 ? b[i] / (cols - 1f) : -1, side > 0 ? a[j] / (rows - 1f) : -1); }
            for (int j = 0; j + 1 < a.Count; j++) for (int i = 0; i + 1 < b.Count; i++) if (side > 0) m.Four(id[j, i], id[j, i + 1], id[j + 1, i + 1], id[j + 1, i]); else m.Four(id[j, i], id[j + 1, i], id[j + 1, i + 1], id[j, i + 1]);
        }
        void Quad(V p, V q, V r, V s, V n, bool front) { int o = m.Point(p, n); m.Point(q, n); m.Point(r, n); m.Point(s, n); if (front) m.Four(o, o + 1, o + 2, o + 3); else m.Four(o, o + 3, o + 2, o + 1); }
        if (Wall < 0.004f || level == 2) return;   // the rim of thicker sheets
        void Rim(int j0, int i0, int j1, int i1, V outward) { V p = g[j0, i0], q = g[j1, i1], n = N(j0, i0) * (Wall / 2), k = N(j1, i1) * (Wall / 2); if (V.Dot(V.Cross(q - p, n), outward) < 0) (p, q, n, k) = (q, p, k, n); Quad(p - n, p + n, q + k, q - k, outward, true); }
        for (int i = 0; i + 1 < b.Count; i++) { Rim(0, b[i], 0, b[i + 1], (g[0, b[i]] - g[Math.Min(1, rows - 1), b[i]]).Unit); Rim(rows - 1, b[i], rows - 1, b[i + 1], (g[rows - 1, b[i]] - g[rows - 2, b[i]]).Unit); }
        for (int j = 0; j + 1 < a.Count; j++) { Rim(a[j], 0, a[j + 1], 0, (g[a[j], 0] - g[a[j], 1]).Unit); Rim(a[j], cols - 1, a[j + 1], cols - 1, (g[a[j], cols - 1] - g[a[j], cols - 2]).Unit); }
    }
}

/// <summary>Leaves: many small bent blades on a ball or a flat cushion, each its own way; far away a rough lump of the same size.</summary>
public sealed class Leaves : Shape
{
    readonly V half; readonly int count; readonly float size, stand; readonly uint seed;
    /// <param name="half">half the size of the cushion</param> <param name="count">blades from close by</param> <param name="size">length of a blade</param> <param name="stand">0 they lie flat on the cushion, 1 they stand up like grass</param>
    public Leaves(V half, int count, float size, uint seed, float stand = 0.3f) { this.half = half; this.count = count; this.size = size; this.seed = seed; this.stand = stand; Wall = 0.0008f; }
    public override (V, V) Bounds => (half, V.Zero);
    public override void Draw(Mesh m, int level)
    {
        var g = new Dice(seed); int n = level == 0 ? count : level == 1 ? count / 3 : 0; float s = level == 1 ? size * 1.6f : size;
        if (level == 2) { var lump = new (float, float)[] { (0.5f, -1), (1, -0.35f), (0.95f, 0.3f), (0.55f, 0.85f), (0, 1) }; for (int i = 0; i < lump.Length; i++) lump[i] = (lump[i].Item1 * half.X, lump[i].Item2 * half.Y); new Turned(lump, 20, false, half.Z / half.X).Draw(m, 2); return; }
        for (int i = 0; i < n; i++)
        {
            float a = g.Range(0, MathF.Tau), y = g.Range(-0.5f, 1), r = MathF.Sqrt(MathF.Max(0, 1 - y * y)); V o = new(r * MathF.Cos(a), y, r * MathF.Sin(a)), at = o * half * g.Range(0.72f, 1), up = V.Mix(o, V.Up, stand).Unit, side = V.Cross(up, new V(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1))).Unit, n0 = V.Cross(side, up).Unit; float l = s * g.Range(0.7f, 1.25f), w = l * 0.28f;
            V shine = V.Mix(o, n0, 0.35f).Unit, tip = at + up * l + n0 * (0.25f * l); int p = m.Point(at, shine); m.Point(at + up * (0.5f * l) + side * w, shine); m.Point(tip, shine); m.Point(at + up * (0.5f * l) - side * w, shine); m.Four(p, p + 1, p + 2, p + 3); m.Four(p, p + 3, p + 2, p + 1);
        }
    }
}
