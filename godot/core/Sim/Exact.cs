using System;
namespace Deepmaw.Core;

/// <summary>
/// Sine, arc tangent, power out of plus, times, divide and square root alone. Those are the same to the last digit on every computer; MathF.Sin and its like come from the system's library and may differ
/// in the last one. Whatever decides WHETHER something exists, or how often the dice are thrown while a world is made, has to use these: one islet more on one PC shifts every number after it.
/// Good to about 1e-7, which is all a float holds. Everything that only looks or moves may go on using MathF.
/// </summary>
public static class Exact
{
    const double Pi = 3.14159265358979323846, Half = Pi / 2, Ln2 = 0.693147180559945309417;
    static double S(double x)
    {
        double k = Math.Floor(x / Half + 0.5), r = x - k * Half, q = r * r; int n = (int)((long)k & 3);
        double s = r * (1 + q * (-1.0 / 6 + q * (1.0 / 120 + q * (-1.0 / 5040 + q * (1.0 / 362880 + q * (-1.0 / 39916800)))))), c = 1 + q * (-0.5 + q * (1.0 / 24 + q * (-1.0 / 720 + q * (1.0 / 40320 + q * (-1.0 / 3628800 + q / 479001600.0)))));
        return n switch { 0 => s, 1 => c, 2 => -s, _ => -c };
    }
    public static float Sin(float x) => (float)S(x);
    public static float Cos(float x) => (float)S(x + Half);
    static double Atan01(double t) { double add = 0; if (t > 0.41421356237309503) { add = Pi / 4; t = (t - 1) / (t + 1); } double q = -t * t, p = 0; for (int i = 23; i >= 1; i -= 2) p = 1.0 / i + q * p; return add + t * p; }
    public static float Atan2(float y, float x)
    {
        double a = Math.Abs((double)x), b = Math.Abs((double)y); if (a == 0 && b == 0) return 0; double t = b <= a ? Atan01(b / a) : Half - Atan01(a / b); if (x < 0) t = Pi - t; return (float)(y < 0 ? -t : t);
    }
    static double L(double x)
    {
        long b = BitConverter.DoubleToInt64Bits(x); int e = (int)(b >> 52 & 2047) - 1023; double m = BitConverter.Int64BitsToDouble(b & 0xFFFFFFFFFFFFF | 1023L << 52); if (m > 1.41421356237309505) { m *= 0.5; e++; }
        double s = (m - 1) / (m + 1), q = s * s, p = 0; for (int i = 19; i >= 1; i -= 2) p = 1.0 / i + q * p; return e * Ln2 + 2 * s * p;
    }
    static double E(double x) { double k = Math.Floor(x / Ln2 + 0.5), r = x - k * Ln2, p = 1; for (int i = 14; i >= 1; i--) p = 1 + r * p / i; return p * BitConverter.Int64BitsToDouble((long)(k + 1023) << 52); }
    /// <summary>a to the power b, for a above 0 (0 stays 0).</summary>
    public static float Pow(float a, float b) => a <= 0 ? 0 : (float)E(b * L(a));
    public static float Cbrt(float a) => Pow(a, 1 / 3f);
    public static float Log(float a) => (float)L(a);
    public static float Exp(float a) => (float)E(a);
}
