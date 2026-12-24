using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Deepmaw.Core;

/// <summary>Packs pictures into the blocks of 4 x 4 points that graphics cards read directly: BC7 (its mode 6: one line of 16 steps through each block; web: js/bc7.js) for colours, BC5 for normals. In BC7 a picture is a quarter as large on the card,
/// but such blocks hardly shrink in a zip; so the package has the small originals and the player's PC packs them once (game/Look/Prepared.cs).</summary>
public static class Blocks
{
    /// <summary>Bytes of a picture with all its smaller copies, 16 for each block.</summary>
    public static int Size(int w, int h) { int n = 0; for (; ; w = Math.Max(1, w / 2), h = Math.Max(1, h / 2)) { n += (w + 3) / 4 * ((h + 3) / 4) * 16; if (w == 1 && h == 1) return n; } }
    /// <summary>rgba: 8 bits each, the picture and after it every smaller copy down to one point. two: only red and green (BC5).</summary>
    public static void Pack(byte[] rgba, int w, int h, bool two, Span<byte> into) { int from = 0, to = 0; for (; ; w = Math.Max(1, w / 2), h = Math.Max(1, h / 2)) { int n = (w + 3) / 4 * ((h + 3) / 4) * 16; One(rgba.AsSpan(from, w * h * 4), w, h, two, into.Slice(to, n)); from += w * h * 4; to += n; if (w == 1 && h == 1) return; } }
    static void One(ReadOnlySpan<byte> p, int w, int h, bool two, Span<byte> o)
    {
        var px = MemoryMarshal.Cast<byte, uint>(p); var q = MemoryMarshal.Cast<byte, ulong>(o); Span<uint> b = stackalloc uint[16]; int at = 0;
        for (int y = 0; y < h; y += 4) for (int x = 0; x < w; x += 4, at += 2)
            {
                for (int j = 0; j < 4; j++) { int r = Math.Min(y + j, h - 1) * w; if (x + 4 <= w) px.Slice(r + x, 4).CopyTo(b.Slice(j * 4, 4)); else for (int i = 0; i < 4; i++) b[j * 4 + i] = px[r + Math.Min(x + i, w - 1)]; }
                if (two) { q[at] = Bc4(b, 0); q[at + 1] = Bc4(b, 8); } else Bc7(b, out q[at], out q[at + 1]);
            }
    }
    static ulong Bc4(ReadOnlySpan<uint> b, int shift)
    {
        int lo = 255, hi = 0; for (int i = 0; i < 16; i++) { int v = (int)(b[i] >> shift & 255); if (v < lo) lo = v; if (v > hi) hi = v; } ulong r = (uint)hi | (uint)lo << 8; if (hi == lo) return r;
        int d = hi - lo; for (int i = 0; i < 16; i++) { int v = (int)(b[i] >> shift & 255), k = ((hi - v) * 14 + d) / (2 * d); r |= (ulong)(uint)(k == 0 ? 0 : k == 7 ? 1 : k + 1) << (16 + 3 * i); } return r;
    }

    static readonly int[] W = { 0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64 };
    [InlineArray(16)] struct Steps { int a; }
    static void Quant(Vector4 v, out Vector4 e, out int p)
    {
        /* seven bits a channel and one shared lowest bit: whichever of the two is nearer */
        var q0 = Vector4.Clamp(Floor(v * 0.5f + new Vector4(0.5f)), Vector4.Zero, new(127)) * 2; var q1 = Vector4.Clamp(Floor((v - Vector4.One) * 0.5f + new Vector4(0.5f)), Vector4.Zero, new(127)) * 2 + Vector4.One;
        if (Vector4.DistanceSquared(v, q0) <= Vector4.DistanceSquared(v, q1)) { e = q0; p = 0; } else { e = q1; p = 1; }
    }
    static Vector4 Floor(Vector4 v) => Vector4.Truncate(v);   /* nothing below 0 comes here; Vector128 is not allowed in core: godot/test/same */
    static float Fit(ReadOnlySpan<Vector4> c, Vector4 a, Vector4 b, out Vector4 A, out Vector4 B, out int p0, out int p1, Span<int> ix, ReadOnlySpan<int> w)
    {
        Quant(a, out A, out p0); Quant(b, out B, out p1); var d = B - A; float l = Vector4.Dot(d, d), err = 0, il = l > 0 ? 15 / l : 0; Span<Vector4> line = stackalloc Vector4[16]; for (int j = 0; j < 16; j++) line[j] = Floor(((64 - w[j]) * A + w[j] * B + new Vector4(32)) * (1 / 64f));
        for (int i = 0; i < 16; i++)
        {
            int g = (int)(Math.Clamp(Vector4.Dot(c[i] - A, d) * il, 0, 15) + 0.5f), bi = g; float be = Vector4.DistanceSquared(line[g], c[i]); if (g > 0) { float e = Vector4.DistanceSquared(line[g - 1], c[i]); if (e < be) { be = e; bi = g - 1; } } if (g < 15) { float e = Vector4.DistanceSquared(line[g + 1], c[i]); if (e < be) { be = e; bi = g + 1; } }
            ix[i] = bi; err += be;
        }
        return err;
    }
    static void Bc7(ReadOnlySpan<uint> b, out ulong lo, out ulong hi)
    {
        Span<Vector4> c = stackalloc Vector4[16]; var m = Vector4.Zero; for (int i = 0; i < 16; i++) { uint u = b[i]; m += c[i] = new(u & 255, u >> 8 & 255, u >> 16 & 255, u >> 24); } m /= 16;
        Vector4 r0 = default, r1 = default, r2 = default, r3 = default; for (int i = 0; i < 16; i++) { var d = c[i] - m; r0 += d.X * d; r1 += d.Y * d; r2 += d.Z * d; r3 += d.W * d; }
        var ax = r0; float most = r0.X; if (r1.Y > most) { ax = r1; most = r1.Y; } if (r2.Z > most) { ax = r2; most = r2.Z; } if (r3.W > most) ax = r3;
        for (int k = 0; k < 6; k++) { ax = new(Vector4.Dot(r0, ax), Vector4.Dot(r1, ax), Vector4.Dot(r2, ax), Vector4.Dot(r3, ax)); float l = ax.Length(); if (l < 1e-6f) break; ax /= l; }
        float t0 = 1e9f, t1 = -1e9f; for (int i = 0; i < 16; i++) { float t = Vector4.Dot(c[i] - m, ax); if (t < t0) t0 = t; if (t > t1) t1 = t; }
        ReadOnlySpan<int> w = W; Span<int> ix = stackalloc int[16], best = stackalloc int[16]; Vector4 all = new(255); float err = Fit(c, Vector4.Clamp(m + ax * t0, Vector4.Zero, all), Vector4.Clamp(m + ax * t1, Vector4.Zero, all), out var A, out var B, out int p0, out int p1, ix, w); ix.CopyTo(best);
        for (int n = 0; n < 3 && err > 0; n++)   // the best line for these steps, then the best steps for that line
        {
            float aa = 0, ab = 0, bb = 0; Vector4 xa = default, xb = default; for (int i = 0; i < 16; i++) { float s = w[ix[i]] / 64f, v = 1 - s; aa += v * v; ab += v * s; bb += s * s; xa += v * c[i]; xb += s * c[i]; }
            float D = aa * bb - ab * ab; if (MathF.Abs(D) < 1e-4f) break; float e = Fit(c, Vector4.Clamp((xa * bb - xb * ab) / D, Vector4.Zero, all), Vector4.Clamp((xb * aa - xa * ab) / D, Vector4.Zero, all), out var A2, out var B2, out int q0, out int q1, ix, w);
            if (e >= err) break; err = e; A = A2; B = B2; p0 = q0; p1 = q1; ix.CopyTo(best);
        }
        if (best[0] > 7) { (A, B) = (B, A); (p0, p1) = (p1, p0); for (int i = 0; i < 16; i++) best[i] = 15 - best[i]; }   // the first step is stored without its top bit
        ulong E(float v) => (ulong)(int)v >> 1; lo = 64 | E(A.X) << 7 | E(B.X) << 14 | E(A.Y) << 21 | E(B.Y) << 28 | E(A.Z) << 35 | E(B.Z) << 42 | E(A.W) << 49 | E(B.W) << 56 | (ulong)p0 << 63;
        hi = (ulong)p1 | (ulong)best[0] << 1; for (int i = 1; i < 16; i++) hi |= (ulong)best[i] << (4 * i);
    }
}
