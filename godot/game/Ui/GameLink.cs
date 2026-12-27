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
    readonly BelowSign below = new(); FightSign sign; UiRoot ui; Main game; SurvivalGame foot; TitleStage living; Deepmaw.Game.Net.OnlineGame net; bool joined; double since, leaveAt = Main.ArgF("leave", 0); ChaseCamera cam; Controls controls; ImageTexture map; TextureRect back; MatchSetup setup; float yaw0, x0, z0; double notice; readonly int[] levels = new int[Powers.Count]; string say = "", saySub = "", daring = ""; int heard; bool opened; /* what the match is about has been said */ readonly HudState.Goal goal = new(), part = new();

    void Speed() => GetTree().ChangeSceneToFile("res://game/speed.tscn");
    public override void _Ready()
    {
        if (!Prepared.Mount()) { SetProcess(false); Prepared.Make(this, () => { SetProcess(true); _Ready(); }); return; }   // the first start of a package
        if (Main.Arg("speedtest") != null) { SetProcess(false); CallDeferred(nameof(Speed)); return; }   // the speed test of the real game (Look/SpeedTest.cs)
        if (Main.Arg("same") != null) { foreach (var (what, sum) in Deepmaw.Net.SameWorld.Sums()) GD.Print($"{sum:x16} {what}"); QuitGuard.Now(GetTree()); return; }   // two PCs that print the same can play together (core/Net/SameWorld.cs)
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 20; CardBook.Begin(this); bool shot = (Main.Arg("shot") ?? Main.Arg("strip") ?? Main.Arg("walkshots")) != null, direct = shot || Main.Arg("uishot") == null && (Main.Arg("bot") ?? Main.Arg("r") ?? Main.Arg("mode") ?? Main.Arg("walk") ?? Main.Arg("playfor")) != null || Main.Arg("play") != null;
        Log.Begin(); if (!Safety.CanDraw) { Safety.Explain(this); return; } if (Main.Arg("selftest") != null) { AddChild(new SelfTest()); return; } if (Main.Arg("soak") != null) { AddChild(new Soak()); return; }
        if (Main.Arg("tour") != null && !GetTree().Root.HasNode("Tour")) GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Tour { Name = "Tour" });
        if (Main.Arg("uishot") != null || shot || Main.Arg("tour") != null) UiSettings.Path = "user://no_settings.cfg";   // pictures always look the same
        var l = this.Add(new CanvasLayer { Layer = 0 }); back = l.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Texture = GD.Load<Texture2D>("res://ui/demo/title.jpg") }); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = !shot && Main.Arg("tour") == null && Main.Arg("uishot") == null && Main.Arg("size") == null; AddChild(ui); ui.Start += Load; ui.Restarted += TryBegin; ui.ToTitle += () => { Stop(); Alive(); }; ui.Title.Together = Meet; ui.Title.Story = Tell; ui.Title.LeftTogether = () => { if (net != null && !joined) Stop(); }; ui.Title.Home(); UiSettings.Changed += Apply;
        AddChild(new Watch()); AddChild(new Sounds.Clicks()); if (!direct) { AddChild(new Sounds.TitleMusic { Match = () => chapter || (game != null || foot != null || joined) && !covered && !ui.End.Visible }); if (Main.Arg("titlerec") != null) GetTree().CreateTimer(Main.ArgF("titlefor", 10)).Timeout += async () => { await Choose("duel"); if (Main.Arg("length") != null && game != null) game.World.Match.Setup.Length = Main.ArgF("length", 0); /* on to the result page, whose track is recorded as well */ }; }
        if (Safety.After is { } went) { Safety.After = null; Safety.Trouble(this, went); } Safety.Begin(); if (Safety.Lowered || Safety.Again) Safety.Tell(this); First();
        if (Main.Arg("rounds") != null) Rounds((int)Main.ArgF("rounds", 4));
        if (Main.Arg("story") is string tale) Tell(tale, false); else if (Main.Arg("meet") is string where) { ui.Title.OpenTogether(); Meet(where, "deepmaw", new Deepmaw.Net.PartySetup { Kind = Enum.Parse<Deepmaw.Net.PartyKind>(Main.Arg("party", "Free"), true), Players = (int)Main.ArgF("players", 3), Rivals = (int)Main.ArgF("rivals", 0), Length = Main.ArgF("length", 0), Out = Main.Arg("friends") == "out", Hunted = Main.Arg("hunted") != null, Bulk = (int)Main.ArgF("build", 0) }); } else if (direct) TryBegin(); else Alive(); if (shot && Main.Arg("hud") == null) ui.Visible = false; if (Main.Arg("uishot") is string f) Shot(f);
    }
    public override void _ExitTree() => UiSettings.Changed -= Apply;
    /// <summary>The first pictures of the program are the most dangerous ones: until they are drawn the start counts as unfinished.</summary>
    async void First() { Safety.Loading(); for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (game is not { Loading: true }) Safety.Clear(); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) QuitGuard.Now(GetTree()); }
    void Stop() { ui.Hud.Still = false; ui.Pause.Cheats = null; ui.Pause.Cut = null; if (net != null) { net.Leave(); net = null; if (foot != null) { foot = null; ui.Hud.S.Foot = null; } joined = false; ui.Live = false; } if (foot != null) { RemoveChild(foot); foot.QueueFree(); foot = null; ui.Hud.S.Foot = null; } if (game != null) { RemoveChild(game); game.QueueFree(); game = null; } back.Visible = true; back.Modulate = Colors.White; Input.MouseMode = Input.MouseModeEnum.Visible; }
    bool played;
    void Begin()
    {
        if (played) { GC.Collect(); GC.WaitForPendingFinalizers(); } played = true;   /* what the last match left is let go before the next one loads the same things */ Still(); if (setup?.Rules is { } who) { var l = new System.Collections.Generic.List<Species> { who.Hero }; foreach (var q in who.Rivals) l.Add(q.Species); Ahead.Keep(l.ToArray()); }
        if (setup?.Rules?.Kind == ModeKind.Survival || setup == null && Main.Arg("mode") is "survival" or "maker") { OnFoot(); return; }
        Stop(); game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); game.Setup = setup; game.ProcessMode = ProcessModeEnum.Pausable; AddChild(game); MoveChild(game, 0); setup = game.Setup; opened = false; back.Visible = false; notice = 0; heard = 0; lead.Reset(); say = saySub = daring = "";
        foreach (var c in game.GetChildren()) { if (c is ChaseCamera k) cam = k; else if (c is Controls q) controls = q; else if (c is CanvasLayer t) t.Visible = Main.Arg("shot") == null && UiSettings.ShowFps; }   // Main's own line of numbers comes with the frame rate
        for (int i = 0; i < levels.Length; i++) levels[i] = game.Player.Powers.Level((Power)i); yaw0 = cam.Yaw; x0 = game.Player.X; z0 = game.Player.Z; map = Chart(game.World.Island); UiSettings.Bind(); UiSettings.LetGo(); felt = 1; view.Reset(); { var q = ui.Hud.S; q.MapX = q.MapY = 0.5f; q.MapZoom = 1; q.HomeGone = false; q.Lands.Clear(); } Apply("start"); ui.ShowPlay(); ui.Pause.Cheats = new(game.World, game.Player, game.World.Match); ui.Pause.Cut = cam.Cut;
    }
    void Apply(string what)
    {
        if (ui == null) return; var eyes = foot != null ? foot.Eye : cam; var hands = foot != null ? foot.Controls : controls; if (game == null && foot == null && !joined || !IsInstanceValid(eyes) || !IsInstanceValid(hands)) return; /* an online story has hands of its own */ eyes.Fov = ChaseCamera.Lens(UiSettings.Fov); hands.MouseSpeed = 0.0026f * UiSettings.LookSpeed; hands.StickSpeed = 2.6f * UiSettings.LookSpeed; hands.InvertY = UiSettings.InvertLook;   // Main's camera stands at 55 where the web version had 62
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
    /// <summary>Online a monster can be there before its fighter.</summary>
    static float Hp(Match M, Core.Monster m) => M?.Brawl is Core.Combat.Brawl b ? b[m.Id]?.Health ?? m.Health : M?.Brawl.Health(m.Id) ?? m.Health;
    static string Time(float s) => $"{(int)s / 60}:{(int)s % 60:00}";
    static string Id(Species s) => Names[(int)s];
    static readonly string[] large = Array.ConvertAll(Names, n => n.ToUpper()); static string Large(Species s) => large[(int)s];
    static bool Hides(Match M, Core.Monster m) { if (M != null) foreach (var q in M.Minds) if (q.M == m && q.Hidden) return true; return false; }
    double wordsIn; object wordsOf; /* the clock and the line below it are written 15 times a second, at once in a new match */
    static string FormOf(Core.Monster m) => Forms.TryGetValue(m.Species, out var f) ? f[Math.Clamp(m.Form, 0, 3)] : "";

    public override void _Process(double dt)
    {
        Log.Late(); Race.Step(); if (Main.Arg("savemats") is string mats && Engine.GetProcessFrames() % 60 == 59) PlainMaterials.Save(GetTree().Root, mats); Ahead.Look(); if (ui == null) return; if (ui.Playing && !(game is { Loading: true } || foot is { Loading: true } || net is { Preparing: true })) Breath.Step(); if (net == null) ui.Pause.Cheats?.Keep(); Cover(game is { Loading: true } && !Main.Shooting || foot is { Loading: true } || net is { Preparing: true } || Telling()); if (net == null && foot != null && ui.Playing) { if (!foot.Loading) Walk(dt); return; } if (net != null && !Online()) return; if (net != null && foot != null) { Walk(dt); return; } if (game == null && net == null || !ui.Playing) return; var w = net?.World ?? game.World; var p = net?.Player ?? game.Player; var M = w.Match; var s = ui.Hud.S;
        if (net == null && M is { Ending: Ending.None, Finale.T: > 0.4f }) { ui.Hud.Visible = false; return; }   /* the star, the burst and the hole are looked at, not played: no bar, no map, no keys over them */
        if (net == null && M != null && M.Ending != Ending.None) { ui.Hud.Visible = false; /* the last look is free of signs */ if (Main.Arg("reel") == null /* a film plays the end itself */ && (Main.Shooting || !game.Closing(dt))) Finish(); return; }
        s.Species = Id(p.Species); s.Name = Large(p.Species); s.Form = FormOf(p); s.HeightM = Growth.ModelHeight * p.R; s.Feed(p.R, w.Isles is { Open: true }, w.Isles?.Skies is { Out: true }); s.Health = Hp(M, p); double u = Math.Log(p.R / Growth.StartR) / Math.Log(1.18); s.Growth = (float)(u - Math.Floor(u));
        s.Mode = net != null ? net.Party != null ? PartyScreen.Name(net.Party.Kind) : "Together" : M == null ? "" : Modes[(int)M.Setup.Kind]; bool words = (wordsIn -= dt) <= 0 || wordsOf != (object)w; if (words) { wordsIn = 1 / 15.0; wordsOf = w; s.Clock = Time(net != null && M == null ? (float)since : M != null && float.IsFinite(M.Left) ? M.Left : w.Time); } bool feast = M?.Setup.Kind == ModeKind.Feast; if (words) s.Progress = M != null && !M.Open && (M.Minds.Count > 0 || net != null) ? $"fighting starts in {Time(M.Setup.Truce - M.Elapsed)}" : net != null && M != null && net.Party.Kind is Deepmaw.Net.PartyKind.Feast or Deepmaw.Net.PartyKind.Free ? $"{M.Devoured * 100:0} of 60 % eaten" : net != null ? (net.Seated < 2 ? "waiting for friends" : $"{net.Seated} players") : feast ? $"{M.Devoured * 100:0}% of the island devoured" : $"{p.Eaten:N0} things eaten"; s.World = feast ? M.Devoured : 0; s.Map = map; s.Yaw = Mathf.Pi / 2 - cam.Yaw;
        view.Update(s, w, p.X, p.Z, s.HeightM, dt); s.Dots.Clear(); int n = 0; bool grips = false, open = false; foreach (var m in w.Monsters)
        {
            bool hidden = Hides(M, m); if (m.Alive && !hidden) s.Dots.Add(new() { X = view.At(m.X, m.Z).X, Y = view.At(m.X, m.Z).Y, Me = m == p, Species = Id(m.Species) }); if (m == p || hidden || M is { Vacant: true }) continue; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++];
            r.Species = Id(m.Species); r.Name = net != null ? net.Who(m.Id) : Large(m.Species); r.HeightM = Growth.ModelHeight * m.R; r.Health = m.Alive ? Hp(M, m) : 0; r.Truce = M != null && !M.Open; r.Ratio = p.R / m.R; r.Dead = !m.Alive; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Near = d < 25 * Math.Max(m.R, p.R); r.Far = d / Math.Max(m.R, p.R); grips |= m.Alive && !r.Truce && d < 5 * (m.R + p.R); bool bites = (M?.Brawl as Core.Combat.Brawl ?? net?.Fight)?[m.Id] is { Winding: true } q2 && (q2.Foe == p.Id || q2.Victim == p.Id) && d < 6 * (m.R + p.R); bool bare = !bites && (M?.Brawl as Core.Combat.Brawl ?? net?.Fight)?[m.Id] is { Bare: > 0, Down: <= 0 } && d < 4 * (m.R + p.R); open |= bare; r.Word = bites ? "Attacks you now" : bare ? "Open: strike now" : ""; r.Alarm = bites ? 2 : bare ? 1 : 0; if (!bites && !bare && r.Near && M != null && M.Open && m.Alive && p.Alive) Company(r, m, p, M.Brawl as Core.Combat.Brawl);
        }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n);
        ui.Hud.Still = M?.Finale != null; s.Person = null; s.Friends = net != null; s.Chased = ui.Hud.Coach.Chased; ui.Hud.Coach.Grips = grips; ui.Hud.Coach.Open = open;
        var H = M?.Happenings; string what = H?.Prize != null ? "Eat the glowing core" : H is { Bounty: >= 0 } ? $"Bring down {Words.Name(w.Monsters[H.Bounty].Species)}" : daring; s.Goals.Clear(); s.GoalsTitle = "";
        if (what.Length > 0) { s.GoalsTitle = "Event"; float left = H?.Prize?.Left ?? H?.Left ?? 0; goal.Text = what; goal.Count = Time(MathF.Max(0, left)); /* one line, not two that look like two tasks */ if (H?.Running is { Kind: Dare.Eat } meal) goal.Text += $"  {Math.Min(meal.Now, meal.Goal):0}"; s.Goals.Add(goal); if (H?.Running is { Kind: not Dare.Eat } run) { part.Text = $"grown by {run.Now * 100:0}%"; part.Optional = true; s.Goals.Add(part); } }
        if (what.Length == 0 && M is { Wide: true, Alone: true }) { s.GoalsTitle = "You are alone"; goal.Text = "No rival is left. Eat your way up to the stars"; goal.Count = ""; s.Goals.Add(goal); }
        var fight = M?.Brawl as Core.Combat.Brawl ?? net?.Fight; Hands(s, fight?[p.Id]); s.Time = s.Held && fight[fight[p.Id].Holder] is { Phase: Core.Combat.Phase.Hold } jaws ? 1 - Math.Clamp(jaws.T / MathF.Max(0.1f, jaws.Hold), 0, 1) : 1; s.Hope = !s.Held || fight[fight[p.Id].Holder] is not { Attack: Core.Combat.Attack.Seize } eater || fight[p.Id].Hope(eater.Hold);
        for (int i = 0; i < Powers.Count; i++)
        {
            var q = (Power)i; var P = p.Powers; var h = s.Powers[i]; h.Level = P.Level(q); h.Have = P.Have(q); h.Need = P.Need(q); h.NeedHeight = P.NeedR(q, p.R) * Growth.ModelHeight; h.Cooldown = P.Cooldown(q); h.CooldownMax = P.CooldownMax(q); h.Active = P.Active(q); if (q == Power.Ray && fight?[p.Id] is { } me) { h.Heat = me.Heat; if (me.HeatLock > 0) { h.Cooldown = me.HeatLock; h.CooldownMax = Core.Combat.Tuning.RayLock; } }
            if (h.Level > levels[i]) { levels[i] = h.Level; say = PowerName(q); saySub = h.Level > 1 ? $"stronger, level {h.Level}" : (q == Power.Ray ? "Hold " : "Press ") + UiSettings.Label(h.Id); notice = 3.5; }
        }
        /* news of the rules, one after the other; what is older than five seconds is not worth a line any more */
        if (net == null && M != null && !opened && M.Elapsed > 0.5f) { opened = true; var (big, small) = Words.Start(M); if (M.Elapsed < 5 && big.Length > 0) { say = big; saySub = small; notice = 5; } }
        if (M != null) while (heard < M.Notices.Count && notice <= 0.8 && !(M.Notices[heard] is { What: News.Down, Who: >= 0 } fresh && M.Brawl.Down(fresh.Who) && M.Brawl.Falling(fresh.Who)) /* first it falls, then the words (fight lane) */)
            {
                var q = M.Notices[heard++]; if (net?.Rules is { Foot: null, Story: null } room && q.What == News.Swallowed && room.WasPlayer(q.Whom)) continue; /* friends by their names: Comings */ bool dare = q.What is News.Dare or News.DareDone or News.DareLost; Core.Monster At(int k) => !dare && k >= 0 && k < w.Monsters.Count ? w.Monsters[k] : null; var (big, small) = Words.Of(q.What, At(q.Who), At(q.Whom), q.Value, p, (Dare)Math.Max(0, q.Whom)); if (q.What == News.Dare) daring = small.Replace(" before the time is up", ""); else if (dare) daring = "";
                if (big.Length > 0 && M.Elapsed - q.At < 5) { say = big; saySub = small; notice = q.What == News.Alone ? 6 : 3.5; }
            }
        if (p.Frenzy is { } z) { s.Mult = z.Mult; s.MultNext = z.Next; s.MultLeft = Mathf.Clamp(z.Left / z.Full, 0, 1); s.Score = z.Score; }
        s.Marks.Clear(); if (H?.Prize is { } core) Mark(HudState.MarkKind.Prize, core.X, w.Island.HeightAt(core.X, core.Z) + 2.4f * core.Size, core.Z, "deepmaw", "");
        bool ends = cam.Fight.Ends > 0.3f; /* the end of a fight has the picture to itself */
        foreach (var m in w.Monsters) { if (m == p || !m.Alive || m.Carried && ends || M == null && net == null || Hides(M, m)) continue; bool prize = H != null && H.Bounty == m.Id; if (m.R < Core.Play.Lead.Seen * p.R) continue; /* nobody would see it there */ Mark(prize ? HudState.MarkKind.Bounty : HudState.MarkKind.Rival, m.X, m.Y + 2.6f * m.R, m.Z, Id(m.Species), prize ? "Bounty  " : (net != null ? net.Who(m.Id) : Words.Name(m.Species)) + "  ", true, m.R, m.Y - p.Y); }
        if (H?.Prize == null && H is not { Bounty: >= 0 }) { if (Main.Arg("sign") != null && !lead.On) lead.Show(w, p); else if (!lead.Outward(w, p)) lead.Step(w, p); bool busy = false; foreach (var r in s.Rivals) busy |= r.Near && !r.Dead && !r.Truce; if (lead.On) s.Dots.Add(new() { X = view.At(lead.X, lead.Z).X, Y = view.At(lead.X, lead.Z).Y, Species = "food" }); if (lead.On && !busy) Mark(HudState.MarkKind.Food, lead.X, lead.High ?? MathF.Max(0, w.Island.HeightAt(lead.X, lead.Z)) + 2 + 2 * p.R, lead.Z, "deepmaw", lead.What + "  ", true, lead.Size, (lead.High ?? p.Y) - p.Y); Signs(s, w, p); }
        notice -= dt; s.Notice = notice > 0 && !ends ? say : ""; s.NoticeSub = notice > 0 && !ends ? saySub : ""; if (net != null && notice <= 0) s.NoticeSub = net.Line;
        if ((lookIn -= dt) <= 0)
        {
            lookIn = 0.5; var l = ui.Hud.Coach; (l.FoodNear, l.BigNear) = Core.Play.Lead.Around(w, p); l.Islands = lead.Isle; if (l.Islands) l.Land = lead.What;
        }
        if (!IsInstanceValid(sign) || sign.GetParent() != ui.Hud) { /* the old one goes with its HUD */ sign = new FightSign(); ui.Hud.AddChild(sign); ui.Hud.MoveChild(sign, 0); } sign.Show(net != null ? net.Fight : M is { Open: true } ? M.Brawl as Core.Combat.Brawl : null, w, p, cam, s.Held || s.Shove, (float)dt);
        below.Fill(s, w, p, net != null ? net.Rules?.Hunters : M?.Hunters, cam, (float)dt); ui.Hud.Coach.Space = w.Isles?.Skies is { Out: true }; ui.Hud.Coach.Swimming = w.Isles?.Skies is not { Out: true } && p.Depth > 1.3f * p.R; ui.Hud.Coach.Under = p.Sunk > 0.4f * p.R; if (p.Air && p.Depth > 1.3f * p.R) ui.Hud.Coach.Leapt = true; for (int i = 0; i < Powers.Count; i++) if (p.Powers.Cooldown((Power)i) > 0 || p.Powers.Active((Power)i)) ui.Hud.Coach.Used = true; Shake(s.Health, s.Held); var c = ui.Hud.Coach.Did; c.Eaten = p.Eaten; c.Walked += Mathf.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) / Math.Max(0.1f, p.R); x0 = p.X; z0 = p.Z; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, cam.Yaw)); yaw0 = cam.Yaw; if (Input.IsActionJustPressed("bite")) c.Bites++;
    }
    bool chapter;
    /// <summary>A chapter of the story lane (game/Story/StoryGame.cs). It has an interface of its own; its way back to the title opens this scene anew.</summary>
    /// <summary>For checks: opens a chapter by its id as the title does.</summary>
    public void OpenChapter(string id) => Tell(id, false);
    async void Tell(string id, bool goOn)
    {
        if (loading) return; loading = true; try { await Sign(); } finally { loading = false; } chapter = true; Still(); Stop(); var save = Progress.Keep.Now; if (!goOn && save.Check?.Chapter == id) { /* only this chapter begins anew; the place in another one is kept */ save.Check = null; Progress.Keep.Save(); } back.Visible = false; ui.Visible = false; GetViewport().GuiReleaseFocus(); AddChild(new Deepmaw.Story.StoryGame { ProcessMode = ProcessModeEnum.Pausable /* this node runs on while the menu is open, the chapter must not */, Chapter = Core.Progress.StoryMap.Find(id), From = save.Check?.Chapter == id ? save.Check : null, Name = "Story" });
        if (GetNodeOrNull<Deepmaw.Story.StoryGame>("Story") is { Stands: false } half) { RemoveChild(half); half.QueueFree(); Back("The chapter could not begin", new InvalidOperationException("the chapter was not built to its end")); }
    }

    // ------------------------------------------------------------------ Together: a match of the online lane (game/Net/OnlineGame.cs)
    void Meet(string go, string hero, Deepmaw.Net.PartySetup party)
    {
        if (go != "host" && Deepmaw.Net.JoinCode.Looks(go) && Deepmaw.Net.JoinCode.Read(go, Deepmaw.Game.Net.PeerTransport.DefaultPort, out string at, out int port, out _)) go = port == Deepmaw.Game.Net.PeerTransport.DefaultPort ? at : $"{at}:{port}"; /* a code on the command line */
        Stop(); net = new() { Go = go, Hero = Array.IndexOf(Names, hero), Party = party?.Fit(), OwnPages = false, Seats = party?.Players ?? 2, Seed = GD.Randi(), MyName = Main.Arg("name") ?? UiSettings.Called, Home = UiSettings.HomeNumber(), ProcessMode = ProcessModeEnum.Always }; AddChild(net); MoveChild(net, 0);
    }
    /// <summary>True while there is a match to show. Until the own monster is there the title screen stays.</summary>
    bool Online()
    {
        if (net.Over) { ui.Visible = true; string why = net.Line; bool was = joined; Stop(); if (was) { Alive(); ui.ShowTitle(); ui.Title.OpenTogether(); } ui.Party.Visible = false; ui.Title.TogetherSays(why.Length > 0 ? why : "The match could not be opened."); PartyScreen.Read("title page, Together: " + ui.Title.TogetherLine); return false; }
        if (net.Queued && !joined) { knocked = 0; knockSaid = -1; const string s = "Your friend is in the middle of a match. You come in as soon as it is over, you need not do anything. Escape: back."; ui.Title.TogetherSays(s); PartyScreen.Read("title page, Together: " + s); } else if (net.Knocking && !joined) { knocked += GetProcessDeltaTime(); int sec = (int)knocked; if (sec != knockSaid) { knockSaid = sec; ui.Title.TogetherSays(ui.Title.Listed(net.Go) && sec >= 2 ? "Found it. Your friend's computer is still loading the match\u2026" : sec < 6 ? "Connecting\u2026" : $"No answer yet, still trying\u2026 {Math.Max(0, Deepmaw.Game.Net.OnlineGame.FirstTries - sec)}\nIs the match open on your friend's computer? Escape: back."); } } else { knocked = 0; knockSaid = -1; }
        if (net.Tale != null) { net.ToTitle ??= () => { Stop(); ui.Visible = true; ui.ShowTitle(); Alive(); }; if (!joined) { Still(); joined = true; back.Visible = false; ui.Live = true; Input.MouseMode = Input.MouseModeEnum.Visible; ui.ShowPlay(); } bool lobby = net.Rules is { Stage: Deepmaw.Net.PartyPhase.Lobby }; ui.Visible = lobby; if (lobby) Party(); return false; }   // the chapter has an interface of its own
        if (net.Walk is { Controls: not null } on) { net.Idle = ui.Pause.Visible; since += GetProcessDeltaTime(); if (foot != on || !joined) { Still(); joined = true; since = 0; ui.Live = true; ui.LiveLine = net.Hosting ? Reach() : ""; Afoot(on); } Party(); return ui.Playing; }
        if (foot != null) { foot = null; ui.Hud.S.Foot = null; ui.Hud.S.Person = null; joined = false; } /* the host has changed from people on foot to monsters */ var p = net.Player; if (p == null || net.Eye == null) return false; net.Idle = ui.Pause.Visible; since += GetProcessDeltaTime(); if (leaveAt > 0 && since > leaveAt) { leaveAt = 0; ui.SetPaused(false); ui.ShowTitle(); Stop(); Alive(); return false; }
        if (joined && cam != net.Eye) joined = false;   // another match with the same people: a new world, camera and controls
        if (!joined)
        {
            Still(); joined = true; since = 0; cam = net.Eye; controls = net.Hands; back.Visible = false; notice = 0; heard = 0; lead.Reset(); say = saySub = daring = ""; ui.Live = true; ui.LiveLine = net.Hosting ? Reach() : ""; var s = ui.Hud.S; s.Foot = null; s.Mult = 1; for (int i = 0; i < levels.Length; i++) levels[i] = p.Powers.Level((Power)i); yaw0 = cam.Yaw; x0 = p.X; z0 = p.Z; map = Chart(net.World.Island); UiSettings.Bind(); UiSettings.LetGo(); felt = 1; view.Reset(); { var q = ui.Hud.S; q.MapX = q.MapY = 0.5f; q.MapZoom = 1; q.HomeGone = false; q.Lands.Clear(); } Apply("start"); ui.ShowPlay();
        }
        Party(); return ui.Playing;
    }
    double overFor, lookIn; readonly Core.Play.Lead lead = new();
    /// <summary>Lobby, countdown, out and result of an online match, from the online lane's rules (core/Net/PartyNet.cs).</summary>
    void Party()
    {
        var P = ui.Party; bool open = ui.Pause.Visible || ui.Friends.Visible; if (net.Rules is not { } q || q.Party is not { } set) { P.Visible = false; ui.Hud.Visible = !open; return; }
        overFor = q.Stage == Deepmaw.Net.PartyPhase.Over ? overFor + GetProcessDeltaTime() : 0; bool lobby = q.Stage == Deepmaw.Net.PartyPhase.Lobby, end = q.Stage == Deepmaw.Net.PartyPhase.Over && overFor > 1.6; bool page = (lobby || end) && !open && !ui.Busy && !(lobby && q.Seated == 0 /* the host has not said yet who is there */); /* nothing can be pressed behind the Loading sheet */ if (P.Visible != page && !open) Input.MouseMode = page ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured; P.Visible = page; ui.Hud.Visible = !page && !open;
        Action leave = () => { ui.ShowTitle(); Stop(); Alive(); }; string Who(int actor) => actor == net.Me ? "You" : net.Who(actor); bool kinds = q.Foot == null && q.Story == null; PartyScreen.Choice? Mode() => net.Hosting && q.Story == null && !q.AnyLoading ? new("Another mode", true, () => { choosing = true; going = -1; goingFor = net.Round; }, PartyScreen.Plain) : null; PartyScreen.Choice[] With(PartyScreen.Choice a, string way, PartyScreen.Choice? more = null, PartyScreen.Choice? and = null)
        {
            var l = new System.Collections.Generic.List<PartyScreen.Choice> { a }; if (lobby && (kinds || net.Beastly)) for (int i = 0; i < 4; i++) { int k = i; bool beast = net.Beastly; l.Add(new($"Be {Words.Name((Species)k)}", true, () => { if (beast) net.Role(true, k); else net.Choose(k); }, PartyScreen.Face_ + Id((Species)k) + (k == net.Kind ? "*" : ""))); }
            else if (kinds) l.Add(new($"Change to {Words.Name((Species)((net.Kind + 1) % 4))}", true, () => net.Choose((net.Kind + 1) % 4), PartyScreen.Plain));
            if (lobby && q.Roles) { bool room = q.Foot.Hunters.Exists(static h => !h.Played); l.Add(net.Beastly ? new(q.Craft != null ? "Be a maker" : "Be one of the people", true, () => net.Role(false, 0), PartyScreen.Role_) : new(room ? "Play the monster" : "Every monster is taken", room, () => net.Role(true, net.Kind), PartyScreen.Role_)); }
            if (more is { } m) l.Add(m); if (and is { } n) l.Add(n); if (UiSettings.Chat && q.Seated > 1 && Deepmaw.Game.Net.VoiceLine.Now is { } talk) l.Add(new("Voices", true, () => ui.Friends.Open(talk), lobby ? PartyScreen.Talk_ : PartyScreen.Plain)); l.Add(new(way, true, leave, PartyScreen.Out_)); return l.ToArray();
        }
        string Host() => q.Roster[0].In ? net.Who(q.Roster[0].Actor) : "The host"; PartyScreen.Choice NotYet() => new("Not ready yet", true, () => net.Yes = false, PartyScreen.Plain);
        if (lobby && q.Seated == 0) { P.Visible = false; return; }
        if (lobby)
        {
            if (!net.Hosting && net.Me >= 0 && ready_ != (net, net.Round)) { ready_ = (net, net.Round); net.Yes = true; } /* who comes in wants to play: only who needs time has to say so */
            var rows = new System.Collections.Generic.List<PartyScreen.Row>(); for (int i = 0; i < set.Players; i++) { var t = q.Roster[i]; bool feet = q.Foot != null && (!q.Roles || t.Actor >= Deepmaw.Net.WorldSim.OnFoot || t.Actor < 0); rows.Add(t.In ? new(feet ? PartyScreen.OnFoot : Id(t.Actor >= 0 && t.Actor < net.World.Monsters.Count ? net.World.Monsters[t.Actor].Species : t.Species), t.Actor == net.Me ? "You" : net.Who(t.Actor), feet ? q.Craft != null ? "maker" : "on foot" : q.Roles ? "the monster" : Words.Name(t.Species), net.Trouble(i) is { Length: > 0 } bad ? bad : t.Waiting ? "offline" : i == 0 ? "host" : t.Yes ? "ready" : "not ready", t.Actor == net.Me, i == 0 || t.Yes) : new("", "Open slot", "", "", false, false)); }
            int ready = 0; for (int i = 1; i < set.Players; i++) if (q.Roster[i] is { In: true, Yes: true }) ready++; string line = PartyScreen.About(set) + (set.Rivals > 0 && !set.Hunted ? $" {set.Rivals} {(q.Foot != null ? "monster" : "computer rival")}{(set.Rivals > 1 ? "s" : "")}." : "") + (net.Hosting ? "" /* the way in stands with the code */ : net.Yes ? "" : "\nThe host starts the match.");
            (P.Code, P.Note) = net.Hosting && q.Seated < set.Players ? Way() : ("", ""); P.Copy = Copy; /* everybody is here: nobody has to find the way */
            /* another match with the same people: nobody has to say again that they want to play */ if (!net.Hosting || net.Round == 0 || q.Seated < 2) going = -1; else if (goingFor != net.Round) { goingFor = net.Round; going = 7.99f; } bool holds = q.AnyLoading || !page || Array.Exists(q.Roster, t => t is { In: true, Yes: false } && t.Actor != net.Me); /* it waits for whoever still loads or wants time */ if (going >= 0 && !holds && (going -= (float)GetProcessDeltaTime()) < 0) net.StartMatch();
            int makers = q.Craft?.Makers ?? (q.Hunted ? q.Afoot : 1); if (choosing && net.Hosting) { going = -1; Choose(P); } else P.Set($"L{q.Seated} {string.Join(",", Array.ConvertAll(q.Roster, static t => t.Actor))} {makers} {ready} {net.Yes} {net.Kind} {net.Door?.State} {copied} {(int)going}", PartyScreen.Name(set.Kind), true, line, rows, net.Hosting ? With(new(q.AnyLoading ? "A friend is still loading" : q.Seated < 2 && q.Story == null ? "Waiting for friends" : makers == 0 ? q.Craft != null ? "One of you has to be a maker" : "One of you has to be on foot" : q.Seated < 2 ? "Start alone, a friend can join later" : ready < q.Seated - 1 ? "Start without waiting" : going >= 0 ? $"Starts in {(int)going + 1}" : "Start", !q.AnyLoading && makers > 0 && (q.Seated > 1 || q.Story != null), () => net.StartMatch(), PartyScreen.Main), "Leave", q.Seated >= set.Players ? null : Elsewhere(), Mode()) : With(net.Yes ? new($"You are ready. {Host()} starts.", true, () => { }, PartyScreen.Rest) : new("I am ready", true, () => net.Yes = true, PartyScreen.Main), "Leave", net.Yes ? NotYet() : null));
        }
        else if (end)
        {
            var rows = new System.Collections.Generic.List<PartyScreen.Row>(); int mine = 0; string fate = "The match is over"; /* on foot you survive together: no places */ foreach (var t in q.Standings) { if (t.Actor == net.Me) { mine = t.Place; fate = q.Roles && t.Actor < Deepmaw.Net.WorldSim.OnFoot ? t.PeakR > 1 ? "You got them all" : q.End == Deepmaw.Net.PartyEnd.Driven ? "They drove you off" : "They got away" : t.PeakR > 0 ? "Rescued" : !t.Alive ? "You did not make it" : q.End == Deepmaw.Net.PartyEnd.Driven ? "You drove it off" : "Survived"; } if (q.Roles && t.Actor < Deepmaw.Net.WorldSim.OnFoot) { rows.Add(new(Id(t.Species), Who(t.Actor), "the monster" + (q.HasLeft(t.Actor) ? ", left" : ""), $"{t.Kills} swallowed", t.Actor == net.Me, t.Alive)); continue; } rows.Add(new(q.Foot != null ? PartyScreen.OnFoot : Id(t.Species), (q.Foot != null ? "" : $"{t.Place}.  ") + Who(t.Actor), (q.Foot != null ? "" : Words.Name(t.Species)) + (q.HasLeft(t.Actor) ? q.Foot != null ? "left" : ", left" : ""), q.Foot != null ? $"{(t.PeakR > 0 ? "rescued" : t.Alive ? "alive" : "swallowed")}   {Time(t.Devoured)}{(t.Kills > 0 ? $"   helped {t.Kills}" : "")}" : $"{UiSettings.Length(t.PeakR * Growth.ModelHeight)}   {t.Eaten:N0} eaten   {t.Kills} swallowed", t.Actor == net.Me, t.Alive)); }
            int yes = 0; foreach (var t in q.Roster) if (t is { In: true, Yes: true }) yes++; bool can = !net.HostGone && q.Seated > 1;
            P.Code = P.Note = ""; if (choosing && net.Hosting && !net.HostGone) Choose(P); else P.Set($"R{q.Seated} {yes} {net.Between} {net.Yes} {net.HostGone} {net.Kind}", q.Foot != null ? fate : mine == 1 ? "Victory" : mine > 0 ? $"Place {mine}" : "The match is over", q.Foot != null ? fate is "Survived" or "Rescued" or "You drove it off" or "You got them all" : mine == 1, PartyScreen.Why(q.End) + (net.HostGone ? " There is no other match without the host." : ""), rows, With(net.Between ? new("The next match is being built\u2026", true, () => { }, PartyScreen.Rest) : net.Yes && can ? new(Waits(), true, () => { }, PartyScreen.Rest) : new("Play again", can, () => net.Yes = true, PartyScreen.Main), "Main menu", net.Yes && can && !net.Between ? NotYet() : null, can ? Mode() : null));
            string Waits() { string who = ""; int n = 0; foreach (var t in q.Roster) if (t is { In: true, Yes: false }) { n++; who = net.Who(t.Actor); } return n == 1 ? $"Waiting for {who}" : $"Waiting for the others, {yes} of {q.Seated}"; }
        }
        bool tells = !net.Rejoining; if (net.Rejoining) { int sec = (int)MathF.Ceiling(net.TryingFor); say = "Connection lost"; saySub = $"Trying to reach the host again\u2026 {sec}"; notice = 0.3; PartyScreen.Read("in the middle: Connection lost / Trying to reach the host again"); }
        else if (net.WaitsFor is { Length: > 0 } silent && !end) { say = silent; saySub = "Waiting for a signal"; notice = 0.3; PartyScreen.Read("in the middle: " + silent); tells = false; }
        Comings(q, set.Players);
        if (Main.Arg("auto") != null) Hand(lobby, end, q);
        if (page || open) return; float back_ = net.Me < 0 ? 0 : q.BackIn(net.Me); if (q.Stage == Deepmaw.Net.PartyPhase.Countdown) { roles = false; Big(MathF.Ceiling(q.StartsIn).ToString("0"), q.Roles ? Role().small : "Get ready"); } else if (q.Stage == Deepmaw.Net.PartyPhase.Play && q.Roles && !roles) { roles = true; (say, saySub) = Role(); notice = 5; PartyScreen.Read($"in the middle: {say} / {saySub}"); } else if (q.Stage == Deepmaw.Net.PartyPhase.Play && back_ > 0) { var (a, b) = PartyScreen.Eaten("", q.EatenBy(net.Me) is >= 0 and int by ? net.Who(by) : "", true, back_); Big(a, b); } else if (q.Stage == Deepmaw.Net.PartyPhase.Play && back_ < 0) Big("You are out", q.Foot != null ? Why(q.Foot, net.Me - Deepmaw.Net.WorldSim.OnFoot) : net.Watched is { } o ? $"Watching {Who(o.Id)}. {UiSettings.Label("bite")}: next player" : "");
        /* who is what, before the first step: nobody has to guess it */ (string big, string small) Role() { string who = ""; int n = 0; foreach (var t in q.Roster) if (t.In && t.Actor is >= 0 and < Deepmaw.Net.WorldSim.OnFoot && t.Actor != net.Me) { who = net.Who(t.Actor); n++; } if (net.Me is >= 0 and < Deepmaw.Net.WorldSim.OnFoot) return q.Craft != null ? ("You are the monster", "Swallow the makers") : ("You are the monster", "Find your friends among the people"); string is_ = n == 0 ? "The computer plays the monster" : n == 1 ? $"{who} is the monster" : "Friends play the monsters"; return (is_, q.Craft != null ? "Make things together: catch it or drive it off" : "Hide among the people until the helicopter comes"); }
        void Big(string a, string b) { if (!tells) return; /* the line comes first */ say = a; saySub = b; notice = 0.3; if (a.Length > 2) PartyScreen.Read($"in the middle: {a} / {b}"); }
    }
    (Deepmaw.Game.Net.OnlineGame, int) ready_; bool choosing; float going = -1; int goingFor; /* the host: seconds until the next match begins by itself */
    /// <summary>The host's list of other modes: everybody stays and comes along.</summary>
    void Choose(PartyScreen P)
    {
        var l = new System.Collections.Generic.List<PartyScreen.Choice>(); foreach (var (k, h, name) in net.Others()) l.Add(new(name, true, () => choosing = !net.Switch(k, h), PartyScreen.Wide)); l.Add(new("Back", true, () => choosing = false, PartyScreen.Out_)); P.Code = P.Note = ""; P.Set("choose", "Another mode", true, "Everybody stays and comes along. The hour and the weather stay as they are.", new(), l.ToArray());
    }
    System.Collections.Generic.Queue<string> nexts; int nextDone; int shotAt; string told = "", madeTold = "";
    /// <summary>--auto with --meet: presses what stands on the page as soon as it can be pressed, and prints every page it sees. For tests with several programs.</summary>
    void Hand(bool lobby, bool end, Deepmaw.Net.WorldSim q)
    {
        if (lobby && net.Me >= 0 && !net.Beastly && Main.Arg("role") is string who && Enum.TryParse<Species>(who, true, out var kind)) net.Role(true, (int)kind); if (q.Craft is { } craft && q.Stage != Deepmaw.Net.PartyPhase.Lobby) { string made = string.Join(", ", craft.All.FindAll(static m => !m.Body.Piece).ConvertAll(m => $"{m.Body.Id} {m.Text ?? m.Word} by {m.By}")); if (made != madeTold) { madeTold = made; GD.Print($"READS things: {made}"); } }
        string now = $"{q.Stage} seated {q.Seated} round {net.Round} page {ui.Party.Visible} hud {ui.Hud.Visible}"; if (now != told) { told = now; GD.Print($"PARTY {(net.Hosting ? "host" : "guest")} {now}{(end ? " end " + q.End : "")}"); } if (Main.Arg("feed") != null && q.Stage == Deepmaw.Net.PartyPhase.Play) net.Feed(q); if (!(lobby || end) || !ui.Party.Visible || ++shotAt % 20 != 0) return;
        if (end && net.Hosting && nexts == null) nexts = new((Main.Arg("next") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)); if (end && net.Hosting && net.Round >= (int)Main.ArgF("matches", 1) + nextDone && nexts.Count > 0) { /* --next=Make,Feast: after the matches these modes, pressed as a player does */ string want = choosing ? nexts.Peek().Replace('_', ' ') : "Another mode"; if (P_(want) is { } go) { bool had = choosing; GD.Print($"PARTY presses '{want}'"); go.EmitSignal(BaseButton.SignalName.Pressed); if (had && !choosing) { nexts.Dequeue(); nextDone++; } } return; } Button P_(string t) { foreach (var n in ui.Party.FindChildren("*", "Button", true, false)) if (n is Button { Disabled: false } b && b.Text == t) return b; return null; }
        if (end && net.Round >= (int)Main.ArgF("matches", 1) + (net.Hosting ? nextDone : 9 * (Main.Arg("next") != null ? 1 : 0))) return; if (GetViewport().GuiGetFocusOwner() is Button { Disabled: false } b && ui.Party.IsAncestorOf(b) && PartyScreen.IsMain(b) && (net.Hosting && lobby ? q.Seated >= (int)Main.ArgF("wait", 2) : !net.Yes)) { GD.Print($"PARTY presses '{b.Text}'"); b.EmitSignal(BaseButton.SignalName.Pressed); }
    }
    string Reach() => $"Friends can join at {Address()}" + (net.Door is { State: Deepmaw.Game.Net.Door.Is.Open } d ? $", from elsewhere at {d.Outside}" : "");
    readonly int[] there = new int[4]; readonly double[] joining = new double[4]; Deepmaw.Net.WorldSim thereOf; int fed; string news = "", newsSub = ""; double newsFor;
    /// <summary>Who comes, goes or has lost the line while the match runs: a word in the middle of the screen.</summary>
    void Comings(Deepmaw.Net.WorldSim q, int players)
    {
        bool first = thereOf != q || q.Stage != Deepmaw.Net.PartyPhase.Play; if (q.Seated == 0) { thereOf = null; return; } /* back after a lost line: the host has not said yet who is there */ thereOf = q; for (int i = 0; i < players && i < 4; i++)
        {
            var t = q.Roster[i]; int now = t.In ? 2 : t.Waiting ? 1 : 0, was = there[i]; there[i] = now; if (first || now == was || t.Actor == net.Me) continue; string who = net.Who(t.Actor);
            if (now == 2 && was == 0 && joining[i] == 0) { joining[i] = 4; there[i] = 0; continue; } /* the name comes a moment later */ if (now == 2 && was == 0) { if (q.Names[i].Length == 0 && (joining[i] -= GetProcessDeltaTime()) > 0) { there[i] = 0; continue; } joining[i] = 0; }
            (news, newsSub) = now == 2 ? was == 1 ? ($"{who} is back", "") : ($"{who} has joined", "") : now == 1 ? ($"{who} has lost the connection", "The place is kept for a minute") : was == 1 ? ($"{who} did not come back", "") : ($"{who} has left", ""); newsFor = 3.5; PartyScreen.Read($"in the middle: {news} / {newsSub}");
        }
        /* who is swallowed, and who has hatched again */
        if (first) fed = q.Match?.Notices.Count ?? 0; else if (q.Match != null && q.Foot == null && q.Story == null) for (; fed < q.Match.Notices.Count; fed++)
            {
                var n = q.Match.Notices[fed]; int one = n.What == News.Swallowed ? n.Whom : n.What == News.Up ? n.Who : -1; if (one < 0 || !q.WasPlayer(one)) continue; bool me = one == net.Me; if (me && n.What == News.Swallowed) continue; /* it reads the seconds */
                (news, newsSub) = n.What == News.Up ? PartyScreen.Hatched(net.Who(one), me) : PartyScreen.Eaten(net.Who(one), n.Who == net.Me ? "you" : n.Who >= 0 ? net.Who(n.Who) : "", false, q.Hatches ? Deepmaw.Net.WorldSim.HatchAfter : -1); newsFor = 3.5; PartyScreen.Read($"in the middle: {news} / {newsSub}");
            }
        if (newsFor > 0 && q.Stage == Deepmaw.Net.PartyPhase.Play) { newsFor -= GetProcessDeltaTime(); if (notice <= 0.35) { say = news; saySub = newsSub; notice = 0.3; } }
    }
    /// <summary>Survival with friends: what happened to who is out, and whom the picture follows now.</summary>
    static string Why(Survival g, int no) { for (int i = g.Notices.Count - 1; i >= 0; i--) { var n = g.Notices[i]; if (n.What == News.Swallowed && n.Whom == no) return $"{(n.Who >= 0 && n.Who < g.World.Monsters.Count ? Words.Name(g.World.Monsters[n.Who].Species) : "A monster")} has swallowed you. You watch your friends"; if (n.What == News.Died && n.Who == no) return "Nobody could help you up in time. You watch your friends"; } return "You watch your friends"; }
    double knocked; int knockSaid = -1; bool copied;
    /// <summary>How friends get in, in the host's lobby: the code, and in plain words where it works. The outside address is only known after the button was pressed, and only from the own router.</summary>
    (string code, string note) Way()
    {
        int own = Deepmaw.Game.Net.PeerTransport.DefaultPort; var d = net.Door; var me = Ways(); string Code(string a) => Deepmaw.Net.JoinCode.Of(a, net.Port, own); string port = $"UDP port {net.Port}", done = copied ? "Copied. Paste it into a message. " : ""; const string list = "In this house the match shows up in your friend's list."; string byHand = "Or let a friend host.";
        if (d is { State: Deepmaw.Game.Net.Door.Is.Open } && Code(d.Outside) is { Length: > 0 } far) return (far, (done == "" ? "Your friend types this code, wherever that is. " : done) + list);
        string near = Code(me.Home), tail = Code(me.Tail); if (near == "" && tail == "") return ("", "This computer is in no network. Connect it, then open the match again."); if (me.Open) return (near, done + "This computer has no router before it: the code works from anywhere, if its firewall lets the game in.");
        string no = d?.State switch
        {
            Deepmaw.Game.Net.Door.Is.Asking => "Asking your router for the way in from outside\u2026",
            Deepmaw.Game.Net.Door.Is.Shared => "Your internet provider shares one address between homes, so no code of yours works outside. Let a friend host" + (tail == "" ? ", or install Tailscale (free) on both computers." : "."),
            Deepmaw.Game.Net.Door.Is.Refused => $"Your router said no. Allow UPnP in its settings. {byHand}",
            Deepmaw.Game.Net.Door.Is.Silent => $"No router answers. Switch on UPnP in its settings. {byHand}",
            Deepmaw.Game.Net.Door.Is.Taken => "Another computer in this house already has the way in from outside. Close the match there, or join it.",
            _ => ""
        };
        if (d?.State is Deepmaw.Game.Net.Door.Is.Refused or Deepmaw.Game.Net.Door.Is.Silent) no += $" If you forwarded {port} to {me.Home} yourself, no code can know that: send the internet address your router shows, with :{net.Port} behind it.";
        if (tail != "" && (near == "" || no != "" && d.State != Deepmaw.Game.Net.Door.Is.Asking)) return (tail, done + "This code works for friends in your Tailscale network only. " + list + (no == "" ? "" : " " + no)); /* the way that is left */
        return (near, done + "This code works in this house only. " + (no != "" ? "Friends elsewhere cannot get in with it. " + no : "For friends elsewhere press \"Invite over the internet\"." + (tail == "" ? "" : $" Friends in your Tailscale network type {tail}.")));
    }
    void Copy() { DisplayServer.ClipboardSet(Way().code); copied = true; }
    PartyScreen.Choice? Elsewhere()
    {
        var d = net.Door; if (d is { State: Deepmaw.Game.Net.Door.Is.Open } || d == null && Ways().Open) return null;
        return new("Invite over the internet", d is not { State: Deepmaw.Game.Net.Door.Is.Asking }, () => { copied = false; net.OpenDoor(); }, PartyScreen.Way_);
    }
    /// <summary>This computer's addresses, looked up every two seconds (the lobby writes them in every picture). Which one friends can use: core/Net/HomeNet.cs.</summary>
    static Deepmaw.Net.HomeNet.Ways ways; static ulong waysAt; static bool looked; static string Address() => Ways().Home; static Deepmaw.Net.HomeNet.Ways Ways()
    {
        if (looked && Godot.Time.GetTicksMsec() - waysAt <= 2000) return ways; looked = true; waysAt = Godot.Time.GetTicksMsec(); var l = new System.Collections.Generic.List<(string, string)>(); foreach (var c in IP.GetLocalInterfaces()) foreach (var a in c["addresses"].AsStringArray()) l.Add(($"{c["friendly"].AsString()} {c["name"].AsString()}", a)); if (Main.Arg("card") is { } more) l.Add((more.Split(':')[0], more.Split(':')[^1])); /* for a look at the page: --card=Tailscale:100.101.102.103 */ string route = "";
        try { /* nothing is sent: the system only says which card it would take */ using var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.Udp); s.Connect(new System.Net.IPEndPoint(new System.Net.IPAddress(new byte[] { 192, 0, 2, 1 }), 9)); route = (s.LocalEndPoint as System.Net.IPEndPoint)?.Address.ToString() ?? ""; } catch (Exception) { /* no way out */ }
        return ways = Deepmaw.Net.HomeNet.Pick(l, route);
    }

    // ------------------------------------------------------------------ Survival: a person on foot
    void OnFoot()
    {
        Stop(); if (setup == null) { var q = Main.Arg("mode") == "maker" ? Core.Modes.Setup.Making((uint)Main.ArgF("seed", 7), (int)Main.ArgF("monsters", 1), Enum.TryParse<Species>(Main.Arg("who"), true, out var first) ? first : Species.Deepmaw, (int)Main.ArgF("quarter", 0)) : Core.Modes.Setup.Survival((uint)Main.ArgF("seed", 7)); if (q.Makes && Main.Arg("young") != null) q.Young(); if (q.Makes && Main.Arg("peace") != null) { q.Young(); q.Peace = true; } q.StartR = Main.ArgF("r", q.StartR); q.Length = Main.ArgF("length", q.Length); setup = new MatchSetup { Seed = q.Seed, StartR = q.StartR, Rules = q, Hour = Main.ArgF("hour", 17.5f) }; }
        foot = new SurvivalGame { Setup = setup, ProcessMode = ProcessModeEnum.Pausable }; AddChild(foot); MoveChild(foot, 0); Afoot(foot);
    }
    /// <summary>The panels for somebody on foot, alone or with friends.</summary>
    void Afoot(SurvivalGame f)
    {
        ui.Hud.Still = false; foot = f; if (net == null) ui.Pause.Cheats = new(f.World, null, null, null, f.Game); back.Visible = false; notice = 0; heard = 0; say = saySub = ""; var s = ui.Hud.S; s.Foot = new(); s.Goals.Clear(); s.GoalsTitle = ""; s.Rivals.Clear(); s.Mult = 1; s.World = 0; map = Chart(foot.World.Island); yaw0 = foot.Yaw; walked = 0; UiSettings.Bind(); UiSettings.LetGo(); felt = 1; view.Reset(); { var q = ui.Hud.S; q.MapX = q.MapY = 0.5f; q.MapZoom = 1; q.HomeGone = false; q.Lands.Clear(); } Apply("start"); ui.ShowPlay();
    }
    float walked;
    /// <summary>The maker with friends, seen by whoever plays the monster: where they are, how many are left, how long it still has.</summary>
    /* a round for each of them as the monster */ string Hunting() => net?.Rules is { } q ? $"Hunted, round {net.Round % Math.Max(1, q.Seated) + 1} of {Math.Max(1, q.Seated)}" : "Hunted";
    bool roles; /* told */
    void Beastly(Monster m)
    {
        ui.Hud.S.Person = null; var g = foot.Game; var w = foot.World; var s = ui.Hud.S; var f = s.Foot; float wide = w.Island.R0 * 1.42f * 2; ui.Hud.Coach.Visible = false; s.Mode = foot.Maker != null ? "Maker" : Hunting().Replace("Hunted", "You hunt"); s.Clock = Time(g.Rescue >= 0 ? g.Rescue : MathF.Max(0, g.Setup.Length - g.Elapsed)); int left = 0; foreach (var q in g.People) if (q.Here) left++; s.Progress = g.Open ? left == 1 ? "one of them is left" : $"{left} of them are left" : $"you may bite in {Time(g.Setup.Truce - g.Elapsed)}"; s.Map = map; s.Yaw = Mathf.Pi / 2 - foot.Yaw;
        s.Dots.Clear(); s.Marks.Clear(); s.Rivals.Clear(); foreach (var h in g.Hunters) if (h.M.Alive) s.Dots.Add(new() { X = h.M.X / wide + 0.5f, Y = h.M.Z / wide + 0.5f, Me = h.M == m, Species = Id(h.M.Species) }); /* no dot and no name for the people: they would give everybody away */
        f.Beast = f.Few = true; f.Bites = g.Open; f.Left = left; f.Maker = f.Out = f.Spelling = false; f.Use = ""; f.Danger = 0; f.Stamina = 1; f.Winded = f.Crouch = f.Sprint = f.Dive = false; f.Under = 0; while (heard < g.Notices.Count && notice <= 0.8) { var q = g.Notices[heard++]; if (q.What == News.Swallowed && g.Elapsed - q.At < 5) { say = $"{(q.Who == m.Id ? "You have" : "The other one has")} swallowed {foot.Called(q.Whom)}"; saySub = ""; notice = 3; } } notice -= GetProcessDeltaTime(); s.Notice = notice > 0 ? say : ""; s.NoticeSub = notice > 0 ? saySub : "";
    }
    void Walk(double dt)
    {
        if (foot.Beast() is { } beast) { Beastly(beast); return; } var g = foot.Game; var p = foot.Seen; var w = foot.World; var s = ui.Hud.S; var f = s.Foot; float wide = w.Island.R0 * 1.42f * 2; if (net == null && g.Ending != Ending.None && Main.Arg("scene") == null) { ui.Hud.Visible = false; if (Main.Shooting || !foot.Closing(dt)) Ended(); return; }
        if (Main.Arg("film") != null && Main.Arg("hud") == null) ui.Hud.Visible = false; if (foot.Maker != null) ui.Hud.Coach.Visible = false; /* its hints are those of the other Survival */ s.Mode = foot.Maker != null ? "Maker" : "Survival"; s.Clock = Time(g.Rescue >= 0 ? g.Rescue : MathF.Max(0, g.Setup.Length - g.Elapsed)); s.Progress = g.Rescue >= 0 ? (g.Rescue > Survival.RescueTime - 14 ? "the helicopter is landing" : "until the helicopter leaves") : g.Open ? "until the helicopter comes" : $"the hunt begins in {Time(g.Setup.Truce - g.Elapsed)}"; s.Map = map; s.Yaw = Mathf.Pi / 2 - foot.Yaw;
        { /* where she stands in the picture: words keep away from her */ s.Person = null; var eye = GetViewport().GetCamera3D(); float hk = 1 / Mathf.Max(0.1f, ui.Hud.Scale.X); if (eye != null) { Vector3 low = new(p.X, p.Y, p.Z), high = low + Vector3.Up * 1.85f; if (!eye.IsPositionBehind(low) && !eye.IsPositionBehind(high)) { var a = eye.UnprojectPosition(high) * hk; var b = eye.UnprojectPosition(low) * hk; float tall = Mathf.Max(4, b.Y - a.Y); s.Person = new Rect2((a.X + b.X) / 2 - 0.2f * tall, a.Y, 0.4f * tall, tall); } } } s.Dots.Clear(); s.Dots.Add(new() { X = p.X / wide + 0.5f, Y = p.Z / wide + 0.5f, Me = true, Species = "deepmaw" }); s.Marks.Clear(); f.Danger = 0; int n = 0;
        f.Busy = null; if (g.Setup.Peace) { s.Clock = ""; s.Progress = foot.Maker is { Count: > 0 } mine ? $"{mine.Count} made" : "no monsters"; f.Busy = "Nobody hunts here"; } else if (g.Maker is { } mk) foreach (var h in g.Hunters) { if (!h.M.Alive) continue; float d = Mathf.Sqrt((h.M.X - p.X) * (h.M.X - p.X) + (h.M.Z - p.Z) * (h.M.Z - p.Z)); if (d < 60) f.Busy = mk.Busied(h) ?? f.Busy ?? (d < 35 && g.Open ? "It is close by" : null); }
        if (g.Hunted) { /* no dot, no arrow, no panel of the monster: one hears it, feels its steps and sees what falls. Only that one is seen */ f.Danger = foot.Spotted() > 0.05f ? 2 : 0; s.Mode = Hunting(); } else if (!g.Setup.Peace) foreach (var h in g.Hunters)
        {
            var m = h.M; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++]; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Species = Id(m.Species); r.Name = net != null && h.Played ? net.Who(m.Id) : Large(m.Species); r.HeightM = Growth.ModelHeight * m.R; r.Dead = !m.Alive; if (!m.Alive) { r.Word = "Swallowed"; continue; }
            bool me = net == null || h.Prey == p.No || h.State is not (Hunt.Chase or Hunt.Stare); /* with friends it may be after somebody else */ r.Alarm = !me ? 0 : h.State is Hunt.Chase or Hunt.Stare ? 2 : h.State == Hunt.Search ? 1 : 0; r.Word = $"{(me ? Words.Of(h.State, g.Open) : "Hunting " + foot.Called(h.Prey))}, {Core.Play.Telling.Distance(d, UiSettings.Imperial)}"; if (!g.Open) { r.Alarm = 0; r.Word = $"Not hunting yet, {Core.Play.Telling.Distance(d, UiSettings.Imperial)}"; } f.Danger = Math.Max(f.Danger, r.Alarm); s.Dots.Add(new() { X = m.X / wide + 0.5f, Y = m.Z / wide + 0.5f, Species = r.Species }); Mark(HudState.MarkKind.Rival, m.X, m.Y + 2.6f * m.R, m.Z, r.Species, r.Name + "  "); if (net == null) { var k = s.Marks[^1]; k.Near = Math.Max(1, d); k.Behind = Hidden(m, n - 1); s.Marks[^1] = k; }
        }
        foreach (var q in g.People) if (q != p && q.Here) { s.Dots.Add(new() { X = q.X / wide + 0.5f, Y = q.Z / wide + 0.5f, Species = "skritch" }); Mark(q.Down ? HudState.MarkKind.Prize : HudState.MarkKind.Rival, q.X, q.Y + 2.4f, q.Z, "skritch", q.Down ? $"{foot.Called(q.No)} is down  " : foot.Called(q.No) + "  "); }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n); if (g.Rescue >= 0) Mark(HudState.MarkKind.Prize, g.LandX, w.Island.HeightAt(g.LandX, g.LandZ) + 5, g.LandZ, "deepmaw", "Helicopter  ");
        int at = p.Under > 0 || p.Down ? -1 : g.InReach(p); f.Few = true; f.Early = !g.Open && !g.Setup.Peace; f.Beast = false; f.Out = !foot.Me.Here; f.Maker = foot.Maker != null; f.Spelling = foot.Spelling; if (f.Spelling) s.Marks.Clear(); /* who chooses a word reads no signs; the monster itself stays in view */ f.Use = at < 0 || foot.Maker != null /* the maker's screen writes it at the thing */ ? "" : Words.Of(g.Spots[at].Kind); foreach (var q in g.People) if (q != p && q.Here && q.Down && !p.Down && (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) < Survival.HelpReach * Survival.HelpReach) f.Use = q.Help > 0 ? $"Helping {foot.Called(q.No)} up, {q.Help * 100:0}%" : $"Hold: help {foot.Called(q.No)} up"; if (p.Down) { say = p.Help > 0 ? $"{p.Help * 100:0}%" : "You are down"; saySub = p.Help > 0 ? "Your friend is helping you up" : $"A friend can help you up. {MathF.Ceiling(p.Bleed):0} seconds"; notice = 0.2; } f.Stamina = p.Stamina; f.Winded = p.Winded > 0; f.Flares = p.Flares; f.Crouch = p.WantCrouch; f.Hides = foot.Shelters > 0; f.HideAt = f.Hides && !f.Spelling && p == foot.Me ? foot.HideSign(s.Person is { } body ? new Rect2(body.Position * ui.Hud.Scale.X, body.Size * ui.Hud.Scale.X) : default) / ui.Hud.Scale.X : null; f.Drives = foot.Maker?.Doings.Riding(p.No) != null; f.Sprint = p.WantSprint && p.Speed > 5; f.Dive = p.DiveWait > 0; f.Under = p.Under;
        while (heard < g.Notices.Count && notice <= 0.8) { var q = g.Notices[heard++]; var (big, small) = net != null ? Words.Together(q, w, p.No, foot.Called) : Words.Of(q.What, q.Who >= 0 && q.Who < w.Monsters.Count ? w.Monsters[q.Who] : null); if (big.Length > 0 && g.Elapsed - q.At < 5) { say = big; saySub = small; notice = 3; } }
        if (say == Words.Seen && f.Danger < 2 || say.StartsWith("It lost") && f.Danger > 1 || foot.Maker != null && (say == Words.Seen || say.StartsWith("It lost"))) notice = 0;   /* it has lost the person already: both at once cannot be true */
        notice -= dt; s.Notice = notice > 0 ? say : ""; s.NoticeSub = notice > 0 ? saySub : ""; foot.Hushed = notice > 0; var c = ui.Hud.Coach.Did; c.Walked += (p.Moved - walked) / 2; walked = p.Moved; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, foot.Yaw)); yaw0 = foot.Yaw;
    }
    /// <summary>The end of a night with the maker. It is a game of its own, with its own stars and best time: nothing of it counts for the other Survival.</summary>
    void Made(Maker k)
    {
        if (Main.Arg("shot") == null) foot.ProcessMode = ProcessModeEnum.Disabled; var g = k.Game;  var (title, line) = Words.End(k); var r = new EndResult { Won = g.Ending == Ending.Won, Title = title, Line = line, Big = new[] { ("Things made", $"{k.Count}"), ("Times chased", $"{g.Chases}"), ("Time", Time(MathF.Min(g.Elapsed, g.Setup.Length))) } }; foot.Hush(); { var made = new System.Collections.Generic.List<(string, int)>(); foreach (var (w, c) in k.Used) made.Add((w, c)); made.Sort(static (a, b) => b.Item2.CompareTo(a.Item2)); for (int i = 0; i < made.Count && i < 10; i++) r.Ate.Add(made[i]); } r.Tip = Words.Next(k); if (Words.Catcher(g) is { } by) { r.Species = Id(by.Species);  } else if (k.Moods.Count == 1) r.Species = Id(k.Moods[0].Hunter.M.Species);  if (k.Rides > 0) r.More.Add(("Rides", $"{k.Rides}")); if (k.Thrown1 > 0) r.More.Add(("Things thrown", $"{k.Thrown1}")); var news = net == null ? Progress.Keep.Finish(k) : new(); foreach (var t in Core.Modes.Stars.Of(k)) { if (t.Done) r.Stars++; r.Goals.Add((Words.Of(t.Goal) + (news.Exists(n => n.Gain == Core.Progress.Gain.Medal && n.Goal == t.Goal) ? "  \u00b7  new" : ""), t.Done)); } r.News = Words.Of(news); if (Progress.Keep.Now.Maker.Fastest is > 0 and var best && Math.Abs(best - g.Elapsed) > 0.5) r.More.Add(("Your best time", Time((float)Progress.Keep.Now.Maker.Fastest))); if (Core.Modes.Stars.Ways(k) is > 0 and var ways) r.More.Add(("Different things done to it", $"{ways}")); if (foot.World.Cheated) { r.Stars = 0; r.Goals.Clear(); r.News = "Cheats were used: this match does not count."; } ui.ShowEnd(r);
    }
    void Ended()
    {
        if (foot.Maker is { } maker) { Made(maker); return; } var g = foot.Game; if (Main.Arg("shot") == null) foot.ProcessMode = ProcessModeEnum.Disabled; var (title, line) = Words.End(g); float t = MathF.Min(g.Elapsed, g.Setup.Length); bool won = g.Ending == Ending.Won; var r = new EndResult { Won = won, Title = title, Line = line, Big = new[] { (g.Rescue >= 0 ? "Survived, all of it" : $"Survived, of {Time(g.Setup.Length)}", Time(t)), ("Times chased", $"{g.Chases}"), g.Ending == Ending.Lost ? ("Chases shaken off", $"{g.Shaken}") : ("Closest they came", UiSettings.Length(MathF.Max(0, g.Nearest))) } };
        var news = Progress.Keep.Finish(g); foreach (var q in Core.Modes.Stars.Of(g)) { if (q.Done) r.Stars++; r.Goals.Add((Words.Of(q.Goal) + (news.Exists(n => n.Gain == Core.Progress.Gain.Medal && n.Goal == q.Goal) ? "  \u00b7  new" : ""), q.Done)); } r.News = Words.Of(news); if (foot.World.Cheated) { r.Stars = 0; r.Goals.Clear(); r.News = "Cheats were used: this match does not count."; } Core.Monster big = null; foreach (var h in g.Hunters) if (big == null || h.M.PeakR > big.PeakR) big = h.M;
        r.More.Add(("Distance on foot", UiSettings.Length(foot.Walked))); if (g.Ending != Ending.Lost) r.More.Add(("Chases shaken off", $"{g.Shaken}")); r.Tip = Words.Next(g); if (Words.Catcher(g) is { } by) { r.Species = Id(by.Species);  } r.More.Add(("Biggest monster", $"{Words.Name(big.Species)}, {UiSettings.Length(big.PeakR * Growth.ModelHeight)}")); r.More.Add(("Flares, alarms, manholes used", $"{g.Alarms + g.FlaresThrown + g.Lids}")); ui.ShowEnd(r);
    }
    /// <summary>Fights of three and four (fight lane, core/Combat/Turns.cs): who is busy with somebody else and how much it has left, a reason to join; and how many are on you, a reason to leave.</summary>
    static void Company(HudState.Rival r, Monster m, Monster p, Core.Combat.Brawl b)
    {
        if (b == null || b[m.Id] is not { } a || a.Foe < 0) return; int on = b.Against(p.Id);
        if (a.Foe == p.Id) { if (on > 1) { r.Word = b.Waits(m.Id) ? "Waits for its turn" : $"{on} against you"; r.Alarm = 1; } return; }
        if (r.Ratio >= HudState.Swallow || b[a.Foe] is not { } v || !v.M.Alive || (v.M.X - m.X) * (v.M.X - m.X) + (v.M.Z - m.Z) * (v.M.Z - m.Z) > 64 * m.R * m.R) return;
        r.Word = $"Fights {Id(v.M.Species).ToUpper()}, {Mathf.CeilToInt(20 * a.Health) * 5}%";
    }
    static readonly string[] PartNames = { "head", "left arm", "right arm", "left leg", "right leg", "tail" };
    /// <summary>The own body in a fight: held, shoving, and what has been torn off.</summary>
    static void Hands(HudState s, Core.Combat.Fighter f)
    {
        s.Held = f is { Holder: >= 0 }; s.Shove = f is { Lock: >= 0 } && !s.Held; s.Share = s.Held ? f.Pulls / MathF.Max(0.1f, f.PullsNeeded) : s.Shove ? 0.5f + Math.Clamp(f.LockPush * 0.8f, -0.5f, 0.5f) : 0; int gone = 0; if (f != null) for (int i = 0; i < 6; i++) if (f.Parts.Lost((Core.Combat.Part)i) > 0.15f) gone |= 1 << i; if (gone == lost) return;
        lost = gone; s.Lost = ""; for (int i = 0; i < 6; i++) if ((gone >> i & 1) != 0) s.Lost += (s.Lost.Length > 0 ? ", " : "Growing back: ") + PartNames[i];
    }
    /* --signs: what stands on them, twice a second of the match */ float signsAt; void Signs(HudState s, World w, Monster p) { if (Main.Arg("signs") == null || w.Time < signsAt) return; signsAt = w.Time + 0.5f; GD.Print(System.FormattableString.Invariant($"SIGNS {w.Time:F1} s R {p.R:G4}: ") + string.Join(" | ", s.Marks.ConvertAll(q => q.Text))); }
    readonly MapView view = new(); static int lost; float felt = 1; bool gripped;
    /// <summary>The gamepad trembles when the own body is hurt or caught.</summary>
    void Shake(float health, bool held) { float hit = felt - health; felt = health; if (UiSettings.Vibration && UiSettings.PadInUse && (hit > 0.02f || held && !gripped)) Input.StartJoyVibration(UiSettings.Pad, 0.3f, Mathf.Clamp(0.35f + 2 * hit, 0, 1), 0.25f); gripped = held; }
    /* seconds, up to a third of one: a monster that is seen between two houses does not make its sign blink */ readonly float[] veiled = new float[8];
    /// <summary>Alone on foot: does a house stand between the eye and this monster, head and body?</summary>
    bool Hidden(Core.Monster m, int no)
    {
        var e = foot.Eye.GlobalPosition; var c = foot.Game.Cover; bool shut = c.Blocks(e.X, e.Y, e.Z, m.X, m.Y + 1.9f * m.R, m.Z) && c.Blocks(e.X, e.Y, e.Z, m.X, m.Y + m.R, m.Z); ref float v = ref veiled[no & 7]; v = Mathf.Clamp(v + (shut ? 1 : -1) * (float)GetProcessDeltaTime(), 0, 0.35f); return v > 0.17f;
    }
    void Mark(HudState.MarkKind kind, float x, float y, float z, string who, string text, bool far = true, float body = 0, float up = 0 /* the goal itself, not the place of the sign over it */)
    {
        var cam = foot != null ? foot.Eye : this.cam; var at = new Vector3(x, y, z); var size = GetViewport().GetVisibleRect().Size; bool behind = cam.IsPositionBehind(at); var q = behind ? Vector2.Zero : cam.UnprojectPosition(at) / size; bool off = behind || q.X < 0 || q.X > 1 || q.Y < 0 || q.Y > 1; var l = cam.GlobalTransform.AffineInverse() * at;
        float dx = x - (foot?.Seen.X ?? net?.Player?.X ?? game.Player.X), dz = z - (foot?.Seen.Z ?? net?.Player?.Z ?? game.Player.Z); ui.Hud.S.Marks.Add(new() { Kind = kind, X = q.X, Y = q.Y, Off = off, Angle = behind ? Mathf.Atan2(MathF.Max(0.2f, MathF.Abs(l.Y)), l.X) : Mathf.Atan2(-l.Y, l.X), Species = who, Text = far ? (text + Core.Play.Telling.Distance(Core.Play.Telling.Away(foot?.World ?? net?.World ?? game.World, x - dx, z - dz, foot != null ? 0 : net?.Player?.R ?? game.Player.R, x, z, up, body), UiSettings.Imperial)).TrimEnd() : text });
    }
    static string PowerName(Power p) => p switch { Power.Atomic => "Atomic Breath", Power.Dash => "Dash", Power.Stomp => "Stomp", Power.Sweep => "Tail Sweep", _ => "Heat Ray" };

    void Finish()
    {
        var w = game.World; var M = w.Match; var p = game.Player; if (Main.Arg("shot") == null) game.ProcessMode = ProcessModeEnum.Disabled; var (title, line) = Words.End(M); var r = new EndResult { Won = M.Ending != Ending.Lost, Title = title, Line = line, HeightM = Growth.ModelHeight * p.PeakR, Eaten = p.Eaten, Time = Time(M.Elapsed) }; r.Hero(p, "You: " + FormOf(p)); r.Tip = Words.Next(M);
        var news = Progress.Keep.Finish(M); foreach (var t in Core.Modes.Stars.Of(M)) { if (t.Done) r.Stars++; r.Goals.Add((Words.Of(t.Goal) + (news.Exists(n => n.Gain == Core.Progress.Gain.Medal && n.Goal == t.Goal) ? "  \u00b7  new" : ""), t.Done)); } r.News = Words.Of(news); if (M.Minds.Count > 0) { r.More.Add(("Rivals swallowed", $"{M.Kills[p.Id]} of {M.Minds.Count}")); r.More.Add(("Knocked down", $"{M.Falls[p.Id]}")); } if (w.Cheated) { r.Stars = 0; r.Goals.Clear(); r.News = "Cheats were used: this match does not count."; } if (M.Happenings is { Offered: > 0 } h) r.More.Add(("Events won", $"{h.Won}")); if (p.Frenzy is { Score: > 0 } z) { r.Score = $"{z.Score:N0}"; r.Best = news.Exists(q => q.Gain == Core.Progress.Gain.BestScore); if (z.BestMult > 1) r.More.Add(("Best frenzy", $"\u00d7{z.BestMult}")); } ui.ShowEnd(r);
    }
    /// <summary>One picture with the word on it, before the world is built and nothing moves for a moment.</summary>
    async System.Threading.Tasks.Task Sign()
    {
        var l = new CanvasLayer { Layer = 30 }; AddChild(l); var t = l.Add(UiStyle.Text("Loading", 30, 900, Colors.White)); t.AddThemeConstantOverride("outline_size", 10); t.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.7f)); t.HorizontalAlignment = HorizontalAlignment.Right; t.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight); t.GrowHorizontal = Control.GrowDirection.Begin; t.GrowVertical = Control.GrowDirection.Begin; t.OffsetRight = -48; t.OffsetBottom = -36;
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); l.QueueFree();
    }
    ColorRect cover; bool covered; ProgressBar ready;
    /// <summary>While everything is drawn once before a match, nobody sees it: a dark sheet, no HUD, no menu.</summary>
    Label slow, count, wayIn; double coverFor;
    /// <summary>A chapter is still getting ready: without the sheet the screen was only black.</summary>
    bool Telling() { if (!chapter || Main.Shooting) return false; foreach (var n in GetChildren()) if (n is Deepmaw.Story.StoryGame { Warming: true } g && !g.IsQueuedForDeletion()) return true; return false; }
    void Cover(bool on)
    {
        if (on && net != null)
        {
            coverFor += GetProcessDeltaTime(); if (coverFor > 20 && slow != null && !slow.Visible) slow.Visible = true; if (coverFor > 20 && Input.IsActionJustPressed("ui_cancel")) { coverFor = 0; Stop(); ui.Visible = true; ui.ShowTitle(); Alive(); return; }
        }
        if (on && covered && count != null) { bool some = Unveil.All > 0; count.Visible = some; count.Text = $"{Unveil.Done} of {Unveil.All}" + (Unveil.Seconds > 8 ? "\nThe first time takes longer: the graphics card prepares everything once." : "") + (Unveil.Seconds > 150 ? "\nNothing moves any more? Close the game and start it again, it then takes the lowest graphics." : ""); }
        if (on && covered && wayIn != null) { /* the first loading can take minutes: the friend can have the code now and load at the same time */ bool room = net is { Hosting: true } && net.Rules is not { Stage: not Deepmaw.Net.PartyPhase.Lobby } && (net.Rules?.Seated ?? 1) < net.Seats; wayIn.Visible = room; if (room) { var (code, _) = Way(); wayIn.Text = code == "" ? "" : $"Your friend can come in now\n{code}\n{(net.Door is { State: Deepmaw.Game.Net.Door.Is.Open } ? "Works from anywhere." : "Works in this house. Your friend also finds the match in the list.")}"; if (wayIn.Text != "") PartyScreen.Read("while it loads: " + wayIn.Text.Replace("\n", " / ")); } }
        if (on && ready != null) ready.Value = Unveil.All > 0 ? 0.5f * Unveil.Done / Unveil.All + 0.5f * Readying.Share : Readying.Share; if (on == covered) return; covered = on; coverFor = 0; if (slow != null) slow.Visible = false; if (cover == null) { var l = new CanvasLayer { Layer = 25 }; AddChild(l); cover = l.Add(new ColorRect { Color = new Color(0.008f, 0.03f, 0.04f), MouseFilter = Control.MouseFilterEnum.Stop }); cover.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var t = cover.Add(UiStyle.Text("Loading", 30, 900, Colors.White)); t.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); t.GrowHorizontal = Control.GrowDirection.Both; t.GrowVertical = Control.GrowDirection.Both; count = cover.Add(UiStyle.Text("", 17, 600, UiStyle.Bone)); count.HorizontalAlignment = HorizontalAlignment.Center; count.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); count.GrowHorizontal = Control.GrowDirection.Both; count.OffsetTop = 46; count.OffsetBottom = 92; wayIn = cover.Add(UiStyle.Text("", 22, 700, UiStyle.Lure)); wayIn.HorizontalAlignment = HorizontalAlignment.Center; wayIn.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); wayIn.GrowHorizontal = wayIn.GrowVertical = Control.GrowDirection.Both; wayIn.OffsetTop = -190; wayIn.OffsetBottom = -90; wayIn.Visible = false; slow = cover.Add(UiStyle.Text("Your computer is still preparing the graphics. The first time can take a minute or two.\nEscape: back to the title.", 17, 600, UiStyle.Bone)); slow.HorizontalAlignment = HorizontalAlignment.Center; slow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); slow.GrowHorizontal = Control.GrowDirection.Both; slow.OffsetTop = 96; slow.OffsetBottom = 156; slow.Visible = false; }
        ready ??= Readying.Bar(cover, 28); if (on) Readying.Begin(); cover.GetParent<CanvasLayer>().Visible = on; ui.Busy = on;
    }
    bool loading; async void Load(MatchSetup m) { if (loading) return; loading = true; try { setup = m; await Sign(); TryBegin(); } finally { loading = false; } }
    /// <summary>A match that cannot be built must not leave the player with a dead button or an empty screen.</summary>
    void TryBegin()
    {
        try { Begin(); if (game is { Stands: false } && foot == null) throw new InvalidOperationException("the match was not built to its end"); } catch (Exception e) { Back("The match could not begin", e); }
    }
    void Back(string what, Exception e) { GD.PushError($"{what}: {e}"); GetTree().Paused = false; chapter = false; Stop(); ui.Visible = true; ui.ShowTitle(); Alive(); Safety.Trouble(this, what); }
    /// <summary>--choose=duel: the player's own way, from the title over the set-up screen and START into the match.</summary>
    async System.Threading.Tasks.Task Choose(string mode)
    {
        async System.Threading.Tasks.Task Real(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout); ui.Title.OpenSetup(Enum.Parse<ModeKind>(mode, true), mode); var t = System.Diagnostics.Stopwatch.StartNew(); while (!Ahead.Ready(Species.Deepmaw) && t.Elapsed.TotalSeconds < 60) await Real(0.1); GD.Print($"CHOOSE models there {Ahead.Ready(Species.Deepmaw)} after {t.ElapsedMilliseconds} ms on the set-up screen");
        t.Restart(); ((Button)ui.Title.FindChild("start", true, false)).EmitSignal(BaseButton.SignalName.Pressed); while (!ui.Playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); GD.Print($"CHOOSE START took {t.ElapsedMilliseconds} ms, playing {ui.Playing}"); while ((foot?.World ?? game?.World)?.Time < 1.5f) await Real(0.1);
    }
    /// <summary>--rounds=4: title, set-up page, START at once (before the models are there), three seconds of the match, back to the title, the next mode; then the end. For tools/port/rounds.sh.</summary>
    async void Rounds(int n)
    {
        async System.Threading.Tasks.Task Real(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout); var t = System.Diagnostics.Stopwatch.StartNew(); await Real(0.2);
        for (int i = 0; i < n; i++)
        {
            string mode = new[] { "free", "survival", "duel", "feast" }[i % 4]; ui.Title.OpenSetup(Enum.Parse<ModeKind>(mode, true), mode); await Real(0.2); double at = t.Elapsed.TotalSeconds; ((Button)ui.Title.FindChild("start", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
            while (!ui.Playing || game is { Loading: true } || foot is { Loading: true } || !((foot?.World ?? game?.World)?.Time > 3)) await Real(0.05); GD.Print($"ROUND {i + 1} {mode}: three seconds played {t.Elapsed.TotalSeconds - at:0.0} s after START"); if (game != null && i % 4 == 2) { UiSettings.Set("quality", () => UiSettings.Quality = "high", GetWindow()); await Real(0.2); while (game.Loading) await Real(0.05); GD.Print($"ROUND {i + 1}: level {Quality.Now.Id} in the middle of the match"); } ui.ShowTitle(); Stop(); Alive(); await Real(1); GC.Collect(); GC.WaitForPendingFinalizers(); await Real(1); GD.Print($"ROUND {i + 1} back on the title: {Log.Memory()}, {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes, {Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount)} without a parent, {Performance.GetMonitor(Performance.Monitor.ObjectResourceCount)} resources");
        }
        GD.Print($"ROUNDS PASS {n} in {t.Elapsed.TotalSeconds:0} s"); QuitGuard.Now(GetTree());
    }
    async void Shot(string file)
    {
        float after = Main.ArgF("after", 4); async System.Threading.Tasks.Task Wait(int k) { for (int i = 0; i < k; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } if (Main.Arg("meet") != null || Main.Arg("story") != null || living != null) await ToSignal(GetTree().CreateTimer(after), SceneTreeTimer.SignalName.Timeout); else for (int i = 0; i < 2000 && (game == null && foot == null ? i < 20 : (foot?.World ?? game.World).Time < after); i++) await Wait(1);
        if (Main.Arg("choose") is string mode) await Choose(mode); if (Main.Arg("cheat") is string all) foreach (var id in all.Split(',')) /* for pictures: the buttons of the page "Cheats" one after the other, a picture after each */ { GD.Print($"CHEAT {id}: {ui.Pause.Cheats?.Do(id)}"); ui.Pause.Cut?.Invoke(); await ToSignal(GetTree().CreateTimer(Main.ArgF("each", 3)), SceneTreeTimer.SignalName.Timeout); if (DisplayServer.GetName() == "headless") continue; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file.Replace(".png", $"_{id}.png")); GD.Print($"CHEAT {id}: R {game?.Player.R:G4} at {game?.Player.X:F0} {game?.Player.Y:F0} {game?.Player.Z:F0}"); } if (Main.Arg("paused") is { } page) { ui.SetPaused(true); if (page == "cheats") ui.Pause.OpenCheats(); await Wait(4); } if (Main.Arg("end") != null) { if (foot != null) Ended(); else if (game.World.Match != null) Finish(); await Wait(6); }
        var t = ui.Hud.S; if (Main.Arg("meet") != null) GD.Print($"MEET joined {joined}, title {ui.Title.Visible}, clock {t.Clock}, {t.Progress}, rivals {t.Rivals.Count} {(t.Rivals.Count > 0 ? t.Rivals[0].Name : "")}, paused {ui.Pause.Visible}, says '{ui.Title.TogetherLine}'"); if (DisplayServer.GetName() == "headless") { QuitGuard.Now(GetTree()); return; } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {game?.Player.R:F2} buses {AudioServer.BusCount}"); QuitGuard.Now(GetTree());
    }
}
