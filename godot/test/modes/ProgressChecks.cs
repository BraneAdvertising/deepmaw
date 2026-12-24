using System; using System.IO; using System.Linq; using System.Text; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Combat; using Deepmaw.Core.Progress;
static class ProgressChecks
{
    static Profile Full()
    {
        var p = new Profile { Hero = Species.Ferrox, SeenIntro = true, StoryLevel = Level.Hard }; p.Species.Add(Species.Ferrox); var d = p.Of(ModeKind.Duel); d.Played = 9; d.Won = 4; d.Stars = 2; d.Score = 1234.5; d.Fastest = 98.25; d.Tallest = 41.5; d.Medals.Add(Goal.NeverDown); d.Medals.Add(Goal.SwallowRival);
        p.Beat[2] = 4; p.LostTo[1] = 3; p.Done.Add("spawn"); p.Done.Add("beach"); p.Enter["wanted"] = new Life { HeightM = 2.25, Levels = new[] { 0, 1, 0, 2, 0 }, Counts = new[] { 0, 3.5, 0, 9, 0 }, Eaten = 321, Seconds = 400, Gone = { Species.Skritch } };
        p.Check = new Checkpoint { Chapter = "wanted", Name = "Eat people", Tries = 2, Hero = new Life { HeightM = 3.125, Levels = new[] { 0, 1, 0, 2, 0 }, Counts = new[] { 11, 3.5, 0, 9, 0 }, Eaten = 377, Seconds = 512, Gone = { Species.Skritch } }, Counts = { ["people"] = 10, ["cops"] = 1 }, Got = { "people" } }; return p;
    }
    static void Set(Match m, string what, object v) => typeof(Match).GetProperty(what).SetValue(m, v);
    static Match Over(Setup s, Action<Match> arrange) { var w = new World(s.Seed); Scatter.Fill(w); var g = new Match(w, s, new Brawl()); w.Step(); arrange(g); return g; }

    public static void Run(Action<string, bool, string> Check)
    {
        string dir = Path.Combine(Path.GetTempPath(), "dm_progress_" + Guid.NewGuid().ToString("N")), file = Path.Combine(dir, "progress.json"); Directory.CreateDirectory(dir);
        try
        {
            string a = Full().ToText(), b = Profile.FromText(a).ToText(); Check("save: what is written is read back", a == b && Profile.Whole(a), $"{a.Length} letters");
            int whole = 0, wrong = 0; string old = new Profile().ToText(); for (int i = 0; i < a.Length; i++) if (Profile.Whole(a[..i])) whole++;
            Check("save: a cut-off text is never taken for a whole one", whole == 0, $"{a.Length} places tried");
            var bytes = Encoding.UTF8.GetBytes(a); for (int i = 0; i < bytes.Length; i += 7)
            {
                foreach (var f in Directory.GetFiles(dir)) File.Delete(f); SafeFile.Write(file, old, Profile.Whole); File.WriteAllBytes(file + ".new", bytes[..i]);   /* power cut while the new one was being written */ if (SafeFile.Read(file, Profile.Whole, out _) != old) wrong++;
                File.Move(file, file + ".bak", true); if (SafeFile.Read(file, Profile.Whole, out var from) != old || from != ".bak") wrong++;   /* and the main file gone too */
                File.WriteAllBytes(file, bytes[..i]); if (!SafeFile.Write(file, a, Profile.Whole) || SafeFile.Read(file, Profile.Whole, out from) != a || from != "" || File.ReadAllText(file + ".bak") != old) wrong++;   /* a broken main file must not become the backup */
            }
            Check("save: cut off anywhere, the last whole one is found and the backup stays good", wrong == 0, $"{wrong} wrong");
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f); File.WriteAllText(file + ".bak", old); File.WriteAllText(file + ".new", a); bool mid = SafeFile.Read(file, Profile.Whole, out var w2) == a && w2 == ".new"; bool then = SafeFile.Write(file, old, Profile.Whole) && File.ReadAllText(file + ".bak") == a;
            Check("save: stopped between the two renames, the new one counts", mid && then, $"read from {w2}");
            Check("save: a place that cannot be written says so", !SafeFile.Write(Path.Combine(file, "x", "y.json"), a, Profile.Whole), "no crash");
            var odd = Profile.FromText("{\"version\":1,\"hero\":\"Gormaul\",\"species\":[\"7\",3,\"Nobody\"],\"modes\":{\"Duel\":{\"played\":-4,\"won\":1e99,\"stars\":88,\"medals\":\"x\"},\"Free\":[]},\"story\":{\"done\":[\"spawn\",\"nowhere\",null],\"enter\":{\"beach\":{\"height\":\"tall\"},\"wanted\":{\"height\":99999,\"levels\":[9,9]}}}}"); var wanted = StoryMap.Find("wanted"); var e = StoryMap.Entry(odd, wanted);
            Check("save: nonsense in it becomes 'nothing yet'", odd.Hero == Species.Deepmaw && odd.Species.Count == 1 && odd.Of(ModeKind.Duel) is { Played: 0, Won: 0, Stars: 3 } && odd.Done.Count == 1 && e.HeightM == wanted.MostM && e.Levels[(int)Power.Atomic] == 0 && e.Levels[(int)Power.Dash] == 3, $"enters chapter 3 at {e.HeightM} m");
            var newer = Profile.FromText("{\"version\":5,\"garden\":{\"trees\":3},\"modes\":{\"Race\":{\"won\":2}}}").ToText(); Check("save: what a newer version wrote is kept", newer.Contains("trees") && newer.Contains("Race") && newer.Contains("\"version\": 5"), "");

            var p = new Profile(); var g = Over(Setup.Duel(5, Species.Gormaul, Level.Hard), m => { m.Kills[0] = 1; Set(m, "Elapsed", 400f); m.Tell(News.Swallowed, 0, 1); Set(m, "Ending", Ending.Won); }); var r1 = Rewards.Of(p, g); var d = p.Of(ModeKind.Duel);
            Check("a win on Hard: medals, the monster it swallowed, a record", d.Medals.SetEquals(new[] { Goal.SwallowRival, Goal.NeverDown, Goal.WinOnHard }) && r1.Any(x => x.Gain == Gain.Species && x.Species == Species.Gormaul) && d is { Played: 1, Won: 1, Stars: 2, Fastest: 400 } && p.Beat[2] == 1, $"{r1.Count} news");
            var lost = Over(Setup.Duel(6), m => { m.Falls[0] = 2; m.Tell(News.Swallowed, 1, 0); Set(m, "Ending", Ending.Lost); }); var r2 = Rewards.Of(p, lost); Check("a lost match counts and takes nothing away", d is { Played: 2, Won: 1, Stars: 2, Fastest: 400 } && d.Medals.Count == 3 && p.LostTo[2] == 1 && !r2.Any(x => x.Gain is Gain.Medal or Gain.FastestWin or Gain.BestStars), $"{r2.Count} news");
            var quick = Over(Setup.Duel(5, Species.Gormaul, Level.Hard), m => { m.Kills[0] = 1; Set(m, "Elapsed", 200f); m.Tell(News.Swallowed, 0, 1); Set(m, "Ending", Ending.Won); }); var r3 = Rewards.Of(p, quick); Check("a faster win is news, an old medal is not", r3.Any(x => x.Gain == Gain.FastestWin && x.Value == 200) && r3.Count(x => x.Gain == Gain.Medal) == 1 && !r3.Any(x => x.Gain == Gain.Species), $"{r3.Count} news");
            var open = Over(Setup.Duel(7), m => { }); Check("a match that is not over brings nothing", Rewards.Of(p, open).Count == 0 && d.Played == 3, "");

            var s = new Profile(); int n = 0; bool order = true; foreach (var c in StoryMap.Chapters) { order &= c.N == ++n && StoryMap.Current(s) == c && StoryMap.Chapters.Count(x => StoryMap.Of(s, x) == Place.Open) == 1; Rewards.Finish(s, c.Id, new Life { HeightM = c.MostM * 1.2 }); }
            Check("story: thirteen chapters open one after the other", order && n == 13 && s.Done.Count == 13 && s.Species.Count == 4 && StoryMap.Current(s).Id == "horizon", "");
            bool sane = StoryMap.Chapters.All(c => c.Goals.Length > 0 && c.Goals.Any(q => !q.Bonus) && c.LeastM <= c.EnterM && c.EnterM <= c.MostM && c.X is > 0 and < 1 && c.Y is > 0 and < 1 && c.Goals.All(q => q.Text.Contains("{height}") ? q.HeightM > 0 : true) && c.Act >= 1 && c.Act <= StoryMap.Acts.Length); double near = 9; foreach (var c in StoryMap.Chapters) foreach (var q in StoryMap.Chapters) if (c != q) near = Math.Min(near, Math.Sqrt(Math.Pow(c.X - q.X, 2) + Math.Pow(c.Y - q.Y, 2)));
            Check("story: every chapter has a goal, sizes that fit and a place of its own", sane && near > 0.08, $"nearest two {near:F2} apart"); var l0 = StoryMap.Entry(new Profile(), StoryMap.Find("fission")); Check("story: without a record a chapter starts like for a normal player", l0.HeightM == 69 && l0.Levels[(int)Power.Atomic] == 1, $"{l0.HeightM} m");
        }
        finally { Directory.Delete(dir, true); }
    }
}
