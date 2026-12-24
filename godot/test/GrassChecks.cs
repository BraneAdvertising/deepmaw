using System;
using Deepmaw.Core;

namespace Deepmaw.Tests;

/// <summary>The quick way to the picture of the grass gives, place by place, what the plain questions to the town give.</summary>
public static class GrassChecks
{
    public static void Run()
    {
        int wrong = 0, lawns = 0, n = 0; foreach (uint seed in new uint[] { 3, 7, 101 })
        {
            var w = new World(new MatchSetup { Seed = seed, StartR = 1 }); Populate.Town(w); var b = GrassMap.Of(w); var t = w.Town; var I = w.Island; const int S = GrassMap.S; var bed = new bool[S * S]; int C(float v) => Math.Clamp((int)MathF.Round((v + I.Half) / (2 * I.Half) * S - 0.5f), 0, S - 1);
            foreach (var q in t.Gardens.Beds) for (int j = C(q.Z - q.B + 0.5f); j <= C(q.Z + q.B - 0.5f); j++) for (int i = C(q.X - q.A + 0.5f); i <= C(q.X + q.A - 0.5f); i++) bed[j * S + i] = true;
            for (int k = 0; k < S * S; k += 5)
            {
                if (bed[k]) continue; float x = -I.Half + (k % S + 0.5f) * 2 * I.Half / S, z = -I.Half + (k / S + 0.5f) * 2 * I.Half / S; n++;
                float is_ = t.Edge.RoadAt(x, z) < 0.8f ? 0 : t.Garden(x, z) ? 1000 : t.Park(x, z) && !(t.Meadow(x, z - 0.9f) && t.Meadow(x, z + 0.9f)) ? 0 : !t.Meadow(x, z) ? 0 : t.Park(x, z) ? 1000 : t.Farm.Track(x, z) ? 0 : t.Farm.Crop(x, z) switch { Farm.Kind.Wheat => 2000, Farm.Kind.Ploughed or Farm.Kind.Rows => 0, Farm.Kind.Orchard or Farm.Kind.Mown => 1000, _ => I.Inland(x, z) };
                if (b[2 * k + 1] != is_ || b[2 * k] != I.HeightAt(x, z)) wrong++; if (is_ == 1000) lawns++;
            }
        }
        T.Check("grass: the quick picture of the lawns is the plain one", wrong == 0 && lawns > 1000, $"{wrong} of {n} places differ, {lawns} on lawns");
    }
}
