using System; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Trees and rocks in the way of a body.</summary>
static class TreesChecks
{
  static World Field(float r, FoodKind k, float size, float mul, out Monster m, float off = 0.05f) { var w = new World(7); m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); m.In.MoveZ = 1; w.Food.Add(k, off * r, w.Island.HeightAt(0, 6 + r + size), 6 + r + size, 0, size, mul); return w; }
  public static void Run()
  {
    { var bush = Field(0.4f, FoodKind.Tree, 0.9f, 0.18f, out var a); var open = new World(7); var a2 = open.Add(new Monster(Species.Deepmaw, 0, 0, 0.4f)); a2.In.MoveZ = 1; for (int i = 0; i < 480; i++) { bush.Step(); open.Step(); } bool past = a.Z == a2.Z && a.Z > 8 && bush.Food.Alive[0] && !bush.Food.Felled[0];
      var big = Field(1, FoodKind.Tree, 3, 0.18f, out var b, 0); float tz = big.Food.Z[0], near = 9; bool beside = false; for (int i = 0; i < 600; i++) { big.Step(); float dx = b.X - big.Food.X[0], dz = b.Z - tz; near = MathF.Min(near, MathF.Sqrt(dx * dx + dz * dz)); beside |= b.Z > tz + 1; }
      Check("a small one passes a bush, a big tree stops it and it slips round", past && !big.Food.Felled[0] && near > 0.5f + 0.13f * 3 - 0.03f && beside, $"nearest {near:F2} m to the middle of the trunk"); }
    { (float yaw, float z, int n, bool alive) Go(float side) { var w = Field(2, FoodKind.Tree, 3, 0.18f, out var m, side); int n = 0; for (int i = 0; i < 300; i++) { w.Step(); n += w.Events.FindAll(e => e.Kind == EventKind.Fell).Count; w.Events.Clear(); } return (w.Food.FallYaw[0], m.Z, n, w.Food.Alive[0]); } var a = Go(0.3f); var b = Go(0.3f); var c = Go(-0.3f); var free = new World(7); var f = free.Add(new Monster(Species.Deepmaw, 0, 0, 2)); f.In.MoveZ = 1; for (int i = 0; i < 300; i++) free.Step();
      Check("a heavier one fells it, away from itself, and is not held up", a == b && a.n == 1 && a.alive && MathF.Cos(a.yaw) > 0.7f && MathF.Sin(a.yaw) > 0 && MathF.Sin(c.yaw) < 0 && a.z == f.Z, $"falls at {a.yaw:F2} and {c.yaw:F2}, once, twice the same"); }
    { int Run(float r, out Monster m, out World w, out EventKind what) { w = Field(r, FoodKind.Rock, 2, 0.25f, out m, 0.02f); what = EventKind.Step; for (int i = 0; i < 900; i++) { w.Step(); foreach (var e in w.Events) if (e.Target == 0) what = e.Kind; w.Events.Clear(); } return w.Food.Alive[0] ? 1 : 0; }
      int s = Run(1, out var a, out var w1, out _); int e1 = Run(3, out var b, out _, out var k1); int e2 = Run(50, out _, out _, out var k2); Check("a rock stops who cannot eat it, is eaten by size, crushed below that", s == 1 && a.Z > w1.Food.Z[0] && e1 == 0 && k1 == EventKind.Eat && e2 == 0 && k2 == EventKind.Crush, $"{k1}, {k2}"); }
    { var w = Field(1, FoodKind.Rock, 2, 0.25f, out var m, 0); m.X = 0.3f; m.Z = w.Food.Z[0]; m.In = default; m.Y = w.Food.Y[0] + 3; m.Air = true; float leap = 0, x = m.X, z = m.Z; for (int i = 0; i < 300; i++) { w.Step(); leap = MathF.Max(leap, MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z))); x = m.X; z = m.Z; } float dx = x - w.Food.X[0], dz = z - w.Food.Z[0]; Check("who lands on a rock slides off it, without a jerk", MathF.Sqrt(dx * dx + dz * dz) > 2.1f && leap < 0.1f, $"at most {leap:F3} m a step"); }
    { var w = new World(7); Scatter.Fill(w); int rocks = 0, wet = 0; for (int i = 0; i < w.Food.Count; i++) if (w.Food.Kind[i] == (byte)FoodKind.Rock) { rocks++; if (w.Food.Y[i] < 0.3f) wet++; } Check("rocks lie on the island", rocks is > 200 and < 700 && wet == 0, $"{rocks}"); }
    { var w = new World(7); Populate.Town(w); int rocks = 0, bad = 0, oaks = 0, row = 0; for (int i = 0; i < w.Food.Count; i++) if (w.Food.Kind[i] == (byte)FoodKind.Rock) { rocks++; if (w.Town.Paved(w.Food.X[i], w.Food.Z[i])) bad++; } foreach (var t in w.Town.Trees) if (t.Form == 2) { oaks++; if (w.Food.Form[t.Food] == 2) row++; } Check("the town: rocks outside of it, avenues of one kind of tree", rocks > 100 && bad == 0 && oaks > 20 && row == oaks, $"{rocks} rocks, {oaks} oaks set out by hand"); }
  }
}
