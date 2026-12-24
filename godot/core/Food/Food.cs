using System;

namespace Deepmaw.Core;

/// <summary>What can be eaten or crushed. Numbers above 15 are free for the lanes.</summary>
public enum FoodKind : byte { Person, Car, Truck, Tree, Lamp, Bench, Boat, Animal, Fish, Police, Tank, Debris }

/// <summary>Every small thing in the world, in arrays so that tens of thousands cost little. A grid finds what is near.
/// Size is the radius that decides who can eat it (a monster of radius R eats up to 1.25 R, web: EAT_MAX).</summary>
public sealed class Food
{
    public const float GridCell = 16;
    public int Count { get; private set; }
    public float[] X = new float[1024], Y = new float[1024], Z = new float[1024], Yaw = new float[1024], Size = new float[1024], Mass = new float[1024];
    public byte[] Kind = new byte[1024]; public bool[] Alive = new bool[1024];
    int[] next = new int[1024], cellOf = new int[1024]; readonly int[] head; readonly int side; readonly float half;
    public float MaxSize { get; private set; }

    public Food(float worldHalf) { half = worldHalf; side = (int)MathF.Ceiling(2 * half / GridCell) + 1; head = new int[side * side]; Array.Fill(head, -1); }

    int CellAt(float x, float z) => Math.Clamp((int)((z + half) / GridCell), 0, side - 1) * side + Math.Clamp((int)((x + half) / GridCell), 0, side - 1);

    public int Add(FoodKind kind, float x, float y, float z, float yaw, float size, float massMul = 1)
    {
        if (Count == X.Length) Grow();
        int i = Count++; X[i] = x; Y[i] = y; Z[i] = z; Yaw[i] = yaw; Size[i] = size; Mass[i] = Growth.MassOf(size) * massMul; Kind[i] = (byte)kind; Alive[i] = true;
        MaxSize = MathF.Max(MaxSize, size); Link(i, CellAt(x, z)); return i;
    }
    void Grow()
    {
        int n = X.Length * 2; Array.Resize(ref X, n); Array.Resize(ref Y, n); Array.Resize(ref Z, n); Array.Resize(ref Yaw, n); Array.Resize(ref Size, n); Array.Resize(ref Mass, n); Array.Resize(ref Kind, n); Array.Resize(ref Alive, n); Array.Resize(ref next, n); Array.Resize(ref cellOf, n);
    }
    void Link(int i, int c) { cellOf[i] = c; next[i] = head[c]; head[c] = i; }
    void Unlink(int i)
    {
        int c = cellOf[i], p = head[c]; if (p == i) { head[c] = next[i]; return; }
        while (p >= 0) { if (next[p] == i) { next[p] = next[i]; return; } p = next[p]; }
    }
    /// <summary>Moves a thing; only touches the grid when it changes cell.</summary>
    public void Move(int i, float x, float y, float z, float yaw) { X[i] = x; Y[i] = y; Z[i] = z; Yaw[i] = yaw; int c = CellAt(x, z); if (c != cellOf[i]) { Unlink(i); Link(i, c); } }
    public void Remove(int i) { if (!Alive[i]) return; Alive[i] = false; Unlink(i); }

    /// <summary>Fills found with everything alive whose edge lies within r of the point; returns how many.</summary>
    public int Near(float x, float z, float r, Span<int> found)
    {
        int n = 0; float q = r + MaxSize;
        int i0 = Math.Clamp((int)((x - q + half) / GridCell), 0, side - 1), i1 = Math.Clamp((int)((x + q + half) / GridCell), 0, side - 1);
        int j0 = Math.Clamp((int)((z - q + half) / GridCell), 0, side - 1), j1 = Math.Clamp((int)((z + q + half) / GridCell), 0, side - 1);
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                for (int e = head[j * side + i]; e >= 0; e = next[e])
                {
                    float dx = X[e] - x, dz = Z[e] - z, rr = r + Size[e];
                    if (dx * dx + dz * dz < rr * rr) { found[n++] = e; if (n == found.Length) return n; }
                }
        return n;
    }
}
