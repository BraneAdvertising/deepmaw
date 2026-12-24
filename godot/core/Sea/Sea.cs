using System;

namespace Deepmaw.Core;

/// <summary>The surface of the sea as a plain function of place and time: a wind sea of 16 waves offshore, and on the beach rows of breakers that follow the coast, fall over and run up the sand.
/// shaders/sea/waves.gdshaderinc holds the same sums; change both together. The breakers are in Surf.cs. No allocation.</summary>
public sealed partial class Sea
{
    public const int Count = 16; public const float G = 9.81f, Period = 7.5f, Tide = 0;
    /// <summary>Per wave: direction x, z (unit), wave number, height; and its phase.</summary>
    public readonly float[] Dx = new float[Count], Dz = new float[Count], K = new float[Count], A = new float[Count], W = new float[Count], P = new float[Count];
    readonly Island island; readonly float[] calm = new float[Count], storm = new float[Count]; float gale = -1;
    /// <summary>0 a fair breeze .. 1 a storm: the heights of the waves go from one to the other. Set by the rules (weather), the same on every machine.</summary>
    public float Gale { get => gale; set { value = Num.Clamp01(value); if (value == gale) return; gale = value; for (int i = 0; i < Count; i++) A[i] = Num.Lerp(calm[i], storm[i], value); } }

    /// <param name="wind">metres a second, 10 m up</param>
    public Sea(Island isle, uint seed = 7, float wind = 7, float windAngle = 0.7f, float stormWind = 15)
    {
        island = isle; var r = new Rng(seed + 4242); float kp = 0.77f * G / (wind * wind), l0 = 3.2f, ks = 0.77f * G / (stormWind * stormWind), l1 = 140, step = MathF.Log(l1 / l0) / Count;
        for (int i = 0; i < Count; i++)
        {
            float k = Num.Tau / (l0 * MathF.Exp(step * (i + r.Range(0.15f, 0.85f)))), th = windAngle + (r.Range(-1, 1) + r.Range(-1, 1)) * 0.75f;
            float Spec(float p) => 0.0081f / (k * k * k) * MathF.Exp(-1.25f * (p / k) * (p / k));   // wave heights by length for a wind that has blown long enough (Pierson and Moskowitz)
            K[i] = k; calm[i] = MathF.Sqrt(Spec(kp) * k * step); storm[i] = MathF.Sqrt(Spec(ks) * k * step); Dx[i] = MathF.Cos(th); Dz[i] = MathF.Sin(th); W[i] = MathF.Sqrt(G * k); P[i] = r.Range(0, Num.Tau);
        }
        Gale = 0;
    }
    /// <summary>Height of the water at (x, z); over dry sand it is the height the water would have, compare it with the ground.</summary>
    public float Height(float x, float z, float time)
    {
        if (!(MathF.Abs(x) + MathF.Abs(z) < 1e8f)) return Tide;   // as far out as space there are no waves, and an angle of a billion has no sine any more: from R 2e8 on the body's picture was no number
        float s = -island.Inland(x, z), u = -1; if (island.Beyond != null && MathF.Max(MathF.Abs(x), MathF.Abs(z)) > island.Half && island.Beyond.Coasts.At(x, z, out float near, out float at)) { s = near; u = at; }
        float open = Num.Smooth(4, 70, s), y = Tide;
        if (open > 0) for (int i = 0; i < Count; i++) y += open * A[i] * MathF.Cos(K[i] * (Dx[i] * x + Dz[i] * z) - W[i] * time + P[i]);
        return s > 130 ? y : y + Breaker(s, Bend(x, z) + Frill(s, x, z), time, u < 0 ? Along(x, z) : u);
    }
    /// <summary>The water that carries a body of this size: a big one lies across several waves and hardly feels the short ones.</summary>
    public float Under(float x, float z, float r, float time) => Height(x, z, time) / (1 + 0.03f * r * r);

}
