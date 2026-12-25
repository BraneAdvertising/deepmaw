using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>What the hints say one can eat (Mouth.Best, Mouth.Widest) against a monster that really touches it, over all sizes, and against everything that stands in the town and the sea.</summary>
static class EdibleChecks
{
    /// <summary>Whether a player's monster of radius r that stands on the thing gets something of it within half a second, without a key.</summary>
    static bool Touched(FoodKind k, float size, float r)
    {
        var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r) { IsPlayer = true }); m.Y = Island.Plate; int e = w.Food.Add(k, 0, m.Y, 0.5f * r, 0, size);
        for (int i = 0; i < 30; i++) { m.R = r; m.X = m.Z = 0; m.Yaw = 0; w.Food.X[e] = 0; w.Food.Z[e] = 0.5f * r; w.Food.Y[e] = m.Y; w.Step(); w.Events.Clear(); if (!w.Food.Alive[e] || w.Food.Left[e] < 1) return true; } return false;
    }
    public static void Run()
    {
        string bad = ""; int n = 0; foreach (var q in Mouth.Menu) for (float r = 0.05f; r < 60; r *= 1.13f) { if (q.Size < Growth.EatMin * r * 1.05f || MathF.Abs(r / q.From - 1) < 0.02f) continue; n++; bool says = r >= q.From, does = Touched(q.Kind, q.Size, r); if (says != does) bad += $"{q.Name} at R {r:0.00}: says {says}, does {does}; "; }
        Check("hints: what they say can be eaten is what a touch eats, every kind at every size", bad == "" && n > 150, bad == "" ? $"{n} meals" : bad);
        bad = ""; n = 0; for (float r = Mouth.IslesFrom * 1.02f; r < 1e5f; r *= 1.5f) { n++; float half = Mouth.Widest(r) / 2; if (Mouth.Of(Isles.IsletKind, 0.99f * half, false, false, r) != Goes.Whole || Mouth.Of(Isles.IsletKind, 1.01f * half, false, false, r) == Goes.Whole) bad += $"R {r:0}; "; }
        Check("hints: the widest island they name goes down whole, a wider one does not", bad == "" && n > 15, bad == "" ? $"{n} sizes" : bad);
        var set = new Choices(ModeKind.Free).Make(5); var w = new World(set); Populate.Town(w); w.Isles = new Isles(w, true); var f = w.Food; bad = ""; n = 0;
        float[] most = new float[256]; float islet = 1e9f; for (int i = 0; i < f.Count; i++) { if (f.Alive[i]) most[f.Kind[i]] = MathF.Max(most[f.Kind[i]], f.Fit(i)); if (f.Kind[i] == (byte)Isles.IsletKind) islet = MathF.Min(islet, f.Size[i]); }
        foreach (var g in Mouth.Menu.GroupBy(q => q.Kind)) { n++; float told = g.Max(q => Food.Fit(q.Kind, q.Size)); if (most[(int)g.Key] > told * 1.01f || most[(int)g.Key] < told * 0.8f) bad += $"{g.Last().Name}: {told:0.00} told, {most[(int)g.Key]:0.00} in the town; "; }
        Check("hints: nothing in the town is larger than its kind is told to be", bad == "" && n == 5, bad == "" ? $"{n} kinds, smallest islet {islet:0.0} m" : bad); Check("hints: islands are named when the smallest is a meal", MathF.Abs(islet / Mouth.Islet - 1) < 0.15f, $"{islet:0.0} m");
        Check("hints: the list goes upwards", Mouth.Menu.Zip(Mouth.Menu.Skip(1)).All(p => p.First.From < p.Second.From) && Mouth.Menu[^1].From < Mouth.IslesFrom, string.Join(", ", Mouth.Menu.Select(q => $"{q.Name} {q.From:0.00}")) + $", islands {Mouth.IslesFrom:0.0}");
    }
}
