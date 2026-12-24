using System;

namespace Deepmaw.Core;

/// <summary>The breakers and the wash on the beach (the shore half of the sea; web: js/shore.js). A wave is a number j that never changes; its height, where along the coast it is highest and how hard it plunges
/// follow from j alone, and it breaks where it has grown too high for the water under it. shaders/sea/shore.gdshaderinc holds the same height: change both together, demo/sea.tscn --probe compares them.</summary>
public sealed partial class Sea
{
    /// <summary>Seconds a wave needs from s metres off to the waterline, over a bed that falls 4.5 in 100.</summary>
    public static float Travel(float s) => 2 * MathF.Sqrt((MathF.Max(0, s) + 1.5f) / (G * 0.045f));
    /// <summary>The other way round: how far off a wave is that needs this many seconds.</summary>
    public static float Offshore(float seconds) => seconds <= 0 ? 0 : seconds * seconds * 0.25f * G * 0.045f - 1.5f;
    static float Bend(float x, float z) => 0.5f * MathF.Sin(x * 0.031f + 1.3f * MathF.Sin(z * 0.017f)) + 0.35f * MathF.Sin(z * 0.043f + 1.1f * MathF.Sin(x * 0.023f + 2)) + 0.12f * MathF.Sin((x + z) * 0.13f);

    /// <summary>The last metres: the edge of the water is never a straight line.</summary>
    static float Frill(float s, float x, float z) => s > 16 ? 0 : (0.034f * MathF.Sin(x * 0.83f + 1.9f * MathF.Sin(z * 0.61f)) + 0.022f * MathF.Sin(z * 1.93f + 1.6f * MathF.Sin(x * 1.37f + 1))) * (1 - Num.Smooth(3, 16, s));
    /// <summary>What is left of a wave's height at the waterline: the rest runs up the sand. Not part of SurfSize, or a wave that broke long ago would be taken for a clear one again.</summary>
    static float Dying(float s) => Num.Smooth(0, 7, s);

    /// <summary>0..1 from a whole number, to the last bit the same on the card.</summary>
    static float Rnd(int i) { unchecked { uint n = (uint)i * 1597334677u; n ^= n >> 15; n *= 3812015801u; n ^= n >> 14; return (n & 65535u) / 65535f; } }
    /// <summary>Even noise round the island; u: place along the coast 0..1.</summary>
    static float Ring(float u, int cells, int key)
    {
        float x = u * cells, i = MathF.Floor(x), f = x - i; f = f * f * (3 - 2 * f); int a = (int)i % cells, b = (a + 1) % cells;
        return Num.Lerp(Rnd(a + key * 1009), Rnd(b + key * 1009), f);
    }
    public static float Along(float x, float z) => Math.Clamp(MathF.Atan2(z, x) / Num.Tau + 0.5f, 0, 0.999999f);

    static float WaveSize(int j, float u) => (0.72f + 0.4f * Rnd(j * 7 + 3)) * (0.5f + 0.62f * Ring(u, 96, j) + 0.3f * Ring(u, 320, j + 5000));
    static float BedDepth(float s) => 0.3f + 0.045f * MathF.Max(s, 0) + 0.0009f * s * s;
    /// <summary>How high the waves are on average s metres off: they grow as the water gets shallow, and with the wind.</summary>
    float SurfSize(float s) => 1.05f * (1 + 1.2f * Gale) * MathF.Pow(2 / BedDepth(s), 0.22f) * (1 - Num.Smooth(75, 130, s));

    /// <summary>One breaking wave at a point, x periods after its crest went by (before: negative).</summary>
    public readonly record struct Wave(float Height, float Profile, float Load, float Broken, float Plunge);
    public Wave WaveAt(float s, float x, int j, float u)
    {
        float big = SurfSize(s) * WaveSize(j, u), carry = 0.8f * BedDepth(s) + 0.1f * big, load = big / carry, plunge = Num.Smooth(0.34f, 0.74f, Ring(u, 96, j + 9000) + 0.2f * Gale);
        float broken = Num.Smooth(0.84f + 0.22f * plunge, 1.12f + 0.22f * plunge, load), h = Dying(s) * big * carry / MathF.Pow(big * big * big + carry * carry * carry + 1e-9f, 0.33333f);
        float front = Num.Lerp(Num.Lerp(0.40f, 0.13f, Num.Smooth(0.15f, 0.85f, load)), 0.07f, broken), a = x < 0 ? MathF.Min(-x / front, 1) : MathF.Min(x / 0.48f, 1);
        float p = MathF.Pow(MathF.Max(0.5f + 0.5f * MathF.Cos(MathF.PI * a), 1e-5f), x < 0 ? 1.15f : Num.Lerp(1.9f, 1.25f, broken));
        return new Wave(h, p, load, broken, plunge);
    }
    float Trough(float s) { float h = 0.8f * SurfSize(s) * Num.Smooth(0, 4, s), d = 0.8f * BedDepth(s); return 0.26f * h * d / MathF.Sqrt(h * h + d * d + 1e-9f); }
    /// <summary>The edge of the wash runs up in tongues.</summary>
    float RunSize(int j, float u) => 0.46f * (1 + 0.8f * Gale) * WaveSize(j, u) * (0.62f + 0.45f * Ring(u, 1200, j + 12000) + 0.31f * Ring(u, 4100, j + 15000));
    /// <summary>The wash: up the sand fast, back slowly. Height of its edge over the still sea.</summary>
    float RunUp(float q, float u) { float n = MathF.Floor(q), f = q - n; return MathF.Max(RunSize((int)n, u) * Num.Smooth(0, 0.2f, f) * MathF.Pow(f + 1e-6f, 0.45f) * MathF.Exp(-3.2f * f), RunSize((int)n - 1, u) * MathF.Pow(f + 1, 0.45f) * MathF.Exp(-3.2f * (f + 1))) - 0.02f; }

    /// <summary>Which wave is where: a crest passes this place whenever it is a whole number, and that number is the wave (see WaveAt).</summary>
    public float Phase(float s, float x, float z, float time) => (time + Travel(s)) / Period + Bend(x, z) + Frill(s, x, z);

    float Breaker(float s, float bend, float time, float u)
    {
        float q = (time + Travel(s)) / Period + bend; int j = (int)MathF.Floor(q + 0.5f); var w = WaveAt(s, q - j, j, u);
        return w.Height * w.Profile - Trough(s) + RunUp(q, u) * (1 - Num.Smooth(1, 14, s));
    }
}
