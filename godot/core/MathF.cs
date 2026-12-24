global using MathF = Deepmaw.Core.MathF;
using System.Runtime.CompilerServices;
using S = System.MathF;

namespace Deepmaw.Core;

/// <summary>
/// Stands in front of System.MathF for all of godot/core (internal: nobody outside sees it). Sine, power and the like come from the C library of each system and differ in the last bit between Windows and Linux;
/// two PCs in one match would then build different islands and break different rooms. Here they are worked out from + - * / alone, in double, which every x64 PC computes alike. The rest is passed on: those are exact everywhere.
/// The polynomials are those of fdlibm, those of sine and cosine a term shorter (floats do not need it) (see godot/LICENSES.md):
/// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved. Developed at SunPro, a Sun Microsystems, Inc. business. Permission to use, copy, modify, and distribute this software is freely granted, provided that this notice is preserved.
/// </summary>
internal static class MathF
{
    public const float PI = S.PI, Tau = S.Tau, E = S.E;
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Max(float a, float b) => S.Max(a, b);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Min(float a, float b) => S.Min(a, b);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Sqrt(float a) => S.Sqrt(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Abs(float a) => S.Abs(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Round(float a) => S.Round(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Floor(float a) => S.Floor(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Ceiling(float a) => S.Ceiling(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Truncate(float a) => S.Truncate(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float CopySign(float a, float b) => S.CopySign(a, b);
    [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int Sign(float a) => S.Sign(a);

    public static float Sin(float x) => (float)Wave(x, 0);
    public static float Cos(float x) => (float)Wave(x, 1);
    public static (float Sin, float Cos) SinCos(float x) => (Sin(x), Cos(x));
    public static float Tan(float x) => (float)(Wave(x, 0) / Wave(x, 1));
    /// <summary>In double, for packets that go to the end of the cosmos.</summary>
    public static double Log2Wide(double x) => Log(x) * 1.4426950408889634; public static double Exp2Wide(double x) => Exp(x * 0.6931471805599453);
    public static float Exp(float x) => (float)Exp((double)x);
    public static float Log(float x) => (float)Log((double)x);
    public static float Log2(float x) => (float)(Log((double)x) * 1.4426950408889634);
    public static float Log10(float x) => (float)(Log((double)x) * 0.4342944819032518);
    public static float Log(float x, float b) => (float)(Log((double)x) / Log((double)b));
    public static float Atan(float x) => (float)Atan((double)x);
    public static float Tanh(float x) { if (x > 20) return 1; if (x < -20) return -1; double e = Exp(2.0 * x); return (float)((e - 1) / (e + 1)); }
    public static float Asin(float x) => !(x >= -1 && x <= 1) ? float.NaN : x == 1 ? PI / 2 : x == -1 ? -PI / 2 : (float)Atan(x / System.Math.Sqrt((1.0 - x) * (1.0 + x)));
    public static float Acos(float x) => !(x >= -1 && x <= 1) ? float.NaN : (float)(1.5707963267948966 - (x == 1 ? 1.5707963267948966 : x == -1 ? -1.5707963267948966 : Atan(x / System.Math.Sqrt((1.0 - x) * (1.0 + x)))));
    public static float Atan2(float y, float x)
    {
        if (float.IsNaN(x) || float.IsNaN(y)) return float.NaN; if (y == 0) return x > 0 || x == 0 && !float.IsNegative(x) ? y : float.IsNegative(y) ? -PI : PI; if (x == 0) return y > 0 ? PI / 2 : -PI / 2;
        if (float.IsInfinity(x) || float.IsInfinity(y)) { double q = float.IsInfinity(y) ? float.IsInfinity(x) ? x > 0 ? 0.7853981633974483 : 2.356194490192345 : 1.5707963267948966 : x > 0 ? 0 : 3.141592653589793; return (float)(y < 0 ? -q : q); }
        double a = Atan(System.Math.Abs((double)y / x)); if (x < 0) a = 3.141592653589793 - a; return (float)(y < 0 ? -a : a);
    }
    public static float Pow(float x, float y)
    {
        if (y == 0 || x == 1) return 1; if (float.IsNaN(x) || float.IsNaN(y)) return float.NaN; if (y == 1) return x; if (y == 2) return x * x; if (x > 0) return (float)Exp(y * Log((double)x)); bool whole = S.Floor(y) == y, odd = whole && S.Abs(y) < 16777216 && ((long)y & 1) != 0;
        if (x == 0) return y > 0 ? odd ? x : 0 : odd && float.IsNegative(x) ? float.NegativeInfinity : float.PositiveInfinity; if (!whole) return float.IsInfinity(x) ? y > 0 ? float.PositiveInfinity : 0 : float.NaN; float r = (float)Exp(y * Log(-(double)x)); return odd ? -r : r;
    }
    public static float Cbrt(float x)
    {
        if (x == 0 || float.IsNaN(x) || float.IsInfinity(x)) return x; double a = System.Math.Abs((double)x), r = Exp(Log(a) / 3); r -= (r * r * r - a) / (3 * r * r); return (float)(x < 0 ? -r : r);
    }

    // ---- the kernels, in double
    private static double Wave(double x, int quarter)
    {
        if (!(System.Math.Abs(x) < 1e9)) return double.NaN; double k = System.Math.Round(x * 0.6366197723675814), r = x - k * 1.57079632673412561417e+00 - k * 6.07710050650619224932e-11, z = r * r;
        int q = (int)((long)k + quarter & 3); double v = (q & 1) == 0
            ? r + z * r * (-1.66666666666666324348e-01 + z * (8.33333333332248946124e-03 + z * (-1.98412698298579493134e-04 + z * (2.75573137070700676789e-06 + z * -2.50507602534068634195e-08))))
            : 1 - 0.5 * z + z * z * (4.16666666666666019037e-02 + z * (-1.38888888888741095749e-03 + z * (2.48015872894767294178e-05 + z * (-2.75573143513906633035e-07 + z * 2.08757232129817482790e-09))));
        return (q & 2) == 0 ? v : -v;
    }
    private static double Exp(double x)
    {
        if (double.IsNaN(x)) return x; if (x > 709) return double.PositiveInfinity; if (x < -700) return 0; double k = System.Math.Round(x * 1.4426950408889634), r = x - k * 6.93147180369123816490e-01 - k * 1.90821492927058770002e-10, z = r * r;
        double c = r - z * (1.66666666666666019037e-01 + z * (-2.77777777770155933842e-03 + z * (6.61375632143793436117e-05 + z * (-1.65339022054652515390e-06 + z * 4.13813679705723846039e-08)))); return (1 + (r * c / (2 - c) + r)) * System.BitConverter.Int64BitsToDouble((long)k + 1023 << 52);
    }
    private static double Log(double x)
    {
        if (double.IsNaN(x) || x < 0) return double.NaN; if (x == 0) return double.NegativeInfinity; if (double.IsInfinity(x)) return x;   // floats widened to double are never too small for this
        long b = System.BitConverter.DoubleToInt64Bits(x), e = (b >> 52) - 1023; double m = System.BitConverter.Int64BitsToDouble(b & 0xfffffffffffffL | 0x3ff0000000000000L); if (m > 1.4142135623730951) { m *= 0.5; e++; }
        double f = m - 1, s = f / (2 + f), z = s * s, R = z * (6.666666666666735130e-01 + z * (3.999999999940941908e-01 + z * (2.857142874366239149e-01 + z * (2.222219843214978396e-01 + z * (1.818357216161805012e-01 + z * (1.531383769920937332e-01 + z * 1.479819860511658591e-01)))))), h = 0.5 * f * f;
        return e * 6.93147180369123816490e-01 - (h - (s * (h + R) + e * 1.90821492927058770002e-10) - f);
    }
    private static double Atan(double x)
    {
        if (double.IsNaN(x)) return x; bool neg = x < 0; if (neg) x = -x; double hi = 0; if (x >= 2.4375) { hi = 1.5707963267948966; x = -1 / x; } else if (x >= 1.1875) { hi = 9.82793723247329054082e-01; x = (x - 1.5) / (1 + 1.5 * x); } else if (x >= 0.6875) { hi = 7.85398163397448278999e-01; x = (x - 1) / (x + 1); } else if (x >= 0.4375) { hi = 4.63647609000806093515e-01; x = (2 * x - 1) / (2 + x); }
        double z = x * x, p = z * (3.33333333333329318027e-01 + z * (-1.99999999998764832476e-01 + z * (1.42857142725034663711e-01 + z * (-1.11111104054623557880e-01 + z * (9.09088713343650656196e-02 + z * (-7.69187620504482999495e-02 + z * (6.66107313738753120669e-02 + z * (-5.83357013379057348645e-02 + z * (4.97687799461593236017e-02 + z * (-3.65315727442169155270e-02 + z * 1.62858201153657823623e-02))))))))));
        double a = hi + (x - x * p); return neg ? -a : a;
    }
}
