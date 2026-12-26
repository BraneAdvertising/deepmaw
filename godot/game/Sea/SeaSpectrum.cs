using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The fine waves of the open sea, 0.12 to 9 m long, as a real wind sea and not as tiles that slide over each other: thousands of waves, each running at the speed of its length, summed by a Fourier transform, their crests drawn together and sharpened.
/// Worked out once while the game loads (other threads), as a film of 64 pictures that ends where it begins; so it costs a level of graphics nothing but texture reads, and no program is built in play. Picture only: Core.Sea.Height carries the swimmers.
/// The spectrum (Elfouhaily and others 1997) is ported from three.js r110, examples/jsm/shaders/OceanShaders.js (MIT, Aleksandr Albert after David Li); choppiness, folding and the closed film follow J. Tessendorf, "Simulating Ocean Water". See LICENSES.md.</summary>
public static class SeaSpectrum
{
    const int N = 128; public const int Frames = 64;
    /// <summary>Side of each tile in metres and the length of its film in seconds; the shader has the same numbers.</summary>
    public const float WideA = 37, WideB = 7.3f, LoopA = 9, LoopB = 4; public const float Slope = 1.0f;
    static Task<Image[]> a, b; static readonly object gate = new();
    public static void Begin() { lock (gate) { a ??= Crew.Run(() => Film(WideA, LoopA, 1.0f, 9, 3)); b ??= Crew.Run(() => Film(WideB, LoopB, 0.12f, 1.0f, 8)); } }
    public static Texture2DArray A() { Begin(); return Pack(Await(a)); } public static Texture2DArray B() { Begin(); return Pack(Await(b)); }
    static Image[] Await(Task<Image[]> t) { var w = System.Diagnostics.Stopwatch.StartNew(); var r = t.Result; Told += $"loading waited {w.ElapsedMilliseconds} ms for it; "; return r; }
    static Texture2DArray Pack(Image[] f) { var t = new Texture2DArray(); t.CreateFromImages(new Godot.Collections.Array<Image>(f)); return t; }

    const float G = 9.81f, KM = 370, CM = 0.23f; static float Sq(float x) => x * x; static float Omega(float k) => MathF.Sqrt(G * k * (1 + Sq(k / KM)));
    /// <summary>Energy of the waves with this wave vector in a wind of U metres a second along the angle (three.js: ocean_initial_spectrum).</summary>
    static float Energy(float kx, float kz, float U, float angle)
    {
        float k = MathF.Sqrt(kx * kx + kz * kz); if (k < 1e-5f) return 0; const float age = 0.84f; float kp = G * Sq(age / U), c = Omega(k) / k, cp = Omega(kp) / kp, lpm = MathF.Exp(-1.25f * Sq(kp / k)), sigma = 0.08f * (1 + 4 * MathF.Pow(age, -3)), peak = MathF.Exp(-Sq(MathF.Sqrt(k / kp) - 1) / (2 * sigma * sigma)), jp = MathF.Pow(1.7f, peak), fp = lpm * jp * MathF.Exp(-age / MathF.Sqrt(10) * (MathF.Sqrt(k / kp) - 1)), bl = 0.5f * 0.006f * MathF.Sqrt(age) * cp / c * fp;
        float z0 = 0.000037f * U * U / G * MathF.Pow(U / cp, 0.9f), us = 0.41f * U / MathF.Log(10 / z0), am0 = 0.01f * (us < CM ? 1 + MathF.Log(us / CM) : 1 + 3 * MathF.Log(us / CM)), bh = 0.5f * MathF.Max(0, am0) * CM / c * MathF.Exp(-0.25f * Sq(k / KM - 1)) * lpm;
        float spread = MathF.Tanh(MathF.Log(2) / 4 + 4 * MathF.Pow(c / cp, 2.5f) + 0.13f * us / CM * MathF.Pow(CM / c, 2.5f)), cos = (kx * MathF.Cos(angle) + kz * MathF.Sin(angle)) / k; return 1 / (2 * MathF.PI) * MathF.Pow(k, -4) * (bl + bh) * (1 + spread * (2 * cos * cos - 1)) * (cos < 0 ? 0.1f : 1);   // hardly any wave runs against the wind
    }
    static void Transform(float[] re, float[] im, int at, int step, float[] c, float[] s)
    {   // radix 2, in place, inverse
        for (int i = 1, j = 0; i < N; i++) { int bit = N >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { int p = at + i * step, q = at + j * step; (re[p], re[q]) = (re[q], re[p]); (im[p], im[q]) = (im[q], im[p]); } }
        for (int len = 2; len <= N; len <<= 1) for (int i = 0; i < N; i += len) for (int k = 0; k < len / 2; k++) { int w = k * (N / len), p = at + (i + k) * step, q = p + len / 2 * step; float x = re[q] * c[w] - im[q] * s[w], y = re[q] * s[w] + im[q] * c[w]; re[q] = re[p] - x; im[q] = im[p] - y; re[p] += x; im[p] += y; }
    }
    static Image[] Film(float side, float loop, float shortest, float longest, int seed)
    {
        var began = System.Diagnostics.Stopwatch.StartNew(); const int M = N * N; var r = new Rng((uint)(seed * 977)); float dk = Num.Tau / side; var kx = new float[M]; var kz = new float[M]; var hr = new float[M]; var hi = new float[M]; var turn = new int[M]; float Gauss() => MathF.Sqrt(-2 * MathF.Log(MathF.Max(1e-7f, r.Next()))) * MathF.Cos(Num.Tau * r.Next());
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                int q = j * N + i; kx[q] = (i < N / 2 ? i : i - N) * dk; kz[q] = (j < N / 2 ? j : j - N) * dk; float k = MathF.Sqrt(kx[q] * kx[q] + kz[q] * kz[q]), g0 = Gauss(), g1 = Gauss(); if (k < 1e-5f || i == N / 2 || j == N / 2) continue; float l = Num.Tau / k, band = Num.Smooth(shortest * 0.85f, shortest * 1.15f, l) * (1 - Num.Smooth(longest * 0.85f, longest * 1.15f, l));
                const float steep = 2.1f; /* a fresh sea and not a breeze: true to scale it lay there like oil */ float h = steep * MathF.Sqrt(MathF.Max(0, Energy(kx[q], kz[q], 12, 0.7f)) / 2) * dk * MathF.Sqrt(band); hr[q] = h * g0 / MathF.Sqrt(2); hi[q] = h * g1 / MathF.Sqrt(2); turn[q] = Math.Max(1, (int)MathF.Round(Omega(k) * loop / Num.Tau));   // whole turns in one film, so that it closes
            }
        var c = new float[N / 2]; var s = new float[N / 2]; for (int i = 0; i < N / 2; i++) { c[i] = MathF.Cos(Num.Tau * i / N); s[i] = MathF.Sin(Num.Tau * i / N); }
        var film = new float[Frames][]; var fold = new float[Frames][]; Parallel.For(0, Frames, f =>
        {
            if (Crew.Over) return;
            float[][] re = new float[4][], im = new float[4][]; for (int n = 0; n < 4; n++) { re[n] = new float[M]; im[n] = new float[M]; }
            for (int q = 0; q < M; q++)
            {
                int i = q % N, j = q / N, o = (N - j) % N * N + (N - i) % N; float k = MathF.Sqrt(kx[q] * kx[q] + kz[q] * kz[q]); if (k < 1e-5f) continue; float a0 = Num.Tau * (f * turn[q] % Frames) / Frames, a1 = Num.Tau * (f * turn[o] % Frames) / Frames, x = hr[q] * MathF.Cos(a0) + hi[q] * MathF.Sin(a0) + hr[o] * MathF.Cos(a1) + hi[o] * MathF.Sin(a1), y = hi[q] * MathF.Cos(a0) - hr[q] * MathF.Sin(a0) - hi[o] * MathF.Cos(a1) + hr[o] * MathF.Sin(a1);   // h0(k) exp(-iwt) + conj(h0(-k)) exp(iwt): runs along k
                void Two(int n, float ar, float ai, float br, float bi) { re[n][q] = ar - bi; im[n][q] = ai + br; }   // two real fields in one transform
                float ux = kx[q] / k, uz = kz[q] / k; Two(0, -kx[q] * y, kx[q] * x, -kz[q] * y, kz[q] * x); /* slopes */ Two(1, ux * y, -ux * x, uz * y, -uz * x); /* how far the water is drawn to the crests */ Two(2, kx[q] * ux * x, kx[q] * ux * y, kz[q] * uz * x, kz[q] * uz * y); Two(3, kx[q] * uz * x, kx[q] * uz * y, x, y);
            }
            for (int n = 0; n < 4; n++) { for (int j = 0; j < N; j++) Transform(re[n], im[n], j * N, 1, c, s); for (int i = 0; i < N; i++) Transform(re[n], im[n], i, N, c, s); }
            const float chop = -1.5f; float cell = side / N; var o4 = film[f] = new float[M * 3]; var fo = fold[f] = new float[M]; float At(float[] d, float u, float v) { u -= MathF.Floor(u / N) * N; v -= MathF.Floor(v / N) * N; int i = (int)u % N, j = (int)v % N, i1 = (i + 1) % N, j1 = (j + 1) % N; float fu = u - (int)u, fv = v - (int)v; return Num.Lerp(Num.Lerp(d[j * N + i], d[j * N + i1], fu), Num.Lerp(d[j1 * N + i], d[j1 * N + i1], fu), fv); }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                {   // which water has been drawn to this place? then its slope, as it stands after the drawing together
                    float u = i, v = j; for (int n = 0; n < 4; n++) { float du = chop * At(re[1], u, v) / cell, dv = chop * At(im[1], u, v) / cell; u = i + du * -1; v = j + dv * -1; }
                    float jx = 1 + chop * -1 * -At(re[2], u, v), jz = 1 + chop * -1 * -At(im[2], u, v), xz = chop * -1 * -At(re[3], u, v), det = jx * jz - xz * xz, sx = At(re[0], u, v), sz = At(im[0], u, v), safe = MathF.Max(0.35f, det); int q = j * N + i; o4[3 * q] = (jz * sx - xz * sz) / safe; o4[3 * q + 1] = (jx * sz - xz * sx) / safe; o4[3 * q + 2] = At(im[3], u, v); fo[q] = 1 - det;
                }
        });
        if (Crew.Over) return null;
        /* foam: born where the water folds, gone after a while. Twice round the film, so that the beginning knows the end */
        var foam = new float[M]; var kept = new float[Frames][]; float fade = MathF.Exp(-loop / Frames / (0.9f + 0.03f * side)); for (int f = 0; f < 2 * Frames; f++) { var now = fold[f % Frames]; for (int q = 0; q < M; q++) foam[q] = MathF.Max(foam[q] * fade, now[q]); if (f >= Frames) kept[f - Frames] = (float[])foam.Clone(); }
        float tall = 1e-4f; foreach (var p in film) for (int q = 2; q < p.Length; q += 3) tall = MathF.Max(tall, MathF.Abs(p[q])); var pics = new Image[Frames]; Parallel.For(0, Frames, f =>
        {
            if (Crew.Over) return;
            var d = new byte[M * 4]; byte B(float x) => (byte)Math.Clamp((int)MathF.Round(x * 255), 0, 255); for (int q = 0; q < M; q++) { d[4 * q] = B(0.5f + film[f][3 * q] / (2 * Slope)); d[4 * q + 1] = B(0.5f + film[f][3 * q + 1] / (2 * Slope)); d[4 * q + 2] = B(kept[f][q]); d[4 * q + 3] = B(0.5f + 0.5f * film[f][3 * q + 2] / tall); }
            var im = Image.CreateFromData(N, N, false, Image.Format.Rgba8, d); im.GenerateMipmaps(); pics[f] = im;
        });
        float v2 = 0, most = 0, folded = 0; foreach (var p in film) for (int q = 0; q < p.Length; q += 3) { v2 += p[q] * p[q] + p[q + 1] * p[q + 1]; most = MathF.Max(most, MathF.Abs(p[q])); } foreach (var p in fold) foreach (float x in p) if (x > 0.5f) folded++; Told += $"tile {side} m: slope {MathF.Sqrt(v2 / (Frames * M)):F3} on average, {most:F2} at most, {100 * folded / (Frames * M):F2} % folded, highest {tall:F3} m, {began.ElapsedMilliseconds} ms; "; return pics;
    }
    /// <summary>For tests and logs.</summary>
    public static string Told = "";
}
