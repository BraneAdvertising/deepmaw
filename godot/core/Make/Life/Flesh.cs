using System;

namespace Making.Life;

/// <summary>A slice through a body: two ends of its outline (top and bottom of a trunk, front and back of a leg, the two edges of a wing) and half its thickness across. One draws an animal as its outline seen from the side.</summary>
/// <param name="Low">where between the two ends it is widest</param>
public readonly record struct Ring(V A, V B, float Wide, float Low = 0.5f) { public V Middle => (A + B) * 0.5f; public V Mid(float to) => V.Mix(B, A, to); }

/// <summary>A row of slices with a skin over it. Bones cut it into pieces, each a closed shape of its own; the slices at a cut belong to both, so that nothing gapes when they bend.</summary>
public sealed class Flesh
{
    public readonly Ring[] Rings; readonly V side; readonly int sides, fine; readonly float[] reach; readonly bool turned; public float End0, End1; public Coat? Coat; /* lumps of so many metres height and size: wool */ public (float High, float Size) Bumps;
    /// <param name="side">across the outline: the way in which Wide is measured</param> <param name="fine">slices between two of the given ones</param>
    public Flesh(Ring[] rings, V side, int sides = 16, int fine = 3)
    {
        Rings = rings; this.side = side; this.sides = sides; this.fine = fine; reach = new float[rings.Length]; for (int i = 1; i < rings.Length; i++) reach[i] = reach[i - 1] + (rings[i].Middle - rings[i - 1].Middle).Length;
        float turn = 0; for (int i = 0; i + 1 < rings.Length; i++) turn += V.Dot(V.Cross(rings[i].A - rings[i].B, side), rings[i + 1].Middle - rings[i].Middle); turned = turn < 0;
    }
    public float Length => reach[^1];
    /// <summary>The slice at any place between: 0 the first, 1 the second...</summary>
    public Ring Of(float s)
    {
        int n = Rings.Length, i = Math.Clamp((int)MathF.Floor(s), 0, n - 2); float t = Math.Clamp(s - i, 0, 1); if (t == 0) return Rings[i]; if (t == 1) return Rings[i + 1]; Ring a = Rings[Math.Max(0, i - 1)], b = Rings[i], c = Rings[i + 1], d = Rings[Math.Min(n - 1, i + 2)]; float u = t * t, w = u * t, ka = -0.5f * t + u - 0.5f * w, kb = 1 - 2.5f * u + 1.5f * w, kc = 0.5f * t + 2 * u - 1.5f * w, kd = -0.5f * u + 0.5f * w;
        float lo = MathF.Min(b.Wide, c.Wide), hi = MathF.Max(b.Wide, c.Wide), wide = a.Wide * ka + b.Wide * kb + c.Wide * kc + d.Wide * kd; return new(a.A * ka + b.A * kb + c.A * kc + d.A * kd, a.B * ka + b.B * kb + c.B * kc + d.B * kd, Math.Clamp(wide, 0.92f * lo, 1.08f * hi), b.Low + (c.Low - b.Low) * t);
    }
    V Side(in Ring r) { V u = r.A - r.B; float l = V.Dot(u, u); return l < 1e-12f ? side : (side - u * (V.Dot(side, u) / l)).Unit; }
    internal V Across(in Ring r) => Side(r);
    /// <summary>A place on the skin: s along, a round (0 at end A, a quarter turn towards the side).</summary>
    public V At(float s, float a) { var r = Of(s); return On(r, Side(r), a); }
    static V On(in Ring r, V side, float a) { float c = MathF.Cos(a), z = MathF.Sin(a); V mid = V.Mix(r.B, r.A, r.Low); return mid + ((c > 0 ? r.A : r.B) - mid) * MathF.Abs(c) + side * (r.Wide * z); }
    public V Normal(float s, float a) { float e = 0.02f; V along = At(MathF.Min(Rings.Length - 1, s + e), a) - At(MathF.Max(0, s - e), a), round = At(s, a + e) - At(s, a - e); V n = V.Cross(round, along); return (turned ? -n : n).Unit; }
    public float Along(float s) { int i = Math.Clamp((int)s, 0, Rings.Length - 2); return reach[i] + (reach[i + 1] - reach[i]) * (s - i); }
    /// <summary>The way out of the slice, towards the last one.</summary>
    public V Way(float s) { var r = Of(s); V n = V.Cross(r.A - r.B, Side(r)).Unit; return turned ? -n : n; }

    /// <summary>Pushes a point of the skin out by its lump, and turns the way it shines.</summary>
    void Lump(ref V p, ref V n)
    {
        var (h, s) = Bumps; if (h <= 0) return; float H(V q) { V u = q * (1 / s); float a = Making.Life.Coat.Noise(u, 91), c = Making.Life.Coat.Noise(u * 2.1f, 92); a = 1 - MathF.Abs(2 * a - 1); c = 1 - MathF.Abs(2 * c - 1); return h * (0.7f * a * a + 0.3f * c); }
        float e = 0.15f * s, m = H(p); V g = new V(H(p + new V(e, 0, 0)) - m, H(p + new V(0, e, 0)) - m, H(p + new V(0, 0, e)) - m) * (1 / e); g -= n * V.Dot(g, n); p += n * m; n = (n - g * 0.8f).Unit;
    }
    /// <summary>The piece from one slice to another.</summary>
    public Shape Piece(int from, int to) => new Cut(this, from, to);
    /// <summary>The same body in another coat, for one part of it: "a pink mane".</summary>
    internal Flesh Twin(Coat coat) { var f = (Flesh)MemberwiseClone(); f.Coat = coat; return f; }
    /// <summary>A shape cut from a body: a wish for another colour reaches the coat through it.</summary>
    internal sealed class Cut : Shape
    {
        internal Flesh Of => f; internal Cut Dyed(Flesh other) => new(other, from, to) { Wall = Wall }; internal int From => from; internal int To => to;
        readonly Flesh f; readonly int from, to; readonly V half, middle;
        public Cut(Flesh f, int from, int to) { this.f = f; this.from = from; this.to = to; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; for (int k = 0; k <= 2 * (to - from); k++) for (int i = 0; i < 12; i++) { V p = f.At(from + 0.5f * k, i * MathF.Tau / 12); lo = V.Least(lo, p); hi = V.Most(hi, p); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
        public override (V, V) Bounds => (half, middle);
        public override void Draw(Mesh m, int level)
        {
            bool thin = f.sides <= 6; /* a lock, a feather */ int n = level == 0 ? f.sides : thin ? Math.Min(4, f.sides) : level == 1 ? Math.Max(6, f.sides / 2) : Math.Max(4, f.sides / 4), sub = level == 0 ? f.fine : 1, rows = (to - from) * sub, skip = level == 2 && thin ? rows > 5 ? 4 : 2 : (level == 2 || thin) && level > 0 && rows > 2 ? 2 : 1; int[] last = null; var ring = new V[n + 1];
            for (int k = 0; k <= rows; k = k == rows ? rows + 1 : Math.Min(rows, k + skip))
            {
                float s = from + k / (float)sub, e = 0.02f; Ring here = f.Of(s), next = f.Of(MathF.Min(f.Rings.Length - 1, s + e)), prev = f.Of(MathF.Max(0, s - e)); V sh = f.Side(here), sn = f.Side(next), sp = f.Side(prev); var now = new int[n + 1]; for (int i = 0; i <= n; i++) { float a = (i == n ? 0 : i) * MathF.Tau / n; V p = On(here, sh, a), q = V.Cross(On(here, sh, a + e) - On(here, sh, a - e), On(next, sn, a) - On(prev, sp, a)); q = (f.turned ? -q : q).Unit; f.Lump(ref p, ref q); now[i] = Put(p, q, s, a); ring[i] = p; }
                if (last != null) for (int i = 0; i < n; i++) if (f.turned) m.Four(last[i], last[i + 1], now[i + 1], now[i]); else m.Four(last[i], now[i], now[i + 1], last[i + 1]);
                if (k == 0 || k == rows) { V way = f.Way(s); if (k == 0) way = -way; V mid = V.Zero; for (int i = 0; i < n; i++) mid += ring[i]; mid *= 1f / n; int c = Put(mid, way, s, 0), first = 0; for (int i = 0; i <= n; i++) { int id = Put(ring[i], way, s, i * MathF.Tau / n); if (i == 0) first = id; } for (int i = 0; i < n; i++) if (k == 0 != f.turned) m.Three(c, first + i, first + i + 1); else m.Three(c, first + i + 1, first + i); }
                last = now;
            }
            int Put(V p, V q, float s, float a) { int id = m.Point(p, q); if (f.Coat is Coat c) { float t = f.Along(s); var (one, two, mark) = c.Look(p, q, f.End0 + (f.End1 - f.End0) * t / MathF.Max(1e-6f, f.Length), t, a > MathF.PI ? a - MathF.Tau : a); m.Colour[id] = one; if (c.Pattern is not (Pattern.Plain or Pattern.Shades)) m.Print[id] = Making.Life.Coat.Packed(two, mark); } return id; }
        }
    }
}
