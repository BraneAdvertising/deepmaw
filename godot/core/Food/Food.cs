using System;

namespace Deepmaw.Core;

/// <summary>What can be eaten or crushed. Numbers above 15 are free for the lanes.</summary>
public enum FoodKind : byte { Person, Car, Truck, Tree, Lamp, Bench, Boat, Animal, Fish, Police, Tank, Debris, Rock }

/// <summary>Every small thing in the world, in arrays so that tens of thousands cost little. A grid finds what is near.
/// Size is the radius that decides who can eat it (a monster of radius R eats up to 1.25 R, web: EAT_MAX).</summary>
public sealed class Food
{
    public const float GridCell = 16;
    /// <summary>Large things lie in grids of their own, each 101 by 101 cells: from 20 m on (ships, houses of far towns, islands) 1 km a cell out to 50 km; the lands of the next sea 22 km a cell out to 1100 km;
    /// the lands of the whole Earth 440 km a cell out to 22 000 km; the solar system and the cosmos 9500 km and 203 000 km a cell. A thing goes to the first grid that is wide enough for its size and its place.</summary>
    public const float Large = 20; const int Side = 101, Code = 20000;
    sealed class Outer { public readonly float Below, Cell, Half; public readonly int[] Head = new int[Side * Side]; public float Max; public Outer(float below, float cell, float half) { Below = below; Cell = cell; Half = half; Array.Fill(Head, -1); } public int At(float v) => Math.Clamp((int)((v + Half) / Cell), 0, Side - 1); }
    readonly Outer[] outer = new Outer[5]; static readonly (float below, float cell, float half)[] Outers = { (3200, 1000, 50000), (68000, 22000, 1111000), (1.46e6f, 440000, 2.222e7f), (3.1e7f, 9.5e6f, 4.8e8f), (float.MaxValue, 2.03e8f, 1.025e10f) };
    public int Count { get; private set; }
    public float[] X = new float[1024], Y = new float[1024], Z = new float[1024], Yaw = new float[1024], Size = new float[1024], Mass = new float[1024];
    public byte[] Kind = new byte[1024]; public bool[] Alive = new bool[1024];
    /// <summary>A tree that was pushed over: it lies there, in nobody's way, until it is eaten. FallYaw: where its top points.</summary>
    public bool[] Felled = new bool[1024]; public float[] FallYaw = new float[1024];
    /// <summary>Which tree it is, for the picture only: 0 as the dice and the height fall, 1 fir, 2 oak, 3 birch, 4 bush. Whoever lays out a street sets it right after Add.</summary>
    public byte[] Form = new byte[1024];
    /// <summary>It is still there, but nobody finds it: a person inside a house.</summary>
    public bool[] Hidden = new bool[1024];
    int[] next = new int[1024], cellOf = new int[1024]; readonly int[] head; readonly int side; readonly float half;
    public float MaxSize { get; private set; } float maxSolid;

    public Food(float worldHalf) { half = worldHalf; side = (int)MathF.Ceiling(2 * half / GridCell) + 1; head = new int[side * side]; Array.Fill(head, -1); }

    int OuterAt(float size, float x, float z)
    {
        int g = 0; while (g < 4 && (size >= Outers[g].below || MathF.Abs(x) >= Outers[g].half || MathF.Abs(z) >= Outers[g].half)) g++;
        var o = outer[g] ??= new Outer(Outers[g].below, Outers[g].cell, Outers[g].half); o.Max = MathF.Max(o.Max, size); return -2 - Code * g - (o.At(z) * Side + o.At(x));
    }
    int CellAt(float x, float z) => Math.Clamp((int)((z + half) / GridCell), 0, side - 1) * side + Math.Clamp((int)((x + half) / GridCell), 0, side - 1);

    public int Add(FoodKind kind, float x, float y, float z, float yaw, float size, float massMul = 1)
    {
        if (Count == X.Length) Grow();
        int i = Count++; X[i] = x; Y[i] = y; Z[i] = z; Yaw[i] = yaw; Size[i] = size; Mass[i] = Growth.MassOf(size) * massMul; Kind[i] = (byte)kind; Alive[i] = true;
        if (size >= Large) Link(i, OuterAt(size, x, z)); else { MaxSize = MathF.Max(MaxSize, size); Link(i, CellAt(x, z)); }
        maxSolid = MathF.Max(maxSolid, Solid(i)); return i;
    }
    void Grow()
    {
        int n = X.Length * 2; Array.Resize(ref X, n); Array.Resize(ref Y, n); Array.Resize(ref Z, n); Array.Resize(ref Yaw, n); Array.Resize(ref Size, n); Array.Resize(ref Mass, n); Array.Resize(ref Kind, n); Array.Resize(ref Alive, n); Array.Resize(ref Felled, n); Array.Resize(ref FallYaw, n); Array.Resize(ref Form, n); Array.Resize(ref Hidden, n); Array.Resize(ref next, n); Array.Resize(ref cellOf, n);
    }
    ref int Head(int c) { if (c >= 0) return ref head[c]; int k = -2 - c; return ref outer[k / Code].Head[k % Code]; }
    void Link(int i, int c) { cellOf[i] = c; ref int h = ref Head(c); next[i] = h; h = i; }
    void Unlink(int i)
    {
        int c = cellOf[i]; ref int h = ref Head(c); int p = h; if (p == i) { h = next[i]; return; }
        while (p >= 0) { if (next[p] == i) { next[p] = next[i]; return; } p = next[p]; }
    }
    /// <summary>Moves a thing; only touches the grid when it changes cell.</summary>
    public void Move(int i, float x, float y, float z, float yaw) { X[i] = x; Y[i] = y; Z[i] = z; Yaw[i] = yaw; if (Hidden[i]) return; int c = Size[i] >= Large ? OuterAt(Size[i], x, z) : CellAt(x, z); if (c != cellOf[i]) { Unlink(i); Link(i, c); } }
    /// <summary>Online guest: it seemed eaten, but the host says it is not.</summary>
    public void Revive(int i) { if (Alive[i]) return; Alive[i] = true; Link(i, Size[i] >= Large ? OuterAt(Size[i], X[i], Z[i]) : CellAt(X[i], Z[i])); }
    public void Remove(int i) { if (!Alive[i]) return; Alive[i] = false; if (Hidden[i]) Hidden[i] = false; else Unlink(i); }
    public void Hide(int i) { if (!Alive[i] || Hidden[i]) return; Hidden[i] = true; Unlink(i); }
    public void Show(int i) { if (!Alive[i] || !Hidden[i]) return; Hidden[i] = false; Link(i, Size[i] >= Large ? OuterAt(Size[i], X[i], Z[i]) : CellAt(X[i], Z[i])); }

    /// <summary>Radius of what a body bumps into: a trunk, a rock. 0: nothing in the way (bushes, saplings, a tree that lies).</summary>
    public float Solid(int i) => (FoodKind)Kind[i] switch { FoodKind.Tree => Felled[i] || Size[i] < 1 ? 0 : 0.13f * Size[i], FoodKind.Rock => 0.85f * Size[i], _ => 0 };
    /// <summary>Height of what Solid tells.</summary>
    public float Top(int i) => Y[i] + ((FoodKind)Kind[i] == FoodKind.Tree ? 2.2f : 0.9f) * Size[i];
    public void Fell(int i, float yaw) { Felled[i] = true; FallYaw[i] = yaw; }
    /// <summary>Like Near, but only what stands in the way and is larger than over (a body eats what is smaller).</summary>
    public int Blocking(float x, float z, float r, float over, Span<int> found)
    {
        if (maxSolid <= 0 || over >= MaxSize) return 0; int n = 0; float q = r + maxSolid;
        int i0 = Math.Clamp((int)((x - q + half) / GridCell), 0, side - 1), i1 = Math.Clamp((int)((x + q + half) / GridCell), 0, side - 1);
        int j0 = Math.Clamp((int)((z - q + half) / GridCell), 0, side - 1), j1 = Math.Clamp((int)((z + q + half) / GridCell), 0, side - 1);
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                for (int e = head[j * side + i]; e >= 0; e = next[e])
                {
                    float s; if (Size[e] <= over || (s = Solid(e)) <= 0) continue; float dx = X[e] - x, dz = Z[e] - z, rr = r + s;
                    if (dx * dx + dz * dz < rr * rr) { found[n++] = e; if (n == found.Length) return n; }
                }
        return n;
    }
    /// <summary>Fills found with everything alive whose edge lies within r of the point; returns how many.</summary>
    /// <param name="least">things smaller than this are not told: a giant does not search the lawn</param>
    public int Near(float x, float z, float r, Span<int> found, float least = 0)
    {
        int n = 0; float q; for (int g = 4; g >= 0; g--)
        {
            if (outer[g] is not { } o || o.Max < least) continue; q = r + o.Max; int a0 = o.At(x - q), a1 = o.At(x + q), b0 = o.At(z - q), b1 = o.At(z + q);
            for (int j = b0; j <= b1; j++) for (int i = a0; i <= a1; i++) for (int e = o.Head[j * Side + i]; e >= 0; e = next[e]) { float dx = X[e] - x, dz = Z[e] - z, rr = r + Size[e]; if (dx * dx + dz * dz < rr * rr && Size[e] >= least) { found[n++] = e; if (n == found.Length) return n; } }
        }
        if (MaxSize < least) return n; q = r + MaxSize;
        int i0 = Math.Clamp((int)((x - q + half) / GridCell), 0, side - 1), i1 = Math.Clamp((int)((x + q + half) / GridCell), 0, side - 1);
        int j0 = Math.Clamp((int)((z - q + half) / GridCell), 0, side - 1), j1 = Math.Clamp((int)((z + q + half) / GridCell), 0, side - 1);
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                for (int e = head[j * side + i]; e >= 0; e = next[e])
                {
                    float dx = X[e] - x, dz = Z[e] - z, rr = r + Size[e];
                    if (dx * dx + dz * dz < rr * rr && Size[e] >= least) { found[n++] = e; if (n == found.Length) return n; }
                }
        return n;
    }
}
