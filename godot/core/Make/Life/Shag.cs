using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>Long hair that one sees as hair: some hundred fine blades that lie along the body, back over the trunk and the head, down along the legs, and stand off a little, so that the outline is no smooth one. How long follows from the hair of the coat; who has short hair (horse, elephant) gets none.</summary>
public static class Shag
{
    /// <param name="much">how many, 1 is usual</param>
    public static void Lay(Body o, Flesh head, int headOn, string stuff, float much, bool ape)
    {
        var t = o.B.Thing; if (much <= 0 || stuff != "fur") return; Flesh f = null; foreach (var q in t.Parts) if (q.Shape is Flesh.Cut c && (c.Of.Rings.Length > (f?.Rings.Length ?? 3)) && c.Of != head && q.Stuff.Name == stuff && (o.Beast.Roles[t.Parts.IndexOf(q)] & Role.Carries) != 0) f = c.Of; if (f == null) return;
        float hair = o.Coat.Hair * o.K, whole = f.Length; if (hair < 0.0125f * whole) return; float l = Math.Clamp((ape ? 3.4f : 1.9f) * hair, 0.045f * whole, (ape ? 0.16f : 0.075f) * whole), wide = (ape ? 0.055f : 0.045f) * l + 0.0022f * whole; var by = new Dictionary<int, Blades>(); var order = new List<int>(); var dice = o.Dice; uint own = o.Coat.Back;
        int Bone(Flesh of, float s) { int who = -1; for (int i = 0; i < t.Parts.Count; i++) if (t.Parts[i].Shape is Flesh.Cut c && c.Of == of && s >= c.From) who = i; return who; }
        void Tuft(Flesh of, float s, float a, V way, float long_, float w, bool tip = false)
        {
            s = Math.Clamp(s, 0.05f, of.Rings.Length - 1.05f); V at = of.At(s, a), n = of.Normal(s, a); V d = (way - n * V.Dot(way, n)).Unit; if (d.Length < 0.5f) return; float q = long_ * dice.Range(0.75f, 1.25f); V side = V.Cross(d, n) * (q * dice.Range(-0.14f, 0.14f)); int on = Bone(of, s); if (on < 0) return; if (!by.TryGetValue(on, out var lot)) { by[on] = lot = new Blades(); order.Add(on); }
            uint c = (of.Coat ?? o.Coat).Look(at, n, 0.3f, of.Along(s), a) is var (ground, second, mark) && mark > 0.1f ? second : ground; float k = dice.Range(0.88f, 1.12f); lot.Add(at - n * (0.03f * q), at + d * (0.5f * q) + n * (0.09f * q) + side * 0.4f, at + d * q + n * (0.13f * q) + side - V.Up * (0.08f * q), n, w * dice.Range(0.7f, 1.3f), Coat.Shade(c, 0.86f * k), Coat.Shade(c, 1.12f * k));
        }
        V Along(Flesh of, float s) { V w = of.Way(s); return -w; }   /* towards the first slice: the tail */
        int rows = Math.Clamp((int)(whole / (0.36f * l)), 9, ape ? 22 : 17), round = Math.Clamp((int)((ape ? 22 : 18) * much), 14, 32) /* every blade is taken from the net of the skin, and thin ankles need that */; float last = f.Rings.Length - 1.2f; for (int i = 0; i < rows; i++) for (int k = 0; k < round; k++) { float a = ((k + 0.5f * (i % 2) + dice.Range(-0.2f, 0.2f)) / (round - 0.5f) * 2 - 1) * 2.5f, s = 0.35f + (last - 0.35f) * (i + dice.Range(-0.25f, 0.25f) + 0.5f) / rows; Tuft(f, s, a, Along(f, s) + new V(0, -0.55f * MathF.Abs(MathF.Sin(a)), 0), l, wide); }
        if (head != null) { int hr = ape ? 7 : 3; float to = ape ? 2.7f : 1.4f; for (int i = 0; i < hr; i++) for (int k = 0; k < round; k++) { float a = ((k + 0.5f * (i % 2)) / (round - 0.5f) * 2 - 1) * 2.7f, s = 0.2f + (to - 0.2f) * i / (hr - 1f) + dice.Range(-0.12f, 0.12f); Tuft(head, s, a, Along(head, s) + new V(0, -0.7f * MathF.Abs(MathF.Sin(a)), 0), (ape ? 0.62f : 0.5f) * l, 0.72f * wide); } }
        foreach (var g in o.Beast.Legs)
        {
            if (!ape || g.Sprawl || t.Parts[g.Bones[0]].Shape is not Flesh.Cut c0 || t.Parts[g.Bones[1]].Shape is not Flesh.Cut c1) continue; var q = c0.Of; float s0 = c0.From + 0.45f, s1 = c1.To - (ape ? 0.15f : 0.9f); int n = Math.Clamp((int)(3 * (q.Along(s1) - q.Along(s0)) / l) + 1, 5, 8); for (int i = 0; i < n; i++) for (int k = 0; k < 7; k++) { float s = s0 + (s1 - s0) * (i + 0.25f + 0.5f * (k & 1)) / n, a = 0.6f + 0.52f * k + dice.Range(-0.2f, 0.2f); Tuft(q, s, a, new V(0, -1, -0.35f), 0.72f * l * (1 - 0.35f * i / n), 0.72f * wide); }
        }
        foreach (int on in order) o.Fix("shag", stuff, by[on], on, o.Beast.Joint[on], Role.Covers, own);
    }

    /// <summary>Blades that grow out of a skin and shine as it does there, so that they are seen where they stand off and at the outline and nowhere as a thing of their own. Three triangles each; half of them from farther off, none far away.</summary>
    internal sealed class Blades : Shape
    {
        public Blades() { Wall = 0.0002f; } /* thin sheets, like leaves: hair weighs next to nothing */
        readonly List<(V A, V B, V C, V N, float Wide, uint Root, uint Tip)> all = new(); V lo = new(1e9f, 1e9f, 1e9f), hi = new(-1e9f, -1e9f, -1e9f);
        public void Add(V a, V b, V c, V n, float wide, uint root, uint tip) { all.Add((a, b, c, n, wide, root, tip)); foreach (V p in new[] { a, b, c }) { lo = V.Least(lo, p); hi = V.Most(hi, p); } }
        public override (V, V) Bounds => ((hi - lo) * 0.5f, (hi + lo) * 0.5f);
        public override void Draw(Mesh m, int level)
        {
            if (level > 1) return; uint was = m.Tint; for (int i = 0; i < all.Count; i += level * 2 + 1)
            {
                var (a, b, c, n, w, root, tip) = all[i]; if (level > 0) w *= 1.8f; V s = V.Cross(c - a, n).Unit; m.Tint = root; int o = m.Point(a - s * (0.7f * w), n); m.Point(a + s * (0.7f * w), n); m.Tint = Coat.Blend(root, tip, 0.5f); m.Point(b - s * w, n); m.Point(b + s * w, n); m.Tint = tip; int e = m.Point(c, n);
                void T(int x, int y, int z) { if (V.Dot(V.Cross(m.At[z] - m.At[x], m.At[y] - m.At[x]), n) >= 0) m.Three(x, y, z); else m.Three(x, z, y); } T(o, o + 1, o + 3); T(o, o + 3, o + 2); T(o + 2, o + 3, e);
            }
            m.Tint = was;
        }
    }
}
