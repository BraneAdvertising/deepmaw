using System;
using System.Threading.Tasks;

namespace Deepmaw.Core;

/// <summary>Where grass stands on the home island, a picture of S x S for the grass shader: the height of the ground, and how far the place is from the shore (0: none grows; 1000 lawn, 1200 and 1400 beds, 2000 wheat). A million places: it may be made on another thread while the match loads, it only reads.</summary>
public static class GrassMap
{
    public const int S = 1024;
    public static float[] Of(World w)
    {
        var I = w.Island; var t = w.Town; var b = new float[S * S * 2]; float At(int i) => -I.Half + (i + 0.5f) * 2 * I.Half / S; int Cell(float v) => Math.Clamp((int)MathF.Round((v + I.Half) / (2 * I.Half) * S - 0.5f), 0, S - 1);
        /* the gardens are drawn in one by one: asking every place about every garden was nine tenths of the time */
        var lawn = new bool[S * S]; if (t != null) foreach (var y in t.Edge.Yards) for (int j = Math.Max(0, Cell(y.Z - y.D / 2) - 1); j <= Math.Min(S - 1, Cell(y.Z + y.D / 2) + 1); j++) for (int i = Math.Max(0, Cell(y.X - y.W / 2) - 1); i <= Math.Min(S - 1, Cell(y.X + y.W / 2) + 1); i++) if (MathF.Abs(At(i) - y.X) < y.W / 2 && MathF.Abs(At(j) - y.Z) < y.D / 2) lawn[j * S + i] = true;
        Parallel.For(0, S, j => { for (int i = 0; i < S; i++) { float x = At(i), z = At(j); int o = 2 * (j * S + i); b[o] = I.HeightAt(x, z); b[o + 1] = t == null ? I.Inland(x, z) : Far(w, x, z, lawn[j * S + i]); } });
        if (t != null) foreach (var q in t.Gardens.Beds) for (int j = Cell(q.Z - q.B + 0.5f); j <= Cell(q.Z + q.B - 0.5f); j++) for (int i = Cell(q.X - q.A + 0.5f); i <= Cell(q.X + q.A - 0.5f); i++) b[2 * (j * S + i) + 1] = q.Rows ? 1200 : 1400;
        return b;
    }
    static float Far(World w, float x, float z, bool lawn)
    {
        var t = w.Town; if (t.Edge.RoadAt(x, z) < 0.8f) return 0; if (lawn) return 1000;
        if (t.Park(x, z)) return t.Meadow(x, z - 0.9f) && t.Meadow(x, z + 0.9f) && t.Meadow(x, z) ? 1000 : 0;
        return t.Paved(x, z) || t.Farm.Track(x, z) ? 0 : t.Farm.Crop(x, z) switch { Farm.Kind.Wheat => 2000, Farm.Kind.Ploughed or Farm.Kind.Rows => 0, Farm.Kind.Orchard or Farm.Kind.Mown => 1000, _ => w.Island.Inland(x, z) };
    }
}
