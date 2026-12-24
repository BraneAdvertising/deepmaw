// The story without the engine: chapters played from their first scene to their last by a test player.
// dotnet run -c Release --project godot/test/story            the checks
//                                             -- play [n]     lengths, falls and defeats of n lives at each difficulty and skill
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Progress; using Deepmaw.Core.Story;
string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "snd", "vo"))) root = Path.GetDirectoryName(root); var voice = new Voice(File.ReadAllText(Path.Combine(root, "snd", "vo", "lines.json")));

/* one try at a chapter, scenes included, 60 pictures a second */
Try Play(string id, Profile p, uint seed, float skill, Checkpoint from = null, bool skip = false, Action<StoryRun> watch = null)
{
    var w = new World(new MatchSetup { Seed = seed }, 560); var g = new StoryRun(w, StoryMap.Find(id), p, voice, from); var bot = new StoryPilot(g, skill, seed); var clock = new Clock(); var cues = new List<Cue>(); var said = new List<string>(); float real = 0, first = -1, tenth = -1, films = 0; bool sane = true; var at = new List<float>(); g.GoalMet += _ => at.Add(g.Seconds);
    while (g.Act != Act.Won && g.Act != Act.Lost && real < 1500)
    {
        real += 1 / 60f; g.Frame(1 / 60f); if (skip) g.Skip(); if (g.Scene != null) { films += 1 / 60f; var (e, l, fov) = g.View(); sane &= float.IsFinite(e.X + e.Y + e.Z + l.X + l.Y + l.Z) && fov is > 10 and < 90; } clock.Scale = g.Slow; for (int n = clock.Advance(1 / 60.0); n > 0; n--) { bot.Step(w); w.Step(); }
        if (first < 0 && g.Playing && g.Hero.Eaten > 0) first = g.Seconds; if (tenth < 0 && g.Hero.Eaten >= 10) tenth = g.Seconds; w.Events.Clear(); cues.AddRange(g.Cues); g.Cues.Clear(); said.AddRange(g.Spoken.Select(s => s.Line.Caption)); g.Spoken.Clear(); watch?.Invoke(g); sane &= float.IsFinite(g.Hero.R + g.Hero.X);
    }
    return new(g, g.Act, g.Seconds, real, films, first, tenth, g.Shore.Falls, said, cues, sane, at);
}
var T = Stopwatch.StartNew(); int bad = 0; void Check(string name, bool ok, string info) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  {info}"); if (!ok) bad++; }
static float Q(IEnumerable<float> v, float q) { var a = v.OrderBy(x => x).ToArray(); return a.Length == 0 ? 0 : a[Math.Min(a.Length - 1, (int)(q * a.Length))]; }

if (args.Length > 0 && args[0] == "play")
{
    int n = args.Length > 1 ? int.Parse(args[1]) : 40; foreach (var id in new[] { "spawn", "beach" }) foreach (var l in new[] { Level.Easy, Level.Normal, Level.Hard }) foreach (float k in new[] { 0.1f, 0.3f, 0.6f, 0.9f })
            { var r = new Try[n]; Parallel.For(0, n, i => r[i] = Play(id, new Profile { StoryLevel = l, SeenIntro = true }, (uint)i + 1, k, null, true)); Console.WriteLine($"{id} {l,-6} skill {k}: won {100 * r.Count(x => x.Act == Act.Won) / n} %, {Q(r.Select(x => x.Seconds), 0.1f):F0} / {Q(r.Select(x => x.Seconds), 0.5f):F0} / {Q(r.Select(x => x.Seconds), 0.9f):F0} s, first bite {Q(r.Select(x => x.First), 0.5f):F1}, tenth {Q(r.Select(x => x.Tenth), 0.5f):F0} s, blows {r.Average(x => x.Run.Shore.Blows):F1}, falls {r.Average(x => x.Falls):F1}, height at the end {2.3f * r.Average(x => x.Run.Hero.R):F2} m, goals at {string.Join(" ", Enumerable.Range(0, 3).Select(i => $"{Q(r.Where(x => x.Goals.Count > i).Select(x => x.Goals[i]), 0.5f):F0}"))}"); }
    return 0;
}

Check("every line of the first chapters is recorded", StoryTexts.Lines().All(s => voice.Find(s).File != "") && StoryMap.Chapters.Take(2).All(c => voice.Find(c.After).File != ""), string.Join(" | ", StoryTexts.Lines().Where(s => voice.Find(s).File == "")) + $"{voice.Count} texts known");
{
    var p = new Profile(); var a = Play("spawn", p, 7, 0.6f); string film = $"{a.Films:F0} s of film, first bite {a.First:F1} s, {a.Seconds:F0} s of play, {2.3f * a.Run.Hero.R:F2} m";
    Check("chapter 1 from the newsreel to its last line", a.Act == Act.Won && a.Sane && a.Said.Contains("Four miles below, something drank the light.") && a.Said[^1] == "The surviving ones, at any rate.", film); Check("the newsreel takes about half a minute, the first bite comes within ten seconds of play", new SceneRunLength(Scenes.Newsreel(voice)).T is > 25 and < 40 && a.First < 10, $"{Scenes.Newsreel(voice).Length:F1} s");
    Check("the gull is seen once, in the middle", a.Said.Count(s => s.StartsWith("A gull")) == 1, ""); Check("each line is said once", a.Said.Count == a.Said.Distinct().Count(), $"{a.Said.Count} lines"); Check("blast, tower and black and white are over when play begins", a.Cues.Last(c => c.Kind == CueKind.Film).Value == 0 && a.Cues.Last(c => c.Kind == CueKind.Stage).Value == 0 && a.Cues.Any(c => c.Kind == CueKind.Blast), "");
    Check("chapter 2 is open, with the hero as it left the water", p.Done.Contains("spawn") && StoryMap.Of(p, StoryMap.Find("beach")) == Place.Open && Math.Abs(p.Enter["beach"].HeightM - a.Run.Leaves.HeightM) < 1e-9 && p.SeenIntro && p.Check == null, $"{p.Enter["beach"].HeightM:F3} m, {p.Enter["beach"].Eaten} eaten");
    p = Profile.FromText(p.ToText()); var b = Play("beach", p, 7, 0.6f); Check("chapter 2 begins at that size", Math.Abs(b.Run.Entry.HeightM - Math.Clamp(a.Run.Leaves.HeightM, 0.69, 1.15)) < 1e-6, $"{b.Run.Entry.HeightM:F3} m"); Check("chapter 2 from its opening to its last line", b.Act == Act.Won && b.Sane && b.Said[0] == "SUNSET BEACH · A HOLIDAY WEEKEND" && b.Said[^1].StartsWith("Somebody called the police"), $"{b.Films:F0} s of film, {b.Seconds:F0} s of play, {2.3f * b.Run.Hero.R:F2} m, falls {b.Falls}");
    Check("the lifeguard looks twice, and the beach runs", b.Said.Contains("Please do not feed the... what is that?") && b.Cues.Any(c => c.Kind == CueKind.Scare), ""); Check("life goes on: totals add up", b.Run.Leaves.Eaten == a.Run.Leaves.Eaten + b.Run.Hero.Eaten && b.Run.Leaves.Seconds > a.Run.Leaves.Seconds, $"{b.Run.Leaves.Eaten} eaten in {b.Run.Leaves.Seconds:F0} s");
}
{ var a = Play("spawn", new Profile(), 11, 0.6f, null, true); Check("who skips is playing at once", a.Act == Act.Won && a.Films < 12 && a.Said.Contains("Newsreel skipped. History happened anyway.") && !a.Run.Places.Sunk && a.Run.Under == 0, $"{a.Films:F1} s of film"); }
{ var x = Play("beach", new Profile { SeenIntro = true }, 5, 0.5f, null, true); var y = Play("beach", new Profile { SeenIntro = true }, 5, 0.5f, null, true); Check("same seed, same chapter", x.Seconds == y.Seconds && x.Run.Hero.R == y.Run.Hero.R && x.Said.SequenceEqual(y.Said), $"{x.Seconds:F2} s"); }
{
    /* lose it on purpose: a defeat goes on from the checkpoint, through a saved text */
    var p = new Profile { SeenIntro = true }; Checkpoint seen = null; var a = Play("beach", p, 9, 0.6f, null, true, g => { if (g.Checked != null && g.Playing) { seen ??= g.Checked; g.Shore.Falls = 9; } });
    Check("a defeat after a goal leaves a checkpoint", a.Act == Act.Lost && p.Check != null && p.Check.Tries == 1 && a.Said[^1].StartsWith("Kicked into the sea"), p.Check?.Name + $" {p.Check?.Hero.HeightM:F2} m"); var q = Profile.FromText(p.ToText()); var c = q.Check;
    Check("the checkpoint survives the save", c != null && c.Chapter == "beach" && c.Name == p.Check.Name && c.Hero.HeightM == p.Check.Hero.HeightM && c.Got.SetEquals(p.Check.Got) && c.Counts.OrderBy(k => k.Key).SequenceEqual(p.Check.Counts.OrderBy(k => k.Key)) && q.ToText() == p.ToText(), string.Join(" ", c?.Counts ?? new()));
    var b = Play("beach", q, 9, 0.6f, c, true); Check("from the checkpoint to the end", b.Act == Act.Won && q.Check == null && b.Seconds < 400 && q.Done.Contains("beach"), $"{b.Seconds:F0} s more"); q.Check = c; Rewards.NewStory(q); Check("a new story forgets it", q.Check == null, "");
    foreach (var broken in new[] { "{\"version\":1,\"story\":{\"check\":7}}", "{\"version\":1,\"story\":{\"check\":{\"chapter\":\"nowhere\",\"hero\":{\"height\":2}}}}", "{\"version\":1,\"story\":{\"check\":{\"chapter\":\"beach\",\"hero\":{\"height\":-2}}}}" }) if (Profile.FromText(broken).Check != null) Check("a broken checkpoint is none", false, broken);
}
{ var p = new Profile { SeenIntro = true }; p.Enter["beach"] = new Life { HeightM = 9 }; var a = Play("beach", p, 3, 0.6f, null, true); Check("a hero too big for the chapter is held to its limit, and the goal lies above it", a.Run.Entry.HeightM == 1.15 && a.Run.HeightOf(2) == 1.748 && a.Act == Act.Won, $"{a.Seconds:F0} s"); }
{ var full = Play("beach", new Profile { SeenIntro = true }, 6, 0.8f, null, true, g => { if (g.Playing && g.Met(2) && g.Seconds < 390) g.Hero.Health = 0.2f; }); Check("the appetite ends: a long stay does not finish chapter 3", 2.3f * full.Run.Hero.R < 1.21f * 1.748f, $"{2.3f * full.Run.Hero.R:F2} m after {full.Seconds:F0} s"); }
{
    var n = new Try[60]; Parallel.For(0, 60, i => n[i] = Play(i % 2 == 0 ? "spawn" : "beach", new Profile { SeenIntro = true }, (uint)i + 20, 0.3f, null, true)); float s = Q(n.Where((_, i) => i % 2 == 0).Select(x => x.Seconds), 0.5f), b = Q(n.Where((_, i) => i % 2 == 1).Select(x => x.Seconds), 0.5f);
    Check("a newcomer gets through, in one to five minutes each (the growth limit alone takes 70 s in chapter 2)", n.Count(x => x.Act == Act.Won) >= 51 && s is > 70 and < 300 && b is > 65 and < 300, $"{n.Count(x => x.Act == Act.Won)} of 60, median {s:F0} s and {b:F0} s"); Check("nothing is ever not a number", n.All(x => x.Sane), "");
}
{ var n = new Try[24]; Parallel.For(0, 24, i => n[i] = Play("beach", new Profile { SeenIntro = true }, (uint)i + 50, i < 12 ? 0.1f : 0.9f, null, true)); float x = n.Take(12).Sum(t => t.Run.Shore.Blows), y = n.Skip(12).Sum(t => t.Run.Shore.Blows); Check("the dogs matter: who does not look is bitten more often", x > 1.4f * y && x > 12, $"{x / 12:F1} blows against {y / 12:F1}"); }
{ int lost = 0, fell = 0; for (uint i = 0; i < 6; i++) { var w = new World(new MatchSetup { Seed = i + 1 }, 560); var g = new StoryRun(w, StoryMap.Find("beach"), new Profile { StoryLevel = Level.Hard }, voice, null, false); g.Hero.X -= 14 * g.Places.Out.X; g.Hero.Z -= 14 * g.Places.Out.Z; while (g.Playing && g.Seconds < 240) { g.Hero.In = default; w.Step(); w.Events.Clear(); } if (g.Act == Act.Lost) lost++; if (g.Shore.Falls > 0) fell++; } Check("who only stands on the beach on Hard is knocked down, and mostly loses", fell >= 5 && lost >= 3, $"{fell} fell, {lost} lost, of 6"); }
{ var w = new World(new MatchSetup { Seed = 4 }, 560); var g = new StoryRun(w, StoryMap.Find("beach"), new Profile(), voice, null, false); var bot = new StoryPilot(g, 0.5f, 4); for (int i = 0; i < 1200; i++) { bot.Step(w); w.Step(); w.Events.Clear(); } var t = Stopwatch.StartNew(); int k = 0; long a = GC.GetAllocatedBytesForCurrentThread(); for (; k < 1800 && g.Playing; k++) { bot.Step(w); w.Step(); w.Events.Clear(); } a = GC.GetAllocatedBytesForCurrentThread() - a; Check("a step is cheap and makes next to no garbage", a < 200000 && t.Elapsed.TotalMilliseconds / k < 0.6, $"{t.Elapsed.TotalMilliseconds / k:F3} ms, {a} bytes in {k} steps, {g.Shore.Count} things"); }
Console.WriteLine(bad == 0 ? "all passed" : $"{bad} FAILED"); Console.WriteLine($"{T.Elapsed.TotalSeconds:F1} s"); return bad;

sealed record Try(StoryRun Run, Act Act, float Seconds, float Real, float Films, float First, float Tenth, int Falls, List<string> Said, List<Cue> Cues, bool Sane, List<float> Goals);
readonly struct SceneRunLength { public readonly float T; public SceneRunLength(Scene s) { var r = new SceneRun(s); var c = new List<Cue>(); while (!r.Over) { r.Step(1 / 60f, c); T += 1 / 60f; } } }
