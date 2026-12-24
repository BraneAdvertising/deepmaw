using System;
namespace Deepmaw.Core.Story;

/// <summary>The crossings of a town as columns (streets along z) and rows (streets along x), and which of them have a street between them.</summary>
public sealed class Crossings
{
    readonly float[] xs, zs; readonly bool[] open, east, south;
    /// <param name="paved">is there street at this point?</param>
    public Crossings(float[] xs, float[] zs, Func<float, float, bool> paved)
    {
        this.xs = xs; this.zs = zs; int n = xs.Length, m = zs.Length; open = new bool[n * m]; east = new bool[n * m]; south = new bool[n * m];
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { open[j * n + i] = paved(xs[i], zs[j]); bool Way(float x, float z) { for (int k = 1; k < 6; k++) if (!paved(xs[i] + (x - xs[i]) * k / 6, zs[j] + (z - zs[j]) * k / 6)) return false; return true; } if (i + 1 < n) east[j * n + i] = Way(xs[i + 1], zs[j]); if (j + 1 < m) south[j * n + i] = Way(xs[i], zs[j + 1]); }
    }
    /// <summary>The stand-in town of core/Modes/BlockTown: a crossing every 64 m.</summary>
    public static Crossings Grid(World w) { int half = (int)(w.Island.R0 * 1.3f / Scatter.Block) + 1; var a = new float[2 * half + 1]; for (int i = 0; i < a.Length; i++) a[i] = (i - half) * Scatter.Block; return new(a, a, (x, z) => w.Island.Inland(x, z) > 34); }
    /// <summary>The town of core/City/Town.cs: a boulevard, streets along z at +-(118 + 104 k), streets along x every 72 m.</summary>
    public static Crossings Of(Town t)
    {
        const int side = 6; var a = new float[2 * side + 1]; for (int k = 1; k <= side; k++) { a[side + k] = Town.HalfBoulevard + Town.BlockW + Town.Street / 2 + (k - 1) * Town.PitchX; a[side - k] = -a[side + k]; } var b = new float[Town.Rows + 1]; for (int j = 0; j < b.Length; j++) b[j] = (j - Town.HalfRows) * Town.PitchZ;
        return new(a, b, (x, z) => t.Paved(x, z) && !t.Solid(x, t.Island.HeightAt(x, z) + 1, z));
    }
    public int Columns => xs.Length; public int Rows => zs.Length; public float X(int i) => xs[i]; public float Z(int j) => zs[j];
    static int Near(float[] a, float v) { int b = 0; for (int i = 1; i < a.Length; i++) if (MathF.Abs(a[i] - v) < MathF.Abs(a[b] - v)) b = i; return b; }
    public int Column(float x) => Near(xs, x); public int Row(float z) => Near(zs, z);
    public bool Open(int i, int j) => i >= 0 && j >= 0 && i < xs.Length && j < zs.Length && open[j * xs.Length + i];
    /// <summary>Is there a street between two crossings next to each other?</summary>
    public bool Joined(int i, int j, int x, int z) => x != i ? east[j * xs.Length + Math.Min(i, x)] : south[Math.Min(j, z) * xs.Length + i];
}
