namespace Deepmaw.Core;

/// <summary>How much deeper than the common sea bed (Island.SeaDepth, 600 m at most) it lies beyond the ground of the first island: a canyon that goes on outward from its trench, close to where a match starts, and basins with trenches in them between the islands of the first sea.
/// The owner of version 12 found hardly any deep sea: from R 60 on there was none of three times his height, from R 260 on none at all. No land and no beach is touched: a shore ends in a steep drop where it ended in a plain (Isles.HeightAt).</summary>
public sealed class Deeps
{
    /// <summary>Metres: the basins, what the trenches add to them, the canyon where it is deepest; width of a basin.</summary>
    public const float Basin = 3400, Trench = 6400, Canyon = 2600, Wide = 8500;
    readonly Island home; readonly Noise noise; readonly float c, s;
    public Deeps(Island isle) { home = isle; noise = new Noise(isle.Seed * 101 + 9); c = MathF.Cos(isle.TrenchAngle); s = MathF.Sin(isle.TrenchAngle); }
    /// <param name="away">metres from the middle of the first island</param>
    public float Extra(float x, float z, float away)
    {
        float edge = MathF.Max(MathF.Abs(x), MathF.Abs(z)) - home.Half; if (edge <= 0 || away > 92000) return 0; float h = 0;
        float along = x * c + z * s; if (along > 0 && along < 9000)
        {   // the canyon: it winds, and widens on its way down
            float side = z * c - x * s + 0.10f * along * MathF.Sin(along / 900), half = 330 + 0.10f * along, q = MathF.Abs(side) / half; if (q < 1) h = Canyon * (0.18f + 0.82f * Num.Smooth(home.Half, 4200, along)) * Num.Smooth(1, 0.25f, q) * Num.Smooth(0, 240, edge) * Num.Smooth(9000, 7000, along);
        }
        float open = Num.Smooth(700, 3200, edge) * Num.Smooth(92000, 62000, away) /* the next sea is for giants who wade in it */; if (open <= 0) return h;
        float v = noise.Fbm(x / Wide + 11, z / Wide - 7, 2); return MathF.Max(h, open * (Basin * Num.Smooth(-0.10f, 0.16f, v) + Trench * Num.Smooth(0.16f, 0.46f, v)));
    }
}
