using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Where the reefs of the island stand (web: js/sealife.js reefHead). A patch reef: heads of dead coral rock crowded with living corals, rubble round the foot, bare rippled sand between them.
/// Plain lists, made once from the seed; the view draws them, the rules may eat from them.</summary>
public sealed class Reef
{
    public enum Kind : byte { Head, Rubble, Branch, Table, Brain, Fan, Sponge, Soft }
    public const int Kinds = 8;
    /// <summary>One piece: place, turn, size in metres, height share, and a number 0..1 for its colour.</summary>
    public readonly record struct Piece(Kind Kind, float X, float Y, float Z, float Yaw, float Size, float Tall, float Tint);
    public readonly List<Piece> Pieces = new();
    public int Heads { get; private set; }
    const float Spacing = 6.6f, From = 3.6f, To = 24;

    /// <summary>Uneven, about -1..1, the same shape for every head.</summary>
    static float Lump(float x, float z, float k, float s) => 0.55f * MathF.Sin(k * x + 1.7f * s + 1.3f * MathF.Sin(k * 0.8f * z + s)) * MathF.Sin(k * 1.1f * z + s) + 0.45f * MathF.Sin(2.3f * s + MathF.Sin(k * 1.6f * x)) * MathF.Sin(k * 1.7f * x + k * 1.3f * z - s);
    /// <summary>Height of a head of radius 1 at (x, z): steep at the rim, uneven on top; the rim goes deep into the sand, because the bed slopes.</summary>
    public static float HeadY(float x, float z)
    {
        float r = x * x + z * z; if (r >= 1) return -0.42f;
        return MathF.Pow(1 - r, 0.42f) * (0.34f + 0.15f * Lump(x, z, 3.1f, 4) + 0.05f * Lump(x, z, 8.3f, 1)) - 0.42f * MathF.Pow(r, 3.5f);
    }
    static readonly (Kind kind, float share, float small, float big)[] Mix =
        { (Kind.Branch, 5, 0.45f, 1.25f), (Kind.Table, 2.0f, 0.45f, 1.35f), (Kind.Brain, 3.2f, 0.35f, 1.2f), (Kind.Fan, 1.3f, 0.6f, 1.2f), (Kind.Soft, 3.2f, 0.35f, 0.8f), (Kind.Sponge, 1.2f, 0.4f, 0.9f) };

    public Reef(Island isle, uint seed)
    {
        var noise = new Noise(seed + 977); float all = 0; foreach (var m in Mix) all += m.share; int n = (int)(isle.Half / Spacing);
        for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++)
            {
                var r = new Rng((uint)(seed * 31 + (i + 4096) * 73856093 + (j + 4096) * 19349663)); if (r.Chance(0.14f)) continue;
                float x = (i + r.Range(0.15f, 0.85f)) * Spacing, z = (j + r.Range(0.15f, 0.85f)) * Spacing, y = isle.HeightAt(x, z); if (y > -From || y < -To) continue;
                if (isle.Harbour(MathF.Atan2(z, x)) > 0.2f || noise.Fbm(x / 70 + 11, z / 70 - 4, 3) < -0.06f) continue;   // reefs come in patches, none in the harbour
                Head(isle, r, x, y, z, all);
            }
    }
    void Head(Island isle, Rng r, float x, float y, float z, float all)
    {
        float big = MathF.Min(1.3f + 2.1f * MathF.Pow(r.Next(), 1.5f), (-y - 1.4f) / 1.1f), yaw = r.Range(0, Num.Tau), tall = r.Range(0.75f, 1.35f), c = MathF.Cos(yaw), s = MathF.Sin(yaw); if (big < 0.7f) return;
        Heads++; Pieces.Add(new Piece(Kind.Head, x, y, z, yaw, big, tall, r.Next())); int n = (int)(8 + 4.6f * big * big);
        for (int i = 0; i < n; i++)
        {   // a spiral with some disorder: they crowd, but none stands in another
            float d = 0.93f * MathF.Sqrt((i + 0.6f) / n), a = i * 2.39996f + 0.5f * r.Next(), hx = MathF.Cos(a) * d, hz = MathF.Sin(a) * d, q = r.Next() * all; var m = Mix[0]; foreach (var k in Mix) { q -= k.share; if (q <= 0) { m = k; break; } }
            Pieces.Add(new Piece(m.kind, x + (hx * c + hz * s) * big, y + HeadY(hx, hz) * tall * big - 0.05f, z + (hz * c - hx * s) * big, r.Range(0, Num.Tau), Num.Lerp(m.small, m.big, MathF.Pow(r.Next(), 1.4f)), r.Range(0.8f, 1.15f), r.Next()));
        }
        for (int i = 0; i < 7; i++) { float a = r.Range(0, Num.Tau), d = big * r.Range(0.95f, 1.6f), px = x + MathF.Cos(a) * d, pz = z + MathF.Sin(a) * d, u = r.Next(); Pieces.Add(new Piece(Kind.Rubble, px, isle.HeightAt(px, pz) + 0.02f, pz, r.Range(0, Num.Tau), 0.12f + 0.4f * u * u, 1, r.Next())); }
    }
}
