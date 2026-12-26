using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
using Deepmaw.Core; using Deepmaw.Core.Modes; using Making;

/// <summary>The measure of Survival with a maker: do different ways to play win about equally often, and does saying one word again and again lose?</summary>
static class MakerTable
{
    /// <summary>WHO=Gormaul QUARTER=1: another monster, another place.</summary>
    public static readonly Species Who = Enum.TryParse<Species>(Environment.GetEnvironmentVariable("WHO"), true, out var w) ? w : Species.Deepmaw; public static readonly int Quarter = Environment.GetEnvironmentVariable("QUARTER") == "1" ? 1 : 0;
    public sealed record Night(bool Won, string How, float At, int Made, float Nerve, List<Felt> Deeds, Dictionary<string, int> Used, int Falls);
    public static Night Play(uint seed, Way way, float skill, string word = null, Action<Maker> each = null)
    {
        var s = Setup.Making(seed, 1, Who, Quarter); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var p = new MakerPilot(g, way, skill, seed, word);
        while (g.Game.Ending == Ending.None && w.Tick < 60 * 600) { p.Step(World.Dt); w.Step(); each?.Invoke(g); w.Events.Clear(); }
        var q = g.Moods[0]; return new(g.Game.Ending == Ending.Won, g.Game.Ending != Ending.Won ? "swallowed" : q.Trapped ? "caught" : q.Off ? "driven off" : "helicopter", g.Game.Elapsed, g.Count, q.Nerve, g.Deeds, new(g.Used), w.Fights[q.Hunter.M.Id].Falls);
    }
    public static void Trace(uint seed, Way way, float skill, string word)
    {
        int n = 0; float t = 0; var r = Play(seed, way, skill, word, g => { var h = g.Game.Hunters[0]; var p = g.Game.Person; if ((t -= World.Dt) <= 0) { t = 3; Console.WriteLine($"{g.Game.Elapsed,6:F1} {h.State,-7} {MathF.Sqrt((h.M.X - p.X) * (h.M.X - p.X) + (h.M.Z - p.Z) * (h.M.Z - p.Z)),5:F0} m R {h.M.R:F2} v {h.M.SpeedNow:F1} nerve {g.Moods[0].Nerve:F2} charge {g.Charge:F0} things {g.All.Count}"); } while (n < g.Deeds.Count) { var d = g.Deeds[n++]; Console.WriteLine($"          {d.What} {d.Word} {d.Power:F2}"); } });
        Console.WriteLine($"{r.How} at {r.At:F0} s, made {string.Join(", ", r.Used.Select(q => $"{q.Key} {q.Value}"))}, falls {r.Falls}");
    }
    const string Words = "anvil,piano,safe,boulder,oil,glue,camp fire,battery,siren,meat,wall,bollard,car,cow,soap,torch,generator,vending machine";
    public static string Table(int n, float skill, bool words, string only = null)
    {
        string Row(string name, Way way, string word) { var a = new Night[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => a[i] = Play((uint)i + 1, way, skill, word)); float P(Func<Night, bool> f) => 100f * a.Count(f) / n; return $"| {name} | {P(x => x.Won):F0} | {P(x => x.How == "driven off"):F0} | {P(x => x.How == "caught"):F0} | {P(x => x.How == "helicopter"):F0} | {a.Average(x => x.At):F0} | {a.Average(x => x.Made):F1} | {a.Average(x => x.Falls):F1} | {string.Join(" ", a.SelectMany(x => x.Deeds).GroupBy(d => d.What).OrderBy(q => q.Key).Select(q => $"{q.Key} {(float)q.Count() / n:F1}"))} |"; }
        Console.WriteLine($"{n} nights each, skill {skill}\n| way | won % | driven off | caught | helicopter | seconds | made | falls | felt, a night |\n|---|---|---|---|---|---|---|---|---|"); if (only == null) foreach (Way w in Enum.GetValues<Way>()) if (w != Way.Lazy) Console.WriteLine(Row(w.ToString(), w, null)); if (words) { Making.Words.Fill(); foreach (string q in (only ?? Words).Split(",")) Console.WriteLine(Row("only " + q, Way.Lazy, q)); } return "";
    }
}
/// <summary>Which of the words the test players use the library knows, what they weigh, cost and mean.</summary>
static class MakerWords { public static void List(IEnumerable<string> words) { Making.Words.Fill(); foreach (string q in words) { var f = Maker.Meant(q); var c = System.Diagnostics.Stopwatch.StartNew(); var t = f.Make(1); double ms = c.Elapsed.TotalMilliseconds; var s = Sense.Of(t); Console.WriteLine($"{q,-16} {f.Recipe,-16} {t.Weight,7:F1} kg {t.Size.X:F1}x{t.Size.Y:F1}x{t.Size.Z:F1} parts {t.Parts.Count} hard {s.Hard:F2} slip {s.Slip} stick {s.Stick} fire {s.Fire} cur {s.Current} loud {s.Loud} bright {s.Bright:F2} food {s.Food:F1} {(s.Burns ? "burns" : "")} {(s.Conducts ? "conducts" : "")} {(s.Lives ? "lives" : "")} {(s.Fierce ? "FIERCE" : "")} danger {t.Danger:F2} courage {t.Courage:F2} speed {t.Speed:F2} mood {t.Mood} flies {t.Flies} hurry {(t.Alive == null ? 0 : Making.Life.Gait.Hurry(t.Alive)):F1} {ms:F1} ms {f.Note}"); } } }
/// <summary>Looks for a night in which a scene for a film goes well: all its words within so many seconds, each of them felt.</summary>
static class SceneSearch
{
    public static void Run(int n, string[] words, bool tell)
    {
        var rows = new (float Score, string Line)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            uint seed = tell ? (uint)n : (uint)i + 1; if (tell && i > 0) return; var s = Setup.Making(seed, 1, MakerTable.Who, MakerTable.Quarter); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var c = new Scene(g, words); int frame = 0, first = -1, last = -1; var said = new List<string>(); int heard = 0; float far = 0, hidden = 0, gap = 0, lastSaid = 0; int lids = 0;
            while (g.Game.Ending == Ending.None && frame < 15 * 150 && (last < 0 || frame < last + 60)) { c.Frame(() => { w.Step(); w.Events.Clear(); }, out var made); frame++; if (c.Open && first < 0) { first = frame; lids = g.Game.Lids + g.Game.Alarms; } if (first >= 0) { var q = g.Game.Person; foreach (var z in g.Game.Spots) if (z.Kind != SpotKind.Lid && (z.X - q.X) * (z.X - q.X) + (z.Z - q.Z) * (z.Z - q.Z) < 49) { hidden += 1 / 15f; break; } if (w.Crowd is { } cr) for (int k = 0; k < cr.Cars; k++) if (w.Food.Alive[cr.CarFood[k]] && (cr.Cx[k] - q.X) * (cr.Cx[k] - q.X) + (cr.Cz[k] - q.Z) * (cr.Cz[k] - q.Z) < 36) { hidden += 1 / 15f; break; } gap = MathF.Max(gap, (frame - MathF.Max(lastSaid, first)) / 15f); } if (made != null) { lastSaid = frame; said.Add($"{frame - first}:{made.Word}"); if (c.Next == words.Length) last = frame; } var m = g.Moods[0].Hunter.M; if (first >= 0) far = MathF.Max(far, MathF.Sqrt((m.X - g.Game.Person.X) * (m.X - g.Game.Person.X) + (m.Z - g.Game.Person.Z) * (m.Z - g.Game.Person.Z))); while (heard < g.Deeds.Count) { var d = g.Deeds[heard++]; if (first >= 0) said.Add($"{frame - first}:{d.What}-{d.Word}({d.Power:F2})"); } }
            float len = last < 0 ? 999 : (last + 45 - first) / 15f; var kinds = g.Deeds.Where(d => d.Power > 0.3f).Select(d => d.What).Distinct().Count(); rows[i] = (kinds * 10 - MathF.Max(0, len - 24) * 1.5f - MathF.Max(0, far - 34) - 1.2f * hidden - 2 * MathF.Max(0, gap - 6) - 6 * (g.Game.Lids + g.Game.Alarms - lids) + (g.Game.Ending == Ending.Won ? 15 : 0) - (g.Game.Ending == Ending.Lost ? 30 : 0), $"seed {seed}: first word at frame {first}, {len:F0} s, farthest {far:F0} m, beside a car {hidden:F0} s, longest pause {gap:F0} s, {g.Game.Ending}, falls {w.Fights[0].Falls}, lids {g.Game.Lids + g.Game.Alarms - lids}: {string.Join(" ", said)}");
        });
        foreach (var r in rows.Where(r => r.Line != null).OrderByDescending(r => r.Score).Take(8)) Console.WriteLine($"{r.Score:F0} {r.Line}");
    }
}
/// <summary>One made animal and one monster on the street: what it does, second by second.</summary>
static class BeastWatch { public static void Run(string word) { var s = Setup.Making(3); var w = new World(new MatchSetup { Seed = 3, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 3); g.Game.Elapsed = 60; var p = g.Game.Person; var m = g.Moods[0].Hunter.M; m.X = m.PrevX = p.X + 25; m.Z = m.PrevZ = p.Z; m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); g.Make(p, word, p.X + 8, p.Y, p.Z, 1.57f, out var made); for (int t = 0; t < 60 * 12; t++) { w.Step(); w.Events.Clear(); if (t % 30 == 0) { var b = made.Body; Console.WriteLine($"{t / 60f:F1} s {(b.Gone ? "gone" : "")} at {b.At.X - p.X:F1},{b.Foot - w.Island.HeightAt(b.At.X, b.At.Z):F2},{b.At.Z - p.Z:F1} v {b.Speed.Length:F1} up {b.Turn.Up.Y:F2} lost {made.Lost:F2}; monster {g.Moods[0].Hunter.State} {m.X - p.X:F1},{m.Z - p.Z:F1} nerve {g.Moods[0].Nerve:F2} {string.Join(" ", g.Deeds.Select(d => $"{d.What}({d.Power:F2})"))}"); } } } }
