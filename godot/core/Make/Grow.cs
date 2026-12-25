using System;

namespace Making;

/// <summary>
/// How a thing builds itself before one's eyes: its parts rise out of the ground in a ring round it, swirl inwards and up and shoot into their places, each faster than the one before; when the last one sits, the whole gives a little and stands.
/// First comes what stands on the ground, then what is held by it, joint by joint; of those that are as far out the lower one first. Read off the structure, so it needs nothing from the recipe.
/// </summary>
public sealed class Grow
{
    /// <summary>Seconds until the last part is in its place, and until the whole stands still.</summary>
    public readonly float Lasts, Whole; public readonly Thing Thing; public readonly float[] Starts, Flies; readonly V[] home; readonly float[] way, off, large; readonly V foot; readonly float ring; const float Turns = 2.4f;
    public Grow(Thing t, float lasts = 0.4f)
    {
        Thing = t; Lasts = lasts; Whole = 1.4f * lasts; int n = t.Parts.Count; Starts = new float[n]; Flies = new float[n]; home = new V[n]; way = new float[n]; off = new float[n]; large = new float[n]; var deep = new int[n]; for (int i = 0; i < n; i++) { int k = i, d = 0; while (t.Parts[k].Parent >= 0 && d < n) { k = t.Parts[k].Parent; d++; } deep[i] = d; }
        var order = new int[n]; for (int i = 0; i < n; i++) { order[i] = i; var p = t.Parts[i]; home[i] = p.Pose.Place(p.Middle); } Array.Sort(order, (a, b) => deep[a] != deep[b] ? deep[a] - deep[b] : home[a].Y != home[b].Y ? home[a].Y.CompareTo(home[b].Y) : a - b);
        for (int k = 0; k < n; k++) { float u = n == 1 ? 1 : k / (n - 1f), lands = lasts * (0.5f + 0.5f * MathF.Pow(u, 0.6f)); Flies[order[k]] = lasts * (0.5f - 0.14f * u); Starts[order[k]] = MathF.Max(0, lands - Flies[order[k]]); }   // they land closer and closer after one another
        foot = new V((t.Low.X + t.High.X) / 2, t.Low.Y, (t.Low.Z + t.High.Z) / 2); ring = 0.5f * MathF.Max(t.Size.X, t.Size.Z) + 0.16f * t.Size.Length; for (int i = 0; i < n; i++) { V o = home[i] - foot; off[i] = MathF.Sqrt(o.X * o.X + o.Z * o.Z); large[i] = Math.Clamp(1.3f * t.Parts[i].Half.Length / MathF.Max(1e-4f, 0.5f * t.Size.Length) - 0.25f, 0, 1); way[i] = off[i] > 0.02f * t.Size.Length ? MathF.Atan2(o.X, o.Z) : i * 2.4f; }
    }
    /// <summary>Of a part, so many seconds after the beginning: its size (0: not there yet), how far it is turned about the upright, its middle, and how far from its place it still is. Every point p stands at Home + Turn * (p - Home) * Size + Shift.</summary>
    public (float Size, float Turn, V Home, V Shift) Now(int part, float t)
    {
        V h = home[part]; float u = Math.Clamp((t - Starts[part]) / Flies[part], 0, 1); if (t >= Starts[part] + Flies[part] || u >= 1) return (1, 0, h, V.Zero); if (u <= 0) return (0, 0, h, V.Zero); float e = u * u * (0.35f + 0.65f * u), left = 1 - e, big = large[part] /* the large ones rise out of the ground where they stand, the small ones swirl */, turns = Turns * (1 - 0.88f * big), a = way[part] - turns * left, r = off[part] + (ring - off[part]) * left * (1 - big), from = foot.Y - big * Thing.Parts[part].Half.Y, s = MathF.Min(1, u / 0.45f); s = s * s * (3 - 2 * s);
        return (s, -turns * left, h, new V(foot.X + MathF.Sin(a) * r, from + (h.Y - from) * e + 0.10f * (1 - big) * Thing.Size.Y * MathF.Sin(u * MathF.PI), foot.Z + MathF.Cos(a) * r) - new V(foot.X + MathF.Sin(way[part]) * off[part], h.Y, foot.Z + MathF.Cos(way[part]) * off[part]));
    }
    /// <summary>How the whole gives once all of it is there: its height, 1 at the end.</summary>
    public float Settles(float t) { float u = (t - Lasts) / (Whole - Lasts); return u <= 0 || u >= 1 ? 1 : 1 - 0.045f * MathF.Sin(u * 2 * MathF.PI) * (1 - u); }
}
