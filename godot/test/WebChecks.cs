using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Four things that were measured in the web version (docs/WEB_MEASURES.md) and that the port had wrong: they stay as they are there.</summary>
static class WebChecks
{
    static void Hold(Monster m, float r) { m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; m.Form = Growth.Form(r); }
    sealed class Level0 : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        foreach (float r in new[] { 0.6f, 2 }) { float t = About(r); Check($"web: a small one of R {r} turns round at once", t > 0 && t < 0.45f, $"{t:F2} s (web 0.38 to 0.40)"); }
        foreach (var (r, least, web) in new[] { (0.3f, 3f, 3.6f), (0.6f, 2.6f, 2.8f) }) { float s = Steps(r); Check($"web: a hatchling of R {r} takes short quick steps", s >= least && s < 1.4f * web /* a third more than the web: shorter steps at a walk, so that a foot is always down (decided 2026-12-25) */, $"{s:F1} a second (web {web})"); }
        foreach (var (r, least) in new[] { (8f, 60f), (20f, 130f) }) { var (ate, at) = Crowd(r); Check($"web: R {r} eats people and does not only tread on them", ate >= 40, $"{ate} in 30 s"); Check($"web: people run from R {r} in time", at >= least, $"middle {at:F0} m (web {(r < 10 ? 82 : 228)})"); }
    }
    static float About(float r) { var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); for (int i = 0; i < 300; i++) { Hold(m, r); m.In = default; m.In.MoveZ = i < 120 ? 1 : -1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; if (i >= 120 && MathF.Abs(Num.AngDiff(m.Yaw, MathF.PI)) < 0.2f) return (i - 120) * World.Dt; } return -1; }
    static float Steps(float r)
    {
        var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); var mv = new Mover(BodyChecks.Load($"{BodyChecks.Root()}/assets/kaiju/deepmaw_f{Growth.Form(r)}.glb", Species.Deepmaw), Species.Deepmaw); var g = new Level0(); int n = 0; var was = new bool[2];
        for (int i = 0; i < 480; i++) { Hold(m, r); m.In = default; m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, Island.Plate, m.Z, m.Yaw, r, World.Dt); for (int k = 0; k < 2; k++) { bool on = mv.Feet[k].Down; if (on && !was[k] && i >= 180) n++; was[k] = on; } } return n / 5f;
    }
    /// <summary>Through the town for 30 s: people eaten, and the middle distance at which they began to run.</summary>
    static (int, float) Crowd(float r)
    {
        var s = Setup.Free(7, 0); s.StartR = r; s.Army = s.Events = false; var w = new World(new MatchSetup { Seed = 7, StartR = r, Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, true); var g = w.Match = new Match(w, s, new Deepmaw.Core.Combat.Brawl(), w.Town); var m = g.Hero; var c = w.Crowd; m.X = m.PrevX = m.Z = m.PrevZ = 40; float yaw = 0.8f, lx = 40, lz = 40; int ate = 0; var ran = new Dictionary<int, float>();
        for (int i = 0; i < 1800; i++)
        {
            Hold(m, r); m.In = default; m.In.MoveX = MathF.Sin(yaw); m.In.MoveZ = MathF.Cos(yaw); w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Eat && e.Actor == m.Id && e.Target >= 0 && e.Target < w.Food.Count && w.Food.Kind[e.Target] == (byte)FoodKind.Person) ate++; w.Events.Clear();
            if (i % 60 == 0) { if (m.X * m.X + m.Z * m.Z > 260 * 260) yaw = MathF.Atan2(-m.X, -m.Z); else if (MathF.Sqrt((m.X - lx) * (m.X - lx) + (m.Z - lz) * (m.Z - lz)) < 0.3f * Growth.Speed(r)) yaw += 1.9f; lx = m.X; lz = m.Z; }
            if (i % 6 == 0) for (int k = 0; k < c.People; k++) if (w.Food.Alive[c.PersonFood[k]] && c.Inside[k] == 0 && c.Doing[k] is Deed.Run or Deed.Panic && !ran.ContainsKey(k)) ran[k] = MathF.Sqrt((c.X[k] - m.X) * (c.X[k] - m.X) + (c.Z[k] - m.Z) * (c.Z[k] - m.Z));
        }
        var d = ran.Values.OrderBy(v => v).ToArray(); return (ate, d.Length == 0 ? 0 : d[d.Length / 2]);
    }
}
