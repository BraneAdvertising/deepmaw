using System;

namespace Deepmaw.Core;

/// <summary>Stand-in for the city lane: people, cars and trees on a street grid, so that the first build can be played before the real city is merged.</summary>
public static class Scatter
{
    public const float Block = 64, Street = 14;
    public static void Fill(World w, int people = 3000, int cars = 600, int trees = 2500)
    {
        var r = w.Rng; var I = w.Island; float R = I.R0;
        for (int i = 0; i < people; i++) Put(FoodKind.Person, 0.5f, 0.9f, true);
        for (int i = 0; i < cars; i++) Put(FoodKind.Car, 1.6f, 0.9f, true);
        for (int i = 0; i < trees; i++) Put(FoodKind.Tree, r.Range(1.6f, 3.2f), 0.18f, false);
        // the beach where a hatchling starts: small things to eat
        for (int i = 0; i < 1400; i++) { float th = r.Range(0, Num.Tau), d = I.CoastAt(th) - r.Range(1, 26), s = r.Range(0.03f, 0.22f), x = Exact.Cos(th) * d, z = Exact.Sin(th) * d; w.Food.Add(FoodKind.Animal, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), s); }
        void Put(FoodKind k, float size, float mul, bool street)
        {
            for (int t = 0; t < 20; t++)
            {
                float x = r.Range(-R, R), z = r.Range(-R, R); if (I.Inland(x, z) < 30) continue;
                if (street) { if (r.Chance(0.5f)) x = MathF.Round(x / Block) * Block + r.Range(-Street, Street) * 0.45f; else z = MathF.Round(z / Block) * Block + r.Range(-Street, Street) * 0.45f; if (I.Inland(x, z) < 25) continue; }
                w.Food.Add(k, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), size, mul); return;
            }
        }
    }
}
