using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Two tiling pictures made at the start: ripples (slope x, slope z, height) from many small waves that fit the tile, and foam (how thick, slope x, slope z) from bubbles of three sizes.</summary>
public static class SeaTiles
{
    const int S = 512;
    /// <summary>Begins both on other threads; they are the same in every match and stay (2 MB).</summary>
    public static void Begin() { lock (gate) { ripples ??= Crew.Run(MakeRipples); foam ??= Crew.Run(MakeFoam); } } static Task<Image> ripples, foam; static readonly object gate = new();
    public static ImageTexture Ripples() { Begin(); return ImageTexture.CreateFromImage(ripples.Result); }
    public static ImageTexture Foam() { Begin(); return ImageTexture.CreateFromImage(foam.Result); }
    static Image MakeRipples()
    {
        const int M = 110; var r = new Rng(991); var kx = new int[M]; var kz = new int[M]; var a = new float[M]; var ph = new float[M];
        for (int i = 0; i < M; i++) { float n = 2.5f * MathF.Pow(20, r.Range(0, 1)), th = (r.Range(-1, 1) + r.Range(-1, 1)) * 0.95f + 0.7f; kx[i] = (int)MathF.Round(n * MathF.Cos(th)); kz[i] = (int)MathF.Round(n * MathF.Sin(th)); if (kx[i] == 0 && kz[i] == 0) kx[i] = 3; a[i] = MathF.Pow(kx[i] * kx[i] + kz[i] * kz[i], -0.62f); ph[i] = r.Range(0, Num.Tau); }
        var h = new float[S * S]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) { float y = 0; for (int m = 0; m < M; m++) { int q = (kx[m] * i + kz[m] * j) & (S - 1); y += a[m] * MathF.Sin(q * Num.Tau / S + ph[m]); } h[j * S + i] = y; } });
        return Pack(h, false);
    }
    static Image MakeFoam()
    {
        var h = new float[S * S]; int[] cells = { 9, 21, 47 }; float[] wt = { 0.5f, 0.32f, 0.18f }; var pts = new Vector2[3][]; var r = new Rng(77);
        for (int o = 0; o < 3; o++) { pts[o] = new Vector2[cells[o] * cells[o]]; for (int i = 0; i < pts[o].Length; i++) pts[o][i] = new Vector2(r.Range(0, 1), r.Range(0, 1)); }
        Parallel.For(0, S, j => { for (int i = 0; i < S; i++) { float y = 0; for (int o = 0; o < 3; o++) { int c = cells[o]; float u = (float)i / S * c, v = (float)j / S * c; if (o < 2) { u += 0.35f * MathF.Sin(v * Num.Tau / c * 3); v += 0.35f * MathF.Sin(u * Num.Tau / c * 2); } int iu = (int)MathF.Floor(u), iv = (int)MathF.Floor(v); float d1 = 9, d2 = 9;
                for (int b = -1; b <= 1; b++) for (int e = -1; e <= 1; e++) { int x = iu + e, z = iv + b; var p = pts[o][((z % c + c) % c) * c + (x % c + c) % c]; float dx = x + p.X - u, dz = z + p.Y - v, d = MathF.Sqrt(dx * dx + dz * dz); if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d; }
                y += wt[o] * MathF.Exp(-(d2 - d1) * 4.2f); } h[j * S + i] = y; } });   // foam lies in threads between bubbles
        return Pack(h, true);
    }
    static Image Pack(float[] h, bool foam)
    {
        float lo = float.MaxValue, hi = float.MinValue, sq = 0; var gx = new float[S * S]; var gz = new float[S * S]; for (int k = 0; k < h.Length; k++) { lo = MathF.Min(lo, h[k]); hi = MathF.Max(hi, h[k]); }
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int k = j * S + i; gx[k] = h[j * S + (i + 1 & S - 1)] - h[j * S + (i - 1 & S - 1)]; gz[k] = h[(j + 1 & S - 1) * S + i] - h[(j - 1 & S - 1) * S + i]; sq += gx[k] * gx[k] + gz[k] * gz[k]; }
        float n = 0.17f / MathF.Sqrt(sq / (2 * h.Length)); var b = new byte[h.Length * 3]; byte B(float v) => (byte)Math.Clamp(v * 255 + 0.5f, 0, 255);
        for (int k = 0; k < h.Length; k++) { float y = B((h[k] - lo) / (hi - lo)), u = B(0.5f + gx[k] * n), v = B(0.5f + gz[k] * n); b[k * 3] = (byte)(foam ? y : u); b[k * 3 + 1] = (byte)(foam ? u : v); b[k * 3 + 2] = (byte)(foam ? v : y); }
        var im = Image.CreateFromData(S, S, false, Image.Format.Rgb8, b); im.GenerateMipmaps(); return im;
    }
}
