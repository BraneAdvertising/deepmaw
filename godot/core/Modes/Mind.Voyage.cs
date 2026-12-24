using System;

namespace Deepmaw.Core.Modes;

/// <summary>Free Play: a rival that is large enough for houses and finds little at home swims to a town on another island, eats there as long as it pays, and goes on. So whoever lands there early may meet somebody.
/// One at a time, never in the first minutes, and only on islands with a town. In a Feast nobody goes: such a match is over in five minutes, the way alone takes three.</summary>
public sealed partial class Mind
{
    /// <summary>Not before this second of the match; not smaller, not larger (who is larger finds the islands by itself).</summary>
    public const float NotBefore = 180, FromR = 7, ToR = 16;
    /// <summary>What its mass has to grow by in 45 s, or the place counts as poor: for the one that likes to travel, and for the others.</summary>
    const float Restless = 0.9f, Settled = 0.25f, Leaves = 0.15f;
    int bound = -1, abroad = -1, looks; float looked; readonly float[] had = new float[10]; public int Voyages, Landings;
    /// <summary>The island it is on its way to or staying on; -1: none.</summary>
    public int Away => bound >= 0 ? bound : abroad;

    /// <summary>By how much it has grown in the last 45 s, as a share of its mass; NaN while that is not known.</summary>
    float Grown() { if (looks < had.Length) return float.NaN; float then = had[looks % had.Length]; return (M.Mass + M.Stomach - then) / MathF.Max(1, then); }
    void Weigh() { if (g.Elapsed < looked) return; looked = g.Elapsed + 5; had[looks++ % had.Length] = M.Mass + M.Stomach; }
    void Stay() { bound = abroad = -1; food.HomeX = food.HomeZ = 0; looks = 0; }

    /// <summary>True: it is on its way, and nothing else is to be decided.</summary>
    bool Voyage(World w)
    {
        if (g.Setup.Kind != ModeKind.Free || !g.Wide || w.Isles is not { Open: true } sea) return false;
        if (Away >= 0 && !sea.There(sea.All[Away].Food)) Stay();   // somebody has eaten the island
        if (abroad >= 0) { if (Grown() < Leaves || M.R > 45) Stay(); return false; }
        if (bound < 0)
        {
            if (g.Elapsed < NotBefore || M.R < FromR || M.R > ToR) return false; foreach (var q in g.Minds) if (q != this && q.M.Alive && q.Away >= 0) return false;
            float grown = Grown(); if (!(grown < (g.Minds.IndexOf(this) == g.Setup.Seed % g.Minds.Count ? Restless : Settled))) return false;
            float best = 9000; for (int i = 0; i < sea.All.Count; i++) { var o = sea.All[i]; if (o.Plan == null || !sea.There(o.Food)) continue; float dx = o.X - M.X, dz = o.Z - M.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < best) { best = d; bound = i; } }
            if (bound < 0) return false; Voyages++;
        }
        var to = sea.All[bound]; x = to.X; z = to.Z; if (to.Plan.Port) { x += to.Plan.RoadX0; z += to.Plan.RoadZ0; }   // it comes up the road from the harbour
        if ((x - M.X) * (x - M.X) + (z - M.Z) * (z - M.Z) < (3 * M.R + 30) * (3 * M.R + 30)) { abroad = bound; bound = -1; looks = 0; Landings++; food.HomeX = x; food.HomeZ = z; Become(Wish.Eat); return false; }
        Become(Wish.Travel); return true;
    }
}
