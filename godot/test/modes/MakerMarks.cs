using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Modes;
/// <summary>How long, with how many things and in how many ways the test players win a night with the maker: the limits of the stars come from it. dotnet run --project test/modes -- marks [nights]</summary>
static class MakerMarks
{
    public static void Run(int nights)
    {
        var all = new ConcurrentBag<(float Skill, Way Way, bool Won, float T, int N, int Ways)>(); var jobs = (from sk in new[] { 0.35f, 0.6f, 0.9f } from way in new[] { Way.Dropper, Way.Trapper, Way.Burner, Way.Builder, Way.Thrower, Way.Teller, Way.Inventor } from n in Enumerable.Range(1, nights) select (sk, way, n)).ToArray();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j =>
        {
            uint seed = (uint)(j.n * 13 + (int)j.way); var s = Setup.Making(seed); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var p = new MakerPilot(g, j.way, j.sk, seed);
            while (g.Game.Ending == Ending.None && w.Tick < 60 * 400) { p.Step(World.Dt); w.Step(); w.Events.Clear(); } all.Add((j.sk, j.way, Stars.Beaten(g), g.Game.Elapsed, g.Count, Stars.Ways(g)));
        });
        foreach (var by in all.GroupBy(r => r.Skill).OrderBy(q => q.Key)) { var won = by.Where(r => r.Won).ToArray(); string Q(IEnumerable<float> v) { var a = v.OrderBy(x => x).ToArray(); return a.Length == 0 ? "-" : $"{a[a.Length / 4]:F0}/{a[a.Length / 2]:F0}/{a[a.Length * 3 / 4]:F0}"; } Console.WriteLine($"skill {by.Key}: won {won.Length} of {by.Count()}, seconds {Q(won.Select(r => r.T))}, things {Q(won.Select(r => (float)r.N))}, ways {Q(won.Select(r => (float)r.Ways))} (quarter/middle/three quarters)"); }
        var good = all.Where(r => r.Won).ToArray(); foreach (var by in good.GroupBy(r => r.Way)) { int[] c = new int[4]; foreach (var r in by) c[(r.T <= Stars.MakerFast ? 1 : 0) + (r.N <= Stars.MakerFew ? 1 : 0) + (r.Ways >= Stars.MakerWays ? 1 : 0)]++; Console.WriteLine($"  {by.Key,-9} wins {by.Count(),3}: no star {c[0]}, one {c[1]}, two {c[2]}, three {c[3]}; fast {by.Count(r => r.T <= Stars.MakerFast)}, few {by.Count(r => r.N <= Stars.MakerFew)}, ways {by.Count(r => r.Ways >= Stars.MakerWays)}"); }
    }
}
/// <summary>The stars and the best time of the maker: only for a win over the monster, no single trick has all three, and Survival's record is left alone.</summary>
static class MarkChecks
{
    public static void Run(Action<string, bool, string> Check)
    {
        Maker Night(float at, int things, bool beaten, params Effect[] felt) { var s = Setup.Making(5); var w = new World(new MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 5); g.Game.Elapsed = at; g.Count = things; foreach (var e in felt) g.Deeds.Add(new(at, 0, e, "x", 0.5f)); if (beaten) foreach (var q in g.Moods) q.Off = true; else foreach (var q in g.Game.People) q.Alive = false; w.Step(); return g; }
        string Marks(Maker g) => string.Concat(Stars.Of(g).Select(static s => s.Done ? "*" : "-")); var many = new[] { Effect.Fire, Effect.Trip, Effect.Hold, Effect.Bite, Effect.Shock };
        var all = Night(100, 6, true, many); Check("maker: fast, few things, many ways: three stars", all.Game.Ending == Ending.Won && Marks(all) == "***", Marks(all)); var trick = Night(200, 30, true, Effect.Crush, Effect.Crush, Effect.Crush, Effect.Watch, Effect.Draw); Check("maker: one trick again and again wins no star, looking is no way", Marks(trick) == "---" && Stars.Ways(trick) == 1, $"{Marks(trick)} {Stars.Ways(trick)} ways"); var lost = Night(50, 3, false, many); Check("maker: no star without a win", lost.Game.Ending == Ending.Lost && Marks(lost) == "---", $"{lost.Game.Ending} {Marks(lost)}");
        var p = new Deepmaw.Core.Progress.Profile(); Deepmaw.Core.Progress.Rewards.Of(p, lost); Deepmaw.Core.Progress.Rewards.Of(p, trick); var news = Deepmaw.Core.Progress.Rewards.Of(p, all); Check("maker: a best time and its stars are kept, Survival's record is not touched", p.Maker is { Played: 3, Won: 2, Stars: 3 } && p.Maker.Fastest is > 99 and < 101 && news.Any(static q => q.Gain == Deepmaw.Core.Progress.Gain.FastestWin) && !p.Modes.ContainsKey(ModeKind.Survival), $"{p.Maker.Played} {p.Maker.Won} {p.Maker.Stars} {p.Maker.Fastest:F0} s");
        var again = Deepmaw.Core.Progress.Profile.FromText(p.ToText()); Check("maker: it is in the save and comes back", again.Maker is { Played: 3, Won: 2, Stars: 3 } && again.Maker.Medals.SetEquals(p.Maker.Medals) && again.ToText() == p.ToText(), $"{again.Maker.Medals.Count} medals");
    }
}
