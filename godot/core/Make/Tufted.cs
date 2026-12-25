using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Any shape with blades standing out of its skin: hair, stalks of straw. One knows such a stuff by its outline first. The blades have no volume.</summary>
public sealed class Tufted : Shape
{
    public readonly Shape Inner; readonly int count; readonly float length, wide, lean, wild; readonly uint seed;
    /// <param name="lean">how far they hang down</param> <param name="wild">how much each goes its own way</param>
    public Tufted(Shape inner, int count, float length, float wide, float lean, float wild, uint seed) { Inner = inner; this.count = count; this.length = length; this.wide = wide; this.lean = lean; this.wild = wild; this.seed = seed; Wall = inner.Wall; }
    public override (V, V) Bounds => Inner.Bounds;
    public override void Draw(Mesh m, int level)
    {
        int from = m.Index.Count; Inner.Wall = Wall; Inner.Draw(m, level); int to = m.Index.Count; if (level == 2 || to == from) return; var sum = new List<float>(); float all = 0; for (int i = from; i < to; i += 3) { V a = m.At[m.Index[i]]; all += V.Cross(m.At[m.Index[i + 1]] - a, m.At[m.Index[i + 2]] - a).Length; sum.Add(all); } if (all <= 0) return;
        var inner = new Mesh(); inner.Begin(Pose.Origin, 0, 0, 0, 0); Inner.Draw(inner, level); if (inner.Index.Count != to - from) return;   // the same triangles in the part's own numbers
        var g = new Dice(seed); int n = level == 0 ? count : count * 2 / 5; float w = level == 0 ? wide : wide * 1.7f; uint own = m.Tint; for (int k = 0; k < n; k++)
        {
            float at = g.Next() * all; int lo = 0, hi = sum.Count - 1; while (lo < hi) { int mid = (lo + hi) / 2; if (sum[mid] < at) lo = mid + 1; else hi = mid; } int t = lo * 3; float u = g.Next(), v = g.Next(); if (u + v > 1) (u, v) = (1 - u, 1 - v); int x = inner.Index[t], y = inner.Index[t + 1], z = inner.Index[t + 2]; V p = inner.At[x] + (inner.At[y] - inner.At[x]) * u + (inner.At[z] - inner.At[x]) * v, o = (inner.Normal[x] + inner.Normal[y] + inner.Normal[z]).Unit;
            V d = (o + new V(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)) * wild - V.Up * lean).Unit, side = V.Cross(d, o); side = side.Length < 0.05f ? V.Cross(d, V.Right).Unit : side.Unit; float l = length * g.Range(0.55f, 1.15f); V bent = d - V.Up * (0.5f * lean); m.Tint = Wish.Shade(own, g.Range(0.55f, 1)); int a = m.Point(p - side * w, o), b = m.Point(p + side * w, o); m.Tint = own; int c = m.Point(p + bent.Unit * l, V.Mix(o, d, 0.5f).Unit); m.Three(a, b, c); m.Three(a, c, b);
        }
        m.Tint = own;
    }
}
