using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using Making; using Setup = Deepmaw.Core.Modes.Setup;
/// <summary>Things on things: each rule with two things that nobody named in the rule, and one pair with which nothing may happen. The monster is far away.</summary>
static class BetweenChecks
{
    /// <summary>Makes the things side by side or one over the other and tells what they did to each other within some seconds.</summary>
    static (List<Met> Did, Maker G, List<Maker.Made> M) Try(string[] words, float gap = 0.4f, float seconds = 14, bool drop = false)
    {
        var s = Setup.Making(5); var w = new World(new MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 5); var p = g.Game.Person; p.Z -= 4.5f; var m = g.Moods[0].Hunter.M; var l = new List<Maker.Made>(); float at = 5; foreach (string q in words)
        {
            g.Charge = 1e6f; var t = Maker.Meant(q).Make(1); float half = 0.5f * MathF.Max(t.Size.X, t.Size.Z); if (l.Count > 0 && !drop) at += half + gap; var r = g.Make(p, q, p.X + at, p.Y + (drop && l.Count > 0 ? 6 : 0), p.Z, 0, out var made); if (made == null) { Console.WriteLine($"{q}: {r}"); continue; } l.Add(made); at += drop ? 0 : half; if (drop) for (int i = 0; i < 20; i++) One();
        }
        void One() { m.X = m.PrevX = p.X + 300; p.Safe = 9; g.Game.Elapsed = 5; w.Step(); w.Events.Clear(); } for (int i = 0; i < seconds * 60; i++) One(); return (g.Meetings.Select(q => q.What).Distinct().ToList(), g, l);
    }
    public static void Run(Action<string, bool, string> check)
    {
        void Is(string name, Met what, string[] words, float gap = 0.4f, bool drop = false, Func<Maker, List<Maker.Made>, bool> also = null) { var (d, g, m) = Try(words, gap, 14, drop); check(name, d.Contains(what) && (also == null || also(g, m)), $"{string.Join(" + ", words)}: {string.Join(" ", d)}"); }
        void Not(string name, Met what, string[] words, float gap = 0.4f) { var (d, _, _) = Try(words, gap); check(name, !d.Contains(what), $"{string.Join(" + ", words)}: {string.Join(" ", d)}"); }
        Is("fire goes over to paper", Met.Lit, new[] { "torch", "paper boat" }); Is("and to straw", Met.Lit, new[] { "camp fire", "hay bale" }); Not("not to stone", Met.Lit, new[] { "camp fire", "stone statue" });
        Is("ice and snow melt at a fire", Met.Melted, new[] { "camp fire", "snowman" }); Is("water puts a fire out", Met.Quenched, new[] { "torch", "puddle" }, -1.5f);
        Is("water ends a machine", Met.Shorted, new[] { "puddle", "robot" }, -1.6f, also: (_, m) => m[1].Dead); Not("not a dog", Met.Shorted, new[] { "puddle", "dog" }, -1.6f);
        Is("a magnet draws iron", Met.Stuck, new[] { "giant magnet", "bicycle" }, 3); Not("not wood", Met.Stuck, new[] { "giant magnet", "wooden chair" }, 2);
        Is("who hunts goes for who is smaller", Met.Hunts, new[] { "wolf", "sheep" }, 3); Is("a cat for a mouse", Met.Hunts, new[] { "cat", "mouse" }, 2); Not("a sheep hunts nobody", Met.Hunts, new[] { "sheep", "rabbit" }, 2); Not("nor does a sleeping lion", Met.Hunts, new[] { "sleeping lion", "sheep" }, 3);
        Is("what is heavy breaks what is fragile", Met.Smashed, new[] { "glass table", "anvil" }, drop: true); Not("a pillow does not", Met.Smashed, new[] { "glass table", "pillow" }); Is("a thorn and a balloon", Met.Popped, new[] { "balloon", "cactus" }, -0.7f);
        Is("a cage over a beast holds it", Met.Caged, new[] { "dog", "big cage" }, drop: true, also: (_, m) => m[0].Body.On == m[1].Body); Is("glue holds whoever steps in", Met.Glued, new[] { "glue", "dog" }, -1.2f); Is("on oil one slips", Met.Slipped, new[] { "oil", "scared dog" }, -0.8f);
        {   var (d, g, m) = Try(new[] { "a rope between two chairs" }, 0, 1); var t = g.Ties.FirstOrDefault(); float before = t == null ? 0 : (t.To - t.From).Length; if (t != null) for (int i = 0; i < 90; i++) { t.A.Wake(); t.A.Speed = new V(-6, 1, 0); g.World.Step(); g.World.Events.Clear(); } float after = t == null ? 0 : (t.To - t.From).Length, went = t == null ? 0 : (t.B.At - m[0].Body.At).Length; check("a rope pulls the second along", t != null && after < before + 1.2f && t.B.Speed.Length > 0.5f, $"{before:F1} m apart, then {after:F1}"); }
    }
}
static class PullWatch { public static void Run(string q) { var s = Setup.Making(5); var w = new World(new MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 5); var p = g.Game.Person; p.Z -= 4.5f; var m = g.Moods[0].Hunter.M; g.Charge = 1e6f; g.Make(p, q, p.X + 6, p.Y, p.Z, MathF.PI / 2, out var a); for (int t = 0; t < 60 * 8; t++) { m.X = m.PrevX = p.X + 300; g.Game.Elapsed = 5; w.Step(); w.Events.Clear(); if (t % 60 == 0) foreach (var o in g.All) Console.WriteLine($"{t / 60} {o.Word} at {o.Body.At.X - p.X:F1} {o.Body.At.Z - p.Z:F1} v {o.Body.Speed.Length:F2} {o.Body.Weight:F0} kg grip {o.Body.Grip:F2} rests {o.Body.Rests} acts {g.Doings.Of(o.Body).Acts} can {g.Doings.Of(o.Body).Nature.Can} deeds {o.Body.Thing.Deeds?.Count}"); } } }
