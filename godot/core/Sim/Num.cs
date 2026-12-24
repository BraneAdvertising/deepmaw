using System;

namespace Deepmaw.Core;

/// <summary>Small maths used everywhere (web: js/util.js).</summary>
public static class Num
{
    public const float Tau = MathF.PI * 2;
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Smooth(float a, float b, float v) { float t = Clamp01((v - a) / (b - a)); return t * t * (3 - 2 * t); }
    /// <summary>Moves a towards b, independent of the step length.</summary>
    public static float Damp(float a, float b, float rate, float dt) => b + (a - b) * MathF.Exp(-rate * dt);
    /// <summary>Shortest signed turn from a to b, in radians.</summary>
    public static float AngDiff(float a, float b) { float d = (b - a) % Tau; return d > MathF.PI ? d - Tau : d < -MathF.PI ? d + Tau : d; }
}

/// <summary>Seeded random numbers; the same seed gives the same match on every computer.</summary>
public sealed class Rng
{
    uint s;
    public Rng(uint seed) { s = seed; }
    public float Next()
    {
        s += 0x6D2B79F5; uint t = s;
        t = (t ^ (t >> 15)) * (t | 1);
        t ^= t + (t ^ (t >> 7)) * (t | 61);
        return (t ^ (t >> 14)) / 4294967296f;
    }
    public float Range(float a, float b) => a + (b - a) * Next();
    public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
    public bool Chance(float p) => Next() < p;
}

/// <summary>Gradient noise, about -1..1 (web: Noise in js/util.js).</summary>
public sealed class Noise
{
    readonly byte[] p = new byte[512];
    public Noise(uint seed)
    {
        var r = new Rng(seed); var a = new byte[256];
        for (int i = 0; i < 256; i++) a[i] = (byte)i;
        for (int i = 255; i > 0; i--) { int j = r.Int(i + 1); (a[i], a[j]) = (a[j], a[i]); }
        for (int i = 0; i < 512; i++) p[i] = a[i & 255];
    }
    static float Grad(int h, float x, float y) => (h & 7) switch
    { 0 => x + y, 1 => -x + y, 2 => x - y, 3 => -x - y, 4 => x, 5 => -x, 6 => y, _ => -y };
    public float At(float x, float y)
    {
        int X = (int)MathF.Floor(x), Y = (int)MathF.Floor(y); float fx = x - X, fy = y - Y; int xi = X & 255, yi = Y & 255;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        int aa = p[p[xi] + yi], ab = p[p[xi] + yi + 1], ba = p[p[xi + 1] + yi], bb = p[p[xi + 1] + yi + 1];
        return Num.Lerp(Num.Lerp(Grad(aa, fx, fy), Grad(ba, fx - 1, fy), u), Num.Lerp(Grad(ab, fx, fy - 1), Grad(bb, fx - 1, fy - 1), u), v);
    }
    public float Fbm(float x, float y, int octaves)
    {
        float a = 1, f = 1, s = 0, n = 0;
        for (int i = 0; i < octaves; i++) { s += a * At(x * f, y * f); n += a; a *= 0.5f; f *= 2; }
        return s / n;
    }
}
