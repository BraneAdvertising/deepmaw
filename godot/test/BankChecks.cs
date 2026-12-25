using System; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The suburb's streets on hilly land. Before 2026-12-25 every plot was levelled for itself and the streets took the steps between them: 4.5 to 8.7 % of the road was steeper than one in two, the worst place 68 degrees.</summary>
static class BankChecks
{
    public static void Run()
    {
        string told = ""; bool good = true, level = true, houses = true; foreach (uint seed in new uint[] { 1, 2, 3, 7, 11 })
        {
            var w = new World(seed); var clock = System.Diagnostics.Stopwatch.StartNew(); Populate.Town(w); var I = w.Island; var e = w.Town.Edge; int road = 0, steep = 0, garden = 0, slant = 0; float worst = 0;
            for (float x = -700; x < 700; x += 2) for (float z = -700; z < 700; z += 2) { if (I.Inland(x, z) < 34) continue; bool on = e.RoadAt(x, z) < 0, yard = !on && e.Garden(x, z); if (!on && !yard) continue; float a = I.HeightAt(x + 1, z) - I.HeightAt(x - 1, z), b = I.HeightAt(x, z + 1) - I.HeightAt(x, z - 1), s = MathF.Sqrt(a * a + b * b) / 2; if (on) { road++; worst = MathF.Max(worst, s); if (s > 0.5f) steep++; } else { garden++; if (s > 0.5f) slant++; } }
            good &= steep < 0.03f * road && worst < 1.6f; level &= slant < 0.002f * garden; houses &= e.Lots.Count > 100; told += $"{seed}: {100f * steep / road:F1} %, worst {MathF.Atan(worst) * 57.3f:F0} deg, {e.Lots.Count} houses; ";
        }
        Check("the suburb's streets are no ramps: little of them steeper than one in two, gardens level, houses enough", good && level && houses, told);
    }
}
