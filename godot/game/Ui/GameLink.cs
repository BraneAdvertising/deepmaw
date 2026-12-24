using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// Joins the interface to the running game (game/Main.cs): reads its state into the HUD, hands the settings to camera and controls. It only reads; Main does not know it.
/// Scene demo/ui_game.tscn: title, set-up, the real game, pause, end. Pictures: -- --play=1 --uishot=file.png --r=5 --bot --hour=16
/// </summary>
public partial class GameLink : Node
{
    static readonly string[] Forms = { "Mawlet", "Trenchling", "Deepmaw", "Abyssal Titan" };
    UiRoot ui; Main game; ChaseCamera cam; Controls controls; ImageTexture map; TextureRect back; float yaw0, x0, z0; double began, over;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; var l = this.Add(new CanvasLayer { Layer = 0 }); back = l.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Texture = GD.Load<Texture2D>("res://ui/demo/title.jpg") }); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = Main.Arg("uishot") == null; AddChild(ui); ui.Start += m => { ModeView.Next = ModeView.From(m); Begin(); }; ui.Restarted += Begin; ui.ToTitle += Stop; UiSettings.Changed += Apply; if (Main.Arg("play") is string play) { if (play == "1") Begin(); else ui.Title.Start(new MatchSetup { Mode = play, Seed = (ulong)Main.ArgF("seed", 7), StartHeight = play == "duel" ? 5 : 2.5f }); /* what the START button does */ } if (Main.Arg("uishot") is string f) Shot(f);
    }
    public override void _ExitTree() => UiSettings.Changed -= Apply;
    void Stop() { if (game != null) { game.QueueFree(); game = null; } back.Visible = true; Input.MouseMode = Input.MouseModeEnum.Visible; }
    void Begin()
    {
        Stop(); game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); game.ProcessMode = ProcessModeEnum.Pausable; AddChild(game); MoveChild(game, 0); back.Visible = false; began = Time.GetTicksMsec();
        foreach (var c in game.GetChildren()) { if (c is ChaseCamera k) cam = k; else if (c is Controls q) controls = q; else if (c is CanvasLayer t) t.Visible = false; }   // Main's own line of numbers
        yaw0 = cam.Yaw; x0 = game.Player.X; z0 = game.Player.Z; map = Chart(game.World.Island); UiSettings.Bind(); Apply("start"); ui.ShowPlay();
    }
    void Apply(string what)
    {
        if (game == null) return; cam.Fov = UiSettings.Fov - 7; controls.MouseSpeed = 0.0026f * UiSettings.LookSpeed; controls.StickSpeed = 2.6f * UiSettings.LookSpeed; controls.InvertY = UiSettings.InvertLook;   // Main's camera stands at 55 where the web version had 62
    }
    /// <summary>The island as a map: 256 x 256, drawn once.</summary>
    static ImageTexture Chart(Island isle)
    {
        const int n = 256; var im = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); float s = isle.R0 * 1.42f; var sea = new Color("0f4a63"); var shoal = new Color("2a8aa0"); var sand = new Color("c8b98a"); var green = new Color("4c7d50"); var town = new Color("9a968a");
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = ((i + 0.5f) / n * 2 - 1) * s, z = ((j + 0.5f) / n * 2 - 1) * s, d = isle.Inland(x, z); im.SetPixel(i, j, d < -0.05f * isle.R0 ? sea : d < 0 ? shoal : d < 0.05f * isle.R0 ? sand : d < 0.3f * isle.R0 ? green : town); }
        return ImageTexture.CreateFromImage(im);
    }
    public override void _Process(double dt)
    {
        if (game == null || !ui.Playing) return; var p = game.Player; var s = ui.Hud.S; float w = game.World.Island.R0 * 1.42f * 2; const string id = "deepmaw";
        s.Species = id; s.Name = "DEEPMAW"; s.Form = Forms[Math.Clamp(p.Form, 0, 3)]; s.HeightM = Growth.ModelHeight * p.R; s.EatsUpToM = p.MaxFood; double u = Math.Log(p.R / Growth.StartR) / Math.Log(1.18); s.Growth = (float)(u - Math.Floor(u)); int sec = (int)game.World.Time;
        s.Mode = "Free Play"; s.Clock = $"{sec / 60}:{sec % 60:00}"; s.Progress = $"{p.Eaten:N0} things eaten"; s.World = 0; s.Map = map; s.Yaw = Mathf.Pi / 2 - cam.Yaw;
        s.Dots.Clear(); foreach (var m in game.World.Monsters) if (m.Alive) s.Dots.Add(new() { X = m.X / w + 0.5f, Y = m.Z / w + 0.5f, Me = m == p, Species = m.Species.ToString().ToLower() });
        var d = ui.Hud.Coach.Did; d.Eaten = p.Eaten; d.Walked += Mathf.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) / Math.Max(0.1f, p.R); x0 = p.X; z0 = p.Z; d.Turned += Math.Abs(Mathf.AngleDifference(yaw0, cam.Yaw)); yaw0 = cam.Yaw; if (Input.IsActionJustPressed("bite")) d.Bites++;
        if (game.Mode is { } mode) { s.Species = p.Species.ToString().ToLowerInvariant(); s.Name = s.Species.ToUpperInvariant(); if (p.Species != Species.Deepmaw) s.Form = ""; mode.Fill(s, (float)dt); if (mode.Match.Ending == Core.Modes.Ending.None) over = 0; else if ((over += dt) > 2) { over = 0; ui.ShowEnd(mode.Result()); game.ProcessMode = ProcessModeEnum.Disabled; } }   /* game/Modes */
    }
    async void Shot(string file)
    {
        float after = Main.ArgF("after", 4); for (int i = 0; i < 2000 && (game == null ? i < 20 : game.World.Time < after && ui.Playing /* or the match is over */); i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (Main.Arg("paused") != null) { ui.SetPaused(true); for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {game?.Player.R:F2} scale {GetWindow().ContentScaleFactor}"); GetTree().Quit();
    }
}
