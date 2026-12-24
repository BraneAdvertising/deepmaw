using System;

namespace Deepmaw.Core;

/// <summary>What fallen houses leave on the ground: heights above it on a grid of 3 m over the town. The picture draws these heights and the monsters walk on them, so both agree.
/// Kept in whole numbers (4096 to the metre): online, two masses that land in one step are added in another order by a guest than by the host, and the ground must still be the same.</summary>
public sealed class Mounds
{
    public const float Cell = 3, Most = 8; public const int Chunk = 16, Chunks = 38, N = Chunk * Chunks; const float Half = N * Cell / 2;
    /// <summary>Cubic metres of rubble a room of a house leaves: the rest of it was air.</summary>
    public const float PerRoom = 5.4f;
    const float Unit = 4096; readonly int[] h = new int[N * N]; static float Metres(int q) => Math.Clamp(q / Unit, 0, Most);
    /// <summary>Counts up whenever a piece of the ground changes; 0: nothing lies there.</summary>
    public readonly int[] Version = new int[Chunks * Chunks]; public int Changes; public double Volume, Lost, Dug;

    public float Node(int i, int k) => i < 0 || k < 0 || i >= N || k >= N ? 0 : Metres(h[k * N + i]);
    public static float At(int i) => i * Cell - Half;
    /// <summary>All of it in one number, to compare two computers.</summary>
    public ulong Sum() { ulong s = 14695981039346656037; for (int i = 0; i < h.Length; i++) if (h[i] != 0) s = ((s ^ (uint)i) * 1099511628211 ^ (uint)h[i]) * 1099511628211; return s; }
    /// <summary>Metres of rubble above the ground.</summary>
    public float HeightAt(float x, float z)
    {
        float u = (x + Half) / Cell, v = (z + Half) / Cell; int i = (int)MathF.Floor(u), k = (int)MathF.Floor(v); u -= i; v -= k;
        return (Node(i, k) * (1 - u) + Node(i + 1, k) * u) * (1 - v) + (Node(i, k + 1) * (1 - u) + Node(i + 1, k + 1) * u) * v;
    }
    /// <summary>Takes away what one Add with the same numbers has put there.</summary>
    public void Take(float x, float z, float r, float volume) { Add(x, z, x, z, r, -volume); Dug += volume; }
    /// <summary>Spreads so many cubic metres round the line from a to b, high along it and running out at r.</summary>
    public void Add(float ax, float az, float bx, float bz, float r, float volume)
    {
        int i0 = Math.Max(0, (int)((MathF.Min(ax, bx) - r + Half) / Cell)), i1 = Math.Min(N - 1, (int)((MathF.Max(ax, bx) + r + Half) / Cell) + 1), k0 = Math.Max(0, (int)((MathF.Min(az, bz) - r + Half) / Cell)), k1 = Math.Min(N - 1, (int)((MathF.Max(az, bz) + r + Half) / Cell) + 1);
        float dx = bx - ax, dz = bz - az, l = dx * dx + dz * dz, sum = 0; for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++) sum += Weight(i, k); if (sum <= 0) { Lost += volume; return; }
        float each = volume / sum / (Cell * Cell); for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++) { float w = Weight(i, k); if (w <= 0) continue; float was = Metres(h[k * N + i]), now = Metres(h[k * N + i] += (int)MathF.Round(w * each * Unit)); Volume += (now - was) * Cell * Cell; Lost += (w * each - (now - was)) * Cell * Cell; }
        for (int k = Math.Max(0, k0 - 1) / Chunk; k <= k1 / Chunk; k++) for (int i = Math.Max(0, i0 - 1) / Chunk; i <= i1 / Chunk; i++) Version[k * Chunks + i]++; Changes++;
        float Weight(int i, int k)
        {
            float x = At(i) - ax, z = At(k) - az, t = l > 0 ? Math.Clamp((x * dx + z * dz) / l, 0, 1) : 0; x -= dx * t; z -= dz * t; float d = 1 - MathF.Sqrt(x * x + z * z) / r; if (d <= 0) return 0;
            uint q = (uint)(i * 73856093 ^ k * 19349663); q ^= q >> 13; q *= 0x5bd1e995; q ^= q >> 15; return d * (0.55f + 0.9f * (q & 1023) / 1023f);
        }
    }
}
