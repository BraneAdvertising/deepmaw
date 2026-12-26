using System; using Deepmaw.Core; using Deepmaw.Core.Modes; using Making; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A person can always walk on: let down in the sea by something that flies, let go inside a house, with a thing dropped on it, or with a heavy one in the hands.</summary>
static class FreeChecks
{
    public static void Run()
    {
        var s = Setup.Making(7); var w = new World(new MatchSetup { Seed = 7, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); var v = g.Game; v.Settle(w.Town, 7); var p = v.Person; float hx = p.X, hz = p.Z;
        float Way(float x, float z, float y, float sec) { p.X = x; p.Z = z; p.Y = y; p.Vx = p.Vz = 0; p.Air = false; float best = 0; for (int k = 0; k < 4 && best < 1; k++) { p.X = x; p.Z = z; p.Y = y; for (int i = 0; i < 60 * sec; i++) { p.MoveX = MathF.Sin(k * MathF.PI / 2); p.MoveZ = MathF.Cos(k * MathF.PI / 2); v.Walk(p, World.Dt); } best = MathF.Max(best, MathF.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z))); } return best; }
        float a = 0, sea = w.Island.CoastAt(a) + 40; float swam = Way(MathF.Cos(a) * sea, MathF.Sin(a) * sea, 0, 3); Check("a person let down in the sea can swim on", swam > 3 && p.Y >= -0.61f, $"{swam:F1} m in 3 s, head over the water {p.Y + 1.7f:F1} m");
        bool found = false; float into = 0; for (int i = 0; i < w.Town.Buildings.Count && !found; i++) { var b = w.Town.Buildings[i]; if (b.H < 6 || !w.Town.Solid(b.X, w.Island.HeightAt(b.X, b.Z) + 1, b.Z)) continue; found = true; into = Way(b.X, b.Z, w.Island.HeightAt(b.X, b.Z), 12); } Check("a person that let go inside a house gets out", found && into > 3, $"{into:F1} m in 12 s");
        p.X = hx; p.Z = hz; p.Y = w.Island.HeightAt(hx, hz); p.Air = false; g.Charge = 100; float free = Way(hx, hz, p.Y, 1); p.X = hx; p.Z = hz; var r = g.Make(p, "anvil", hx, p.Y, hz, 0, out var on); for (int i = 0; i < 60; i++) g.Things.Step(World.Dt); float out1 = Way(on?.Body.Centre.X ?? hx, on?.Body.Centre.Z ?? hz, p.Y, 1); Check("a person under a thing that fell on it gets out", r == Refused.None && out1 > 0.6f * free, $"{out1:F1} m in 1 s, free ground {free:F1}");
        foreach (var state in new[] { Hunt.Held, Hunt.Gone })
        {
            var w2 = new World(new MatchSetup { Seed = 7, StartR = s.StartR, Rules = s }); Populate.Town(w2); var g2 = new Maker(w2, s); var v2 = g2.Game; v2.Settle(w2.Town, 7); for (int i = 0; i < 60; i++) w2.Step(); var q = g2.Moods[0]; q.Trapped = state == Hunt.Held; q.Off = state == Hunt.Gone; q.Hunter.State = state; var o = v2.Person; q.Hunter.M.X = o.X + 40; q.Hunter.M.Z = o.Z; o.WantFlare = true; o.FlareYaw = 0; w2.Step();
            Check($"a monster that is {(state == Hunt.Held ? "caught" : "beaten")} does not come for a flare", v2.FlaresThrown == 1 && q.Hunter.State == state, $"thrown {v2.FlaresThrown}, it is {q.Hunter.State}");
        }
        if (on != null) on.Body.Gone = true; p.X = hx; p.Z = hz; p.Y = w.Island.HeightAt(hx, hz); g.Make(p, "crate", hx + 1.2f, p.Y, hz, 0, out var box); if (box != null) { box.Body.Held = true; box.Body.At = new V(hx, p.Y + 0.6f, hz + 0.5f); } bool heavy = box != null && box.Body.Weight > 12; Check("what is in the hands is no wall", box != null && !g.Solid(box.Body.Centre.X, box.Body.Centre.Y + 0.1f, box.Body.Centre.Z), $"crate of {box?.Body.Weight:F0} kg{(heavy ? "" : " (too light to tell)")}");
    }
}
