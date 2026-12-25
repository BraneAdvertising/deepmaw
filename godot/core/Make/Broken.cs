using System;
using System.Collections.Generic;

namespace Making;

/// <summary>How a stuff gives way.</summary>
public enum Gives : byte { /* flies to shards */ Bursts, /* breaks across the fibre, with long splinters */ Splinters, /* takes the blow as a dent */ Dents, /* falls into lumps and dust */ Crumbles, /* is pressed flat and comes back a little */ Squashes, /* tears, flutters */ Tears }

/// <summary>One piece of a broken thing: a mesh in the numbers of the whole thing, ready to be drawn where the thing stood and then moved.</summary>
public sealed class Piece { public Mesh Mesh; public V Middle, Half; public float Weight; public Stuff Stuff; public int[] Parts; /* a lump or a broken end, not whole parts */ public bool Shard; }

/// <summary>
/// What is left of a thing after a blow, by what each part is made of: glass is gone in shards, wood breaks across its fibre and shows pale splinters, metal is dented, stone falls into lumps, soft things are pressed flat. Which parts stay together is Thing.Break.
/// Nothing is prepared beforehand and nothing goes by the name of the thing. The same thing, place, force and dice give the same pieces on every PC. Any thread; some milliseconds for a large thing, so do it beside the picture.
/// </summary>
public sealed class Broken
{
    public readonly List<Piece> Pieces = new();
    /// <summary>Parts that are gone in shards or crumbs: only splinters and dust are left to be drawn.</summary>
    public readonly List<int> Gone = new();
    /// <summary>For each part, how hard the blow was there: 0 not felt, 1 as much as it can bear.</summary>
    public readonly float[] Felt;
    /// <summary>How many there were before the smallest were left out.</summary>
    public readonly int Total;

    public static Gives Of(Stuff s) => s.Name switch
    {
        "glass" or "china" or "clay" or "ice" or "light" or "eye" or "tile" or "chocolate" or "wax" => Gives.Bursts, "wood" or "plank" or "horn" or "straw" => Gives.Splinters, "stone" or "concrete" or "brick" or "plaster" or "marble" or "soil" or "snow" or "bread" or "cake" => Gives.Crumbles,
        "cloth" or "paper" or "card" or "leaf" or "feather" or "plume" or "hair" or "rope" => Gives.Tears, "plastic" => Gives.Dents, "water" => Gives.Squashes, _ => s.Metal > 0 || s.Conducts ? Gives.Dents : s.Hard >= 0.5f ? Gives.Crumbles : Gives.Squashes,
    };

    public Broken(Thing t, V at, float force, uint seed = 1, int limit = 64)
    {
        var dice = new Dice(seed * 7919 + t.Seed); int n = t.Parts.Count; Felt = new float[n]; float size = MathF.Max(0.05f, t.Size.Length), wide = 0.35f * size; var gone = new bool[n]; var groups = t.Break(at, force); var extra = new List<Piece>(); var cut = new (V At, V Way)?[n];
        for (int i = 0; i < n; i++)
        {
            var p = t.Parts[i]; V near = Near(p, at); float d = (near - at).Length / wide, comes = force / ((1 + d * d) * (1 + d * d)), least = MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)), most = MathF.Max(p.Half.X, MathF.Max(p.Half.Y, p.Half.Z)), mid = p.Half.X + p.Half.Y + p.Half.Z - least - most, thick = p.Shape.Wall > 0 ? p.Shape.Wall : 2 * least;
            float bears = MathF.Max(20, 0.35f * p.Stuff.Strong * 4e4f * MathF.Max(0.0005f, MathF.Min(thick, 0.12f)) * MathF.Max(0.004f, MathF.Min(mid, 0.25f))); if (Of(p.Stuff) == Gives.Bursts) bears = MathF.Max(20, 0.35f * bears);   /* the brittle cannot bend */ Felt[i] = comes / bears; if (Felt[i] < 1) continue;
            switch (Of(p.Stuff))
            {
                case Gives.Bursts: gone[i] = true; break;
                case Gives.Crumbles: gone[i] = true; Lumps(p, i, at, extra, dice); break;
                case Gives.Splinters when most > 2.5f * mid && most > 0.12f:
                {
                    V along = p.Half.X == most ? p.Pose.Right : p.Half.Y == most ? p.Pose.Up : p.Pose.Ahead, c = p.Pose.Place(p.Middle); float s = Math.Clamp(V.Dot(near - c, along), -0.7f * most, 0.7f * most) + dice.Range(-0.08f, 0.08f) * most; if (V.Dot(p.Joint.At - c, along) > s) along = -along; else s = -s; cut[i] = (c + along * -s, along); break;   // the way points to the end that flies off
                }
            }
            if (gone[i]) Gone.Add(i);
        }
        foreach (var g in groups)
        {
            var m = new Mesh(); float w = 0, heavy = -1; V sum = V.Zero; Stuff main = null; var parts = new List<int>(); foreach (int i in g)
            {
                if (gone[i]) continue; var p = t.Parts[i]; parts.Add(i); w += p.Weight; sum += p.Pose.Place(p.Middle) * p.Weight; if (p.Weight > heavy) { heavy = p.Weight; main = p.Stuff; } var one = t.Draw(1, i);
                if (cut[i] is { } k) { var (a, b) = Halves(one, p, k.At, k.Way, i, dice); Join(m, a); extra.Add(Finish(b, 0.4f * p.Weight, p.Stuff, new[] { i }, true)); w -= 0.4f * p.Weight; }
                else if (Felt[i] > 0.25f && Of(p.Stuff) == Gives.Dents) Join(m, Dent(one, p, at, MathF.Min(1, Felt[i] * 0.5f + 0.2f), size)); else if (Felt[i] > 0.4f && Of(p.Stuff) == Gives.Squashes) Join(m, Squash(one, p, MathF.Min(1, Felt[i] * 0.6f))); else Join(m, one);
            }
            if (parts.Count > 0 && m.At.Count > 0) Pieces.Add(Finish(m, w, main, parts.ToArray(), false));
        }
        Pieces.Sort((a, b) => b.Weight.CompareTo(a.Weight)); extra.Sort((a, b) => b.Weight.CompareTo(a.Weight)); foreach (var e in extra) if (e.Mesh.At.Count > 0) Pieces.Add(e);
        Total = Pieces.Count; if (Pieces.Count > limit) { Pieces.Sort((a, b) => b.Weight.CompareTo(a.Weight)); Pieces.RemoveRange(limit, Pieces.Count - limit); }
    }

    /// <summary>All pieces in one mesh, in which Part is the number of the piece, so that one drawing can move them all; Of is still that of the part.</summary>
    public Mesh Whole() { var o = new Mesh(); for (int k = 0; k < Pieces.Count; k++) { int from = o.At.Count; Join(o, Pieces[k].Mesh); for (int i = from; i < o.At.Count; i++) o.Part[i] = (byte)Math.Min(255, k); } return o; }

    static V Near(Part p, V to) { V o = p.Pose.Own(to) - p.Middle; return p.Pose.Place(p.Middle + new V(Math.Clamp(o.X, -p.Half.X, p.Half.X), Math.Clamp(o.Y, -p.Half.Y, p.Half.Y), Math.Clamp(o.Z, -p.Half.Z, p.Half.Z))); }
    static Piece Finish(Mesh m, float w, Stuff s, int[] parts, bool shard) { V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (V v in m.At) { lo = V.Least(lo, v); hi = V.Most(hi, v); } if (m.At.Count == 0) lo = hi = V.Zero; return new Piece { Mesh = m, Weight = MathF.Max(0.001f, w), Stuff = s, Parts = parts, Shard = shard, Middle = (lo + hi) * 0.5f, Half = (hi - lo) * 0.5f }; }
    static int Take(Mesh to, Mesh from, int i, V at, V normal) { to.At.Add(at); to.Normal.Add(normal); to.Colour.Add(from.Colour[i]); to.Look.Add(from.Look[i]); to.Mark.Add(from.Mark[i]); to.Part.Add(from.Part[i]); to.Of.Add(from.Of[i]); to.Print.Add(from.Print[i]); to.Grain.Add(from.Grain[i]); return to.At.Count - 1; }
    static void Join(Mesh to, Mesh m) { int b = to.At.Count; for (int i = 0; i < m.At.Count; i++) Take(to, m, i, m.At[i], m.Normal[i]); foreach (int i in m.Index) to.Index.Add(b + i); }
    /// <summary>Large triangles near a place are cut smaller, so that a dent has something to bend.</summary>
    static Mesh Finer(Mesh m, V at, float reach, float edge)
    {
        var o = m; for (int round = 0; round < 5; round++)
        {
            var q = new Mesh(); for (int i = 0; i < o.At.Count; i++) Take(q, o, i, o.At[i], o.Normal[i]); var half = new Dictionary<(int, int), int>(); bool any = false; int Half(int a, int b) { var k = a < b ? (a, b) : (b, a); if (half.TryGetValue(k, out int h)) return h; int n = Take(q, o, a, V.Mix(o.At[a], o.At[b], 0.5f), (o.Normal[a] + o.Normal[b]).Unit); var (u0, v0) = o.Grain[a]; var (u1, v1) = o.Grain[b]; q.Grain[n] = ((u0 + u1) / 2, (v0 + v1) / 2); var (p0, r0) = o.Print[a]; var (p1, r1) = o.Print[b]; q.Print[n] = ((p0 + p1) / 2, (r0 + r1) / 2); half[k] = n; return n; }
            bool Long(int a, int b) => (o.At[a] - o.At[b]).Length > edge && ((o.At[a] + o.At[b]) * 0.5f - at).Length < reach + 0.5f * (o.At[a] - o.At[b]).Length;   /* asked of the edge alone, so that its two triangles agree and no gap opens */
            if (o.Index.Count > 9000) break; for (int i = 0; i < o.Index.Count; i += 3)
            {
                int a = o.Index[i], b = o.Index[i + 1], c = o.Index[i + 2]; bool x = Long(a, b), y = Long(b, c), z = Long(c, a); void T(int p, int r, int s) { q.Index.Add(p); q.Index.Add(r); q.Index.Add(s); } if (!x && !y && !z) { T(a, b, c); continue; } any = true;
                if (x && y && z) { int p = Half(a, b), r = Half(b, c), s = Half(c, a); T(a, p, s); T(p, b, r); T(s, r, c); T(p, r, s); } else { for (int turn = 0; turn < 3 && !(x && !z); turn++) { (a, b, c) = (b, c, a); (x, y, z) = (y, z, x); } int p = Half(a, b); if (y) { int r = Half(b, c); T(p, b, r); T(a, p, r); T(a, r, c); } else { T(a, p, c); T(p, b, c); } }
            }
            o = q; if (!any) break;
        }
        return o;
    }
    static float Noise(V p) { float s = MathF.Sin(p.X * 127.1f + p.Y * 311.7f + p.Z * 74.7f) * 43758.547f; return s - MathF.Floor(s) - 0.5f; }
    /// <summary>Its faces shine as they now lie: new normals, with sharp folds where the metal is creased.</summary>
    static void Shine(Mesh m, V at, float reach)
    {
        var sum = new Dictionary<(int, int, int), V>(); (int, int, int) K(V v) => ((int)MathF.Round(v.X * 2000), (int)MathF.Round(v.Y * 2000), (int)MathF.Round(v.Z * 2000)); for (int i = 0; i < m.Index.Count; i += 3) { V a = m.At[m.Index[i]], b = m.At[m.Index[i + 1]], c = m.At[m.Index[i + 2]], f = -V.Cross(b - a, c - a); for (int k = 0; k < 3; k++) { var q = K(m.At[m.Index[i + k]]); sum[q] = sum.TryGetValue(q, out V s) ? s + f : f; } }
        for (int i = 0; i < m.At.Count; i++) if ((m.At[i] - at).Length < reach && sum.TryGetValue(K(m.At[i]), out V s) && s.Length > 1e-12f) { V u = s.Unit; m.Normal[i] = V.Dot(u, m.Normal[i]) > -0.2f ? V.Mix(m.Normal[i], u, 0.85f).Unit : m.Normal[i]; }
    }
    static Mesh Dent(Mesh one, Part p, V at, float much, float size)
    {
        float reach = (0.10f + 0.24f * much) * size; V hit = Near(p, at); var m = Finer(one, hit, reach, MathF.Max(0.012f, 0.24f * reach)); V to = p.Pose.Place(p.Middle) - hit; to = to.Length > 1e-4f ? to.Unit : -V.Up; float deep = MathF.Min(0.42f * reach, 1.1f * MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)) + 0.1f * reach) * (0.4f + 0.6f * much), grain = 5.5f / reach;
        for (int i = 0; i < m.At.Count; i++) { V v = m.At[i]; float d = (v - hit).Length / reach; if (d >= 1) continue; float k = (1 - d * d) * (1 - d * d); V c = new(MathF.Floor(v.X * grain + 0.5f), MathF.Floor(v.Y * grain + 0.5f), MathF.Floor(v.Z * grain + 0.5f)); m.At[i] = v + to * (deep * k * (1 + 0.7f * Noise(c))) + new V(Noise(c + V.Up), Noise(c + V.Right), Noise(c + V.Ahead)) * (0.30f * deep * k); }
        Shine(m, hit, reach); return m;
    }
    /// <summary>Pressed towards its own foot, and wider for it.</summary>
    static Mesh Squash(Mesh m, Part p, float much)
    {
        float lo = 1e9f; foreach (V v in m.At) lo = MathF.Min(lo, v.Y); V c = p.Pose.Place(p.Middle); float high = 1 - 0.55f * much, wide = 1 / MathF.Sqrt(high); for (int i = 0; i < m.At.Count; i++) { V v = m.At[i]; float belly = 1 + 0.12f * much * MathF.Sin(MathF.Min(1, (v.Y - lo) / MathF.Max(1e-4f, 2 * (c.Y - lo))) * MathF.PI); m.At[i] = new(c.X + (v.X - c.X) * wide * belly, lo + (v.Y - lo) * high, c.Z + (v.Z - c.Z) * wide * belly); V n = m.Normal[i]; m.Normal[i] = new V(n.X / wide, n.Y / high, n.Z / wide).Unit; } return m;
    }
    /// <summary>A part broken across: every point past the break is drawn back to it, and pale splinters stand out of both ends.</summary>
    static (Mesh Stays, Mesh Flies) Halves(Mesh m, Part p, V at, V way, int number, Dice dice)
    {
        var a = new Mesh(); var b = new Mesh(); float thick = 1e9f; foreach (float h in new[] { p.Half.X, p.Half.Y, p.Half.Z }) thick = MathF.Min(thick, h); V side = MathF.Abs(way.Y) > 0.9f ? V.Cross(way, V.Right).Unit : V.Cross(way, V.Up).Unit, up = V.Cross(side, way); float lean1 = dice.Range(-0.7f, 0.7f), lean2 = dice.Range(-0.7f, 0.7f);
        for (int half = 0; half < 2; half++)
        {
            var o = half == 0 ? a : b; float sign = half == 0 ? 1 : -1; for (int i = 0; i < m.At.Count; i++) { V v = m.At[i], r = v - at; float s = V.Dot(r, way) * sign, slope = (V.Dot(r, side) * lean1 + V.Dot(r, up) * lean2) * sign; Take(o, m, i, s > slope ? v - way * ((s - slope) * sign) : v, m.Normal[i]); }
            for (int i = 0; i < m.Index.Count; i += 3) { int x = m.Index[i], y = m.Index[i + 1], z = m.Index[i + 2]; if (V.Cross(o.At[y] - o.At[x], o.At[z] - o.At[x]).Length > 1e-10f) { o.Index.Add(x); o.Index.Add(y); o.Index.Add(z); } }
            float wideX = 0, wideY = 0; foreach (V v in m.At) { V r = v - at; if (MathF.Abs(V.Dot(r, way)) > 4 * thick + 0.05f) continue; wideX = MathF.Max(wideX, MathF.Abs(V.Dot(r, side))); wideY = MathF.Max(wideY, MathF.Abs(V.Dot(r, up))); } if (wideX == 0) wideX = wideY = thick; int count = Math.Clamp((int)(6 + 30 * (wideX + wideY)), 6, 16);
            for (int k = 0; k < count; k++)
            {   // a splinter: three thin faces that run out to a point
                float u = dice.Range(-0.85f, 0.85f) * wideX, w = dice.Range(-0.85f, 0.85f) * wideY, l = (2.2f * thick + 0.02f) * dice.Range(0.6f, 2.2f), r = thick * dice.Range(0.16f, 0.36f); V foot = at + side * u + up * w + way * (((u * lean1 + w * lean2) - 0.4f * l) * sign * (sign > 0 ? 1 : -1) * sign), tip = foot + way * (1.4f * l * sign) + side * (dice.Range(-0.2f, 0.2f) * l) + up * (dice.Range(-0.2f, 0.2f) * l); uint c = dice.Pick(0xc9a36bu, 0xb98f58u, 0xd8b882u);
                o.Begin(Pose.Origin, c, p.Stuff.Look, 0, number); V one = side * r, two = side * (-0.5f * r) + up * (0.87f * r), three = side * (-0.5f * r) - up * (0.87f * r); foreach (var (g, h) in new[] { (one, two), (two, three), (three, one) }) { V n = (g + h).Unit; int x = o.Point(foot + g, n), y = o.Point(foot + h, n), z = o.Point(tip, n); o.Grain.Add((0, 0.1f * k)); o.Grain.Add((0, 0.1f * k)); o.Grain.Add((l, 0.1f * k)); if (V.Dot(V.Cross(o.At[y] - o.At[x], o.At[z] - o.At[x]), n) > 0) o.Three(x, z, y); else o.Three(x, y, z); }
            }
        }
        return (a, b);
    }
    /// <summary>Lumps where a part stood: more near the blow, each a block with knocked-in corners.</summary>
    static void Lumps(Part p, int number, V at, List<Piece> to, Dice dice)
    {
        float room = 8 * p.Half.X * p.Half.Y * p.Half.Z, edge = Math.Clamp(MathF.Cbrt(room) * 0.42f, 0.03f, 0.9f); int nx = Math.Clamp((int)MathF.Round(2 * p.Half.X / edge), 1, 4), ny = Math.Clamp((int)MathF.Round(2 * p.Half.Y / edge), 1, 4), nz = Math.Clamp((int)MathF.Round(2 * p.Half.Z / edge), 1, 4); V cell = new(p.Half.X / nx, p.Half.Y / ny, p.Half.Z / nz); int all = nx * ny * nz;
        for (int k = 0; k < all; k++)
        {
            if (all > 6 && dice.Chance(0.25f)) continue;   /* this one went to dust */ V c = p.Middle + new V((2 * (k % nx) + 1 - nx) * cell.X, (2 * (k / nx % ny) + 1 - ny) * cell.Y, (2 * (k / nx / ny) + 1 - nz) * cell.Z) + new V(dice.Range(-0.2f, 0.2f) * cell.X, dice.Range(-0.2f, 0.2f) * cell.Y, dice.Range(-0.2f, 0.2f) * cell.Z); var m = new Mesh(); m.Begin(p.Pose, p.Colour, p.Stuff.Look, 0, number); var corner = new V[8]; for (int q = 0; q < 8; q++) corner[q] = c + new V(((q & 1) != 0 ? 1 : -1) * cell.X * dice.Range(0.45f, 1), ((q & 2) != 0 ? 1 : -1) * cell.Y * dice.Range(0.45f, 1), ((q & 4) != 0 ? 1 : -1) * cell.Z * dice.Range(0.45f, 1));
            foreach (var f in new[] { (0, 2, 6, 4), (1, 5, 7, 3), (0, 4, 5, 1), (2, 3, 7, 6), (0, 1, 3, 2), (4, 6, 7, 5) }) foreach (var (x, y, z) in new[] { (f.Item1, f.Item2, f.Item3), (f.Item1, f.Item3, f.Item4) }) { V n = V.Cross(corner[y] - corner[x], corner[z] - corner[x]); if (n.Length < 1e-12f) continue; n = n.Unit; bool turn = V.Dot(n, (corner[x] + corner[y] + corner[z]) * (1 / 3f) - c) < 0; if (turn) n = -n; int a = m.Point(corner[x], n), b = m.Point(corner[y], n), d = m.Point(corner[z], n); for (int g = 0; g < 3; g++) m.Grain.Add((corner[g == 0 ? x : g == 1 ? y : z].X + corner[g == 0 ? x : g == 1 ? y : z].Z, corner[g == 0 ? x : g == 1 ? y : z].Y)); if (turn) m.Three(a, b, d); else m.Three(a, d, b); }
            to.Add(Finish(m, p.Weight / all, p.Stuff, new[] { number }, true));
        }
    }
}
