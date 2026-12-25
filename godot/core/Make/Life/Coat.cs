using System;

namespace Making.Life;

public enum Pattern : byte { /* one colour */ Plain, /* few large fields: cow */ Fields, /* lighter and darker places that run into each other: bear */ Shades, /* cells with pale seams: giraffe */ Cells, /* bands round the body: tabby */ Stripes, /* saddles along the back: snake */ Saddles, /* clear bands round body and legs: zebra */ Bands, /* dark spots */ Spots, /* rows of plates */ Plates, /* furrows along the throat: whale */ Furrows, /* dark back, pale front, for one who stands upright */ Upright }

/// <summary>A skin as numbers: colours, a pattern and how it lies. The colour of any place of the body at rest follows from them alone, so a mesh can carry it in its points and a surface program could work it out for each pixel.</summary>
/// <param name="Belly">colour below; the back runs over into it</param> <param name="Ends">colour of feet, muzzle and tip of tail</param> <param name="Size">metres of one field, stripe or cell</param> <param name="Share">0 to 1: how much of it is of the second colour</param> <param name="Hair">metres a hair, feather or scale stands off</param>
public readonly record struct Coat(uint Back, uint Second, uint Belly, uint Ends, Pattern Pattern, float Size, float Share, float Hair, uint Seed)
{
    static float Spot(int x, int y, int z, uint s) { uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u ^ s * 2654435761u; h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; h *= 0x297a2d39; h ^= h >> 15; return (h >> 8) * (1f / 16777216); }
    static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    internal static float Noise(V p, uint s)
    {
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float L(float a, float b, float t) => a + (b - a) * t; float At(int j, int k) => L(Spot(x, y + j, z + k, s), Spot(x + 1, y + j, z + k, s), u); return L(L(At(0, 0), At(1, 0), v), L(At(0, 1), At(1, 1), v), w);
    }
    static uint Mix(uint a, uint b, float t) { uint C(int s) { float p = a >> s & 255, q = b >> s & 255; return (uint)Math.Clamp(p + (q - p) * t + 0.5f, 0, 255) << s; } return C(16) | C(8) | C(0); }
    static uint Light(uint a, float k) { uint C(int s) => (uint)Math.Clamp((a >> s & 255) * k, 0, 255) << s; return C(16) | C(8) | C(0); }

    internal static uint Blend(uint a, uint b, float t) => Mix(a, b, t);
    internal static uint Shade(uint c, float k) => Light(c, k);
    static float Lum(uint c) => (0.3f * (c >> 16 & 255) + 0.55f * (c >> 8 & 255) + 0.15f * (c & 255)) / 255;
    /// <summary>The same skin when somebody asked for another colour, for stripes, or for an animal of gold. long_: metres of the body, by which the stripes are measured.</summary>
    internal Coat Dress(Wish w, float long_, float wide)
    {
        if (w == null) return this; var c = this; if (w.Stuff != null && w.Stuff is not ("plastic" or "cloth" or "fur" or "feather")) { uint s = Stuffs.Of(w.Stuff).Colour; c = c with { Back = s, Second = Light(s, 0.72f), Belly = Light(s, 0.94f), Ends = Light(s, 0.86f) }; }
        if (w.Colour is { } to) { float l = MathF.Max(0.04f, Lum(c.Back)); uint As(uint old) { float k = Lum(old) / l; return k > 2.6f ? Mix(old, to, 0.18f) : k < 0.3f ? Mix(old, to, 0.12f) : Light(to, Math.Clamp(0.4f + 0.6f * k, 0.45f, 1.5f)); } c = c with { Second = As(c.Second), Belly = As(c.Belly), Ends = As(c.Ends), Back = to }; }
        if (w.Pattern != null) { uint other = Lum(c.Back) > 0.3f ? Light(Mix(c.Back, 0x14100c, 0.85f), 1) : Mix(c.Back, 0xefe6d6, 0.9f); c = c with { Second = other, Belly = c.Pattern == Pattern.Upright ? c.Belly : Mix(c.Back, c.Belly, 0.5f), Pattern = w.Pattern == "stripes" ? Pattern.Stripes : Pattern.Spots, Size = w.Pattern == "stripes" ? 0.085f * long_ : MathF.Min(0.1f * long_, 1.1f * wide), Share = w.Pattern == "stripes" ? 0.5f : 0.42f }; }
        return c;
    }
    /// <summary>The colour of a place: p at rest, metres; n: the way it looks; end: 0 on the trunk to 1 at the tip of a limb; along: metres along the chain it belongs to; round: the way round it, 0 at the top.
    /// Two colours and a number come out: where Mark is over 0 lies the second colour. A mesh hands the number on from point to point and the picture draws the edge for itself, so a stripe is sharp however few points there are.</summary>
    public (uint Ground, uint Second, float Mark) Look(V p, V n, float end, float along, float round)
    {
        float s = MathF.Max(1e-4f, Size), under = Step(-0.05f, -0.75f, n.Y) * (1 - Step(0.2f, 0.5f, end)), tip = Step(0.55f, 0.95f, end), f = -1; uint a = Back, b = Second; switch (Pattern)
        {
            case Pattern.Fields: { V q = p * (1 / s); q += new V(Noise(q * 0.9f, Seed + 11) - 0.5f, Noise(q * 0.9f, Seed + 12) - 0.5f, Noise(q * 0.9f, Seed + 13) - 0.5f) * 0.8f; f = (0.7f * Noise(q, Seed) + 0.3f * Noise(q * 2.3f, Seed + 7) - 0.74f + 0.5f * Share) * 4; break; }
            case Pattern.Shades: { V q = p * (1 / s); a = Mix(Back, Second, Step(-0.16f, 0.16f, 0.7f * Noise(q, Seed) + 0.3f * Noise(q * 2.3f, Seed + 7) - 0.74f + 0.5f * Share)); break; }
            case Pattern.Cells: { var (d, e, who) = Near(p * (1 / s), 0.15f); a = Light(Back, 0.85f + 0.3f * Spot(who, 0, 0, Seed)); f = MathF.Max((0.3f * Share + 0.05f - (e - d)) * 3, (end - 0.55f) * 3); break; }
            case Pattern.Bands: { float w = along / (end > 0 ? 0.55f * s : s) + 0.55f * Noise(p * (0.8f / s), Seed) + 0.18f * MathF.Abs(round); f = (0.5f * Share - MathF.Abs(w - MathF.Floor(w) - 0.5f)) * 4; tip = Step(0.85f, 0.97f, end); under = 0; break; }
            case Pattern.Spots: { V q = p * (1 / s); f = (0.8f * Share + 0.04f - Near(q, 0.2f).Least - 0.15f * (Noise(q * 3, Seed + 5) - 0.5f)) * 4; break; }
            case Pattern.Stripes: { float w = along / s + 1.1f * Noise(p * (0.7f / s), Seed) + 0.25f * MathF.Abs(round); f = (0.5f * Share - 0.02f - MathF.Abs(w - MathF.Floor(w) - 0.5f)) * 4 - 0.8f * (1 - Step(-0.8f, 0.3f, n.Y)); break; }
            case Pattern.Saddles: { float w = along / s; w += 0.25f * Noise(new V(w, 0, 0), Seed); f = (Share * (1.2f - 0.55f * MathF.Abs(round)) - 2 * MathF.Abs(w - MathF.Floor(w) - 0.5f)) * 2; break; }
            case Pattern.Plates: f = (Noise(p * (0.4f / s), Seed) - 0.62f) * 4; b = Mix(Back, Second, 0.6f); break;
            case Pattern.Furrows: { under = Step(-0.05f, -0.5f, n.Y); float w = round * 10 / MathF.PI; if (n.Y < -0.1f && along > Share) { f = (2 * MathF.Abs(w - MathF.Floor(w) - 0.5f) - 0.62f) * 2; a = Belly; b = Mix(Belly, Second, 0.75f); under = tip = 0; } break; }
            case Pattern.Upright: f = (n.Z - 0.42f) * 3; b = Belly; under = tip = 0; break;
        }
        a = Mix(Mix(a, Belly, under), Ends, tip); if (Pattern != Pattern.Cells) f -= 2 * MathF.Max(under, tip); return (Light(a, 0.93f + 0.14f * Noise(p * (3 / MathF.Max(0.02f, s)), Seed + 3)), b, Math.Clamp(f, -1, 1));
    }
    /// <summary>The nearest of the points strewn one to a cell, the next one, and which cell it was.</summary>
    (float Least, float Next, int Who) Near(V q, float edge)
    {
        int x = (int)MathF.Floor(q.X), y = (int)MathF.Floor(q.Y), z = (int)MathF.Floor(q.Z), who = 0; float a = 9, b = 9, wide = 1 - 2 * edge; for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = x + i, cy = y + j, cz = z + k; float d = (new V(cx + edge + wide * Spot(cx, cy, cz, Seed), cy + edge + wide * Spot(cx, cy, cz, Seed + 1), cz + edge + wide * Spot(cx, cy, cz, Seed + 2)) - q).Length; if (d < a) { b = a; a = d; who = cx * 7 + cy * 13 + cz * 29; } else if (d < b) b = d; } return (a, b, who);
    }
    /// <summary>The second colour and the number of a point as a mesh carries them (Mesh.Print of a part without a mark): U 0 to 1 for -1 to 1, V sixteen steps for each colour, finer in the dark.</summary>
    internal static (float U, float V) Packed(uint b, float f) => (f * 0.5f + 0.5f, (Four(b >> 16) * 256 + Four(b >> 8) * 16 + Four(b)) / 4095f);
    static uint Four(uint c) => (uint)(MathF.Sqrt((c & 255) / 255f) * 15 + 0.5f); static uint Eight(uint q) => ((q & 15) * (q & 15) * 255 + 112) / 225;
    internal static uint Unpacked(float v) { uint q = (uint)(v * 4095 + 0.5f); return Eight(q >> 8) << 16 | Eight(q >> 4) << 8 | Eight(q); }
    /// <summary>The colour of a point for a picture that cannot draw the pattern itself.</summary>
    public static uint Baked(uint ground, (float U, float V) print) => print.U < 0 ? ground : Mix(ground, Unpacked(print.V), Step(-0.08f, 0.08f, print.U * 2 - 1));
}
