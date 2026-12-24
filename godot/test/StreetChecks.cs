using System; using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>The rules of the street (street lane): lights, crossings, the things on the pavement.</summary>
public static class StreetChecks
{
    public static void Run()
    {
        { int both = 0, go = 0; for (int x = -4; x <= 4; x++) for (int z = -9; z <= 9; z++) for (float s = 0; s < 44; s += 0.25f) { float cx = x == 0 ? 0 : MathF.CopySign(118 + (Math.Abs(x) - 1) * 104, x); bool a = Crowd.Light(s, cx, z * 72, true) == 0, b = Crowd.Light(s, cx, z * 72, false) == 0; if (a && b) both++; if (a) go++; } T.Check("the lights never let both ways go", both == 0 && go > 1000, $"{both} moments with green for both"); }
        {
            var w = new World(7); Populate.Town(w); w.Add(new Monster(Species.Deepmaw, 0, 3000, 0.3f, 0)); var c = w.Crowd; int over = 0, waited = 0, hit = 0, seen = 0; var was = new bool[c.People]; for (int i = 0; i < 60 * 120; i++)
            {
                w.Step(); w.Events.Clear(); if (i % 30 != 0) continue; for (int p = 0; p < c.People; p++)
                {
                    bool q = c.Waits(p); if (q) waited++; if (was[p] && !q) over++; was[p] = q; if (w.Town.At(Town.ColAt(c.X[p]), Town.RowAt(c.Z[p])) == 0) continue; float fz = c.Z[p] - 72 * MathF.Floor(c.Z[p] / 72); if (fz is > 9 and < 63 && (MathF.Abs(c.X[p]) - 22) % 104 < 87) continue; seen++;
                    for (int k = 0; k < c.Cars; k++) { float dx = c.X[p] - c.Cx[k], dz = c.Z[p] - c.Cz[k]; if (dx * dx + dz * dz > 36) continue; float s = MathF.Sin(c.Cyaw[k]), n = MathF.Cos(c.Cyaw[k]), along = MathF.Abs(dx * s + dz * n), side = MathF.Abs(dx * n - dz * s); if (along < 2 && side < 0.8f && c.Cv[k] > 1) hit++; }
                }
            }
            T.Check("people wait at the crossing and walk over", over > 150 && waited > over && hit <= seen / 100, $"{over} went over in two minutes, {hit} of {seen} looks at people on a road found one inside a moving car");
        }
        { var w = new World(7); Populate.Town(w); var m = w.Add(new Monster(Species.Deepmaw, 15, 40, 6, 0)); int all = 0, left = 0, food = w.Food.Count; for (int i = 0; i < 600; i++) { m.In.MoveZ = 1; w.Step(); w.Events.Clear(); } for (int i = 0; i < w.Furniture.All.Count; i++) { all++; if (w.Furniture.Alive[i]) left++; } var s = new World(7); Populate.Town(s); var small = s.Add(new Monster(Species.Deepmaw, 15, 40, 0.35f, 0)); for (int i = 0; i < 600; i++) { small.In.MoveZ = 1; s.Step(); s.Events.Clear(); } int stand = 0; foreach (bool b in s.Furniture.Alive) if (b) stand++; T.Check("what stands on the pavement goes flat under a large one only", left < all - 5 && stand == all && all > 500, $"{all} things, {all - left} flat behind R 6, {all - stand} behind R 0.35"); }
    }
}
