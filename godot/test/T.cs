using System; using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>What the checks share.</summary>
static class T
{
    public static int Good, Bad;
    public static void Check(string name, bool ok, string info) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  {info}"); if (ok) Good++; else Bad++; }
    public static World Make(uint seed, float r) { var w = new World(seed); Scatter.Fill(w); float th = 1; float d = w.Island.CoastAt(th) - 12; w.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.PI) { IsPlayer = true }); return w; }
    /* walks to the nearest thing it can eat; enough to see whether growth works */
    public static void Bot(World w) { var m = w.Monsters[0]; if (w.Tick % 15 != 0) return; float best = 1e9f; int b = -1; for (int i = 0; i < w.Food.Count; i++) { if (!w.Food.Alive[i] || w.Food.Size[i] > m.MaxFood || w.Food.Size[i] < 0.12f * m.R) continue; float dx = w.Food.X[i] - m.X, dz = w.Food.Z[i] - m.Z, d = (dx * dx + dz * dz) / (w.Food.Size[i] * w.Food.Size[i]); if (d < best) { best = d; b = i; } } if (b < 0) { m.In.MoveX = -m.X; m.In.MoveZ = -m.Z; return; } m.In.MoveX = w.Food.X[b] - m.X; m.In.MoveZ = w.Food.Z[b] - m.Z; }
}
