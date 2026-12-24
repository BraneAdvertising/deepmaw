using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The shallows are no hiding place: a rival comes in after somebody who stands in the water (kaiju lane; core/Ai/Duelist.cs, Shore).</summary>
static class ShallowChecks
{
    public static void Run()
    {
        foreach (var foe in new[] { Species.Skritch, Species.Ferrox, Species.Gormaul, Species.Deepmaw }) foreach (float deep in new[] { 0.5f, 0.8f })
        {
            var s = Setup.Duel(7, foe); s.Hero = foe == Species.Gormaul ? Species.Skritch : Species.Gormaul; s.StartR = 6; s.Apart = 50; s.Truce = 0; s.Army = s.Events = false; s.Rivals[0].Size = 1.1f; var w = new World(new MatchSetup { Seed = 7, StartR = 6, Rules = s }); var b = new Brawl(); var g = w.Match = new Match(w, s, b); var h = g.Hero; var m = g.Minds[0].M;
            float a = System.MathF.Atan2(h.Z, h.X), d = w.Island.CoastAt(a) - 20; while (w.Island.HeightAt(System.MathF.Cos(a) * d, System.MathF.Sin(a) * d) > -deep * h.R && d < 2000) d += 1; float x = System.MathF.Cos(a) * d, z = System.MathF.Sin(a) * d; m.X = m.PrevX = System.MathF.Cos(a) * (d - 45); m.Z = m.PrevZ = System.MathF.Sin(a) * (d - 45);
            float first = -1, hold = 0; int hits = 0; float hp = 1; for (int i = 0; i < 60 * 40 && g.Ending == Ending.None; i++) { h.In = default; h.X = x; h.Z = z; w.Step(); w.Events.Clear(); if (b[0].Health < hp - 0.01f) { hits++; if (first < 0) first = w.Time; } hp = b[0].Health; hold = w.Time; }
            Check($"shallows: {foe.ToString().ToUpper()} comes into the water, {deep} of a body deep, for a foe that stands there", first is > 0 and < 25 && hits >= 3, $"first hit after {first:F0} s, {hits} in {hold:F0} s");
        }
    }
}
