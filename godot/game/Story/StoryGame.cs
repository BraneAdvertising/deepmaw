using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Progress; using Deepmaw.Core.Story; using Deepmaw.Progress; using Deepmaw.Ui; using Godot;
namespace Deepmaw.Story;

/// <summary>
/// A chapter on the screen: moves core/Story/StoryRun.cs, draws the world round it, films its scenes and speaks its lines. Alone as demo/story.tscn: SPACE goes on, R tries again after a defeat, ENTER opens the next chapter.
/// --chapter=beach   --bot a test player plays   --level=Hard   --seen without the newsreel   --big=4 pictures with a hero of that size
/// Pictures: --shots=DIR --marks=newsreel:3,opening:2,play:20,lifeguard:1.5,closing:4   (scene:second of it; play:second of play), each saved as DIR/scene_second.png
/// </summary>
public partial class StoryGame : Node3D
{
    public Chapter Chapter; public Checkpoint From;
    /// <summary>Online, a chapter for two (game/Net/OnlineGame.cs): world and chapter are given and moved by the match, this node draws them, films and speaks. Mine: the own monster (the hero is the host's). Between: how far the picture is between two
    /// steps. Skip, Onward: only on the host. Home: back to the title.</summary>
    public World Shared; public StoryRun Linked; /* what the friend is called */ public Func<string> Called, /* somebody does not answer: what to say, or "" */ Silent; public Func<Monster> Mine; public Func<float> Between; public Action Skip, Home; public Action<Chapter, Checkpoint> Onward;
    /// <summary>The own monster, its body on the screen.</summary>
    Monster Me => Mine?.Invoke() ?? hero; KaijuView mate; Label3D tag; KaijuView Own => mate != null && Me != hero ? mate : body; float Pace => Linked != null ? 1 : Run.Slow;
    /// <summary>Online: what the keys say.</summary>
    /// <summary>What the player has set for looking about; GameLink does the same for the matches.</summary>
    void Hands(string _) { if (!IsInstanceValid(chase) || !IsInstanceValid(controls)) return; chase.Fov = ChaseCamera.Lens(UiSettings.Fov); controls.MouseSpeed = 0.0026f * UiSettings.LookSpeed; controls.StickSpeed = 2.6f * UiSettings.LookSpeed; controls.InvertY = UiSettings.InvertLook; }
    public override void _ExitTree() => UiSettings.Changed -= Hands;
    /// <summary>For checks: how the chapter's camera and hands stand.</summary>
    public (float Fov, float Mouse, bool Invert, float Clock) Felt => (chase.Fov, controls.MouseSpeed, controls.InvertY, world.Time + (Run.Scene?.T ?? 0));
    public Command Wish() => controls.Read(); public bool Warming => warming;
    public StoryRun Run { get; private set; } World world; Monster hero; readonly Clock clock = new(); VoiceBox voice; FilmView film; UiRoot ui; ChaseCamera chase; Camera3D lens; Controls controls; KaijuView body; ShoreView shore; SeaView sea; UnderWater under; ReelStage reel; Node3D deep; Godot.Environment dark; StoryPilot bot; Stage stage; HeroLight own; PoliceView police; CastView cast; WardView ward; AbyssView abyss; readonly Dictionary<Monster, KaijuView> others = new(); OmniLight3D core8; CordonView lines_; FortView works; KaijuView proto; Fx fx; /* the stage's, in chapters with an army */ GullView gulls; int falls; Sounds.SoundView sound; public Sounds.SoundView Sound => sound; float hour; bool deepNow; static Voice lines;
    string dir; readonly Queue<(string scene, float at)> marks = new(); int settle; readonly RandomNumberGenerator rnd = new();

    public override void _Ready()
    {
        var began = System.Diagnostics.Stopwatch.StartNew(); dir = Main.Arg("shots"); if (dir != null) { UiSettings.Path = "user://no_settings.cfg"; foreach (var m in Main.Arg("marks", "play:1").Split(',')) { var p = m.Split(':'); marks.Enqueue((p[0], float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture))); } }
        if (Main.Arg("size") is string z && z.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        lines ??= VoiceBox.Lines(); var save = dir != null || Main.Arg("bot") != null && Main.Arg("saveas") == null ? new Profile() : Keep.Now; if (Main.Arg("seen") != null) save.SeenIntro = true; if (Enum.TryParse<Level>(Main.Arg("level"), out var lv)) save.StoryLevel = lv;
        Chapter ??= StoryMap.Find(Main.Arg("chapter")) ?? StoryMap.Current(save); if (!Chapter.Ready) Chapter = StoryMap.Chapters.Last(c => c.Ready); if (dir == null) From ??= save.Check?.Chapter == Chapter.Id ? save.Check : null;
        if (Linked != null) { Chapter = Linked.Chapter; From = null; }
        hour = Chapter.Light switch { "sunset" => 17.6f, "night" => 21, _ => 14 }; if (Linked != null) { world = Shared; Run = Linked; } else { world = new World(new MatchSetup { Seed = (uint)Main.ArgF("seed", 7), Hour = hour, Weather = Chapter.Id == "deep" ? Weather.Storm : Weather.Clear }); Populate.Town(world, false, Chapter.Id == "mercy"); Run = new StoryRun(world, Chapter, save, lines, From, true, Keys); } hero = Run.Hero; if (dir != null && Main.ArgF("big", 0) is > 0 and var big) { hero.R = hero.PrevR = hero.PeakR = big; hero.Mass = Growth.MassOf(big); hero.Form = Growth.Form(big); }
        AddChild(new Quality()); AddChild(stage = new Stage(world, hour, Chapter.Id switch { "wanted" or "mercy" => "rain", "cordon" => "mist", "fort" => "rain", "deep" => "storm", _ => "clear" })); AddChild(sea = new SeaView(world.Island, world.Sea)); stage.Splash.Sea = sea; AddChild(under = new UnderWater()); if (world.Isles != null) { AddChild(isles = new IslesView(world)); isles.OfHome.AddRange(stage.OfHome); isles.HomeTaken += sea.NoCoast; isles.HomeTaken += stage.NoTown; stage.Far(isles); if (Run.Heavens is { Last: true }) isles.NoEarth(hero); } under.Light(stage.Look.SunDir, Chapter.Id == "deep" ? 1 : stage.Look.Day); if (Chapter.Light == "night") AddChild(own = new HeroLight());
        AddChild(shore = new ShoreView(world, Run.Shore)); if (Run.Police != null) AddChild(police = new PoliceView(world, Run.Police)); if (Run.Hospital != null) AddChild(ward = new WardView(Run.Hospital, Chapter.Light == "night")); AddChild(cast = new CastView(world, Run.Shore, Run.Police, (IReadOnlyList<Actor>)Run.Hospital?.People ?? Run.Army?.Troops)); if (Run.Army != null) { fx = stage.Fx; AddChild(lines_ = new CordonView(world, Run.Army)); if (Run.Fort != null) { AddChild(works = new FortView(world, Run.Fort, fx)); AddChild(proto = new KaijuView(Run.Fort.Proto, world)); proto.Visible = false; } } if (Run.Abyss != null) AddChild(abyss = new AbyssView(world, Run.Abyss, sea, stage.Splash)); AddChild(body = new KaijuView(hero, world)); if (own == null) Look.Edge(body); /* night chapters have a lamp of their own for it */ if (Chapter.N <= 2) AddChild(gulls = new GullView(world.Island, body)); AddChild(chase = new ChaseCamera(Me) { Ground = world.Island, Around = world, Shut = Run.Town != null ? Walls : null }); AddChild(controls = new Controls(chase)); AddChild(lens = new Camera3D { Near = 0.05f, Far = 12000 });
        if (Chapter.N == 1 && (Run.Scene?.Scene.Id == "newsreel" || Linked != null && film0)) { AddChild(reel = new ReelStage(Run.Places)); reel.Sun(stage.Look.SunDir); } Deep(); AddChild(voice = new VoiceBox()); Run.GoalMet += _ => sound?.Goal(); if (dir == null) AddChild(sound = new Sounds.SoundView(world, Me) { Sky = stage.Look, Birds = stage.Pets, Police = Run.Police, Ward = Run.Hospital, Camp = Run.Army, Abyss = Run.Abyss, Reactor = Run.Reactor, Swimmers = abyss?.Life, Giants = isles?.Stir, Trim = Sounds.SoundView.TrimOf(Chapter.Id) }); sound?.Hear(stage.Fx); if (sound != null && Run.Titans != null) Run.Titans.Said += _ => sound.Headline(false); if (sound != null && Run.Voyage != null) Run.Voyage.Said += _ => sound.Headline(true);AddChild(film = new FilmView()); ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = dir == null && Main.Arg("size") == null; AddChild(ui); Hands(""); UiSettings.Changed += Hands; ui.ShowPlay(); if (Linked != null) { ui.Live = true; ui.Restarted += () => Onward?.Invoke(Chapter, null); ui.ToTitle += () => Home?.Invoke(); } else { ui.Pause.Cheats = new(world, hero, null, Run); ui.Pause.Cut = chase.Cut; ui.Restarted += FromStart; ui.ToTitle += () => GetTree().ChangeSceneToFile("res://game/start.tscn"); }
        if (Linked == null) CardBook.Begin(this); if (dir == null) Warm();
        Safety.Break("chapter"); Stands = true;
        if (Linked == null && (Main.Arg("bot") != null || dir != null)) bot = new StoryPilot(Run, Main.ArgF("skill", 0.6f), world.Setup.Seed); GD.Print($"READY {began.ElapsedMilliseconds} ms, chapter {Chapter.N}, {world.Food.Count} things, card {RenderingServer.GetVideoAdapterName()}");
    }
    /// <summary>Everything is drawn once behind black before the first scene: the world at the levels of quality, then what only the story has.</summary>
    /// <summary>The chapter was built to its end (an error in _Ready is only written down by the engine).</summary>
    public bool Stands { get; private set; }
    async void Warm()
    {
        Safety.Loading(); try { await GetReady(); } catch (System.Exception e) { GD.PushError($"Loading was cut short, the story begins: {e}"); }
        Safety.Clear();
        if (warming && IsInstanceValid(this) && IsInsideTree()) { warming = false; deep.Visible = false; film.Film = false; ui.Hud.Visible = true; if (isles?.Skies != null) isles.Skies.Warming = false; }
    }
    async System.Threading.Tasks.Task GetReady()
    {
        if (Main.Arg("cold") != null) return; /* pictures of the space chapters by the software card, which would take half an hour to get ready */
        var began = System.Diagnostics.Stopwatch.StartNew(); warming = true; ui.Busy = true; /* no menu before there is a chapter */ film.Fade(1, 0); film.Step(0, false, ""); ui.Hud.Visible = false; if (isles?.Skies != null) { isles.Skies.Warming = true; isles.Skies.Follow(0, 0); } await Unveil.Show(this); await Patience.Until(this, () => abyss is not { Placed: false }, 60, "the corals"); abyss?.All(); try { await stage.Warm(chase, hero, () => { sea.Follow(chase.GlobalPosition, 0); under.Follow(chase.GlobalPosition, 0, world.Island.HeightAt(chase.GlobalPosition.X, chase.GlobalPosition.Z), 0); abyss?.Draw(chase, body, hero.R, stage.Look.Day, 1, 0, true); /* or the first dive among its animals builds twelve programs */ }); } catch (System.Exception x) { GD.PushError($"The tour before the scene was cut short, the story begins: {x}"); } if (!IsInsideTree()) return;
        if (isles?.Skies != null) isles.Skies.Warming = false; var back = chase.GlobalTransform; var P = Run.Places; film.Film = true; film.Step(0, true, ""); film.Fade(1, 0); reel?.Step(0.01f); police?.Draw(0); own?.Follow(body.Position, 0, hero.R, back.Origin); body.Draw(1, 0); shore.Draw(Of(P.Home), 0); cast.Draw(chase, 0); ward?.Draw(back.Origin, body.Position, hero.R, 0, world); abyss?.Draw(chase, body, hero.R, stage.Look.Day, 1, 0, true); Rest(1, 0); gulls?.Draw(0, back.Origin, true); sea.Follow(Of(P.Device), 0);
        foreach (var (eye, look) in new[] { (Of(P.Device - 330 * P.Out) + Vector3.Up * 40, Of(P.Device) + Vector3.Up * 60), (Of(P.Home + 4 * P.Out) + Vector3.Up * 3, Of(P.Home - 30 * P.Out)), (Of(P.Deep) + new Vector3(8, 3, 0) * hero.R, Of(P.Deep)) }) { deep.Visible = eye.Y < -10; chase.LookAtFromPosition(eye, look); for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        deep.Visible = false; film.Film = false; chase.GlobalTransform = back; warming = false; ui.Busy = false; ui.Hud.Visible = true; GD.Print($"WARM {began.ElapsedMilliseconds} ms");
    }
    bool warming;
    static readonly string[] Calls = { "the line holds", "alert", "contact", "engaged", "breach", "all units" };
    static readonly string[] Heat = { "calm", "reported", "searching", "pursuit", "manhunt", "lockdown" };
    public bool film0; public static string Keys(string s) => s.StartsWith("{length ") && s.EndsWith("}") && double.TryParse(s[8..^1], System.Globalization.CultureInfo.InvariantCulture, out var m) ? UiSettings.Length((float)m) : s.Replace("{dive}", UiSettings.Label("dive")).Replace("{atomic}", UiSettings.Label("atomic"));
    /// <summary>Four miles down: black water, dust that sinks, and the lure.</summary>
    void Deep()
    {
        dark = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.002f, 0.008f, 0.014f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.10f, 0.3f, 0.42f), AmbientLightEnergy = 2.2f, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true, GlowIntensity = 1.1f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.25f, FogLightColor = new Color(0.004f, 0.02f, 0.03f) };
        var p = Run.Places.Deep; float R = hero.R; AddChild(deep = new Node3D { Position = new Vector3(p.X, p.Y, p.Z), Visible = false }); var r = new Rng(3); var dust = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new SphereMesh { Radius = 0.012f * R, Height = 0.024f * R, RadialSegments = 6, Rings = 3 }, InstanceCount = 700 };
        for (int i = 0; i < 700; i++) dust.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * r.Range(0.4f, 1.6f)), new Vector3(r.Range(-13, 13), r.Range(-3, 9), r.Range(-13, 13)) * R)); deep.AddChild(new MultiMeshInstance3D { Multimesh = dust, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.7f, 0.75f), Roughness = 1 } });
        float yaw = MathF.Atan2(-Run.Places.Out.X, -Run.Places.Out.Z); var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); deep.AddChild(new OmniLight3D { Position = (f * 5.6f + Vector3.Up * 3.6f) * R /* well before the face: over the skull, or close to it, it burnt out to white */, LightColor = new Color(0.45f, 0.95f, 1), LightEnergy = 4.5f, OmniRange = 12 * R, OmniAttenuation = 1, ShadowEnabled = true }); deep.AddChild(new OmniLight3D { Position = (f * -2.5f + Vector3.Up * 3.5f) * R, LightColor = new Color(0.1f, 0.35f, 0.6f), LightEnergy = 0.7f, OmniRange = 9 * R });
    }
    /// <summary>What is reached here belongs in the player's save: not in pictures, not the test player's (but in a file of its own, --saveas), not a guest's copy.</summary>
    bool Keeps => dir == null && (bot == null || Main.Arg("saveas") != null) && (Linked == null || Run.Profile == Keep.Now); Checkpoint kept;
    /// <summary>"Restart" in the pause menu and "From the start" on the page: this chapter's own checkpoint goes, another chapter's stays.</summary>
    void FromStart() { if (Run.Profile.Check?.Chapter == Chapter.Id) { Run.Profile.Check = null; if (Keeps) Keep.Save(); } Open(Chapter, null); }
    static int opened;
    /// <summary>After the button's own work, and this chapter leaves before the next one is built: going, it takes back what is shared (the roof of the rain, who draws the debris), and must not take it from the new one.</summary>
    void Open(Chapter c, Checkpoint from) { if (opening) return; opening = true; opened++; Input.MouseMode = Input.MouseModeEnum.Captured; Callable.From(() => Next(c, from)).CallDeferred(); }
    bool opening; void Next(Chapter c, Checkpoint from)
    {
        var mode = ProcessMode; var up = GetParent(); var tree = GetTree(); up.RemoveChild(this); QueueFree(); var n = new StoryGame { Chapter = c, From = from, Name = "Story", ProcessMode = mode }; up.AddChild(n); if (n.Stands) return;
        up.RemoveChild(n); n.QueueFree(); Safety.After = "The chapter could not begin"; Input.MouseMode = Input.MouseModeEnum.Visible; tree.Paused = false; tree.ChangeSceneToFile("res://game/start.tscn");
    }
    /// <summary>--again=mercy: a second into the first film that chapter is opened from this one, as its button does; what the two leave behind is told each time (tools/port/story_play.sh).</summary>
    void Again()
    {
        if (toldAgain || Main.Arg("again") is not { } id || !(Run.Playing || Run.Scene is { Total: > 1 })) return; toldAgain = true; int two = 0; foreach (var n in GetParent().GetChildren()) if (n is StoryGame) two++;
        GD.Print($"READY AGAIN {opened}: {Chapter.Id}, roof {Rain.RoofSize}, debris {DebrisView.On}, stories in the tree {two}, mode {ProcessMode}"); if (opened == 0) Open(StoryMap.Find(id), null);
    }
    bool toldAgain;

    public override void _Input(InputEvent e)
    {
        if (e is not (InputEventKey { Pressed: true, Echo: false } or InputEventJoypadButton { Pressed: true })) return; bool go = e.IsActionPressed("jump") || e.IsActionPressed("ui_accept");
        if (fall is { Over: false, Total: > 0.6f } && go) { fall = null; voice.Hush(); film.Fade(0, 0.2f); End(); GetViewport().SetInputAsHandled(); return; }
        if (Run.Scene != null && go) { if (Linked != null) { if (Skip == null) return; Skip(); } else if (!Run.Skip()) { GetViewport().SetInputAsHandled(); return; } film.Skipped(); voice.Hush(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Process(double delta)
    {
        if (Stands && !Warming) Breath.Step();
        if (warming) return; ui.Pause.Cheats?.Keep();
        float dt = dir != null ? 1 / 30f : (float)delta; if (dir != null) { if (settle > 0) { if (--settle == 0) Shoot(); return; } if (marks.Count == 0) return; while (!Due()) Tick(dt, true); settle = 4; }
        /* together the chapter goes on by the host's clock: titles must not stand longer on a slow PC, whose picture time the engine cuts at an eighth of a second */ ulong now = Time.GetTicksUsec(); real = lastPic == 0 ? dt : MathF.Min((now - lastPic) / 1e6f, 10); lastPic = now; Tick(dt, false);
    }
    ulong lastPic; float real; SceneRun fall; bool fell; readonly float loseAt = Main.ArgF("lose", 0); /* for pictures: the chapter is lost after so many seconds */ readonly List<Cue> last = new();
    /// <summary>The defeat's own short film (Scenes.Defeat) before the page. Alone only: two see the page at once, whose buttons the host waits for.</summary>
    void Fallen(float dt)
    {
        if (Run.Act != Act.Lost || Linked != null) return;
        if (!fell)
        {
            fell = true; if (Keeps) Keep.Save(); /* the tries are counted */ var P = Run.Places; bool rival = Chapter.Id is not ("spawn" or "beach" or "wanted" or "mercy" or "cordon"); Monster by = null; if (Run.Match is { } m) { foreach (var q in m.Minds) if (q.M.Alive && (by == null || q.M.R > by.R)) by = q.M; } else if (Run.Fort is not { Revealed: false }) by = Run.Rival;
            if (by is not { Alive: true } || MathF.Abs(by.X - hero.X) + MathF.Abs(by.Z - hero.Z) > 40 * MathF.Max(by.R, hero.R)) by = null; P.Rival = by; P.Choose(); fall = new SceneRun(Scenes.Defeat(Chapter.Id, rival && by != null, lines.Length(StoryTexts.Of(Chapter.Id).Fail ?? ""))); film.Fade(0, 0.1f);
        }
        if (fall == null || fall.Over) return; if (hero.Alive && Run.Match == null) hero.Downed = MathF.Max(hero.Downed, 0.5f);   /* it stays on the ground */
        last.Clear(); fall.Step(dt, last); foreach (var c in last) if (c.Kind == CueKind.Fade) film.Fade(c.Value, c.Dur); else if (c.Kind == CueKind.Roar && Run.Places.Rival is { } q9) sound?.Roar(q9);
    }
    bool Due() { var (s, at) = marks.Peek(); if (s == "defeat" && Run.Act == Act.Lost && fall != null) return fall.Over || fall.Total >= at; if (Run.Act is Act.Won or Act.Lost) return true; return s == "play" ? Run.Playing && Run.Seconds >= at : Run.Scene != null && Run.Scene.Scene.Id == s && Run.Scene.Total >= at; }
    void Tick(float dt, bool blind)
    {
        float blend = 1; if (Linked != null) { blend = Between?.Invoke() ?? 1; Beside(blend, dt); police?.Apply(); ward?.Apply(); lines_?.Apply(); sound?.Shots(); }
        else { Run.Frame(dt); if (Run.Playing) { if (bot == null) hero.In = controls.Read(); } else if (bot == null) controls.Read(); clock.Scale = Run.Slow; int n = clock.Advance(dt); for (int i = 0; i < n; i++) { bot?.Step(world); world.Step(); if (isles != null) sea.Ahead(world, hero); police?.Apply(); sound?.Shots(); ward?.Apply(); lines_?.Apply(); } blend = clock.Blend; }
        stage.Apply(world.Events); if (world.Isles?.Skies is { } space && isles != null) { if (space.Out) Ball.Top = new Vector2(space.TopX, space.TopZ); stage.Look.High(isles.Skies.ToSun, Num.Smooth(2e5f, 1.5e6f, hero.R)); if (isles.Gone) sea.Visible = false; } if (isles != null) { isles.Apply(world.Events); isles.Follow(dt * Pace, !blind); } chase.Apply(world.Events); abyss?.Apply(world.Events); if (sound != null) { sound.Apply(world.Events); sound.Talk = voice.Speaking; sound.Silent = reel != null; if (reel != null) sound.Reel(); } world.Events.Clear(); Obey();
        if (loseAt > 0 && Run.Playing && Run.Seconds > loseAt) Run.TellEnd(Act.Lost); Again(); Fallen(dt); var S = Run.Scene ?? fall; film.Step(Linked != null ? real : dt, S != null, bot != null || Linked != null && Skip == null ? "" : UiSettings.Label("jump") + "  skip"); reel?.Step(dt * Pace); if (reel != null) film.Flash = UiSettings.Flashing ? reel.Flash : MathF.Min(0.25f, reel.Flash); if (dir != null) ui.Subs._Process(dt); { float h = ui.Subs.OffsetBottom - ui.Subs.OffsetTop, low = S != null ? -film.Bar - 10 : -205; if (h > 1) { ui.Subs.OffsetBottom = low; ui.Subs.OffsetTop = low - h; float wide = ui.Subs.OffsetRight - ui.Subs.OffsetLeft, side = S == null && ui.Hud.S.Goals.Count >= 4 ? 110 : 0; ui.Subs.OffsetLeft = side - wide / 2; ui.Subs.OffsetRight = side + wide / 2; /* a long list of goals reaches down to the words */ } /* just above the lower bar */ } if (dir != null && Run.Playing && Run.Police != null) { float near = 60 * 60; foreach (var c in Run.Police.Fleet) foreach (var o in c.Crew) if (o.Food >= 0) { float ox = o.X - hero.X, oz = o.Z - hero.Z, q = ox * ox + oz * oz; if (q < near) { near = q; chase.Yaw = MathF.Atan2(ox, oz) + 0.25f; } } }   /* pictures look at the nearest officer */
        if (dir != null && Run.Army is { } ate && ate.Eaten != menGone) { menGone = ate.Eaten; GD.Print($"MEAL soldier {menGone} at {Run.Seconds:F2} s"); }
        if (blind) { chase.Follow(1, dt); police?.Draw(dt); if (fx == null && !deepNow) stage.Effects(1, dt * Pace); /* else an explosion stands still in every picture of chapter 8 */ if (fx != null) { stage.Effects(1, dt); lines_.Draw(Of2(chase), dt); works?.Draw(Of2(chase), body.Position, hero.R, false, dt); } ward?.Draw(Of2(chase), body.Position, hero.R, dt, world); return; }
        var P = Run.Places; if (P.Sunk != deepNow) { deepNow = P.Sunk; deep.Visible = deepNow; stage.Visible = sea.Visible = shore.Visible = !deepNow; lens.Environment = deepNow ? dark : null; }
        body.Visible = hero.Alive || !Run.Playing && fall == null; body.Draw(blend, dt * Pace); if (P.Sunk) { body.Position = Of(P.Deep); body.Rotation = new Vector3(0, P.HeroYaw, 0); } else body.Position -= Vector3.Up * 2.7f * hero.R * Run.Under;
        if (S is { Scene.Id: "closing" } && !sunlit && isles?.Skies != null) { sunlit = true; var d = isles.Skies.ToSun; hero.Yaw = hero.PrevYaw = MathF.Atan2(d.X, d.Z); /* above the air there is no light but the sun: the face towards it */ } if (S != null) { var (e, l, fov) = S == fall ? Run.Places.Set(S.Now()) : Run.View(); var eye = Of(e); float far = eye.DistanceTo(Of(l)); if (S.Shake > 0) eye += new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * S.Shake * UiSettings.Shake * far * 0.12f * MathF.Exp(-0.3f * S.T); lens.Fov = fov; lens.Near = Math.Clamp(0.02f * eye.DistanceTo(body.Position), 0.01f, isles != null ? 1e4f : 0.5f); if (isles != null) lens.Far = chase.Far; lens.LookAtFromPosition(eye, Of(l)); if (!lens.Current) lens.MakeCurrent(); chase.Yaw = Me.Yaw + (Chapter.Id == "fission" ? 0.5f : 0) /* the machine stands straight before the hero: from the side one sees both */; }
        else if (!chase.Current) chase.MakeCurrent(); if (Linked != null && Run.Match is { } two && two.Second != null) chase.On(two.Finale?.Who ?? (Me.Alive || Run.Friend == null ? Me : Me == hero ? Run.Friend : hero)); /* swallowed: one looks on at the other; at the end of everything both look at the star */ chase.Follow(blend, dt); var at = GetViewport().GetCamera3D().GlobalPosition; gulls?.Draw(dt * Pace, at, S?.Scene.Id == "gull"); shore.Clear(at, S != null && !deepNow ? hero : null, S?.Scene.Id == "lifeguard" && S.Index == 0 ? Run.Stander : -1); shore.Draw(at, dt * Pace); cast.Draw(GetViewport().GetCamera3D(), dt * Pace); if (ward != null) { ward.Draw(at, S != null ? body.Position : Own.Position, S != null ? hero.R : Me.R, dt * Pace, world, S != null ? hero.Yaw : Me.Yaw); stage.Away(Run.Hospital.Lot.Tower, ward.TowerInTheWay); } sea.Body(Me, world.Monsters, dt * Pace); sea.Follow(at, world.Time); if (deepNow) under.Visible = false; else under.Follow(at, world.Sea.Height(at.X, at.Z, world.Time), world.Island.HeightAt(at.X, at.Z), abyss != null ? 0 : world.Sea.Gale, hero.R /* a giant sees farther; a fixed 4 hid the hero of chapter 7 in the haze */); { var was = chase.GlobalTransform; float fov = chase.Fov; if (S != null) { chase.GlobalTransform = lens.GlobalTransform; chase.Fov = lens.Fov; } if (!deepNow) stage.Draw(blend, chase, Me, dt * Pace); chase.GlobalTransform = was; chase.Fov = fov; }   /* the stage draws for one camera: in a scene that is the lens */ if (abyss != null) { abyss.Draw(GetViewport().GetCamera3D(), body, hero.R, stage.Look.Day, blend, dt * Pace); if (abyss.Pinged) voice.Ping(MathF.Min(1, 160 / (Run.Abyss.Far(Me) + 40))); ref var sky = ref stage.Look.Now; /* the web: a storm by day, dark but not black */ sky.Rain = 0.8f; sky.Dark = 0.68f; sky.Fog = 0.05f; sky.Wind = 0.85f; } Rest(blend, dt * Pace); ui.Hud.Still = Run.Match?.Finale != null; if (isles?.Skies?.End is { } end) { end.Follow(Run.Match?.Finale, chase); if (Run.Match?.Finale is { } fin) { if (fin.Who == hero) body.Visible = end.Body; else if (mate != null) mate.Visible = end.Body; } } police?.Draw(dt); own?.Follow(Own.Position, Me.Yaw, Me.R, at); if (fx != null) { var cam = GetViewport().GetCamera3D(); float real = dt * Pace; /* effects, army, debris: the stage */ lines_.Draw(at, real); if (works != null) { works.Draw(at, S != null ? body.Position : Own.Position, S != null ? hero.R : Me.R, S != null, real); proto.Visible = Run.Fort.Proto.Alive; if (proto.Visible) proto.Draw(blend, real); if (!Run.Fort.Revealed) { ref var sky = ref stage.Look.Now; float k = Num.Clamp01((Run.Seconds - 50) / 80); sky.Rain = 0.4f * k; sky.Dark = Mathf.Lerp(0.45f, 0.65f, k); sky.Fog = 0.04f; sky.Wind = Mathf.Lerp(0.3f, 0.5f, k); } else { ref var sky = ref stage.Look.Now; var storm = LookWeather.Of("storm"); float k = 1 - MathF.Exp(-0.12f * real); sky.Rain = Mathf.Lerp(sky.Rain, storm.Rain, k); sky.Dark = Mathf.Lerp(sky.Dark, storm.Dark, k); sky.Wind = Mathf.Lerp(sky.Wind, storm.Wind, k); sky.Storm = Mathf.Lerp(sky.Storm, storm.Storm, k); } } } if (Chapter.Id == "cordon") { ref var sky = ref stage.Look.Now; float lift = Num.Clamp01((Run.Seconds - 15) / 90); sky.Fog = Mathf.Lerp(0.36f, 0.1f, lift); sky.Dark = Mathf.Lerp(0.28f, 0.2f, lift); } /* the morning mist lifts */ Panel();
    }
    /// <summary>Chapters two can play together so far.</summary>
    public const int Together = 13;
    /// <summary>The other one: its body and its name.</summary>
    void Beside(float blend, float dt)
    {
        if (Run.Friend is not { } f) return; if (mate == null) { AddChild(mate = new KaijuView(f, world)); Look.Edge(mate); AddChild(tag = new Label3D { Text = Called?.Invoke() is { Length: > 0 } name ? name : Me == hero ? "Your friend" : "Host", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = 0.0011f, FontSize = 36, OutlineSize = 12, NoDepthTest = true }); }
        mate.Visible = f.Alive && !Run.Places.Sunk; if (f.Alive) mate.Draw(blend, dt); var o = Me == hero ? f : hero; tag.Visible = o.Alive && Run.Playing; tag.Position = (Me == hero ? mate : body).Position + new Vector3(0, (Growth.ModelHeight + 0.6f) * o.R, 0);
    }
    /// <summary>Walls for the camera behind the hero. Those of the hospital's wing and its tower are left out of the picture instead (WardView).</summary>
    /// <summary>Two together: this one is where both have to be, the other not yet.</summary>
    string Waits()
    {
        if (Silent?.Invoke() is { Length: > 0 } quiet) return quiet; if (Linked == null || !Run.Playing || Run.Friend is not { Alive: true } f) return null; var o = Me == hero ? f : hero; string who = Called?.Invoke() is { Length: > 0 } n ? n : "your friend";
        if (Run.Fort is { Chase: true }) return Me.Depth > 0.55f * Me.R && o.Depth <= 0.55f * o.R ? $"hidden: wait for {who}" : null;
        if (Run.Cordon is { Out: false, Down: > 0 } c) { bool Out(Monster m) => (m.X - c.Cx) * (m.X - c.Cx) + (m.Z - c.Cz) * (m.Z - c.Cz) > (Cordon.Radius + 25) * (Cordon.Radius + 25); return Out(Me) && !Out(o) ? $"outside: wait for {who}" : null; } return null;
    }
    bool Walls(float x, float y, float z) { if (Run.Fort != null) return world.Town.Solid(x, y, z); if (Run.Hospital == null) return Run.Town.Solid(x, y, z); var q = Run.Hospital.In(x, z); var m = Run.Hospital.In(Me.X, Me.Z); if (MathF.Abs(m.X) >= 34 || m.Z >= 15.5f || world.Town.Opened.ContainsKey(Run.Hospital.Lot.Tower) /* bitten into it is drawn piece by piece and cannot be left out */) return world.Town.Solid(x, y, z); /* from beside or behind it the tower is a house like others: the same limits as WardView.TowerInTheWay */ return MathF.Abs(q.X) > 23 && world.Town.Solid(x, y, z) || q.Z is < 10 or > 29 && world.Town.Solid(x, y, z); }
    /// <summary>The rivals of chapters 8 and 9, the newborns of the fallout; the light of the bare reactor.</summary>
    void Rest(float blend, float dt)
    {
        foreach (var m in Run.Giants) { if (!others.TryGetValue(m, out var v)) { AddChild(v = others[m] = new KaijuView(m, world)); Look.Edge(v); } v.Visible = m.Alive; if (m.Alive) v.Draw(blend, dt); }
        if (Run.Reactor is not { } R) return; var B = others[R.Boss]; if (R.Rise < 1) B.Position -= Vector3.Up * 2.7f * R.Boss.R * (1 - R.Rise); if (core8 == null) AddChild(core8 = new OmniLight3D { OmniAttenuation = 1.2f });
        glow += dt * (R.Melting ? 14 : 5); core8.Visible = R.Boss.Alive && R.Phase >= 2; core8.LightColor = R.Phase < 3 ? new Color(1, 0.35f, 0.15f) : R.Lying ? new Color(0.65f, 1, 0.5f) : new Color(1, 0.45f, 0.2f); core8.LightEnergy = (0.6f + 0.4f * MathF.Sin(glow)) * (R.Melting ? 9 : R.Phase >= 3 ? 4 : 1.6f); core8.OmniRange = (R.Melting ? 7 : 3.5f) * R.Boss.R; core8.Position = B.Position + new Vector3(MathF.Sin(R.Boss.Yaw) * 0.9f, 1.3f, MathF.Cos(R.Boss.Yaw) * 0.9f) * R.Boss.R;
    }
    /// <summary>Chapter 10: the seas and their islands, and a map that widens with the hero (as in Free Play, game/Main.cs, game/Ui/GameLink.cs).</summary>
    IslesView isles; readonly Ui.MapView chart = new();
    bool held11, sunlit, big1; float glow; int phase = 1, downs, told9, menGone;

    static Vector3 Of2(Node3D n) => n.GlobalPosition;
    static Vector3 Of(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
    int cutAt = -1;
    void Obey()
    {
        { int k = Run.Scene?.Index ?? -1; if (k != cutAt) { if (k > 0 && cutAt >= 0 && reel == null) sound?.Slice(); cutAt = k; } }   /* a cut */
        foreach (var c in Run.Cues) switch (c.Kind)
            {
                case CueKind.Card: film.Card(c.Text, c.Sub, c.Dur); if (reel == null) sound?.Title(); break; case CueKind.Fade: film.Fade(c.Value, c.Dur); break; case CueKind.Film: film.Film = c.Value > 0; break; case CueKind.Beep: voice.Beep(); break; case CueKind.Blast: reel?.Blast(); sound?.ReelBlast(); break;
                case CueKind.Roar: { var who = c.Value switch { 1 => Run.Rival, 2 => Run.Reactor?.Ape ?? Run.Match?.Minds[0].M, 3 => Run.Reactor?.Rat ?? Run.Match?.Minds[^1].M, _ => hero }; if (who != null) sound?.Roar(who); break; }
                case CueKind.Stage: if (c.Value == 0 && reel != null) { reel.QueueFree(); reel = null; } break;
            }
        Run.Cues.Clear(); foreach (var s in Run.Spoken) { voice.Say(s.Line); ui.Say(s.Line.Who, s.Line.Caption, s.Secs); } Run.Spoken.Clear();
    }
    /// <summary>The goals in the interface's own panel, and the words at the end.</summary>
    void Panel()
    {
        var hero = Me;         ui.Hud.Visible = Run.Playing && !ui.Pause.Visible && Run.Match?.Finale == null; below.Fill(ui.Hud.S, world, hero, Run.Match?.Hunters, chase, (float)GetProcessDeltaTime()); Powers(); Lessons(); ui.Hud.S.Marks.Clear(); var s = ui.Hud.S; s.Species = "deepmaw"; s.Name = "DEEPMAW"; s.HeightM = Growth.ModelHeight * hero.R; s.Feed(hero.R, world.Isles is { Open: true }, world.Isles?.Skies is { Out: true }); s.Health = hero.Health; s.Mode = $"Chapter {Chapter.N}"; s.Clock = $"{(int)Run.Seconds / 60}:{(int)Run.Seconds % 60:00}"; s.Progress = $"{hero.Eaten:N0} things eaten"; s.GoalsTitle = $"CHAPTER {Chapter.N} · {Chapter.Title}"; s.Yaw = Mathf.Pi / 2 - chase.Yaw; s.Map = map ??= GameLink.Chart(world.Island); if (Run.Police != null) Circle(); float wide = world.Island.R0 * 2.84f; s.Dots.Clear(); if (isles != null) { chart.Update(s, world, hero.X, hero.Z, s.HeightM, dir != null ? 1 : GetProcessDeltaTime()); foreach (var o in world.Monsters) if (o.Alive) { var v = chart.At(o.X, o.Z); s.Dots.Add(new() { X = v.X, Y = v.Y, Me = o == hero, Species = o.Species.ToString().ToLowerInvariant() }); } } else if (Run.Playing && Run.Next(out float nx, out float nz, Me)) s.Dots.Add(new() { X = nx / wide + 0.5f, Y = nz / wide + 0.5f, Species = "gormaul" }); if (Run.Abyss != null && Run.Playing) s.Dots.Add(new() { X = Run.Abyss.Proto.X / wide + 0.5f, Y = Run.Abyss.Proto.Z / wide + 0.5f, Species = "ferrox" }); if (Run.Playing && isles == null) foreach (var o in Run.Giants) if (o.Alive) s.Dots.Add(new() { X = o.X / wide + 0.5f, Y = o.Z / wide + 0.5f, Species = o.Species.ToString().ToLowerInvariant() }); Sign(); if (isles == null) s.Dots.Add(new() { X = hero.X / wide + 0.5f, Y = hero.Z / wide + 0.5f, Me = true, Species = "deepmaw" }); if (Linked != null && Run.Friend is { Alive: true } f2 && (hero == Run.Hero ? f2 : Run.Hero) is { } pal) s.Dots.Add(new() { X = pal.X / wide + 0.5f, Y = pal.Z / wide + 0.5f, Species = "deepmaw" });
        if (Run.Shore.Falls != falls) { falls = Run.Shore.Falls; if (falls == Run.Rigour.Falls - 1 && Run.Playing) { s.Notice = "ONE MORE KNOCKDOWN ENDS IT"; s.NoticeSub = "Eat to heal. Keep away from what is bigger than you."; notice = 4; } } if (notice > 0 && (notice -= 1 / 60f) <= 0) s.Notice = s.NoticeSub = "";
        int shown = Run.GoalCount - (Run.Fort is { Revealed: false } ? 1 : 0), all = shown + (Chapter.Or != null ? 1 : 0); while (s.Goals.Count < all) s.Goals.Add(new()); while (s.Goals.Count > all) s.Goals.RemoveAt(s.Goals.Count - 1);   /* the retreat is no goal before there is something to run from */ if (Chapter.Or is { } or) { var o = s.Goals[Run.GoalCount]; o.Optional = true; o.Text = or.Text.Replace("{height}", UiSettings.Length((float)Run.OrHeight)); o.Count = $"{Math.Min(100, 100 * Growth.ModelHeight * hero.R / Run.OrHeight):0} %"; o.Done = Run.Outgrown; } if (Run.Shore.Big >= 0 && !Run.Shore.Escaped) { float deep1 = -world.Island.HeightAt(hero.X, hero.Z); s.Progress = deep1 < ShoreLife.Shallow ? "it cannot reach you here" : "into the shallows!"; if (!big1) { big1 = true; s.Notice = "Something big is coming"; s.NoticeSub = "Get into the shallows. It cannot follow you there."; notice = 4; } s.Dots.Add(new() { X = world.Food.X[Run.Shore.Big] / wide + 0.5f, Y = world.Food.Z[Run.Shore.Big] / wide + 0.5f, Species = "ferrox" }); } if (Run.Abyss is { } deep7) { s.Progress = (hero.Hidden ? "hidden" : Abyss.Dry(hero) ? "on dry land" : "in sight") + (deep7.Stunned ? " · it reels" : deep7.Mood switch { Hunting.Chase => " · hunted", Hunting.Search => " · searching", _ => "" }); if (deep7.Ambushes > struck) { struck = deep7.Ambushes; if (Run.Seconds > 1) { s.Notice = "AMBUSH"; s.NoticeSub = "Snatched from below"; notice = 1.6f; } } if (deep7.Rams > rammed) { rammed = deep7.Rams; s.Notice = "RAMMED"; s.NoticeSub = "The machine reels"; notice = 2; } } if (Run.Reactor is { } R8)
        {
            float q = hero.Powers.Cooldown(Power.Atomic), charge = world.Fights[hero.Id].Charge; s.Progress = R8.Melting ? "MELTDOWN · get clear" : R8.Dead ? "" : R8.Phase >= 3 && R8.Lying ? charge >= 0 ? "charging · face it" : q <= 0 ? $"ATOMIC BREATH NOW · {R8.LyingFor:0} s" : $"recharging · {q:0} s" : R8.Phase >= 3 ? "knock it down once more" : R8.Phase == 2 ? "knock it down again" : "knock it down";
            if (s.Rivals.Count == 0) s.Rivals.Add(new()); var b8 = s.Rivals[0]; b8.Species = "ferrox"; b8.Name = "FERROX"; b8.HeightM = Growth.ModelHeight * R8.Boss.R; b8.Health = R8.Health; b8.Ratio = hero.R / R8.Boss.R; b8.Dead = R8.Dead; b8.Near = true; b8.Alarm = R8.Phase - 1; b8.Word = R8.Dead ? "" : Reactor.Names[R8.Phase].ToLowerInvariant();
            if (R8.Phase != phase) { phase = R8.Phase; s.Notice = Reactor.Names[phase]; s.NoticeSub = phase == 2 ? "Its armor is cracking. Now it charges an atomic breath of its own." : "Knock it down once more, then use your atomic breath."; notice = 4; } else if (R8.Downs != downs) { downs = R8.Downs; if (phase >= 3) { s.Notice = "REACTOR EXPOSED"; s.NoticeSub = $"It is down. {UiSettings.Label("atomic")}: hold steady and face it."; notice = 4; } } if (R8.Melting && s.Notice != "MELTDOWN") { s.Notice = "MELTDOWN"; s.NoticeSub = "Its core is going critical. Get clear!"; notice = 5; }
        } if (Run.Match is { } M)
        {
            s.Progress = M.Kept >= 0 ? "the two of you are leaving" : !M.Open ? $"fighting starts in {MathF.Max(0, M.Setup.Truce - M.Elapsed):0} s" : hero.R > M.Minds.Max(q => q.M.Alive ? q.M.R : 0) ? "you are the biggest" : "somebody is bigger than you"; while (s.Rivals.Count < M.Minds.Count) s.Rivals.Add(new());
            for (int k = 0; k < M.Minds.Count; k++) { var m = M.Minds[k].M; var q = world.Fights[m.Id]; var o = s.Rivals[k]; float d = MathF.Sqrt((m.X - hero.X) * (m.X - hero.X) + (m.Z - hero.Z) * (m.Z - hero.Z)); bool bites = q.Winding && q.Foe == hero.Id && d < 6 * (m.R + hero.R); o.Species = m.Species.ToString().ToLowerInvariant(); o.Name = o.Species.ToUpper(); o.HeightM = Growth.ModelHeight * m.R; o.Health = q.Health; o.Truce = !M.Open; o.Ratio = hero.R / m.R; o.Dead = !m.Alive; o.Near = d < 25 * MathF.Max(m.R, hero.R); o.Far = d / MathF.Max(m.R, hero.R); o.Word = !m.Alive ? "Swallowed" : bites ? "Attacks you now" : ""; o.Alarm = bites ? 2 : 0; }
            if (Run.Voyage is { Held: true }) { s.Progress = "kill a rival before you can leave"; if (!held11) { held11 = true; s.Notice = "The Earth holds you"; s.NoticeSub = "Kill a rival before you can leave"; notice = 5; } }
            for (; told9 < M.Notices.Count; told9++) { var (a, b) = M.Notices[told9] is var q9 ? Ui.Words.Of(q9.What, q9.Who >= 0 ? world.Monsters[q9.Who] : null, q9.Whom >= 0 ? world.Monsters[q9.Whom] : null, q9.Value, hero) : default; if (a.Length > 0) { s.Notice = a; s.NoticeSub = b; notice = 3; } }
        } if (Run.Army is { } men) s.Progress = Calls[men.Level]; if (Run.Police is { } pol) s.Progress = pol.Level == 0 ? "nobody is looking for you" : $"{Heat[pol.Level]}{(pol.Leaving ? " · they are losing you" : pol.Eyes ? " · seen" : "")}"; for (int i = 0; i < shown; i++) { var g = Chapter.Goals[i]; var o = s.Goals[i]; o.Done = Run.Met(i); o.Optional = g.Bonus; o.Text = g.Text.Replace("{height}", UiSettings.Length((float)Run.HeightOf(i))) + (g.Bonus ? " (bonus)" : ""); o.Count = g.Id == "shake" ? Run.Police.Clear ? "clear" : "wanted" : Run.HeightOf(i) > 0 || g.Id is "pct" || g.Id == "size" && Run.Heavens != null ? $"{Run.Share(i) * 100:0} %" : g.Id is "escape" or "ram" or "kill" or "gulp" or "leave" or "rival" ? Run.Met(i) ? "done" : "" : g.Id == "sun" ? Run.Met(i) ? "done" : hero.R >= Run.Heavens.ForSun ? "go to it" : "too big" : g.Id == "out" ? Run.Met(i) ? "out" : UiSettings.Length(MathF.Max(0, Cordon.Radius + 25 - Run.Cordon.FromMiddle)) : g.Id == "sea" && Run.Fort != null ? "" : g.Id == "empty" ? Run.Met(i) ? "empty" : $"{Run.Hospital.Within + Run.Hospital.Above} inside" : $"{Math.Min(Run.Count(i), Run.Need(i))}/{Run.Need(i)}"; }
        if (Linked != null && Run.Playing && Run.Match != null && !Me.Alive) { s.Notice = "SWALLOWED"; s.NoticeSub = $"You come back beside {(Called?.Invoke() is { Length: > 0 } pal2 ? pal2 : "your friend")} in a moment. Lives you share: Three".Replace("Three", Run.Match.Lives switch { 1 => "One", 2 => "Two", 3 => "Three", 4 => "Four", _ => Run.Match.Lives.ToString() }); notice = 0.3f; }
        if (Waits() is { } wait) s.Progress = wait;
        if (Run.Checked != kept) { kept = Run.Checked; if (Keeps) { Keep.Save(); GD.Print($"READY checkpoint kept: {kept?.Chapter} {kept?.Name}"); } }   /* at once: a quit or a crash must not cost it */
        if (Run.Act == Core.Story.Act.Lost && !over && (fall == null || fall.Over)) { over = true; End(); } else if (Run.Act == Core.Story.Act.Won && !over) { over = true; if (Keeps) Keep.Save(); var next = StoryMap.After(Chapter); film.Fade(1, 0.2f); End(); }
    }
    /// <summary>The interface's end screen: what was reached and what can be done now.</summary>
    void End()
    {
        var hero = Me;         bool won = Run.Act == Core.Story.Act.Won; var next = StoryMap.After(Chapter); var check = Run.Profile.Check?.Chapter == Chapter.Id ? Run.Profile.Check : Run.Checked; var r = new EndResult { Won = won, Title = won ? "Chapter complete" : "Chapter failed", Line = won ? Chapter.After : "Not this time.", HeightM = Growth.ModelHeight * hero.PeakR, Eaten = hero.Eaten, Time = $"{(int)Run.Seconds / 60}:{(int)Run.Seconds % 60:00}", News = world.Cheated ? "Cheats were used: this chapter does not count." : Run.Rewards == null ? "" : Words.Of(Run.Rewards) };
        r.Hero(hero, "");
        for (int i = 0; i < Math.Min(Run.GoalCount, ui.Hud.S.Goals.Count); i++) r.Goals.Add((ui.Hud.S.Goals[i].Text, Run.Met(i))); (string, Action) Go(string t, Chapter c, Checkpoint from) => (t, () => Open(c, from)); var menu = ("Main menu", (Action)(() => GetTree().ChangeSceneToFile("res://game/start.tscn")));
        r.Buttons = won ? next is { Ready: true } ? new[] { Go($"Chapter {next.N}: {next.Title}", next, null), menu } : new[] { menu, Go("Play it again", Chapter, null) } : check != null ? new[] { Go("From the checkpoint", Chapter, check), ("From the start", () => FromStart()), menu } : new[] { Go("Try again", Chapter, null), menu };
        if (Linked != null)
        {
            menu = ("Main menu", () => Home?.Invoke()); (string, Action) On(string t, Chapter c, Checkpoint from) => (t, () => Onward(c, from));   /* the friend's chapters are the host's to choose */
            r.Buttons = Onward == null ? new[] { menu } : won ? next is { Ready: true, N: <= Together } ? new[] { On($"Chapter {next.N}: {next.Title}", next, null), menu } : new[] { On("Play it again", Chapter, null), menu } : check != null ? new[] { On("From the checkpoint", Chapter, check), On("From the start", Chapter, null), menu } : new[] { On("Try again", Chapter, null), menu }; if (Onward == null) r.News = "The host chooses what comes next. Stay, and you go on together.";
        }
        ui.ShowEnd(r);
    }
    /// <summary>The next goal as a sign over the world, or at the edge of the picture where it lies.</summary>
    void Sign()
    {
        var hero = Me; var marks = ui.Hud.S.Marks; marks.Clear(); if (!Run.Playing) return; var kind = HudState.MarkKind.Goal; string word = "";
        if (!Run.Next(out float x, out float z, Me))
        {
            /* what a goal counts: the nearest of it, looked up twice a second; with only growing left, where there is food */
            if (Run.Fort is { Revealed: true }) return; if (Run.Hospital is { } h) { /* the last ones hide: the sign leads to the nearest, or to the stairs others will come down */ if (h.Within > 14) return; float near = 1e9f; foreach (var n in h.People) if (!n.Gone && h.Inside(n.X, n.Z, 0.5f)) { float e = MathF.Abs(n.X - hero.X) + MathF.Abs(n.Z - hero.Z); if (e < near) { near = e; x = n.X; z = n.Z; } } if (near > 1e8f) { if (h.Above == 0) return; (x, z) = h.StairsAt; } }
            else {
            if (world.Time > askAt || world.Time < askAt - 1) { askAt = world.Time + 0.5f; asked = Core.Play.Lead.Nearest(world, hero, Run.Wanted, out askX, out askZ); }
            if (asked) { x = askX; z = askZ; } else { lead.Step(world, hero); if (!lead.On) return; x = lead.X; z = lead.Z; kind = HudState.MarkKind.Food; word = lead.What + "  "; } }
        }
        float dx = x - hero.X, dz = z - hero.Z, d = MathF.Sqrt(dx * dx + dz * dz); bool indoors = Run.Hospital is { Seen: true }; if (d < (indoors ? 2 + 2 * hero.R : MathF.Min(14 + 3 * hero.R, 2 + 10 * hero.R))) return;
        var at = new Vector3(x, MathF.Max(0, world.Island.HeightAt(x, z)) + (indoors ? 2.4f : 5), z); var size = GetViewport().GetVisibleRect().Size; bool behind = chase.IsPositionBehind(at); var q = behind ? Vector2.Zero : chase.UnprojectPosition(at) / size; var l = chase.GlobalTransform.AffineInverse() * at; marks.Add(new() { Kind = kind, X = q.X, Y = q.Y, Off = behind || q.X < 0 || q.X > 1 || q.Y < 0 || q.Y > 1, Angle = behind ? Mathf.Atan2(MathF.Max(0.2f, MathF.Abs(l.Y)), l.X) : Mathf.Atan2(-l.Y, l.X), Species = "deepmaw", Text = word + UiSettings.Length(MathF.Round(d / 5) * 5) });
    }
    readonly Core.Play.Lead lead = new(); float lookAt, askAt, askX, askZ; bool asked;
    /// <summary>What the player has done, so that a hint goes when it has been followed (as in Ui/GameLink.cs).</summary>
    void Lessons()
    {
        var c = ui.Hud.Coach; if (world.Time > lookAt || world.Time < lookAt - 1) { lookAt = world.Time + 0.5f; (c.FoodNear, c.BigNear) = Core.Play.Lead.Around(world, hero); } c.Space = world.Isles?.Skies is { Out: true }; c.Busy = !Run.Playing; c.Chased = Run.Police is { Level: > 0, Eyes: true }; ui.Hud.S.Chased = c.Chased; ui.Hud.S.Friends = Linked != null; if (x0 > 1e8f) { x0 = hero.X; z0 = hero.Z; yaw0 = chase.Yaw; } c.Swimming = world.Isles?.Skies is not { Out: true } && hero.Depth > 1.3f * hero.R && (Chapter.N > 1 || hero.Eaten >= 12); /* a hatchling learns to walk, look and eat before it learns to dive */ c.Under = hero.Sunk > 0.4f * hero.R; if (hero.Air && c.Swimming) c.Leapt = true; for (int i = 0; i < 5; i++) if (hero.Powers.Cooldown((Power)i) > 0 || hero.Powers.Active((Power)i)) c.Used = true;
        c.Did.Eaten = hero.Eaten; c.Did.Walked += Mathf.Sqrt((hero.X - x0) * (hero.X - x0) + (hero.Z - z0) * (hero.Z - z0)) / Math.Max(0.1f, hero.R); x0 = hero.X; z0 = hero.Z; c.Did.Turned += Math.Abs(Mathf.AngleDifference(yaw0, chase.Yaw)); yaw0 = chase.Yaw; if (Input.IsActionJustPressed("bite")) c.Did.Bites++;
    }
    readonly BelowSign below = new(); float x0 = 1e9f, z0, yaw0;
    void Powers() { var hero = Me; for (int i = 0; i < 5; i++) { var q = (Power)i; var P = hero.Powers; var h = ui.Hud.S.Powers[i]; h.Level = P.Level(q); h.Have = P.Have(q); h.Need = P.Need(q); h.NeedHeight = P.NeedR(q, hero.R) * Growth.ModelHeight; h.Cooldown = P.Cooldown(q); h.CooldownMax = P.CooldownMax(q); h.Active = P.Active(q); if (q == Power.Ray && world.Fights?[hero.Id] is { } me) { h.Heat = me.Heat; if (me.HeatLock > 0) { h.Cooldown = me.HeatLock; h.CooldownMax = Core.Combat.Tuning.RayLock; } } } }
    float notice; int struck, rammed; bool over; ImageTexture map; Image plain; Vector3 drawn = new(1e9f, 0, 0);
    /// <summary>The circle the police search, on the map: red while they see the hero, amber while they look, gone when they have lost it.</summary>
    void Circle()
    {
        if (Run.Police == null) return; var P = Run.Police; float r = P.Level > 0 ? P.AreaR : 0; var now = new Vector3(P.Lx + (P.Eyes ? 0.5f : 0), r, P.Lz); if (now.DistanceTo(drawn) < 3) return; drawn = now; plain ??= map.GetImage(); using var im = (Image)plain.Duplicate(); float wide = world.Island.R0 * 2.84f, n = im.GetWidth(), k = n / wide; var c = P.Eyes ? new Color(1, 0.25f, 0.18f) : new Color(1, 0.78f, 0.25f);
        float x0 = (P.Lx / wide + 0.5f) * n, y0 = (P.Lz / wide + 0.5f) * n, q = r * k; if (q > 0) for (int j = (int)(y0 - q - 2); j <= y0 + q + 2; j++) for (int i = (int)(x0 - q - 2); i <= x0 + q + 2; i++) { if (i < 0 || j < 0 || i >= n || j >= n) continue; float d = MathF.Sqrt((i - x0) * (i - x0) + (j - y0) * (j - y0)), a = d < q ? 0.28f : 0; a = MathF.Max(a, 1 - MathF.Abs(d - q) / 1.6f); if (a > 0) im.SetPixel(i, j, im.GetPixel(i, j).Lerp(c, MathF.Min(1, a))); }
        map.Update(im);
    }
    async void Shoot()
    {
        var (s, at) = marks.Dequeue(); string f = $"{dir}/{Chapter.Id}_{s}_{at.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture)}.png"; settle = 1000000; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(f);
        GD.Print($"SHOT {f} {2.3f * hero.R:F2} m, {Run.Act}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); settle = 0; if (marks.Count == 0) QuitGuard.Now(GetTree());
    }
}
