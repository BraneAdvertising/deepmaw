using System; using System.Diagnostics; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Walking, growing, swimming, the clock, powers.</summary>
static class WalkChecks
{
  public static void Run()
  {
    { var a = Make(7, 0.4f); var b = Make(7, 0.4f); for (int i = 0; i < 1800; i++) { Bot(a); a.Step(); a.Events.Clear(); Bot(b); b.Step(); b.Events.Clear(); } var p = a.Monsters[0]; var q = b.Monsters[0]; Check("same seed, same match", p.X == q.X && p.Mass == q.Mass, $"x {p.X:F3}, R {p.R:F3}"); }
    { var w = Make(7, 0.4f); var t = Stopwatch.StartNew(); float r5 = 0; int steps = 60 * 60 * 10; bool sane = true; for (int i = 0; i < steps; i++) { Bot(w); w.Step(); w.Events.Clear(); var m = w.Monsters[0]; sane &= float.IsFinite(m.X + m.Y + m.Z + m.R); if (i == 60 * 300) r5 = m.R; } var e = w.Monsters[0]; Check("ten minutes of eating", e.R > 3 && e.Eaten > 100 && sane, $"R 0.4 -> {r5:F2} after 5 min -> {e.R:F2} after 10, eaten {e.Eaten}, {t.Elapsed.TotalMilliseconds / steps:F4} ms a step with the bot"); }
    { var w = Make(3, 1); var m = w.Monsters[0]; m.In.Jump = true; w.Step(); m.In.Jump = false; float top = 0, y0 = m.PrevY; int n = 0; while (m.Air && n++ < 600) { w.Step(); top = MathF.Max(top, m.Y - y0); } Check("a jump goes up and lands", top > 0.6f && !m.Air, $"height {top:F2} m, {n / 60f:F2} s"); }
    { var w = Make(3, 20); var m = w.Monsters[0]; m.X = m.Z = 0; m.In.MoveZ = 1; m.Yaw = MathF.PI * 0.99f; int n = 0; while (MathF.Abs(Num.AngDiff(m.Yaw, 0)) > 0.1f && n++ < 1200) w.Step(); Check("a big one turns slowly", n > 100 && n < 400, $"half a turn in {n / 60f:F1} s"); }
    { var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, 2)); m.In.MoveX = 1; bool swam = false; for (int i = 0; i < 60 * 120; i++) { w.Step(); swam |= m.Depth > 3 * m.R; } Check("swims out to sea", swam && m.Y > -1.4f * m.R, $"depth {m.Depth:F0} m, body at {m.Y:F1} m"); }
    { var c = new Clock(); int n = 0; for (int i = 0; i < 144; i++) n += c.Advance(1 / 144.0); Check("144 pictures are 60 steps", n is 59 or 60, $"{n}"); }
    { var w = Make(9, 8); for (int i = 0; i < 600; i++) w.Step(); long a = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 6000; i++) { w.Step(); w.Events.Clear(); } a = GC.GetAllocatedBytesForCurrentThread() - a; Check("a step makes no garbage", a < 6000, $"{a} bytes in 6000 steps"); }
    { var w = new World(new MatchSetup { Seed = 5, StartR = 3 }); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, w.Setup.StartR)); var P = m.Powers; P.Add(Power.Dash, 3); P.Add(Power.Ray, 2); P.Add(Power.Sweep, 6); for (int i = 0; i < 60; i++) w.Step(); bool one = P.Level(Power.Dash) == 1 && P.Level(Power.Ray) == 0; for (int i = 0; i < 60 * 21; i++) w.Step(); bool two = P.Level(Power.Ray) == 1; int un = w.Events.FindAll(e => e.Kind == EventKind.Unlock).Count;
      bool used = P.Use(Power.Dash) && !P.Use(Power.Dash) && P.Cooldown(Power.Dash) == 7; for (int i = 0; i < 60 * 8; i++) w.Step(); Check("powers: earned one after the other, held back by size, used with a wait", one && two && un == 2 && P.Level(Power.Sweep) == 0 && MathF.Abs(P.NeedR(Power.Sweep, m.R) - 4) < 0.01f && used && P.Ready(Power.Dash), $"{un} unlocks, sweep waits for R {P.NeedR(Power.Sweep, m.R)}"); }
  }
}
