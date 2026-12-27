using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>One closed skin over all of a body. The slices of trunk, neck, head, tail and legs, and by rule the muscles on them, become one field that flows together; furrows are cut in, and a net is laid over it, finer round the face and the feet.
/// Every point of the net knows its two nearest bones. The single pieces keep their own shapes for whoever wants one piece alone (a wound, a weight).</summary>
public sealed class Pelt
{
    /// <summary>A round thing in the field: a piece of a tube between two slices, or a capsule. Group: what runs together without a seam; Bone: the part that moves it.</summary>
    struct Lump
    {
        public V M0, M1, U0, U1, S0, S1, N0, N1; public float A0, A1, B0, B1, W0, W1, Cap, Reach; public V Mid; public int Group, Bone; public Flesh Of; public float From, To; public bool Tube; public uint Tint;
    }
    readonly List<Lump> all = new(); readonly List<float> melt = new(); readonly List<(V A, V B, float Ra, float Rb, float Melt, int After)> cuts = new(); readonly List<(V A, V B, float Ra, float Rb, uint Colour)> paint = new(); readonly List<(V At, float R, float Fine)> near = new();
    readonly Thing thing; public readonly HashSet<int> Covers = new(); readonly HashSet<int> bones = new(); public V K = new(1, 1, 1); readonly Mesh[] made = new Mesh[3]; readonly int[] asked = new int[3]; readonly object gate = new(); int groups; int group = -1; Lump[] lumps; Pelt from; Beast bent; Pose[] now;
    public Pelt(Thing t) { thing = t; } /// <summary>Its coat has another colour now: what was drawn before no longer holds.</summary>
    public void Forget() { lock (gate) { Array.Clear(made); Array.Clear(asked); } }

    // ---- what it is made of
    /// <summary>What follows belongs together. k: over how many metres it runs into what was there before.</summary>
    public static int Lost; /* points that found no bone near them: for the tests, always 0 */
    public void Group(float k) { group = groups++; melt.Add(MathF.Max(k, 1e-5f)); }
    public void Tube(Flesh f, int first, int last, int bone, int fine = 2)
    {
        for (int k = first; k < last; k++) { Ring u = f.Rings[k], v = f.Rings[k + 1]; float way = (v.Middle - u.Middle).Length, dr = MathF.Max(MathF.Abs(u.Wide - v.Wide), 0.5f * MathF.Abs((u.A - u.B).Length - (v.A - v.B).Length)), steep = dr / MathF.Max(way, 1e-5f); int n = fine < 2 ? 1 : steep < 0.7f ? fine : steep < 1.4f ? 2 * fine : 3 * fine; /* where a body closes quickly it needs more slices, or one sees them as rings */ for (int i = 0; i < n; i++)
        {
            float a = k + i / (float)n, b = k + (i + 1) / (float)n; Ring p = f.Of(a), q = f.Of(b); V m0 = V.Mix(p.B, p.A, p.Low), m1 = V.Mix(q.B, q.A, q.Low), u0 = (p.A - p.B).Unit, u1 = (q.A - q.B).Unit, s0 = f.Across(p), s1 = f.Across(q), n0 = V.Cross(u0, s0), n1 = V.Cross(u1, s1), d = m1 - m0; if (V.Dot(n0, d) < 0) n0 = -n0; if (V.Dot(n1, d) < 0) n1 = -n1;
            float Least(float x) => MathF.Max(x, 1e-4f); var l = new Lump { M0 = m0, M1 = m1, U0 = u0, U1 = u1, S0 = s0, S1 = s1, N0 = n0, N1 = n1, A0 = Least((p.A - m0).Length), A1 = Least((q.A - m1).Length), B0 = Least((p.B - m0).Length), B1 = Least((q.B - m1).Length), W0 = Least(p.Wide), W1 = Least(q.Wide), Group = group, Bone = bone, Of = f, From = a, To = b, Tube = true };
            float big = MathF.Max(MathF.Max(l.A0, l.B0), MathF.Max(MathF.Max(l.A1, l.B1), MathF.Max(l.W0, l.W1))); l.Cap = 0.55f * MathF.Min(MathF.Min(l.W0, l.W1), 0.5f * MathF.Min(l.A0 + l.B0, l.A1 + l.B1)); l.Mid = (m0 + m1) * 0.5f; l.Reach = d.Length * 0.5f + big; all.Add(l);
        } }
    }
    public void Capsule(V a, V b, float ra, float rb, int bone, uint tint = 0) { ra = MathF.Max(ra, 1e-4f); rb = MathF.Max(rb, 1e-4f); if (a == b) b = a + new V(0, 1e-4f, 0); all.Add(new Lump { M0 = a, M1 = b, A0 = ra, A1 = rb, Group = group, Bone = bone, Tint = tint, Mid = (a + b) * 0.5f, Reach = (a - b).Length * 0.5f + MathF.Max(ra, rb) }); }
    public void Cut(V a, V b, float ra, float rb, float k) => cuts.Add((a, b, ra, rb, MathF.Max(k, 1e-5f), group)); /* what comes later lies over it: lids over the socket */
    public void Paint(V a, V b, float ra, float rb, uint colour) => paint.Add((a, b, ra, rb, colour));
    /// <summary>A colour that fades out at its rim, under what is painted.</summary>
    public void Tone(V a, V b, float ra, float rb, uint colour) => tones.Add((a, b, ra, rb, colour));
    /// <summary>A line in the second colour of the coat, where the coat has a pattern: the marks of a tabby on brow and cheek.</summary>
    public void Mark(V a, V b, float ra, float rb, V way) => marks.Add((a, b, ra, rb, way.Unit)); /* way: from where it is laid on */
    readonly List<(V A, V B, float Ra, float Rb, V Way)> marks = new(); readonly List<(V A, V B, float Ra, float Rb, uint Colour)> tones = new();
    /// <summary>How far a place lies outside what has been built so far (under 0: inside): to lay something on it.</summary>
    public float Deep(V at) { lumps = all.ToArray(); Array.Sort(lumps, static (a, b) => a.Group.CompareTo(b.Group)); var i = new int[lumps.Length]; for (int k = 0; k < i.Length; k++) i[k] = k; var c = new int[cuts.Count]; for (int k = 0; k < c.Length; k++) c[k] = k; return Field(at, i, i.Length, c, c.Length); }
    /// <summary>Round this place the net is so many times finer.</summary>
    public void Near(V at, float r, float fine) => near.Add((at, r, fine));

    // ---- the field
    static float Round(V p, V a, V b, float ra, float rb) { V ab = b - a; float l = V.Dot(ab, ab), t = l < 1e-14f ? 0 : Math.Clamp(V.Dot(p - a, ab) / l, 0, 1); return (p - a - ab * t).Length - (ra + (rb - ra) * t); }
    static float One(in Lump l, V p, out float t, out float x, out float y)
    {
        if (!l.Tube) { V ab = l.M1 - l.M0; float ll = V.Dot(ab, ab); t = Math.Clamp(V.Dot(p - l.M0, ab) / ll, 0, 1); x = y = 0; return (p - l.M0 - ab * t).Length - (l.A0 + (l.A1 - l.A0) * t); }
        V o = p - l.Mid; float out2 = V.Dot(o, o); if (out2 > l.Reach * l.Reach) { t = 0.5f; x = y = 0; return MathF.Sqrt(out2) - 0.7f * l.Reach; }   // behind a sharp bend the planes of its two ends cross, and there the reckoning below would call far places inside
        float d0 = V.Dot(p - l.M0, l.N0), d1 = V.Dot(l.M1 - p, l.N1), sum = d0 + d1; t = sum > 1e-6f ? d0 / sum : 0.5f; float z = 0; if (t < 0) { z = -d0; t = 0; } else if (t > 1) { z = -d1; t = 1; }
        V m = l.M0 + (l.M1 - l.M0) * t, u = l.U0 + (l.U1 - l.U0) * t, s = l.S0 + (l.S1 - l.S0) * t, v = p - m; y = V.Dot(v, u); x = V.Dot(v, s); float ry = y > 0 ? l.A0 + (l.A1 - l.A0) * t : l.B0 + (l.B1 - l.B0) * t, rx = l.W0 + (l.W1 - l.W0) * t, a = x / rx, b = y / ry, c = z / l.Cap, q = MathF.Sqrt(a * a + b * b + c * c); x = a; y = b; if (q < 1e-4f) return -MathF.Min(rx, ry);
        a /= rx; b /= ry; c /= l.Cap; return q * (q - 1) / MathF.Max(MathF.Sqrt(a * a + b * b + c * c), 1e-9f);
    }
    float Field(V p, int[] some, int count, int[] cut, int cutCount)
    {
        float d = 1e9f; int i = 0, j = 0; void Dig(int before, ref float d) { for (; j < cutCount && cuts[cut[j]].After < before; j++) { var (a, b, ra, rb, k, _) = cuts[cut[j]]; if (d > 1e8f) continue; float e = -Round(p, a, b, ra, rb), h = MathF.Max(k - MathF.Abs(d - e), 0) / k; d = MathF.Max(d, e) + h * h * k * 0.25f; } } while (i < count) { int g = lumps[some[i]].Group; if (cutCount > 0) Dig(g, ref d); float e = 1e9f; float reach = d + melt[g]; for (; i < count; i++) { ref readonly var l = ref lumps[some[i]]; if (l.Group != g) break; float lim = MathF.Min(e, reach); lim = (lim > 0 ? lim : 0) + l.Reach; V o = p - l.Mid; if (V.Dot(o, o) > lim * lim) continue; /* too far to change anything */ e = MathF.Min(e, One(l, p, out _, out _, out _)); } if (e > 1e8f) continue; if (d > 1e8f) d = e; else { float k = melt[g], h = MathF.Max(k - MathF.Abs(d - e), 0) / k; d = MathF.Min(d, e) - h * h * k * 0.25f; } }
        if (cutCount > 0) Dig(int.MaxValue, ref d); return d;
    }
    /// <summary>Which of all can matter within r of a place.</summary>
    int Some(V at, float r, int[] from, int count, int[] to) { int n = 0; for (int i = 0; i < count; i++) { ref readonly var l = ref lumps[from[i]]; float far = r + l.Reach + melt[l.Group]; V v = at - l.Mid; if (V.Dot(v, v) < far * far) to[n++] = from[i]; } return n; }
    int SomeCuts(V at, float r, int[] from, int count, int[] to) { int n = 0; for (int i = 0; i < count; i++) { var (a, b, ra, rb, k, _) = cuts[from[i]]; if (Round(at, a, b, ra, rb) < r + k) to[n++] = from[i]; } return n; }
    /// <summary>The net is even in its own numbers; here they become a place. Round the face its fields are small.</summary>
    V Warp(V q) { foreach (var (c, r, a) in near) { V d = q - c; float l = d.Length; if (l < r) q = c + d * (1 / a + (1 - 1 / a) * (l / r)); } return q; }

    // ---- the net
    sealed class Net { public int Nx, Ny, Nz; public V Lo; public float H; public float[] F; public int Cells; }
    Net Sample(float h)
    {
        V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var l in lumps) { V e = new(l.Reach, l.Reach, l.Reach); lo = V.Least(lo, l.Mid - e); hi = V.Most(hi, l.Mid + e); } foreach (var (c, r, _) in near) { V e = new(r, r, r); lo = V.Least(lo, c - e); hi = V.Most(hi, c + e); } lo -= new V(1.7f * h, 1.7f * h, 1.7f * h); hi += new V(1.7f * h, 1.7f * h, 1.7f * h);
        const int B = 4, Big = 16; int N(float d) => ((int)(d / h) / Big + 1) * Big + 1; var g = new Net { Lo = lo, H = h, Nx = N(hi.X - lo.X), Ny = N(hi.Y - lo.Y), Nz = N(hi.Z - lo.Z) }; g.F = new float[g.Nx * g.Ny * g.Nz]; Array.Fill(g.F, float.NaN);
        int[] every = new int[lumps.Length], some = new int[lumps.Length], few = new int[lumps.Length], cAll = new int[cuts.Count], cSome = new int[cuts.Count], cFew = new int[cuts.Count]; for (int i = 0; i < every.Length; i++) every[i] = i; for (int i = 0; i < cAll.Length; i++) cAll[i] = i;
        (V Mid, float R) Ball(int x, int y, int z, int n) { V q = lo + new V(x + 0.5f * n, y + 0.5f * n, z + 0.5f * n) * h, m = Warp(q); float r = 0; for (int k = 0; k < 8; k++) { V v = Warp(lo + new V(x + (k & 1) * n, y + (k >> 1 & 1) * n, z + (k >> 2) * n) * h) - m; r = MathF.Max(r, v.Length); } return (m, 1.12f * r); }
        void Fill(int x, int y, int z, int n, float v) { for (int k = z; k <= z + n; k++) for (int j = y; j <= y + n; j++) { int o = (k * g.Ny + j) * g.Nx + x; for (int i = 0; i <= n; i++) if (float.IsNaN(g.F[o + i])) g.F[o + i] = v; } }
        for (int z = 0; z + Big < g.Nz + 0; z += Big) for (int y = 0; y + Big < g.Ny; y += Big) for (int x = 0; x + Big < g.Nx; x += Big)
        {
            Quit.Check(); var (m, r) = Ball(x, y, z, Big); int n = Some(m, r, every, every.Length, some), c = SomeCuts(m, r, cAll, cAll.Length, cSome); if (n == 0) { Fill(x, y, z, Big, 1); continue; }
            for (int zz = z; zz < z + Big; zz += B) for (int yy = y; yy < y + Big; yy += B) for (int xx = x; xx < x + Big; xx += B)
            {
                var (mm, rr) = Ball(xx, yy, zz, B); int nn = Some(mm, rr, some, n, few), cc = SomeCuts(mm, rr, cSome, c, cFew); if (nn == 0) { Fill(xx, yy, zz, B, 1); continue; } float mid = Field(mm, few, nn, cFew, cc); if (MathF.Abs(mid) > 2.2f * rr) { Fill(xx, yy, zz, B, mid); continue; }
                for (int k = zz; k <= zz + B; k++) for (int j = yy; j <= yy + B; j++) for (int i = xx; i <= xx + B; i++) { int o = (k * g.Ny + j) * g.Nx + i; if (float.IsNaN(g.F[o])) g.F[o] = Field(Warp(lo + new V(i, j, k) * h), few, nn, cFew, cc); }
            }
        }
        for (int i = 0; i < g.F.Length; i++) if (float.IsNaN(g.F[i])) g.F[i] = 1; for (int k = 0; k + 1 < g.Nz; k++) for (int j = 0; j + 1 < g.Ny; j++) { int o = (k * g.Ny + j) * g.Nx; for (int i = 0; i + 1 < g.Nx; i++) { int s = Inside(g, o + i); if (s != 0 && s != 255) g.Cells++; } } return g;
    }
    static int Inside(Net g, int o) { int s = 0, y = g.Nx, z = g.Nx * g.Ny; if (g.F[o] < 0) s |= 1; if (g.F[o + 1] < 0) s |= 2; if (g.F[o + y] < 0) s |= 4; if (g.F[o + y + 1] < 0) s |= 8; if (g.F[o + z] < 0) s |= 16; if (g.F[o + z + 1] < 0) s |= 32; if (g.F[o + z + y] < 0) s |= 64; if (g.F[o + z + y + 1] < 0) s |= 128; return s; }
    Mesh Grow(int target)
    {
        lumps = all.ToArray(); Array.Sort(lumps, static (a, b) => a.Group.CompareTo(b.Group)); V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var l in lumps) { lo = V.Least(lo, l.Mid - new V(l.Reach, l.Reach, l.Reach)); hi = V.Most(hi, l.Mid + new V(l.Reach, l.Reach, l.Reach)); }
        float h = (hi - lo).Length / 48; var g = Sample(h); for (int k = 0; k < 3; k++) { float miss = 2f * g.Cells / target; if (miss < 1.03f && miss > 0.82f) break; h *= MathF.Sqrt(miss * 1.09f); g = Sample(h); }
        var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); var id = new int[g.F.Length]; int sx = 1, sy = g.Nx, sz = g.Nx * g.Ny; int[] every = new int[lumps.Length], some = new int[lumps.Length], cAll = new int[cuts.Count], cSome = new int[cuts.Count]; for (int i = 0; i < every.Length; i++) every[i] = i; for (int i = 0; i < cAll.Length; i++) cAll[i] = i;
        var blocks = new Dictionary<int, (int[], int[])>(); const int Side = 12; (int[], int[]) Here(int i, int j, int k)
        {   // what lies near a block of the net, sought once for all its points
            Quit.Check();
            int x = i / Side, y = j / Side, z = k / Side, id2 = (z * 1024 + y) * 1024 + x; if (blocks.TryGetValue(id2, out var l)) return l; V q = g.Lo + new V(x + 0.5f, y + 0.5f, z + 0.5f) * (Side * g.H), m0 = Warp(q); float r = 0; for (int n = 0; n < 8; n++) r = MathF.Max(r, (Warp(g.Lo + new V(x + (n & 1), y + (n >> 1 & 1), z + (n >> 2)) * (Side * g.H)) - m0).Length); r = 1.15f * r + 5 * g.H; int a = Some(m0, r, every, every.Length, some), b = SomeCuts(m0, r, cAll, cAll.Length, cSome); return blocks[id2] = (some[..a], cSome[..b]);
        }
        for (int k = 0; k + 1 < g.Nz; k++) for (int j = 0; j + 1 < g.Ny; j++) for (int i = 0; i + 1 < g.Nx; i++)
        {
            int o = k * sz + j * sy + i, s = Inside(g, o); if (s == 0 || s == 255) continue; V sum = V.Zero; int n = 0; void Edge(int a, int b, V at, V way) { float fa = g.F[o + a], fb = g.F[o + b]; if (fa < 0 == fb < 0) return; sum += at + way * (fa / (fa - fb)); n++; }
            for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { Edge(a * sy + b * sz, a * sy + b * sz + sx, new(0, a, b), V.Right); Edge(a * sx + b * sz, a * sx + b * sz + sy, new(a, 0, b), V.Up); Edge(a * sx + b * sy, a * sx + b * sy + sz, new(a, b, 0), V.Ahead); }
            V q = g.Lo + (new V(i, j, k) + sum * (1f / n)) * g.H, p = Warp(q); float e = 0.3f * (Warp(q + new V(0.7f * g.H, 0, 0)) - Warp(q - new V(0.7f * g.H, 0, 0))).Length, r = 6 * e; var (hereL, hereC) = Here(i, j, k); int c = Some(p, r, hereL, hereL.Length, some), cc = SomeCuts(p, r, hereC, hereC.Length, cSome);
            V Slope(V at, float w) { float a = Field(at + new V(w, -w, -w), some, c, cSome, cc), b = Field(at + new V(-w, -w, w), some, c, cSome, cc), d = Field(at + new V(-w, w, -w), some, c, cSome, cc), f = Field(at + new V(w, w, w), some, c, cSome, cc); return new V(a - b - d + f, -a - b + d + f, -a + b - d + f) * (0.25f / w); }
            float G(int d, int u, int v) => g.F[o + d] - g.F[o] + g.F[o + d + u] - g.F[o + u] + g.F[o + d + v] - g.F[o + v] + g.F[o + d + u + v] - g.F[o + u + v]; V n0 = new V(G(sx, sy, sz), G(sy, sx, sz), G(sz, sx, sy)).Unit; /* which way it slopes the net knows already */ p -= n0 * Math.Clamp(Field(p, some, c, cSome, cc), -1.6f * e, 1.6f * e); V nn = Slope(p, 0.6f * e).Unit; id[o] = Point(m, p, nn, some, c);
        }
        float Looks(int a, int b, int c) { V f = V.Cross(m.At[c] - m.At[a], m.At[b] - m.At[a]); float l = f.Length; if (l < 1e-12f) return 0; return V.Dot(f, m.Normal[a] + m.Normal[b] + m.Normal[c]) / (3 * l); }   // how well a face agrees with the way its corners look
        for (int k = 1; k + 1 < g.Nz; k++) for (int j = 1; j + 1 < g.Ny; j++) for (int i = 1; i + 1 < g.Nx; i++)
        {
            int o = k * sz + j * sy + i; bool a = g.F[o] < 0; void Face(int to, int u, int v) { if (a == g.F[o + to] < 0) return; int p = id[o - u - v], q = id[o - v], r = id[o], s = id[o - u]; if (!a) (q, s) = (s, q); float x = MathF.Min(Looks(p, r, q), Looks(p, s, r)), y = MathF.Min(Looks(p, s, q), Looks(q, s, r)); if (MathF.Min(x, y) > 0.8f ? (m.At[p] - m.At[r]).Length < (m.At[q] - m.At[s]).Length : x > y) { m.Three(p, r, q); m.Three(p, s, r); } else { m.Three(p, s, q); m.Three(q, s, r); } }
            Face(sx, sy, sz); Face(sy, sz, sx); Face(sz, sx, sy);
        }
        if (thing != null) for (int turn = 0; turn < 2; turn++) for (int i = 0; i < m.Index.Count; i += 3) for (int k = 0; k < 3; k++)
        {   // where two coats meet: the packed second colour must be the same at all corners of a face, or the picture mixes it into every colour there is
            int a = m.Index[i + k], b = m.Index[i + (k + 1) % 3]; var (u, v) = m.Print[a]; var (u1, v1) = m.Print[b]; if (v == v1 || u < 0 && u1 < 0) continue; if (u < u1 && u < 0.5f) m.Print[a] = (0, v1); else if (u1 < 0.5f) m.Print[b] = (0, v);
        }
        for (int turn = 0; turn < 3; turn++)
        {   // where a fold is finer than the net a point may have been pulled past its neighbour: such points go to the middle between their neighbours
            var bad = new HashSet<int>(); for (int i = 0; i < m.Index.Count; i += 3) if (Looks(m.Index[i], m.Index[i + 1], m.Index[i + 2]) < 0.08f) for (int k = 0; k < 3; k++) bad.Add(m.Index[i + k]); if (bad.Count == 0) break;
            var sum = new Dictionary<int, (V At, V Way, int N)>(); for (int i = 0; i < m.Index.Count; i += 3) for (int k = 0; k < 3; k++) { int a = m.Index[i + k]; if (!bad.Contains(a)) continue; var (v, w, n) = sum.GetValueOrDefault(a); foreach (int o in new[] { m.Index[i + (k + 1) % 3], m.Index[i + (k + 2) % 3] }) { v += m.At[o]; w += m.Normal[o]; n++; } sum[a] = (v, w, n); }
            foreach (var (a, (v, w, n)) in sum) { m.At[a] = V.Mix(m.At[a], v * (1f / n), 0.7f); if (w.Length > 1e-6f) m.Normal[a] = (m.Normal[a] + w.Unit).Unit; }
        }
        {   // what still disagrees is lit as it stands
            var bad = new Dictionary<int, V>(); for (int i = 0; i < m.Index.Count; i += 3) if (Looks(m.Index[i], m.Index[i + 1], m.Index[i + 2]) < 0.15f) for (int k = 0; k < 3; k++) bad[m.Index[i + k]] = V.Zero;
            if (bad.Count > 0) { for (int i = 0; i < m.Index.Count; i += 3) { int a = m.Index[i], b = m.Index[i + 1], c = m.Index[i + 2]; if (!bad.ContainsKey(a) && !bad.ContainsKey(b) && !bad.ContainsKey(c)) continue; V f = V.Cross(m.At[c] - m.At[a], m.At[b] - m.At[a]); f = f.Unit; foreach (int o in new[] { a, b, c }) if (bad.TryGetValue(o, out V sum)) bad[o] = sum + f; } foreach (var (a, f) in bad) if (f.Length > 1e-6f) m.Normal[a] = f.Unit; }
        }
        return m;
    }
    int Point(Mesh m, V p, V n, int[] some, int count)
    {
        float best = 1e9f, tubeBest = 1e9f; uint tint = 0; int bone = -1, tube = -1; float tt = 0, tx = 0, ty = 0; for (int i = 0; i < count; i++) { ref readonly var l = ref lumps[some[i]]; { float lim = MathF.Max(best, tubeBest); lim = (lim > 0 ? lim : 0) + l.Reach; V o = p - l.Mid; if (V.Dot(o, o) > lim * lim) continue; } float d = One(l, p, out float t, out float x, out float y); if (d < best) { best = d; bone = l.Bone; tint = l.Tint; } if (l.Tube && d < tubeBest) { tubeBest = d; tube = some[i]; tt = t; tx = x; ty = y; } }
        if (bone < 0) { Lost++; float least = 1e9f; foreach (var l in lumps) { float d = (p - l.Mid).Length - l.Reach; if (!(d >= least)) { least = d; bone = l.Bone; tint = l.Tint; } } } int id = m.Point(p, n); if (thing == null) m.Colour[id] = tint; else m.Of[id] = bone; if (thing != null) m.Part[id] = (byte)Math.Min(255, bone); if (thing != null && tube >= 0 && lumps[tube].Of is { Coat: Coat c } f)
        {
            float s = lumps[tube].From + (lumps[tube].To - lumps[tube].From) * tt, along = f.Along(s), a = MathF.Atan2(tx, ty); var (one, two, mark) = c.Look(p, n, f.End0 + (f.End1 - f.End0) * along / MathF.Max(1e-6f, f.Length), along, a); m.Colour[id] = one; if (c.Pattern is not (Pattern.Plain or Pattern.Shades)) m.Print[id] = Coat.Packed(two, mark);
        }
        else if (thing != null) m.Colour[id] = thing.Parts[bone].Colour; if (m.Print[id].U >= 0) foreach (var (a, b, ra, rb, way) in marks) { V ab = b - a; float t = Math.Clamp(V.Dot(p - a, ab) / MathF.Max(V.Dot(ab, ab), 1e-12f), 0, 1), r = ra + (rb - ra) * t; V v = p - a - ab * t; if (V.Dot(v, v) > 64 * r * r || V.Dot(n, way) < 0) continue; v -= way * V.Dot(v, way); /* how deep it lies does not count */ float w = 0.5f - 0.5f * (v.Length - r) / r; if (w > m.Print[id].U) m.Print[id] = (MathF.Min(w, 1), m.Print[id].V); } foreach (var (a, b, ra, rb, colour) in tones) { float w = Math.Clamp(-Round(p, a, b, ra, rb) / (0.45f * ra), 0, 1); if (w > 0) { m.Colour[id] = Coat.Blend(m.Colour[id], colour, w); if (m.Print[id].U >= 0) m.Print[id] = (m.Print[id].U * (1 - w), m.Print[id].V); } } foreach (var (a, b, ra, rb, colour) in paint) if (Round(p, a, b, ra, rb) < 0) { m.Colour[id] = colour; if (m.Print[id].U >= 0) m.Print[id] = (0, m.Print[id].V); /* its second colour stays: between two points only the mark may change */ } return id;
    }

    /// <summary>A mass of locks, melted into each other where they lie close: a mane, the tail of a horse. One stiff part.</summary>
    public sealed class Locks : Shape
    {
        readonly Pelt own = new(null); readonly Mesh[] made = new Mesh[3]; readonly int[] most; V half, middle; V lo = new(1e9f, 1e9f, 1e9f), hi = new(-1e9f, -1e9f, -1e9f); public int Count { get; private set; }
        /// <param name="most">triangles near, in the middle, far</param>
        public Locks(params int[] most) => this.most = most;
        public void Add(V[] line, float r0, float r1, uint tint, float melt) { own.Group(melt); Count++; for (int i = 0; i + 1 < line.Length; i++) { float a = i / (line.Length - 1f), b = (i + 1) / (line.Length - 1f), ra = r0 + (r1 - r0) * a * a, rb = r0 + (r1 - r0) * b * b; own.Capsule(line[i], line[i + 1], ra, rb, 0, tint); V e = new(ra, ra, ra); lo = V.Least(lo, V.Least(line[i], line[i + 1]) - e); hi = V.Most(hi, V.Most(line[i], line[i + 1]) + e); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
        readonly List<(V[] Line, V Over, float Wide, uint Root, uint Tip)> tufts = new();
        /// <summary>A single lock that lies on the mass: flat, broadest at a third, pointed, darker where it grows. Over: the way its broad side looks.</summary>
        public void Tuft(V[] line, V over, float wide, uint root, uint tip) { tufts.Add((line, over, wide, root, tip)); foreach (var p in line) { lo = V.Least(lo, p - new V(wide, wide, wide)); hi = V.Most(hi, p + new V(wide, wide, wide)); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
        void Lay(Mesh m, int level)
        {
            if (level > 1) return; int steps = level == 0 ? 5 : 3; for (int k = 0; k < tufts.Count; k += level + 1)
            {
                var (l, over, wide, root, tip) = tufts[k]; if (level == 1) wide *= 1.5f; V At(float t) { float s = t * (l.Length - 1); int j = Math.Min((int)s, l.Length - 2); float g = s - j; V a = l[Math.Max(0, j - 1)], b = l[j], c = l[j + 1], e = l[Math.Min(l.Length - 1, j + 2)]; return (b * 2 + (c - a) * g + (a * 2 - b * 5 + c * 4 - e) * (g * g) + (b * 3 - a - c * 3 + e) * (g * g * g)) * 0.5f; }
                int o = m.At.Count; uint was = m.Tint; for (int i = 0; i < steps; i++)
                {
                    float t = i / (float)steps, w = wide * (0.55f + 1.35f * t) * MathF.Sqrt(1 - t) * (t > 0.7f ? 0.9f : 1), thick = 0.42f * w; V p = At(t), d = (At(MathF.Min(1, t + 0.05f)) - At(MathF.Max(0, t - 0.05f))).Unit, u = (over - d * V.Dot(over, d)).Unit, s = V.Cross(d, u); m.Tint = Coat.Blend(root, tip, t);
                    m.Point(p + s * w, (s * 0.95f + u * 0.3f).Unit); m.Point(p + u * thick, u); m.Point(p - s * w, (u * 0.3f - s * 0.95f).Unit); m.Point(p - u * (0.5f * thick), -u);
                }
                m.Tint = tip; m.Three(o, o + 2, o + 1); m.Three(o, o + 3, o + 2); int end = m.Point(At(1), (over * 0.5f + (At(1) - At(0.9f)).Unit).Unit); for (int i = 0; i < steps; i++) for (int j = 0; j < 4; j++) { int a = o + i * 4 + j, b = o + i * 4 + (j + 1) % 4; if (i + 1 == steps) { m.Three(a, b, end); continue; } m.Three(a, b, b + 4); m.Three(a, b + 4, a + 4); } m.Tint = was;
            }
        }
        /// <summary>The field itself, for whoever builds more than locks: a face, a sleeve, a shoe. Then it needs Fit at the end.</summary>
        public Pelt Skin => own;
        /// <summary>How much room it takes, but nothing outside this box.</summary>
        public Locks Fit(V least, V largest) { foreach (var l in own.all) { V e = new(l.Reach, l.Reach, l.Reach); if (!l.Tube) { float r = MathF.Max(l.A0, l.A1); e = new(r, r, r); lo = V.Least(lo, V.Least(l.M0, l.M1) - e); hi = V.Most(hi, V.Most(l.M0, l.M1) + e); } else { lo = V.Least(lo, l.Mid - e); hi = V.Most(hi, l.Mid + e); } } lo = V.Most(lo, least); hi = V.Least(hi, largest); half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; return this; }
        public override (V, V) Bounds => (half, middle);
        public override void Draw(Mesh m, int level) { Mesh q; lock (own) q = made[level] ??= own.Grow(most[level]); uint was = m.Tint; int o = m.At.Count; for (int i = 0; i < q.At.Count; i++) { m.Tint = q.Colour[i] == 0 ? was : q.Colour[i]; m.Point(q.At[i], q.Normal[i]); } m.Tint = was; for (int i = 0; i < q.Index.Count; i += 3) m.Three(o + q.Index[i], o + q.Index[i + 1], o + q.Index[i + 2]); Lay(m, level); }
    }

    // ---- for the picture
    /// <summary>Is every piece still there that the skin was laid over, and as it was? A wish may have taken a leg or bent a neck.</summary>
    public bool Fits(Thing t) { foreach (int i in Covers) { if (i >= t.Parts.Count) return false; var s = t.Parts[i].Shape; if (from == null && s is not (Flesh.Cut or Turned) && !(s is Stretched { Inner: Flesh.Cut or Turned })) return false; } return true; }
    /// <summary>Lays the skin into a mesh, in at most so many triangles.</summary>
    public void Draw(Mesh m, Thing t, int level, int most)
    {
        Mesh q; var own = from ?? this; lock (own.gate) { q = own.made[level]; if (q == null || own.asked[level] > most + 40 || own.asked[level] < 0.8f * most) { q = own.made[level] = own.Grow(most); own.asked[level] = most; } }
        V k = own.K, back = new(1 / k.X, 1 / k.Y, 1 / k.Z); int o = m.At.Count; var at = new V[q.At.Count]; var way = new V[at.Length]; for (int i = 0; i < at.Length; i++) { at[i] = q.At[i] * k; way[i] = (q.Normal[i] * back).Unit; }
        if (bent != null) { var a = new Mesh { Pelted = true }; a.Begin(Pose.Origin, 0, 0, 0, 0); for (int i = 0; i < at.Length; i++) { a.Point(at[i], way[i]); a.Of[i] = q.Of[i]; } Beast.Bend(a, bent.Bind(a), now, at, way); }
        for (int i = 0; i < at.Length; i++) { var p = t.Parts[q.Of[i]]; bool coat = p.Shape is Flesh.Cut { Of.Coat: not null } or Stretched { Inner: Flesh.Cut { Of.Coat: not null } } || from != null; m.Begin(Pose.Origin, coat ? q.Colour[i] : p.Colour, p.Stuff.Look, 0, q.Of[i]); m.Point(at[i], way[i]); if (coat) m.Print[^1] = q.Print[i]; }
        foreach (int i in q.Index) m.Index.Add(o + i); m.Pelted = true;
    }
    /// <summary>The same skin as its bones stand now.</summary>
    public Pelt Held(Beast b, Pose[] now) { var p = new Pelt(thing) { from = this, bent = b, now = now }; p.Covers.UnionWith(Covers); return p; }
    [ThreadStatic] static int[] one;
    /// <summary>A place on the skin at rest and the bone nearest to it: which other bone moves it too, and how much.</summary>
    public (int, float) Weigh(V at, int bone)
    {
        if (from != null) return from.Weigh(at, bone); at = new V(at.X / K.X, at.Y / K.Y, at.Z / K.Z); var l = lumps ?? throw new InvalidOperationException("no skin yet"); float mine = 1e9f, other = 1e9f, wide = 0; int who = bone; var parts = thing.Parts; for (int i = 0; i < l.Length; i++)
        {
            ref readonly var q = ref l[i]; if (!bones.Contains(q.Bone)) continue; bool own = q.Bone == bone; if (!own && parts[q.Bone].Parent != bone && parts[bone].Parent != q.Bone) continue; float d = One(q, at, out _, out _, out _); if (own) { if (d < mine) { mine = d; wide = q.Tube ? MathF.Min(q.W0, q.W1) : MathF.Min(q.A0, q.A1); } } else if (d < other) { other = d; who = q.Bone; }
        }
        if (who == bone) return (bone, 0); float w = MathF.Max(0.75f * wide, 1e-4f), x = Math.Clamp(1 - (other - mine) / w, 0, 1); return (who, 0.5f * x * x * (3 - 2 * x));
    }
    /// <summary>Takes the pieces of one stuff into the skin. Returns false if there is nothing to lay it over.</summary>
    public bool Take(Beast b, string stuff, float soft)
    {
        var by = new Dictionary<Flesh, List<(Flesh.Cut, int)>>(); var order = new List<Flesh>(); var balls = new List<int>(); for (int i = 0; i < thing.Parts.Count; i++)
        {
            var p = thing.Parts[i]; if (p.Stuff.Name != stuff || (b.Roles[i] & (Role.Hears | Role.CutsAir | Role.CutsWater)) != 0 /* ears, wings and fins are thinner than the net is fine */ || b.Roles[i] == Role.Bites || b.Own.Contains(i)) continue; if (p.Shape is Flesh.Cut c) { if (p.Name is "lock" or "claw" or "lips" or "feather" or "tail feather" or "eye spot") continue; if (!by.TryGetValue(c.Of, out var l)) { by[c.Of] = l = new(); order.Add(c.Of); } l.Add((c, i)); } else if (p.Shape is Turned && p.Pose.At != V.Zero) balls.Add(i);
        }
        foreach (var f in order) { float r = 1e9f; foreach (var (c, _) in by[f]) for (int k = c.From; k <= c.To; k++) if (k > 0 && k < f.Rings.Length - 1 || f.Rings.Length < 3) r = MathF.Min(r, MathF.Min(f.Rings[k].Wide, 0.5f * (f.Rings[k].A - f.Rings[k].B).Length)); Group(soft * r); foreach (var (c, i) in by[f]) { Tube(f, c.From, c.To, i, order.Count > 14 && f.Rings.Length < 6 ? 1 : 2); Covers.Add(i); bones.Add(i); } }
        foreach (int i in balls) { var p = thing.Parts[i]; Group(0.7f * p.Half.X); Capsule(p.Pose.At, p.Pose.At, p.Half.X, p.Half.X, i); Covers.Add(i); if (p.Colour != b.Coat.Back) Paint(p.Pose.At, p.Pose.At, 1.12f * p.Half.X, 1.12f * p.Half.X, p.Colour); } return Covers.Count > 0;
    }
}
