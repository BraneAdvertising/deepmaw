using System; using System.IO; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Coming ashore at the start of a match (core/Body/Entrance.cs): only in the picture, never faster than it can run, and out of the way as soon as the player moves.</summary>
static class EntranceChecks
{
    public static void Run()
    {
        const float dt = World.Dt; foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 0.4f, 1.4f, 8 })
        {
            var w = new World(5); float d = w.Island.CoastAt(MathF.PI / 2) - 10 - r; var m = w.Add(new Monster(sp, 0, d, r, MathF.PI)); for (int i = 0; i < 30; i++) w.Step(); w.Events.Clear(); var was = (m.X, m.Y, m.Z, m.Stride, m.Yaw, w.Rng.Next()); w = new World(5); m = w.Add(new Monster(sp, 0, d, r, MathF.PI)); for (int i = 0; i < 30; i++) w.Step(); w.Events.Clear();
            var e = new Entrance(w, m); float far = (e.Ghost.Z - m.Z) / r, fast = 0, z = e.Ghost.Z, at = 0, cry = 0; int n = 0; while (!e.Over && n < 900) { e.Step(dt); n++; fast = MathF.Max(fast, MathF.Abs(e.Ghost.Z - z) / dt); z = e.Ghost.Z; if (e.Cries) cry = n * dt; at = MathF.Abs(e.Ghost.Z - m.Z) / r; }
            bool same = (m.X, m.Y, m.Z, m.Stride, m.Yaw, w.Rng.Next()) == was && w.Events.Count == 0;
            var c = new Entrance(w, m); for (int i = 0; i < 30; i++) c.Step(dt); m.In.Jump = true; int q = 0; while (!c.Over && q < 900) { c.Step(dt); q++; }
            Check($"entrance: {sp.ToString().ToUpper()} of {r} m comes ashore, roars, and gives way to a key; the match does not notice", far is > 2 and < 9.1f && fast < 1.45f * Growth.Speed(r) && at < 0.01f && cry > 2 && n * dt < 7 && q * dt < 1.6f && same, $"from {far:F1} R, at most {fast / Growth.Speed(r):F2} of its run, roars after {cry:F1} s, over after {n * dt:F1} s, {q * dt:F1} s after a key");
        }
    }
}
