using System;

namespace Deepmaw.Core;

/// <summary>The surface of the sea as a plain function of place and time: a wind sea of 16 waves offshore, and on the beach rows of breakers that follow the coast, fall over and run up the sand.
/// shaders/sea/sea.gdshader holds the same sums; change both together. No allocation.</summary>
public sealed class Sea
{
    public const int Count = 16; public const float G = 9.81f, Period = 7.5f, Tide = 0;
    /// <summary>Per wave: direction x, z (unit), wave number, height; and its phase.</summary>
    public readonly float[] Dx = new float[Count], Dz = new float[Count], K = new float[Count], A = new float[Count], W = new float[Count], P = new float[Count];
    readonly Island island;

    /// <param name="wind">metres a second, 10 m up</param>
    public Sea(Island isle, uint seed = 7, float wind = 7, float windAngle = 0.7f)
    {
        island = isle; var r = new Rng(seed + 4242); float kp = 0.77f * G / (wind * wind), l0 = 3.2f, l1 = MathF.Min(90, 2.4f * Num.Tau / kp), step = MathF.Log(l1 / l0) / Count;
        for (int i = 0; i < Count; i++)
        {
            float k = Num.Tau / (l0 * MathF.Exp(step * (i + r.Range(0.15f, 0.85f)))), th = windAngle + (r.Range(-1, 1) + r.Range(-1, 1)) * 0.75f;
            float s = 0.0081f / (k * k * k) * MathF.Exp(-1.25f * (kp / k) * (kp / k));   // wave heights by length for a wind that has blown long enough (Pierson and Moskowitz)
            K[i] = k; A[i] = MathF.Sqrt(2 * s * k * step * 0.5f); Dx[i] = MathF.Cos(th); Dz[i] = MathF.Sin(th); W[i] = MathF.Sqrt(G * k); P[i] = r.Range(0, Num.Tau);
        }
    }
    /// <summary>Seconds a wave needs from s metres off to the waterline, over a bed that falls 4.5 in 100.</summary>
    public static float Travel(float s) => 2 * MathF.Sqrt((MathF.Max(0, s) + 1.5f) / (G * 0.045f));
    static float Hash(float n) { float q = MathF.Sin(n * 127.1f) * 43758.547f; return q - MathF.Floor(q); }
    static float Bend(float x, float z) => 0.5f * MathF.Sin(x * 0.031f + 1.3f * MathF.Sin(z * 0.017f)) + 0.35f * MathF.Sin(z * 0.043f + 1.1f * MathF.Sin(x * 0.023f + 2)) + 0.12f * MathF.Sin((x + z) * 0.13f);

    /// <summary>Height of the water at (x, z); over dry sand it is the height the water would have, compare it with the ground.</summary>
    public float Height(float x, float z, float time)
    {
        float s = -island.Inland(x, z), open = Num.Smooth(4, 70, s), y = Tide;
        if (open > 0) for (int i = 0; i < Count; i++) y += open * A[i] * MathF.Cos(K[i] * (Dx[i] * x + Dz[i] * z) - W[i] * time + P[i]);
        return s > 130 ? y : y + Breaker(s, Bend(x, z), time);
    }
    /// <summary>The water that carries a body of this size: a big one lies across several waves and hardly feels the short ones.</summary>
    public float Under(float x, float z, float r, float time) => Height(x, z, time) / (1 + 0.03f * r * r);
    static float Breaker(float s, float bend, float time)
    {
        float q = (time + Travel(s)) / Period + bend, n = MathF.Floor(q), f = q - n;
        float back = 0.6f + 0.55f * Hash(n), front = 0.6f + 0.55f * Hash(n + 1), a = 1.05f * Num.Smooth(0.5f, 21, s) * (1 - 0.72f * Num.Smooth(24, 100, s)) * (1 - Num.Smooth(100, 130, s));
        float h = a * (back * MathF.Exp(-f * 5.5f) + front * MathF.Exp(-(1 - f) * (1 - f) / 0.0032f) * (1 - MathF.Exp(-5.5f)) - 0.16f);
        float run = back * 0.42f * MathF.Pow(f + 0.02f, 0.45f) * MathF.Exp(-3.2f * f);   // up the sand fast, back slowly
        return h + (run - 0.02f) * (1 - Num.Smooth(1, 14, s));
    }
}
