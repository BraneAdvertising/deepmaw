using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>The one settings panel, used by the title screen and the pause menu: five short pages. LB / RB (or Q / E while it is open) turn the page.</summary>
public partial class SettingsPanel : VBoxContainer
{
    public Action<string> Page; readonly List<(Button b, ScrollContainer p)> pages = new(); VBoxContainer page; string waiting; Button waitB; Label note; GridContainer keyGrid; Choice monitors; int at;
    static readonly Dictionary<string, string> Notes = new() { ["low"] = "For laptops and older computers.", ["medium"] = "For most computers.", ["high"] = "The look the game is made for.", ["ultra"] = "For the fastest graphics cards." };

    public override void _Ready()
    {
        SizeFlagsVertical = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 14); var tabs = this.Add(new HBoxContainer()); tabs.AddThemeConstantOverride("separation", 22); var bg = new ButtonGroup();
        foreach (var (n, build) in new (string, Action)[] { ("Picture", Picture), ("Sound", Sound), ("Controls", Controls), ("Game", GamePage), ("Voice", VoicePage) })
        {
            var b = tabs.Add(new Button { Text = n, ToggleMode = true, ButtonGroup = bg, Name = "tab_" + n }); var none = UiStyle.Box(Colors.Transparent, 0, null, 0, 0, 6); var on = UiStyle.Box(Colors.Transparent, 0, null, 0, 0, 6); on.BorderColor = UiStyle.Bone; on.BorderWidthBottom = 3; var hov = UiStyle.Box(Colors.Transparent, 0, null, 0, 0, 6); hov.BorderColor = UiStyle.Lure; hov.BorderWidthBottom = 3;
            b.AddThemeStyleboxOverride("normal", none); b.AddThemeStyleboxOverride("pressed", on); b.AddThemeStyleboxOverride("hover_pressed", on); b.AddThemeStyleboxOverride("hover", hov); b.AddThemeColorOverride("font_pressed_color", Colors.White); b.AddThemeColorOverride("font_hover_pressed_color", Colors.White); b.AddThemeColorOverride("font_color", UiStyle.Dim); b.AddThemeFontOverride("font", UiStyle.Font(800)); b.AddThemeFontSizeOverride("font_size", 17);
            var sc = this.Add(new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, Visible = false, Name = n }); var m = sc.Add(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); foreach (var s in new[] { "left", "right", "top", "bottom" }) m.AddThemeConstantOverride("margin_" + s, s == "right" ? 14 : 4);
            page = m.Add(new VBoxContainer()); page.AddThemeConstantOverride("separation", 12); pages.Add((b, sc)); int i = pages.Count - 1; b.Pressed += () => Open(i); build();
        }
        Open(0); UiSettings.Changed += OnChanged;
    }
    public override void _ExitTree() => UiSettings.Changed -= OnChanged;
    void OnChanged(string what) { if (what is "keys" or "device") DrawKeys(); }
    public void Open(int i) { at = i = (i + pages.Count) % pages.Count; for (int k = 0; k < pages.Count; k++) { pages[k].p.Visible = k == i; pages[k].b.SetPressedNoSignal(k == i); } Way(); }
    /// <summary>Up from the first row comes back to the tab of this page, not to the one that happens to stand above; down from the tab goes into the page.</summary>
    void Way()
    {
        for (int i = 0; i < pages.Count; i++) { var t = pages[i].b; t.FocusNeighborLeft = t.GetPathTo(pages[Mathf.Max(0, i - 1)].b); t.FocusNeighborRight = t.GetPathTo(pages[Mathf.Min(pages.Count - 1, i + 1)].b); }   // in a low window the engine finds Back nearer than the next tab
        var (tab, p) = pages[at]; Control first = null; foreach (var row in p.GetChild(0).GetChild(0).GetChildren()) { foreach (var n in row.FindChildren("*", "Control", true, false)) if (n is Control { FocusMode: FocusModeEnum.All } c) { first ??= c; c.FocusNeighborTop = c.GetPathTo(tab); } if (first != null) break; } if (first != null) tab.FocusNeighborBottom = tab.GetPathTo(first);
    }
    public void FocusFirst() => pages[at].b.GrabFocus();
    public bool Waiting => waiting != null;

    // ------------------------------------------------------------------ rows
    HBoxContainer Row(string name) { var r = page.Add(new HBoxContainer { Name = "row_" + name.Replace(' ', '_') }); r.AddThemeConstantOverride("separation", 14); var l = r.Add(UiStyle.Text(name, 15, 650, new Color(UiStyle.Bone, 0.86f))); l.CustomMinimumSize = new Vector2(130, 34); l.VerticalAlignment = VerticalAlignment.Center; return r; }
    Choice Pick(string name, (string, string)[] opts, string now, Action<string> set, string what) => Row(name).Add(new Choice(opts, now, v => UiSettings.Set(what, () => set(v), GetWindow())));
    void Toggle(string name, string off, string on, bool now, Action<bool> set, string what) => Pick(name, new[] { ("0", off), ("1", on) }, now ? "1" : "0", v => set(v == "1"), what);
    void Slide(string name, float lo, float hi, float step, float now, Func<float, string> say, Action<float> set, string what)
    {
        var r = Row(name); var s = r.Add(new HSlider { MinValue = lo, MaxValue = hi, Step = step, Value = now, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.All }); var v = r.Add(UiStyle.Text(say(now), 14, 800)); v.CustomMinimumSize = new Vector2(52, 0); v.HorizontalAlignment = HorizontalAlignment.Right; v.VerticalAlignment = VerticalAlignment.Center;
        s.ValueChanged += x => { v.Text = say((float)x); UiSettings.Set(what, () => set((float)x), GetWindow()); };
    }
    static string Pc(float v) => $"{v * 100:0}%";

    // ------------------------------------------------------------------ pages
    void Picture()
    {
        Pick("Graphics", new[] { ("low", "Low"), ("medium", "Medium"), ("high", "High"), ("ultra", "Ultra") }, UiSettings.Quality, v => { UiSettings.Quality = v; note.Text = Notes[v] + Deepmaw.Quality.Small(v); }, "quality"); var ind = page.Add(new MarginContainer()); ind.AddThemeConstantOverride("margin_left", 144); ind.AddThemeConstantOverride("margin_top", -8); note = ind.Add(UiStyle.Text(Notes.GetValueOrDefault(UiSettings.Quality, "") + Deepmaw.Quality.Small(UiSettings.Quality), 13, 600, UiStyle.Dim, true));
        Pick("Window", new[] { ("full", "Full screen"), ("window", "Window") }, UiSettings.Window, v => UiSettings.Window = v, "window");
        int n = DisplayServer.GetName() == "headless" ? 1 : DisplayServer.GetScreenCount(); if (n > 1) { var o = new (string, string)[Mathf.Min(n, 4)]; for (int i = 0; i < o.Length; i++) o[i] = ($"{i}", $"{i + 1}"); monitors = Pick("Monitor", o, $"{(UiSettings.Monitor < 0 ? DisplayServer.GetPrimaryScreen() : UiSettings.Monitor)}", v => UiSettings.Monitor = int.Parse(v), "monitor"); }
        Pick("Frame limit", new[] { ("0", "None"), ("30", "30"), ("60", "60"), ("120", "120") }, $"{UiSettings.Cap}", v => UiSettings.Cap = int.Parse(v), "cap"); Slide("Field of view", 50, 80, 1, UiSettings.Fov, v => $"{v:0}\u00b0", v => UiSettings.Fov = v, "fov");
        Pick("Text size", new[] { ("0", "Auto"), ("0.85", "Small"), ("1", "Normal"), ("1.2", "Large") }, UiSettings.TextSize <= 0 ? "0" : UiSettings.TextSize < 0.95f ? "0.85" : UiSettings.TextSize > 1.1f ? "1.2" : "1", v => UiSettings.TextSize = Num(v), "text"); Toggle("Frame rate", "Hide", "Show", UiSettings.ShowFps, v => UiSettings.ShowFps = v, "fps");
    }
    static float Num(string v) => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
    void Sound()
    {
        Slide("Volume", 0, 1, 0.05f, UiSettings.Volume, Pc, v => UiSettings.Volume = v, "sound"); Slide("Music", 0, 1, 0.05f, UiSettings.Music, Pc, v => UiSettings.Music = v, "sound"); Slide("Effects", 0, 1, 0.05f, UiSettings.Effects, Pc, v => UiSettings.Effects = v, "sound"); Slide("Voices", 0, 1, 0.05f, UiSettings.Voices, Pc, v => UiSettings.Voices = v, "sound");
        if (UiSettings.HasNewMusic) Toggle("Soundtrack", "Original", "New", UiSettings.NewMusic, v => UiSettings.NewMusic = v, "sound");
        Pick("Subtitles", new[] { ("0", "Off"), ("0.85", "Small"), ("1", "Normal"), ("1.35", "Large") }, UiSettings.Subtitles < 0.5f ? "0" : UiSettings.Subtitles < 0.95f ? "0.85" : UiSettings.Subtitles > 1.1f ? "1.35" : "1", v => UiSettings.Subtitles = Num(v), "subtitles"); Pick("Behind them", new[] { ("0", "Nothing"), ("0.76", "Dark"), ("1", "Black") }, UiSettings.SubField < 0.3f ? "0" : UiSettings.SubField > 0.9f ? "1" : "0.76", v => UiSettings.SubField = Num(v), "subtitles");
    }
    /// <summary>Talking with friends in a match online. Every change counts at once.</summary>
    void VoicePage()
    {
        page.Add(UiStyle.Text("Talk and write to friends in a match online. The microphone stays off until you switch it on here. Nothing is recorded.", 14, 600, UiStyle.Dim, true));
        Toggle("Voice and text", "Off", "On", UiSettings.Chat, v => { UiSettings.Chat = v; Tell(); }, "sound"); Pick("Microphone", new[] { ("off", "Off"), ("push", "Push to talk"), ("open", "Always on") }, UiSettings.Mic, v => { UiSettings.Mic = v; Tell(); }, "sound");
        var which = Row("Device").Add(new Button { Name = "mic_name", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 38) }); void Names() => which.Text = UiSettings.MicName.Length == 0 ? "System default" : UiSettings.MicName; Names(); which.Pressed += () => { var all = new List<string> { "" }; foreach (string d in AudioServer.GetInputDeviceList()) if (d != "Default") all.Add(d); UiSettings.Set("sound", () => UiSettings.MicName = all[(all.IndexOf(UiSettings.MicName) + 1) % all.Count], GetWindow()); Names(); };
        meter = Row("Your voice").Add(new MicMeter { Name = "meter" }); told = page.Add(UiStyle.Text("", 13, 600, UiStyle.Dim, true)); told.Name = "mic_told"; Tell();
        Slide("Friends' voices", 0, 1, 0.05f, UiSettings.Friends, Pc, v => UiSettings.Friends = v, "sound"); Toggle("Friends far away", "Over the radio", "Plain voices", UiSettings.PlainVoices, v => UiSettings.PlainVoices = v, "sound");
    }
    MicMeter meter; Label told; bool silent;
    void Tell() { if (told != null) told.Text = !UiSettings.Chat ? "Voice and text are off." : UiSettings.Mic == "off" ? "The microphone is off." : silent ? "No sound from this microphone. Try another one, or allow the game to use it" + (OS.GetName() == "macOS" ? ": System Settings, Privacy & Security, Microphone." : " in your system settings.") : (UiSettings.Mic == "push" ? $"In a match, hold {UiSettings.KeyName("talk")} ({UiSettings.PadName(UiSettings.PadOf("talk"))} on a gamepad) to talk. " : "") + "Say something: the bar should move."; }
    void Controls()
    {
        Slide("Look speed", 0.25f, 2.5f, 0.05f, UiSettings.LookSpeed, Pc, v => UiSettings.LookSpeed = v, "look"); Toggle("Invert look", "Off", "On", UiSettings.InvertLook, v => UiSettings.InvertLook = v, "look"); Toggle("Vibration", "Off", "On", UiSettings.Vibration, v => UiSettings.Vibration = v, "vibration");
        Pick("Run, guard, ray", new[] { ("0", "Hold"), ("1", "Toggle") }, UiSettings.PressOnce ? "1" : "0", v => { UiSettings.PressOnce = v == "1"; UiSettings.LetGo(); }, "press"); Pick("Rapid taps", new[] { ("0", "Tap"), ("1", "Hold") }, UiSettings.HoldToTap ? "1" : "0", v => UiSettings.HoldToTap = v == "1", "tap");
        keyGrid = page.Add(new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill }); keyGrid.AddThemeConstantOverride("h_separation", 8); keyGrid.AddThemeConstantOverride("v_separation", 6);
        foreach (var a in UiSettings.Actions) { var b = keyGrid.Add(new Button { Name = "key_" + a.Id, SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = HorizontalAlignment.Left, Text = a.Name }); b.AddThemeFontSizeOverride("font_size", 14); b.Add(new KeyPicture(12) { Name = "cap", AnchorLeft = 1, AnchorRight = 1, AnchorTop = 0.5f, AnchorBottom = 0.5f, OffsetRight = -8 }); var id = a.Id; b.Pressed += () => Wait(id, b); }
        var reset = page.Add(new Button { Text = "Reset keys and buttons", SizeFlagsHorizontal = SizeFlags.ShrinkBegin, Name = "reset_keys" }); reset.Pressed += UiSettings.ResetKeys; DrawKeys();
    }
    KeyPicture CapOf(string id) => keyGrid.GetNode<KeyPicture>($"key_{id}/cap");
    /// <summary>Shows the keys or the gamepad's buttons, whichever is in the player's hands. The stick's four directions and the sound key have no button to change.</summary>
    void DrawKeys() { if (keyGrid == null) return; foreach (var a in UiSettings.Actions) { bool none = UiSettings.PadInUse && a.Pad == JoyButton.Invalid; var b = keyGrid.GetNode<Button>("key_" + a.Id); b.Visible = !none; if (!none) CapOf(a.Id).Set(UiSettings.PadInUse ? UiSettings.Label(a.Id) : UiSettings.KeyName(a.Id)); } }
    void Wait(string id, Button b) { waiting = id; waitB = b; since = Time.GetTicksMsec(); CapOf(id).Set("", UiSettings.PadInUse ? "Press a button" : "Press a key"); }
    void Done() { waiting = null; DrawKeys(); if (IsInstanceValid(waitB) && waitB.Visible) waitB.GrabFocus(); }
    ulong since; public override void _Process(double dt) { if (meter != null && meter.Silent != silent) { silent = meter.Silent; Tell(); } if (waiting != null && Time.GetTicksMsec() - since > 6000) Done(); }   // whoever changes their mind waits a moment: every button can be the answer
    void GamePage()
    {
        Pick("Units", new[] { ("0", "Metric"), ("1", "Imperial") }, UiSettings.Imperial ? "1" : "0", v => UiSettings.Imperial = v == "1", "units"); Toggle("Color-blind", "Off", "On", UiSettings.ColourBlind, v => UiSettings.ColourBlind = v, "colours"); Slide("Camera shake", 0, 1, 0.1f, UiSettings.Shake, Pc, v => UiSettings.Shake = v, "shake"); Pick("Motion", new[] { ("0", "Full"), ("1", "Less") }, UiSettings.LessMotion ? "1" : "0", v => UiSettings.LessMotion = v == "1", "motion"); Toggle("Flashing", "Off", "On", UiSettings.Flashing, v => UiSettings.Flashing = v, "flashing"); Toggle("Hints", "Off", "On", UiSettings.Hints, v => UiSettings.Hints = v, "hints"); Toggle("Show everything", "Off", "On", UiSettings.ShowAll, v => UiSettings.ShowAll = v, "show_all"); Toggle("Gore", "Off", "Soft", UiSettings.Gore, v => UiSettings.Gore = v, "gore");
    }

    public override void _Input(InputEvent e)
    {
        if (!IsVisibleInTree()) return;
        if (waiting != null)
        {
            var id = waiting; if (e is InputEventMouseButton { Pressed: true }) { Done(); return; }
            if (e is InputEventKey { Pressed: true, Echo: false } k) { GetViewport().SetInputAsHandled(); if (UiSettings.PadInUse) { Done(); return; } waiting = null; var key = k.PhysicalKeycode; if (k.Keycode != Key.Escape && key is not (Key.Enter or Key.KpEnter or Key.Meta or Key.None)) UiSettings.SetKey(id, key); Done(); return; }
            if (e is InputEventJoypadButton or InputEventJoypadMotion) { GetViewport().SetInputAsHandled(); int p = UiSettings.PadCode(e); if (p == UiSettings.None || Time.GetTicksMsec() - since < 120) return; waiting = null; if (Array.Exists(UiSettings.Actions, a => a.Id == id && a.Pad != JoyButton.Invalid)) UiSettings.SetPad(id, p); Done(); }
            return;
        }
        if (e is InputEventJoypadButton { Pressed: true } j && j.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder) { Open(at + (((InputEventJoypadButton)e).ButtonIndex == JoyButton.RightShoulder ? 1 : -1)); FocusFirst(); GetViewport().SetInputAsHandled(); }
    }
}
