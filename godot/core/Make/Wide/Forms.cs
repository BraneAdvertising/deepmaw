using System;
using System.Collections.Generic;

namespace Making;

/// <summary>A soft body: round bones of two thicknesses that run into one another like wet clay. The skin is drawn over a grid (surface nets: one point in each cell the skin passes, S. Gibson 1998, written anew). For animals, fruit, clouds, whatever has no edges.</summary>
public sealed class Blob : Shape
{
    /// <param name="Tint">0: the colour of the part</param> <param name="Wide">how much wider than round it is along x, y and z</param> <param name="Melt">how far it runs into the others, as a share of the thinner radius</param>
    public readonly record struct Bone(V A, V B, float Ra, float Rb, uint Tint, V Wide, float Melt);
    readonly Bone[] bones; readonly V half, middle; readonly int fine; readonly float melt;
    /// <summary>The part's own colour, so much darker: for Paint, so that a wish for another colour reaches the pattern too.</summary>
    public static uint Own(float share) => (uint)Math.Clamp(share * 255, 1, 254) << 24;
    /// <summary>Changes the colour of a point: where it is, which way it looks, on which bone, its colour (0: the part's own; the answer may be 0 or Own as well). For stripes and patches.</summary>
    public Func<V, V, int, uint, uint> Paint; /// <summary>All of one colour: a statue.</summary>
    public bool Plain; uint own;
    /// <param name="fine">cells along the longest side, from close by</param>
    public Blob(IList<Bone> from, int fine = 56)
    {
        bones = new Bone[from.Count]; from.CopyTo(bones, 0); this.fine = fine; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; melt = 1e-4f; foreach (var b in bones) { V a = b.Wide * b.Ra, c = b.Wide * b.Rb; lo = V.Least(lo, V.Least(b.A - a, b.B - c)); hi = V.Most(hi, V.Most(b.A + a, b.B + c)); melt = MathF.Max(melt, b.Melt * MathF.Max(b.Ra, b.Rb)); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f;
    }
    public override (V, V) Bounds => (half, middle);
    static float One(in Bone b, V p) { V ab = b.B - b.A; float l = V.Dot(ab, ab), t = l < 1e-12f ? 0 : Math.Clamp(V.Dot(p - b.A, ab) / l, 0, 1); V q = p - b.A - ab * t; float least = MathF.Min(b.Wide.X, MathF.Min(b.Wide.Y, b.Wide.Z)); q = new(q.X / b.Wide.X, q.Y / b.Wide.Y, q.Z / b.Wide.Z); return (q.Length - b.Ra - (b.Rb - b.Ra) * t) * least; }
    /* how far a bone runs into the others */ static float Reach(in Bone b) => b.Melt * MathF.Min(b.Ra, b.Rb) * MathF.Min(b.Wide.X, MathF.Min(b.Wide.Y, b.Wide.Z)) + 1e-6f;
    float Field(V p, ReadOnlySpan<int> near) { float d = 1e9f; foreach (int i in near) { ref readonly var b = ref bones[i]; float e = One(b, p), k = Reach(b), h = MathF.Max(k - MathF.Abs(d - e), 0) / k; d = MathF.Min(d, e) - h * h * k * 0.25f; } return d; }
    sealed class Skin { public V[] At, Normal; public uint[] Tint; public int[] Index; } readonly Skin[] made = new Skin[3];
    public override void Draw(Mesh m, int level)
    {
        var q = made[level] ??= Grow(level); own = m.Tint; int o = m.At.Count; for (int i = 0; i < q.At.Length; i++) { V place = q.At[i]; int who = (int)(q.Tint[i]); uint tint = Plain ? 0 : bones[who].Tint; if (Paint != null && !Plain) tint = Paint(place, q.Normal[i], who, tint); m.Tint = tint == 0 ? own : tint >> 24 != 0 ? Wish.Shade(own, (tint >> 24) / 255f) : tint; m.Point(place, q.Normal[i]); } m.Tint = own; for (int i = 0; i < q.Index.Length; i += 3) m.Three(o + q.Index[i], o + q.Index[i + 1], o + q.Index[i + 2]);
    }
    Skin Grow(int level)
    {
        float cell = 2 * MathF.Max(half.X, MathF.Max(half.Y, half.Z)) / (level == 0 ? fine * 0.65f /* what is finer than this the picture gets from the normals, and it is dear to make lighter again */ : level == 1 ? fine * (fine > 80 ? 0.46f : 0.36f) : MathF.Max(9, fine * 0.2f)), edge = cell * 1.5f + 0.25f * melt; V from = middle - half - new V(edge, edge, edge);
        int nx = (int)((2 * half.X + 2 * edge) / cell) + 2, ny = (int)((2 * half.Y + 2 * edge) / cell) + 2, nz = (int)((2 * half.Z + 2 * edge) / cell) + 2; var f = new float[nx * ny * nz]; Array.Fill(f, 1e3f); int I(int x, int y, int z) => x + nx * (y + ny * z);
        /* blocks of four by four by four: each asks only the bones that can reach it; those far from the skin, outside or deep within, are left out. Layers are reckoned side by side: each writes only its own numbers */
        const int B = 4; int bx = (nx + B - 1) / B, by = (ny + B - 1) / B, bz = (nz + B - 1) / B; float reach = cell * 1.5f * 1.7321f * 1.12f; var mineOf = new int[bx * by * bz][]; void Layer(int z0)
        {
            var near = new int[bones.Length]; var e = new float[bones.Length]; for (int y0 = 0; y0 < by; y0++) for (int x0 = 0; x0 < bx; x0++)
            {
                V mid = from + new V(x0 * B + 1.5f, y0 * B + 1.5f, z0 * B + 1.5f) * cell; float least = 1e9f; for (int i = 0; i < bones.Length; i++) { e[i] = One(bones[i], mid); least = MathF.Min(least, e[i]); } if (least > reach + cell + 0.25f * melt) continue; bool deep = least < -reach - cell; int n = 0; if (!deep) { float first = 0; for (int i = 0; i < bones.Length; i++) if (e[i] < least + 2 * reach) first = MathF.Max(first, Reach(bones[i])); for (int i = 0; i < bones.Length; i++) if (e[i] < least + 2 * reach + MathF.Max(first, Reach(bones[i]))) near[n++] = i; mineOf[x0 + bx * (y0 + by * z0)] = near[..n]; }
                var who = near.AsSpan(0, n); for (int z = z0 * B; z < Math.Min(nz, z0 * B + B); z++) for (int y = y0 * B; y < Math.Min(ny, y0 * B + B); y++) for (int x = x0 * B; x < Math.Min(nx, x0 * B + B); x++) f[I(x, y, z)] = deep ? -1e3f : Field(from + new V(x, y, z) * cell, who);
            }
        }
        if (nx * ny * nz > 6000) System.Threading.Tasks.Parallel.For(0, bz, Layer); else for (int z0 = 0; z0 < bz; z0++) Layer(z0);
        var at = new List<V>(); var normal = new List<V>(); var owner = new List<uint>(); var ix = new List<int>(); var id = new int[f.Length]; Span<float> c = stackalloc float[8]; for (int z0 = 0; z0 < bz; z0++) for (int y0 = 0; y0 < by; y0++) for (int x0 = 0; x0 < bx; x0++)
        {
            var mine = mineOf[x0 + bx * (y0 + by * z0)]; if (mine == null) continue; for (int z = z0 * B; z < Math.Min(nz - 1, z0 * B + B); z++) for (int y = y0 * B; y < Math.Min(ny - 1, y0 * B + B); y++) for (int x = x0 * B; x < Math.Min(nx - 1, x0 * B + B); x++)
            {
                int o = I(x, y, z), inside = 0; for (int k = 0; k < 8; k++) { c[k] = f[o + (k & 1) + (k >> 1 & 1) * nx + (k >> 2) * nx * ny]; if (c[k] < 0) inside++; } if (inside is 0 or 8) continue;
                V sum = V.Zero; int cuts = 0; for (int k = 0; k < 8; k++) for (int a = 1; a < 8; a <<= 1) { if ((k & a) != 0) continue; float p = c[k], q = c[k | a]; if (p < 0 == q < 0) continue; float t = p / (p - q); sum += new V((k & 1) + (a == 1 ? t : 0), (k >> 1 & 1) + (a == 2 ? t : 0), (k >> 2) + (a == 4 ? t : 0)); cuts++; }
                V u = sum * (1f / cuts); static float L(float a, float b, float t) => a + (b - a) * t; V n = new(L(L(c[1] - c[0], c[3] - c[2], u.Y), L(c[5] - c[4], c[7] - c[6], u.Y), u.Z), L(L(c[2] - c[0], c[3] - c[1], u.X), L(c[6] - c[4], c[7] - c[5], u.X), u.Z), L(L(c[4] - c[0], c[5] - c[1], u.X), L(c[6] - c[2], c[7] - c[3], u.X), u.Y));
                V place = from + (new V(x, y, z) + u) * cell; int who = 0; float least = 1e9f; foreach (int i in mine) { float d = One(bones[i], place); if (d < least) { least = d; who = i; } } at.Add(place); id[o] = at.Count; /* 0: none */ normal.Add(n.Unit); owner.Add((uint)who);
            }
        }
        void Four(int p, int q, int r, int s) { ix.Add(p); ix.Add(q); ix.Add(r); ix.Add(p); ix.Add(r); ix.Add(s); }
        for (int z0 = 0; z0 < bz; z0++) for (int y0 = 0; y0 < by; y0++) for (int x0 = 0; x0 < bx; x0++) if (mineOf[x0 + bx * (y0 + by * z0)] != null) for (int z = Math.Max(1, z0 * B); z < Math.Min(nz - 1, z0 * B + B); z++) for (int y = Math.Max(1, y0 * B); y < Math.Min(ny - 1, y0 * B + B); y++) for (int x = Math.Max(1, x0 * B); x < Math.Min(nx - 1, x0 * B + B); x++)
        {
            int o = I(x, y, z); bool here = f[o] < 0; for (int a = 0; a < 3; a++) { int d = a == 0 ? 1 : a == 1 ? nx : nx * ny, u = a == 0 ? nx : a == 1 ? nx * ny : 1, v = a == 0 ? nx * ny : a == 1 ? 1 : nx; if (here == f[o + d] < 0) continue; int p = id[o - u - v] - 1, q = id[o - v] - 1, r = id[o] - 1, s = id[o - u] - 1; if (p < 0 || q < 0 || r < 0 || s < 0) continue; if (here) Four(p, s, r, q); else Four(p, q, r, s); }
        }
        return new Skin { At = at.ToArray(), Normal = normal.ToArray(), Tint = owner.ToArray(), Index = ix.ToArray() };
    }
}

/// <summary>A solid through a row of rings with the same number of points: hulls, car roofs, wings, pointed towers. Its ends are closed. Edges sharper than 40 degrees stay edges.</summary>
public sealed class Loft : Shape
{
    readonly V[][] rings; readonly V half, middle; /// <summary>Edges whose sides differ more than this (cosine) stay edges; 1: every facet is flat.</summary>
    public float Sharp = 0.76f;
    /// <param name="rings">each ring runs the same way round; seen from its end the first one runs against the clock</param>
    public Loft(params V[][] rings)
    {
        this.rings = rings; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var r in rings) foreach (var q in r) { lo = V.Least(lo, q); hi = V.Most(hi, q); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f;
        var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); Draw(m, 0); if (m.Measure().Volume < 0) foreach (var r in rings) Array.Reverse(r);   // whichever way they were given
    }
    /// <summary>Rings of a rule: k-th ring, share of the way round.</summary>
    public static Loft Of(int rings, int round, Func<float, float, V> rule) { var g = new V[rings][]; for (int j = 0; j < rings; j++) { g[j] = new V[round]; for (int i = 0; i < round; i++) g[j][i] = rule(j / MathF.Max(1, rings - 1f), i / (float)round); } return new Loft(g); }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        int n = rings[0].Length, skip = level == 0 ? 1 : level == 1 ? 2 : 3, turn = level == 0 || n < 12 ? 1 : level == 1 ? 2 : n % 3 == 0 ? 3 : 2; var j = new List<int>(); for (int k = 0; k < rings.Length - 1; k += skip) j.Add(k); j.Add(rings.Length - 1); var i = new List<int>(); for (int k = 0; k < n; k += turn) i.Add(k); int R = j.Count, C = i.Count; V At(int a, int b) => rings[j[a]][i[(b % C + C) % C]];
        var face = new V[R - 1, C]; for (int a = 0; a + 1 < R; a++) for (int b = 0; b < C; b++) { V p = At(a, b), q = At(a, b + 1), r = At(a + 1, b + 1), s = At(a + 1, b); V k = V.Cross(r - p, s - q); face[a, b] = k.Length > 1e-10f ? k.Unit : V.Zero; }
        for (int a = 0; a + 1 < R; a++) for (int b = 0; b < C; b++)
        {
            V f = face[a, b]; if (f.Length < 0.5f) continue; V N(int up, int side) { V sum = f; void And(int x, int y) { if (x < 0 || x >= R - 1) return; V g = face[x, (y + C) % C]; if (V.Dot(g, f) > Sharp) sum += g; } And(a + up, b); And(a, b + side); And(a + up, b + side); return sum.Unit; }
            int p = m.Point(At(a, b), N(-1, -1)), q = m.Point(At(a, b + 1), N(-1, 1)), r = m.Point(At(a + 1, b + 1), N(1, 1)), s = m.Point(At(a + 1, b), N(1, -1)); m.Four(p, s, r, q);
        }
        End(0, true); End(R - 1, false); void End(int a, bool first)
        {
            V mid = V.Zero, way = V.Zero; for (int b = 0; b < C; b++) mid += At(a, b) * (1f / C); for (int b = 0; b < C; b++) way += V.Cross(At(a, b) - mid, At(a, b + 1) - mid); if (way.Length < 1e-9f) return; way = way.Unit * (first ? -1 : 1); int o = m.Point(mid, way), s = m.At.Count; for (int b = 0; b < C; b++) m.Point(At(a, b), way); for (int b = 0; b < C; b++) if (first) m.Three(o, s + b, s + (b + 1) % C); else m.Three(o, s + (b + 1) % C, s + b);
        }
    }
}

/// <summary>An outline cut out of a sheet so thick, with its edges taken off: x and y of the outline, z the thickness. Keys, fins, hearts, a car seen from the side. May have bays, no holes.</summary>
public sealed class Slab : Shape
{
    readonly V[] p; readonly float t, bevel; readonly V half, middle; readonly int[] cut;
    public Slab(IList<(float X, float Y)> outline, float thick, float bevel = 0.004f)
    {
        var l = new List<V>(); foreach (var (x, y) in outline) { var q = new V(x, y, 0); if (l.Count == 0 || (q - l[^1]).Length > 1e-5f) l.Add(q); } if ((l[0] - l[^1]).Length < 1e-5f) l.RemoveAt(l.Count - 1); float area = 0; for (int i = 0; i < l.Count; i++) { V a = l[i], b = l[(i + 1) % l.Count]; area += a.X * b.Y - b.X * a.Y; } if (area < 0) l.Reverse(); p = l.ToArray(); t = thick / 2; this.bevel = MathF.Min(bevel, 0.45f * thick);
        V lo = new(1e9f, 1e9f, -t), hi = new(-1e9f, -1e9f, t); foreach (var q in p) { lo = new(MathF.Min(lo.X, q.X), MathF.Min(lo.Y, q.Y), -t); hi = new(MathF.Max(hi.X, q.X), MathF.Max(hi.Y, q.Y), t); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; cut = Ears(p);
    }
    /// <summary>Triangles of an outline that runs against the clock, by cutting ears.</summary>
    static int[] Ears(V[] p)
    {
        var left = new List<int>(); for (int i = 0; i < p.Length; i++) left.Add(i); var o = new List<int>(); float C(V a, V b, V c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); int guard = 0; while (left.Count > 3 && guard++ < 4000)
        {
            int best = -1; float most = -1; for (int i = 0; i < left.Count; i++)
            {
                V a = p[left[(i + left.Count - 1) % left.Count]], b = p[left[i]], c = p[left[(i + 1) % left.Count]]; float s = C(a, b, c); if (s <= 1e-12f) continue; bool free = true; foreach (int k in left) { V q = p[k]; if (q == a || q == b || q == c) continue; if (C(a, b, q) >= 0 && C(b, c, q) >= 0 && C(c, a, q) >= 0) { free = false; break; } }
                if (!free) continue; float round = s / ((a - b).Length * (a - b).Length + (b - c).Length * (b - c).Length + (c - a).Length * (c - a).Length); if (round > most) { most = round; best = i; }
            }
            if (best < 0) best = 0; o.Add(left[(best + left.Count - 1) % left.Count]); o.Add(left[best]); o.Add(left[(best + 1) % left.Count]); left.RemoveAt(best);
        }
        o.AddRange(left); return o.ToArray();
    }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        int n = p.Length; float b = level == 0 ? bevel : 0; var n2 = new V[n]; var side = new V[n]; for (int i = 0; i < n; i++) { V d = (p[(i + 1) % n] - p[i]).Unit; n2[i] = new(d.Y, -d.X, 0); } for (int i = 0; i < n; i++) { V a = n2[(i + n - 1) % n], c = n2[i], s = a + c; float k = V.Dot(s, s); side[i] = k < 0.4f ? s.Unit : s * (2 / k); }   // the way out at each corner
        for (int z = -1; z <= 1; z += 2) { int o = m.At.Count; for (int i = 0; i < n; i++) m.Point(p[i] - side[i] * b + new V(0, 0, z * t), new(0, 0, z)); for (int i = 0; i < cut.Length; i += 3) if (z > 0) m.Three(o + cut[i], o + cut[i + 2], o + cut[i + 1]); else m.Three(o + cut[i], o + cut[i + 1], o + cut[i + 2]); }
        for (int i = 0; i < n; i++)
        {
            int k = (i + 1) % n; V f = n2[i], a = V.Dot(f, n2[(i + n - 1) % n]) > 0.76f ? (f + n2[(i + n - 1) % n]).Unit : f, c = V.Dot(f, n2[k]) > 0.76f ? (f + n2[k]).Unit : f, back = new(0, 0, -t + b), front = new(0, 0, t - b);
            int q0 = m.Point(p[i] + back, a), q1 = m.Point(p[k] + back, c), q2 = m.Point(p[k] + front, c), q3 = m.Point(p[i] + front, a); m.Four(q0, q3, q2, q1); if (b <= 0) continue;
            int f0 = m.Point(p[i] - side[i] * b + new V(0, 0, t), new(0, 0, 1)), f1 = m.Point(p[k] - side[k] * b + new V(0, 0, t), new(0, 0, 1)), g0 = m.Point(p[i] - side[i] * b - new V(0, 0, t), new(0, 0, -1)), g1 = m.Point(p[k] - side[k] * b - new V(0, 0, t), new(0, 0, -1)); m.Four(q3, f0, f1, q2); m.Four(q1, g1, g0, q0);
        }
    }
}

/// <summary>One small shape many times, each in its place and a little darker or lighter: kernels, spines, straws. They count as one part.</summary>
/// <summary>Painted letters and figures, flat, seen from ahead (z), its middle in the origin. Each sign is one or more strokes on a field 4 wide and 6 high ("0006": from the lower left corner straight up).</summary>
public sealed class Lettering : Shape
{
    static readonly System.Collections.Generic.Dictionary<char, string> strokes = new()
    {
        ['0'] = "1040 4145 3616 0501 0110 4041 4536 1605", ['1'] = "0526 2620 1030", ['2'] = "0516 1636 3645 4544 4400 0040", ['3'] = "0516 1636 3645 4544 4433 3313 3342 4241 4130 3010 1001", ['4'] = "3036 3602 0242", ['5'] = "4606 0603 0333 3342 4241 4130 3000", ['6'] = "4536 3616 1605 0501 0110 1030 3041 4142 4233 3303", ['7'] = "0646 4610", ['8'] = "1030 3041 4142 4233 3313 1302 0201 0110 1304 0405 0516 1636 3645 4544 4433", ['9'] = "4313 1304 0405 0516 1636 3645 4541 4130 3010",
        ['A'] = "0026 2640 1232", ['B'] = "0006 0636 3645 4544 4433 3303 3342 4241 4130 3000", ['C'] = "4536 3616 1605 0501 0110 1030 3041", ['D'] = "0006 0626 2644 4442 4220 2000", ['E'] = "4000 0006 0646 0333", ['F'] = "0006 0646 0333", ['G'] = "4536 3616 1605 0501 0110 1030 3041 4143 4323", ['H'] = "0006 4046 0343", ['I'] = "2026", ['K'] = "0006 4602 1440", ['L'] = "0600 0040", ['M'] = "0006 0623 2346 4640", ['N'] = "0006 0640 4046", ['O'] = "1030 3041 4145 4536 3616 1605 0501 0110", ['P'] = "0006 0636 3645 4544 4433 3303", ['R'] = "0006 0636 3645 4544 4433 3303 2340", ['S'] = "4536 3616 1605 0504 0413 1333 3342 4241 4130 3010 1001", ['T'] = "2026 0646", ['U'] = "0601 0110 1030 3041 4146", ['V'] = "0620 2046", ['X'] = "0046 0640", ['Y'] = "0623 4623 2320", ['Z'] = "0646 4600 0040", ['-'] = "0333"
    };
    readonly System.Collections.Generic.List<(V, V)> l = new(); readonly float w; readonly V half;
    /// <param name="round">the signs stand round a dial of this radius instead of in a row, the last of the words on top</param>
    public Lettering(string text, float high, float thick = 0.13f, float round = 0)
    {
        Wall = 0.0002f; w = high * thick * 0.5f; float k = high / 6; void One(string s, V at) { float x = at.X - (s.Length * 5.6f - 1.6f) * k / 2; foreach (char c in s) { if (strokes.TryGetValue(c, out var q)) foreach (string t in q.Split(' ')) l.Add((new V(x + (t[0] - '0') * k, at.Y + (t[1] - '3') * k, 0), new V(x + (t[2] - '0') * k, at.Y + (t[3] - '3') * k, 0))); x += 5.6f * k; } }
        if (round > 0) { var n = text.Split(' '); for (int i = 0; i < n.Length; i++) { float a = (i + 1) * MathF.Tau / n.Length; One(n[i], new V(round * MathF.Sin(a), round * MathF.Cos(a), 0)); } half = new V(round + high, round + high * 0.6f, 0.0002f); } else { One(text, V.Zero); half = new V((text.Length * 5.6f - 1.6f) * k / 2 + w, high / 2 + w, 0.0002f); }
    }
    public override (V, V) Bounds => (half, V.Zero);
    public override void Draw(Mesh m, int level)
    {
        if (level == 2) return; foreach (var (a, b) in l) { V d = (b - a).Unit * w, s = new V(-d.Y, d.X, 0); V p = a - d * 0.8f, q = b + d * 0.8f; int i = m.Point(p - s, V.Ahead); m.Point(p + s, V.Ahead); m.Point(q + s, V.Ahead); m.Point(q - s, V.Ahead); m.Four(i, i + 1, i + 2, i + 3); }
    }
}
/// <summary>Any shape in more than one colour: place and normal in its own directions, and its own colour, give the colour of every corner.</summary>
public sealed class Painted : Shape
{
    readonly Shape s; readonly Func<V, V, uint, uint> rule;
    public Painted(Shape shape, Func<V, V, uint, uint> colour) { s = shape; rule = colour; Wall = shape.Wall; }
    public override (V, V) Bounds => s.Bounds;
    public override void Draw(Mesh m, int level) { var t = new Mesh(); t.Begin(Pose.Origin, 0, 0, 0, 0); s.Draw(t, level); uint own = m.Tint; int o = m.At.Count; for (int i = 0; i < t.At.Count; i++) { m.Tint = rule(t.At[i], t.Normal[i], own); m.Point(t.At[i], t.Normal[i]); } for (int i = 0; i < t.Index.Count; i += 3) m.Three(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]); m.Tint = own; }
}
public sealed class Many : Shape
{
    readonly Shape s; readonly (Pose At, float Shade)[] all; readonly V half, middle; readonly int far, last;
    /// <param name="far">across the street only every so-manieth</param> <param name="last">the same for the coarsest level; 0: twice the square of far</param>
    public Many(Shape one, IList<(Pose, float)> places, int far = 2, int last = 0)
    {
        this.last = last > 0 ? last : far * far * 2;
        s = one; all = new (Pose, float)[places.Count]; places.CopyTo(all, 0); this.far = far; Wall = one.Wall; var (h, o) = one.Bounds; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var (p, _) in all) { V a = p.Way(new(h.X, 0, 0)), b = p.Way(new(0, h.Y, 0)), c = p.Way(new(0, 0, h.Z)), q = p.Place(o), e = new(MathF.Abs(a.X) + MathF.Abs(b.X) + MathF.Abs(c.X), MathF.Abs(a.Y) + MathF.Abs(b.Y) + MathF.Abs(c.Y), MathF.Abs(a.Z) + MathF.Abs(b.Z) + MathF.Abs(c.Z)); lo = V.Least(lo, q - e); hi = V.Most(hi, q + e); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f;
    }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        var t = new Mesh(); t.Begin(Pose.Origin, 0, 0, 0, 0); s.Draw(t, level); uint own = m.Tint; for (int k = 0; k < all.Length; k += level == 0 ? 1 : level == 1 ? far : last) { var (p, shade) = all[k]; int o = m.At.Count; m.Tint = shade == 1 ? own : Wish.Shade(own, shade); for (int i = 0; i < t.At.Count; i++) m.Point(p.Place(t.At[i]), p.Way(t.Normal[i])); for (int i = 0; i < t.Index.Count; i += 3) m.Three(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]); } m.Tint = own;
    }
}

/// <summary>Any shape made longer, wider or higher by a wish: sizes along the axes of the whole thing.</summary>
public sealed class Stretched : Shape
{
    readonly Shape s; readonly V k; readonly Pose pose; readonly V half, middle;
    /// <param name="pose">how the part stands in the whole thing (only its turning counts)</param>
    public Stretched(Shape s, V k, Pose pose)
    {
        this.s = s; this.k = k; this.pose = pose with { At = V.Zero }; Wall = s.Wall * MathF.Min(k.X, MathF.Min(k.Y, k.Z)); var (h, o) = s.Bounds; middle = Way(o); V a = Way(new(h.X, 0, 0)), b = Way(new(0, h.Y, 0)), c = Way(new(0, 0, h.Z)); half = new(MathF.Abs(a.X) + MathF.Abs(b.X) + MathF.Abs(c.X), MathF.Abs(a.Y) + MathF.Abs(b.Y) + MathF.Abs(c.Y), MathF.Abs(a.Z) + MathF.Abs(b.Z) + MathF.Abs(c.Z));
    }
    V Way(V p) => pose.Own(pose.Way(p) * k); public Shape Inner => s;
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        var t = new Mesh(); t.Begin(Pose.Origin, m.Tint, 0, 0, 0); s.Draw(t, level); V back = new(1 / k.X, 1 / k.Y, 1 / k.Z); uint own = m.Tint; int o = m.At.Count; for (int i = 0; i < t.At.Count; i++) { m.Tint = t.Colour[i]; m.Point(Way(t.At[i]), pose.Own(pose.Way(t.Normal[i]) * back).Unit); m.Print[^1] = t.Print[i]; } m.Tint = own; for (int i = 0; i < t.Index.Count; i += 3) m.Three(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]);
    }
}
