using System;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// The game's first scene (game/start.tscn): title, set-up, match (game/main.tscn), pause, end. It reads World.Match (core/Modes) and the monsters into the HUD and hands the settings to
/// camera and controls; the rules do not know it. With --shot, --bot, --r, --walk or --play on the command line it starts in the match; a picture by --shot shows no HUD unless --hud is given.
/// Pictures of screens: --uishot=file.png [--play] [--paused] [--end] [--after=4]; online: [--meet=host|address] [--leave=seconds]
/// </summary>
public partial class GameLink : Node
{
    static readonly System.Collections.Generic.Dictionary<Species, string[]> Forms = new() { [Species.Deepmaw] = new[] { "Mawlet", "Trenchling", "Deepmaw", "Abyssal Titan" } };
    static readonly string[] Modes = { "Duel", "Feast", "Free Play", "Survival" }; static readonly string[] Names = { "deepmaw", "ferrox", "gormaul", "skritch" };
    UiRoot ui; Main game; SurvivalGame foot; TitleStage living; Deepmaw.Game.Net.OnlineGame net; bool joined; double since, leaveAt = Main.ArgF("leave", 0); ChaseCamera cam; Controls controls; ImageTexture map; TextureRect back; MatchSetup setup; float yaw0, x0, z0; double notice; readonly int[] levels = new int[Powers.Count]; string say = "", saySub = "", daring = ""; int heard; readonly HudState.Goal goal = new(), part = new();

    void Speed() => GetTree().ChangeSceneToFile("res://game/speed.tscn");
    public override void _Ready()
    {
        if (Main.Arg("speedtest") != null) { SetProcess(false); CallDeferred(nameof(Speed)); return; }   // the speed test of the real game (Look/SpeedTest.cs)
        if (Main.Arg("same") != null) { foreach (var (what, sum) in Deepmaw.Net.SameWorld.Sums()) GD.Print($"{sum:x16} {what}"); QuitGuard.Now(GetTree()); return; }   // two PCs that print the same can play together (core/Net/SameWorld.cs)
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 20; bool shot = (Main.Arg("shot") ?? Main.Arg("strip")) != null, direct = shot || Main.Arg("uishot") == null && (Main.Arg("bot") ?? Main.Arg("r") ?? Main.Arg("mode") ?? Main.Arg("walk") ?? Main.Arg("playfor")) != null || Main.Arg("play") != null;
        Log.Begin(); if (!Safety.CanDraw) { Safety.Explain(this); return; } if (Main.Arg("selftest") != null) { AddChild(new SelfTest()); return; }
        if (Main.Arg("uishot") != null || shot) UiSettings.Path = "user://no_settings.cfg";   // pictures always look the same
        var l = this.Add(new CanvasLayer { Layer = 0 }); back = l.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Texture = GD.Load<Texture2D>("res://ui/demo/title.jpg") }); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = !shot && Main.Arg("uishot") == null && Main.Arg("size") == null; AddChild(ui); ui.Start += Load; ui.Restarted += Begin; ui.ToTitle += () => { Stop(); Alive(); }; ui.Title.Together = Meet; ui.Title.Story = Tell; ui.Title.LeftTogether = () => { if (net != null && !joined) Stop(); }; ui.Title.Home(); UiSettings.Changed += Apply;
        Safety.Begin(); if (Safety.Lowered) Safety.Tell(this); First();
        if (Main.Arg("story") is string tale) Tell(tale, false); else if (Main.Arg("meet") is string where) { ui.Title.OpenTogether(); Meet(where, "deepmaw", 3); } else if (direct) Begin(); else Alive(); if (shot && Main.Arg("hud") == null) ui.Visible = false; if (Main.Arg("uishot") is string f) Shot(f);
    }
    public override void _ExitTree() => UiSettings.Changed -= Apply;
    /// <summary>The first pictures of the program are the most dangerous ones: until they are drawn the start counts as unfinished.</summary>
    async void First() { Safety.Loading(); for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (game is not { Loading: true }) Safety.Clear(); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) QuitGuard.Now(GetTree()); }
    void Stop() { if (net != null) { net.Leave(); net = null; joined = false; ui.Live = false; } if (foot != null) { RemoveChild(foot); foot.QueueFree(); foot = null; ui.Hud.S.Foot = null; } if (game != null) { RemoveChild(game); game.QueueFree(); game = null; } back.Visible = true; back.Modulate = Colors.White; Input.MouseMode = Input.MouseModeEnum.Visible; }
    void Begin()
    {
        Still(); if (setup?.Rules is { } who) { var l = new System.Collections.Generic.List<Species> { who.Hero }; foreach (var q in who.Rivals) l.Add(q.Species); Ahead.Keep(l.ToArray()); }
        if (setup?.Rules?.Kind == ModeKind.Survival || setup == null && Main.Arg("mode") == "survival") { OnFoot(); return; }
        Stop(); game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); game.Setup = setup; game.ProcessMode = ProcessModeEnum.Pausable; AddChild(game); MoveChild(game, 0); setup = game.Setup; back.Visible = false; notice = 0; heard = 0; say = saySub = daring = "";
        foreach (var c in game.GetChildren()) { if (c is ChaseCamera k) cam = k; else if (c is Controls q) controls = q; else if (c is CanvasLayer t) t.Visible = Main.Arg("shot") == null && UiSettings.ShowFps; }   // Main's own line of numbers comes with the frame rate
        for (int i = 0; i < levels.Length; i++) levels[i] = game.Player.Powers.Level((Power)i); yaw0 = cam.Yaw; x0 = game.Player.X; z0 = game.Player.Z; map = Chart(game.World.Island); UiSettings.Bind(); UiSettings.LetGo(); felt = 1; Apply("start"); ui.ShowPlay();
    }
    void Apply(string what)
    {
        if (ui == null) return; var eyes = foot != null ? foot.Eye : cam; var hands = foot != null ? foot.Controls : controls; if (game == null && foot == null && !joined) return; eyes.Fov = UiSettings.Fov - 7; hands.MouseSpeed = 0.0026f * UiSettings.LookSpeed; hands.StickSpeed = 2.6f * UiSettings.LookSpeed; hands.InvertY = UiSettings.InvertLook;   // Main's camera stands at 55 where the web version had 62
    }
    /// <summary>The island as a map: 256 x 256, drawn once.</summary>
    public static ImageTexture Chart(Island isle)
    {
        const int n = 256; var im = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); float s = isle.R0 * 1.42f; var sea = new Color("0f4a63"); var shoal = new Color("2a8aa0"); var sand = new Color("c8b98a"); var green = new Color("4c7d50"); var town = new Color("9a968a");
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = ((i + 0.5f) / n * 2 - 1) * s, z = ((j + 0.5f) / n * 2 - 1) * s, d = isle.Inland(x, z); im.SetPixel(i, j, d < -0.05f * isle.R0 ? sea : d < 0 ? shoal : d < 0.05f * isle.R0 ? sand : d < 0.3f * isle.R0 ? green : town); }
        return ImageTexture.CreateFromImage(im);
    }
    /// <summary>The living picture behind the title; the still one stays until it is ready.</summary>
    void Alive() { if (living != null || DisplayServer.GetName() == "headless") return; living = new TitleStage { Hour = Main.Arg("hour") is null ? DateTime.Now.Hour + DateTime.Now.Minute / 60f : Main.ArgF("hour", 12) }; living.Shown = () => back.CreateTween().TweenProperty(back, "modulate:a", 0.0, 0.8); AddChild(living); MoveChild(living, 0); }
    void Still() { if (living == null) return; RemoveChild(living); living.QueueFree(); living = null; back.Modulate = Colors.White; }
    static string Time(float s) => $"{(int)s / 60}:{(int)s % 60:00}";
    static string Id(Species s) => Names[(int)s];
    static string FormOf(Core.Monster m) => Forms.TryGetValue(m.Species, out var f) ? f[Math.Clamp(m.Form, 0, 3)] : "";

    public override void _Process(double dt)
    {
        Ahead.Look(); if (ui == null) return; if (foot != null && ui.Playing) { Walk(dt); return; } if (net != null && !Online()) return; if (game == null && net == null || !ui.Playing) return; var w = net?.World ?? game.World; var p = net?.Player ?? game.Player; var M = w.Match; var s = ui.Hud.S; float wide = w.Island.R0 * 1.42f * 2;
        if (M != null && M.Ending != Ending.None) { Finish(); return; }
        s.Species = Id(p.Species); s.Name = s.Species.ToUpper(); s.Form = FormOf(p); s.HeightM = Growth.ModelHeight * p.R; s.EatsUpToM = p.MaxFood; s.Health = M?.Brawl.Health(p.Id) ?? p.Health; double u = Math.Log(p.R / Growth.StartR) / Math.Log(1.18); s.Growth = (float)(u - Math.Floor(u));
        s.Mode = net != null ? net.Party != null ? Deepmaw.Game.Net.PartyPages.Name(net.Party.Kind) : "Together" : M == null ? "" : Modes[(int)M.Setup.Kind]; s.Clock = Time(net != null && M == null ? (float)since : M != null && float.IsFinite(M.Left) ? M.Left : w.Time); bool feast = M?.Setup.Kind == ModeKind.Feast; s.Progress = M != null && !M.Open && (M.Minds.Count > 0 || net != null) ? $"fighting starts in {Time(M.Setup.Truce - M.Elapsed)}" : net != null && M != null && net.Party.Kind is Deepmaw.Net.PartyKind.Feast or Deepmaw.Net.PartyKind.Free ? $"{M.Devoured * 100:0} of 80 % eaten" : net != null ? (net.Seated < 2 ? "waiting for friends" : $"{net.Seated} players") : feast ? $"{M.Devoured * 100:0} % of the island devoured" : $"{p.Eaten:N0} things eaten"; s.World = feast ? M.Devoured : 0; s.Map = map; s.Yaw = Mathf.Pi / 2 - cam.Yaw;
        s.Dots.Clear(); int n = 0; foreach (var m in w.Monsters)
        {
            bool hidden = M != null && M.Minds.Exists(q => q.M == m && q.Hidden); if (m.Alive && !hidden) s.Dots.Add(new() { X = m.X / wide + 0.5f, Y = m.Z / wide + 0.5f, Me = m == p, Species = Id(m.Species) }); if (m == p || hidden) continue; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++];
            r.Species = Id(m.Species); r.Name = net != null && m.IsPlayer ? $"Player {m.Id + 1}" : r.Species.ToUpper(); r.HeightM = Growth.ModelHeight * m.R; r.Health = M?.Brawl.Health(m.Id) ?? m.Health; r.Truce = M != null && !M.Open; r.Ratio = p.R / m.R; r.Dead = !m.Alive; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Near = d < 25 * Math.Max(m.R, p.R); bool bites = (M?.Brawl as Core.Combat.Brawl)?[m.Id] is { Winding: true } q2 && (q2.Foe == p.Id || q2.Victim == p.Id) && d < 6 * (m.R + p.R); r.Word = bites ? "Attacks you now" : ""; r.Alarm = bites ? 2 : 0;
        }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n);
        var H = M?.Happenings; string what = H?.Prize != null ? "Eat the glowing core" : H is { Bounty: >= 0 } ? $"Bring down {Words.Name(w.Monsters[H.Bounty].Species)}" : daring; s.Goals.Clear(); s.GoalsTitle = "";
        if (what.Length > 0) { s.GoalsTitle = "Event"; float left = H?.Prize?.Left ?? H?.Left ?? 0; goal.Text = what; goal.Count = Time(MathF.Max(0, left)); s.Goals.Add(goal); if (H?.Running is { } run) { part.Text = run.Kind == Dare.Eat ? $"{Math.Min(run.Now, run.Goal):0} of {run.Goal:0} eaten" : $"grown by {run.Now * 100:0} %"; part.Optional = true; s.Goals.Add(part); } }
        var fight = M?.Brawl as Core.Combat.Brawl ?? net?.Fight; Hands(s, fight?[p.Id]);
        for (int i = 0; i < Powers.Count; i++)
        {
            var q = (Power)i; var P = p.Powers; var h = s.Powers[i]; h.Level = P.Level(q); h.Have = P.Have(q); h.Need = P.Need(q); h.NeedHeight = P.NeedR(q, p.R) * Growth.ModelHeight; h.Cooldown = P.Cooldown(q); h.CooldownMax = P.CooldownMax(q); h.Active = P.Active(q); if (q == Power.Ray && fight?[p.Id] is { } me) { h.Heat = me.Heat; if (me.HeatLock > 0) { h.Cooldown = me.HeatLock; h.CooldownMax = Core.Combat.Tuning.RayLock; } }
            if (h.Level > levels[i]) { levels[i] = h.Level; say = PowerName(q); saySub = h.Level > 1 ? $"stronger, level {h.Level}" : (q == Power.Ray ? "Hold " : "Press ") + UiSettings.Label(h.Id); notice = 3.5; }
        }
        /* news of the rules, one after the other; what is older than five seconds is not worth a line any more */
        if (M != null) while (heard < M.Notices.Count && notice <= 0.8)
            {
                var q = M.Notices[heard++]; bool dare = q.What is News.Dare or News.DareDone or News.DareLost; Core.Monster At(int k) => !dare && k >= 0 && k < w.Monsters.Count ? w.Monsters[k] : null; var (big, small) = Words.Of(q.What, At(q.Who), At(q.Whom), q.Value, p, (Dare)Math.Max(0, q.Whom)); if (q.What == News.Dare) daring = small.Replace(" before the time is up", ""); else if (dare) daring = "";
                if (big.Length > 0 && M.Elapsed - q.At < 5) { say = big; saySub = small; notice = 3.5; }
            }
        if (p.Frenzy is { } z) { s.Mult = z.Mult; s.MultNext = z.Next; s.MultLeft = Mathf.Clamp(z.Left / z.Full, 0, 1); s.Score = z.Score; }
        s.Marks.Clear(); if (H?.Prize is { } core) Mark(HudState.MarkKind.Prize, core.X, w.Island.HeightAt(core.X, core.Z) + 2.4f * core.Size, core.Z, "deepmaw", "");
        foreach (var m in w.Monsters) { if (m == p || !m.Alive || M == null && net == null || M != null && M.Minds.Exists(q => q.M == m && q.Hidden)) continue; bool prize = H != null && H.Bounty == m.Id; Mark(prize ? HudState.MarkKind.Bounty : HudState.MarkKind.Rival, m.X, m.Y + 2.6f * m.R, m.Z, Id(m.Species), prize ? "Bounty  " : (net != null && m.IsPlayer ? $"Player {m.Id + 1}" : Words.Name(m.Species)) + "  "); }
        notice -= dt; s.Notice = notice > 0 ? say : ""; s.NoticeSub = notice > 0 ? saySub : ""; if (net != null && notice <= 0) s.NoticeSub = net.Line;
        ui.Hud.Coach.Swimming = p.Depth > 1.3f * p.R; for (int i = 0; i < Powers.Count; i++) if (p.Powers.Cooldown((Power)i) > 0 || p.Powers.Active((Power)i)) ui.Hud.Coach.Used = true; Shake(s.Health, s.Held); var c = ui.Hud.Coach.Did; c.Eaten = p.Eaten; c.Walked += Mathf.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) / Math.Max(0.1f, p.R); x0 = p.X; z0 = p.Z; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, cam.Yaw)); yaw0 = cam.Yaw; if (Input.IsActionJustPressed("bite")) c.Bites++;
    }
    /// <summary>A chapter of the story lane (game/Story/StoryGame.cs). It has an interface of its own; its way back to the title opens this scene anew.</summary>
    async void Tell(string id, bool goOn)
    {
        await Sign();         Still(); Stop(); var save = Progress.Keep.Now; if (!goOn && save.Check != null) { save.Check = null; Progress.Keep.Save(); } back.Visible = false; ui.Visible = false; GetViewport().GuiReleaseFocus(); AddChild(new Deepmaw.Story.StoryGame { Chapter = Core.Progress.StoryMap.Find(id), From = save.Check?.Chapter == id ? save.Check : null, Name = "Story" });
    }

    // ------------------------------------------------------------------ Together: a match of the online lane (game/Net/OnlineGame.cs)
    void Meet(string go, string hero, int seats)
    {
        Stop(); net = new() { Go = go, Hero = Array.IndexOf(Names, hero), Seats = seats, Seed = GD.Randi(), ProcessMode = ProcessModeEnum.Always }; AddChild(net); MoveChild(net, 0);
    }
    /// <summary>True while there is a match to show. Until the own monster is there the title screen stays.</summary>
    bool Online()
    {
        if (net.Over) { string why = net.Line; bool was = joined; Stop(); if (was) { Alive(); ui.ShowTitle(); ui.Title.OpenTogether(); } ui.Title.TogetherSays(why.Length > 0 ? why : "The match could not be opened."); return false; }
        var p = net.Player; if (p == null || net.Eye == null) return false; net.Idle = ui.Pause.Visible; since += GetProcessDeltaTime(); if (leaveAt > 0 && since > leaveAt) { leaveAt = 0; ui.SetPaused(false); ui.ShowTitle(); Stop(); Alive(); return false; }
        if (joined && cam != net.Eye) joined = false;   // another match with the same people: a new world, camera and controls
        if (!joined)
        {
            Still(); joined = true; since = 0; cam = net.Eye; controls = net.Hands; back.Visible = false; notice = 0; heard = 0; say = saySub = daring = ""; ui.Live = true; ui.LiveLine = net.Hosting ? $"Friends can join at {Address()}" : ""; var s = ui.Hud.S; s.Foot = null; s.Mult = 1; for (int i = 0; i < levels.Length; i++) levels[i] = p.Powers.Level((Power)i); yaw0 = cam.Yaw; x0 = p.X; z0 = p.Z; map = Chart(net.World.Island); UiSettings.Bind(); UiSettings.LetGo(); felt = 1; Apply("start"); ui.ShowPlay();
        }
        return ui.Playing;
    }
    /// <summary>This computer's address in the house. For friends elsewhere it is not enough (docs/PORT_ONLINE.md).</summary>
    static string Address() { foreach (var a in IP.GetLocalAddresses()) if (a.StartsWith("192.168.") || a.StartsWith("10.") || a.StartsWith("172.") && a.Split('.') is { Length: 4 } q && int.TryParse(q[1], out int n) && n is >= 16 and < 32) return a; return "this computer's address"; }

    // ------------------------------------------------------------------ Survival: a person on foot
    void OnFoot()
    {
        Stop(); if (setup == null) { var q = Core.Modes.Setup.Survival((uint)Main.ArgF("seed", 7)); q.StartR = Main.ArgF("r", q.StartR); q.Length = Main.ArgF("length", q.Length); setup = new MatchSetup { Rules = q, Hour = Main.ArgF("hour", 17.5f) }; }
        foot = new SurvivalGame { Setup = setup, ProcessMode = ProcessModeEnum.Pausable }; AddChild(foot); MoveChild(foot, 0); back.Visible = false; notice = 0; heard = 0; say = saySub = ""; var s = ui.Hud.S; s.Foot = new(); s.Goals.Clear(); s.GoalsTitle = ""; s.Rivals.Clear(); s.Mult = 1; s.World = 0; map = Chart(foot.World.Island); yaw0 = foot.Yaw; walked = 0; UiSettings.Bind(); UiSettings.LetGo(); felt = 1; Apply("start"); ui.ShowPlay();
    }
    float walked;
    void Walk(double dt)
    {
        var g = foot.Game; var p = g.Person; var w = foot.World; var s = ui.Hud.S; var f = s.Foot; float wide = w.Island.R0 * 1.42f * 2; if (g.Ending != Ending.None) { Ended(); return; }
        s.Mode = "Survival"; s.Clock = Time(g.Rescue >= 0 ? g.Rescue : MathF.Max(0, g.Setup.Length - g.Elapsed)); s.Progress = g.Rescue >= 0 ? (g.Rescue > Survival.RescueTime - 14 ? "the helicopter is landing" : "until the helicopter leaves") : g.Open ? "until the helicopter comes" : $"they hunt you in {Time(g.Setup.Truce - g.Elapsed)}"; s.Map = map; s.Yaw = Mathf.Pi / 2 - foot.Yaw;
        s.Dots.Clear(); s.Dots.Add(new() { X = p.X / wide + 0.5f, Y = p.Z / wide + 0.5f, Me = true, Species = "deepmaw" }); s.Marks.Clear(); f.Danger = 0; int n = 0;
        foreach (var h in g.Hunters)
        {
            var m = h.M; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++]; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Species = Id(m.Species); r.Name = r.Species.ToUpper(); r.HeightM = Growth.ModelHeight * m.R; r.Dead = !m.Alive; if (!m.Alive) { r.Word = "Swallowed"; continue; }
            r.Alarm = h.State is Hunt.Chase or Hunt.Stare ? 2 : h.State == Hunt.Search ? 1 : 0; r.Word = $"{Words.Of(h.State, g.Open)}, {UiSettings.Length(MathF.Round(d / 5) * 5)}"; f.Danger = Math.Max(f.Danger, r.Alarm); s.Dots.Add(new() { X = m.X / wide + 0.5f, Y = m.Z / wide + 0.5f, Species = r.Species }); Mark(HudState.MarkKind.Rival, m.X, m.Y + 2.6f * m.R, m.Z, r.Species, r.Name + "  ");
        }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n); if (g.Rescue >= 0) Mark(HudState.MarkKind.Prize, g.LandX, w.Island.HeightAt(g.LandX, g.LandZ) + 5, g.LandZ, "deepmaw", "Helicopter  ");
        int at = p.Under > 0 ? -1 : g.InReach(); f.Use = at < 0 ? "" : Words.Of(g.Spots[at].Kind); f.Stamina = p.Stamina; f.Winded = p.Winded > 0; f.Flares = p.Flares; f.Crouch = p.WantCrouch; f.Sprint = p.WantSprint && p.Speed > 5; f.Dive = p.DiveWait > 0; f.Under = p.Under;
        while (heard < g.Notices.Count && notice <= 0.8) { var q = g.Notices[heard++]; var (big, small) = Words.Of(q.What, q.Who >= 0 && q.Who < w.Monsters.Count ? w.Monsters[q.Who] : null); if (big.Length > 0 && g.Elapsed - q.At < 5) { say = big; saySub = small; notice = 3; } }
        notice -= dt; s.Notice = notice > 0 ? say : ""; s.NoticeSub = notice > 0 ? saySub : ""; var c = ui.Hud.Coach.Did; c.Walked += (p.Moved - walked) / 2; walked = p.Moved; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, foot.Yaw)); yaw0 = foot.Yaw;
    }
    void Ended()
    {
        var g = foot.Game; if (Main.Arg("shot") == null) foot.ProcessMode = ProcessModeEnum.Disabled; var (title, line) = Words.End(g); float t = MathF.Min(g.Elapsed, g.Setup.Length); bool won = g.Ending == Ending.Won; var r = new EndResult { Won = won, Title = title, Line = line, Big = new[] { (g.Rescue >= 0 ? "Survived, all of it" : $"Survived, of {Time(g.Setup.Length)}", Time(t)), ("Times chased", $"{g.Chases}"), ("Closest they came", UiSettings.Length(MathF.Max(0, g.Nearest))) } };
        var news = Progress.Keep.Finish(g); foreach (var q in Core.Modes.Stars.Of(g)) { if (q.Done) r.Stars++; r.Goals.Add((Words.Of(q.Goal) + (news.Exists(n => n.Gain == Core.Progress.Gain.Medal && n.Goal == q.Goal) ? ", for the first time" : ""), q.Done)); } r.News = Words.Of(news); Core.Monster big = null; foreach (var h in g.Hunters) if (big == null || h.M.PeakR > big.PeakR) big = h.M;
        r.More.Add(("Distance on foot", UiSettings.Length(foot.Walked))); r.More.Add(("Chases shaken off", $"{g.Shaken}")); r.More.Add(("Biggest monster", $"{Words.Name(big.Species)}, {UiSettings.Length(big.PeakR * Growth.ModelHeight)}")); r.More.Add(("Alarms, flares, manholes", $"{g.Alarms}, {g.FlaresThrown}, {g.Lids}")); ui.ShowEnd(r);
    }
    static readonly string[] PartNames = { "head", "left arm", "right arm", "left leg", "right leg", "tail" };
    /// <summary>The own body in a fight: held, shoving, and what has been torn off.</summary>
    static void Hands(HudState s, Core.Combat.Fighter f)
    {
        s.Held = f is { Holder: >= 0 }; s.Shove = f is { Lock: >= 0 } && !s.Held; s.Share = s.Held ? f.Pulls / MathF.Max(0.1f, f.PullsNeeded) : s.Shove ? 0.5f + Math.Clamp(f.LockPush * 0.8f, -0.5f, 0.5f) : 0; int gone = 0; if (f != null) for (int i = 0; i < 6; i++) if (f.Parts.Lost((Core.Combat.Part)i) > 0.15f) gone |= 1 << i; if (gone == lost) return;
        lost = gone; s.Lost = ""; for (int i = 0; i < 6; i++) if ((gone >> i & 1) != 0) s.Lost += (s.Lost.Length > 0 ? ", " : "Growing back: ") + PartNames[i];
    }
    static int lost; float felt = 1; bool gripped;
    /// <summary>The gamepad trembles when the own body is hurt or caught.</summary>
    void Shake(float health, bool held) { float hit = felt - health; felt = health; if (UiSettings.Vibration && UiSettings.PadInUse && (hit > 0.02f || held && !gripped)) Input.StartJoyVibration(UiSettings.Pad, 0.3f, Mathf.Clamp(0.35f + 2 * hit, 0, 1), 0.25f); gripped = held; }
    void Mark(HudState.MarkKind kind, float x, float y, float z, string who, string text)
    {
        var cam = foot != null ? foot.Eye : this.cam; var at = new Vector3(x, y, z); var size = GetViewport().GetVisibleRect().Size; bool behind = cam.IsPositionBehind(at); var q = behind ? Vector2.Zero : cam.UnprojectPosition(at) / size; bool off = behind || q.X < 0 || q.X > 1 || q.Y < 0 || q.Y > 1; var l = cam.GlobalTransform.AffineInverse() * at;
        float dx = x - (foot?.Game.Person.X ?? net?.Player?.X ?? game.Player.X), dz = z - (foot?.Game.Person.Z ?? net?.Player?.Z ?? game.Player.Z); ui.Hud.S.Marks.Add(new() { Kind = kind, X = q.X, Y = q.Y, Off = off, Angle = behind ? Mathf.Atan2(MathF.Max(0.2f, MathF.Abs(l.Y)), l.X) : Mathf.Atan2(-l.Y, l.X), Species = who, Text = text + UiSettings.Length(Mathf.Sqrt(dx * dx + dz * dz)) });
    }
    static string PowerName(Power p) => p switch { Power.Atomic => "Atomic Breath", Power.Dash => "Dash", Power.Stomp => "Stomp", Power.Sweep => "Tail Sweep", _ => "Heat Ray" };

    void Finish()
    {
        var w = game.World; var M = w.Match; var p = game.Player; if (Main.Arg("shot") == null) game.ProcessMode = ProcessModeEnum.Disabled; var (title, line) = Words.End(M); var r = new EndResult { Won = M.Ending != Ending.Lost, Title = title, Line = line, HeightM = Growth.ModelHeight * p.PeakR, Eaten = p.Eaten, Time = Time(M.Elapsed) };
        var news = Progress.Keep.Finish(M); foreach (var t in Core.Modes.Stars.Of(M)) { if (t.Done) r.Stars++; r.Goals.Add((Words.Of(t.Goal) + (news.Exists(n => n.Gain == Core.Progress.Gain.Medal && n.Goal == t.Goal) ? ", for the first time" : ""), t.Done)); } r.News = Words.Of(news); if (M.Minds.Count > 0) { r.More.Add(("Rivals swallowed", $"{M.Kills[p.Id]} of {M.Minds.Count}")); r.More.Add(("Times you fell", $"{M.Falls[p.Id]}")); } if (M.Happenings is { Offered: > 0 } h) r.More.Add(("Events won", $"{h.Won}")); if (p.Frenzy is { Score: > 0 } z) { r.Score = $"{z.Score:N0}"; r.Best = news.Exists(q => q.Gain == Core.Progress.Gain.BestScore); if (z.BestMult > 1) r.More.Add(("Best frenzy", $"\u00d7{z.BestMult}")); } ui.ShowEnd(r);
    }
    /// <summary>One picture with the word on it, before the world is built and nothing moves for a moment.</summary>
    async System.Threading.Tasks.Task Sign()
    {
        var l = new CanvasLayer { Layer = 30 }; AddChild(l); var t = l.Add(UiStyle.Text("Loading", 30, 900, Colors.White)); t.AddThemeConstantOverride("outline_size", 10); t.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.7f)); t.HorizontalAlignment = HorizontalAlignment.Right; t.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight); t.GrowHorizontal = Control.GrowDirection.Begin; t.GrowVertical = Control.GrowDirection.Begin; t.OffsetRight = -48; t.OffsetBottom = -36;
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); l.QueueFree();
    }
    bool loading; async void Load(MatchSetup m) { if (loading) return; loading = true; setup = m; await Sign(); Begin(); loading = false; }
    /// <summary>--choose=duel: the player's own way, from the title over the set-up screen and START into the match.</summary>
    async System.Threading.Tasks.Task Choose(string mode)
    {
        async System.Threading.Tasks.Task Real(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout); ui.Title.OpenSetup(Enum.Parse<ModeKind>(mode, true), mode); var t = System.Diagnostics.Stopwatch.StartNew(); while (!Ahead.Ready(Species.Deepmaw) && t.Elapsed.TotalSeconds < 60) await Real(0.1); GD.Print($"CHOOSE models there {Ahead.Ready(Species.Deepmaw)} after {t.ElapsedMilliseconds} ms on the set-up screen");
        t.Restart(); ((Button)ui.Title.FindChild("start", true, false)).EmitSignal(BaseButton.SignalName.Pressed); while (!ui.Playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); GD.Print($"CHOOSE START took {t.ElapsedMilliseconds} ms, playing {ui.Playing}"); while ((foot?.World ?? game?.World)?.Time < 1.5f) await Real(0.1);
    }
    async void Shot(string file)
    {
        float after = Main.ArgF("after", 4); async System.Threading.Tasks.Task Wait(int k) { for (int i = 0; i < k; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } if (Main.Arg("meet") != null || Main.Arg("story") != null || living != null) await ToSignal(GetTree().CreateTimer(after), SceneTreeTimer.SignalName.Timeout); else for (int i = 0; i < 2000 && (game == null && foot == null ? i < 20 : (foot?.World ?? game.World).Time < after); i++) await Wait(1);
        if (Main.Arg("choose") is string mode) await Choose(mode); if (Main.Arg("paused") != null) { ui.SetPaused(true); await Wait(4); } if (Main.Arg("end") != null) { if (foot != null) Ended(); else if (game.World.Match != null) Finish(); await Wait(6); }
        var t = ui.Hud.S; if (Main.Arg("meet") != null) GD.Print($"MEET joined {joined}, title {ui.Title.Visible}, clock {t.Clock}, {t.Progress}, rivals {t.Rivals.Count} {(t.Rivals.Count > 0 ? t.Rivals[0].Name : "")}, paused {ui.Pause.Visible}, says '{ui.Title.TogetherLine}'"); if (DisplayServer.GetName() == "headless") { QuitGuard.Now(GetTree()); return; } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {game?.Player.R:F2} buses {AudioServer.BusCount}"); QuitGuard.Now(GetTree());
    }
}
