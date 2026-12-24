using System;

namespace Deepmaw.Core;

/// <summary>The breakers and the wash on the beach (the shore half of the sea). shaders/sea/shore.gdshaderinc holds the same height: change both together, demo/sea.tscn --probe compares them.</summary>
public sealed partial class Sea
{
    /// <summary>Seconds a wave needs from s metres off to the waterline, over a bed that falls 4.5 in 100.</summary>
    public static float Travel(float s) => 2 * MathF.Sqrt((MathF.Max(0, s) + 1.5f) / (G * 0.045f));
    static float Hash(float n) { float q = MathF.Sin(n * 127.1f) * 43758.547f; return q - MathF.Floor(q); }
    static float Bend(float x, float z) => 0.5f * MathF.Sin(x * 0.031f + 1.3f * MathF.Sin(z * 0.017f)) + 0.35f * MathF.Sin(z * 0.043f + 1.1f * MathF.Sin(x * 0.023f + 2)) + 0.12f * MathF.Sin((x + z) * 0.13f);

    static float Breaker(float s, float bend, float time)
    {
        float q = (time + Travel(s)) / Period + bend, n = MathF.Floor(q), f = q - n;
        float back = 0.6f + 0.55f * Hash(n), front = 0.6f + 0.55f * Hash(n + 1), a = 1.05f * Num.Smooth(0.5f, 21, s) * (1 - 0.72f * Num.Smooth(24, 100, s)) * (1 - Num.Smooth(100, 130, s));
        float h = a * (back * MathF.Exp(-f * 5.5f) + front * MathF.Exp(-(1 - f) * (1 - f) / 0.0032f) * (1 - MathF.Exp(-5.5f)) - 0.16f);
        float run = back * 0.42f * MathF.Pow(f + 0.02f, 0.45f) * MathF.Exp(-3.2f * f);   // up the sand fast, back slowly
        return h + (run - 0.02f) * (1 - Num.Smooth(1, 14, s));
    }
}
