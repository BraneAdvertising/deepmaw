using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Progress; using Deepmaw.Core.Story; using Deepmaw.Progress; using Deepmaw.Ui; using Godot;
namespace Deepmaw.Story;

/// <summary>
/// A chapter on the screen: moves core/Story/StoryRun.cs, draws the world round it, films its scenes and speaks its lines. Alone as demo/story.tscn: SPACE goes on, R tries again after a defeat, ENTER opens the next chapter.
/// --chapter=beach   --bot a test player plays   --level=Hard   --seen without the newsreel
/// Pictures: --shots=DIR --marks=newsreel:3,opening:2,play:20,lifeguard:1.5,closing:4   (scene:second of it; play:second of play), each saved as DIR/scene_second.png
/// </summary>
public partial class StoryGame : Node3D
{
    public Chapter Chapter; public Checkpoint From;
    public StoryRun Run { get; private set; } World world; Monster hero; readonly Clock clock = new(); VoiceBox voice; FilmView film; UiRoot ui; ChaseCamera chase; Camera3D lens; Controls controls; KaijuView body; ShoreView shore; SeaView sea; UnderWater under; ReelStage reel; Node3D deep; Godot.Environment dark; StoryPilot bot; Stage stage; HeroLight own; PoliceView police; GullView gulls; int falls; Sounds.SoundView sound; float hour; bool deepNow; static Voice lines;
    string dir; readonly Queue<(string scene, float at)> marks = new(); int settle; readonly RandomNumberGenerator rnd = new();

    public override void _Ready()
    {
        var began = System.Diagnostics.Stopwatch.StartNew(); dir = Main.Arg("shots"); if (dir != null) { UiSettings.Path = "user://no_settings.cfg"; foreach (var m in Main.Arg("marks", "play:1").Split(',')) { var p = m.Split(':'); marks.Enqueue((p[0], float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture))); } }
        if (Main.Arg("size") is string z && z.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        lines ??= VoiceBox.Lines(); var save = dir != null || Main.Arg("bot") != null ? new Profile() : Keep.Now; if (Main.Arg("seen") != null) save.SeenIntro = true; if (Enum.TryParse<Level>(Main.Arg("level"), out var lv)) save.StoryLevel = lv;
        Chapter ??= StoryMap.Find(Main.Arg("chapter")) ?? StoryMap.Current(save); if (!Chapter.Ready) Chapter = StoryMap.Chapters.Last(c => c.Ready); if (dir == null) From ??= save.Check?.Chapter == Chapter.Id ? save.Check : null;
        hour = Chapter.Light switch { "sunset" => 17.6f, "night" => 21, _ => 14 }; world = new World(new MatchSetup { Seed = (uint)Main.ArgF("seed", 7), Hour = hour }); Populate.Town(world, false); Run = new StoryRun(world, Chapter, save, lines, From, true, Keys); hero = Run.Hero;
        AddChild(new Quality()); AddChild(stage = new Stage(world, hour, Chapter.Id == "wanted" ? "rain" : "clear")); AddChild(sea = new SeaView(world.Island, world.Sea)); stage.Splash.Sea = sea; AddChild(under = new UnderWater()); under.Light(stage.Look.SunDir, stage.Look.Day); if (Chapter.Light == "night") AddChild(own = new HeroLight());
        AddChild(shore = new ShoreView(world, Run.Shore)); if (Run.Police != null) AddChild(police = new PoliceView(world, Run.Police)); AddChild(body = new KaijuView(hero, world)); if (own == null) Look.Edge(body); /* night chapters have a lamp of their own for it */ if (Chapter.N <= 2) AddChild(gulls = new GullView(world.Island, body)); AddChild(chase = new ChaseCamera(hero) { Ground = world.Island }); AddChild(controls = new Controls(chase)); AddChild(lens = new Camera3D { Near = 0.05f, Far = 12000 });
        if (Chapter.N == 1 && Run.Scene?.Scene.Id == "newsreel") { AddChild(reel = new ReelStage(Run.Places)); reel.Sun(stage.Look.SunDir); } Deep(); AddChild(voice = new VoiceBox()); if (dir == null) AddChild(sound = new Sounds.SoundView(world, hero) { Sky = stage.Look, Police = Run.Police }); AddChild(film = new FilmView()); ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = dir == null && Main.Arg("size") == null; AddChild(ui); ui.ShowPlay(); ui.Restarted += () => Open(Chapter, null); ui.ToTitle += () => GetTree().ChangeSceneToFile("res://game/start.tscn");
        if (dir == null) Warm();
        if (Main.Arg("bot") != null || dir != null) bot = new StoryPilot(Run, Main.ArgF("skill", 0.6f), world.Setup.Seed); GD.Print($"READY {began.ElapsedMilliseconds} ms, chapter {Chapter.N}, {world.Food.Count} things, card {RenderingServer.GetVideoAdapterName()}");
    }
    /// <summary>Everything is drawn once behind black before the first scene: the world at the levels of quality, then what only the story has.</summary>
    async void Warm()
    {
        var began = System.Diagnostics.Stopwatch.StartNew(); warming = true; film.Fade(1, 0); film.Step(0, false, ""); ui.Hud.Visible = false; await stage.Warm(chase, hero, () => { sea.Follow(chase.GlobalPosition, 0); under.Follow(chase.GlobalPosition, 0, world.Island.HeightAt(chase.GlobalPosition.X, chase.GlobalPosition.Z), 0); }); if (!IsInsideTree()) return;
        var back = chase.GlobalTransform; var P = Run.Places; film.Film = true; film.Step(0, true, ""); film.Fade(1, 0); reel?.Step(0.01f); police?.Draw(0); own?.Follow(body.Position, 0, hero.R, back.Origin); body.Draw(1, 0); shore.Draw(Of(P.Home), 0); gulls?.Draw(0, back.Origin, true); sea.Follow(Of(P.Device), 0);
        foreach (var (eye, look) in new[] { (Of(P.Device - 330 * P.Out) + Vector3.Up * 40, Of(P.Device) + Vector3.Up * 60), (Of(P.Home + 4 * P.Out) + Vector3.Up * 3, Of(P.Home - 30 * P.Out)), (Of(P.Deep) + new Vector3(8, 3, 0) * hero.R, Of(P.Deep)) }) { deep.Visible = eye.Y < -10; chase.LookAtFromPosition(eye, look); for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        deep.Visible = false; film.Film = false; chase.GlobalTransform = back; warming = false; ui.Hud.Visible = true; GD.Print($"WARM {began.ElapsedMilliseconds} ms");
    }
    bool warming;
    static readonly string[] Heat = { "calm", "reported", "searching", "pursuit", "manhunt", "lockdown" };
    static string Keys(string s) => s.StartsWith("{length ") && s.EndsWith("}") && double.TryParse(s[8..^1], System.Globalization.CultureInfo.InvariantCulture, out var m) ? UiSettings.Length((float)m) : s.Replace("{dive}", UiSettings.Label("dive")).Replace("{atomic}", UiSettings.Label("atomic"));
    /// <summary>Four miles down: black water, dust that sinks, and the lure.</summary>
    void Deep()
    {
        dark = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.002f, 0.008f, 0.014f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.10f, 0.3f, 0.42f), AmbientLightEnergy = 0.12f, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true, GlowIntensity = 1.1f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.25f, FogLightColor = new Color(0.004f, 0.02f, 0.03f) };
        var p = Run.Places.Deep; float R = hero.R; AddChild(deep = new Node3D { Position = new Vector3(p.X, p.Y, p.Z), Visible = false }); var r = new Rng(3); var dust = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new SphereMesh { Radius = 0.012f * R, Height = 0.024f * R, RadialSegments = 6, Rings = 3 }, InstanceCount = 700 };
        for (int i = 0; i < 700; i++) dust.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * r.Range(0.4f, 1.6f)), new Vector3(r.Range(-13, 13), r.Range(-3, 9), r.Range(-13, 13)) * R)); deep.AddChild(new MultiMeshInstance3D { Multimesh = dust, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.7f, 0.75f), Roughness = 1 } });
        float yaw = MathF.Atan2(-Run.Places.Out.X, -Run.Places.Out.Z); var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); deep.AddChild(new OmniLight3D { Position = (f * 1.5f + Vector3.Up * 2.35f) * R, LightColor = new Color(0.45f, 0.95f, 1), LightEnergy = 2.2f, OmniRange = 11 * R, OmniAttenuation = 1.3f, ShadowEnabled = true }); deep.AddChild(new OmniLight3D { Position = (f * -2.5f + Vector3.Up * 3.5f) * R, LightColor = new Color(0.1f, 0.35f, 0.6f), LightEnergy = 0.7f, OmniRange = 9 * R });
    }
    void Open(Chapter c, Checkpoint from) { Input.MouseMode = Input.MouseModeEnum.Captured; var n = new StoryGame { Chapter = c, From = from, Name = "Story" }; GetParent().AddChild(n); QueueFree(); }

    public override void _Input(InputEvent e)
    {
        if (e is not (InputEventKey { Pressed: true, Echo: false } or InputEventJoypadButton { Pressed: true })) return; bool go = e.IsActionPressed("jump") || e.IsActionPressed("ui_accept");
        if (Run.Scene != null && go) { Run.Skip(); voice.Hush(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Process(double delta)
    {
        if (warming) return;
        float dt = dir != null ? 1 / 30f : (float)delta; if (dir != null) { if (settle > 0) { if (--settle == 0) Shoot(); return; } if (marks.Count == 0) return; while (!Due()) Tick(dt, true); settle = 4; }
        Tick(dt, false);
    }
    bool Due() { var (s, at) = marks.Peek(); if (Run.Act is Act.Won or Act.Lost) return true; return s == "play" ? Run.Playing && Run.Seconds >= at : Run.Scene != null && Run.Scene.Scene.Id == s && Run.Scene.Total >= at; }
    void Tick(float dt, bool blind)
    {
        Run.Frame(dt); if (Run.Playing) { if (bot == null) hero.In = controls.Read(); } else if (bot == null) controls.Read(); clock.Scale = Run.Slow; int n = clock.Advance(dt); for (int i = 0; i < n; i++) { bot?.Step(world); world.Step(); police?.Apply(); sound?.Shots(); }
        stage.Apply(world.Events); chase.Apply(world.Events); if (sound != null) { sound.Apply(world.Events); sound.Talk = voice.Speaking; sound.Silent = reel != null; if (reel != null) sound.Reel(); } world.Events.Clear(); Obey();
        var S = Run.Scene; film.Step(dt, S != null, bot != null ? "" : UiSettings.Label("jump") + "  skip"); reel?.Step(dt * Run.Slow); if (reel != null) film.Flash = UiSettings.Flashing ? reel.Flash : MathF.Min(0.25f, reel.Flash); if (dir != null) ui.Subs._Process(dt); { float h = ui.Subs.OffsetBottom - ui.Subs.OffsetTop, low = S != null ? -film.Bar - 10 : -205; if (h > 1) { ui.Subs.OffsetBottom = low; ui.Subs.OffsetTop = low - h; } /* just above the lower bar */ } if (dir != null && Run.Playing && Run.Police != null) { float near = 60 * 60; foreach (var c in Run.Police.Fleet) foreach (var o in c.Crew) if (o.Food >= 0) { float ox = o.X - hero.X, oz = o.Z - hero.Z, q = ox * ox + oz * oz; if (q < near) { near = q; chase.Yaw = MathF.Atan2(ox, oz) + 0.25f; } } }   /* pictures look at the nearest officer */
        if (blind) { chase.Follow(1, dt); police?.Draw(dt); return; }
        var P = Run.Places; if (P.Sunk != deepNow) { deepNow = P.Sunk; deep.Visible = deepNow; stage.Visible = sea.Visible = shore.Visible = !deepNow; lens.Environment = deepNow ? dark : null; }
        body.Draw(clock.Blend, dt * Run.Slow); if (P.Sunk) { body.Position = Of(P.Deep); body.Rotation = new Vector3(0, P.HeroYaw, 0); } else body.Position -= Vector3.Up * 2.7f * hero.R * Run.Under;
        if (S != null) { var (e, l, fov) = Run.View(); var eye = Of(e); float far = eye.DistanceTo(Of(l)); if (Run.Scene.Shake > 0) eye += new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * Run.Scene.Shake * UiSettings.Shake * far * 0.12f * MathF.Exp(-0.3f * Run.Scene.T); lens.Fov = fov; lens.Near = Math.Clamp(0.02f * eye.DistanceTo(body.Position), 0.01f, 0.5f); lens.LookAtFromPosition(eye, Of(l)); if (!lens.Current) lens.MakeCurrent(); chase.Yaw = hero.Yaw; }
        else if (!chase.Current) chase.MakeCurrent(); chase.Follow(clock.Blend, dt); if (S == null && Run.Town != null) Indoors(); var at = GetViewport().GetCamera3D().GlobalPosition; gulls?.Draw(dt * Run.Slow, at, S?.Scene.Id == "gull"); shore.Clear(at, S != null && !deepNow ? hero : null, S?.Scene.Id == "lifeguard" && S.Index == 0 ? Run.Stander : -1); shore.Draw(at, dt * Run.Slow); sea.Body(hero, world.Monsters, dt * Run.Slow); sea.Follow(at, world.Time); if (deepNow) under.Visible = false; else under.Follow(at, world.Sea.Height(at.X, at.Z, world.Time), world.Island.HeightAt(at.X, at.Z), world.Sea.Gale); { var was = chase.GlobalTransform; float fov = chase.Fov; if (S != null) { chase.GlobalTransform = lens.GlobalTransform; chase.Fov = lens.Fov; } if (!deepNow) stage.Draw(clock.Blend, chase, hero, dt); chase.GlobalTransform = was; chase.Fov = fov; }   /* the stage draws for one camera: in a scene that is the lens */ police?.Draw(dt); own?.Follow(body.Position, hero.Yaw, hero.R, at); Panel();
    }
    /// <summary>The camera behind the hero stays out of the houses: as near as the first wall on its way, and back out slowly.</summary>
    void Indoors()
    {
        var a = body.Position + Vector3.Up * 1.35f * hero.R; var b = chase.Position; float l = a.DistanceTo(b), free = l; for (float d = 0.3f * hero.R; d < l; d += 0.25f) { var p = a.Lerp(b, d / l); if (Run.Town.Solid(p.X - 0.35f, p.Y, p.Z) || Run.Town.Solid(p.X + 0.35f, p.Y, p.Z) || Run.Town.Solid(p.X, p.Y, p.Z - 0.35f) || Run.Town.Solid(p.X, p.Y, p.Z + 0.35f)) { free = MathF.Max(1.1f * hero.R, d - 0.3f); break; } }
        room = free < room ? free : Mathf.MoveToward(room, free, 0.12f * MathF.Max(2, l)); if (room < l - 0.01f) chase.LookAtFromPosition(a.Lerp(b, room / l) + Vector3.Up * 0.25f * hero.R * (1 - room / l), a);
    }
    float room = 1e3f;

    static Vector3 Of(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
    void Obey()
    {
        foreach (var c in Run.Cues) switch (c.Kind)
            {
                case CueKind.Card: film.Card(c.Text, c.Sub, c.Dur); break; case CueKind.Fade: film.Fade(c.Value, c.Dur); break; case CueKind.Film: film.Film = c.Value > 0; break; case CueKind.Beep: voice.Beep(); break; case CueKind.Blast: reel?.Blast(); sound?.ReelBlast(); break;
                case CueKind.Stage: if (c.Value == 0 && reel != null) { reel.QueueFree(); reel = null; } break;
            }
        Run.Cues.Clear(); foreach (var s in Run.Spoken) { voice.Say(s.Line); ui.Say(s.Line.Who, s.Line.Caption, s.Secs); } Run.Spoken.Clear();
    }
    /// <summary>The goals in the interface's own panel, and the words at the end.</summary>
    void Panel()
    {
        ui.Hud.Visible = Run.Playing; var s = ui.Hud.S; s.Species = "deepmaw"; s.Name = "DEEPMAW"; s.HeightM = Growth.ModelHeight * hero.R; s.EatsUpToM = hero.MaxFood; s.Health = hero.Health; s.Mode = $"Chapter {Chapter.N}"; s.Clock = $"{(int)Run.Seconds / 60}:{(int)Run.Seconds % 60:00}"; s.Progress = $"{hero.Eaten:N0} things eaten"; s.GoalsTitle = $"CHAPTER {Chapter.N} · {Chapter.Title}"; s.Yaw = Mathf.Pi / 2 - chase.Yaw; s.Map = map ??= GameLink.Chart(world.Island); if (Run.Police != null) Circle(); float wide = world.Island.R0 * 2.84f; s.Dots.Clear(); s.Dots.Add(new() { X = hero.X / wide + 0.5f, Y = hero.Z / wide + 0.5f, Me = true, Species = "deepmaw" });
        if (Run.Shore.Falls != falls) { falls = Run.Shore.Falls; if (falls == Run.Rigour.Falls - 1 && Run.Playing) { s.Notice = "ONE MORE FALL AND IT IS OVER"; s.NoticeSub = "Eat to heal. Keep away from what is bigger than you."; notice = 4; } } if (notice > 0 && (notice -= 1 / 60f) <= 0) s.Notice = s.NoticeSub = "";
        while (s.Goals.Count < Run.GoalCount + (Chapter.Or != null ? 1 : 0)) s.Goals.Add(new()); if (Chapter.Or is { } or) { var o = s.Goals[Run.GoalCount]; o.Optional = true; o.Text = or.Text.Replace("{height}", UiSettings.Length((float)or.HeightM)); o.Count = $"{Math.Min(100, 100 * Growth.ModelHeight * hero.R / or.HeightM):0} %"; o.Done = Run.Outgrown; } if (Run.Police is { } pol) s.Progress = pol.Level == 0 ? "nobody is looking for you" : $"{Heat[pol.Level]}{(pol.Leaving ? " · they are losing you" : pol.Eyes ? " · seen" : "")}"; for (int i = 0; i < Run.GoalCount; i++) { var g = Chapter.Goals[i]; var o = s.Goals[i]; o.Done = Run.Met(i); o.Optional = g.Bonus; o.Text = g.Text.Replace("{height}", UiSettings.Length((float)Run.HeightOf(i))) + (g.Bonus ? " (bonus)" : ""); o.Count = g.Id == "shake" ? Run.Police.Clear ? "clear" : "wanted" : Run.HeightOf(i) > 0 ? $"{Run.Share(i) * 100:0} %" : $"{Math.Min(Run.Count(i), g.Count)}/{g.Count}"; }
        if (Run.Act == Core.Story.Act.Lost && !over) { over = true; End(); } else if (Run.Act == Core.Story.Act.Won && !over) { over = true; if (dir == null && bot == null) Keep.Save(); var next = StoryMap.After(Chapter); film.Fade(1, 0.2f); End(); }
    }
    /// <summary>The interface's end screen: what was reached and what can be done now.</summary>
    void End()
    {
        bool won = Run.Act == Core.Story.Act.Won; var next = StoryMap.After(Chapter); var check = Run.Profile.Check?.Chapter == Chapter.Id ? Run.Profile.Check : null; var r = new EndResult { Won = won, Title = won ? "Chapter complete" : "Chapter failed", Line = won ? Chapter.After : "You have fallen too often.", HeightM = Growth.ModelHeight * hero.PeakR, Eaten = hero.Eaten, Time = $"{(int)Run.Seconds / 60}:{(int)Run.Seconds % 60:00}", News = Run.Rewards == null ? "" : Words.Of(Run.Rewards) };
        for (int i = 0; i < Run.GoalCount; i++) r.Goals.Add((ui.Hud.S.Goals[i].Text, Run.Met(i))); (string, Action) Go(string t, Chapter c, Checkpoint from) => (t, () => Open(c, from)); var menu = ("Main menu", (Action)(() => GetTree().ChangeSceneToFile("res://game/start.tscn")));
        r.Buttons = won ? next is { Ready: true } ? new[] { Go($"Chapter {next.N}: {next.Title}", next, null), menu } : new[] { menu, Go("Play it again", Chapter, null) } : check != null ? new[] { Go("From the checkpoint", Chapter, check), ("From the start", () => { Run.Profile.Check = null; if (dir == null && bot == null) Keep.Save(); Open(Chapter, null); }), menu } : new[] { Go("Try again", Chapter, null), menu }; ui.ShowEnd(r);
    }
    float notice; bool over; ImageTexture map; Image plain; Vector3 drawn = new(1e9f, 0, 0);
    /// <summary>The circle the police search, on the map: red while they see the hero, amber while they look, gone when they have lost it.</summary>
    void Circle()
    {
        var P = Run.Police; float r = P.Level > 0 ? P.AreaR : 0; var now = new Vector3(P.Lx + (P.Eyes ? 0.5f : 0), r, P.Lz); if (now.DistanceTo(drawn) < 3) return; drawn = now; plain ??= map.GetImage(); var im = (Image)plain.Duplicate(); float wide = world.Island.R0 * 2.84f, n = im.GetWidth(), k = n / wide; var c = P.Eyes ? new Color(1, 0.25f, 0.18f) : new Color(1, 0.78f, 0.25f);
        float x0 = (P.Lx / wide + 0.5f) * n, y0 = (P.Lz / wide + 0.5f) * n, q = r * k; if (q > 0) for (int j = (int)(y0 - q - 2); j <= y0 + q + 2; j++) for (int i = (int)(x0 - q - 2); i <= x0 + q + 2; i++) { if (i < 0 || j < 0 || i >= n || j >= n) continue; float d = MathF.Sqrt((i - x0) * (i - x0) + (j - y0) * (j - y0)), a = d < q ? 0.28f : 0; a = MathF.Max(a, 1 - MathF.Abs(d - q) / 1.6f); if (a > 0) im.SetPixel(i, j, im.GetPixel(i, j).Lerp(c, MathF.Min(1, a))); }
        map.Update(im);
    }
    async void Shoot()
    {
        var (s, at) = marks.Dequeue(); string f = $"{dir}/{Chapter.Id}_{s}_{at.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}.png"; settle = 1000000; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(f);
        GD.Print($"SHOT {f} {2.3f * hero.R:F2} m, {Run.Act}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); settle = 0; if (marks.Count == 0) QuitGuard.Now(GetTree());
    }
}
