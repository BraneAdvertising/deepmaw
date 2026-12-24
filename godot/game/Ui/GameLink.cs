using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// The game's first scene (game/start.tscn): title, set-up, match (game/main.tscn), pause, end. It reads World.Match, World.Setup and the monsters into the HUD and hands the settings to
/// camera and controls; the rules do not know it. With --shot, --bot, --r, --walk or --play on the command line it starts in the match; a picture by --shot shows no HUD unless --hud is given.
/// Pictures of screens: --uishot=file.png [--play] [--paused] [--end] [--after=4]
/// </summary>
public partial class GameLink : Node
{
    static readonly System.Collections.Generic.Dictionary<Species, string[]> Forms = new() { [Species.Deepmaw] = new[] { "Mawlet", "Trenchling", "Deepmaw", "Abyssal Titan" } };
    static readonly string[] Modes = { "Free Play", "Duel", "Feast", "Survival", "Story" }; static readonly string[] Names = { "deepmaw", "ferrox", "gormaul", "skritch" };
    UiRoot ui; Main game; ChaseCamera cam; Controls controls; ImageTexture map; TextureRect back; MatchSetup setup; float yaw0, x0, z0; double notice; readonly int[] levels = new int[Powers.Count]; string say = "", saySub = "";

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 20; bool shot = Main.Arg("shot") != null, direct = shot || Main.Arg("uishot") == null && (Main.Arg("bot") ?? Main.Arg("r") ?? Main.Arg("walk")) != null || Main.Arg("play") != null;
        var l = this.Add(new CanvasLayer { Layer = 0 }); back = l.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Texture = GD.Load<Texture2D>("res://ui/demo/title.jpg") }); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = !shot && Main.Arg("uishot") == null && Main.Arg("size") == null; AddChild(ui); ui.Start += m => { setup = m; Begin(); }; ui.Restarted += Begin; ui.ToTitle += Stop; UiSettings.Changed += Apply;
        if (direct) Begin(); if (shot && Main.Arg("hud") == null) ui.Visible = false; if (Main.Arg("uishot") is string f) Shot(f);
    }
    public override void _ExitTree() => UiSettings.Changed -= Apply;
    void Stop() { if (game != null) { RemoveChild(game); game.QueueFree(); game = null; } back.Visible = true; Input.MouseMode = Input.MouseModeEnum.Visible; }
    void Begin()
    {
        Stop(); game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); game.Setup = setup; game.ProcessMode = ProcessModeEnum.Pausable; AddChild(game); MoveChild(game, 0); setup = game.Setup; back.Visible = false; notice = 0; say = saySub = "";
        foreach (var c in game.GetChildren()) { if (c is ChaseCamera k) cam = k; else if (c is Controls q) controls = q; else if (c is CanvasLayer t) t.Visible = Main.Arg("shot") == null && UiSettings.ShowFps; }   // Main's own line of numbers comes with the frame rate
        for (int i = 0; i < levels.Length; i++) levels[i] = game.Player.Powers.Level((Power)i); yaw0 = cam.Yaw; x0 = game.Player.X; z0 = game.Player.Z; map = Chart(game.World.Island); UiSettings.Bind(); Apply("start"); ui.ShowPlay();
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
    static string Time(float s) => $"{(int)s / 60}:{(int)s % 60:00}";
    static string Id(Species s) => Names[(int)s];
    static string FormOf(Core.Monster m) => Forms.TryGetValue(m.Species, out var f) ? f[Math.Clamp(m.Form, 0, 3)] : "";

    public override void _Process(double dt)
    {
        if (game == null || !ui.Playing) return; var w = game.World; var p = game.Player; var M = w.Match; var s = ui.Hud.S; float wide = w.Island.R0 * 1.42f * 2;
        if (M.Outcome != Outcome.Running) { Finish(); return; }
        s.Species = Id(p.Species); s.Name = s.Species.ToUpper(); s.Form = FormOf(p); s.HeightM = Growth.ModelHeight * p.R; s.EatsUpToM = p.MaxFood; s.Health = p.Health; double u = Math.Log(p.R / Growth.StartR) / Math.Log(1.18); s.Growth = (float)(u - Math.Floor(u));
        s.Mode = Modes[(int)w.Setup.Mode]; s.Clock = Time(float.IsFinite(M.Left) ? M.Left : w.Time); s.Progress = M.ProgressText.Length > 0 ? M.ProgressText : $"{p.Eaten:N0} things eaten"; s.World = M.Progress; s.Map = map; s.Yaw = Mathf.Pi / 2 - cam.Yaw;
        s.Dots.Clear(); int n = 0; foreach (var m in w.Monsters)
        {
            if (m.Alive) s.Dots.Add(new() { X = m.X / wide + 0.5f, Y = m.Z / wide + 0.5f, Me = m == p, Species = Id(m.Species) }); if (m == p) continue; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++];
            r.Species = Id(m.Species); r.Name = r.Species.ToUpper(); r.HeightM = Growth.ModelHeight * m.R; r.Health = m.Health; r.Ratio = p.R / m.R; r.Dead = !m.Alive; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Near = d < 25 * Math.Max(m.R, p.R);
        }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n);
        s.GoalsTitle = M.GoalsTitle; while (s.Goals.Count > M.Goals.Count) s.Goals.RemoveAt(s.Goals.Count - 1); for (int i = 0; i < M.Goals.Count; i++) { if (s.Goals.Count <= i) s.Goals.Add(new()); var g = M.Goals[i]; var h = s.Goals[i]; h.Text = g.Text; h.Count = g.Count; h.Done = g.Done; h.Optional = g.Optional; }
        for (int i = 0; i < Powers.Count; i++)
        {
            var q = (Power)i; var P = p.Powers; var h = s.Powers[i]; h.Level = P.Level(q); h.Have = P.Have(q); h.Need = P.Need(q); h.NeedHeight = P.NeedR(q, p.R) * Growth.ModelHeight; h.Cooldown = P.Cooldown(q); h.CooldownMax = P.CooldownMax(q); h.Active = P.Active(q);
            if (h.Level > levels[i]) { levels[i] = h.Level; say = PowerName(q); saySub = h.Level > 1 ? $"stronger, level {h.Level}" : (q == Power.Ray ? "Hold " : "Press ") + UiSettings.Label(h.Id); notice = 3.5; }
        }
        notice -= dt; bool own = M.Notice.Length > 0; s.Notice = own ? M.Notice : notice > 0 ? say : ""; s.NoticeSub = own ? M.NoticeSub : notice > 0 ? saySub : "";
        var c = ui.Hud.Coach.Did; c.Eaten = p.Eaten; c.Walked += Mathf.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) / Math.Max(0.1f, p.R); x0 = p.X; z0 = p.Z; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, cam.Yaw)); yaw0 = cam.Yaw; if (Input.IsActionJustPressed("bite")) c.Bites++;
    }
    static string PowerName(Power p) => p switch { Power.Atomic => "Atomic Breath", Power.Dash => "Dash", Power.Stomp => "Stomp", Power.Sweep => "Tail Sweep", _ => "Heat Ray" };

    void Finish()
    {
        var w = game.World; var M = w.Match; var p = game.Player; game.ProcessMode = ProcessModeEnum.Disabled; bool won = M.Outcome == Outcome.Won; int swallowed = 0; foreach (var m in w.Monsters) if (m != p && !m.Alive) swallowed++;
        var r = new EndResult { Won = M.Outcome != Outcome.Lost, Title = M.Title.Length > 0 ? M.Title : won ? "Victory" : M.Outcome == Outcome.Lost ? "Devoured" : "Time up", Line = M.Line, HeightM = Growth.ModelHeight * p.PeakR, Eaten = p.Eaten, Time = Time(w.Time), Score = M.Score > 0 ? $"{M.Score:N0}" : "", Best = M.Best, Stars = M.Stars };
        r.More.AddRange(M.Table); if (M.Table.Count == 0 && w.Monsters.Count > 1) r.More.Add(("Rivals gone", $"{swallowed} of {w.Monsters.Count - 1}")); ui.ShowEnd(r);
    }
    async void Shot(string file)
    {
        float after = Main.ArgF("after", 4); async System.Threading.Tasks.Task Wait(int k) { for (int i = 0; i < k; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } for (int i = 0; i < 2000 && (game == null ? i < 20 : game.World.Time < after); i++) await Wait(1);
        if (Main.Arg("paused") != null) { ui.SetPaused(true); await Wait(4); } if (Main.Arg("end") != null) { game.World.Match.Stars = 2; game.World.Match.Line = "A picture of the end screen."; game.World.Match.Outcome = Outcome.Won; await Wait(6); }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {game?.Player.R:F2} buses {AudioServer.BusCount}"); GetTree().Quit();
    }
}
