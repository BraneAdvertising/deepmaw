using System;
using System.Collections.Generic;

namespace Making;

/// <summary>
/// A whole thing as one row of numbers, four and four together (one point of a float picture). A drawing program that is given only the place of this row and the number of a bundle of
/// triangles can draw it: so hundreds of different things go out in one draw call, and every spot of a surface can ask what it belongs to, how that part is built and what it touches.
/// Order (places counted in points from the beginning of the row):
///   0        low corner x y z, longest side        1  where the parts begin, where the meets begin, age, a number of its own        2  where the bundles begin, height, how large it is over all, 1 if its stuff was asked for by name + 2 for every tenth of rust
///   bundles  where its corners begin, triangles, where its points begin, level
///   parts    8 each: 0-2 the way into its own box (three rows of a matrix) | half sizes, form (1 box, 2 round) | stuff, mark, piece, jobs | middle of its piece, how light the piece is | first meet, how many, glow, when it comes when the thing builds itself (0 to 1) | -
///   meets    4 each: place, seam + 8 if round + 16 on the child's side | out, depth of the child | first direction, half of it | half of the second, size of bead or head, stuff of the other, -
///   points   2 each: x, y, z in 65536 steps, above them the part's number (x: low 8 bits, y: high), normal as an octahedron 12 + 12 | colour, grain u, v, place on a print 12 + 12 (0: none)
///   corners  four numbers of points in each
/// All packed whole numbers stay below 2^24, which a float holds exactly.
/// </summary>
public sealed class Packed
{
    public const int Bundle = 96, PartSize = 8, MeetSize = 4;
    public float[] Row; public int Length => Row.Length / 4;
    /// <summary>For each level the first bundle and how many: what one cannot see through, and behind it what one can.</summary>
    public readonly (int First, int Solid, int Clear)[] Levels = new (int, int, int)[3]; public readonly int[] Triangles = new int[3]; public V Low, High; public float Long;

    /// <summary>Only what the drawing program asks of a thing, without a mesh: for meshes of another make (MakeView).</summary>
    public static Packed Bare(Thing t, float age) => Of(t, age, 0, -1);
    /// <summary>levels: which are drawn, for a first quick look only the last.</summary>
    public static Packed Of(Thing t, float age, int from = 0, int to = 2)
    {
        var o = new Packed { Low = t.Low, High = t.High }; int n = t.Parts.Count; var meshes = new Mesh[3]; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; if (to < from) { lo = t.Low; hi = t.High; } else if (to > from) System.Threading.Tasks.Parallel.For(from, to + 1, l => meshes[l] = t.Draw(l)); else meshes[from] = t.Draw(from); for (int l = from; l <= to; l++) { foreach (var q in meshes[l].At) { lo = V.Least(lo, q); hi = V.Most(hi, q); } } V size = hi - lo; float s = MathF.Max(1e-4f, MathF.Max(size.X, MathF.Max(size.Y, size.Z))); o.Long = s;
        var order = new List<(int Level, bool Clear, List<int> Index)>(); for (int l = from; l <= to; l++) { var m = meshes[l]; List<int> a = new(), b = new(); for (int i = 0; i < m.Index.Count; i += 3) { var x = t.Parts[Part(m, m.Index[i])].Clear ? b : a; x.Add(m.Index[i]); x.Add(m.Index[i + 1]); x.Add(m.Index[i + 2]); } o.Triangles[l] = m.Triangles; order.Add((l, false, a)); order.Add((l, true, b)); }
        int bundles = 0; foreach (var q in order) bundles += (q.Index.Count / 3 + Bundle - 1) / Bundle; var by = Reached(t, out int meets); int clusterAt = 3, partAt = clusterAt + bundles, meetAt = partAt + n * PartSize, at = meetAt + meets * MeetSize; var points = new int[3]; for (int l = from; l <= to; l++) { points[l] = at; at += 2 * meshes[l].At.Count; } var corners = new int[order.Count]; for (int i = 0; i < corners.Length; i++) { corners[i] = at; at += Padded(order[i].Index.Count); }
        var r = o.Row = new float[at * 4]; void Set(int p, float a, float b, float c, float d) { r[4 * p] = a; r[4 * p + 1] = b; r[4 * p + 2] = c; r[4 * p + 3] = d; }
        Set(0, lo.X, lo.Y, lo.Z, s); Set(1, partAt, meetAt, age, new Dice(t.Seed ^ 77).Next()); Set(2, clusterAt, t.Size.Y, t.Size.Length, (t.Showy ? 1 : 0) + 2 * (int)MathF.Round(10 * Math.Clamp(t.Rust, 0, 1)));
        int c0 = 0; for (int i = 0; i < order.Count; i++)
        {
            var (l, clear, ix) = order[i]; int first = c0, tri = ix.Count / 3; for (int k = 0; k < tri; k += Bundle) Set(clusterAt + c0++, corners[i] + k * 3 / 4, Math.Min(Bundle, tri - k), points[l], l); if (!clear) o.Levels[l] = (first, c0 - first, 0); else o.Levels[l] = o.Levels[l] with { Clear = c0 - first };
            for (int k = 0; k < ix.Count; k++) r[4 * corners[i] + k] = ix[k];
        }
        var (of, mid) = t.Pieces(); var heavy = new float[mid.Length]; for (int i = 0; i < n; i++) heavy[of[i]] += t.Parts[i].Weight; var when = Turn(t); int m0 = 0; for (int i = 0; i < n; i++)
        {
            var p = t.Parts[i]; var f = Built.Of(p); var q = f.Pose; int a = partAt + i * PartSize; Set(a, q.Right.X, q.Right.Y, q.Right.Z, -V.Dot(q.Right, q.At)); Set(a + 1, q.Up.X, q.Up.Y, q.Up.Z, -V.Dot(q.Up, q.At)); Set(a + 2, q.Ahead.X, q.Ahead.Y, q.Ahead.Z, -V.Dot(q.Ahead, q.At)); Set(a + 3, f.Half.X, f.Half.Y, f.Half.Z, Built.Form(p));
            V g = mid[of[i]]; Set(a + 4, p.Stuff.Look, p.Mark, Math.Min(255, of[i]), (int)p.Jobs); Set(a + 5, g.X, g.Y, g.Z, 1 / (1 + 0.1f * heavy[of[i]])); Set(a + 6, m0, by[i].Count, p.Glow, when[i]);
            foreach (var (e, child) in by[i]) { int b = meetAt + MeetSize * m0++; Set(b, e.At.X, e.At.Y, e.At.Z, (int)e.Seam + (e.Round ? 8 : 0) + (child ? 16 : 0)); Set(b + 1, e.Out.X, e.Out.Y, e.Out.Z, e.Deep); Set(b + 2, e.A.X, e.A.Y, e.A.Z, e.HalfA); Set(b + 3, e.HalfB, e.Size, t.Parts[child ? e.Parent : e.Child].Stuff.Look, 0); }
        }
        float k16 = 65535 / s; for (int l = from; l <= to; l++)
        {
            var m = meshes[l]; int a = points[l]; for (int i = 0; i < m.At.Count; i++, a += 2)
            {
                V p = m.At[i] - lo, q = m.Normal[i]; int part = Part(m, i); float sum = MathF.Abs(q.X) + MathF.Abs(q.Y) + MathF.Abs(q.Z) + 1e-9f, x = q.X / sum, z = q.Z / sum; if (q.Y < 0) (x, z) = ((1 - MathF.Abs(z)) * (x < 0 ? -1 : 1), (1 - MathF.Abs(x)) * (z < 0 ? -1 : 1)); var (u, v) = m.Print[i];
                Set(a, Step(p.X * k16) + 65536 * (part & 255), Step(p.Y * k16) + 65536 * (part >> 8), Step(p.Z * k16), Twelve(x * 0.5f + 0.5f) + 4096 * Twelve(z * 0.5f + 0.5f)); Set(a + 1, m.Colour[i] & 0xffffff, m.Grain[i].U, m.Grain[i].V, u < 0 ? 0 : 1 + Math.Min(4094, Twelve(u)) + 4096 * Twelve(v));
            }
        }
        return o;
    }
    static int Padded(int corners) => (corners + 3) / 4; static int Step(float v) => Math.Clamp((int)(v + 0.5f), 0, 65535); static int Twelve(float v) => Math.Clamp((int)(v * 4095 + 0.5f), 0, 4095);
    static int Part(Mesh m, int i) => m.Of[i];

    /// <summary>For each part the places where it meets others, the largest first, six at the most.</summary>
    static List<(Meet, bool Child)>[] Reached(Thing t, out int count)
    {
        var by = new List<(Meet M, bool Child)>[t.Parts.Count]; for (int i = 0; i < by.Length; i++) by[i] = new(); foreach (var m in Built.Meets(t)) { by[m.Child].Add((m, true)); by[m.Parent].Add((m, false)); } count = 0;
        for (int i = 0; i < by.Length; i++) { var l = by[i]; if (l.Count > 6) { for (int a = 1; a < l.Count; a++) for (int b = a; b > 0 && Worth(l[b]) > Worth(l[b - 1]); b--) (l[b], l[b - 1]) = (l[b - 1], l[b]); l.RemoveRange(6, l.Count - 6); } count += l.Count; } return by; static float Worth((Meet M, bool Child) q) => (q.Child ? 1e3f : 0) + q.M.HalfA * q.M.HalfB;
    }
    /// <summary>When each part comes: what carries first, from the ground up, what hangs on it after it.</summary>
    static float[] Turn(Thing t)
    {
        int n = t.Parts.Count; var key = new float[n]; var o = new int[n]; for (int i = 0; i < n; i++) { int deep = 0; for (int k = t.Parts[i].Parent; k >= 0 && deep < 32; k = t.Parts[k].Parent) deep++; o[i] = i; key[i] = deep + 0.9f * Math.Clamp((Jobs.Span(t.Parts[i]).Low - t.Low.Y) / MathF.Max(0.01f, t.Size.Y), 0, 1); } Array.Sort((float[])key.Clone(), o); var r = new float[n]; for (int i = 0; i < n; i++) r[o[i]] = n > 1 ? i / (n - 1f) : 0; return r;
    }
}
