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
    Controls controls; ChaseCamera camera; Stage stage; bool warm; System.Threading.Thread rehearsal; KaijuView hero; readonly System.Collections.Generic.List<(Monster m, KaijuView v)> others = new(); Label hud; SeaView sea; IslesView isles; UnderWater under; LipSpray spray; ReefView corals; Drift drift; SeaLifeView life; WreckView wrecks; GlowView glow; PrintsView prints; Splashes splash; DebrisView debris; Fx fx; Sounds.SoundView sound; ArmyView army;
    double shotAfter = -1, stepMs, frameAvg = 16; string shot; float walk = float.NaN; bool bot; double t;

    /// <summary>What the self-test sets instead of the command line.</summary>
    public static System.Collections.Generic.Dictionary<string, string> Force;
    /// <summary>True until the loading tour is over.</summary>
    public bool Loading => warm;
    public static string Arg(string name, string fallback = null)
    {
        if (Force != null && Force.TryGetValue(name, out var forced)) return forced; foreach (var a in OS.GetCmdlineUserArgs()) if (a == "--" + name) return "1"; else if (a.StartsWith("--" + name + "=")) return a[(name.Length + 3)..];
        return fallback;
    }
    public static float ArgF(string name, float fallback) => float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    /// <summary>--mode=duel | feast | free: a match with its rules from the command line.</summary>
    static Core.Modes.Setup Rules()
    {
        var s = Arg("mode") switch { "duel" => Core.Modes.Setup.Duel((uint)ArgF("seed", 7)), "feast" => Core.Modes.Setup.Feast((uint)ArgF("seed", 7)), "free" => Core.Modes.Setup.Free((uint)ArgF("seed", 7), 3), _ => null };
        if (s != null) s.StartR = ArgF("r", s.StartR); return s;
    }

    public override void _Ready()
    {
        var began = Stopwatch.StartNew(); shot = Arg("shot"); shotAfter = shot == null ? -1 : ArgF("after", 2); if (shot == null && Arg("norehearsal") == null) rehearsal = Rehearsal.Start(); bot = Arg("bot") != null; walk = ArgF("walk", float.NaN);
        if (Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }

        Setup ??= new MatchSetup { Weather = Enum.TryParse<Weather>(Arg("weather", "clear"), true, out var sky) ? sky : Weather.Clear, Seed = (uint)ArgF("seed", 7), Hour = ArgF("hour", 14), StartR = ArgF("r", 0.4f), Rules = Rules() }; World = new World(Setup); DebrisView.On = true; Populate.Town(World); World.Isles = new Isles(World, Setup.Rules?.Far ?? true);
        float th = ArgF("place", MathF.PI / 2), r = Setup.StartR, d = World.Island.CoastAt(th) - (6 + 3 * r);
        if (Setup.Rules != null) { World.Match = new Core.Modes.Match(World, Setup.Rules, new Core.Combat.Brawl(), World.Town); Player = World.Match.Hero; Player.Yaw = Player.PrevYaw = MathF.Atan2(-Player.X, -Player.Z); /* the first look goes to the town, not out to sea */ }
        else { World.Life.Hunting = true; Player = World.Add(new Monster(Setup.Hero, MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.Atan2(-MathF.Cos(th), -MathF.Sin(th))) { IsPlayer = true }); }

        Player.Frenzy = new Frenzy();
        if (Arg("strip") == null /* there --at means sizes */ && Arg("at") is string where && where.Split(',') is { Length: 2 } xz) { Player.X = Player.PrevX = float.Parse(xz[0], CultureInfo.InvariantCulture); Player.Z = Player.PrevZ = float.Parse(xz[1], CultureInfo.InvariantCulture); Player.Y = Player.PrevY = World.Island.HeightAt(Player.X, Player.Z); }
        AddChild(stage = new Stage(World, Setup.Hour)); AddChild(new Quality());
        AddChild(sea = new SeaView(World.Island, World.Sea)); AddChild(under = new UnderWater()); AddChild(spray = new LipSpray(World.Island, World.Sea)); if (Arg("noreef") == null) AddChild(corals = new ReefView(World)); AddChild(drift = new Drift(World)); AddChild(splash = new Splashes(World) { Sea = sea }); if (Arg("nolife") == null) AddChild(life = new SeaLifeView(World, splash)); AddChild(wrecks = new WreckView(World)); AddChild(glow = new GlowView(World.Island)); AddChild(prints = new PrintsView(World));
        AddChild(isles = new IslesView(World)); isles.OfHome.AddRange(stage.OfHome); if (corals != null) isles.OfHome.Add(corals); if (life != null) isles.OfHome.Add(life); isles.OfHome.Add(wrecks); isles.HomeTaken += sea.NoCoast; isles.HomeTaken += stage.NoTown; AddChild(fx = new Fx { Ground = (x, z) => MathF.Max(0, World.Island.HeightAt(x, z)), Water = splash.Burst }); AddChild(army = new ArmyView(World, fx)); AddChild(debris = new DebrisView(World, fx));
        AddChild(hero = new KaijuView(Player)); foreach (var m in World.Monsters) if (m != Player) { var v = new KaijuView(m); AddChild(v); others.Add((m, v)); CoreView.Dress(v, m.Species); }
        if (World.Match != null) { AddChild(new CoreView(World)); pilot = new Core.Modes.Pilot(World.Match, ArgF("skill", 0.3f), Setup.Seed); }
        Fx.Body(hero); foreach (var (_, v) in others) Fx.Body(v);
        Look.Edge(hero); foreach (var (_, v) in others) Look.Edge(v);
        AddChild(camera = new ChaseCamera(Player));
        camera.Yaw = ArgF("yaw", camera.Yaw); camera.Pitch = ArgF("pitch", camera.Pitch); if (Arg("yaw") != null) Player.Yaw = Player.PrevYaw = camera.Yaw;
        AddChild(controls = new Controls(camera)); if (shot == null) AddChild(sound = new Sounds.SoundView(World, Player));
        var layer = new CanvasLayer(); AddChild(layer);
        layer.AddChild(hud = new Label { Position = new Vector2(24, 18) }); hud.AddThemeFontSizeOverride("font_size", 20); hud.AddThemeConstantOverride("outline_size", 6); hud.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f));
        if (shot == null) Warm(layer);
        playFor = ArgF("playfor", -1);   // a plain start, as a player has it, for so many seconds of the match
        if (Arg("strip") is string way) AddChild(strip = new Strip(this, way));
        GD.Print($"READY {began.ElapsedMilliseconds} ms, {World.Food.Count} things, card {RenderingServer.GetVideoAdapterName()}");
    }

    void Waters(float dt)
    {
        under.Light(stage.Look.SunDir, stage.Look.Day);
        var eye = camera.GlobalPosition; spray.Shed(World.Monsters, eye, dt); spray.Follow(eye, World.Time); prints.Follow(dt); { float level = World.Sea.Height(eye.X, eye.Z, World.Time); corals?.Follow(camera, Player.R, level); drift.Follow(eye, level, dt); life?.Follow(camera, level, clock.Blend); wrecks.Follow(); glow.Follow(eye, level, World.Time, stage.Look.Day); glow.Lure(1, eye.Y < level ? life?.Lure : null, life?.LureSize ?? 1, level, stage.Look.Day); glow.Lure(0, eye.Y < level ? hero.Lure() : null, Player.R, level, stage.Look.Day); } under.Follow(eye, World.Sea.Height(eye.X, eye.Z, World.Time), World.Island.HeightAt(eye.X, eye.Z), World.Sea.Gale);
    }
    /// <summary>Everything is drawn once at every level behind a dark sheet; the match waits.</summary>
    async void Warm(CanvasLayer over)
    {
        warm = true; var sheet = new ColorRect { Color = new Color(0.02f, 0.03f, 0.05f) }; sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect); over.AddChild(sheet); var t = Stopwatch.StartNew(); while (corals is { Placed: false } || rehearsal is { IsAlive: true }) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await stage.Warm(camera, Player, () => { sea.Follow(camera.GlobalPosition, World.Time); Waters(0); }); sheet.QueueFree(); warm = false; GD.Print($"WARM {t.ElapsedMilliseconds} ms");
    }

    public override void _Process(double delta)
    {
        if (warm) return;
        Lap.Start(); t += delta; frameAvg += (delta * 1000 - frameAvg) * 0.05;
        Player.In = controls.Read(); if (!float.IsNaN(walk)) { Player.In.MoveX = MathF.Sin(walk); Player.In.MoveZ = MathF.Cos(walk); } if (Arg("keys") == "dive") Player.In.Down = true; /* for pictures under water */ if (bot) Hunt(); Breathe();
        if (shot != null) while (World.Time < shotAfter - 0.2f) { Breathe(); if (World.Time > shotAfter - 4) { spray.Shed(World.Monsters, camera.GlobalPosition, World.Dt); spray.Follow(camera.GlobalPosition, World.Time); prints.Follow(World.Dt); } if (bot) { Hunt(); if (World.Time > shotAfter - 6) { camera.Watch(World, World.Dt); camera.Follow(1, World.Dt); } } World.Step(); sea.Ahead(World, Player); stage.Apply(World.Events); isles.Apply(World.Events); splash.Apply(World.Events); splash.Draw(World.Dt); drift.Apply(World.Events, corals); life?.Apply(World.Events, drift); wrecks.Apply(World.Events, drift); prints.Apply(World.Events); fx.Apply(World.Events, World); army.Apply(World.Events, World.Match?.Army); debris.Apply(World.Events); fx.Rays(World, 1, World.Dt); army.Draw(World.Match?.Army, camera, 1, World.Dt); fx.Draw(camera, World.Dt); World.Events.Clear(); }   // a picture: play ahead without drawing
        int n = shot != null || strip != null ? clock.Advance(1 / 15.0) : clock.Advance(delta); Lap.Mark("input and pilot"); long t0 = Stopwatch.GetTimestamp();
        for (int i = 0; i < n; i++) World.Step();
        if (n > 0) stepMs += (Stopwatch.GetElapsedTime(t0).TotalMilliseconds / n - stepMs) * 0.05;
        Lap.Mark("rules"); stage.Apply(World.Events); Lap.Mark("stage events"); isles.Apply(World.Events); isles.Follow((float)delta); Lap.Mark("isles"); splash.Apply(World.Events); sound?.Apply(World.Events); drift.Apply(World.Events, corals); life?.Apply(World.Events, drift); wrecks.Apply(World.Events, drift); prints.Apply(World.Events); fx.Apply(World.Events, World); army.Apply(World.Events, World.Match?.Army); debris.Apply(World.Events); camera.Apply(World.Events); World.Events.Clear(); Lap.Mark("other events");
        foreach (var (m, v) in others) { v.Visible = m.Alive; if (m.Alive) v.Draw(clock.Blend, (float)delta); }
        if (bot && World.Match != null) camera.Watch(World, (float)delta); hero.Draw(clock.Blend, (float)delta); Lap.Mark("monsters"); camera.Follow(clock.Blend, (float)delta); Lap.Mark("camera"); if (Arg("close") != null && Nearest() is { } near) { float c = ArgF("close", 12), q = near.Yaw + 0.7f; var o = new Vector3(near.X, near.Y + 1.5f, near.Z); camera.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.35f * c, MathF.Cos(q) * c), o); } sea.Body(Player, World.Monsters, (float)delta); sea.Follow(camera.GlobalPosition, World.Time); Lap.Mark("sea"); stage.Draw(clock.Blend, camera, Player, (float)delta); Lap.Mark("stage"); splash.Draw((float)delta); Lap.Mark("splashes"); Waters((float)delta); Lap.Mark("under water, reef, drift"); fx.Rays(World, clock.Blend, (float)delta); army.Draw(World.Match?.Army, camera, clock.Blend, (float)delta); debris.Draw(camera, (float)delta); fx.Draw(camera, (float)delta); Lap.Mark("effects");
        hud.Text = $"{Growth.ModelHeight * Player.R:F1} m tall    eaten {Player.Eaten}\n{1000 / frameAvg:F0} pictures a second    rules {stepMs:F2} ms    {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls"; Lap.Mark("text");
        if (shot != null && World.Time >= shotAfter) { TakeShot(); shot = null; }
        if (playFor > 0 && World.Time >= playFor) { playFor = 0; GD.Print($"PLAYED {World.Time:F1} s of the match, eaten {Player.Eaten}, R {Player.R:F2}"); QuitGuard.Now(GetTree()); }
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
        string file = Arg("shot"); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(file);
        if (corals != null) GD.Print($"READY {corals}"); GD.Print($"SHOT {file} R {Player.R:F2} at {Player.X:F0},{Player.Y:F1},{Player.Z:F0} eaten {Player.Eaten} rules {stepMs:F3} ms draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} army {Troops()} puffs {fx.Puffs.Count} in {fx.Puffs.Layers:F2} layers, sparks {fx.Sparks.Count}, pieces {fx.Chunks.Count}, effects {fx.CpuMs:F2} ms on one core, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB");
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
    public Action Drive; public Fx Effects => fx; public void ByHand() => shot = null;
    void Breathe()
    {
        Drive?.Invoke();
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
            for (int i = 0; i < f.Count; i++) { if (!f.Alive[i] || f.Size[i] > m.MaxFood || f.Size[i] < 0.12f * m.R) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, q = MathF.Pow(f.Mass[i], 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); if (q > best) { best = q; prey = i; } }
        }
        if (prey >= 0) { m.In.MoveX = f.X[prey] - m.X; m.In.MoveZ = f.Z[prey] - m.Z; }
    }
}
