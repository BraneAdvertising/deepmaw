using System; using System.Collections.Generic;
namespace Deepmaw.Core;

/// <summary>What a piece of a continent is made of. The picture paints exactly this (game/Scale/BitesView.cs): what one sees is what one eats.</summary>
public enum Ground : byte { Fields, Forest, Mountains, Ice, City }

/// <summary>
/// A continent (200 to 3000 km) in pieces 70 to 130 km wide, wider on wide lands, each a thing of its own in World.Food: from the size at which only islets used to fit a monster bites the land away, at the coast and inland.
/// A point of the land belongs to the nearest seed. What is gone is known from World.Food alone, so it stays gone, from space too, and online there is nothing else to send.
/// </summary>
public sealed class Bites
{
    public const FoodKind First = (FoodKind)50; public const int Kinds = 5;
    /// <summary>Metres between two seeds, and the size of a piece for the jaws.</summary>
    public readonly float Wide, Size;
    /// <summary>How much a piece feeds, against a ball of its size.</summary>
    static readonly float[] feeds = { 1.4f, 1.6f, 2.2f, 1.2f, 2.5f };
    public static bool Is(byte kind) => kind >= (byte)First && kind < (byte)First + Kinds;
    public static Ground Of(byte kind) => (Ground)(kind - (byte)First);

    public readonly Isle Land; public readonly List<int> Food = new(); public readonly List<Ground> What = new(); public readonly List<float> X = new(), Z = new();   // places from the middle of the land
    public int Left; readonly int[] at; readonly int side; readonly float whole;
    readonly Food food;

    readonly Isles sea;
    public Bites(Isles all, Isle o, Food f, Func<int, Patch> patch, uint seed)
    {
        sea = all; Land = o; food = f; Wide = Math.Clamp(o.R0 / 11, 70000, 130000); Size = 0.565f * Wide; side = (int)(2 * 1.33f * o.R0 / Wide) + 3; at = new int[side * side]; Array.Fill(at, -1); var r = new Rng(seed); var n = new Noise(seed ^ 0x51); whole = o.Food >= 0 ? f.Mass[o.Food] : 0; float top = 0; foreach (float h in o.H) top = MathF.Max(top, h);
        for (int j = 0; j < side; j++) for (int i = 0; i < side; i++)
            {
                float x = (i + 0.5f - 0.5f * side + r.Range(-0.32f, 0.32f)) * Wide, z = (j + 0.5f - 0.5f * side + r.Range(-0.32f, 0.32f)) * Wide; if (o.Inland(x, z) < 0.12f * Wide) continue;
                at[j * side + i] = X.Count; X.Add(x); Z.Add(z); float wx = o.X + x, wz = o.Z + z, h = Isles.Height(o, x, z), q = n.Fbm(x / 420000 + 9, z / 420000 - 4, 3);
                What.Add(Cold(wx, wz) + 0.10f * q > Polar ? Ground.Ice : h > 0.50f * top ? Ground.Mountains : r.Chance(0.07f) ? Ground.City : q > 0.02f ? Ground.Forest : Ground.Fields);
            }
        foreach (int k in o.Patches) { var p = patch(k); int i = At(p.X - o.X, p.Z - o.Z); if (p.City && i >= 0 && What[i] != Ground.Ice) What[i] = Ground.City; }
        for (int i = 0; i < X.Count; i++) Food.Add(f.Add((FoodKind)((int)First + (int)What[i]), o.X + X[i], MathF.Max(0, Isles.Height(o, X[i], Z[i])), o.Z + Z[i], 0, Size, feeds[(int)What[i]])); Left = X.Count;
    }
    /// <summary>0 at the equator, 1 at a pole. The city lies at 38 degrees north, and north is where z falls; the map is laid round the Earth from there.</summary>
    public static float Cold(float x, float z) { float d = MathF.Sqrt(x * x + z * z), a = d / Isles.EarthR; return MathF.Abs(0.616f * MathF.Cos(a) - 0.788f * MathF.Sin(a) * z / MathF.Max(1, d)); }
    public const float Polar = 0.86f;
    /// <summary>The piece a point of the land belongs to (metres from its middle), or -1.</summary>
    public int At(float dx, float dz)
    {
        int i0 = (int)MathF.Floor(dx / Wide + 0.5f * side), j0 = (int)MathF.Floor(dz / Wide + 0.5f * side), found = -1; float best = float.MaxValue;
        for (int j = Math.Max(0, j0 - 2); j <= Math.Min(side - 1, j0 + 2); j++) for (int i = Math.Max(0, i0 - 2); i <= Math.Min(side - 1, i0 + 2); i++) { int k = at[j * side + i]; if (k < 0) continue; float x = X[k] - dx, z = Z[k] - dz, d = x * x + z * z; if (d < best) { best = d; found = k; } }
        return found;
    }
    public bool There(int piece) => sea.There(Food[piece]);
    public bool Gone(float dx, float dz) { if (Left == X.Count) return false; int k = At(dx, dz); return k >= 0 && !There(k); }
    /// <summary>What was bitten off is missing when somebody swallows the rest, and forests and cities go down with their ground.</summary>
    public void Step(Func<int, Patch> patch)
    {
        int left = 0; for (int i = 0; i < Food.Count; i++) if (food.Alive[Food[i]]) left++; if (left == Left) return; Left = left;
        foreach (int k in Land.Patches) { var p = patch(k); if (food.Alive[p.Food] && Gone(p.X - Land.X, p.Z - Land.Z)) food.Remove(p.Food); }
        if (left == 0) food.Remove(Land.Food); else food.Mass[Land.Food] = whole * left / Food.Count;
    }
    /// <summary>The land went down in one piece.</summary>
    public void Clear() { foreach (int f in Food) food.Remove(f); Left = 0; }
}
