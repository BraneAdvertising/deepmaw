using System;
using System.Diagnostics;
using System.Globalization;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Starts a match, moves the rules on in even steps and lets the views draw the state between two steps.
/// For tests: -- --shot=file.png --after=3 --r=5 --at=x,z --yaw=a --pitch=b --bot --walk=yaw --size=1280x720 --hour=18 --quality=low</summary>
public partial class Main : Node3D
{
    /// <summary>Set before the node enters the tree; without it the command line decides.</summary>
    public MatchSetup Setup;
    public World World { get; private set; }
    public Monster Player { get; private set; }
    readonly Clock clock = new();
    Controls controls; ChaseCamera camera; Stage stage; bool warm; System.Threading.Thread rehearsal, translate; KaijuView hero; readonly System.Collections.Generic.List<(Monster m, KaijuView v)> others = new(); Label hud; SeaView sea; IslesView isles; UnderWater under; LipSpray spray; ReefView corals; Drift drift; SeaLifeView life; WreckView wrecks; GlowView glow; PrintsView prints;  Sounds.SoundView sound; public Sounds.SoundView Sound => sound;
    double shotAfter = -1, stepMs, frameAvg = 16; string shot; float walk = float.NaN; bool bot; double t;

    /// <summary>What the self-test sets instead of the command line.</summary>
    public static System.Collections.Generic.Dictionary<string, string> Force;
    /// <summary>True until the loading tour is over.</summary>
    public override void _Notification(int what) { if (what == NotificationPaused || what == NotificationPredelete || what == NotificationExitTree) Knock.Hush(); }
    public bool Loading => warm; public readonly KnockOut Knock = new();
    static System.Collections.Generic.Dictionary<string, string> words;   /* read once: asking the engine makes every word anew, and some views ask in every picture */ public static bool Shooting => Arg("shot") != null || Arg("strip") != null || Arg("reel") != null;
    public static string Arg(string name, string fallback = null)
    {
        if (Force != null && Force.TryGetValue(name, out var forced)) return forced;
        if (words == null) { var all = new System.Collections.Generic.Dictionary<string, string>(); foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--")) { int e = a.IndexOf('='); all.TryAdd(e < 0 ? a[2..] : a[2..e], e < 0 ? "1" : a[(e + 1)..]); } words = all; }
        return words.TryGetValue(name, out var v) ? v : fallback;
    }
    public static float ArgF(string name, float fallback) => float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    /// <summary>--mode=duel | feast | free: a match with its rules from the command line. --rivals=n for free.</summary>
    static Core.Modes.Setup Rules()
    {
        var s = Arg("mode") switch { "duel" => Core.Modes.Setup.Duel((uint)ArgF("seed", 7)), "feast" => Core.Modes.Setup.Feast((uint)ArgF("seed", 7)), "free" => Core.Modes.Setup.Free((uint)ArgF("seed", 7), (int)ArgF("rivals", 3)), _ => null }; if (s != null && ArgF("length", 0) is > 0 and var last) s.Length = last;
        if (s != null) { s.StartR = ArgF("r", s.StartR); if (System.Enum.TryParse<Species>(Arg("who"), true, out var hero)) s.Hero = hero; /* tests: --rival=1.2 its size against the hero, --foe=skritch, --apart=60, --truce=0 */ s.Apart = ArgF("apart", s.Apart); s.Truce = ArgF("truce", s.Truce); s.Growth = ArgF("growth", s.Growth); foreach (var v in s.Rivals) { v.Size = ArgF("rival", v.Size); if (System.Enum.TryParse<Species>(Arg("foe"), true, out var foe)) v.Species = foe; } if (ArgF("stage", 0) is > 0 and var later) s.BeginIn((int)later); s.Land = ArgF("land", s.Land); s.Density = ArgF("dense", s.Density); } return s;
    }

    public override void _Ready()
    {
        var began = Stopwatch.StartNew(); Lap.Load(null); SeaTiles.Begin(); SeaSpectrum.Begin(); shot = Arg("walkshots") == null ? Arg("shot") : null; shotAfter = shot == null ? -1 : ArgF("after", 2); if (shot == null && Arg("walkshots") == null && Arg("reel") == null && Arg("norehearsal") == null) { rehearsal = Rehearsal.Start(); if (Arg("notranslate") == null) translate = Beforehand.Start(); } bot = Arg("bot") != null; walk = ArgF("walk", float.NaN);
        if (Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }

        Setup ??= new MatchSetup { Weather = Enum.TryParse<Weather>(Arg("weather", "clear"), true, out var sky) ? sky : Weather.Clear, Seed = (uint)ArgF("seed", 7), Hour = ArgF("hour", 14), StartR = ArgF("r", 0.4f), Rules = Rules() }; if (Enum.TryParse<Species>(Arg("who"), true, out var kind)) Setup.Hero = kind; World = new World(Setup); Populate.Town(World); World.Isles = new Isles(World, Setup.Rules?.Far ?? true); Lap.Load("rules: town, crowd, isles");
        float th = ArgF("place", MathF.PI / 2), r = Setup.StartR, d = World.Island.CoastAt(th) - (6 + 3 * r);
        if (Setup.Rules != null) { World.Match = new Core.Modes.Match(World, Setup.Rules, new Core.Combat.Brawl(), World.Town); Player = World.Match.Hero; Player.Yaw = Player.PrevYaw = MathF.Atan2(-Player.X, -Player.Z); /* the first look goes to the town, not out to sea */ }
        else { World.Life.Hunting = true; Player = World.Add(new Monster(Setup.Hero, MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.Atan2(-MathF.Cos(th), -MathF.Sin(th))) { IsPlayer = true }); }

        Player.Frenzy = new Frenzy();
        if (Arg("at") == "deep")   /* for pictures: where the sea is deep all round */
        {
            float best = 0; for (int k = 0; k < 32; k++) for (float far = 1000; far < 45000; far += 500) { float x = MathF.Cos(k * MathF.Tau / 32) * far, z = MathF.Sin(k * MathF.Tau / 32) * far, least = -World.Island.HeightAt(x, z); for (int q = 0; q < 8; q++) least = MathF.Min(least, -World.Island.HeightAt(x + 990 * MathF.Cos(q * MathF.Tau / 8), z + 990 * MathF.Sin(q * MathF.Tau / 8))); if (least > best) { best = least; Player.X = Player.PrevX = x; Player.Z = Player.PrevZ = z; } }
            Player.Y = Player.PrevY = -1.25f * Player.R; GD.Print($"READY deep: {best:F0} m all round");
        }
        if (Arg("strip") == null /* there --at means sizes */ && Arg("at") is string where && where.Split(',') is { Length: 2 } xz) { Player.X = Player.PrevX = float.Parse(xz[0], CultureInfo.InvariantCulture); Player.Z = Player.PrevZ = float.Parse(xz[1], CultureInfo.InvariantCulture); Player.Y = Player.PrevY = MathF.Max(World.Island.HeightAt(Player.X, Player.Z), -1.25f * Player.R); }
        AddChild(stage = new Stage(World, Setup.Hour)); AddChild(new Quality()); Lap.Load("stage, rest");
        AddChild(sea = new SeaView(World.Island, World.Sea)); Lap.Load("sea"); AddChild(under = new UnderWater()); AddChild(spray = new LipSpray(World.Island, World.Sea)); if (Arg("noreef") == null) AddChild(corals = new ReefView(World)); Lap.Load("under water, spray, reef"); AddChild(drift = new Drift(World)); stage.Splash.Sea = sea; if (Arg("nolife") == null) AddChild(life = new SeaLifeView(World, stage.Splash)); Lap.Load("splashes, sea life"); AddChild(wrecks = new WreckView(World)); AddChild(glow = new GlowView(World.Island)); AddChild(prints = new PrintsView(World));
        AddChild(isles = new IslesView(World)); Lap.Load("isles"); isles.OfHome.AddRange(stage.OfHome); if (corals != null) isles.OfHome.Add(corals); if (life != null) isles.OfHome.Add(life); isles.OfHome.Add(wrecks); isles.HomeTaken += sea.NoCoast; isles.HomeTaken += stage.NoTown; stage.Far(isles); if (Setup.Rules is { StartStage: 5 }) isles.NoEarth(Player);
        AddChild(hero = new KaijuView(Player)); Lap.Load("hero"); foreach (var m in World.Monsters) if (m != Player) { var v = new KaijuView(m); AddChild(v); others.Add((m, v)); CoreView.Dress(v, m.Species); }
        if (World.Match != null) { AddChild(new CoreView(World)); pilot = new Core.Modes.Pilot(World.Match, ArgF("skill", 0.3f), Setup.Seed); }
        Lap.Load("other monsters");
        Look.Edge(hero); foreach (var (_, v) in others) Look.Edge(v);
        AddChild(camera = new ChaseCamera(Player));
        camera.Yaw = ArgF("yaw", camera.Yaw); camera.Pitch = ArgF("pitch", camera.Pitch); if (Arg("yaw") != null) Player.Yaw = Player.PrevYaw = camera.Yaw;
        AddChild(controls = new Controls(camera)); if (shot == null && Arg("nosound") == null && Arg("walkshots") == null && Arg("reel") == null) { Lap.Load("controls, camera, edges"); AddChild(sound = new Sounds.SoundView(World, Player) { Sky = stage.Look, Birds = stage.Pets, Swimmers = life, Giants = isles.Stir }); sound.Hear(stage.Fx); Lap.Load("sound"); }
        var layer = new CanvasLayer(); AddChild(layer);
        layer.AddChild(hud = new Label { Position = new Vector2(24, 18) }); hud.AddThemeFontSizeOverride("font_size", 20); hud.AddThemeConstantOverride("outline_size", 6); hud.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f));
        if (Arg("company") != null) AddChild(new FightStage(this));   // pictures of fights, tools/dev/fgame.sh
        if (Arg("battle") != null) { Battle.Lead(this); camera.Yaw = 0.2f; while (World.Time < Battle.Before) { Breathe(); World.Step(); stage.Apply(World.Events); stage.Effects(1, World.Dt); World.Events.Clear(); } }
        if (World.Match != null && !Shooting && !bot) Enter();
        if (Arg("reel") is string film) reel = new Reel(this, film); else if (shot == null && Arg("strip") == null /* its pictures were of the tour */ && Arg("walkshots") == null && Arg("company") == null) Warm(layer);
        Safety.Break("match"); Stands = true; playFor = ArgF("playfor", -1);   // a plain start, as a player has it, for so many seconds of the match
        if (Arg("walkshots") is string round) AddChild(new WalkShots(this, round)); if (Arg("strip") is string way) AddChild(strip = new Strip(this, way));
        GD.Print($"READY {began.ElapsedMilliseconds} ms, {World.Food.Count} things, card {RenderingServer.GetVideoAdapterName()}, {Log.Memory()}");
    }

    void Waters(float dt)
    {
        if (World.Match != null && Core.Modes.DayClock.Passes(Setup.Rules.Kind) && !warm) { float h = Core.Modes.DayClock.At(Setup.Hour, World.Time), more = Core.Modes.DayClock.Grown(h, Player.R); grownDay = grownDay < 0 ? more : Mathf.MoveToward(grownDay, more, 1.2f * (float)GetProcessDeltaTime()); /* no bite turns the sky at once */ stage.Look.Hour = Num.Lerp((h + grownDay) % 24, 13, Ball.Space); } /* above the air it is always day */ under.Light(stage.Look.SunDir, stage.Look.Day);
        var eye = camera.GlobalPosition; spray.Shed(World.Monsters, eye, dt); spray.Follow(eye, World.Time); prints.Follow(dt); { float level = World.Sea.Height(eye.X, eye.Z, World.Time); corals?.Follow(camera, Player.R, level); drift.Follow(eye, level, dt, Player.R); life?.Light(hero.Lure(), Player.R, stage.Look.Day); life?.Follow(camera, level, clock.Blend); wrecks.Follow(); glow.Follow(eye, level, World.Time, stage.Look.Day, Player.R); glow.Lure(1, eye.Y < level ? life?.Lure : null, life?.LureSize ?? 1, level, stage.Look.Day); glow.Lure(0, eye.Y < level ? hero.Lure() : null, Player.R, level, stage.Look.Day); } under.Follow(eye, World.Sea.Height(eye.X, eye.Z, World.Time), World.Island.HeightAt(eye.X, eye.Z), World.Sea.Gale, Player.R);
    }
    /// <summary>Everything is drawn once at every level behind a dark sheet; the match waits.</summary>
    /// <summary>Whatever goes wrong in here is written down, and the match begins.</summary>
    async void Warm(CanvasLayer over)
    {
        try { await GetReady(over); } catch (Exception e) { GD.PushError($"Loading was cut short, the match begins: {e}"); }
        if (warm && IsInstanceValid(this)) { warm = false; if (IsInstanceValid(sheet)) sheet.QueueFree(); if (isles?.Skies != null) isles.Skies.Warming = false; Safety.Clear(); }
    }
    ColorRect sheet; /// <summary>The match was built to its end (an error in _Ready is only written down by the engine).</summary>
    public bool Stands { get; private set; }
    async System.Threading.Tasks.Task GetReady(CanvasLayer over)
    {
        warm = true; Safety.Loading(); sheet = new ColorRect { Color = new Color(0.02f, 0.03f, 0.05f) }; over.AddChild(sheet); sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var t = Stopwatch.StartNew(); void Step(string what) { if (Arg("tour") != null) GD.Print($"LOAD {t.ElapsedMilliseconds} ms: {what}, {Look.Compiled()} programs"); } await Unveil.Show(this); Step("everything there"); await Patience.Until(this, () => corals is not { Placed: false }, 60, "the corals"); Step("corals placed"); await Patience.Until(this, () => rehearsal is not { IsAlive: true } && translate is not { IsAlive: true }, 15, "the rehearsal of the rules and the translation of the program"); Step("rules rehearsed"); Lap.Load("waiting for the reef and the rehearsal"); if (isles.Skies != null) { isles.Skies.Warming = true; isles.Skies.Follow(0, 0); } try { await stage.Warm(camera, Player, () => { sea.Follow(camera.GlobalPosition, World.Time); Waters(0); }); } catch (Exception e) { GD.PushError($"The tour before the match was cut short, the match begins: {e}"); } if (!IsInsideTree()) return; if (isles.Skies != null) isles.Skies.Warming = false; for (int k = 0; k < 4; k++) { hero.Draw(1, 1 / 60f); foreach (var (_, v) in others) v.Draw(1, 1 / 60f); camera.Follow(1, 1 / 60f); sea.Follow(camera.GlobalPosition, World.Time); stage.Draw(1, camera, Player, 1 / 60f); Waters(1 / 60f); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }   /* and the very view the match begins with: a card that has never drawn it took 11 s for it (the software one) */ Log.GiveBack(); /* what the last match and this loading left behind; nobody sees the 0.1 to 0.3 s here */ sheet.QueueFree(); warm = false; Safety.Clear(); Lap.Load("everything drawn once"); Lap.Load(null); if (Beforehand.Seconds > 0) GD.Print($"TRANSLATED {Beforehand.Methods} methods in {Beforehand.Seconds:F1} s"); GD.Print($"WARM {t.ElapsedMilliseconds} ms");
    }

    public override void _Process(double delta)
    {
        sound?.Covered(warm); if (warm) return; if (reel == null) { Play(delta); return; } if (hold-- > 0) return; hold = 1; reel.Take(); reel.Step(d => Play(d));
    }
    /* a film of moves (game/Scale/Reel.cs) */ Reel reel; int hold = 14; /* first every quality level is drawn once (Quality.Warm): that is no part of a film */ public float Start => Setup.StartR; public KaijuView Body => hero; public ChaseCamera Eye => camera; public void HuntOnce(ref Command k) { Player.In = k; Hunt(); k = Player.In; }
    readonly System.Collections.Generic.List<SimEvent> tread = new();
    /// <summary>Everybody comes ashore, the hero before the camera (picture only: core/Body/Entrance.cs).</summary>
    public void Enter()
    {
        void Tread(Monster m, Vector3 at) { tread.Clear(); tread.Add(new(EventKind.Step, at.X, at.Y, at.Z, m.R, m.Id, -1)); stage.Apply(tread); prints.Apply(tread); camera.Apply(tread); sound?.Apply(tread); }
        if (World.Isles?.Skies is { Out: true }) return; /* nobody comes ashore in space */
        camera.Yaw = Player.Yaw + 0.26f; /* it ends with the town beside the hero, not behind its back */ hero.Enter(World); hero.Trod = Tread; hero.Cried = m => sound?.Greets(m); foreach (var (m, v) in others) { v.Enter(World); v.Trod = Tread; v.Cried = q => sound?.Greets(q); }
    }
    double closing; bool closed;
    /// <summary>The match has ended: the game goes on for a moment, so that one sees how. False: that is over, or the player pressed a key.</summary>
    public bool Closing(double dt)
    {
        var M = World.Match; if (!closed)
        {
            closed = true; hero.Cried = m => sound?.Roar(m); Monster star = Player; if (!Player.Alive) for (int i = M.Notices.Count - 1; i >= 0; i--) if (M.Notices[i] is { What: Core.Modes.News.Swallowed } n && n.Whom == Player.Id) { star = World.Monsters[n.Who]; break; }
            bool ate = star != Player; if (!ate) foreach (var n in M.Notices) ate |= n.What == Core.Modes.News.Swallowed && n.Who == Player.Id && M.Elapsed - n.At < 2; sound?.Closes(star, M.Ending != Core.Modes.Ending.Lost, ate);
            if (star != Player) { camera.Yaw = star.Yaw; camera.Over(star); }
        }
        closing += dt; if (closing - dt < 0.9 && closing >= 0.9) { bool won = M.Ending != Core.Modes.Ending.Lost; if (camera.Who == Player) hero.Finale(won); else foreach (var (m, v) in others) if (m == camera.Who) { v.Cried = q => sound?.Roar(q); v.Finale(true); } }
        return closing < (M.Finale != null ? 0.1 : 3.6) /* after the hole all is black: nothing to look at any longer */ && !(closing > 0.8 && (Input.IsActionJustPressed("ui_accept") || Input.IsActionJustPressed("jump")));
    }
    void Play(double delta)
    {
        Lap.Start(); t += delta; frameAvg += (delta * 1000 - frameAvg) * 0.05; float real = (float)delta; if (Arg("company") != null) delta = real = 1 / 15f; if (shot == null && strip == null && reel == null) { if (closed) Knock.Reset(); else delta *= Knock.Step(World, Player, real, camera.Jolt); } camera.Fight.Close = Knock.Close; camera.Fight.Punch = Knock.Punch;   /* the end of a fight: time slows (fight lane) */ sound?.Slows(Knock.Scale, Knock.Times);
        Player.In = controls.Read(); if (!float.IsNaN(walk)) { Player.In.MoveX = MathF.Sin(walk); Player.In.MoveZ = MathF.Cos(walk); } if (Arg("keys") == "dive") Player.In.Down = true; /* for pictures under water */ if (bot) Hunt(); reel?.Keys(ref Player.In); if (closed) Player.In = default; Breathe();
        if (shot != null) while (World.Time < shotAfter - 0.2f) { Breathe(); if (World.Time > shotAfter - 4) { spray.Shed(World.Monsters, camera.GlobalPosition, World.Dt); spray.Follow(camera.GlobalPosition, World.Time); prints.Follow(World.Dt); if (Arg("beast") != null) { camera.Watch(World, World.Dt); camera.Follow(1, World.Dt); if (World.Tick % 2 == 0) life?.Follow(camera, 0); } } if (bot) { Hunt(); if (World.Time > shotAfter - 6) { camera.Watch(World, World.Dt); camera.Follow(1, World.Dt); } } World.Step(); sea.Ahead(World, Player); stage.Apply(World.Events); isles.Apply(World.Events); drift.Apply(World.Events, corals); life?.Apply(World.Events, drift); wrecks.Apply(World.Events, drift); prints.Apply(World.Events); stage.Effects(1, World.Dt); World.Events.Clear(); }   // a picture: play ahead without drawing
        int n = shot != null || strip != null || reel != null ? clock.Advance(1 / 15.0) : clock.Advance(delta); Lap.Mark("input and pilot"); long t0 = Stopwatch.GetTimestamp();
        for (int i = 0; i < n; i++) World.Step();
        if (n > 0) stepMs += (Stopwatch.GetElapsedTime(t0).TotalMilliseconds / n - stepMs) * 0.05;
        Lap.Mark("rules"); if (World.Isles?.Skies is { } sky) { if (sky.Out) Ball.Top = new Vector2(sky.TopX, sky.TopZ); stage.Look.High(isles.Skies.ToSun, Num.Smooth(2e5f, 1.5e6f, Player.R)); sea.Visible = !isles.Gone && !FarSea.Over; } stage.Apply(World.Events); Lap.Mark("stage events"); isles.Apply(World.Events); isles.Follow((float)delta); Lap.Mark("isles"); sound?.Apply(World.Events); Lap.Mark("sound events"); drift.Apply(World.Events, corals); life?.Apply(World.Events, drift); wrecks.Apply(World.Events, drift); prints.Apply(World.Events); Lap.Mark("sea events"); camera.Apply(World.Events); World.Events.Clear(); Lap.Mark("other events");
        foreach (var (m, v) in others) { v.Visible = m.Alive; if (m.Alive) { v.Draw(clock.Blend, (float)delta); } }
        if (bot && World.Match != null) camera.Watch(World, (float)delta); hero.Draw(clock.Blend, (float)delta); if (sound != null) { sound.Comes(hero.Coming); foreach (var (_, v) in others) sound.Comes(v.Coming); } if (isles.Skies?.End is { } end) { end.Follow(World.Match?.Finale, camera); if (World.Match?.Finale != null) hero.Visible = end.Body; } Lap.Mark("monsters"); camera.Ahead = closed ? Num.Damp(camera.Ahead, 1, 1.7f, (float)delta) : hero.Ahead; hero.Visible = Player.Alive && (World.Match?.Finale == null || isles.Skies?.End is not { Body: false }) /* in the star nothing of it is seen */; if (closed && camera.Who != Player) camera.Yaw += Num.AngDiff(camera.Yaw, camera.Who.Yaw) * (1 - MathF.Exp(-2.5f * (float)delta)); camera.Follow(clock.Blend, real); Lap.Mark("camera"); if (Arg("close") != null && Nearest() is { } near) { float c = ArgF("close", 12), q = near.Yaw + 0.7f; var o = new Vector3(near.X, near.Y + 1.5f, near.Z); camera.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.35f * c, MathF.Cos(q) * c), o); } sea.Body(Player, World.Monsters, (float)delta); sea.Follow(camera.GlobalPosition, World.Time); Lap.Mark("sea"); stage.Draw(clock.Blend, camera, Player, (float)delta); Lap.Mark("stage"); Waters((float)delta); Lap.Mark("under water, reef, drift");  Lap.Mark("effects");
        if (hud.IsVisibleInTree()) hud.Text = $"{Ui.UiSettings.Tall(Player.R)} tall    eaten {Player.Eaten}\n{1000 / frameAvg:F0} pictures a second    rules {stepMs:F2} ms    {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls"; Lap.Mark("text");
        if (shot != null && World.Time >= shotAfter) { TakeShot(); shot = null; }
        SwimLog.Frame(Player, World.Time); if (playFor > 0 && World.Time >= playFor) { playFor = 0; if (Arg("lastpic") is string pic) GetViewport().GetTexture().GetImage().SavePng(pic); SwimLog.Tell(); GD.Print($"PLAYED {World.Time:F1} s of the match, eaten {Player.Eaten}, R {Player.R:F2}"); QuitGuard.Now(GetTree()); }
    }
    /// <summary>Plays on without drawing until something is so (tests).</summary>
    public IslesView Isles => isles;
    public void Ahead(Func<bool> until)
    {
        for (int i = 0; i < 60 * 1200 && !until(); i++) { if (bot) Hunt(); long a = Stopwatch.GetTimestamp(); World.Step(); sea.Ahead(World, Player); stage.Apply(World.Events); isles.Apply(World.Events); isles.Follow(World.Dt, false); strip?.Work(Stopwatch.GetElapsedTime(a).TotalMilliseconds); World.Events.Clear(); }
    }
    Strip strip; float playFor;
    async void TakeShot()
    {
        string file = Arg("shot"); SetProcess(false); /* the picture settles as it does for who plays (FSR 2 gathers it from many) */ for (int i = (int)ArgF("settle", 0); i >= 0; i--) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); if (ArgF("meter", 0) is > 0 and var count) { /* --meter=40: what one of so many pictures of this standing view takes, median and mean; loading and compiling are over by then */ var l = new System.Collections.Generic.List<double>(); ulong was = Time.GetTicksUsec(); for (int i = 0; i < count; i++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); ulong now = Time.GetTicksUsec(); l.Add((now - was) / 1000.0); was = now; } double sum = 0; foreach (double q in l) sum += q; l.Sort(); GD.Print($"METER {l[l.Count / 2]:F0} ms, mean {sum / l.Count:F0}, best {l[0]:F0}"); }
        GetViewport().GetTexture().GetImage().SavePng(file);
        if (corals != null) GD.Print($"READY {corals}"); GD.Print($"SHOT {file} R {Player.R:F2} at {Player.X:F0},{Player.Y:F1},{Player.Z:F0} eaten {Player.Eaten} rules {stepMs:F3} ms picture {Quality.It?.GpuMs ?? 0:F0} ms on this card, windows {HouseView.Windows}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} army {Troops()} puffs {fx.Puffs.Count} in {fx.Puffs.Layers:F2} layers, sparks {fx.Sparks.Count}, pieces {fx.Chunks.Count}, effects {fx.CpuMs:F2} ms on one core, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB");
        await Look.Settled(this); QuitGuard.Now(GetTree());
    }
    int prey = -1; Core.Modes.Pilot pilot;
    Core.Combat.Vehicle Nearest()
    {
        if (Arg("look") != "army" || World.Match?.Army is not { } a) return null; Core.Combat.Vehicle v = null; float best = 1e9f;
        foreach (var u in a.Units) if (u.Live && (Arg("kind") == null ? !u.Flies : u.Kind.ToString() == Arg("kind"))) { float d = MathF.Abs(u.X - Player.X) + MathF.Abs(u.Z - Player.Z); if (d < best) { best = d; v = u; } } return v;
    }
    string Troops() { if (World.Match?.Army is not { } a) return "none"; var t = ""; foreach (var u in a.Units) if (u.Live) t += $"{u.Kind} {MathF.Sqrt((u.X - Player.X) * (u.X - Player.X) + (u.Z - Player.Z) * (u.Z - Player.Z)):F0} m, "; return $"[{t}fired {a.Fired} struck {a.Struck} lost {a.Lost}]"; }
    /// <summary>--breath=1..3: the hero breathes at that level without tiring, ahead swinging by --aim radians, raised by --rise (pictures of the ray; needs --mode).</summary>
    /// <summary>demo/fx_game.tscn: called before each step, after the keys were read.</summary>
    float grownDay = -1; public Action Drive; public Fx Effects => stage.Fx; Fx fx => stage.Fx; public void ByHand() => shot = null; /* for a camera that was put somewhere else: who is in the picture is decided anew */ public void Again() => stage.Draw(1, camera, Player, 0);
    void Breathe()
    {
        Drive?.Invoke(); if (Arg("beast") is string guest && World.Match?.Hunters is { } pack && World.Time > 1 && Array.TrueForAll(pack.All, h => !h.Live) && Enum.TryParse<Core.Combat.Beast>(guest, true, out var beast)) pack.Meet(beast, Player); if (Arg("beast") != null && World.Match?.Hunters is { } seen) foreach (var h in seen.All) if (h.Live) camera.Yaw = MathF.Atan2(h.X - Player.X, h.Z - Player.Z) + ArgF("side", 0.45f);   // --mode=free --beast=OldBull: it comes at once, for pictures
        if (SwimLog.On) SwimLog.Drive(Player, World, camera);
        if (Arg("keys") == "breach") { bool leap = World.Time > shotAfter - ArgF("lead", 2.5f); Player.In.Down = !leap; Player.In.Jump = leap && World.Time < shotAfter - ArgF("lead", 2.5f) + 3.3f; }   // for pictures: down, then up and out of the water --lead seconds before the end
        if (Nearest() is { } v) camera.Yaw = MathF.Atan2(v.X - Player.X, v.Z - Player.Z) + ArgF("side", 0.35f);   // --look=army [--kind=Tank]: the camera turns to the nearest vehicle; --close=12: it stands beside it
        int l = (int)ArgF("breath", 0); if (l == 0 || World.Match?.Brawl is not Core.Combat.Brawl b || b[Player.Id] is not { } f) return; Player.Powers.SetLevel(Power.Ray, l); f.Heat = 1; f.HeatLock = 0; Player.In = default; Player.In.Breath = true; Player.In.AimYaw = ArgF("yaw", Player.Yaw) + ArgF("aim", 0) * MathF.Sin(World.Time * 1.3f); Player.In.AimPitch = ArgF("rise", 0);
    }
    void Hunt()
    {
        if (pilot != null) { pilot.Step(World); return; }   // in a match the test player fights and runs as well
        var f = World.Food; var m = Player;
        if (prey < 0 || !f.Alive[prey] || World.Tick % 600 == 0)   // every ten seconds anew: a small thing inside its turning circle it would go round for ever
        {
            prey = -1; float best = 0;
            for (int i = 0; i < f.Count; i++) { if (!f.Alive[i] || f.Want(i) > m.MaxFood || f.Size[i] < 0.12f * m.R) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, q = MathF.Pow(f.Mass[i], 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); if (q > best) { best = q; prey = i; } }
        }
        if (prey >= 0) { m.In.MoveX = f.X[prey] - m.X; m.In.MoveZ = f.Z[prey] - m.Z; }
    }
}
