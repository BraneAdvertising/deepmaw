using System;
using System.Collections.Generic;

namespace Making;

/// <summary>A shape bent by a rule for places: twisted, molten, blown up. Long edges are divided first, so that a plain box can bend too.</summary>
public sealed class Bent : Shape
{
    readonly Shape s; readonly Pose pose; readonly Func<V, V> map; readonly float edge, step; readonly V half, middle;
    /// <param name="pose">how the part stands in the whole thing, in whose numbers the rule thinks</param> <param name="edge">longest edge from close by, metres</param>
    public Bent(Shape s, Pose pose, Func<V, V> map, float edge, float step = 0) { this.step = step > 0 ? step : 0.05f * edge; this.s = s; this.pose = pose; this.map = map; this.edge = edge; Wall = s.Wall; var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); Draw(m, 1); V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var q in m.At) { lo = V.Least(lo, q); hi = V.Most(hi, q); } if (m.At.Count == 0) lo = hi = V.Zero; half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        var t = new Mesh(); t.Begin(pose, m.Tint, 0, 0, 0); s.Draw(t, level); Divide(t, edge * (level == 0 ? 1 : level == 1 ? 2 : 4)); uint own = m.Tint; int o = m.At.Count; float e = step;
        for (int i = 0; i < t.At.Count; i++) { V p = t.At[i], n = t.Normal[i], q = map(p), x = map(p + new V(e, 0, 0)) - q, y = map(p + new V(0, e, 0)) - q, z = map(p + new V(0, 0, e)) - q; V a = (V.Cross(y, z) * n.X + V.Cross(z, x) * n.Y + V.Cross(x, y) * n.Z) * (1 / (e * e)); a = a.Unit; m.Tint = t.Colour[i]; m.Point(pose.Own(q), new V(V.Dot(a, pose.Right), V.Dot(a, pose.Up), V.Dot(a, pose.Ahead))); }
        m.Tint = own; for (int i = 0; i < t.Index.Count; i += 3) m.Three(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]);
    }
    /// <summary>Halves every edge that is longer. Whether an edge is halved depends on the edge alone, so neighbours stay closed.</summary>
    static void Divide(Mesh m, float most)
    {
        for (int round = 0; round < 4; round++)
        {
            var old = m.Index.ToArray(); m.Index.Clear(); var mid = new Dictionary<(int, int), int>(); bool any = false; if (old.Length > 90000) { m.Index.AddRange(old); return; }
            int Mid(int a, int b) { if ((m.At[a] - m.At[b]).Length <= most) return -1; var k = a < b ? (a, b) : (b, a); if (mid.TryGetValue(k, out int i)) return i; any = true; m.At.Add((m.At[a] + m.At[b]) * 0.5f); m.Normal.Add((m.Normal[a] + m.Normal[b]).Unit); m.Colour.Add(m.Colour[a]); return mid[k] = m.At.Count - 1; }
            for (int i = 0; i < old.Length; i += 3)
            {
                int a = old[i], b = old[i + 1], c = old[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); int n = (x >= 0 ? 1 : 0) + (y >= 0 ? 1 : 0) + (z >= 0 ? 1 : 0); if (n == 0) { m.Three(a, b, c); continue; } if (n == 3) { m.Three(a, x, z); m.Three(x, b, y); m.Three(z, y, c); m.Three(x, y, z); continue; }
                while (n == 1 ? x < 0 : z >= 0) (a, b, c, x, y, z) = (b, c, a, y, z, x); /* one: it is a-b; two: c-a is whole */ if (n == 1) { m.Three(a, x, c); m.Three(x, b, c); } else { m.Three(x, b, y); m.Three(a, x, y); m.Three(a, y, c); }
            }
            if (!any) return;
        }
    }
}

/// <summary>A shape with stripes: every triangle is cut exactly where one ends.</summary>
public sealed class Striped : Shape
{
    readonly Shape s; readonly Pose pose; readonly int axis; readonly float from, wide; readonly uint other;
    public Striped(Shape s, Pose pose, int axis, float from, float wide, uint other) { this.s = s; this.pose = pose; this.axis = axis; this.from = from; this.wide = wide; this.other = other; Wall = s.Wall; }
    public override (V, V) Bounds => s.Bounds;
    public override void Draw(Mesh m, int level)
    {
        var t = new Mesh(); t.Begin(Pose.Origin, m.Tint, 0, 0, 0); s.Draw(t, level); uint own = m.Tint; float At(V p) { V q = pose.Place(p); return ((axis == 0 ? q.X : axis == 1 ? q.Y : q.Z) - from) / wide; }
        var poly = new List<(V P, V N, float K)>(); var cut = new List<(V P, V N, float K)>(); for (int i = 0; i < t.Index.Count; i += 3)
        {
            poly.Clear(); for (int k = 0; k < 3; k++) { int j = t.Index[i + k]; poly.Add((t.At[j], t.Normal[j], At(t.At[j]))); } float lo = MathF.Min(poly[0].K, MathF.Min(poly[1].K, poly[2].K)), hi = MathF.Max(poly[0].K, MathF.Max(poly[1].K, poly[2].K)); int a = (int)MathF.Floor(lo), b = (int)MathF.Floor(hi); uint plain = t.Colour[t.Index[i]];
            for (int band = a; band <= b && band < a + 200; band++) { cut.Clear(); cut.AddRange(poly); if (band > a) Clip(cut, band, true); if (band < b) Clip(cut, band + 1, false); if (cut.Count < 3) continue; m.Tint = (band & 1) == 0 ? plain : other; int first = m.At.Count; foreach (var (p, n, _) in cut) m.Point(p, n.Unit); for (int k = 2; k < cut.Count; k++) m.Three(first, first + k - 1, first + k); }
        } m.Tint = own;
    }
    static void Clip(List<(V P, V N, float K)> l, float at, bool above) { var o = new List<(V, V, float)>(); for (int i = 0; i < l.Count; i++) { var a = l[i]; var b = l[(i + 1) % l.Count]; bool x = above ? a.K >= at : a.K <= at, y = above ? b.K >= at : b.K <= at; if (x) o.Add(a); if (x != y) { float t = (at - a.K) / (b.K - a.K); o.Add((V.Mix(a.P, b.P, t), V.Mix(a.N, b.N, t), at)); } } l.Clear(); l.AddRange(o); }
}

/// <summary>A piece broken out of a shape: those of its faces that lie nearest to one of some places, seen from both sides.</summary>
public sealed class Chip : Shape
{
    readonly Shape s; readonly V[] at; readonly int mine; readonly V half, middle; public Chip(Shape s, V[] at, int mine, float wall) { this.s = s; this.at = at; this.mine = mine; Wall = wall; var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); Draw(m, 1); V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var q in m.At) { lo = V.Least(lo, q); hi = V.Most(hi, q); } if (m.At.Count == 0) lo = hi = V.Zero; half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level) { var t = new Mesh(); t.Begin(Pose.Origin, m.Tint, 0, 0, 0); s.Draw(t, level); for (int i = 0; i < t.Index.Count; i += 3) { int a = t.Index[i], b = t.Index[i + 1], c = t.Index[i + 2]; V mid = (t.At[a] + t.At[b] + t.At[c]) * (1 / 3f); int who = 0; float least = 1e9f; for (int k = 0; k < at.Length; k++) { float d = (mid - at[k]).Length; if (d < least) { least = d; who = k; } } if (who != mine) continue; foreach (bool inner in new[] { false, true }) { int I(int j) => m.Point(t.At[j] - (inner ? t.Normal[j] * Wall : V.Zero), inner ? -t.Normal[j] : t.Normal[j]); int x = I(a), y = I(b), z = I(c); if (inner) m.Three(x, z, y); else m.Three(x, y, z); } } }
}

public sealed partial record Wish
{
    /// <summary>"twisted", "melted", "inflated", "bent", "crumpled"; a face: "angry", "happy", "sad", "sleepy", "surprised".</summary>
    public string Form { get; init; } public string Mood { get; init; }
    public bool Broken { get; init; } public bool Legs { get; init; } public bool Spikes { get; init; } public bool Hat { get; init; } public bool Burning { get; init; } /// <summary>Stretch.Z is meant for the longer of its two ways along the ground.</summary>
    public bool Along { get; init; } /// <summary>Golden fittings and studs; a crown.</summary>
    public bool Fancy { get; init; } public bool Royal { get; init; }
    /// <summary>What it stands on, what lies in it or on top, what stands beside it: phrases of their own, with their own wishes.</summary>
    public Phrase On { get; init; } public Phrase Full { get; init; } public Phrase With { get; init; }
    /// <summary>Does this wish need more than other sizes, stuffs and colours?</summary>
    bool More => Form != null || Mood != null || Broken || Legs || Spikes || Hat || Burning || Fancy || Royal || On != null || Full != null || With != null || Pattern != null || Wings || Wheels || Angry;

    const float Pi = MathF.PI, Tau = MathF.Tau; static float Sin(float a) => MathF.Sin(a); static float Cos(float a) => MathF.Cos(a); static V P(float x, float y, float z) => new(x, y, z);
    /// <summary>The thing as it stands now, for whoever fastens something to it.</summary>
    sealed class Body
    {
        public readonly Mesh M = new(); public V Low, High; public V Size => High - Low; public V Mid => (High + Low) * 0.5f; public float Long => Size.Length;
        public Body(List<Part> parts) { for (int i = 0; i < parts.Count; i++) { M.Begin(parts[i].Pose, 0, 0, 0, i); parts[i].Shape.Draw(M, 1); } V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var q in M.At) { lo = V.Least(lo, q); hi = V.Most(hi, q); } Low = lo; High = hi; }
        /// <summary>The first face that a way meets, or null.</summary>
        public V? Hit(V from, V way) { float best = 1e9f; for (int i = 0; i < M.Index.Count; i += 3) { V a = M.At[M.Index[i]], e = M.At[M.Index[i + 1]] - a, f = M.At[M.Index[i + 2]] - a, p = V.Cross(way, f); float d = V.Dot(e, p); if (MathF.Abs(d) < 1e-12f) continue; V t = from - a; float u = V.Dot(t, p) / d; if (u < 0 || u > 1) continue; V q = V.Cross(t, e); float v = V.Dot(way, q) / d; if (v < 0 || u + v > 1) continue; float k = V.Dot(f, q) / d; if (k > 0 && k < best) best = k; } return best < 1e9f ? from + way * best : null; }
        /// <summary>The place at the outside in this direction, near the wanted height; the nearest that exists.</summary>
        public V Side(V way, float x, float y, float z) { for (int k = 0; k < 9; k++) { float dy = (k + 1) / 2 * (k % 2 == 0 ? 0.09f : -0.09f) * Size.Y; V at = P(x, Math.Clamp(y + dy, Low.Y, High.Y), z); if (Hit(at + way * (Long * 2), -way) is { } h) return h; } V o = Mid, r = Size * 0.5f; return P(MathF.Abs(way.X) > 0.5f ? o.X + way.X * r.X : x, y, MathF.Abs(way.Z) > 0.5f ? o.Z + way.Z * r.Z : z); }
        /// <summary>Places all over it with the way out, more where there is more of it.</summary>
        public List<(V At, V Out)> Spots(int n, Dice dice) { var sum = new double[M.Triangles + 1]; for (int i = 0; i < M.Triangles; i++) sum[i + 1] = sum[i] + V.Cross(M.At[M.Index[3 * i + 1]] - M.At[M.Index[3 * i]], M.At[M.Index[3 * i + 2]] - M.At[M.Index[3 * i]]).Length; var o = new List<(V, V)>(); for (int k = 0; k < n; k++) { int i = Array.BinarySearch(sum, (k + dice.Next()) / n * sum[^1]); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, M.Triangles - 1); float u = dice.Next(), w = dice.Next(); if (u + w > 1) { u = 1 - u; w = 1 - w; } V a = M.At[M.Index[3 * i]], b = M.At[M.Index[3 * i + 1]], c = M.At[M.Index[3 * i + 2]]; o.Add((a + (b - a) * u + (c - a) * w, (M.Normal[M.Index[3 * i]] * (1 - u - w) + M.Normal[M.Index[3 * i + 1]] * u + M.Normal[M.Index[3 * i + 2]] * w).Unit)); } return o; }
    }
    static void Raise(List<Part> parts, V by, int from = 0) { for (int i = from; i < parts.Count; i++) { var p = parts[i]; p.Pose = p.Pose with { At = p.Pose.At + by }; p.Joint = p.Joint with { At = p.Joint.At + by }; } }
    static void Turn(List<Part> parts, V about, float turn, float tip, float roll) { var q = Pose.To(V.Zero, turn, tip, roll); foreach (var p in parts) { p.Pose = Pose.To(about).Then(q.Then(p.Pose with { At = p.Pose.At - about })); p.Joint = p.Joint with { At = about + q.Way(p.Joint.At - about), Axis = q.Way(p.Joint.Axis) }; } }
    static void Shaped(Part p, Shape s) { p.Shape = s; (p.Half, p.Middle) = s.Bounds; }
    static float Wave(V p, float k) => Sin(p.X * k + 1.3f * Cos(p.Z * k * 0.7f)) * 0.5f + Sin(p.Z * k * 1.1f + 2 + Cos(p.Y * k * 0.8f)) * 0.5f;

    /// <summary>The wishes that add something or change the form. For what lives, coat, wings, wheels and temper are done where it is made.</summary>
    void Change(Bench b, uint main)
    {
        if (!More) return; var parts = b.Thing.Parts; bool lives = Life.Animals.Knows(b.Thing.Name); b.Thing.Settle = true; b.On(parts[Largest(parts)]); var body = new Body(parts);
        if (Pattern != null && !lives) Dress(b, main, body); if (Form != null) { Reform(b, main, body); body = new(parts); } if (Fancy || Royal) Adorn(b, main, body); if (Broken) { Break(b); body = new(parts); }
        if (Mood != null || Angry && !lives) Face(b, body, Mood ?? "angry"); if (Spikes) Spike(b, body); if (Hat || Royal) Crown(b, body); if (Wings && !lives) Wing(b, body); if (Burning) Alight(b, body); if (Full is { Recipe: not null }) Fill(b, body, Full); if (Legs) Limbs(b, body); if (Wheels && !lives) Roll(b, new(parts));
        if (With is { Recipe: not null }) { int n = parts.Count; var now = new Body(parts); var size = Include(b, With, V.Zero, 0.3f, 1); Raise(parts, P(now.High.X + 0.12f * now.Size.X - size.Low.X, now.Low.Y - size.Low.Y, now.Mid.Z - size.Mid.Z + 0.15f * now.Size.Z), n); }
        if (On is { Recipe: not null }) { int n = parts.Count; var top = new Body(parts); var size = new Body(Recipes.Bare(On.Recipe, 1, On.Age, On.Style, On.Wish).Parts).Size; float need = 0.55f * MathF.Min(top.Size.X, top.Size.Z) / MathF.Max(1e-3f, MathF.Min(size.X, size.Z)); /* a ball under an elephant is a large ball */ var under = Include(b, On, V.Zero, 0, MathF.Max(1, need)); V mid = under.Mid; float high = under.High.Y, best = 1e9f, rx = 0.36f * MathF.Min(top.Size.X, under.Size.X), rz = 0.36f * MathF.Min(top.Size.Z, under.Size.Z); /* where it stands flattest, rather in the middle */ for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
            { float x = under.Mid.X + i * 0.17f * MathF.Max(0, under.Size.X - 2 * rx), z = under.Mid.Z + j * 0.17f * MathF.Max(0, under.Size.Z - 2 * rz), lo = 1e9f, hi = -1e9f; foreach (var (dx, dz) in new[] { (0, 0), (1, 1), (-1, 1), (1, -1), (-1, -1) }) { float y = under.Hit(P(x + dx * rx, under.High.Y + 1, z + dz * rz), -V.Up)?.Y ?? under.Low.Y; lo = MathF.Min(lo, y); hi = MathF.Max(hi, y); } float bad = 5 * (hi - lo) + 0.05f * under.Long * (MathF.Abs(i) + MathF.Abs(j)) * 0.5f + 0.15f * (under.High.Y - hi); if (bad < best) { best = bad; high = hi; mid = P(x, 0, z); } } Raise(parts, P(top.Mid.X - mid.X, top.Low.Y - high, top.Mid.Z - mid.Z), n); }
    }
    /// <summary>Another phrase as a piece of this thing; standing for itself. Gives its body.</summary>
    static Body Include(Bench b, Phrase f, V at, float turn, float scale)
    {
        var parts = b.Thing.Parts; var w = scale == 1 ? f.Wish : f.Wish with { Size = f.Wish.Size * scale }; var o = Recipes.Bare(f.Recipe, b.Thing.Seed + (uint)parts.Count, f.Age, f.Style, w); var pose = Pose.To(at, turn); int first = parts.Count; foreach (var p in o.Parts) { if (parts.Count >= 250) break; p.Pose = pose.Then(p.Pose); p.Joint = p.Joint with { At = pose.Place(p.Joint.At), Axis = pose.Way(p.Joint.Axis) }; if (p.Parent >= 0) p.Parent += first; else { p.Parent = 0; p.Joint = new(Hold.Loose, at, V.Up, 0, 0, 0); } parts.Add(p); } b.Thing.Use |= o.Use; return new(parts.GetRange(first, parts.Count - first));
    }
    void Dress(Bench b, uint main, Body body)
    {
        var parts = b.Thing.Parts; float light = 0.3f * (main >> 16 & 255) + 0.59f * (main >> 8 & 255) + 0.11f * (main & 255); uint other = light > 120 ? 0x26242au : 0xf0ebe0u;
        if (Pattern == "stripes") { V s = body.Size; int axis = s.Z >= s.X && s.Z >= 0.8f * s.Y ? 2 : s.X > s.Y ? 0 : 1; float wide = MathF.Max(axis == 0 ? s.X : axis == 1 ? s.Y : s.Z, 0.02f) / 13; foreach (var p in parts) if ((Kin(p.Colour, main) || Kin(p.Colour, Colour ?? main)) && p.Stuff.Name is not ("light" or "glass" or "rubber")) Shaped(p, new Striped(p.Shape, p.Pose, axis, axis == 0 ? body.Low.X : axis == 1 ? body.Low.Y : body.Low.Z, wide, other)); return; }
        float r = 0.034f * body.Long; var l = new List<(Pose, float)>(); var had = new List<V>(); foreach (var (at, n) in body.Spots(420, new Dice(b.Thing.Seed + 5))) { bool near = false; foreach (var q in had) if ((q - at).Length < 2.7f * r) { near = true; break; } if (near) continue; /* only where the ground is wide enough to bear it */ V side = V.Cross(n, MathF.Abs(n.Y) > 0.9f ? V.Right : V.Up).Unit, up = V.Cross(n, side); bool bears = true; foreach (var e in new[] { side, -side, up, -up }) if (body.Hit(at + n * (0.6f * r) + e * (0.85f * r), -n) is not { } h || (h - at).Length > 1.25f * r) bears = false; if (!bears) continue; int part = 0; had.Add(at); l.Add((Pose.Along(at - n * (0.05f * r), at + n * (0.05f * r)), 1)); if (had.Count > 90) break; }
        if (l.Count > 0) b.Put("spots", "paint", new Many(new Turned(new[] { (r, 0f), (0.96f * r, 0.12f * r), (0f, 0.16f * r) }, 18), l.ConvertAll(q => (q.Item1 with { At = q.Item1.At }, q.Item2)), 1), Pose.Origin, other).Shape.Wall = 0;
    }
    void Reform(Bench b, uint main, Body body)
    {
        var parts = b.Thing.Parts; V lo = body.Low, s = body.Size, mid = body.Mid; float edge = MathF.Max(1e-3f, 0.05f * s.Length), H = MathF.Max(1e-3f, s.Y), wide = MathF.Max(s.X, s.Z); Func<V, V> map = null;
        if (Form == "twisted") { bool tall = s.Y >= 0.75f * wide; bool ahead = s.Z >= s.X; float all = tall ? 2.6f : 1.9f; map = tall ? p => { float a = all * (p.Y - lo.Y) / H, c = Cos(a), k = Sin(a), x = p.X - mid.X, z = p.Z - mid.Z; return P(mid.X + c * x + k * z, p.Y, mid.Z - k * x + c * z); } : ahead ? p => { float a = all * ((p.Z - lo.Z) / s.Z - 0.5f), c = Cos(a), k = Sin(a), x = p.X - mid.X, y = p.Y - mid.Y; return P(mid.X + c * x - k * y, mid.Y + k * x + c * y, p.Z); } : p => { float a = all * ((p.X - lo.X) / s.X - 0.5f), c = Cos(a), k = Sin(a), z = p.Z - mid.Z, y = p.Y - mid.Y; return P(p.X, mid.Y + c * y - k * z, mid.Z + k * y + c * z); }; }
        else if (Form == "round") foreach (var p in parts) { if (p.Stuff.Name is "light" or "eye" || p.Half.Length < 0.12f * body.Long) continue; V h = p.Half, c = p.Middle, d = new(MathF.Max(h.X, 1e-5f), MathF.Max(h.Y, 1e-5f), MathF.Max(h.Z, 1e-5f)); var own = p.Pose; Shaped(p, new Bent(p.Shape, p.Pose, w => { V q = own.Own(w) - c; float x = Math.Clamp(q.X / d.X, -1.2f, 1.2f), y = Math.Clamp(q.Y / d.Y, -1.2f, 1.2f), z = Math.Clamp(q.Z / d.Z, -1.2f, 1.2f); V r = P(x * MathF.Sqrt(MathF.Max(0.05f, 1 - y * y / 2 - z * z / 2 + y * y * z * z / 3)), y * MathF.Sqrt(MathF.Max(0.05f, 1 - z * z / 2 - x * x / 2 + z * z * x * x / 3)), z * MathF.Sqrt(MathF.Max(0.05f, 1 - x * x / 2 - y * y / 2 + x * x * y * y / 3))); return own.Place(c + V.Mix(P(x, y, z), r, 0.9f) * d * 1.1f); }, MathF.Max(1e-3f, 0.2f * p.Half.Length), 0.02f * MathF.Max(1e-4f, MathF.Min(d.X, MathF.Min(d.Y, d.Z))))); }
        else if (Form == "bent") map = p => { float t = (p.Y - lo.Y) / H; return P(p.X + 0.42f * H * t * t, p.Y - 0.12f * H * t * t, p.Z); };
        else if (Form == "crumpled") { float k = 9 / s.Length, a = 0.045f * s.Length; map = p => p + P(a * Wave(p, k), a * (Wave(p + P(3, 1, 2), k) - 0.4f) * MathF.Min(1, 3 * (p.Y - lo.Y) / H) - 0.16f * (p.Y - lo.Y), a * Wave(p + P(1, 7, 4), k)); }
        else if (Form == "melted") { float k = 7 / wide; map = p => { float t = Math.Clamp((p.Y - lo.Y) / H, 0, 1), out_ = 1 + 0.5f * (1 - t) * (1 - t), sag = 0.30f + 0.16f * Wave(P(p.X, 0, p.Z), k); return P(mid.X + (p.X - mid.X) * out_ + 0.1f * H * t * t, lo.Y + H * t * (1 - sag * (0.4f + 0.6f * t)), mid.Z + (p.Z - mid.Z) * out_ + 0.03f * wide * Sin(4 * t) * t); }; }
        if (Form == "twisted" && s.Y > 3.5f * wide) map = p => { float t = (p.Y - lo.Y) / H, a = 3 * Tau * t, r = 0.05f * H * Sin(Pi * MathF.Min(1, 1.15f * t)); return P(p.X + r * Cos(a), p.Y, p.Z + r * Sin(a)); }; /* a pole shows no turn: it winds like a corkscrew */ if (map != null) foreach (var p in parts) Shaped(p, new Bent(p.Shape, p.Pose, map, edge));
        if (Form == "melted") { var now = new Body(parts); var line = new (float, float)[12]; for (int i = 0; i < 12; i++) { float a = i * Tau / 12, r = b.Dice.Range(0.52f, 0.72f); line[i] = (mid.X + r * now.Size.X * Cos(a), -mid.Z + r * now.Size.Z * Sin(a)); } float h = 0.025f * s.Length; var q = b.Put("melt", parts[Largest(parts)].Stuff.Name, new Slab(Wide.Loop(6, line), h, h * 0.45f), Pose.To(P(0, now.Low.Y + h / 2, 0), 0, -Pi / 2), main); q.Colour = main; }
        if (Form == "inflated") foreach (var p in parts)
        {
            if (p.Stuff.Name is "light" or "eye" || p.Half.Length < 0.03f * body.Long) continue; V h = p.Half, c = p.Middle; float most = MathF.Max(h.X, MathF.Max(h.Y, h.Z)); V g = new(MathF.Max(h.X, 0.16f * most), MathF.Max(h.Y, 0.16f * most), MathF.Max(h.Z, 0.16f * most)); var own = p.Pose; V d = new(MathF.Max(h.X, 1e-5f), MathF.Max(h.Y, 1e-5f), MathF.Max(h.Z, 1e-5f)); Shaped(p, new Bent(p.Shape, p.Pose, w => { V q = own.Own(w) - c; float x = Math.Clamp(q.X / d.X, -1.2f, 1.2f), y = Math.Clamp(q.Y / d.Y, -1.2f, 1.2f), z = Math.Clamp(q.Z / d.Z, -1.2f, 1.2f); /* a cube made round */ V r = P(x * MathF.Sqrt(MathF.Max(0.05f, 1 - y * y / 2 - z * z / 2 + y * y * z * z / 3)), y * MathF.Sqrt(MathF.Max(0.05f, 1 - z * z / 2 - x * x / 2 + z * z * x * x / 3)), z * MathF.Sqrt(MathF.Max(0.05f, 1 - x * x / 2 - y * y / 2 + x * x * y * y / 3))); return own.Place(c + V.Mix(P(x, y, z), r, 0.85f) * g * 1.12f); }, MathF.Max(1e-3f, (p.Half.Length < 0.12f * body.Long ? 0.5f : 0.2f) * most), 0.02f * MathF.Max(1e-4f, MathF.Min(d.X, MathF.Min(d.Y, d.Z)))));
            p.Stuff = Stuffs.Of("rubber"); p.Shape.Wall = 0.0012f; p.Clear = false; p.Joint = p.Joint with { Kind = p.Joint.Kind == Hold.Loose ? Hold.Loose : p.Joint.Kind, Strength = 300 + p.Joint.Strength * 0.1f };
        }
    }
    void Break(Bench b)
    {
        var parts = b.Thing.Parts; var dice = new Dice(b.Thing.Seed + 11); var holds = new HashSet<int>(); foreach (var p in parts) if (p.Parent >= 0) holds.Add(p.Parent); var may = new List<int>(); float all = new Body(parts).Long; for (int i = 1; i < parts.Count; i++) if (!holds.Contains(i) && parts[i].Half.Length > 0.05f * all && parts[i].Shape is not Life.Flesh.Cut) may.Add(i); var body = new Body(parts); V mid = body.Mid;
        if (may.Count < 2 || parts[Largest(parts)].Stuff.Name is "glass" or "china" or "clay" or "ice" or "plaster") { /* of one piece: it lies in shards */ int big = Largest(parts); var p = parts[big]; if (p.Shape is Life.Flesh.Cut) return; const int n = 7; var at = new V[n]; for (int i = 0; i < n; i++) at[i] = p.Middle + P(p.Half.X * dice.Range(-0.9f, 0.9f), p.Half.Y * (-0.95f + 1.9f * (i + 0.5f) / n), p.Half.Z * dice.Range(-0.9f, 0.9f)); float wall = MathF.Max(p.Shape.Wall, 0.012f * body.Long); var whole = p.Shape; for (int i = 0; i < n; i++) { var q = new Chip(whole, at, i, wall); if (q.Bounds.Item1.Length < 1e-4f) continue; if (i == 0) { Shaped(p, q); continue; } if (i < 3) { b.On(p); b.Put(p.Name, p.Stuff.Name, q, p.Pose).Colour = p.Colour; continue; } var c = b.Put("shard", p.Stuff.Name, q, Pose.Origin); c.Colour = p.Colour; c.Clear = p.Clear; Lay(c, dice, mid, body, i); } return; }
        int most = Math.Clamp(may.Count / 3, 1, 9); may.Sort((x, y) => parts[y].Half.Length.CompareTo(parts[x].Half.Length)); for (int k = 0; k < most; k++) { int i = may[(int)(dice.Next() * dice.Next() * may.Count) % may.Count]; may.Remove(i); Lay(parts[i], dice, mid, body, k); if (may.Count == 0) break; }
        var stands = new List<Part>(); foreach (var p in parts) if (p.Joint.Kind != Hold.Loose || p.Parent < 0) stands.Add(p); Turn(stands, P(mid.X, body.Low.Y, mid.Z), 0, 0.06f, 0.11f); float low = new Body(stands).Low.Y - body.Low.Y; Raise(stands, P(0, -low, 0));
    }
    /// <summary>A part that came off lies on the ground beside the rest, on its flattest side.</summary>
    static void Lay(Part p, Dice dice, V mid, Body body, int k)
    {
        V h = p.Half; float turn = dice.Range(0, Tau); Pose q = h.X <= h.Y && h.X <= h.Z ? Pose.To(V.Zero, turn, 0, Pi / 2) : h.Z <= h.X && h.Z <= h.Y ? Pose.To(V.Zero, turn, Pi / 2) : Pose.To(V.Zero, turn); float high = MathF.Min(h.X, MathF.Min(h.Y, h.Z)), a = 0.7f + k * 2.4f, r = 0.5f * MathF.Max(body.Size.X, body.Size.Z) + dice.Range(0.35f, 0.8f) * h.Length; V to = P(mid.X + r * Cos(a), body.Low.Y + high, mid.Z + r * Sin(a)); p.Pose = q with { At = to - q.Way(p.Middle) }; p.Joint = new(Hold.Loose, to, V.Up, 0, 0, 0);
    }
    void Face(Bench b, Body body, string mood)
    {
        float r = 0.105f * MathF.Min(1.1f * MathF.Max(body.Size.X, 0.5f * body.Size.Y), 1.4f * MathF.Max(body.Size.Y, 0.4f * body.Size.X)); V mid = body.Mid; float y = body.Low.Y + 0.66f * body.Size.Y; var middle = body.Side(V.Ahead, mid.X, y, mid.Z); y = middle.Y; float front = middle.Z; foreach (int x in new[] { -1, 1 }) front = MathF.Max(front - 0.6f * r, body.Hit(P(mid.X + x * 1.25f * r, y, body.High.Z + 1), -V.Ahead)?.Z ?? front - 0.6f * r) is var f && f > front - 0.8f * r ? MathF.Max(front, f) : front;
        foreach (int x in new[] { -1, 1 }) { V e = P(mid.X + x * 1.25f * r, y, front + 0.15f * r); b.Put("eye", "eye", new Turned(Wide.Ball(r, 14), 24), Pose.To(e - P(0, r, 0)), 0xf6f4ee); b.Put("pupil", "eye", new Turned(Wide.Ball((mood == "surprised" ? 0.3f : 0.46f) * r, 10), 18), Pose.To(e + P(-x * 0.18f * r, (mood == "sad" ? -0.15f : 0) * r - 0.46f * r, 0.68f * r)), 0x101014); float tilt = mood switch { "angry" => -0.42f, "sad" => 0.42f, "happy" => 0.16f, _ => 0 } * -x; if (mood is "sleepy") { b.Put("lid", "rubber", new Turned(new[] { (1.08f * r, 0f), (0.98f * r, 0.46f * r), (0.7f * r, 0.8f * r), (0f, 1.07f * r) }, 24), Pose.To(e - P(0, 0.12f * r, 0), 0, 0.25f), 0x8a6a9a); } else b.Put("brow", "hair", new Box(P(1.9f * r, 0.34f * r, 0.4f * r), 0.1f * r), Pose.To(e + P(0, (mood == "surprised" ? 1.6f : mood == "angry" ? 0.95f : 1.25f) * r, 0.62f * r), 0, 0, tilt), 0x1c1612); }
        float way = mood switch { "happy" => 1, "angry" or "sad" => -1, _ => 0 }, my = y - 1.75f * r; var mouth = new V[13]; for (int i = 0; i < 13; i++) { float t = i / 6f - 1; mouth[i] = mood == "surprised" ? P(mid.X + 0.45f * r * Cos(i * Tau / 13), my + 0.55f * r * Sin(i * Tau / 13), 0) : P(mid.X + 1.35f * r * t, my + way * 0.62f * r * (t * t - 0.5f), 0); } for (int i = 0; i < 13; i++) { var h = body.Hit(mouth[i] with { Z = body.High.Z + 1 }, -V.Ahead); mouth[i] = mouth[i] with { Z = MathF.Max(h?.Z ?? front, front - 0.5f * r) + 0.05f * r }; } b.Put("mouth", "rubber", new Pipe(mouth, 0.13f * r, 10, mood == "surprised"), Pose.Origin, 0x2a1014);
    }
    /// <summary>What is not of the main colour is gilded, and golden studs run in rows over the rest.</summary>
    void Adorn(Bench b, uint main, Body body)
    {
        var parts = b.Thing.Parts; var gold = Stuffs.Of("gold"); foreach (var p in parts) if (!Kin(p.Colour, main) && p.Stuff.Name is not ("glass" or "light" or "rubber" or "eye" or "water") && p.Shape is not Life.Flesh.Cut && p.Half.Length < 0.3f * body.Long) { p.Stuff = gold; p.Colour = 0xd8a038; p.Shape.Wall = MathF.Max(p.Shape.Wall, 0.001f); }
        float r = 0.013f * body.Long; var l = new List<(Pose, float)>(); var had = new List<V>(); foreach (var (at, n) in body.Spots(500, new Dice(b.Thing.Seed + 6))) { bool near = false; foreach (var q in had) if ((q - at).Length < 5.5f * r) { near = true; break; } if (near) continue; had.Add(at); l.Add((Pose.Along(at - n * (0.3f * r), at + n * (0.3f * r)), 1)); if (had.Count > 130) break; } b.Put("studs", "gold", new Many(new Turned(new[] { (1.25f * r, -0.3f * r), (r, 0.3f * r), (0.5f * r, 0.75f * r), (0f, 0.9f * r) }, 10), l, 1), Pose.Origin, 0xe8b448);
    }
    void Spike(Bench b, Body body) { float l = 0.085f * body.Long; var o = new List<(Pose, float)>(); var had = new List<V>(); foreach (var (at, n) in body.Spots(700, new Dice(b.Thing.Seed + 3))) { bool near = n.Y < -0.6f; foreach (var q in had) if ((q - at).Length < 0.8f * l) { near = true; break; } if (near) continue; had.Add(at); o.Add((Pose.Along(at - n * (0.1f * l), at + n * (0.9f * l)), 1)); if (had.Count >= 170) break; } b.Put("spikes", "horn", new Many(new Turned(new[] { (0.17f * l, -0.5f * l), (0.1f * l, 0f), (0f, 0.5f * l) }, 8), o, 1), Pose.Origin, 0xd8cfbc); }
    void Crown(Bench b, Body body)
    {
        float top = body.High.Y, sx = 0, sz = 0; int n = 0; V lo = new(1e9f, 0, 1e9f), hi = new(-1e9f, 0, -1e9f); foreach (var q in body.M.At) if (q.Y > top - 0.05f * body.Size.Y) { sx += q.X; sz += q.Z; n++; lo = V.Least(lo, q); hi = V.Most(hi, q); } V at = P(sx / n, top, sz / n); if (body.Hit(P(at.X, top + 1, at.Z), -V.Up) is { } h && h.Y > top - 0.15f * body.Size.Y) at = h; float r = Math.Clamp(0.3f * MathF.Min(hi.X - lo.X, hi.Z - lo.Z), 0.07f * body.Long, 0.15f * body.Long); var pose = Pose.To(at - P(0, 0.06f * r, 0), 0, -0.05f, 0.12f);
        if (Royal && !Hat) { b.Put("crown", "gold", new Shell(Shell.Grid(80, 5, (u, v) => { float a = -u * Tau, up = v * (0.62f + 0.5f * MathF.Abs(1 - 2 * (u * 8 - MathF.Floor(u * 8)))) * r, q = r * (1 + 0.13f * v); return P(q * Cos(a), up, q * Sin(a)); }), 0.05f * r), pose, 0xe0a83a); b.Put("cap", "cloth", new Turned(new[] { (0.95f * r, 0.04f * r), (0.93f * r, 0.4f * r), (0.6f * r, 0.75f * r), (0f, 0.82f * r) }, 28), pose, 0x7a1230); b.Put("band", "gold", new Turned(new[] { (1.02f * r, 0f), (1.1f * r, 0.03f * r), (1.1f * r, 0.2f * r), (1.02f * r, 0.23f * r) }, 40), pose, 0xc8902a); for (int i = 0; i < 8; i++) { float a = -i * Tau / 8; b.Put("jewel", "jewel", new Turned(Wide.Ball(0.085f * r, 8), 12), pose.Then(Pose.To(P(1.13f * r * Cos(a), 1.12f * r - 0.085f * r, 1.13f * r * Sin(a)))), i % 2 == 0 ? 0xc02040u : 0x2048c0u); } return; }
        b.Put("brim", "cloth", new Turned(new[] { (0.7f * r, 0f), (1.55f * r, 0.05f * r), (1.62f * r, 0.14f * r), (1.5f * r, 0.12f * r), (0.9f * r, 0.08f * r), (0f, 0.08f * r) }, 36), pose, 0x1a1a1e); b.Put("crown", "cloth", new Turned(new[] { (0.93f * r, 0.06f * r), (0.9f * r, 0.9f * r), (1.02f * r, 1.55f * r), (0.98f * r, 1.6f * r), (0f, 1.6f * r) }, 36), pose, 0x1a1a1e); b.Put("band", "cloth", new Turned(new[] { (0.955f * r, 0.1f * r), (0.95f * r, 0.42f * r), (0.9f * r, 0.42f * r) }, 36), pose, 0xb8241c);
    }
    void Wing(Bench b, Body body)
    {
        float L = 0.55f * body.Long; float y = body.Low.Y + 0.68f * body.Size.Y, z = body.Mid.Z - 0.02f * body.Size.Z; foreach (int x in new[] { -1, 1 })
        {
            V root = body.Side(P(x, 0, 0), body.Mid.X, y, z); V way = P(x * Cos(0.45f), Sin(0.45f), 0), back = -V.Ahead, up = V.Cross(way, back) * x; if (up.Y < 0) up = -up; var arm = b.Put("wing arm", "feather", new Pipe(new[] { root - way * (0.05f * L), root + way * (0.35f * L) + V.Ahead * (0.1f * L), root + way * (0.72f * L) + V.Ahead * (0.03f * L) }, 0.05f * L, 10, end: 0.025f * L), Pose.Origin, 0xf2efe6); b.On(arm);
            for (int row = 0; row < 3; row++) { int n = row == 0 ? 9 : 7; for (int i = 0; i < n; i++) { float t = i / (n - 1f), a = Pi / 2 * (1 - t) * 0.98f + 0.06f, l = L * (row == 0 ? 0.38f + 0.3f * t : row == 1 ? 0.27f + 0.17f * t : 0.17f + 0.08f * t), w = l * (row == 0 ? 0.14f : 0.18f); V dir = (way * Cos(a) + back * Sin(a)).Unit, from = root + way * (0.7f * L * t) + V.Ahead * ((0.09f - 0.08f * t) * L) + up * ((0.012f + 0.013f * row) * L), n2 = V.Cross(dir, V.Cross(up, dir)).Unit, side = V.Cross(dir, n2); var pose = new Pose(side, dir, V.Cross(side, dir), from); b.Put("feather", "feather", new Slab(new[] { (-0.35f * w, 0f), (0.35f * w, 0f), (w, 0.45f * l), (0.85f * w, 0.8f * l), (0.3f * w, l), (-0.3f * w, l), (-0.85f * w, 0.8f * l), (-w, 0.45f * l) }, 0.011f * L, 0.003f * L), pose, row == 0 ? 0xe2ddd0u : row == 1 ? 0xf0ede4u : 0xfaf8f2u); } }
            b.On(b.Thing.Parts[Largest(b.Thing.Parts)]);
        }
    }
    void Limbs(Bench b, Body body)
    {
        var parts = b.Thing.Parts; V s = body.Size, m = body.Mid; float wide = MathF.Max(s.X, s.Z), h = Math.Clamp(0.62f * s.Y, 0.28f * wide, 0.7f * wide + 0.1f * s.Y), r = 0.1f * h; bool four = MathF.Max(s.X, s.Z) > 1.7f * MathF.Min(s.X, s.Z) || wide > 1.8f * s.Y; Raise(parts, P(0, h, 0)); const uint c = 0xe8962c; var at = new List<(float X, float Z)>(); foreach (int x in new[] { -1, 1 }) if (four) foreach (int z in new[] { -1, 1 }) at.Add((m.X + x * 0.3f * s.X, m.Z + z * 0.32f * s.Z)); else at.Add((m.X + x * 0.24f * s.X, m.Z));
        foreach (var (x, z) in at) { float y0 = body.Hit(P(x, body.Low.Y - 1, z), V.Up)?.Y + h ?? h + body.Low.Y + 0.1f * s.Y; V hip = P(x, y0 + 0.4f * r, z), knee = P(x, body.Low.Y + 0.52f * h, z + 0.16f * h), foot = P(x, body.Low.Y + 0.5f * r, z - 0.03f * h); b.Put("leg", "hide", new Blob(new[] { new Blob.Bone(hip, knee, 1.6f * r, 0.85f * r, 0, P(1, 1, 1), 0.6f), new Blob.Bone(knee, foot, 0.8f * r, 0.62f * r, 0, P(1, 1, 1), 0.6f), new Blob.Bone(foot, foot + P(0, -0.1f * r, 2.6f * r), 0.62f * r, 0.36f * r, 0, P(1, 1, 1), 0.5f), new Blob.Bone(foot, foot + P(1.5f * r, -0.1f * r, 2.1f * r), 0.6f * r, 0.34f * r, 0, P(1, 1, 1), 0.5f), new Blob.Bone(foot, foot + P(-1.5f * r, -0.1f * r, 2.1f * r), 0.6f * r, 0.34f * r, 0, P(1, 1, 1), 0.5f), new Blob.Bone(foot, foot + P(0, -0.1f * r, -1.5f * r), 0.55f * r, 0.3f * r, 0, P(1, 1, 1), 0.5f) }, 34), Pose.Origin, c); }
    }
    void Roll(Bench b, Body body)
    {
        var parts = b.Thing.Parts; V s = body.Size; float r = Math.Clamp(0.13f * MathF.Max(s.X, s.Z), 0.05f * s.Y, 0.22f * MathF.Max(s.X, s.Z)), w = 0.42f * r; V lo = new(1e9f, 0, 1e9f), hi = new(-1e9f, 0, -1e9f); foreach (var q in body.M.At) if (q.Y < body.Low.Y + 0.12f * s.Y) { lo = V.Least(lo, q); hi = V.Most(hi, q); } V mid = P((lo.X + hi.X) / 2, 0, (lo.Z + hi.Z) / 2); float x = MathF.Max((hi.X - lo.X) / 2, 1.2f * r), z = MathF.Max((hi.Z - lo.Z) / 2, 1.5f * r); Raise(parts, P(0, 1.25f * r, 0)); float y = body.Low.Y + r;
        b.Put("board", "wood", new Box(P(2 * x, 0.26f * r, 2 * z), 0.05f * r), Pose.To(P(mid.X, body.Low.Y + 1.18f * r, mid.Z)), 0x8a5a30); foreach (int e in new[] { -1, 1 }) { V a = P(mid.X, y, mid.Z + e * (z - 0.75f * r)); b.Bar("axle", "steel", a - P(x + 0.7f * w, 0, 0), a + P(x + 0.7f * w, 0, 0), 0.12f * r, 0x6a6e72); foreach (int f in new[] { -1, 1 }) b.Wheel("wheel", a + P(f * (x + 0.6f * w), 0, 0), r, w, 0xc8301c); } b.Thing.Use |= Use.Rolls;
    }
    static void Alight(Bench b, Body body) { var dice = new Dice(b.Thing.Seed + 9); var had = new List<V>(); float h = 0.3f * body.Long; foreach (var (at, o) in body.Spots(160, dice)) { if (o.Y < 0.3f && at.Y < body.Low.Y + 0.7f * body.Size.Y) continue; bool near = false; foreach (var q in had) if (MathF.Abs(q.X - at.X) + MathF.Abs(q.Z - at.Z) < 0.5f * h) near = true; if (near) continue; had.Add(at); float k = h * dice.Range(0.75f, 1.15f); Wide.Flames(b, at - P(0, 0.12f * k, 0), 0.34f * k, k, 5); if (had.Count >= 6) break; } b.Thing.Use |= Use.Lights; }
    void Fill(Bench b, Body body, Phrase f)
    {
        var parts = b.Thing.Parts; V s = body.Size, m = body.Mid; var one = Recipes.Bare(f.Recipe, 3, f.Age, f.Style, f.Wish); var its = new Body(one.Parts); float most = 0.42f * MathF.Min(s.X, s.Z), big = MathF.Max(its.Size.X, MathF.Max(its.Size.Y, its.Size.Z)), k = big > most ? most / big : MathF.Max(1, MathF.Min(0.17f * MathF.Min(s.X, s.Z) / big, 6)); float d = big * k, thick = MathF.Min(its.Size.Y * k, d); int n = Math.Clamp((int)(1.1f * s.X * s.Z / (d * d) * 1.5f), 3, 40); n = Math.Min(n, Math.Max(1, (246 - parts.Count) / Math.Max(1, one.Parts.Count)));
        const int G = 11; var high = new float[G, G]; float x0 = m.X - 0.5f * s.X, z0 = m.Z - 0.5f * s.Z; for (int i = 0; i < G; i++) for (int j = 0; j < G; j++) high[i, j] = body.Hit(P(x0 + (i + 0.5f) / G * s.X, body.High.Y + 1, z0 + (j + 0.5f) / G * s.Z), -V.Up)?.Y ?? 1e9f; var dice = new Dice(b.Thing.Seed + 21);
        for (int c = 0; c < n; c++)
        {   /* each goes where it lies lowest, of some places tried: so a vessel fills from its ground */
            float best = 1e9f, bx = m.X, bz = m.Z; for (int t = 0; t < 24; t++) { float x = m.X + dice.Range(-0.5f, 0.5f) * MathF.Max(0, s.X - 1.15f * d), z = m.Z + dice.Range(-0.5f, 0.5f) * MathF.Max(0, s.Z - 1.15f * d), y = Under(x, z); if (y < best) { best = y; bx = x; bz = z; } } if (best > 1e8f) { if (c > 0) break; best = body.High.Y; } int first = parts.Count; float turn = dice.Range(0, Tau); var got = Include(b, f with { Wish = f.Wish with { On = null, Full = null, With = null } }, V.Zero, turn, k); Raise(parts, P(bx - got.Mid.X, best - got.Low.Y, bz - got.Mid.Z), first); for (int i = 0; i < G; i++) for (int j = 0; j < G; j++) if (Near(i, j, bx, bz)) high[i, j] = best + 0.72f * thick;
        }
        bool Near(int i, int j, float x, float z) { float dx = x0 + (i + 0.5f) / G * s.X - x, dz = z0 + (j + 0.5f) / G * s.Z - z; return dx * dx + dz * dz < 0.2f * d * d + 0.3f * (s.X / G) * (s.Z / G); } float Under(float x, float z) { float y = -1e9f; for (int i = 0; i < G; i++) for (int j = 0; j < G; j++) if (Near(i, j, x, z)) { if (high[i, j] > 1e8f) return 1e9f; y = MathF.Max(y, high[i, j]); } return y < -1e8f ? 1e9f : y; }
    }
}
