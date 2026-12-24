using System;

namespace Deepmaw.Core;

/// <summary>Fills a world: the town with its houses, people and cars, the trees, and small animals on the beach where a hatchling starts.</summary>
public static class Scatter
{
    /// <summary>The grid of the old stand-in town; only Modes.BlockTown and places picked with it still use it. The real streets: Town.</summary>
    public const float Block = 64;
    public static void Fill(World w)
    {
        var I = w.Island; var r = w.Rng; var t = w.Town = new Town(I, (uint)(r.Next() * 1e6f)); w.Obstacles = t;
        for (int i = 0; i < t.Trees.Count; i++) { var q = t.Trees[i]; q.Food = w.Food.Add(FoodKind.Tree, q.X, q.Y, q.Z, q.Turn, 1.9f * q.Size, 0.18f); t.Trees[i] = q; }
        for (int i = 0; i < 1400; i++) { float th = r.Range(0, Num.Tau), d = I.CoastAt(th) - r.Range(1, 26), s = r.Range(0.03f, 0.22f), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d; w.Food.Add(FoodKind.Animal, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), s); }
        // more of them where the boulevard meets the sea: the first meals
        for (int i = 0; i < 220; i++) { float x = r.Range(-45, 45), z = I.CoastAt(MathF.PI / 2) - r.Range(0.5f, 30); if (I.Inland(x, z) < 0.5f) continue; w.Food.Add(FoodKind.Animal, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), r.Range(0.05f, 0.3f)); }
        w.Crowd = new Crowd(w, t); w.Systems.Add(w.Crowd); w.Systems.Add(new TownFall(t));
    }
}
