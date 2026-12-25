using System;

namespace Making.Life;

public enum Pattern : byte { /* one colour */ Plain, /* few large fields: cow */ Fields, /* cells with pale seams: giraffe */ Cells, /* bands round the body: tabby */ Stripes, /* saddles along the back: snake */ Saddles, /* rows of plates */ Plates, /* furrows along the throat: whale */ Furrows, /* dark back, pale front, for one who stands upright */ Upright }

/// <summary>A skin as numbers: colours, a pattern and how it lies. The colour of any place of the body at rest follows from them alone, so a mesh can carry it in its points and a surface program could work it out for each pixel.</summary>
/// <param name="Belly">colour below; the back runs over into it</param> <param name="Ends">colour of feet, muzzle and tip of tail</param> <param name="Size">metres of one field, stripe or cell</param> <param name="Share">0 to 1: how much of it is of the second colour</param> <param name="Hair">metres a hair, feather or scale stands off</param>
public readonly record struct Coat(uint Back, uint Second, uint Belly, uint Ends, Pattern Pattern, float Size, float Share, float Hair, uint Seed)
{
    static float Spot(int x, int y, int z, uint s) { uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u ^ s * 2654435761u; h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; h *= 0x297a2d39; h ^= h >> 15; return (h >> 8) * (1f / 16777216); }
    static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    static float Noise(V p, uint s)
    {
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float L(float a, float b, float t) => a + (b - a) * t; float At(int j, int k) => L(Spot(x, y + j, z + k, s), Spot(x + 1, y + j, z + k, s), u); return L(L(At(0, 0), At(1, 0), v), L(At(0, 1), At(1, 1), v), w);
    }
    static uint Mix(uint a, uint b, float t) { uint C(int s) { float p = a >> s & 255, q = b >> s & 255; return (uint)Math.Clamp(p + (q - p) * t + 0.5f, 0, 255) << s; } return C(16) | C(8) | C(0); }
    static uint Light(uint a, float k) { uint C(int s) => (uint)Math.Clamp((a >> s & 255) * k, 0, 255) << s; return C(16) | C(8) | C(0); }

    /// <summary>p: a place of the body at rest, metres; n: the way it looks; end: 0 on the trunk to 1 at the tip of a limb; along: metres along the chain it belongs to.</summary>
    public uint At(V p, V n, float end, float along, float round)
    {
        float s = MathF.Max(1e-4f, Size), under = Step(-0.05f, -0.75f, n.Y) * (1 - Step(0.2f, 0.5f, end)); uint c = Back;
        switch (Pattern)
        {
            case Pattern.Fields: { V q = p * (1 / s); q += new V(Noise(q * 0.9f, Seed + 11) - 0.5f, Noise(q * 0.9f, Seed + 12) - 0.5f, Noise(q * 0.9f, Seed + 13) - 0.5f) * 0.8f; float f = 0.7f * Noise(q, Seed) + 0.3f * Noise(q * 2.3f, Seed + 7); c = Mix(Back, Second, Step(-0.02f, 0.02f, f - (0.74f - 0.5f * Share))); break; }
            case Pattern.Cells:
            {
                V q = p * (1 / s); int x = (int)MathF.Floor(q.X), y = (int)MathF.Floor(q.Y), z = (int)MathF.Floor(q.Z); float a = 9, b = 9; int who = 0;
                for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = x + i, cy = y + j, cz = z + k; V o = new(cx + 0.15f + 0.7f * Spot(cx, cy, cz, Seed), cy + 0.15f + 0.7f * Spot(cx, cy, cz, Seed + 1), cz + 0.15f + 0.7f * Spot(cx, cy, cz, Seed + 2)); float d = (o - q).Length; if (d < a) { b = a; a = d; who = cx * 7 + cy * 13 + cz * 29; } else if (d < b) b = d; }
                c = Mix(Second, Light(Back, 0.85f + 0.3f * Spot(who, 0, 0, Seed)), Step(0.3f * Share, 0.3f * Share + 0.1f, b - a)); c = Mix(c, Second, Step(0.45f, 0.7f, end)); break;
            }
            case Pattern.Stripes: { float w = along / s + 1.6f * Noise(p * (0.7f / s), Seed) + 0.25f * MathF.Abs(round); w -= MathF.Floor(w); c = Mix(Back, Second, Step(0.5f - 0.5f * Share, 0.42f - 0.5f * Share, MathF.Abs(w - 0.5f)) * (0.35f + 0.65f * Step(-0.8f, 0.4f, n.Y))); break; }
            case Pattern.Saddles: { float w = along / s; w += 0.25f * Noise(new V(w, 0, 0), Seed); float t = 2 * MathF.Abs(w - MathF.Floor(w) - 0.5f); /* 0 in the middle of a saddle */ float edge = t - Share * (1.2f - 0.55f * MathF.Abs(round)); c = Mix(Second, Back, Step(-0.05f, 0.05f, edge)); if (MathF.Abs(edge) < 0.1f) c = Light(c, 0.55f); break; }
            case Pattern.Plates: { float w = along / s, r = round * 5 / MathF.PI; float seam = MathF.Min(0.5f - MathF.Abs(w - MathF.Floor(w) - 0.5f), 0.5f - MathF.Abs(r - MathF.Floor(r) - 0.5f)); c = Mix(Second, Back, Step(0.02f, 0.2f, seam)); c = Mix(c, Second, 0.5f * Step(0.55f, 0.75f, Noise(p * (0.4f / s), Seed))); break; }
            case Pattern.Furrows: { float w = round * 10 / MathF.PI; w = MathF.Abs(w - MathF.Floor(w) - 0.5f) * 2; under = Step(-0.05f, -0.5f, n.Y); if (n.Y < -0.1f && along > Share) return Mix(Belly, Second, 0.75f * Step(0.45f, 0.8f, w)); break; }
        }
        if (Pattern == Pattern.Upright) return Mix(Back, Belly, Step(0.35f, 0.5f, n.Z)); c = Mix(c, Belly, under); c = Mix(c, Ends, Step(0.55f, 0.95f, end)); return Light(c, 0.93f + 0.14f * Noise(p * (3 / MathF.Max(0.02f, s)), Seed + 3));
    }
}
