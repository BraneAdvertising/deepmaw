using System;

namespace Deepmaw.Core;

/// <summary>What fallen houses leave on the ground: heights above it on a grid of 3 m over the town. The picture draws these heights and the monsters walk on them, so both agree.
/// Kept in whole numbers (4096 to the metre): online, two masses that land in one step are added in another order by a guest than by the host, and the ground must still be the same.</summary>
public sealed class Mounds
{
    public const float Cell = 3, Most = 8; public const int Chunk = 16, Chunks = 38, N = Chunk * Chunks; const float Half = N * Cell / 2;
    /// <summary>Cubic metres of rubble a room of a house leaves: the rest of it was air.</summary>
    public const float PerRoom = 7f;
    /// <summary>How wide so many cubic metres lie at the least: rubble does not stand steeper than about four in ten, piled into a narrower ring it made cones.</summary>
    public static float Foot(float volume) => MathF.Cbrt(volume / 0.42f);
    const float Unit = 4096; readonly int[] h = new int[N * N]; static float Metres(int q) => Math.Clamp(q / Unit, 0, Most);
    /// <summary>Counts up whenever a piece of the ground changes; 0: nothing lies there.</summary>
    public readonly int[] Version = new int[Chunks * Chunks]; public int Changes; public double Volume, Lost, Dug;

    /// <summary>The middle of this field, metres; the first island's lies at 0, 0.</summary>
    public readonly float Cx, Cz; public Mounds() { } Mounds(float x, float z) { Cx = x; Cz = z; }
    /// <summary>Its island is swallowed: nothing lies there any more.</summary>
    public bool Sunk;
    /* The towns of the far islands have fields of their own, made when the first wall falls there. Asked and filled through this one. */
    (float X, float Z, int Isle, Mounds Is)[] far = Array.Empty<(float, float, int, Mounds)>(); public int Fields { get; private set; }
    /// <summary>The fields of the far islands that have been made; null: not yet.</summary>
    public Mounds Far(int i) => far[i].Is; public int Lands => far.Length;
    internal void Islands(System.Collections.Generic.IEnumerable<(float X, float Z, int Isle)> at) { var l = new System.Collections.Generic.List<(float, float, int, Mounds)>(); foreach (var (x, z, i) in at) l.Add((MathF.Round(x), MathF.Round(z), i, null)); far = l.ToArray(); }
    internal void Sink(int isle) { if (isle < 0) Sunk = true; else foreach (var f in far) if (f.Isle == isle && f.Is != null) f.Is.Sunk = true; }
    static bool Out(float x, float z) => MathF.Abs(x) > Half || MathF.Abs(z) > Half;
    int Land(float x, float z) { for (int i = 0; i < far.Length; i++) if (!Out(x - far[i].X, z - far[i].Z)) return i; return -1; }
    public float Node(int i, int k) => i < 0 || k < 0 || i >= N || k >= N ? 0 : Metres(h[k * N + i]);
    public static float At(int i) => i * Cell - Half;
    /// <summary>All of it in one number, to compare two computers.</summary>
    public ulong Sum() { ulong s = 14695981039346656037; for (int i = 0; i < h.Length; i++) if (h[i] != 0) s = ((s ^ (uint)i) * 1099511628211 ^ (uint)h[i]) * 1099511628211; for (int i = 0; i < far.Length; i++) if (far[i].Is is { } m) s = (s ^ (uint)(i + 1)) * 1099511628211 ^ m.Sum(); return s; }
    /// <summary>Metres of rubble above the ground.</summary>
    public float HeightAt(float x, float z)
    {
        if (far.Length > 0 && Out(x, z)) { int f = Land(x, z); return f < 0 || far[f].Is is not { } m ? 0 : m.HeightAt(x - m.Cx, z - m.Cz); } if (Sunk) return 0;
        float u = (x + Half) / Cell, v = (z + Half) / Cell; int i = (int)MathF.Floor(u), k = (int)MathF.Floor(v); u -= i; v -= k;
        return (Node(i, k) * (1 - u) + Node(i + 1, k) * u) * (1 - v) + (Node(i, k + 1) * (1 - u) + Node(i + 1, k + 1) * u) * v;
    }
    /// <summary>Takes away what one Add with the same numbers has put there.</summary>
    public void Take(float x, float z, float r, float volume) { Add(x, z, x, z, r, -volume); Dug += volume; }
    /// <summary>Spreads so many cubic metres round the line from a to b, high along it and running out at r.</summary>
    public void Add(float ax, float az, float bx, float bz, float r, float volume)
    {
        if (far.Length > 0 && Out((ax + bx) / 2, (az + bz) / 2)) { int f = Land((ax + bx) / 2, (az + bz) / 2); if (f < 0) { Lost += volume; return; } if (far[f].Is == null) { far[f].Is = new Mounds(far[f].X, far[f].Z); Fields++; } var m = far[f].Is; m.Add(ax - m.Cx, az - m.Cz, bx - m.Cx, bz - m.Cz, r, volume); Changes++; return; }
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
