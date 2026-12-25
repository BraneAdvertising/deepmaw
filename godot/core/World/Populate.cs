using System;

namespace Deepmaw.Core;

/// <summary>Fills a world with the real town: houses, people, cars, trees, and small animals on the beach where a hatchling starts. (Scatter is the old stand-in; Survival and the online scene still use it.)</summary>
public static class Populate
{
    /// <summary>hospital: chapter 4 builds the wing of the hospital itself, its place is left empty (Town.Hospital).</summary>
    public static void Town(World w, bool animals = true, bool hospital = false)
    {
        var I = w.Island; var r = w.Rng; var t = w.Town = new Town(I, (uint)(r.Next() * 1e6f), hospital); w.Obstacles = t;
        for (int i = 0; i < t.Trees.Count; i++) { var q = t.Trees[i]; q.Food = w.Food.Add(FoodKind.Tree, q.X, q.Y, q.Z, q.Turn, 1.9f * q.Size, /* weighed as on the web, half the cube of its true size (Food.Fit) x 0.28; at 0.18 a grown tree fed a quarter of that */ q.Form == 4 || 1.9f * q.Size < 1 ? 0.18f : 0.73f); w.Food.Form[q.Food] = q.Form; t.Trees[i] = q; }
        if (animals) for (int i = 0; i < 1400; i++) { float th = r.Range(0, Num.Tau), d = I.CoastAt(th) - r.Range(1, 26); Animal(MathF.Cos(th) * d, MathF.Sin(th) * d, r.Range(0.03f, 0.22f)); }
        // more of them where the boulevard meets the sea: the first meals
        if (animals) for (int i = 0; i < 220; i++) { float x = r.Range(-45, 45), z = I.CoastAt(MathF.PI / 2) - r.Range(0.5f, 30); if (I.Inland(x, z) > 0.5f) Animal(x, z, r.Range(0.05f, 0.3f)); }
        // and where matches begin: up to 300 m to either side of the boulevard (Match), crabs on the sand and hares in the meadow behind it. Dice of their own: a guest online lays down the same ones
        if (animals)
        {
            var g = new Rng(I.Seed * 31 + 0x4a12u); for (int i = 0; i < 1200; i++)
            {
                bool hare = i % 4 == 1; float th = MathF.PI / 2 + (g.Chance(0.5f) ? 1 : -1) * g.Range(0.16f, 0.62f), d = I.CoastAt(th) - (hare ? g.Range(Scurry.Meadow + 2, 105) : g.Range(1, 34)), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, y = I.HeightAt(x, z), s = hare ? g.Range(0.17f, 0.36f) : g.Range(0.05f, 0.28f), turn = g.Range(0, Num.Tau); if (t.Solid(x, y + 0.3f, z)) continue; int e = w.Food.Add(FoodKind.Animal, x, y, z, turn, s); if (hare) w.Food.Form[e] = Scurry.Hare;
            }
            // what lies on the sand and never runs: starfish and shells, the first meals of a hatchling
            for (int i = 0; i < 900; i++) { float th = MathF.PI / 2 + (g.Chance(0.5f) ? 1 : -1) * g.Range(0.1f, 0.66f), d = I.CoastAt(th) - g.Range(0.5f, 24), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, y = I.HeightAt(x, z), turn = g.Range(0, Num.Tau), s = g.Range(0.05f, 0.2f); if (t.Solid(x, y + 0.3f, z)) continue; int e = w.Food.Add(FoodKind.Animal, x, y, z, turn, s); w.Food.Form[e] = (byte)(i % 2 == 0 ? Scurry.Star : Scurry.Clam); }
        }
        float full = w.Setup?.Rules is { } own ? own.Density * MathF.Pow(own.Radius(1), 2) /* a small island has fewer streets */ : 1; w.Crowd = new Crowd(w, t, (int)(3000 * full), (int)(500 * full), animals); w.Systems.Add(w.Crowd); w.Systems.Add(w.Furniture = new Furniture(w, t)); w.Crowd.Seat(w.Furniture); t.World = w; w.Systems.Add(w.Breaking = new Breaking(w, t)); Scatter.Rocks(w); Waters.Fill(w); w.Poles = new Poles(w, t);
        void Animal(float x, float z, float s) => w.Food.Add(FoodKind.Animal, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), s);
    }
}
