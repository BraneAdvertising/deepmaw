using System;
using System.Collections.Generic;

namespace Making;

/// <summary>
/// A solid from simple bodies put together, melted into one another or cut out of each other: a keyhole, a bowl, a window in a wall, a handle that grows out of a jug. Edges stay sharp where bodies meet and round where they melt.
/// The skin is found on a grid; each cell it passes gets the point that fits the planes of its crossings best (dual contouring: Ju, Losasso, Schaefer, Warren, "Dual Contouring of Hermite Data", 2002; written anew), then Lighter takes away what flat faces do not need.
/// </summary>
public sealed class Carved : Shape
{
    public enum Kind : byte { Box, Ball, Post, Bar, Ring }
    enum Way : byte { Add, Melt, Cut }
    readonly record struct Body(Kind Kind, Way Way, Pose Pose, V Half, float Round, float Soft, uint Tint);
    readonly List<Body> of = new(); readonly int fine; V lo = new(1e9f, 1e9f, 1e9f), hi = new(-1e9f, -1e9f, -1e9f); readonly Mesh[] made = new Mesh[3];
    /// <param name="fine">cells along its longest side, from close by</param>
    public Carved(int fine = 32) => this.fine = fine;
    /// <summary>half: of a box its half sides; ball: its radii; post: radius, half height, - (upright); bar: radius, half length between the ends, - (round ends); ring: radius of the ring, of its thickness, - (lies flat). round: edges taken off by so much. tint 0: the colour of the part.</summary>
    public Carved Add(Kind k, V half, Pose at, float round = 0, uint tint = 0) => Put(new(k, Way.Add, at, half, round, 0, tint));
    /// <summary>As Add, but it runs into what is there over so many metres.</summary>
    public Carved Melt(Kind k, V half, Pose at, float soft, float round = 0, uint tint = 0) => Put(new(k, Way.Melt, at, half, round, MathF.Max(1e-5f, soft), tint));
    /// <summary>Takes away. tint: the colour of the new faces.</summary>
    public Carved Cut(Kind k, V half, Pose at, float round = 0, uint tint = 0) => Put(new(k, Way.Cut, at, half, round, 0, tint));
    Carved Put(Body b)
    {
        of.Add(b); if (b.Way == Way.Cut) return this; V h = b.Kind switch { Kind.Post => new(b.Half.X, b.Half.Y, b.Half.X), Kind.Bar => new(b.Half.X, b.Half.Y + b.Half.X, b.Half.X), Kind.Ring => new(b.Half.X + b.Half.Y, b.Half.Y, b.Half.X + b.Half.Y), _ => b.Half }; V r = new(Reach(b.Pose.Right.X, b.Pose.Up.X, b.Pose.Ahead.X, h), Reach(b.Pose.Right.Y, b.Pose.Up.Y, b.Pose.Ahead.Y, h), Reach(b.Pose.Right.Z, b.Pose.Up.Z, b.Pose.Ahead.Z, h)), m = new V(1, 1, 1) * (0.25f * b.Soft); lo = V.Least(lo, b.Pose.At - r - m); hi = V.Most(hi, b.Pose.At + r + m); return this;
        static float Reach(float a, float b, float c, V h) => MathF.Abs(a) * h.X + MathF.Abs(b) * h.Y + MathF.Abs(c) * h.Z;
    }
    public override (V, V) Bounds => ((hi - lo) * 0.5f, (hi + lo) * 0.5f);

    static float One(in Body b, V world)
    {
        V p = b.Pose.Own(world), h = b.Half; float r = b.Round; switch (b.Kind)
        {
            case Kind.Ball: { V q = new(p.X / h.X, p.Y / h.Y, p.Z / h.Z), w = new(q.X / h.X, q.Y / h.Y, q.Z / h.Z); float k0 = q.Length, k1 = w.Length; return k1 < 1e-9f ? -MathF.Min(h.X, MathF.Min(h.Y, h.Z)) : k0 * (k0 - 1) / k1; }
            case Kind.Post: { float x = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - h.X + r, y = MathF.Abs(p.Y) - h.Y + r, a = MathF.Max(x, 0), c = MathF.Max(y, 0); return MathF.Min(MathF.Max(x, y), 0) + MathF.Sqrt(a * a + c * c) - r; }
            case Kind.Bar: { float y = p.Y - Math.Clamp(p.Y, -h.Y, h.Y); return MathF.Sqrt(p.X * p.X + y * y + p.Z * p.Z) - h.X; }
            case Kind.Ring: { float x = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - h.X; return MathF.Sqrt(x * x + p.Y * p.Y) - h.Y; }
            default: { float x = MathF.Abs(p.X) - h.X + r, y = MathF.Abs(p.Y) - h.Y + r, z = MathF.Abs(p.Z) - h.Z + r, a = MathF.Max(x, 0), c = MathF.Max(y, 0), e = MathF.Max(z, 0); return MathF.Min(MathF.Max(x, MathF.Max(y, z)), 0) + MathF.Sqrt(a * a + c * c + e * e) - r; }
        }
    }
    /// <summary>Metres to the skin, below 0 inside; who: the body whose skin is nearest.</summary>
    float Field(V p, out int who)
    {
        float d = 1e9f; who = 0; for (int i = 0; i < of.Count; i++) { var b = of[i]; float e = One(b, p); if (b.Way == Way.Cut) { if (-e > d) { d = -e; who = i; } } else if (b.Way == Way.Melt) { float k = b.Soft, h = MathF.Max(k - MathF.Abs(d - e), 0) / k; if (e < d) who = i; d = MathF.Min(d, e) - h * h * k * 0.25f; } else if (e < d) { d = e; who = i; } } return d;
    }
    float Field(V p) => Field(p, out _);
    V Slope(V p, float e) { float a = Field(p + new V(e, -e, -e)), b = Field(p + new V(-e, -e, e)), c = Field(p + new V(-e, e, -e)), d = Field(p + new V(e, e, e)); return new V(a - b - c + d, -a - b + c + d, -a + b - c + d).Unit; }

    public override void Draw(Mesh m, int level)
    {
        Mesh q; lock (made) q = made[level] ??= Grow(level); uint own = m.Tint; int o = m.At.Count; for (int i = 0; i < q.At.Count; i++) { m.Tint = q.Colour[i] == 0 ? own : q.Colour[i]; m.Point(q.At[i], q.Normal[i]); } m.Tint = own; for (int i = 0; i < q.Index.Count; i += 3) m.Three(o + q.Index[i], o + q.Index[i + 1], o + q.Index[i + 2]);
    }
    Mesh Grow(int level)
    {
        V size = hi - lo; float cell = MathF.Max(size.X, MathF.Max(size.Y, size.Z)) / MathF.Max(6, level == 0 ? fine : level == 1 ? fine * 0.6f : fine * 0.35f), eps = cell * 0.02f; V from = lo - new V(1.37f, 1.31f, 1.43f) * cell;   // odd shares, so that no face of a body lies just on the grid
        int nx = (int)(size.X / cell) + 5, ny = (int)(size.Y / cell) + 5, nz = (int)(size.Z / cell) + 5, row = nx, sheet = nx * ny; var f = new float[sheet * nz]; V At(int x, int y, int z) => from + new V(x, y, z) * cell;
        // four by four by four together: far from the skin nothing is asked
        for (int z0 = 0; z0 < nz; z0 += 4) for (int y0 = 0; y0 < ny; y0 += 4) for (int x0 = 0; x0 < nx; x0 += 4) { float d = Field(At(x0, y0, z0) + new V(1.5f, 1.5f, 1.5f) * cell); bool far = MathF.Abs(d) > cell * 5; for (int z = z0; z < Math.Min(nz, z0 + 4); z++) for (int y = y0; y < Math.Min(ny, y0 + 4); y++) for (int x = x0; x < Math.Min(nx, x0 + 4); x++) f[x + row * y + sheet * z] = far ? d : Field(At(x, y, z)); }
        var id = new int[f.Length]; var at = new List<V>(); var flat = new List<V>(); /* where nothing bends sharply: the way it looks; else zero */ for (int z = 0; z + 1 < nz; z++) for (int y = 0; y + 1 < ny; y++) for (int x = 0; x + 1 < nx; x++)
        {
            int o = x + row * y + sheet * z, inside = 0; for (int k = 0; k < 8; k++) if (f[o + (k & 1) + (k >> 1 & 1) * row + (k >> 2) * sheet] < 0) inside++; if (inside is 0 or 8) continue;
            // the point that lies on all the planes of the crossings, drawn a little to their middle (that decides where the planes leave it open)
            V mid = V.Zero; int n = 0; Span<V> ps = stackalloc V[12], ns = stackalloc V[12]; for (int k = 0; k < 8; k++) for (int a = 1; a < 8; a <<= 1) { if ((k & a) != 0) continue; int i = o + (k & 1) + (k >> 1 & 1) * row + (k >> 2) * sheet, j = i + (a == 1 ? 1 : a == 2 ? row : sheet); float p = f[i], q = f[j]; if (p < 0 == q < 0) continue; V u = At(x + (k & 1), y + (k >> 1 & 1), z + (k >> 2)), w = u + new V(a == 1 ? cell : 0, a == 2 ? cell : 0, a == 4 ? cell : 0); float t = p / (p - q); for (int s = 0; s < 2; s++) { float g = Field(V.Mix(u, w, t)); if (MathF.Abs(g) < eps * 0.1f) break; if (g < 0 == p < 0) { u = V.Mix(u, w, t); p = g; } else { w = V.Mix(u, w, t); q = g; } t = p / (p - q); } V c = V.Mix(u, w, t); ps[n] = c; ns[n] = Slope(c, eps); mid += c; n++; }
            mid *= 1f / n; float xx = 0.02f, xy = 0, xz = 0, yy = 0.02f, yz = 0, zz = 0.02f, bx = 0, by = 0, bz = 0; for (int i = 0; i < n; i++) { V v = ns[i]; float d = V.Dot(v, ps[i] - mid); xx += v.X * v.X; xy += v.X * v.Y; xz += v.X * v.Z; yy += v.Y * v.Y; yz += v.Y * v.Z; zz += v.Z * v.Z; bx += v.X * d; by += v.Y * d; bz += v.Z * d; }
            float A = yy * zz - yz * yz, B = xz * yz - xy * zz, C = xy * yz - xz * yy, det = xx * A + xy * B + xz * C; V off = new V(A * bx + B * by + C * bz, B * bx + (xx * zz - xz * xz) * by + (xy * xz - xx * yz) * bz, C * bx + (xy * xz - xx * yz) * by + (xx * yy - xy * xy) * bz) * (1 / det); float most = cell * 0.9f; off = new(Math.Clamp(off.X, -most, most), Math.Clamp(off.Y, -most, most), Math.Clamp(off.Z, -most, most)); at.Add(mid + off); id[o] = at.Count; V all = V.Zero; for (int i = 0; i < n; i++) all += ns[i]; all = all.Unit; bool calm = true; for (int i = 0; i < n; i++) calm &= V.Dot(all, ns[i]) > 0.93f; flat.Add(calm ? all : V.Zero);
        }
        // every corner of a face looks as the skin does just beside it, so that an edge is an edge from both sides
        var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); bool dyed = of.Exists(b => b.Tint != 0); var same = new Dictionary<(int, int, uint), int>(); int Corner(int p, V beside) { V a = at[p]; if (flat[p] != V.Zero && !dyed) { if (!same.TryGetValue((p, 0, 0), out int one)) same[(p, 0, 0)] = one = m.Point(a, flat[p]); return one; } V spot = V.Mix(a, beside, 0.3f); float e = cell * 0.06f; for (int s = 0; s < 2; s++) spot -= Slope(spot, e) * Field(spot); V n = Slope(spot, e); Field(spot, out int who); uint tint = of[who].Tint; int key = ((int)MathF.Round(n.X * 5) + 8) | ((int)MathF.Round(n.Y * 5) + 8) << 5 | ((int)MathF.Round(n.Z * 5) + 8) << 10; if (!same.TryGetValue((p, key, tint), out int k)) { m.Tint = tint; same[(p, key, tint)] = k = m.Point(a, n); } return k; }
        for (int z = 1; z + 1 < nz; z++) for (int y = 1; y + 1 < ny; y++) for (int x = 1; x + 1 < nx; x++)
        {
            int o = x + row * y + sheet * z; bool here = f[o] < 0; for (int a = 0; a < 3; a++)
            {
                int d = a == 0 ? 1 : a == 1 ? row : sheet, u = a == 0 ? row : a == 1 ? sheet : 1, v = a == 0 ? sheet : a == 1 ? 1 : row; if (here == f[o + d] < 0) continue; int p = id[o - u - v] - 1, q = id[o - v] - 1, r = id[o] - 1, s = id[o - u] - 1; if (p < 0 || q < 0 || r < 0 || s < 0) continue; V c = (at[p] + at[q] + at[r] + at[s]) * 0.25f; p = Corner(p, c); q = Corner(q, c); r = Corner(r, c); s = Corner(s, c); if (!here) (q, s) = (s, q);
                if ((m.At[p] - m.At[r]).Length <= (m.At[q] - m.At[s]).Length) { m.Three(p, s, r); m.Three(p, r, q); } else { m.Three(p, s, q); m.Three(q, s, r); }
            }
        }
        for (int i = 0; i < m.Index.Count; i += 3)
        {   // in tight corners a face may look elsewhere than its points: it gets points of its own
            int x = m.Index[i], y = m.Index[i + 1], z = m.Index[i + 2]; V n = V.Cross(m.At[z] - m.At[x], m.At[y] - m.At[x]); if (n.Length < 1e-12f) continue; n = n.Unit; for (int k = 0; k < 3; k++) { int c = m.Index[i + k]; if (V.Dot(n, m.Normal[c]) > 0.15f) continue; m.Tint = m.Colour[c]; m.Index[i + k] = m.Point(m.At[c], n); }
        }
        Lighter.Reduce(m, 0, 60, cell * (level == 0 ? 0.03f : level == 1 ? 0.1f : 0.25f)); return m.Swept();
    }
}
