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
        for (int i = 0; i < 1400; i++) { float th = r.Range(0, Num.Tau), d = I.CoastAt(th) - r.Range(1, 26), s = r.Range(0.03f, 0.22f), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d; w.Food.Add(FoodKind.Animal, x, I.HeightAt(x, z), z, r.Range(0, Num.Tau), s); }
        Rocks(w); w.Reef = new Reef(I, w.Setup.Seed); w.Reef.Enter(w.Food);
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
    /// <summary>Boulders in twos to fives, on the hills and behind the beach, off the streets. Their own dice, so that everything laid down before and after stays where it was.</summary>
    public static void Rocks(World w, int groups = 130)
    {
        var r = new Rng((w.Setup.Seed * 7919) ^ 0x50cc); var I = w.Island;
        for (int g = 0; g < groups; g++)
        {
            bool shore = g % 3 == 0; float x = 0, z = 0; bool ok = false;
            for (int t = 0; t < 30 && !ok; t++)
            {
                if (shore) { float th = r.Range(0, Num.Tau), d = I.CoastAt(th) - r.Range(14, 34); x = MathF.Cos(th) * d; z = MathF.Sin(th) * d; ok = true; }
                else { x = r.Range(-I.R0, I.R0); z = r.Range(-I.R0, I.R0); ok = I.Inland(x, z) > 40 && (I.HeightAt(x, z) > 6 || t > 20); }
            }
            float big = MathF.Exp(r.Range(MathF.Log(0.5f), MathF.Log(3.4f))); int n = 2 + r.Int(4); if (ok) for (int i = 0; i < n; i++)
            {
                float s = i == 0 ? big : big * r.Range(0.14f, 0.5f), a = r.Range(0, Num.Tau), d = i == 0 ? 0 : big * r.Range(0.9f, 2.2f), px = x + MathF.Cos(a) * d, pz = z + MathF.Sin(a) * d, yaw = r.Range(0, Num.Tau), y = I.HeightAt(px, pz); if (y < 0.6f || w.Town?.Farm.Crop(px, pz) is not (null or Farm.Kind.None or Farm.Kind.Pasture) || (w.Town != null ? w.Town.Paved(px, pz) || w.Town.Paved(px + s, pz) || w.Town.Paved(px - s, pz) || w.Town.Paved(px, pz + s) || w.Town.Paved(px, pz - s) : OnStreet(px, s) || OnStreet(pz, s))) continue; w.Food.Add(FoodKind.Rock, px, y, pz, yaw, s, 0.25f);
            }
        }
    }
    static bool OnStreet(float v, float s) => MathF.Abs(v - MathF.Round(v / Block) * Block) < 0.5f * Street + s;
}
