using System;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// The game's first scene (game/start.tscn): title, set-up, match (game/main.tscn), pause, end. It reads World.Match (core/Modes) and the monsters into the HUD and hands the settings to
/// camera and controls; the rules do not know it. With --shot, --bot, --r, --walk or --play on the command line it starts in the match; a picture by --shot shows no HUD unless --hud is given.
/// Pictures of screens: --uishot=file.png [--play] [--paused] [--end] [--after=4]
/// </summary>
public partial class GameLink : Node
{
    static readonly System.Collections.Generic.Dictionary<Species, string[]> Forms = new() { [Species.Deepmaw] = new[] { "Mawlet", "Trenchling", "Deepmaw", "Abyssal Titan" } };
    static readonly string[] Modes = { "Duel", "Feast", "Free Play", "Survival" }; static readonly string[] Names = { "deepmaw", "ferrox", "gormaul", "skritch" };
    UiRoot ui; Main game; ChaseCamera cam; Controls controls; ImageTexture map; TextureRect back; MatchSetup setup; float yaw0, x0, z0; double notice; readonly int[] levels = new int[Powers.Count]; string say = "", saySub = "", daring = ""; int heard; readonly HudState.Goal goal = new();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 20; bool shot = Main.Arg("shot") != null, direct = shot || Main.Arg("uishot") == null && (Main.Arg("bot") ?? Main.Arg("r") ?? Main.Arg("mode") ?? Main.Arg("walk")) != null || Main.Arg("play") != null;
        if (Main.Arg("uishot") != null || shot) UiSettings.Path = "user://no_settings.cfg";   // pictures always look the same
        var l = this.Add(new CanvasLayer { Layer = 0 }); back = l.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Texture = GD.Load<Texture2D>("res://ui/demo/title.jpg") }); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = !shot && Main.Arg("uishot") == null && Main.Arg("size") == null; AddChild(ui); ui.Start += m => { setup = m; Begin(); }; ui.Restarted += Begin; ui.ToTitle += Stop; UiSettings.Changed += Apply;
        if (direct) Begin(); if (shot && Main.Arg("hud") == null) ui.Visible = false; if (Main.Arg("uishot") is string f) Shot(f);
    }
    public override void _ExitTree() => UiSettings.Changed -= Apply;
    void Stop() { if (game != null) { RemoveChild(game); game.QueueFree(); game = null; } back.Visible = true; Input.MouseMode = Input.MouseModeEnum.Visible; }
    void Begin()
    {
        Stop(); game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); game.Setup = setup; game.ProcessMode = ProcessModeEnum.Pausable; AddChild(game); MoveChild(game, 0); setup = game.Setup; back.Visible = false; notice = 0; heard = 0; say = saySub = daring = "";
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
        if (M != null && M.Ending != Ending.None) { Finish(); return; }
        s.Species = Id(p.Species); s.Name = s.Species.ToUpper(); s.Form = FormOf(p); s.HeightM = Growth.ModelHeight * p.R; s.EatsUpToM = p.MaxFood; s.Health = M?.Brawl.Health(p.Id) ?? p.Health; double u = Math.Log(p.R / Growth.StartR) / Math.Log(1.18); s.Growth = (float)(u - Math.Floor(u));
        s.Mode = M == null ? "" : Modes[(int)M.Setup.Kind]; s.Clock = Time(M != null && float.IsFinite(M.Left) ? M.Left : w.Time); bool feast = M?.Setup.Kind == ModeKind.Feast; s.Progress = M != null && !M.Open && M.Minds.Count > 0 ? $"fighting starts in {Time(M.Setup.Truce - M.Elapsed)}" : feast ? $"{M.Devoured * 100:0} % of the island devoured" : $"{p.Eaten:N0} things eaten"; s.World = feast ? M.Devoured : 0; s.Map = map; s.Yaw = Mathf.Pi / 2 - cam.Yaw;
        s.Dots.Clear(); int n = 0; foreach (var m in w.Monsters)
        {
            bool hidden = M != null && M.Minds.Exists(q => q.M == m && q.Hidden); if (m.Alive && !hidden) s.Dots.Add(new() { X = m.X / wide + 0.5f, Y = m.Z / wide + 0.5f, Me = m == p, Species = Id(m.Species) }); if (m == p || hidden) continue; if (s.Rivals.Count <= n) s.Rivals.Add(new()); var r = s.Rivals[n++];
            r.Species = Id(m.Species); r.Name = r.Species.ToUpper(); r.HeightM = Growth.ModelHeight * m.R; r.Health = M?.Brawl.Health(m.Id) ?? m.Health; r.Truce = M != null && !M.Open; r.Ratio = p.R / m.R; r.Dead = !m.Alive; float d = Mathf.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); r.Near = d < 25 * Math.Max(m.R, p.R);
        }
        if (s.Rivals.Count > n) s.Rivals.RemoveRange(n, s.Rivals.Count - n);
        var H = M?.Happenings; string what = H?.Prize != null ? "Eat the glowing core" : H is { Bounty: >= 0 } ? $"Bring down {Words.Name(w.Monsters[H.Bounty].Species)}" : daring; s.Goals.Clear(); s.GoalsTitle = "";
        if (what.Length > 0) { s.GoalsTitle = "Event"; float left = H?.Prize?.Left ?? H?.Left ?? 0; goal.Text = what; goal.Count = Time(MathF.Max(0, left)); s.Goals.Add(goal); }
        for (int i = 0; i < Powers.Count; i++)
        {
            var q = (Power)i; var P = p.Powers; var h = s.Powers[i]; h.Level = P.Level(q); h.Have = P.Have(q); h.Need = P.Need(q); h.NeedHeight = P.NeedR(q, p.R) * Growth.ModelHeight; h.Cooldown = P.Cooldown(q); h.CooldownMax = P.CooldownMax(q); h.Active = P.Active(q);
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
        foreach (var m in w.Monsters) { if (m == p || !m.Alive || M == null || M.Minds.Exists(q => q.M == m && q.Hidden)) continue; bool prize = H != null && H.Bounty == m.Id; Mark(prize ? HudState.MarkKind.Bounty : HudState.MarkKind.Rival, m.X, m.Y + 2.6f * m.R, m.Z, Id(m.Species), prize ? "Bounty  " : Words.Name(m.Species) + "  "); }
        notice -= dt; s.Notice = notice > 0 ? say : ""; s.NoticeSub = notice > 0 ? saySub : "";
        var c = ui.Hud.Coach.Did; c.Eaten = p.Eaten; c.Walked += Mathf.Sqrt((p.X - x0) * (p.X - x0) + (p.Z - z0) * (p.Z - z0)) / Math.Max(0.1f, p.R); x0 = p.X; z0 = p.Z; c.Turned += Math.Abs(Mathf.AngleDifference(yaw0, cam.Yaw)); yaw0 = cam.Yaw; if (Input.IsActionJustPressed("bite")) c.Bites++;
    }
    void Mark(HudState.MarkKind kind, float x, float y, float z, string who, string text)
    {
        var at = new Vector3(x, y, z); var size = GetViewport().GetVisibleRect().Size; bool behind = cam.IsPositionBehind(at); var q = behind ? Vector2.Zero : cam.UnprojectPosition(at) / size; bool off = behind || q.X < 0 || q.X > 1 || q.Y < 0 || q.Y > 1; var l = cam.GlobalTransform.AffineInverse() * at;
        float dx = x - game.Player.X, dz = z - game.Player.Z; ui.Hud.S.Marks.Add(new() { Kind = kind, X = q.X, Y = q.Y, Off = off, Angle = behind ? Mathf.Atan2(MathF.Max(0.2f, MathF.Abs(l.Y)), l.X) : Mathf.Atan2(-l.Y, l.X), Species = who, Text = text + UiSettings.Length(Mathf.Sqrt(dx * dx + dz * dz)) });
    }
    /// <summary>The best score of a mode, kept in user://best.cfg.</summary>
    static bool Best(string mode, double score) { var c = new ConfigFile(); c.Load("user://best.cfg"); if (score <= c.GetValue("best", mode, 0.0).AsDouble()) return false; c.SetValue("best", mode, score); c.Save("user://best.cfg"); return true; }
    static string PowerName(Power p) => p switch { Power.Atomic => "Atomic Breath", Power.Dash => "Dash", Power.Stomp => "Stomp", Power.Sweep => "Tail Sweep", _ => "Heat Ray" };

    void Finish()
    {
        var w = game.World; var M = w.Match; var p = game.Player; if (Main.Arg("shot") == null) game.ProcessMode = ProcessModeEnum.Disabled; var (title, line) = Words.End(M); var r = new EndResult { Won = M.Ending != Ending.Lost, Title = title, Line = line, HeightM = Growth.ModelHeight * p.PeakR, Eaten = p.Eaten, Time = Time(M.Elapsed) };
        foreach (var t in Core.Modes.Stars.Of(M)) { if (t.Done) r.Stars++; r.Goals.Add((Words.Of(t.Goal), t.Done)); } if (M.Minds.Count > 0) { r.More.Add(("Rivals swallowed", $"{M.Kills[p.Id]} of {M.Minds.Count}")); r.More.Add(("Times you fell", $"{M.Falls[p.Id]}")); } if (M.Happenings is { Offered: > 0 } h) r.More.Add(("Events won", $"{h.Won}")); if (p.Frenzy is { Score: > 0 } z) { r.Score = $"{z.Score:N0}"; r.Best = Main.Arg("shot") == null && Main.Arg("uishot") == null && Best(M.Setup.Kind.ToString(), z.Score); if (z.BestMult > 1) r.More.Add(("Best frenzy", $"\u00d7{z.BestMult}")); } ui.ShowEnd(r);
    }
    async void Shot(string file)
    {
        float after = Main.ArgF("after", 4); async System.Threading.Tasks.Task Wait(int k) { for (int i = 0; i < k; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } for (int i = 0; i < 2000 && (game == null ? i < 20 : game.World.Time < after); i++) await Wait(1);
        if (Main.Arg("paused") != null) { ui.SetPaused(true); await Wait(4); } if (Main.Arg("end") != null) { if (game.World.Match != null) Finish(); await Wait(6); }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {game?.Player.R:F2} buses {AudioServer.BusCount}"); GetTree().Quit();
    }
}
