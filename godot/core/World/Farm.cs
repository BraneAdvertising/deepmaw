using System; using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Fields round the town: a slanted grid of parcels where the land is gentle and free. Which is which comes from the seed; shaders/city/ground.gdshader paints the same parcels (same Angle, W, D), the hedges and
/// orchards are trees like all others.</summary>
public sealed class Farm
{
    public enum Kind : byte { None, Wheat, Ploughed, Rows, Orchard, Pasture }
    public const float Angle = 0.21f, W = 36, D = 26, Edge = 1.6f; public const int N = 48;   // Edge: the strip of grass along each side of a parcel
    static readonly float C = MathF.Cos(Angle), S = MathF.Sin(Angle);
    public readonly byte[] Parcels = new byte[N * N]; public int Count { get; private set; }
    /// <summary>Place on the slanted grid, in metres from its corner.</summary>
    static (float u, float v) To(float x, float z) => (C * x + S * z + W * N / 2, -S * x + C * z + D * N / 2);
    static (float x, float z) From(float u, float v) { u -= W * N / 2; v -= D * N / 2; return (C * u - S * v, S * u + C * v); }
    public Kind At(float x, float z) { var (u, v) = To(x, z); int i = (int)MathF.Floor(u / W), j = (int)MathF.Floor(v / D); return Of(i, j); }
    Kind Of(int i, int j) => i < 0 || j < 0 || i >= N || j >= N ? Kind.None : (Kind)Parcels[j * N + i];
    /// <summary>On the crop itself, not on the grass between two parcels.</summary>
    public Kind Crop(float x, float z) { var (u, v) = To(x, z); float a = u - MathF.Floor(u / W) * W, b = v - MathF.Floor(v / D) * D; return MathF.Min(MathF.Min(a, W - a), MathF.Min(b, D - b)) < Edge ? Kind.None : At(x, z); }

    public Farm(Island isle, uint seed, Func<float, float, bool> paved)
    {
        var r = new Rng(seed ^ 0xfa53); var n = new Noise(seed + 9); for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float dice = r.Next(), what = r.Next(), lo = 1e9f, hi = -1e9f; bool ok = true; for (int b = 0; b <= 4 && ok; b++) for (int a = 0; a <= 4 && ok; a++) { var (x, z) = From((i + a / 4f) * W + (a - 2) * 0.7f, (j + b / 4f) * D + (b - 2) * 0.7f); ok = isle.Inland(x, z) > 42 && !paved(x, z) && (MathF.Abs(x) > 130 || z < 0) /* the wood on the way from the landing beach: Town.Grove */; float h = isle.HeightAt(x, z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
                var (mx, mz) = From((i + 0.5f) * W, (j + 0.5f) * D); if (!ok || hi - lo > 9.5f || dice > 0.66f || n.Fbm(mx * 0.008f, mz * 0.008f, 2) < -0.3f) continue;
                Parcels[j * N + i] = (byte)(what < 0.28f ? Kind.Wheat : what < 0.42f ? Kind.Ploughed : what < 0.64f ? Kind.Rows : what < 0.78f ? Kind.Orchard : Kind.Pasture); Count++;
            }
    }
    /// <summary>Hedges between parcels, with gaps, now and then a tree in them; orchards in rows.</summary>
    public void Plant(uint seed, Action<float, float, float, byte> add)
    {
        var r = new Rng(seed ^ 0x4ed6); void Put(float u, float v, float size, byte form) { var (x, z) = From(u, v); add(x, z, size, form); }
        void Hedge(float u, float v, float du, float dv, float len) { bool grown = r.Chance(0.5f); float gate = r.Range(6, len - 6), tree = r.Range(4, len); for (float t = 1; t < len; t += 1.75f) { float o = r.Range(-0.2f, 0.2f), s = r.Range(0.8f, 0.98f), skip = r.Next(); if (!grown || MathF.Abs(t - gate) < 2.6f || skip < 0.05f) continue; bool tall = MathF.Abs(t - tree) < 0.9f; Put(u + du * t + dv * o, v + dv * t + du * o, tall ? 1.9f * r.Range(0.9f, 1.3f) : s, (byte)(tall ? 2 : 4)); } }
        for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
            {
                Kind k = Of(i, j); if (k != Kind.None || Of(i, j - 1) != Kind.None) Hedge(i * W, j * D, 1, 0, W); if (k != Kind.None || Of(i - 1, j) != Kind.None) Hedge(i * W, j * D, 0, 1, D);
                if (k == Kind.Orchard) for (float v = 5; v < D - 3; v += 6.2f) for (float u = 5; u < W - 3; u += 6) Put(i * W + u + r.Range(-0.3f, 0.3f), j * D + v + r.Range(-0.3f, 0.3f), r.Range(1.15f, 1.5f), 2);
            }
    }
}
