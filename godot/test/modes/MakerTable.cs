using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
using Deepmaw.Core; using Deepmaw.Core.Modes; using Making;

/// <summary>The measure of Survival with a maker: do different ways to play win about equally often, and does saying one word again and again lose?</summary>
static class MakerTable
{
    public sealed record Night(bool Won, string How, float At, int Made, float Nerve, List<Felt> Deeds, Dictionary<string, int> Used, int Falls);
    public static Night Play(uint seed, Way way, float skill, string word = null, Action<Maker> each = null)
    {
        var s = Setup.Making(seed); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var p = new MakerPilot(g, way, skill, seed, word);
        while (g.Game.Ending == Ending.None && w.Tick < 60 * 600) { p.Step(World.Dt); w.Step(); each?.Invoke(g); w.Events.Clear(); }
        var q = g.Moods[0]; return new(g.Game.Ending == Ending.Won, g.Game.Ending != Ending.Won ? "swallowed" : q.Trapped ? "caught" : q.Off ? "driven off" : "helicopter", g.Game.Elapsed, g.Count, q.Nerve, g.Deeds, new(g.Used), w.Fights[q.Hunter.M.Id].Falls);
    }
    public static void Trace(uint seed, Way way, float skill, string word)
    {
        int n = 0; float t = 0; var r = Play(seed, way, skill, word, g => { var h = g.Game.Hunters[0]; var p = g.Game.Person; if ((t -= World.Dt) <= 0) { t = 3; Console.WriteLine($"{g.Game.Elapsed,6:F1} {h.State,-7} {MathF.Sqrt((h.M.X - p.X) * (h.M.X - p.X) + (h.M.Z - p.Z) * (h.M.Z - p.Z)),5:F0} m R {h.M.R:F2} v {h.M.SpeedNow:F1} nerve {g.Moods[0].Nerve:F2} charge {g.Charge:F0} things {g.All.Count}"); } while (n < g.Deeds.Count) { var d = g.Deeds[n++]; Console.WriteLine($"          {d.What} {d.Word} {d.Power:F2}"); } });
        Console.WriteLine($"{r.How} at {r.At:F0} s, made {string.Join(", ", r.Used.Select(q => $"{q.Key} {q.Value}"))}, falls {r.Falls}");
    }
    public static string Table(int n, float skill, bool words)
    {
        string Row(string name, Way way, string word) { var a = new Night[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => a[i] = Play((uint)i + 1, way, skill, word)); float P(Func<Night, bool> f) => 100f * a.Count(f) / n; return $"| {name} | {P(x => x.Won):F0} | {P(x => x.How == "driven off"):F0} | {P(x => x.How == "caught"):F0} | {P(x => x.How == "helicopter"):F0} | {a.Average(x => x.At):F0} | {a.Average(x => x.Made):F1} | {a.Average(x => x.Falls):F1} | {string.Join(" ", a.SelectMany(x => x.Deeds).GroupBy(d => d.What).OrderBy(q => q.Key).Select(q => $"{q.Key} {(float)q.Count() / n:F1}"))} |"; }
        Console.WriteLine($"{n} nights each, skill {skill}\n| way | won % | driven off | caught | helicopter | seconds | made | falls | felt, a night |\n|---|---|---|---|---|---|---|---|---|"); foreach (Way w in Enum.GetValues<Way>()) if (w != Way.Lazy) Console.WriteLine(Row(w.ToString(), w, null)); if (words) { FirstWords.Fill(); foreach (string q in Recipes.Names.Where(x => x != "test stool").ToArray()) Console.WriteLine(Row("only " + q, Way.Lazy, q)); } return "";
    }
}
