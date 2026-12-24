using System; using System.Diagnostics; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Surf that breaks, and reefs.</summary>
static class ShoreChecks
{
  public static void Run()
  {
    { var isle = new Island(7, 560); var sea = new Sea(isle); float near = 0, far = 0; for (int j = 0; j < 400; j++) { float u = j * 0.0137f % 1; near = MathF.Max(near, sea.WaveAt(12, 0, j, u).Broken); far = MathF.Max(far, sea.WaveAt(90, 0, j, u).Broken); } var calm = sea.WaveAt(30, 0, 5, 0.3f).Height; sea.Gale = 1; Check("waves break at the beach, not far out, and are higher in a storm", near > 0.9f && far < 0.05f && sea.WaveAt(30, 0, 5, 0.3f).Height > 1.3f * calm, $"white water {near:F2} at 12 m, {far:F2} at 90 m, height {calm:F2} -> {sea.WaveAt(30, 0, 5, 0.3f).Height:F2} m"); }
    { var isle = new Island(7, 560); var t = Stopwatch.StartNew(); var a = new Reef(isle, 7).Dress(); var ms = t.ElapsedMilliseconds; var b = new Reef(isle, 7).Dress(); int weeds = 0; bool same = a.Pieces.Count == b.Pieces.Count, wet = true, down = true; float x0 = 0, z0 = 0, s0 = 1; for (int i = 0; i < a.Pieces.Count && same; i++) { var p = a.Pieces[i]; same &= p == b.Pieces[i]; float top = p.Y + (p.Kind == Reef.Kind.Kelp ? p.High : p.Size * (p.Kind == Reef.Kind.Head ? 0.6f * p.Tall : 1)); wet &= top < -0.4f; if (p.Kind is Reef.Kind.Kelp or Reef.Kind.Grass) { weeds++; continue; } /* they grow in the sand */ if (p.Kind == Reef.Kind.Head) { x0 = p.X; z0 = p.Z; s0 = p.Size; } else down &= MathF.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) < 1.65f * s0; }
      Check("reefs: same seed same reef, all under water, every coral on its rock", same && wet && down && a.Heads > 300 && weeds > 3000, $"{a.Heads} heads, {a.Pieces.Count} pieces, {weeds} of them kelp and grass, {ms} ms, same {same} wet {wet} close {down}"); }
    { var w = new World(7); Scatter.Fill(w); var w2 = new World(7); Scatter.Fill(w2); bool same = w.Food.Count == w2.Food.Count; for (int i = 0; i < w.Food.Count && same; i++) same &= w.Food.Kind[i] == w2.Food.Kind[i] && w.Food.X[i] == w2.Food.X[i];
      int h = 0; while (w.Reef.Rocks[h].Size < 2 || w.Reef.Rocks[h].Y < -8) h++; var k = w.Reef.Rocks[h]; var m = w.Add(new Monster(Species.Deepmaw, k.X, k.Z, 4)); float r0 = m.R; int eaten = 0, target = -1; m.In.MoveX = 1; for (int i = 0; i < 240; i++) { w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Eat && e.Target == w.Reef.First + h) target = h; else if (e.Kind == EventKind.Eat && e.Target >= w.Reef.First) eaten++; w.Events.Clear(); }
      var tiny = new World(7); Scatter.Fill(tiny); var t = tiny.Add(new Monster(Species.Deepmaw, k.X, k.Z, 0.6f)); for (int i = 0; i < 120; i++) tiny.Step(); float reef = 0, all = 0; for (int i = 0; i < w2.Food.Count; i++) { all += w2.Food.Mass[i]; if (w2.Food.Kind[i] == (byte)Reef.Coral) reef += w2.Food.Mass[i]; }
      Check("a monster that fits it eats a reef head, a small one does not; the same reefs on every PC", same && target == h && !w.Food.Alive[w.Reef.First + h] && m.R > r0 && tiny.Food.Alive[tiny.Reef.First + h], $"R {r0} -> {m.R:F2}, {eaten} more on the way, reefs are {100 * reef / all:F0} % of the food of the island"); }
    { float worst = 0; for (float q = 0; q < 60; q += 0.7f) worst = MathF.Max(worst, MathF.Abs(Sea.Offshore(Sea.Travel(q)) - q)); Check("from the travel time of a wave back to its place", worst < 0.01f, $"{worst:F4} m off at most"); }
  }
}
