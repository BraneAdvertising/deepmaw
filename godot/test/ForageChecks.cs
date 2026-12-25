using System; using Deepmaw.Core; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A rival that cannot reach what it wants looks for something else. Free Play, seed 15: a FERROX of R 0.89 stood between two rocks for 196 s and wanted the animal behind them, chosen anew every six seconds.</summary>
static class ForageChecks
{
    public static void Run()
    {
        var w = new World(5); float r = 0.9f; var m = w.Add(new Monster(Species.Ferrox, 0, 0, r)); m.GrowthMul = 0; var f = w.Food; for (int k = -2; k <= 2; k++) f.Add(FoodKind.Rock, 2.6f * k, w.Island.HeightAt(2.6f * k, 3.5f), 3.5f - 0.5f * MathF.Abs(k), 0, 3);   // a bay of rocks, open towards it
        int behind = f.Add(FoodKind.Animal, 0, w.Island.HeightAt(0, 7), 7, 0, 0.16f), other = f.Add(FoodKind.Animal, 0, w.Island.HeightAt(0, -16), -16, 0, 0.16f); var eat = new Forage { Eats = true }; float at = -1;
        for (int i = 0; i < 60 * 30 && at < 0; i++) { m.In = default; eat.Go(w, m); w.Step(); w.Events.Clear(); if (!f.Alive[other]) at = w.Time; }
        Check("a meal behind rocks is given up for another one", at > 0 && f.Alive[behind], $"the other one eaten at {at:F0} s (-1: never in 30 s), it stands at {m.X:F1}, {m.Z:F1}");
    }
}
