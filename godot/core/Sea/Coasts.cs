using System;
using System.Threading.Tasks;

namespace Deepmaw.Core;

/// <summary>Which coast is nearest, for every place of the sea beyond the first island, so that breakers and wash come in on all the others too. A grid of squares names the island or islet; its waterline gives the metres.
/// shaders/sea/shore.gdshaderinc reads the same three tables (other_shore).</summary>
public sealed class Coasts
{
    /// <summary>Metres of a square, how far a coast is felt, points of one waterline.</summary>
    public const float Square = 80, Felt = 130; public const int Rim = 512;
    /// <summary>Half the side of the grid in metres, squares along a side; for each square 0 (open sea) or 1 + the number of its coast: first the islands, then the islets.</summary>
    public readonly float Reach; public readonly int Side; public readonly ushort[] Near;
    public readonly int Count; readonly Isles isles;
    /// <summary>The waterline of every island as a share of its R0, one row each; the last row is that of all islets.</summary>
    public readonly float[] Line;

    public Coasts(Isles all)
    {
        isles = all; Count = all.All.Count + all.Islets.Count; Reach = Isles.Reach + 4000; Side = (int)(2 * Reach / Square) + 1; Near = new ushort[Side * Side]; var best = new float[Near.Length]; Array.Fill(best, Felt + 0.75f * Square); int rows = all.All.Count + 1; Line = new float[rows * Rim];
        Parallel.For(0, rows, k => { for (int i = 0; i < Rim; i++) { float th = i * Num.Tau / Rim; Line[k * Rim + i] = k < all.All.Count ? all.All[k].Inland(Exact.Cos(th) * 1e-3f, Exact.Sin(th) * 1e-3f) / all.All[k].R0 : Isles.IsletRim(Exact.Cos(th), Exact.Sin(th)); } });
        for (int k = 0; k < Count; k++)
        {
            var (x, z, r0, _) = Of(k); float r = 1.4f * r0 + Felt + Square; if (MathF.Abs(x) - r > Reach || MathF.Abs(z) - r > Reach) continue;   /* the lands of the next sea lie outside */ int i0 = Cell(x - r), i1 = Cell(x + r), j0 = Cell(z - r), j1 = Cell(z + r);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float d = -Inland(k, (i + 0.5f) * Square - Reach, (j + 0.5f) * Square - Reach); int c = j * Side + i; if (d < best[c]) { best[c] = d; Near[c] = (ushort)(k + 1); } }
        }
    }
    int Cell(float v) => Math.Clamp((int)((v + Reach) / Square), 0, Side - 1);
    /// <summary>Middle, radius and turn of a coast.</summary>
    public (float X, float Z, float R, float Yaw) Of(int k) { int n = isles.All.Count; if (k < n) { var o = isles.All[k]; return (o.X, o.Z, o.R0, 0); } var q = isles.Islets[k - n]; return (q.X, q.Z, q.Size, Isles.IsletYaw(k - n)); }
    public int FoodOf(int k) => k < isles.All.Count ? isles.All[k].Food : isles.Islets[k - isles.All.Count].Food;
    public bool There(int k) => isles.There(FoodOf(k));
    public int RowOf(int k) => Math.Min(k, isles.All.Count);
    float Inland(int k, float x, float z)
    {
        var (cx, cz, r, yaw) = Of(k); x -= cx; z -= cz; float f = (Exact.Atan2(z, x) + yaw) / Num.Tau; f = (f - MathF.Floor(f)) * Rim; int i = (int)f, row = RowOf(k) * Rim; return Num.Lerp(Line[row + i % Rim], Line[row + (i + 1) % Rim], f - i) * r - MathF.Sqrt(x * x + z * z);
    }
    /// <summary>The coast that is felt here, -1 for none.</summary>
    public int Nearest(float x, float z) { if (!(MathF.Abs(x) < Reach && MathF.Abs(z) < Reach)) return -1; int k = Near[Cell(z) * Side + Cell(x)] - 1; return k >= 0 && There(k) ? k : -1; }
    /// <summary>From the middle of coast k to its waterline in this direction.</summary>
    public float Radius(int k, float th) => Inland(k, Of(k).X + 0.01f * MathF.Cos(th), Of(k).Z + 0.01f * MathF.Sin(th)) + 0.01f;
    /// <summary>Metres off the nearest coast (negative on land) and the place along it for Surf's noise: as long in metres as on the first island, there and back, so that it closes. False: open sea.</summary>
    public bool At(float x, float z, out float off, out float along)
    {
        off = 1e5f; along = 0; int k = Nearest(x, z); if (k < 0) return false;
        var (cx, cz, r, _) = Of(k); off = -Inland(k, x, z); along = 0.5f * r / 560 * MathF.Abs(Exact.Atan2(z - cz, x - cx)) / MathF.PI; return true;
    }
}
