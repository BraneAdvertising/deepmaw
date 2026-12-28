using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>
/// SURVIVAL on the screen: runs core/Modes/Survival.cs, draws it, and turns the player's input into the person's wishes. Main.cs is for matches in which the player is a monster; this node stands in its place.
/// The town, its people and its traffic are the real ones (core/World/Populate.cs). The persons one plays and the parked cars are drawn with the crowd (game/Street/Guests.cs). STAND-IN: the helicopter.
/// For pictures: --mode=survival --shot=file.png --after=60 [--skill=0.6] [--hud]
/// </summary>
public partial class SurvivalGame : Node3D
{
    public MatchSetup Setup; public World World { get; private set; } public Survival Game { get; private set; } public Camera3D Eye { get; private set; } public Controls Controls { get; private set; } public float Yaw => aim.Yaw;
    /// <summary>Metres on foot, for the end screen.</summary>
    public float Walked => Me.Moved;
    /// <summary>Online (game/Net/OnlineGame.cs): world and rules are given and moved by the match, this node only draws and reads the keys. Mine: place of the own person in Game.People. Between: how far the picture is between two steps.</summary>
    public World Of; public Survival Linked; /* the maker with friends: its rules, why the host said no, and the monster this player is, or null */ public Maker Craft; public Func<(Refused, float)> Denied; public Func<Monster> Beast = () => null; /* hunted by a player: HuntView.cs */ public Func<int, float> Glow = _ => 0; public Func<int> Lock = () => -1; public Func<float> Spotted = () => 0; HuntView hunt; ShelterView shelter; public int Shelters => shelter?.Found ?? 0; /* where in the picture the sign of the nearest thing that hides may stand, beside the person */ public Vector2? HideSign(Rect2 person) => shelter?.Sign(Eye, person); /* how a person is called, by number */ public Func<int, string> Called = k => $"Player {k + 1}"; public Func<int> Mine; public Func<float> Between;
    public Person Me { get { int i = Mine?.Invoke() ?? 0; return i >= 0 && i < Game.People.Count ? Game.People[i] : Game.Person; } }
    /// <summary>Whom the camera follows: oneself, or, once one is out or away, a friend who is still down there.</summary>
    public Person Seen { get { var me = Me; if (me.Here) return me; foreach (var q in Game.People) if (q.Here) return q; return me; } }
    /// <summary>One on the screen.</summary>
    sealed class Figure { public Guest Body; public Label3D Name; public float Px, Py, Pz; }
    readonly List<Figure> figures = new();
    readonly Clock clock = new(); readonly List<(Monster m, KaijuView v)> views = new(); Town town; ChaseCamera aim; Stage stage; SeaView sea; UnderWater under; Node3D heli, rotor; MeshInstance3D flare; OmniLight3D lamp, flash; Runner runner; Sounds.SoundView sound; public Sounds.SoundView Sound => sound; public Fx Effects => stage.Fx; float stepAt; int rang; string shot; float shotAfter;
    /// <summary>The mode in which the person makes things (core/Modes/Maker); null in the other one. hand: plays it by itself, for pictures.</summary>
    public Maker Maker { get; private set; } /* how far the eye has gone back because she is on something, 0 to 1 */ float out_; MakerView made; MakerPanel panel; /// <summary>The end page stands now: nothing of the maker's own words behind it.</summary>
    /* the big words of the match stand in the middle: the maker's own lines wait */ public bool Hushed { set { if (panel != null) panel.Hushed = value; } }
    public void Hush() { if (panel != null) panel.Visible = false; } public bool Spelling => panel is { Spelling: true }; MakerPilot hand; bool Alone => runner != null || hand != null;
    /// <summary>--film=folder [--from=20 --after=40]: a picture every fifteenth of a second of the match.</summary>
    readonly string film = Main.Arg("film"); int frame;
    float over, flareLeft, alarmLeft, arm = 4.4f;

    static StandardMaterial3D Paint(string c, float rough = 0.8f, float glow = 0) => new() { AlbedoColor = new Color(c), Roughness = rough, EmissionEnabled = glow > 0, Emission = new Color(c), EmissionEnergyMultiplier = glow };
    static MeshInstance3D Part(Node3D to, Mesh m, Material mat, Vector3 at) { var p = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at }; to.AddChild(p); return p; }

    public override void _Ready()
    {
        shot = Main.Arg("shot"); shotAfter = Main.ArgF("after", 2); if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        if (Linked == null && Main.Arg("startr") != null) Setup.Rules.StartR = Main.ArgF("startr", 1.2f); /* --startr=14: for films of a big one */ if (Linked != null) { World = Of; Game = Linked; Maker = Craft; town = World.Town; shot = null; } else { World = new World(Setup); Populate.Town(World); town = World.Town; if (Setup.Rules.Makes) { Maker = new Maker(World, Setup.Rules); Game = Maker.Game; } else Game = new Survival(World, Setup.Rules, town); Game.Settle(town, Setup.Seed); } var p = Game.Person; if (Linked == null && (shot != null || Main.Arg("bot") != null || Main.Arg("film") != null)) { if (Maker == null) runner = new Runner(Game, Main.ArgF("skill", 0.6f), Setup.Seed); else if (walk) runner = new Runner(Game, Main.ArgF("skill", 0.6f), Setup.Seed); else hand = new MakerPilot(Maker, System.Enum.TryParse<Way>(Main.Arg("way") ?? "Inventor", true, out var way) ? way : Way.Inventor, Main.ArgF("skill", 0.6f), Setup.Seed, Main.Arg("word")); }
        AddChild(stage = new Stage(World, World.Setup.Hour)); AddChild(new Quality()); AddChild(sea = new SeaView(World.Island, World.Sea)); stage.Splash.Sea = sea; AddChild(under = new UnderWater()); Things(); Helicopter(); if (Maker != null) { stage.Fx.ByWord = true; AddChild(made = new MakerView { Maker = Maker, Fx = stage.Fx }); Maker.Seen = (d, t, w) => stage.Fx.Deed(d, t, w.Fire > 0, w.Current > 0, 0.6f * d.By.Thing.Size.Length); }
        foreach (var h in Game.Hunters) views.Add((h.M, Body(h.M)));
        aim = new ChaseCamera(Game.Hunters[0].M) { Yaw = MathF.Atan2(-p.X, -p.Z), Pitch = 0.12f, Near = 0.05f, Far = 6000 }; Eye = aim; AddChild(aim); aim.MakeCurrent(); if (Maker != null) { var over = new CanvasLayer { Layer = 6 }; AddChild(over); over.AddChild(panel = new MakerPanel { Maker = Maker, Me = () => Me, Eye = aim, Away = () => Beast() != null, Denied = Denied }); } if (Game.Hunted) { var over = new CanvasLayer { Layer = 0 }; AddChild(over); over.AddChild(hunt = new HuntView { Of = this }); } AddChild(Controls = new Controls(aim)); Keep(); if (shot == null) { AddChild(sound = new Sounds.SoundView(World, null) { Arm = 6, ListenerR = 0.35f, Sky = stage.Look, Birds = stage.Pets }); sound.Around.Survival = true; sound.Maker = Maker; sound.Hear(stage.Fx); }
        AddChild(shelter = new ShelterView()); if (shot == null) Warm();
    }
    /// <summary>True until every drawing program is there. Without this tour the first pictures stood still for them, and more came in the middle of the chase. The page over it is GameLink's.</summary>
    public bool Loading { get; private set; }
    async void Warm()
    {
        Loading = true; Safety.Loading(); var t = System.Diagnostics.Stopwatch.StartNew(); float light = lamp.LightEnergy; void Mine()
        {
            var e = aim.GlobalTransform; var at = e.Origin - e.Basis.Z * 16; heli.Position = at; shelter.Warm(at); panel?.Tour(at, e.Basis.X); flare.Position = at + e.Basis.X * 3; flare.Visible = true; lamp.Position = at + Vector3.Up * 3; flash.Position = at - e.Basis.X * 6 + Vector3.Up * 3; lamp.LightEnergy = flash.LightEnergy = 5; int k = 0; foreach (var (_, v) in views) { v.Visible = true; v.Position = at + e.Basis.X * (8 + 8 * k++); }
            sea.Follow(e.Origin, World.Time); under.Light(stage.Look.SunDir, stage.Look.Day); under.Follow(e.Origin, World.Sea.Height(e.Origin.X, e.Origin.Z, World.Time), World.Island.HeightAt(e.Origin.X, e.Origin.Z), World.Sea.Gale);
        }
        try { await Unveil.Show(this); await stage.Warm(aim, Game.Hunters[0].M, Mine); } catch (System.Exception e) { GD.PushWarning($"The tour before the match was cut short: {e.Message}"); } if (!IsInstanceValid(this) || !IsInsideTree()) return;   /* online the player may leave in the middle of it */
        panel?.Toured(); heli.Position = flare.Position = new Vector3(0, -400, 0); lamp.LightEnergy = light; flash.LightEnergy = 0; Loading = false; Safety.Clear(); GD.Print($"WARM {t.ElapsedMilliseconds} ms, {Log.Memory()}");
    }
    void Many(Mesh mesh, Material mat, List<Transform3D> at, Func<int, Color> tint) { if (at.Count == 0) return; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = at.Count }; for (int i = 0; i < at.Count; i++) { mm.SetInstanceTransform(i, at[i]); mm.SetInstanceColor(i, tint(i)); } AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat }); }
    void Things()
    {
        var lids = new List<Transform3D>(); int n = 0; foreach (var s in Game.Spots)
        {
            var at = new Vector3(s.X, World.Island.HeightAt(s.X, s.Z), s.Z); n++; if (s.Kind == SpotKind.Lid) { lids.Add(new Transform3D(new Basis(Vector3.Up, n), at)); continue; }
            /* the cars at the kerb are those of the street (game/Street/Guests.cs), empty and dark; the one with flares is an ambulance */ var g = new Guest { Kind = s.Kind == SpotKind.RescueCar ? 8 : new[] { 0, 3, 4, 0, 5, 3 }[n % 6], Own = n * 0.6180339f % 1, At = new Transform3D(new Basis(Vector3.Up, MathF.PI / 2), at + Vector3.Up * 0.02f) }; parked.Add((g, s.X, s.Z)); stage.Crowd?.OtherCars.Add(g);
        }
        Many(StreetShapes.Lid(), new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.35f, Roughness = 0.6f }, lids, _ => Colors.White);
        AddChild(flash = new OmniLight3D { LightColor = new Color(1, 0.55f, 0.1f), OmniRange = 22, LightEnergy = 0 }); AddChild(lamp = new OmniLight3D { LightColor = new Color(1, 0.25f, 0.12f), OmniRange = 38, LightEnergy = 0 }); flare = Part(this, new SphereMesh { Radius = 0.22f, Height = 0.44f }, Paint("ff5030", 1, 8), new Vector3(0, -400, 0));
    }
    readonly List<(Guest G, float X, float Z)> parked = new(); static readonly int[] Looks = { 9, 5, 2, 7 };   // figures of PeopleSet: runner, dress, hoodie, coat
    Figure Somebody(int no)
    {
        var g = new Figure { Body = new Guest { Kind = Looks[no & 3], Own = (0.37f + no * 0.29f) % 1 } }; stage.Crowd?.OtherPeople.Add(g.Body);
        if (Linked != null) { AddChild(g.Name = new Label3D { Text = Called(no), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = 0.0011f, FontSize = 40, OutlineSize = 12, NoDepthTest = true, Visible = false }); } return g;
    }
    void Helicopter()
    {
        AddChild(heli = new Node3D { Position = new Vector3(0, -400, 0) }); var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/army.gdshader") }; mat.SetShaderParameter("noise", new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, Noise = new FastNoiseLite { Seed = 8, Frequency = 0.03f } });
        Part(heli, ArmyView.Take("heli"), mat, Vector3.Zero); heli.AddChild(rotor = new Node3D { Position = new Vector3(0, 3.88f, -0.05f) }); Part(rotor, new PlaneMesh { Size = new Vector2(12.6f, 12.6f) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/rotor.gdshader") }, Vector3.Zero);
        beam = Part(heli, new CylinderMesh { TopRadius = 0.5f, BottomRadius = 1.4f, Height = 60, RadialSegments = 16, CapTop = false, CapBottom = false }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.6f, 1, 0.7f, 0.16f), CullMode = BaseMaterial3D.CullModeEnum.Disabled }, new Vector3(0, 33, 0)); beam.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>Before a step: where everybody was.</summary>
    public void Keep() { while (figures.Count < Game.People.Count) figures.Add(Somebody(figures.Count)); for (int i = 0; i < Game.People.Count; i++) { var p = Game.People[i]; var f = figures[i]; f.Px = p.X; f.Py = p.Y; f.Pz = p.Z; } }
        /* the ground under the person: every foot of a monster is a push of its own (core/Play/Quake.cs), with the ears of the sound: Arm and ListenerR as given to SoundView above */
    public override void _ExitTree() => Still();
    static void Still() => RenderingServer.GlobalShaderParameterSet(Names.Of("ground_ring"), new Vector4(0, 99, 5, 0.2f));
    readonly Core.Play.Quake quake = new(); public Core.Play.Quake Ground => quake; int foot = 1;
    void Feel() { var p = Seen; if (p == null) return; foreach (var e in World.Events) if (e.Kind == EventKind.Step && Game.Hunters.Exists(h => h.M.Id == e.Actor)) quake.Step(e.Size, MathF.Sqrt((e.X - p.X) * (e.X - p.X) + (e.Y - p.Y) * (e.Y - p.Y) + (e.Z - p.Z) * (e.Z - p.Z)), 6, 0.35f, foot = -foot); if (Main.Arg("quake") != null) foreach (var e in World.Events) if (e.Kind == EventKind.Step) GD.Print($"QUAKE {World.Time:F2} s R {e.Size:F1} at {Dist(e.X, e.Z, p.X, p.Z):F0} m: {Core.Play.Quake.Strength(e.Size, Dist(e.X, e.Z, p.X, p.Z)):F3} degrees, after {Core.Play.Quake.Arrives(e.Size, Dist(e.X, e.Z, p.X, p.Z), 6, 0.35f):F2} s"); }
    /* --wall=side with --creep, for pictures: the person begins a metre before the nearest house, on that side of it */ bool walled; void Walled() { if (walled || Main.Arg("wall") == null) return; walled = true; var p = Game.Person; if (!Game.Cover.House(p.X, p.Z, 150, out float hx, out float hz, out float half)) return; float a = Main.ArgF("wall", 0), s = MathF.Sin(a), c = MathF.Cos(a), r = 1.6f * half + 4; while (r > 0 && !Game.Cover.Solid(hx + s * r, World.Island.HeightAt(hx + s * r, hz + c * r) + 1, hz + c * r)) r -= 0.1f; r += 1; p.X = hx + s * r; p.Z = hz + c * r; aim.Yaw = MathF.Atan2(-s, -c) + 0.7f; }
    void Step() { Walled(); var p = Game.Person; if (p.Under > 0) p.WantUse = p.WantFlare = p.WantDive = false; Keep(); runner?.Step(World.Dt); hand?.Step(World.Dt); if (Main.Arg("creep") != null) { p.WantCrouch = true; p.WantSprint = p.WantDive = false; p.MoveX = MathF.Sin(Main.ArgF("creep", 0)); p.MoveZ = MathF.Cos(Main.ArgF("creep", 0)); }   /* --creep=way, for pictures: the test player never creeps */ World.Step(); }
    static float Dist(float ax, float az, float bx, float bz) => MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

    bool left; readonly float playFor = Main.ArgF("playfor", -1);
    /// <summary>The same words as in the other modes (Main.cs), so that the package's checks can tell a match that runs from one that hangs.</summary>
    void Tell() { if (playFor > 0 && World.Time >= playFor && !left) { left = true; GD.Print($"PLAYED {World.Time:F1} s of the match, survival"); QuitGuard.Now(GetTree()); } }
    double lastAt;
    public override void _Process(double delta)
    {
        if (Loading) { if (Linked != null) { Keep(); World.Events.Clear(); } return; }
        Tell(); float dt = (float)delta; var p = Me; var c = Controls.Read(); flareLeft = Survival.FlareTime - (Game.Elapsed - Game.FlareAt); alarmLeft = Survival.AlarmTime - (Game.Elapsed - Game.AlarmAt); if (flareLeft > 0) flare.Position = lamp.Position = new Vector3(Game.FlareX, World.Island.HeightAt(Game.FlareX, Game.FlareZ) + 0.5f, Game.FlareZ); if (alarmLeft > 0) flash.Position = new Vector3(Game.AlarmX, World.Island.HeightAt(Game.AlarmX, Game.AlarmZ) + 1.8f, Game.AlarmZ);
        if (Linked != null) { if (Main.Arg("say") != null && !Game.Waits) { frame++; Typed(); } bool still = Between == null; if (still) Keep(); stage.Apply(World.Events); Feel(); Hear(); World.Events.Clear(); Show(Between?.Invoke() ?? 1, dt); return; }
        if (panel != null && Main.Arg("wheel") != null) Wheeled();
        clock.Scale = panel is { Open: true } ? MakerPanel.Slow : Blink; if (panel is { Typing: true }) { p.WantUse = p.WantFlare = p.WantDive = false; } /* it runs on the way it was going */ else if (!Alone) { p.MoveX = c.MoveX; p.MoveZ = c.MoveZ; p.WantSprint = c.Run || Maker?.Doings.Riding(p.No) is { Steers: true } && Ui.UiSettings.Held("jump"); p.WantCrouch = Ui.UiSettings.Held("dive"); if (Maker != null) { p.AimYaw = aim.Yaw; p.AimPitch = -aim.Pitch; p.WantJump |= Hit("jump"); if (Maker.InHand(p) != null) p.WantThrow |= Hit("bite"); else p.WantDive |= Hit("bite"); } else p.WantDive |= Hit("jump") || Hit("bite"); p.WantUse |= Hit("sweep"); p.WantFlare |= Hit("atomic"); p.FlareYaw = aim.Yaw; if (panel is { Wheel: true }) p.WantUse = p.WantFlare = p.WantDive = p.WantThrow = p.WantJump = false; /* the buttons belong to the wheel */ }
        if (shot != null) while (World.Time < shotAfter - 0.2f && Game.Ending == Ending.None) { Step(); stage.Apply(World.Events); Feel(); World.Events.Clear(); }
        if (film != null) { if (Main.Arg("wishes") != null) Wished(); else if (Main.Arg("scene") != null) Played(); else Film(); return; }
        int n = shot != null ? clock.Advance(1 / 15.0) : clock.Advance(delta); Lap.Mark("input"); for (int i = 0; i < n; i++) Step(); Lap.Mark("rules"); stage.Apply(World.Events); Lap.Mark("events seen"); Feel(); Hear(); World.Events.Clear(); Lap.Mark("events heard"); Show(clock.Blend, dt); if (shot != null && (World.Time >= shotAfter || Game.Ending != Ending.None)) { if (Game.Ending != Ending.None) for (float last = Main.ArgF("last", 0); last > 0; last -= 1 / 15f) { Closing(1 / 15.0); Show(1, 1 / 15f); } /* a picture of the end */ shot = null; TakeShot(); }
    }
    readonly List<Species> kin = new(); KaijuView Body(Monster m) { var v = new KaijuView(m, World); AddChild(v); Look.Edge(v); CoreView.Dress(v, m.Species); while (kin.Count <= views.Count) kin.Add(m.Species); return v; }
    void Show(float blend, float dt)
    {
        if (Linked != null) for (int i = 0; i < views.Count; i++) if (views[i].m.Species != kin[i]) { /* a friend has chosen another monster in the lobby */ views[i].v.QueueFree(); kin[i] = views[i].m.Species; views[i] = (views[i].m, Body(views[i].m)); }
        var p = Seen;
        foreach (var (m, v) in views) { v.Visible = m.Alive; if (m.Alive) v.Draw(blend, dt); }
        if (Alone && Game.Hunters.Count > 0) { Hunterward(); }
        long cost = System.Diagnostics.Stopwatch.GetTimestamp(); Lap.Mark("monsters"); made?.Draw(blend, dt); Lap.Mark("things made"); double drawn = System.Diagnostics.Stopwatch.GetElapsedTime(cost).TotalMilliseconds; Draw(blend, dt); Lap.Mark("person and eye"); cost = System.Diagnostics.Stopwatch.GetTimestamp(); panel?.Draw(dt); Lap.Mark("panel"); double said = System.Diagnostics.Stopwatch.GetElapsedTime(cost).TotalMilliseconds; if (Maker != null && film != null && drawn + said > 4) GD.Print($"COST {World.Time:F1} s: things {drawn:F1} ms, line {said:F1} ms"); if (shutdown && !(Maker != null && !Game.Escaped && star == null)) Last(dt); sea.Body(Game.Hunters[0].M, World.Monsters, dt); sea.Follow(Eye.GlobalPosition, World.Time); { var e = Eye.GlobalPosition; under.Light(stage.Look.SunDir, stage.Look.Day); under.Follow(e, World.Sea.Height(e.X, e.Z, World.Time), World.Island.HeightAt(e.X, e.Z), World.Sea.Gale); } Lap.Mark("sea, under water"); stage.Draw(blend, aim, Game.Hunters[0].M, dt, new Vector4(p.X, p.Y + 1, p.Z, 0.6f));
    }
    bool busy; async void Film()
    {
        if (busy) return; busy = true; float from = Main.ArgF("from", 0); if (Main.Arg("drop") != null) { Staged(); if (frame == 0) { from = 0; for (int i = 0; i < 90; i++) { World.Step(); World.Events.Clear(); } } } while (World.Time < from && Game.Ending == Ending.None) { Step(); if (World.Time > from - 3) stage.Apply(World.Events); Feel(); World.Events.Clear(); }
        Typed(); if (walk && Game.Hunters.Count > 0) { var m = Game.Hunters[0].M; aim.Pitch = -0.105f + MathF.Atan2(2.6f - 1.3f * m.R, MathF.Max(4, Dist(m.X, m.Z, Game.Person.X, Game.Person.Z) + 3)); } int n = panel is { Open: true } ? frame % 5 < 4 ? 1 : 0 : 4; for (int i = 0; i < n; i++) { Step(); stage.Apply(World.Events); Feel(); World.Events.Clear(); } Show(1, n / 60f); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); DirAccess.MakeDirRecursiveAbsolute(film); if (DisplayServer.GetName() == "headless") frame++; /* a rehearsal: only the words of what happens */ else GetViewport().GetTexture().GetImage().SavePng($"{film}/{frame++:0000}.png"); busy = false;
        if (walk && Main.Arg("speed") != null) { var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); ulong I(RenderingServer.RenderingInfo i) => RenderingServer.GetRenderingInfo(i); ulong built = I(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + I(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + I(RenderingServer.RenderingInfo.PipelineCompilationsDraw) + I(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) + I(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization); double now = Time.GetTicksUsec() / 1000.0; GD.Print(FormattableString.Invariant($"SPEED {frame} at {World.Time:F2}: picture {now - lastAt:F0} ms, card {RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp):F0}, engine {RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp):F1}, calls {I(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {I(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, programs {built}, depot {Depot.Used * 16 / 1024} KB, typed '{Watch.Typed}', things {Maker?.All.Count}")); lastAt = now; }
        if (walk && frame % 30 == 1) { var h = Game.Hunters[0]; GD.Print($"AT {World.Time:F1} {h.State} {Dist(h.M.X, h.M.Z, Game.Person.X, Game.Person.Z):F0} m, sees {Game.Sees(h.M)}, nerve {Maker?.Moods[0].Nerve:F2}, charge {Maker?.Charge:F0}, things {Maker?.All.Count}, person speed {Game.Person.Speed:F1}"); } if (Maker != null) while (told < Maker.Deeds.Count) { var d = Maker.Deeds[told++]; GD.Print($"DEED {d.At:F1} {d.What} {d.Word} {d.Power:F2}, picture {frame}"); } if (World.Time >= Main.ArgF("after", 20) || Game.Ending != Ending.None) { GD.Print(Hitch.Told()); GD.Print($"FILM {frame} pictures, {World.Time:F1} s, {Game.Ending}"); QuitGuard.Now(GetTree()); }
    }
    /// <summary>--say=1.5:piano,8:oil: keys as a player presses them, a letter every other picture.</summary>
    string[] says; int saying; bool again; string word = ""; int letter;
    /* --wheel=go,click,esc,mid,pad,padb: the wheel of words with the events of real keys, one way after the other; says how many things each one made (headless: -- --mode=maker --wheel=go,click,esc,mid,pad,padb --playfor=60) */ string[] ways; int wayAt, waysT, had;
    void Wheeled()
    {
        ways ??= Main.Arg("wheel").Split(','); if (wayAt >= ways.Length) return; string way = ways[wayAt]; int t = waysT++; void Key_(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = on }); void Pad_(JoyButton b, bool on) => Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = on }); void Click(bool on) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = on }); void Move(float x) => Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(x, 0) }); void Stick(float x) => Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.RightX, AxisValue = x }); bool pad = way.StartsWith("pad"); void Open_(bool on) { if (pad) Pad_((JoyButton)Ui.UiSettings.PadOf("breath"), on); else Key_(Key.F, on); }
        if (t == 0) { hand = null; runner = null; Game.Person.Safe = 99; had = Maker.Count; Maker.Charge = Maker.Full; Open_(true); } if (t == 4) { if (pad) { Pad_(JoyButton.DpadUp, true); Pad_(JoyButton.DpadUp, false); Stick(1); } else if (way is "mid" or "esc") Move(60); else Key_(Key.Key1 + 2, true); } if (t == 6) { if (way == "mid") Move(-50); if (pad) Stick(0); else Key_(Key.Key1 + 2, false); }
        if (t == 60) GD.Print($"WHEEL {way}: open {panel.Wheel}, points at '{panel.Pointed}'"); if (t == 62) { if (way == "click") Click(true); if (way == "esc") Key_(Key.Escape, true); if (way == "padb") Pad_(JoyButton.B, true); if (way is "go" or "mid" or "pad") Open_(false); } if (t == 64) { if (way == "click") Click(false); if (way == "esc") Key_(Key.Escape, false); if (way == "padb") Pad_(JoyButton.B, false); } if (t == 70) GD.Print($"WHEEL {way}: closed {!panel.Wheel}"); if (t == 74) Open_(false);
        if (t == 200) { GD.Print($"WHEEL {way}: made {Maker.Count - had}, hands {(Maker.InHand(Me) != null ? "full" : "empty")}, paused {GetTree().Paused}"); wayAt++; waysT = 0; }
    }
    void Typed()
    {
        if (panel == null || Main.Arg("say") is not { } all) return; says ??= all.Split(','); static void Hit(Key k, long c) { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = down ? c : 0, Pressed = down }); }
        if (word.Length == 0) { if (saying >= says.Length) return; int cut = says[saying].IndexOf(':'); if (World.Time < float.Parse(says[saying][..cut], System.Globalization.CultureInfo.InvariantCulture)) return; word = says[saying++][(cut + 1)..].Replace('_', ' '); letter = -3; again = true; Hit(Key.T, 't'); return; }
        if (letter < 0) { letter++; return; } if (frame % 2 != 0) return; if (letter < word.Length) { Hit(Key.None, word[letter++]); return; } if (letter++ < word.Length + 4) return; Hit(Key.Enter, 0); word = "";
    }
    /// <summary>--walk: the test player walks and looks at the monster, the words of --say are typed: one scene without a cut.</summary>
    readonly bool walk = Main.Arg("walk") != null;
    float next = 2.5f; int drops;
    /// <summary>--drop=piano,oil [--every=5]: the same rules with the places set: the monster stands in the street 17 m before the person and comes; every few seconds the next word appears over its head, or before its feet if it is low. Not a match somebody played.</summary>
    void Staged()
    {
        hand = null; var p = Game.Person; if (Main.Arg("say") != null) p.MoveX = p.MoveZ = 0; var h = Game.Hunters[0]; var m = h.M; p.Safe = 9; void Back() { m.X = m.PrevX = p.X + 24; m.Z = m.PrevZ = p.Z; m.Y = m.PrevY = World.Island.HeightAt(m.X, m.Z); m.Yaw = m.PrevYaw = -MathF.PI / 2; } if (h.State is Hunt.Feed or Hunt.Search or Hunt.Lured or Hunt.Stare && m.Downed <= 0 && drops < 99) { h.State = Hunt.Chase; h.T = 20; } h.X = p.X; h.Z = p.Z; h.SeenAt = Game.Elapsed; h.BlindTill = 0; aim.Pitch = 0.105f * -1 + MathF.Atan2(2.6f - 1.3f * m.R, MathF.Max(4, Dist(m.X, m.Z, p.X, p.Z) + 3)); Hunterward(); if (frame == 0) { Game.Elapsed = 30; p.Z -= 4.5f; p.X -= 4; Back(); next += World.Time + 1.5f; } if (again) { again = false; Back(); World.Fights[m.Id].Down = World.Fights[m.Id].Stun = 0; Maker.Moods[0].Stuck = 0; foreach (var q in Maker.All) if (q.Body.Piece) q.Body.Gone = true; } if (World.Time < next) return;
        var l = Main.Arg("drop").Split(','); if (drops >= l.Length || l[drops] == "none") return; if (drops > 0) { foreach (var q in Maker.All) q.Body.Gone = true; Back(); m.Downed = 0; } string word = l[drops++].Replace('_', ' '); next = World.Time + Main.ArgF("every", 6); Maker.Charge = Maker.Full; var s = Sense.Of(Maker.Meant(word).Make(1)); bool low = s.Low; float ux = MathF.Sin(m.Yaw), uz = MathF.Cos(m.Yaw), on = low ? 1.6f * m.R + 2 : 0; var r = Maker.Make(p, word, m.X + m.Vx * 0.6f + ux * on, low ? m.Y : m.Y + Growth.ModelHeight * m.R + 6, m.Z + m.Vz * 0.6f + uz * on, m.Yaw, out _); GD.Print($"MADE {word}: {r}, picture {frame}");
    }
    /// <summary>--wishes=file: one request after another (a line each, up to a tab) stands in the street before the person, the monster waits far down the road; a picture of each after some seconds, numbered by its line.</summary>
    string[] wishes; int wish, shown_ = -1; float hx, hz;
    async void Wished()
    {
        if (busy) return; busy = true; wishes ??= System.IO.File.ReadAllLines(Main.Arg("wishes")); int frames = (int)Main.ArgF("frames", 18); var p = Game.Person; var h = Game.Hunters[0]; var m = h.M; runner = null; hand = null; if (hx == 0) { p.Z -= 4.5f; hx = p.X; hz = p.Z; for (int i = 0; i < 60; i++) { World.Step(); World.Events.Clear(); } }
        if (wish >= wishes.Length) { GD.Print("WISHES done"); QuitGuard.Now(GetTree()); return; }
        p.X = hx; p.Z = hz; p.MoveX = p.MoveZ = 0; if (shown_ != wish) { shown_ = wish; frame = 0; foreach (var q in Maker.All) q.Body.Gone = true; Keep(); World.Step(); World.Events.Clear(); Maker.Charge = 999; string w = wishes[wish].Split('\t')[0]; var t = Plan.Of(w, Maker.Seed).Thing; float far = 3.4f + 0.75f * (t?.Size.Length ?? 1); var r = Maker.Make(p, w, hx + far, p.Y, hz + 1.2f + 0.3f * (t?.Size.X ?? 1), MathF.PI / 2 + 0.6f + MathF.PI, out _); GD.Print($"WISH {wish} {w}: {r}"); }
        for (int i = 0; i < 9; i++) { p.X = hx; p.Z = hz; p.Safe = 9; m.X = m.PrevX = hx + 95; m.Z = m.PrevZ = hz; Keep(); World.Step(); stage.Apply(World.Events); World.Events.Clear(); } Game.Elapsed = 5; frame++; aim.Yaw = MathF.PI / 2; aim.Pitch = 0.02f; Show(1, 0.15f);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); if (frame >= frames) { DirAccess.MakeDirRecursiveAbsolute(film); GetViewport().GetTexture().GetImage().SavePng($"{film}/{wish:0000}.png"); wish++; } busy = false;
    }
    /// <summary>--scene="word,word": one take without a cut, the same as `ModesTest scene` plays without pictures. --skip: so many frames go by unseen.</summary>
    Scene scene; string[] lines; int still; /* how high the hips are over the soles of somebody who sits */ const float Hips = 0.46f;
    async void Played()
    {
        if (busy) return; busy = true; lines ??= Main.Arg("scene").Split(','); scene ??= Main.Arg("friends") is { } many ? new Rides(Maker, lines, int.Parse(many)) : new Scene(Maker, lines); runner = null; hand = null; int skip = (int)Main.ArgF("skip", 0), steps = 0; do
        {
            int was = scene.Next; steps = 0; scene.Frame(() => { Keep(); World.Step(); stage.Apply(World.Events); Feel(); World.Events.Clear(); steps++; }, out var made); frame++; panel.Direct(scene.Open, scene.Text, scene.Place, scene.Next > was ? lines[was] : null);
        } while (frame < skip && Game.Ending == Ending.None);
        var m = Game.Hunters[0].M; float want = MathF.Atan2(m.X - Game.Person.X, m.Z - Game.Person.Z), tip = -0.105f + MathF.Atan2(2.6f - 1.3f * m.R + Game.Person.Y - m.Y, MathF.Max(4, Dist(m.X, m.Z, Game.Person.X, Game.Person.Z) + 3)); if (scene.Look is { } to) { want = MathF.Atan2(to.X - Game.Person.X, to.Z - Game.Person.Z); tip = -0.105f + MathF.Atan2(Game.Person.Y + 2 - to.Y, MathF.Max(4, Dist(to.X, to.Z, Game.Person.X, Game.Person.Z) + 3)); } tip = Math.Clamp(tip, -0.5f, 0.55f); if (Main.Arg("runs") != null && !scene.Open) { /* --runs: for pictures, the eye of a player who looks where she runs, not at the monster */ if (Game.Person.Speed > 0.5f) want = MathF.Atan2(Game.Person.Vx, Game.Person.Vz); else want = aim.Yaw; tip = 0.05f; } if (Maker.Doings.Riding(Game.Person.No) is { Steers: true } wheel) { want = MathF.Atan2(wheel.On.Turn.Ahead.X, wheel.On.Turn.Ahead.Z); tip = 0.17f; } bool first = frame <= skip + 1; aim.Yaw += Num.AngDiff(aim.Yaw, want) * (first ? 1 : 0.12f); aim.Pitch += (tip - aim.Pitch) * (first ? 1 : 0.12f); if (Game.Ending != Ending.None) still++; Show(1, still > 0 ? 1 / 15f : steps / 60f);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); DirAccess.MakeDirRecursiveAbsolute(film); GetViewport().GetTexture().GetImage().SavePng($"{film}/{frame - skip:0000}.png"); while (told < Maker.Deeds.Count) { var d = Maker.Deeds[told++]; GD.Print($"DEED {d.What} {d.Word} {d.Power:F2}, picture {frame - skip}"); } busy = false; if (frame >= Main.ArgF("frames", 450) + skip || still > 30) { GD.Print($"FILM {frame - skip} pictures, {World.Time:F1} s, {Game.Ending}"); QuitGuard.Now(GetTree()); }
    }
    int told; double closing; KaijuView star; Monster killer; MeshInstance3D beam; Vector3 eye0; bool shutdown;
    /// <summary>The night has ended: one sees by whom, or the helicopter climbs away. False: that is over, or a key was pressed.</summary>
    public bool Closing(double dt)
    {
        if (!shutdown) { shutdown = true; eye0 = Eye.Position; if (Game.Ending == Ending.Lost) for (int i = Game.Notices.Count - 1; i >= 0 && star == null; i--) if (Game.Notices[i] is { What: News.Swallowed } n) foreach (var (m, v) in views) if (m.Id == n.Who) { star = v; killer = m; v.Cried = q => sound?.Roar(q); } if (star == null && Game.Ending == Ending.Lost) return false; sound?.Closes(killer, Game.Ending != Ending.Lost, killer != null); }
        closing += dt; if (star != null && closing - dt < 0.7 && closing >= 0.7) star.Finale(true); return closing < (star != null ? 3.6 : Maker != null && !Game.Escaped ? 2.6 : 4) && !(closing > 0.8 && (Hit("ui_accept") || Hit("jump")));
    }
    float look0 = float.NaN; static readonly float[] Sides = { 0.5f, -0.5f, 0.2f, 0.85f, -0.85f, 1.25f, -1.25f, 1.7f, -1.7f };
    /// <summary>From which side nothing stands between the camera and the monster: lamp posts, traffic lights, trees, vans, houses.</summary>
    float Clear()
    {
        float best = 0.5f, least = 1e9f, r = killer.R; Span<int> near = stackalloc int[128]; int n = World.Food.Near(killer.X, killer.Z, 7 * r + 6, near); var F = World.Food;
        foreach (float a in Sides)
        {
            float bad = 0.15f * MathF.Abs(a), sn = MathF.Sin(killer.Yaw + a), cs = MathF.Cos(killer.Yaw + a); for (int i = 0; i < n; i++) { int k = near[i]; var kind = (FoodKind)F.Kind[k]; if (kind is not (FoodKind.Lamp or FoodKind.Tree or FoodKind.Truck)) continue; float x = F.X[k] - killer.X, z = F.Z[k] - killer.Z, on = x * sn + z * cs, off = MathF.Abs(x * cs - z * sn); if (on > 0.8f * r && on < 5.6f * r && off < 0.35f * on / 5.2f * r + (kind == FoodKind.Lamp ? 1.2f : 0.5f * F.Size[k])) bad += 1 + on / (5.2f * r); }
            for (float d = 1.4f; d < 5.3f; d += 0.4f) if (Shut(new Vector3(killer.X + sn * d * r, killer.Y + 1.2f * r, killer.Z + cs * d * r))) bad += 2; if (bad < least) { least = bad; best = a; }
        }
        return best;
    }
    /// <summary>The last look: the camera draws back before the monster that did it, or follows the helicopter.</summary>
    void Last(float dt)
    {
        float k = Num.Smooth(0, 1, (float)closing / 1.6f); if (star == null)
        {
            float t = (float)closing, g = World.Island.HeightAt(Game.LandX, Game.LandZ); beam.Visible = false; float turn = MathF.Atan2(eye0.X - Game.LandX, eye0.Z - Game.LandZ); var land = new Vector3(Game.LandX, g, Game.LandZ); var fly = new Vector3(MathF.Sin(turn + 2.2f), 0, MathF.Cos(turn + 2.2f)); heli.Basis = new Basis(Vector3.Up, turn + 2.2f) * new Basis(Vector3.Right, 0.16f * Num.Smooth(0.6f, 2, t)); heli.Position = land + Vector3.Up * 1.5f * t * t + fly * 1.1f * MathF.Max(0, t - 0.5f) * MathF.Max(0, t - 0.5f);
            var from = land + new Vector3(MathF.Sin(turn) * 15, 2.2f, MathF.Cos(turn) * 15); for (int i = 0; i < 6 && Shut(from); i++) { turn += 0.7f; from = land + new Vector3(MathF.Sin(turn) * 15, 2.2f, MathF.Cos(turn) * 15); } from.Y = MathF.Max(from.Y, World.Island.HeightAt(from.X, from.Z) + 1.2f); Eye.Position = from; /* a cut: on the way it would pass through the machine */ Eye.LookAt(heli.Position + Vector3.Up * 1.8f); return;
        }
        float r = killer.R; if (float.IsNaN(look0)) look0 = Clear(); float yaw = killer.Yaw + look0; var o = star.Position; var to = o + new Vector3(MathF.Sin(yaw) * 5.2f, 1.1f, MathF.Cos(yaw) * 5.2f) * r; to.Y = MathF.Max(to.Y, World.Island.HeightAt(to.X, to.Z) + 0.6f); for (int i = 0; i < 6 && Shut(to); i++) to = to.Lerp(o + Vector3.Up * 2.4f * r, 0.2f); var at = eye0.Lerp(to, k); at.Y = MathF.Max(at.Y, World.Island.HeightAt(at.X, at.Z) + 0.5f); Eye.Position = at; Eye.LookAt(o + Vector3.Up * 1.5f * r);
    }
    /// <summary>What the person hears besides the monsters: own steps, the flare, a car that rings, the helicopter; and how near the hunters are.</summary>
    void Hear()
    {
        if (sound == null) return; sound.Apply(World.Events); var p = Seen; var at = new Vector3(p.X, p.Y, p.Z); float danger = 0; bool boss = false;
        foreach (var h in Game.Hunters) { if (!h.M.Alive) continue; float d = Dist(h.M.X, h.M.Z, p.X, p.Z), k = h.State is Hunt.Chase ? 1 : h.State is Hunt.Search or Hunt.Stare ? 0.7f : 0.35f; danger = MathF.Max(danger, k * (1 - Num.Smooth(20, 160, d))); boss |= h.State == Hunt.Chase && d < 70; }
        sound.Around.Danger = danger; sound.Around.Boss = boss;
        bool after = false; float nearest = 1e9f; foreach (var h in Game.Hunters) { if (!h.M.Alive) continue; bool me = h.State == Hunt.Chase && h.Prey == p.No; float d = Dist(h.M.X, h.M.Z, p.X, p.Z) - 0.5f * h.M.R; if (me || !after) nearest = me && !after ? d : MathF.Min(nearest, d); after |= me; } bool lives = p.Alive && !p.Down && !p.Aboard; if (Beast() is { } mine) { /* plays the monster: no heart, no steps of a person; who is seen is heard */ int best = -1; for (int i = 0; i < Game.People.Count && i < 4; i++) if (Glow(i) > 0 && (best < 0 || Glow(i) > Glow(best))) best = i; if (Game.Hunted) sound.Hunts(best < 0 ? 0 : Glow(best), best < 0 ? 999 : Dist(mine.X, mine.Z, Game.People[best].X, Game.People[best].Z)); lives = false; after = false; } else if (Game.Hunted) { sound.Hunted(p == Me && Spotted() > 0.05f, nearest, lives); after = false; } else sound.Chased(lives && after, nearest); sound.Lives(lives, after, nearest, p.Winded > 0 || p.Stamina < 0.25f, p.Speed > 4); if (p.Moved - stepAt > (p.Speed > 5 ? 1.5f : 0.85f)) { stepAt = p.Moved; if (p.Under <= 0 && !p.Aboard && Beast() == null) sound.PersonStep(at, p.Speed > 5, p.Crouch > 0.5f); }
        if (flareLeft > 0) sound.Hiss(flare.Position); if (Game.Alarms > rang) { rang = Game.Alarms; sound.CarAlarm(flash.Position); } if (Game.Rescue >= 0) sound.Helicopter(0, heli.Position + Vector3.Up * 2);
    }
    /// <summary>Online: the keys as the net carries them. The host counts a press once, however long the key is down.</summary>
    Command typed; /* while one types, the letters are no keys: one goes on as one went */
    public Command Wish() { var c = Controls.Read(); if (Beast() != null) return c; if (panel is { Typing: true }) return typed with { AimYaw = aim.Yaw, AimPitch = -aim.Pitch }; typed = new Command { MoveX = c.MoveX, MoveZ = c.MoveZ, Run = c.Run }; if (panel is { Wheel: true }) return typed with { AimYaw = aim.Yaw, AimPitch = -aim.Pitch }; return new Command { MoveX = c.MoveX, MoveZ = c.MoveZ, Run = c.Run || Maker?.Doings.Riding(Me.No) is { Steers: true } && Ui.UiSettings.Held("jump") /* as alone: held it climbs */, Down = Ui.UiSettings.Held("dive"), Jump = Ui.UiSettings.Held("jump"), Bite = Ui.UiSettings.Held("bite"), Sweep = Ui.UiSettings.Held("sweep"), Atomic = Ui.UiSettings.Held("atomic"), AimYaw = aim.Yaw, AimPitch = Maker != null ? -aim.Pitch : 0 }; }
    static bool Hit(string a) => InputMap.HasAction(a) && Input.IsActionJustPressed(a);
    /// <summary>The test player looks at the nearest monster, so that a picture shows it.</summary>
    /* how far the view is turned away from where she aims, and where to: only the view, so the keys keep their directions */ float glance, idle = 9, yawWas, pitchWas, drives, above, longs; float hitAt = -99, firstHit = -99; int felt; Monster hitWho; /* --back=70: for pictures, looks back from that one on for a second */ readonly float backs = Main.ArgF("back", -1);
    /// <summary>Whoever steers sees the road ahead over the roof; the eye swings behind the car by itself once the mouse rests. G held (the left shoulder button): a look back. A heavy hit: the view turns to it for a second, unless one looks around oneself.</summary>
    void Road(Core.Modes.Person p, float dt)
    {
        if (Maker == null) return; var ride = Maker.Doings.Riding(p.No); bool steers = ride is { Steers: true }, moved = MathF.Abs(Num.AngDiff(yawWas, aim.Yaw)) > 0.003f || MathF.Abs(aim.Pitch - pitchWas) > 0.003f; idle = moved && film == null ? 0 : idle + dt; if (steers && drives < 0.02f) idle = 9; drives = Num.Damp(drives, steers ? 1 : 0, 3, dt); bool typing = panel is { Open: true };
        if (ride != null) { var on = ride.On; above = Math.Clamp(on.Top - p.Y - 1.5f, 0, 3.5f) * (ride.Hold.How == Making.Grasp.Enter ? 1 : 0); longs = 0.8f * 2 * on.Half.Z; }
        if (steers && idle > 0.9f && !typing) { var a = ride.On.Turn.Ahead; aim.Yaw += Num.AngDiff(aim.Yaw, MathF.Atan2(a.X, a.Z)) * MathF.Min(1, 3 * dt); aim.Pitch += (0.17f - aim.Pitch) * MathF.Min(1, 2 * dt); }
        yawWas = aim.Yaw; pitchWas = aim.Pitch;
        /* what has just struck it hard */ while (felt < Maker.Deeds.Count) { var d = Maker.Deeds[felt++]; if (d.Power < (d.What == Effect.Crush ? 0.37f : 0.42f) /* an anvil: 0.40; less is no hit to look at */ || d.What is not (Effect.Crush or Effect.Trip or Effect.Shock) || World.Time - d.At > 0.5f || World.Time - firstHit < 7 && World.Time - firstHit > 2) continue; foreach (var h in Game.Hunters) if (h.M.Id == d.Who && Dist(h.M.X, h.M.Z, p.X, p.Z) < 45) { if (World.Time - firstHit > 2) firstHit = World.Time; /* it falls a second after: one looks on */ hitAt = World.Time; hitWho = h.M; } }
        float want = 0, pace = 7; bool looks = film == null ? ride != null && Ui.UiSettings.Held("guard") : backs >= 0 && frame >= skipped + backs && frame < skipped + backs + 20; if (looks) { want = MathF.PI; pace = 12; } else if (World.Time - hitAt < (steers ? 0.8f : 1.5f) && hitWho is { } w && (idle > 0.25f || steers) && !typing && !Ui.UiSettings.LessMotion) want = Num.AngDiff(aim.Yaw, MathF.Atan2(w.X - p.X, w.Z - p.Z));
        if (film == null && World.Time - hitAt < 1.5f && idle < 0.1f && !steers) hitAt = -99; glance = Num.Damp(glance, want, pace, dt); if (MathF.Abs(glance) < 1e-3f) glance = 0;
    }
    /// <summary>Is this place in a monster, or behind one as seen from her?</summary>
    bool Bodily(Vector3 e, Vector3 at) { foreach (var h in Game.Hunters) { var m = h.M; if (!m.Alive || e.Y > m.Y + 1.2f * Growth.ModelHeight * m.R) continue; float ex = e.X - at.X, ez = e.Z - at.Z, mx = m.X - at.X, mz = m.Z - at.Z, l = ex * ex + ez * ez + 1e-4f, t = Math.Clamp((mx * ex + mz * ez) / l, 0, 1), dx = mx - ex * t, dz = mz - ez * t, r = 1.7f * m.R + 0.4f; if (dx * dx + dz * dz < r * r && mx * ex + mz * ez > 0) return true; } return false; }
    /// <summary>The blink in which it is struck goes by slowly, when nobody else plays.</summary>
    float Blink => Linked == null && World.Time - firstHit is >= 0 and < 0.22f ? 0.35f : 1; readonly int skipped = (int)Main.ArgF("skip", 0);
    /* tests, for pictures */ public void Face(float yaw, float pitch) { aim.Yaw = yaw; aim.Pitch = pitch; }
    void Hunterward() { var p = Game.Person; Monster b = null; float bd = 1e9f; foreach (var h in Game.Hunters) { float d = Dist(h.M.X, h.M.Z, p.X, p.Z); if (d < bd) { bd = d; b = h.M; } } aim.Yaw = MathF.Atan2(b.X - p.X, b.Z - p.Z); }
    void Draw(float blend, float dt)
    {
        if (figures.Count < Game.People.Count) Keep(); var p = Seen; Vector3 at = default; float low = 0.42f * p.Crouch;
        for (int k = 0; k < figures.Count && k < Game.People.Count; k++)
        {
            var q = Game.People[k]; var f = figures[k]; if (Dist(f.Px, f.Pz, q.X, q.Z) > 3) { f.Px = q.X; f.Py = q.Y; f.Pz = q.Z; } /* through a manhole: no gliding */ var here = new Vector3(Num.Lerp(f.Px, q.X, blend), Num.Lerp(f.Py, q.Y, blend), Num.Lerp(f.Pz, q.Z, blend)); if (q == p) at = here; f.Body.Seen = q.Here && q.Under <= 0; bool dive = q.DiveLeft > 0; f.Body.At = new Transform3D(Basis.FromEuler(new Vector3(dive ? 1.15f : 0, q.Yaw, 0)), here + Vector3.Up * (dive ? 0.45f : 0.02f)); if (Maker != null) { bool own = Linked == null ? k == 0 : q == Me && Beast() == null, shows = own && (panel.Open || World.Time - panel.Made < 0.9f); if (!own) foreach (var m in Maker.All) if (m.By == k && m.Body.Age < 0.9f && !m.Body.Piece) shows = true; var ride = Maker.Doings.Riding(q.No); f.Body.Standing = shows ? Core.Deed.Point : null; if (ride == null) f.Body.Riding = q.Air && Maker.InHand(q) != null ? Core.Deed.Point : null; else { /* on board: hips on the seat, feet on a deck, hands on a rung; turned and tipped with what carries them */ var h = ride.Hold; bool wears = h.How == Making.Grasp.Wear, deck = h.Flat || wears || h.How == Making.Grasp.Stand; f.Body.Riding = h.How == Making.Grasp.Hang ? Core.Deed.Point : Maker.InHand(q) != null && deck ? Core.Deed.Point : deck ? wears || h.How == Making.Grasp.Stand ? Core.Deed.Idle : Core.Deed.Crouch : ride.Steers ? Core.Deed.Drive : Core.Deed.Sit; var st = MakerView.At(ride.On, blend); var b = st.Basis.Orthonormalized(); var spot = st * new Vector3(h.At.X, h.At.Y, h.At.Z); if (h.How == Making.Grasp.Hang) spot -= Vector3.Up * 1.9f; else if (!deck) spot -= b.Y * Hips; here = spot; f.Body.At = new Transform3D(h.How == Making.Grasp.Hang ? Basis.FromEuler(new Vector3(0, b.GetEuler().Y, 0)) : ride.Steers ? b : b * Basis.FromEuler(new Vector3(0, Math.Clamp(Num.AngDiff(b.GetEuler().Y, q.Yaw), -0.6f, 0.6f), 0)), spot); if (wears) { /* carried by the shoulders: the legs trail behind */ var lean = b * Basis.FromEuler(new Vector3(0.4f * MathF.Min(1, q.Speed / 8.5f), 0, 0)); here = spot = spot + b.Y * 1.42f - lean.Y * 1.42f; f.Body.At = new Transform3D(lean, spot); } if (q == p) at = here; } if (own) { out_ = Num.Damp(out_, ride != null ? 1 : 0, 2.5f, dt); if (Linked == null && q.Speed < 0.2f && ride == null) q.Yaw += Num.AngDiff(q.Yaw, aim.Yaw) * MathF.Min(1, 8 * dt); } } f.Body.Move(q, q.Moved - (1 - blend) * q.Speed * World.Dt, World.Time, dt);
            if (f.Name != null) { f.Name.Visible = q.Here && q != p && Beast() == null; /* whoever plays the monster is not told who is a player */ f.Name.Position = here + Vector3.Up * (2.3f + (Maker?.Doings.Riding(q.No) is { } sits ? 0.4f * (sits.Place & 3) : 0)); /* side by side in a car the names would cover each other */ f.Name.Text = q.Down ? q.Help > 0 ? $"{Called(k)}  {q.Help * 100:0} %" : $"{Called(k)}  down, {MathF.Ceiling(q.Bleed):0} s" : Called(k); f.Name.Modulate = q.Down ? new Color(1, 0.4f, 0.3f) : Colors.White; }
        }
        foreach (var (g, x, z) in parked) g.Rings = alarmLeft > 0 && Dist(x, z, Game.AlarmX, Game.AlarmZ) < 0.1f && (!Ui.UiSettings.Flashing || World.Time % 0.7f < 0.35f) ? Ui.UiSettings.Flashing ? 1 : 0.5f : 0;
        shelter.Draw(p == Me && Beast() == null && p.Here && !p.Down && p.Under <= 0 && p.Crouch > 0.4f && !p.Air && Game.Ending == Ending.None && Maker?.Doings.Riding(p.No) == null, at, Game, Maker, World.Island.HeightAt, dt); hunt?.Draw(dt); if (Beast() is { } mine) { flare.Visible = flareLeft > 0; aim.Ground = World.Island; aim.Houses = town; aim.Scene = World; aim.On(mine); stage.Afoot = null; aim.Follow(blend, dt); Landing(dt); return; }
        if (p.Down) low = 1.1f;
        Road(p, dt); float view = aim.Yaw + glance;
        /* the camera over the right shoulder; it comes nearer when a wall is behind it */
        float cp = MathF.Cos(aim.Pitch), sp = MathF.Sin(aim.Pitch), sn = MathF.Sin(view), cs = MathF.Cos(view); var look = at + Vector3.Up * (1.75f - low + out_ * above); var back = new Vector3(-sn * cp, sp, -cs * cp); var side = new Vector3(-cs, 0, sn) * (0.75f - 0.5f * drives); bool opens = Maker != null && HouseView.Yields(World); /* houses before the eye get a window: it stays where it is */ stage.Afoot = opens ? (at + Vector3.Up * 1.1f, 1) : null; float free = 0.6f, most = 3.7f + MathF.Max(3.2f, longs) * out_; while (free < most && (opens || !Shut(look + (side + back * free))) && !(drives > 0.3f && Bodily(look + (side + back * free), at))) free += 0.2f; free -= 0.2f; arm = free < arm ? free : Num.Damp(arm, free, 4, dt);
        var eye = look + side * MathF.Min(1, arm / 2) + back * arm; { float up = Roofs(look, eye); over = up > over ? Num.Damp(over, up, 12, dt) : Num.Damp(over, up, 3, dt); eye.Y += over; } if (Maker != null && !opens && arm < 2) eye.Y += 1.1f * (2 - arm); /* no room behind: over her head, not into her hair */ float rise = 0; if (drives > 0.3f && arm < 5) { rise = 0.45f * drives * (5 - arm); eye.Y += rise; eye -= new Vector3(sn, 0, cs) * 0.2f * rise; } /* over the roof, with the monster at the bumper */ eye.Y = MathF.Max(eye.Y, World.Island.HeightAt(eye.X, eye.Z) + 0.25f); if (Maker != null) foreach (var h in Game.Hunters)
        {   /* never in a monster: the eye goes round it, towards the side it is on */
            var m = h.M; float dx = eye.X - m.X, dz = eye.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, r = 1.25f * m.R + 0.5f; if (!m.Alive || d >= r || eye.Y > m.Y + 1.2f * Growth.ModelHeight * m.R || drives > 0.3f) continue; eye.X += dx / d * (r - d); eye.Z += dz / d * (r - d);
        } Eye.Position = eye;
        /* the person stands in the lower third with the feet above the buttons, also where the eye had to rise over a car: the view goes down by as much as the feet do. Looking up on purpose stays free. */
        float flat = MathF.Max(0.6f, MathF.Sqrt((eye.X - at.X) * (eye.X - at.X) + (eye.Z - at.Z) * (eye.Z - at.Z))), sunk = rise > 0 ? 0.55f * MathF.Max(0, MathF.Atan2(eye.Y - at.Y - above, flat) - 0.3f) : MathF.Atan2(eye.Y - at.Y, flat) - MathF.Atan2(eye.Y - over - at.Y, flat), down = aim.Pitch + 0.105f + 0.7f * sunk; Eye.LookAt(eye + new Vector3(sn * MathF.Cos(down), -MathF.Sin(down), cs * MathF.Cos(down)) * 10);
        if (Main.Arg("side") != null && Maker?.Doings.Riding(p.No) is { } close) { /* --side=4: for pictures, so many metres beside what carries them */ float far = Main.ArgF("side", 4), a = MathF.Atan2(close.On.Turn.Ahead.X, close.On.Turn.Ahead.Z) + Main.ArgF("turn", 1.9f); var c = new Vector3(close.On.Centre.X, close.On.Centre.Y + 0.5f, close.On.Centre.Z); Eye.LookAtFromPosition(c + new Vector3(MathF.Sin(a) * far, 0.25f * far, MathF.Cos(a) * far), c); }
        quake.Tick(dt, Ui.UiSettings.Shake * (Ui.UiSettings.LessMotion ? 0.25f : 1)); { var l = quake.Last; RenderingServer.GlobalShaderParameterSet(Names.Of("ground_ring"), new Vector4(l.Tells, l.Since, l.Swings, l.Lasts)); } /* for puddles, leaves, windows: whoever draws them reads it */ Eye.Position += Vector3.Down * quake.Down; Eye.RotateObjectLocal(Vector3.Right, quake.Pitch); Eye.RotateObjectLocal(Vector3.Back, quake.Roll);   /* the eye only: aim.Yaw and aim.Pitch, by which she walks, stay */
        /* a monster close by is taller than the picture: the lens opens until its head is in, as far as 76 degrees */
        float open = 55; foreach (var h in Game.Hunters) { var m = h.M; float dx = m.X - eye.X, dz = m.Z - eye.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (!m.Alive || d > 30 * m.R || d > 160 || MathF.Abs(Num.AngDiff(view, MathF.Atan2(dx, dz))) > 0.75f) continue; float top = MathF.Atan2(m.Y + 1.05f * Growth.ModelHeight * m.R - eye.Y, MathF.Max(1, d - m.R)); open = MathF.Max(open, 2 * Mathf.RadToDeg(top + down) + 5); } if (panel is { Open: true }) open *= 0.8f; /* it looks closer at the place while one thinks of a word */ Eye.Fov = Num.Damp(Eye.Fov, MathF.Min(76, open), panel is { Open: true } ? 9 : 3, dt);
        dusk ??= Lit(); dusk.Visible = stage.Look.Day < 0.5f; dusk.LightEnergy = 1.3f * (1 - Num.Smooth(0.15f, 0.5f, stage.Look.Day)); dusk.Position = at + new Vector3(-sn * 1.4f - cs * 1.3f, 2.9f - low, -cs * 1.4f + sn * 1.3f);
        flare.Visible = flareLeft > 0; lamp.LightEnergy = flareLeft > 0 ? 5 + (Ui.UiSettings.Flashing ? MathF.Sin(World.Time * 31) : 0) : 0; flash.LightEnergy = alarmLeft > 0 && (!Ui.UiSettings.Flashing || World.Time % 0.7f < 0.35f) ? Ui.UiSettings.Flashing ? 6 : 3 : 0;
        Landing(dt);
    }
    void Landing(float dt)
    {
        if (Game.Rescue >= 0) { float up = MathF.Max(0, Game.Rescue - (Survival.RescueTime - 14)) / 14; heli.Position = new Vector3(Game.LandX, World.Island.HeightAt(Game.LandX, Game.LandZ) + 70 * up * up, Game.LandZ); rotor.RotateY(dt * 22); }
    }
    /// <summary>At night a soft cool light over the person's shoulder, or it is a dark figure on dark asphalt. No shadow; made at loading.</summary>
    OmniLight3D dusk; OmniLight3D Lit() { var l = new OmniLight3D { LightColor = new Color(0.72f, 0.84f, 1), OmniRange = 3.6f, OmniAttenuation = 0.9f, LightSpecular = 0.3f }; AddChild(l); return l; }
    /// <summary>How much higher the eye has to be to look over the cars between it and the person: they would fill the lower half of the picture.</summary>
    float Roofs(Vector3 from, Vector3 to)
    {
        float up = 0; void Car(float x, float z, float y, float yaw, float half, float wide, float tall)
        {
            if (MathF.Abs(x - to.X) > 12 || MathF.Abs(z - to.Z) > 12) return; float s = MathF.Sin(yaw), c = MathF.Cos(yaw);
            for (int i = 3; i <= 10; i++) { float t = i / 9f; var q = from.Lerp(to, t); float dx = q.X - x, dz = q.Z - z; if (MathF.Abs(dx * s + dz * c) < half && MathF.Abs(dx * c - dz * s) < wide) up = MathF.Max(up, MathF.Min(2.6f, (y + tall + 0.45f - q.Y) / MathF.Min(1, t))); }
        }
        if (World.Crowd is { } g) for (int i = 0; i < g.Cars; i++) if (World.Food.Alive[g.CarFood[i]]) { byte k = g.CarKind[i]; Car(g.Cx[i], g.Cz[i], g.Cy[i], g.Cyaw[i], Core.Crowd.Half(k) + 0.35f, Core.Crowd.Wide(k) + 0.35f, Core.Crowd.Tall(k)); }
        foreach (var s in Game.Spots) if (s.Kind != SpotKind.Lid) Car(s.X, s.Z, World.Island.HeightAt(s.X, s.Z), MathF.PI / 2, 2.8f, 1.5f, 1.5f);
        return up;
    }
    bool Shut(Vector3 q) => town.Solid(q.X, q.Y, q.Z) || town.Solid(q.X + 0.3f, q.Y, q.Z) || town.Solid(q.X - 0.3f, q.Y, q.Z) || town.Solid(q.X, q.Y, q.Z + 0.3f) || town.Solid(q.X, q.Y, q.Z - 0.3f);
    async void TakeShot()
    {
        for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); string file = Main.Arg("shot"); GetViewport().GetTexture().GetImage().SavePng(file); var p = Game.Person; float near = 1e9f; foreach (var h in Game.Hunters) near = MathF.Min(near, Dist(h.M.X, h.M.Z, p.X, p.Z));
        GD.Print($"SHOT {file} survival {World.Time:F1} s, {Game.Ending}, at {p.X:F0},{p.Y:F1},{p.Z:F0}, nearest {near:F0} m, chases {Game.Chases}, searches {Game.Searches}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); QuitGuard.Now(GetTree());
    }
}
