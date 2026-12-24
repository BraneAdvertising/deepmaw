using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Deepmaw.Core.Modes;

namespace Deepmaw.Ui;

/// <summary>
/// The interface alone, with a picture behind it and numbers that move. By hand: godot --path godot demo/ui.tscn
/// Pictures: ... demo/ui.tscn -- --shots=DIR [--only=a,b] [--size=1920x1080]     Checks: ... -- --test     Another HUD: --hud=comic
/// </summary>
public partial class UiDemo : Node
{
    UiRoot ui; TextureRect bg; double t; readonly Dictionary<string, string> arg = new(); int bad;
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; UiSettings.Path = "user://demo_settings.cfg"; foreach (var a in OS.GetCmdlineUserArgs()) { var p = a.TrimStart('-').Split('=', 2); arg[p[0]] = p.Length > 1 ? p[1] : "1"; }
        bool auto = arg.ContainsKey("shots") || arg.ContainsKey("test"); if (auto) foreach (var f in new[] { "demo_settings.cfg", "demo_settings.cfg.bak", "demo_settings.cfg.new", "coach.cfg" }) if (FileAccess.FileExists("user://" + f)) DirAccess.RemoveAbsolute("user://" + f);
        var layer = this.Add(new CanvasLayer { Layer = 0 }); bg = layer.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }); bg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); Back("title");
        ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); ui.OwnsWindow = !auto; AddChild(ui); if (arg.TryGetValue("hud", out var h)) UiSettings.Set("hud", () => UiSettings.HudLook = h, GetWindow());
        ui.Start += m => { Back("city_" + (m.Hour > 20 ? "night" : "day")); if (m.Hour is > 17 and < 20) Back("sea_sunset"); Fill(4.2f, 0); ui.ShowPlay(); }; ui.Restarted += () => ui.ShowPlay(); ui.ToTitle += () => Back("title"); if (!arg.ContainsKey("test")) All(); if (arg.ContainsKey("shots")) _ = Shots(); else if (arg.ContainsKey("test")) _ = Test();
    }
    string told = "";
    void All() { ui.Title.Story = id => told = id + " " + ui.Title.Mine.StoryLevel; ui.Title.AllChapters = true; ui.Title.Mine = new(); ui.Title.Together = (where, who, n) => told = $"{where} {who} {n}"; ui.Title.Home(); }
    void Back(string n) { var p = $"res://ui/demo/{n}.jpg"; bg.Texture = ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null; }
    static ImageTexture map; static ImageTexture Map()
    {
        if (map != null) return map; const int n = 360; var im = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var p = new Vector2(x - n / 2, y - n / 2) / (n / 2f); float a = p.Angle(), r = p.Length() / (0.7f + 0.07f * Mathf.Sin(a * 3 + 1) + 0.04f * Mathf.Sin(a * 7)); var c = r > 1.06f ? new Color("0f4a63") : r > 1 ? new Color("2a8aa0") : r > 0.94f ? new Color("c8b98a") : new Color("4c7d50"); if (r < 0.62f && x % 19 > 4 && y % 19 > 4) c = new Color("b9b2a2"); im.SetPixel(x, y, c); }
        return map = ImageTexture.CreateFromImage(im);
    }
    void Fill(float height, int stage)
    {
        var s = ui.Hud.S; s.HeightM = height; s.EatsUpToM = height * 0.55f; s.Form = height < 5 ? "Mawlet" : height < 13 ? "Trenchling" : "Abyssal Titan"; s.Health = stage == 0 ? 0.92f : 0.48f; s.Growth = 0.62f; s.Mode = "Duel"; s.Clock = "7:42"; s.World = 0.13f; s.Progress = "13 % of the island devoured"; s.Map = Map(); s.Yaw = -1.1f;
        s.Rivals.Clear(); s.Rivals.Add(new() { Species = "gormaul", Name = "GORMAUL", HeightM = height * 1.5f, Ratio = 0.67f, Health = 0.8f }); if (stage > 0) { s.Rivals.Add(new() { Species = "skritch", Name = "SKRITCH", HeightM = height * 0.7f, Ratio = 1.43f, Health = 0.35f }); s.Rivals.Add(new() { Species = "ferrox", Name = "FERROX", HeightM = height * 1.1f, Ratio = 0.91f }); }
        s.Dots.Clear(); s.Dots.Add(new() { X = 0.4f, Y = 0.62f, Me = true, Species = "deepmaw" }); s.Dots.Add(new() { X = 0.7f, Y = 0.35f, Species = "gormaul" }); s.Goals.Clear(); s.GoalsTitle = ""; int[] need = { 120, 3, 40, 1, 2 }, have = { 34, 1, 0, 0, 1 }; for (int i = 0; i < 5; i++) { var p = s.Powers[i]; p.Need = need[i]; p.Have = have[i]; p.Level = 0; p.Cooldown = 0; if (stage > 0) { p.Level = i == 0 ? 1 : 2; p.CooldownMax = i == 0 ? 270 : 8; p.Cooldown = i == 0 ? 83 : i == 2 ? 5.2f : 0; } }
        s.Marks.Clear(); s.Mult = 1; if (stage > 0) { s.Mult = 6; s.MultNext = 0.4f; s.MultLeft = 0.7f; s.Score = 8250; Signs(); }
        ui.Hud.Redraw();
    }
    void Signs() { var m = ui.Hud.S.Marks; m.Clear(); m.Add(new() { Kind = HudState.MarkKind.Prize, X = 0.62f, Y = 0.5f, Species = "deepmaw", Text = "140 m" }); m.Add(new() { Kind = HudState.MarkKind.Bounty, Off = true, Angle = 3.0f, Species = "skritch", Text = "Bounty  900 m" }); m.Add(new() { Kind = HudState.MarkKind.Rival, Off = true, Angle = 3.1f, Species = "gormaul", Text = "GORMAUL  1.2 km" }); m.Add(new() { Kind = HudState.MarkKind.Rival, Off = true, Angle = 3.2f, Species = "ferrox", Text = "FERROX  640 m" }); }
    void Fighting(bool held) { var s = ui.Hud.S; s.Marks.Clear(); s.Held = held; s.Shove = !held; s.Share = held ? 0.45f : 0.66f; s.Lost = "Growing back: left arm, tail"; s.Powers[4].Heat = 0.4f; s.Rivals[0].Word = "Attacks you now"; s.Rivals[0].Alarm = 2; ui.Hud.Redraw(); }
    void OnFoot(int danger)
    {
        Fill(4.2f, 1); var s = ui.Hud.S; s.Mode = "Survival"; s.Progress = "until the helicopter comes"; s.Mult = 1; s.Foot = new() { Danger = danger, Stamina = 0.7f, Flares = 2, Use = "Set off the car alarm", Sprint = true }; s.Rivals.RemoveAt(2); s.Rivals[0].Word = "Hunting you, 25 m"; s.Rivals[0].Alarm = 2; s.Rivals[1].Word = "Feeding, 410 m"; ui.Hud.Redraw();
    }
    void Goals() { var s = ui.Hud.S; s.Clock = ""; s.Mode = "Chapter 3, Most Wanted"; s.GoalsTitle = "Most Wanted"; s.Goals.Clear(); s.Goals.Add(new() { Text = "Eat people", Count = "10/10", Done = true }); s.Goals.Add(new() { Text = "Eat police officers", Count = "1/2" }); s.Goals.Add(new() { Text = "Grow to " + UiSettings.Length(3.7f), Count = "47 %" }); s.Goals.Add(new() { Text = "Lose the police", Count = "wanted" }); s.Goals.Add(new() { Text = "or outgrow them: " + UiSettings.Length(6.8f), Count = "26 %", Optional = true }); }
    public override void _Process(double dt)
    {
        t += dt; if (arg.ContainsKey("shots") || arg.ContainsKey("test") || !ui.Playing || GetTree().Paused) return; var d = ui.Hud.Coach.Did; var v = Input.GetVector("left", "right", "forward", "back"); d.Walked += v.Length() * (float)dt * 2; if (Input.IsActionJustPressed("bite")) { d.Bites++; d.Eaten += 2; } foreach (var p in ui.Hud.S.Powers) p.Cooldown = Mathf.Max(0, p.Cooldown - (float)dt); ui.Hud.S.Growth = (float)(t * 0.05 % 1);
        if (Input.IsKeyPressed(Key.F1)) Fill(46, 1); if (Input.IsKeyPressed(Key.F2)) UiSettings.Set("hud", () => UiSettings.HudLook = UiSettings.HudLook == "quiet" ? "comic" : "quiet", GetWindow());
    }
    public override void _UnhandledInput(InputEvent e) { if (ui.Playing && e is InputEventMouseMotion m) ui.Hud.Coach.Did.Turned += m.Relative.Length() * 0.002f; }

    // ------------------------------------------------------------------ pictures
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Shot(string n) { if (arg.TryGetValue("only", out var o) && Array.IndexOf(o.Split(','), n) < 0) return; await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); im.SavePng($"{arg["shots"]}/{n}.png"); GD.Print("shot ", n, " ", im.GetSize()); }
    async Task Shots()
    {
        try
        {
            if (arg.TryGetValue("size", out var z)) { var p = z.Split('x'); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(p[0]), int.Parse(p[1])); await Frames(5); } var T = ui.Title;
            await Frames(20); await Shot("title"); T.OpenSetup(ModeKind.Duel, "Duel"); await Shot("setup"); T.Home(); T.OpenHowTo(); await Shot("howto"); for (int i = 0; i < 4; i++) { T.Home(); T.OpenSettings(i); await Shot("settings_" + new[] { "picture", "sound", "controls", "game" }[i]); }
            foreach (var look in new[] { "quiet", "comic" })
            {
                UiSettings.Set("hud", () => UiSettings.HudLook = look, GetWindow()); ui.ShowPlay(); ui.Hud.Coach.Busy = true; Back("city_day"); Fill(4.2f, 0); await Shot($"hud_{look}_day"); Back("city_night"); Fill(4.2f, 0); Goals(); await Shot($"hud_{look}_night"); Back("sea_sunset"); Fill(46, 1); await Shot($"hud_{look}_sea");
                if (look != "quiet") continue; Back("city_day"); Fill(4.2f, 0); ui.Hud.Coach.Forget(); ui.Hud.Coach.Busy = false; await Until("move"); await Frames(30); await Shot("coach_move"); var d = ui.Hud.Coach.Did; d.Walked = 9; d.Turned = 9; d.Eaten = 9; d.Bites = 9; ui.Hud.S.Rivals[0].Near = true; await Until("big"); await Frames(30); await Shot("coach_rival"); ui.Hud.S.Rivals.Clear(); await Until("power"); await Frames(30); await Shot("coach_power"); ui.Hud.Coach.Busy = true; ui.Say("Officer", "It is in the harbour. I repeat, it is in the harbour, and it is getting bigger.", 60); await Frames(30); await Shot("subtitles"); ui.Say("", "", 0); await Frames(2);
                ui.SetPaused(true); await Shot("pause"); ui.Pause.OpenSettings(2); await Shot("pause_settings"); ui.SetPaused(false);
            }
            foreach (var look in new[] { "quiet", "comic" }) { UiSettings.Set("hud", () => UiSettings.HudLook = look, GetWindow()); ui.ShowPlay(); ui.Hud.Coach.Busy = true; Back("city_day"); OnFoot(2); await Shot($"foot_{look}"); } ui.Hud.S.Foot = null; ui.ShowPlay(); ui.Hud.Coach.Busy = true; foreach (var look in new[] { "quiet", "comic" }) { UiSettings.Set("hud", () => UiSettings.HudLook = look, GetWindow()); ui.Hud.Coach.Busy = true; Fill(4.2f, 1); Fighting(true); await Shot($"fight_{look}"); } Fighting(false); await Shot("fight_shove"); { var q = ui.Hud.S; q.Held = q.Shove = false; q.Lost = ""; q.Powers[4].Heat = 1; } ui.ShowTitle(); T.OpenSetup(ModeKind.Survival, "Survival"); await Shot("setup_survival"); T.Home(); T.OpenStory(); await Shot("story_new"); T.Home(); foreach (var c in new[] { "spawn", "beach", "wanted" }) T.Mine.Done.Add(c); T.OpenStory(); await Shot("story"); T.Home(); T.OpenTogether(); await Shot("together"); T.TogetherSays("Nobody answers at that address."); await Shot("together_says");
            Back("sea_sunset"); ui.ShowEnd(new EndResult { Title = "Victory", Line = "You swallowed GORMAUL whole.", HeightM = 46, Eaten = 1284, Time = "6:12", More = { ("Island devoured", "31 %"), ("Buildings razed", "87"), ("Rivals swallowed", "1"), ("Best frenzy", "\u00d76") }, Score = "12,840", Best = true, News = "New: your fastest win: 6:12, the first GORMAUL you swallowed" }); await Shot("end");
        }
        catch (Exception e) { GD.PrintErr(e); }
        GetTree().Quit();
    }
    async Task Until(string step) { for (int i = 0; i < 900 && ui.Hud.Coach.Now != step; i++) { ui.Hud.Coach.Tick(0.05); if (i % 10 == 0) await Frames(1); } }

    // ------------------------------------------------------------------ checks (no eyes needed)
    void Ok(bool c, string what, object x = null) { GD.Print(c ? "PASS " : "FAIL ", what, x != null ? "  " + x : ""); if (!c) bad++; }
    async Task Press(Key k) { foreach (var down in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down }); await Frames(2); } }
    async Task PadPress(JoyButton b) { foreach (var down in new[] { true, false }) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = down }); await Frames(2); } }
    string Focus => GetViewport().GuiGetFocusOwner()?.Name ?? "";
    async Task Test()
    {
        try
        {
            await Frames(10); Ok(Focus == "Hunt", "the title screen starts with a focus", Focus); await Press(Key.Down); Ok(Focus == "Settings", "arrow down", Focus); await Press(Key.Enter); Ok(Focus == "tab_Picture", "Enter opens the settings", Focus); await PadPress(JoyButton.RightShoulder); await PadPress(JoyButton.RightShoulder); Ok(Focus == "tab_Controls", "RB turns the page", Focus); Ok(UiSettings.Label("stomp") == "A", "the screen speaks gamepad after a gamepad button", UiSettings.Label("stomp")); await PadPress(JoyButton.B); Ok(Focus == "Settings", "B goes back to the item it came from", Focus);
            await Press(Key.Enter); ui.Title.OpenSettings(2); await Frames(2); var kb = (Button)FindChild("key_run", true, false); kb.EmitSignal(BaseButton.SignalName.Pressed); await Press(Key.V); Ok(UiSettings.KeyOf("run") == Key.V && InputMap.ActionGetEvents("run").Count == 2, "a key is changed, the gamepad button stays", UiSettings.KeyOf("run")); kb.EmitSignal(BaseButton.SignalName.Pressed); await Press(Key.Q); Ok(UiSettings.KeyOf("run") == Key.Q && UiSettings.KeyOf("atomic") == Key.V, "a key in use changes places"); kb.EmitSignal(BaseButton.SignalName.Pressed); await Press(Key.Escape); Ok(UiSettings.KeyOf("run") == Key.Q && kb.IsVisibleInTree(), "Escape only stops waiting");
            Input.ActionRelease("run"); await Frames(1); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.Q, Pressed = true }); await Frames(2); Ok(Input.IsActionPressed("run") && !Input.IsActionPressed("atomic"), "the changed key acts"); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.Q, Pressed = false }); await Frames(2);
            UiSettings.Set("fov", () => UiSettings.Fov = 74, GetWindow()); UiSettings.Load(); Ok(UiSettings.Fov == 74 && UiSettings.KeyOf("run") == Key.Q, "settings are read back from the file"); UiSettings.ResetKeys(); Ok(UiSettings.KeyOf("run") == Key.Shift, "Reset keys");
            MatchSetup got = null; ui.Start += m => got = m; ui.Title.Home(); await Frames(2); Ok(Focus == "Hunt", "home again", Focus); await Press(Key.Enter); Ok(Focus == "Duel", "Hunt opens on Duel", Focus); await Press(Key.Enter); Ok(Focus.StartsWith("m_"), "the set-up opens on the monsters", Focus); for (int i = 0; i < 12 && Focus != "start"; i++) await Press(Key.Down); Ok(Focus == "start", "Start is reached with the arrows", Focus); await Press(Key.Enter); Ok(got is { Rules: { Kind: ModeKind.Duel, Rivals.Count: 1, Length: 480 } } && ui.Playing && ui.Hud.Visible, "Start starts a duel"); 
            var c = ui.Hud.Coach; c.Forget(); await Until("move"); Ok(c.Now == "move", "the coach begins with moving"); c.Did.Walked = 9; ui.Hud.S.Rivals.Clear(); await Until("look"); c.Did.Turned = 9; await Until("eat"); c.Did.Eaten = 9; await Until("bite"); c.Did.Bites = 9; await Until("power"); Ok(c.Now == "power" && c.Pointed == "atomic", "then look, eat, bite and the first claw", c.Pointed); ui.Hud.S.Rivals.Add(new() { Name = "GORMAUL", Species = "gormaul", Ratio = 0.6f }); for (int i = 0; i < 5; i++) c.Tick(0.1); bool far = c.Now != "big"; ui.Hud.S.Rivals[0].Near = true; c.Tick(0.1); Ok(far && c.Now == "big", "a bigger rival is a warning only when it is near, and then at once", c.Now); ui.Hud.S.Rivals.Clear(); c.Restart(); for (int i = 0; i < 100; i++) c.Tick(0.1); c.Restart(); for (int i = 0; i < 60; i++) c.Tick(0.1); Ok(c.Now is "" or "power", "what was learned does not come back", c.Now);
            await Press(Key.Escape); Ok(GetTree().Paused && ui.Pause.Visible && Focus == "Resume", "Escape pauses, Resume has the focus", Focus); await Press(Key.Down); await Press(Key.Down); await Press(Key.Enter); Ok(Focus == "tab_Picture", "settings in the pause menu", Focus); await Press(Key.Escape); Ok(GetTree().Paused && Focus == "Settings", "Escape goes back to the list", Focus); await Press(Key.Escape); Ok(!GetTree().Paused && !ui.Pause.Visible, "and then to the game");
            foreach (var (w, h, k) in new[] { (1280, 720, 1f), (1920, 1080, 1.2f), (2560, 1440, 1.6f), (3440, 1440, 1.6f), (3840, 2160, 2.4f) }) Ok(Mathf.Abs(UiSettings.Scale(new Vector2I(w, h)) - k) < 0.02f, $"size at {w}x{h}", UiSettings.Scale(new Vector2I(w, h)));
            int again = 0; ui.Restarted += () => again++; ui.ShowEnd(new EndResult()); await Frames(3); await Press(Key.Enter); Ok(again == 0, "a key held at the end presses nothing"); for (int i = 0; i < 600 && again == 0; i++) { await Frames(1); if (i % 40 == 39) await Press(Key.Enter); } Ok(again == 1, "Play again after a moment");
            GetWindow().Size = new Vector2I(1280, 720); ui.ShowPlay(); Fill(4.2f, 1); Goals(); await Frames(5); { var a = ui.Hud.Arrows.ToArray(); bool apart = true; for (int i = 0; i < a.Length; i++) for (int j = 0; j < i; j++) if (Mathf.Abs(a[i].X - a[j].X) < 130 && Mathf.Abs(a[i].Y - a[j].Y) < 46) apart = false; bool free = Array.TrueForAll(a, p => p.Y > 176 + 40 + 24 * 5 && p.Y < ui.Hud.Size.Y - 190); Ok(a.Length == 3 && apart && free, "three arrows on one side: apart, under the goals, over the frenzy", string.Join(" ", a) + " in " + ui.Hud.Size); }
            {
                Button B(string n) => (Button)ui.Title.FindChild(n, true, false); void Hit(string n) => B(n).EmitSignal(BaseButton.SignalName.Pressed); ui.ShowTitle(); All(); ui.Title.OpenStory(); await Frames(3); Ok(B("ch_beach").Disabled && !B("ch_spawn").Disabled, "story: only chapter 1 is open at first"); Hit("continue"); Ok(told == "spawn Normal", "story: starts chapter 1", told); ui.Title.Mine.Done.Add("spawn"); ui.Title.Mine.StoryLevel = Level.Hard; ui.Title.Home(); ui.Title.OpenStory(); await Frames(3); Ok(!B("ch_beach").Disabled && B("ch_wanted").Disabled, "story: the next one opens when one is done"); Hit("continue"); Ok(told == "beach Hard", "story: Continue goes on, with the difficulty", told);
                Hit("over"); bool kept = ui.Title.Mine.Done.Count > 0; Hit("over"); await Frames(3); Ok(kept && ui.Title.Mine.Done.Count == 0, "story: starting over has to be pressed twice"); ui.Title.Home(); ui.Title.OpenTogether(); await Frames(3); Hit("o_3"); Hit("host"); Ok(told == "host deepmaw 3", "together: host", told); ((LineEdit)ui.Title.FindChild("address", true, false)).Text = " 10.0.0.9 "; Hit("join"); Ok(told.StartsWith("10.0.0.9 "), "together: join an address", told);
                bool left = false; ui.Title.LeftTogether = () => left = true; await Press(Key.Escape); await Frames(5); Ok(left, "together: going back gives up connecting"); ui.ShowPlay(); ui.Live = true; ui.SetPaused(true); Ok(!GetTree().Paused && ui.Pause.Visible, "together: the menu does not stop the match"); ui.SetPaused(false); ui.Live = false;
            }
            ui.ShowTitle(); ui.Title.OpenSetup(ModeKind.Survival, "Survival"); MatchSetup hunt = null; ui.Start += m => hunt = m; await Frames(3); ((Button)ui.Title.FindChild("start", true, false)).EmitSignal(BaseButton.SignalName.Pressed); Ok(hunt?.Rules is { Kind: ModeKind.Survival, Length: 300 } r && r.Rivals.Count == 2 && r.Rivals[0].Species != r.Rivals[1].Species, "Survival: Start hands over its rules", $"{hunt?.Rules.Rivals.Count} monsters");
            ui.ShowPlay(); OnFoot(2); ui.Hud.Coach.Busy = false; ui.Hud.Coach.Restart(); bool wrong = false, seen = false; for (int i = 0; i < 1200; i++) { ui.Hud.Coach.Tick(0.05); wrong |= ui.Hud.Coach.Now is "eat" or "bite" or "big" or "prey" or "power"; seen |= ui.Hud.Coach.Now == "seen"; } Ok(seen && !wrong, "on foot the coach speaks of hiding, not of eating"); ui.Hud.S.Foot = null; ui.Hud.S.Rivals.Clear(); ui.Hud.Coach.Busy = true;
            await Frames(5); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 2000; i++) ui.Hud.Redraw(); Ok(sw.Elapsed.TotalMilliseconds / 2000 < 0.1, "looking at the HUD's numbers costs under 0.1 ms", $"{sw.Elapsed.TotalMilliseconds / 2000:0.0000} ms");
        }
        catch (Exception e) { GD.PrintErr(e); bad++; }
        GD.Print(bad == 0 ? "ui: all PASS" : $"ui: {bad} FAIL"); GetTree().Quit(bad);
    }
}
