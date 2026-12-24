using System;
using System.Diagnostics;
using System.Globalization;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Starts a match, moves the rules on in even steps and lets the views draw the state between two steps.
/// For tests: -- --shot=file.png --after=3 --r=5 --bot --walk=yaw --size=1280x720 --hour=18</summary>
public partial class Main : Node3D
{
    public World World { get; private set; }
    public Monster Player { get; private set; }
    readonly Clock clock = new();
    Controls controls; ChaseCamera camera; FoodView food; KaijuView hero; Label hud; SeaView sea; UnderWater under;
    double shotAfter = -1, stepMs, frameAvg = 16; string shot; float walk = float.NaN; bool bot; double t;

    public static string Arg(string name, string fallback = null)
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a == "--" + name) return "1"; else if (a.StartsWith("--" + name + "=")) return a[(name.Length + 3)..];
        return fallback;
    }
    public static float ArgF(string name, float fallback) => float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    public override void _Ready()
    {
        var began = Stopwatch.StartNew(); shot = Arg("shot"); shotAfter = shot == null ? -1 : ArgF("after", 2); bot = Arg("bot") != null; walk = ArgF("walk", float.NaN);
        if (Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }

        World = new World((uint)ArgF("seed", 7)); Scatter.Fill(World);
        float th = ArgF("place", 1), r = ArgF("r", 0.4f), d = World.Island.CoastAt(th) - (6 + 3 * r);
        Player = World.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.Atan2(-MathF.Cos(th), -MathF.Sin(th))) { IsPlayer = true });

        AddChild(new LookStandIn(ArgF("hour", 16)));
        AddChild(new IslandView(World.Island));
        AddChild(sea = new SeaView(World.Island, World.Sea)); AddChild(under = new UnderWater()); AddChild(new ReefView(new Reef(World.Island, 7), World.Island)); { float hr = ArgF("hour", 16), h = MathF.Sin((hr - 6) / 12.6f * MathF.PI); under.Light(new Vector3(0.5f, MathF.Max(0.1f, h), 0.4f).Normalized(), MathF.Max(0.04f, h)); }   // the look lane calls Light when its sun moves
        AddChild(food = new FoodView(World.Food));
        AddChild(hero = new KaijuView(Player));
        AddChild(camera = new ChaseCamera(Player));
        AddChild(controls = new Controls(camera));
        var layer = new CanvasLayer(); AddChild(layer);
        layer.AddChild(hud = new Label { Position = new Vector2(24, 18) }); hud.AddThemeFontSizeOverride("font_size", 20); hud.AddThemeConstantOverride("outline_size", 6); hud.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f));
        GD.Print($"READY {began.ElapsedMilliseconds} ms, {World.Food.Count} things, card {RenderingServer.GetVideoAdapterName()}");
    }

    public override void _Process(double delta)
    {
        t += delta; frameAvg += (delta * 1000 - frameAvg) * 0.05;
        Player.In = controls.Read(); if (!float.IsNaN(walk)) { Player.In.MoveX = MathF.Sin(walk); Player.In.MoveZ = MathF.Cos(walk); } if (bot) Hunt();
        if (shot != null) while (World.Time < shotAfter - 0.2f) { if (bot) Hunt(); World.Step(); food.Apply(World.Events); World.Events.Clear(); }   // a picture: play ahead without drawing
        int n = shot != null ? clock.Advance(1 / 15.0) : clock.Advance(delta); long t0 = Stopwatch.GetTimestamp();
        for (int i = 0; i < n; i++) World.Step();
        if (n > 0) stepMs += (Stopwatch.GetElapsedTime(t0).TotalMilliseconds / n - stepMs) * 0.05;
        food.Apply(World.Events); camera.Apply(World.Events); World.Events.Clear();
        hero.Draw(clock.Blend, (float)delta); camera.Follow(clock.Blend, (float)delta); sea.Body(Player, World.Monsters, (float)delta); sea.Follow(camera.GlobalPosition, World.Time); { var eye = camera.GlobalPosition; under.Follow(eye, World.Sea.Height(eye.X, eye.Z, World.Time), World.Island.HeightAt(eye.X, eye.Z), World.Sea.Gale); }
        hud.Text = $"{Growth.ModelHeight * Player.R:F1} m tall    eaten {Player.Eaten}\n{1000 / frameAvg:F0} pictures a second    rules {stepMs:F2} ms    {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls";
        if (shot != null && World.Time >= shotAfter) { TakeShot(); shot = null; }
    }
    async void TakeShot()
    {
        string file = Arg("shot"); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(file);
        GD.Print($"SHOT {file} R {Player.R:F2} at {Player.X:F0},{Player.Y:F1},{Player.Z:F0} eaten {Player.Eaten} rules {stepMs:F3} ms draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB");
        GetTree().Quit();
    }
    int prey = -1;
    void Hunt()
    {
        var f = World.Food; var m = Player;
        if (prey < 0 || !f.Alive[prey])
        {
            prey = -1; float best = float.MaxValue;
            for (int i = 0; i < f.Count; i++) { if (!f.Alive[i] || f.Size[i] > m.MaxFood || f.Size[i] < 0.12f * m.R) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, q = (dx * dx + dz * dz) / (f.Size[i] * f.Size[i]); if (q < best) { best = q; prey = i; } }
        }
        if (prey >= 0) { m.In.MoveX = f.X[prey] - m.X; m.In.MoveZ = f.Z[prey] - m.Z; }
    }
}
