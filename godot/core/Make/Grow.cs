using System;

namespace Making;

/// <summary>How a thing builds itself before one's eyes: first what stands on the ground, then what is held by it, joint by joint; of those that are as far out the lower one first. Every part comes from a little way off to its place at its joint, and is a touch too large for a moment. Read off the structure, so it needs nothing from the recipe.</summary>
public sealed class Grow
{
    public readonly Thing Thing; public readonly float Lasts; public readonly float[] Starts; readonly V[] from, off; readonly float each;
    public Grow(Thing t, float lasts = 0.4f)
    {
        Thing = t; Lasts = lasts; int n = t.Parts.Count; Starts = new float[n]; from = new V[n]; off = new V[n]; each = 0.38f * lasts; var deep = new int[n]; for (int i = 0; i < n; i++) { int k = i, d = 0; while (t.Parts[k].Parent >= 0 && d < n) { k = t.Parts[k].Parent; d++; } deep[i] = d; }
        var order = new int[n]; var high = new float[n]; for (int i = 0; i < n; i++) { order[i] = i; var p = t.Parts[i]; high[i] = p.Pose.Place(p.Middle).Y; } Array.Sort(order, (a, b) => deep[a] != deep[b] ? deep[a] - deep[b] : high[a] != high[b] ? high[a].CompareTo(high[b]) : a - b); for (int k = 0; k < n; k++) Starts[order[k]] = n == 1 ? 0 : (lasts - each) * MathF.Pow(k / (n - 1f), 0.8f); /* many small parts at the end hurry */
        for (int i = 0; i < n; i++) { var p = t.Parts[i]; V mid = p.Pose.Place(p.Middle); from[i] = p.Parent >= 0 ? p.Joint.At : new V(mid.X, mid.Y - p.Half.Y, mid.Z); V o = mid - from[i]; if (o.Length > 1e-5f) o = o.Unit; off[i] = (o + V.Up * 0.35f) * (0.22f * MathF.Min(MathF.Max(0.05f, t.Size.Length), 6 * p.Half.Length)); }
    }
    /// <summary>Of a part, so many seconds after the beginning: its size about its joint (0: not there yet), and how far from its place it still is. In place of every point p stands Joint + (p - Joint) * Size + Shift.</summary>
    public (float Size, V Joint, V Shift) Now(int part, float t) { float u = Math.Clamp((t - Starts[part]) / each, 0, 1), w = u - 1; if (u >= 1) return (1, from[part], V.Zero); const float over = 1.35f; float e = u <= 0 ? 0 : 1 + (over + 1) * w * w * w + over * w * w; return (MathF.Max(0, e), from[part], off[part] * ((1 - u) * (1 - u))); }
}
