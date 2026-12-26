using System.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// Walks through the whole program as a player does, only with presses of keys or of a gamepad's buttons: title, every settings page, how to play, a chapter, every mode with its pause menu, a hosted match, and back to the title each time.
///   DEEPMAW --tour=DIRECTORY [--pad] [--only=duel,settings]      saves a picture of every stop and prints TOUR ok / TOUR FLAW; the last line counts the flaws. The player's settings and save are not touched.
/// </summary>
public partial class Tour : Node
{
    string dir; bool pad; int flaws, stops; string[] only; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; dir = Main.Arg("tour"); pad = Main.Arg("pad") != null; only = Main.Arg("only")?.Split(','); DirAccess.MakeDirRecursiveAbsolute(dir); _ = Go(); }

    // ---- what a hand does
    async Task Wait(double s) { ulong t = Time.GetTicksMsec(); do await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); while (Time.GetTicksMsec() - t < s * 1000); }
    async Task Pictures(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    static InputEvent Event(string a, bool pad, bool down)
    {
        if (pad) { var b = a switch { "up" => JoyButton.DpadUp, "down" => JoyButton.DpadDown, "left" => JoyButton.DpadLeft, "right" => JoyButton.DpadRight, "ok" => JoyButton.A, "back" => JoyButton.B, "next" => JoyButton.RightShoulder, "pause" => JoyButton.Start, _ => JoyButton.Invalid }; if (b == JoyButton.Invalid) { int p = UiSettings.PadOf(a); return p >= UiSettings.Trigger ? new InputEventJoypadMotion { Axis = (JoyAxis)(p - UiSettings.Trigger), AxisValue = down ? 1 : 0 } : new InputEventJoypadButton { ButtonIndex = (JoyButton)p, Pressed = down }; } return new InputEventJoypadButton { ButtonIndex = b, Pressed = down }; }
        var k = a switch { "up" => Key.Up, "down" => Key.Down, "left" => Key.Left, "right" => Key.Right, "ok" => Key.Enter, "back" or "pause" => Key.Escape, "next" => Key.Right, _ => UiSettings.KeyOf(a) }; return new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down };
    }
    async Task Press(string a) { Input.ParseInputEvent(Event(a, pad, true)); await Pictures(2); Input.ParseInputEvent(Event(a, pad, false)); await Pictures(2); if (Main.Arg("tell") != null) GD.Print($"TOUR      {a} -> {Focus()}"); }
    void Stick(float v) { if (pad) Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = -v }); else Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = v > 0 }); }

    // ---- what an eye sees
    UiRoot Ui() { UiRoot best = null; foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is UiRoot u && u.Visible && !u.IsQueuedForDeletion()) best = u; return best; }
    string Focus() => GetViewport().GuiGetFocusOwner() is { } c && c.IsVisibleInTree() ? c.Name : "";
    void Ok(bool good, string what, string more = "") { if (!good) flaws++; GD.Print($"TOUR {(good ? "ok  " : "FLAW")} {what}{(more.Length > 0 ? "  " + more : "")}"); }
    /// <summary>Down, down, down until the light stands on it.</summary>
    async Task<bool> Reach(string name, string way = "down", int most = 45) { for (int i = 0; i < most && Focus() != name; i++) await Press(way); bool there = Focus() == name; if (!there) Ok(false, $"cannot reach {name}", $"light on '{Focus()}'"); return there; }
    async Task<bool> Until(Func<bool> f, double most) { ulong t = Time.GetTicksMsec(); ulong z = Time.GetTicksMsec(); while (!f() && Time.GetTicksMsec() - t < most * 1000) { await Pictures(1); ulong n = Time.GetTicksMsec(); if (n - z > 5000) GD.Print($"TOUR      one picture took {(n - z) / 1000f:0.0} s"); z = n; } return f(); }
    async Task Shot(string name)
    {
        await Pictures(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{++stops:00}_{name}.png"); Fits(name);
    }
    /// <summary>Words that are cut off by the window, and buttons nobody can see all of.</summary>
    void Fits(string where)
    {
        if (Ui() is not { } u) return; var win = GetViewport().GetVisibleRect(); string bad = ""; foreach (var n in u.FindChildren("*", "Control", true, false)) if (n is Label or Button && n is Control c && c.IsVisibleInTree() && c.Size.X > 1 && !Scrolled(c)) { var r = c.GetGlobalRect(); if (r.Position.X < -1 || r.Position.Y < -1 || r.End.X > win.End.X + 1 || r.End.Y > win.End.Y + 1) bad += (c is Button b ? b.Text : ((Label)c).Text) + "; "; } if (bad.Length > 0) Ok(false, $"{where}: outside the window", bad);
    }
    static bool Scrolled(Control c) { for (Node n = c.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer) return true; return false; }
    /// <summary>What is left in memory on the title after a match (--times=5 plays the same modes again and again).</summary>
    static void Memory(string from)
    {
        for (int i = 0; i < 2; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); } double M(Performance.Monitor q) => Performance.GetMonitor(q) / 1048576; GD.Print($"MEMORY after {from}: program {System.Environment.WorkingSet / 1048576} MB, .NET {GC.GetTotalMemory(true) / 1048576} MB, engine {M(Performance.Monitor.MemoryStatic):0} MB, card {M(Performance.Monitor.RenderVideoMemUsed):0} MB (pictures {M(Performance.Monitor.RenderTextureMemUsed):0}, buffers {M(Performance.Monitor.RenderBufferMemUsed):0}), objects {Performance.GetMonitor(Performance.Monitor.ObjectCount)}, resources {Performance.GetMonitor(Performance.Monitor.ObjectResourceCount)}, nodes {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)}, orphans {Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount)}");
    }
    async Task Title(string from) { bool home = await Until(() => Ui() is { Title: { } t } && t.IsVisibleInTree(), 60); Ok(home, "back on the title after " + from); await Pictures(5); Memory(from); for (int i = 0; i < 4 && Focus() is not ("Hunt" or "Story" or "Together" or "Settings" or "How_to_play" or "Credits"); i++) await Press("back"); Ok(Focus() is "Hunt" or "Story" or "Together" or "Settings" or "How_to_play" or "Credits", "the light is on the title's list", Focus()); }
    async Task Top() { for (int i = 0; i < 12; i++) await Press("up"); }

    // ---- the way
    bool Want(string s) => only == null || Array.IndexOf(only, s) >= 0;
    async Task Go()
    {
        try
        {
            await Until(() => Ui()?.Title.IsVisibleInTree() == true, 60); await Wait(1); await Press("down"); await Press("up"); Ok(UiSettings.PadInUse == pad, "the pictures show the device in hand"); if (only is { Length: 1 } && only[0] == "chapters") { await Chapters(); GD.Print($"TOUR {(flaws == 0 ? "all ok" : flaws + " FLAWS")}, chapters"); QuitGuard.Now(GetTree(), flaws); return; } await Wait(Main.ArgF("look", 8)); await Shot("title");
            if (Want("settings")) await Settings(); if (Want("howto")) { await Reach("How_to_play"); await Press("ok"); await Shot("howto"); await Press("back"); await Title("how to play"); await Top(); }
            if (Want("credits")) { await Reach("Credits"); await Press("ok"); await Pictures(3); Ok(Focus() == "credits" && GetTree().Root.FindChild("credits", true, false) is CreditsPage { Works: > 100 }, "credits: the list is in the package", Focus()); for (int k = 0; k < 6; k++) await Press("down"); await Shot("credits"); await Press("back"); await Title("credits"); await Top(); }
            if (Want("story")) await Story(); for (int again = (int)Main.ArgF("times", 1); again > 0; again--) foreach (var (m, item) in new[] { (ModeKind.Duel, "Duel"), (ModeKind.Feast, "Feast"), (ModeKind.Free, "Free_Play"), (ModeKind.Survival, "Survival") }) if (Want(m.ToString().ToLower())) await Match(m, item); if (Want("maker")) await Maker(); if (Want("together")) await Together();
        }
        catch (Exception e) { Ok(false, "the tour broke off", e.ToString()); }
        GD.Print($"TOUR {(flaws == 0 ? "all ok" : flaws + " FLAWS")}, {stops} pictures, {(pad ? "gamepad" : "keys")}, {clock.Elapsed.TotalSeconds:0} s"); QuitGuard.Now(GetTree(), flaws);
    }
    async Task Settings()
    {
        await Reach("Settings"); await Press("ok"); await Pictures(4); Ok(Focus().StartsWith("tab_"), "settings: the light is on the tabs", Focus());
        foreach (var (p, i) in new[] { ("picture", 0), ("sound", 1), ("controls", 2), ("game", 3), ("voice", 4) }) { if (i > 0) { await Press("next"); if (!pad) await Press("ok"); } await Shot("settings_" + p); string seen = ""; ulong last = 0; for (int k = 0; k < 30; k++) { await Press("down"); ulong id = GetViewport().GuiGetFocusOwner()?.GetInstanceId() ?? 0; if (id == last) break; last = id; seen = Focus(); } Ok(seen.Length > 0 && !seen.StartsWith("tab_"), $"settings {p}: down goes into the page", seen); await Shot("settings_" + p + "_end"); for (int k = 0; k < 40 && !Focus().StartsWith("tab_"); k++) await Press("up"); Ok(Focus().ToLower() == "tab_" + p, $"settings {p}: up comes back to its own tab", Focus()); }
        await Press("back"); await Title("settings"); await Top();
    }
    async Task Pause(string name, bool settings)
    {
        await Press("pause"); await Pictures(4); var u = Ui(); Ok(u?.Pause.IsVisibleInTree() == true, name + ": the menu opens"); Ok(u?.Hud.Visible == false, name + ": the HUD is gone behind it"); Ok(Focus() == "Resume", name + ": the light is on Resume", Focus()); await Shot(name + "_pause"); if (!settings) return;
        await Reach("Settings"); await Press("ok"); await Shot(name + "_pause_settings"); await Press("back"); await Pictures(3); Ok(Focus() == "Settings", name + ": back from the settings to the list", Focus()); await Press("back"); await Pictures(3); Ok(u?.Pause.Visible == false && u.Hud.Visible, name + ": back closes the menu"); Ok(!GetTree().Paused, name + ": the game goes on"); await Press("pause"); await Pictures(3);
    }
    async Task Leave(string name, string item = "Quit_to_menu") { if (Focus() == item || await Reach(item, item == "Leave" ? "right" : "down", item == "Leave" ? 6 : 45)) await Press("ok"); await Title(name); await Top(); }
    async Task Match(ModeKind m, string item)
    {
        string name = m.ToString().ToLower(); if (!await Reach("Hunt")) return; await Press("ok"); await Pictures(3); if (item == "Duel") await Shot("hunt"); if (!await Reach(item)) return; await Press("ok"); await Pictures(3); await Shot(name + "_setup"); if (await Reach("customize")) { await Press("ok"); await Reach("start"); await Shot(name + "_setup_more"); } else return;
        var t = System.Diagnostics.Stopwatch.StartNew(); await Press("ok"); bool on = await Until(() => Ui()?.Playing == true && Ui().Hud.S.Mode.Length > 0, 90); Ok(on, name + ": START begins the match", $"{t.Elapsed.TotalSeconds:0.0} s"); if (!on) return; string first = Ui().Hud.S.Clock; bool runs = await Until(() => Ui()?.Hud.S.Clock != first, 120); Ok(runs, name + ": the clock runs", $"{t.Elapsed.TotalSeconds:0.0} s after START"); await Pictures(5); Stick(1); await Until(() => Ui().Hud.Coach.Did.Walked > 1.5f, 40); await Shot(name + "_play"); var c = Ui().Hud.Coach.Did; Stick(0); Ok(c.Walked > 0.2f, name + ": it walks", $"{c.Walked:0.0} body lengths");
        foreach (var a in new[] { "bite", "sweep", "atomic", "breath", "jump", "guard" }) await Press(a); await Wait(0.5); await Pause(name, true); await Leave(name);
    }
    /// <summary>The maker from the menu: chosen, begun, a thing typed and made, the menu, and back to the title.</summary>
    async Task Maker()
    {
        if (!await Reach("Hunt")) return; await Press("ok"); await Pictures(3); if (!await Reach("Maker")) return; await Press("ok"); await Pictures(3); await Shot("maker_setup"); if (!await Reach("start")) return; await Press("ok"); GameLink link = (GameLink)GetTree().Root.FindChildren("*", "Node", true, false).First(n => n is GameLink); SurvivalGame Foot() { foreach (var n in link.GetChildren()) if (n is SurvivalGame g && !g.IsQueuedForDeletion()) return g; return null; }
        bool on = await Until(() => Ui() is { Playing: true, Busy: false } u && u.Hud.S.Mode == "Maker" && Foot()?.Maker != null, 240); Ok(on, "maker: START begins the night"); if (!on) return; await Wait(1.5); await Shot("maker_hint"); static void Type(Key k, long c) { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = down ? c : 0, Pressed = down }); }
        if (pad)
        {   /* no keys on a controller: the wheel is held open, pointed at a thing, let go */
            static void Stick2(float x, float y) { foreach (var (a, v) in new[] { (JoyAxis.RightX, x), (JoyAxis.RightY, y) }) Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = v }); } Input.ParseInputEvent(Event("breath", true, true)); await Wait(0.4); Stick2(1, 0); await Wait(1); await Shot("maker_wheel"); Input.ParseInputEvent(Event("breath", true, false)); await Pictures(2); Stick2(0, 0);
        }
        else { Type(Key.T, 't'); await Pictures(3); foreach (char c in "piano") { Type(Key.A + (c - 'a'), c); await Pictures(2); } await Wait(1); await Shot("maker_typed"); Type(Key.Enter, 0); } bool made = await Until(() => Foot().Maker.Count == 1, 20); Ok(made, pad ? "maker: what the wheel points at is made" : "maker: what is typed is made", string.Join(' ', Foot().Maker.Used.Keys)); await Wait(0.5); await Shot("maker_made");
        /* once more: spelled on the board with the gamepad, or the last phrase by the arrow key and one word nobody knows */
        async Task Pad1(JoyButton b) { foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = b, Pressed = down }); await Pictures(2); } }
        await Wait(1.5); if (pad) { await Pad1(JoyButton.LeftShoulder); await Pictures(3); await Shot("maker_board"); /* from G: to H, over to N, and back up; then the offer */ foreach (var b in new[] { JoyButton.DpadUp, JoyButton.DpadRight, JoyButton.DpadRight, JoyButton.DpadRight, JoyButton.DpadRight, JoyButton.A }) await Pad1(b); await Wait(0.6); await Shot("maker_spelled"); await Pad1(JoyButton.RightShoulder); await Wait(0.8); await Shot("maker_offer"); foreach (float v in new[] { 1f, 0f }) { Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.TriggerRight, AxisValue = v }); await Pictures(2); } }
        else { Type(Key.T, 't'); await Pictures(3); Type(Key.Up, 0); await Wait(0.8); await Shot("maker_again"); foreach (char c in " with laser eyes") { Type(c == ' ' ? Key.Space : Key.A + (c - 'a'), c); await Pictures(1); } await Wait(1); await Shot("maker_unknown"); Type(Key.Enter, 0); }
        bool twice = await Until(() => Foot().Maker.Count == 2, 25); Ok(twice, pad ? "maker: what is spelled on the board is made" : "maker: the last phrase by the arrow key, and an unknown word, is made", string.Join(' ', Foot().Maker.Used.Keys)); await Wait(0.5); await Shot("maker_twice"); await Pause("maker", false); await Leave("maker"); Ok(Foot() == null, "maker: nothing of it is left behind the title");
    }
    async Task Story()
    {
        if (Focus() != "Story" && !await Reach("Story", "up", 8)) return; await Press("ok"); await Shot("story"); if (!await Reach("continue", "up", 6)) return; var before = Ui(); await Press("ok"); await Until(() => Ui() is { Busy: true } u && u != before, 90); await Shot("story_loading"); bool on = await Until(() => Ui() is { Busy: false, Playing: true } u && u != before, 600); Ok(on, "story: a chapter opens"); if (!on) return; await Wait(5); await Shot("story_scene"); for (int i = 0; i < 14 && Ui()?.Hud.Visible != true; i++) { await Press("jump"); await Wait(1.5); } Ok(Ui()?.Hud.Visible == true, "story: the scenes can be skipped"); await Wait(1); Stick(1); await Wait(3); await Shot("story_play"); Stick(0); await Pause("story", false); await Leave("story");
    }
    /// <summary>--only=chapters: every chapter opened, its clock seen to move, the menu opened, the clock seen to stand still, the settings seen to reach camera and hands. Runs without a screen.</summary>
    async Task Chapters()
    {
        var link = (GameLink)GetTree().Root.FindChildren("*", "Node", true, false).First(n => n is GameLink); Deepmaw.Story.StoryGame Game() { foreach (var n in link.GetChildren()) if (n is Deepmaw.Story.StoryGame g && !g.IsQueuedForDeletion()) return g; return null; }
        foreach (var c in Core.Progress.StoryMap.Chapters)
        {
            string who = $"chapter {c.N}"; link.OpenChapter(c.Id); bool up = await Until(() => Game() is { Warming: false } g && g.Run != null && Ui() is { Playing: true, Busy: false }, 200); Ok(up, who + ": opens"); if (!up) continue; var g = Game(); var u = Ui();
            float a = g.Felt.Clock; bool moves = await Until(() => Math.Abs(g.Felt.Clock - a) > 0.3f, 30); UiSettings.LookSpeed = 2; UiSettings.InvertLook = true; UiSettings.Fov = 77; UiSettings.Touch("look"); var f = g.Felt; Ok(Math.Abs(f.Fov - ChaseCamera.Lens(77)) < 0.01f && Math.Abs(f.Mouse - 0.0052f) < 1e-5f && f.Invert, who + ": look speed, invert and field of view arrive", $"{f}"); UiSettings.LookSpeed = 1; UiSettings.InvertLook = false; UiSettings.Fov = 62; UiSettings.Touch("look");
            u.SetPaused(true); await Pictures(2); float b = g.Felt.Clock; await Wait(1.5); float d = g.Felt.Clock - b; Ok(moves && u.Pause.Visible && d == 0, who + ": the clock moves, and stands still behind the menu", $"{d:0.00} s"); u.SetPaused(false); float e = g.Felt.Clock; Ok(await Until(() => Math.Abs(g.Felt.Clock - e) > 0.1f, 20), who + ": and goes on after it"); link.RemoveChild(g); g.QueueFree(); await Pictures(4);
        }
    }
    async Task Together()
    {
        if (!await Reach("Together")) return; await Press("ok"); await Wait(1); await Shot("together"); if (!await Reach("host")) return; await Press("ok"); await Shot("host"); if (!await Reach("open")) return; await Press("ok"); bool on = await Until(() => Ui() is { Busy: false } u && u.Party.Visible, 240); Ok(on, "together: the lobby opens"); if (!on) return; await Wait(1.5); await Shot("lobby"); Ok(Ui().Party.FindChild("Leave", true, false) is Button { Disabled: false }, "together: the light is in the lobby, Leave can be pressed", Focus()); Ok(Focus().Length > 0, "together: a light is on", Focus()); await Press("pause"); await Pictures(4); Ok(Ui().Pause.IsVisibleInTree() && !Ui().Party.Visible, "together: the menu opens over the lobby"); Ok(!GetTree().Paused, "together: the match goes on behind the menu"); await Shot("lobby_pause"); await Press("back"); await Pictures(4); Ok(Ui().Party.Visible, "together: back in the lobby"); await Wait(1); await Leave("together", "Leave");
    }
}
