using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>
/// Everything a player can set, saved in user://settings.cfg, put to work at once. The rest of the game reads the values here (Fov, Shake, Quality ...) or listens to Changed.
/// Input goes through Godot's InputMap: Actions is the one table of action names; a name the project already has keeps its gamepad part, only the key is replaced.
/// </summary>
public static class UiSettings
{
    /// <summary>The demo and pictures use another file, so that they never touch the player's own.</summary>
    public static string Path = "user://settings.cfg";
    public static event Action<string> Changed;

    // picture
    public static string Quality = "high"; public static string Window = "full"; public static int Monitor = -1; /* -1: the main screen */ public static int Cap = 0; public static float Fov = 62; public static float TextSize = 0; public static bool ShowFps;
    // sound
    public static float Volume = 0.8f, Music = 1, Effects = 1, Voices = 1; /* talking with friends online (game/Net/VoiceLine.cs): all of it, voice and text; the microphone: off, push, open; how loud friends are */ public static bool Chat = true; public static string Mic = "off"; public static float Friends = 1; /* friends far away without the sound of the radio; the microphone by name, "": the one of the system */ public static bool PlainVoices; public static string MicName = ""; public static float Subtitles = 1, SubField = 0.76f; /* off: the tracks of the web version */ public static bool NewMusic { get => newMusic && HasNewMusic; set => newMusic = value; } static bool newMusic; static bool? hasNewMusic; /* the package leaves it out, tools/port/slim.py */ public static bool HasNewMusic => hasNewMusic ??= Godot.FileAccess.FileExists("res://assets/sound/pieces.pak");
    // controls
    public static float LookSpeed = 1; public static bool InvertLook, Vibration = true;
    /// <summary>PressOnce: running, guarding, crouching and the heat ray stay on after one press until the next. HoldToTap: holding the key counts as pressing it again and again.</summary>
    public static bool PressOnce, HoldToTap;
    // game
    public static bool Imperial, ColourBlind, LessMotion; public static float Shake = 1; public static bool Gore = true; /* Flashing: off = nothing on the screen may flash; every effect has to ask */ public static bool Flashing = true, Hints = true; /* the whole HUD from the first moment, as it was before Calm.cs */ public static bool ShowAll; public static string HudLook = "quiet", /* how friends see this player online, "" = by number */ Called = "";

    /// <summary>The names are those of game/Input/Controls.cs, the keys those of the web version. Alt: a second key that stays as long as nothing else uses it.</summary>
    public record Act(string Id, string Name, Key Key, JoyButton Pad = JoyButton.Invalid, MouseButton Mouse = MouseButton.None, Key Alt = Key.None);
    public static readonly Act[] Actions =
    {
        new("forward", "Forward", Key.W, Alt: Key.Up), new("back", "Back", Key.S, Alt: Key.Down), new("left", "Left", Key.A, Alt: Key.Left), new("right", "Right", Key.D, Alt: Key.Right),
        new("bite", "Bite", Key.J, JoyButton.X, MouseButton.Left), new("breath", "Heat Ray", Key.F, JoyButton.RightShoulder, MouseButton.Right), new("atomic", "Atomic Breath", Key.Q, JoyButton.Y), new("sweep", "Tail Sweep", Key.E, JoyButton.B),
        new("run", "Dash", Key.Shift, JoyButton.LeftStick), new("jump", "Stomp / rise", Key.Space, JoyButton.A), new("guard", "Guard", Key.G, JoyButton.LeftShoulder), new("dive", "Dive / sink", Key.C, JoyButton.RightStick), new("pause", "Pause", Key.P, JoyButton.Start), new("mute", "Mute", Key.M), new("talk", "Talk to friends", Key.V, JoyButton.DpadLeft), new("phrases", "Short phrases", Key.B, JoyButton.DpadRight), new("skip", "Skip a hint", Key.Tab, JoyButton.Back),
    };
    /// <summary>The action behind a power of the HUD.</summary>
    public static string ActionOf(string power) => power switch { "ray" => "breath", "dash" => "run", "stomp" => "jump", _ => power };
    static readonly Dictionary<string, Key> keys = new();
    public static Key KeyOf(string id) => keys.TryGetValue(id, out var k) ? k : Array.Find(Actions, a => a.Id == id)?.Key ?? Key.None;

    /// <summary>What is printed on the key, on the player's own keyboard (AZERTY, QWERTZ ...).</summary>
    public static string KeyName(string id)
    {
        var k = KeyOf(id); var shown = DisplayServer.GetName() == "headless" ? k : DisplayServer.KeyboardGetLabelFromPhysical(k); if (shown == Key.None) shown = k;
        return shown switch { Key.Space => "Space", Key.Shift => "Shift", Key.Ctrl => "Ctrl", Key.Up => "\u2191", Key.Down => "\u2193", Key.Left => "\u2190", Key.Right => "\u2192", _ => OS.GetKeycodeString(shown) };
    }

    // ---- the gamepad: a button's number, or Trigger + axis for the two triggers
    public const int Trigger = 100, None = -1; static readonly Dictionary<string, int> pads = new();
    public static int PadOf(string id) => pads.TryGetValue(id, out var p) ? p : (int)(Array.Find(Actions, a => a.Id == id)?.Pad ?? JoyButton.Invalid);
    static InputEvent PadEvent(int p) => p >= Trigger ? new InputEventJoypadMotion { Axis = (JoyAxis)(p - Trigger), AxisValue = 1, Device = -1 } : new InputEventJoypadButton { ButtonIndex = (JoyButton)p, Device = -1 };
    /// <summary>The button an event means, None for anything else (sticks, a trigger hardly touched).</summary>
    public static int PadCode(InputEvent e) => e switch { InputEventJoypadButton { Pressed: true } b => (int)b.ButtonIndex, InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft or JoyAxis.TriggerRight, AxisValue: > 0.6f } m => Trigger + (int)m.Axis, _ => None };
    /// <summary>Puts an action on a gamepad button. If the button was in use, the two actions change places.</summary>
    public static void SetPad(string id, int p) { int was = PadOf(id); foreach (var a in Actions) if (a.Id != id && a.Pad != JoyButton.Invalid && PadOf(a.Id) == p) pads[a.Id] = was; pads[id] = p; Bind(); Save(); Changed?.Invoke("keys"); }

    static readonly HashSet<string> on = new(); static readonly Dictionary<string, ulong> seen = new();
    /// <summary>Is this action on: held down, or switched on by one press (PressOnce). To be asked once or more in every picture.</summary>
    public static bool Held(string id)
    {
        if (!InputMap.HasAction(Names.Of(id))) return false; if (!PressOnce) return Input.IsActionPressed(Names.Of(id)); ulong f = Engine.GetProcessFrames(); if (seen.GetValueOrDefault(id, ulong.MaxValue) != f) { seen[id] = f; if (Input.IsActionJustPressed(Names.Of(id)) && !on.Remove(id)) on.Add(id); } return on.Contains(id);
    }
    /// <summary>At the start of a match and when a menu opens: nothing is switched on.</summary>
    public static void LetGo() => on.Clear();

    /// <summary>Which gamepad was used last.</summary>
    public static int Pad { get; private set; }
    static bool sony; public static bool PadInUse { get; internal set; }
    /// <summary>Called for every input event: the screen shows keys or gamepad buttons, whichever was used last.</summary>
    public static void Saw(InputEvent e)
    {
        bool? pad = e switch { InputEventJoypadButton => true, InputEventJoypadMotion m => Mathf.Abs(m.AxisValue) > 0.4f ? true : null, InputEventKey or InputEventMouseButton => false, InputEventMouseMotion mm => mm.Relative.LengthSquared() > 9 ? false : null, _ => null };
        if (pad == true) Pad = e.Device; if (pad is not { } p || p == PadInUse) return; PadInUse = p; if (p) { Pad = e.Device; var n = Input.GetJoyName(e.Device).ToLower(); sony = n.Contains("ps4") || n.Contains("ps5") || n.Contains("dual") || n.Contains("sony"); }
        Changed?.Invoke("device");
    }
    /// <summary>The key or button of an action, as the player has to press it now. A gamepad's button is read from the input map, whoever put it there.</summary>
    public static string Label(string id)
    {
        id = ActionOf(id); if (!PadInUse) return id == "bite" ? "Left click" : KeyName(id); if (id is "forward" or "back" or "left" or "right") return "Left stick"; return PadName(PadOf(id));
    }
    public static string PadName(int p)
    {
        if (p >= Trigger) return p == Trigger + (int)JoyAxis.TriggerRight ? sony ? "R2" : "RT" : sony ? "L2" : "LT";
        return (JoyButton)p switch { JoyButton.A => sony ? "\u2715" : "A", JoyButton.B => sony ? "\u25cb" : "B", JoyButton.X => sony ? "\u25a1" : "X", JoyButton.Y => sony ? "\u25b3" : "Y", JoyButton.LeftShoulder => sony ? "L1" : "LB", JoyButton.RightShoulder => sony ? "R1" : "RB", JoyButton.LeftStick => sony ? "L3" : "LS", JoyButton.RightStick => sony ? "R3" : "RS", JoyButton.DpadUp => "\u2191", JoyButton.DpadDown => "\u2193", JoyButton.DpadLeft => "\u2190", JoyButton.DpadRight => "\u2192", JoyButton.Start => "Start", JoyButton.Back => sony ? "Share" : "View", _ => "" };
    }

    /// <summary>Puts an action on a key. If the key was in use, the two actions change places.</summary>
    public static void SetKey(string id, Key k)
    {
        var was = KeyOf(id); foreach (var a in Actions) if (a.Id != id && KeyOf(a.Id) == k) keys[a.Id] = was; keys[id] = k; Bind(); Save(); Changed?.Invoke("keys");
    }
    public static void ResetKeys() { keys.Clear(); pads.Clear(); Bind(); Save(); Changed?.Invoke("keys"); }

    /// <summary>Puts the player's keys into the input map; once more after the game has added its own actions.</summary>
    public static void Bind()
    {
        foreach (var (act, btn) in new[] { ("ui_accept", JoyButton.A), ("ui_cancel", JoyButton.B) }) { bool has = false; foreach (var e in InputMap.ActionGetEvents(act)) has |= e is InputEventJoypadButton b && b.ButtonIndex == btn; if (!has) InputMap.ActionAddEvent(act, new InputEventJoypadButton { ButtonIndex = btn, Device = -1 }); }
        foreach (var a in Actions)
        {
            if (!InputMap.HasAction(a.Id))
            {
                InputMap.AddAction(a.Id, 0.3f); if (a.Mouse != MouseButton.None) InputMap.ActionAddEvent(a.Id, new InputEventMouseButton { ButtonIndex = a.Mouse, Device = -1 });
            }
            foreach (var e in InputMap.ActionGetEvents(a.Id)) if (e is InputEventKey || a.Pad != JoyButton.Invalid && e is InputEventJoypadButton or InputEventJoypadMotion && a.Pad != JoyButton.Invalid) InputMap.ActionEraseEvent(a.Id, e);
            if (a.Pad != JoyButton.Invalid) InputMap.ActionAddEvent(a.Id, PadEvent(PadOf(a.Id)));
            InputMap.ActionAddEvent(a.Id, new InputEventKey { PhysicalKeycode = KeyOf(a.Id), Device = -1 }); if (a.Alt != Key.None && !Array.Exists(Actions, x => KeyOf(x.Id) == a.Alt)) InputMap.ActionAddEvent(a.Id, new InputEventKey { PhysicalKeycode = a.Alt, Device = -1 });
        }
    }

    // ------------------------------------------------------------------ file
    static ConfigFile cfg = new();
    static readonly (string sec, string key, Func<Variant> get, Action<Variant> set)[] Table =
    {
        ("picture", "quality", () => Quality, v => Quality = v.AsString()), ("picture", "window", () => Window, v => Window = v.AsString()), ("picture", "monitor", () => Monitor, v => Monitor = v.AsInt32()), ("picture", "cap", () => Cap, v => Cap = v.AsInt32()), ("picture", "fov", () => Fov, v => Fov = Mathf.Clamp(v.AsSingle(), 50, 80)), ("picture", "text_size", () => TextSize, v => TextSize = v.AsSingle() < 0.5f ? 0 : Mathf.Clamp(v.AsSingle(), 0.85f, 1.2f)), ("picture", "show_fps", () => ShowFps, v => ShowFps = v.AsBool()),
        ("sound", "volume", () => Volume, v => Volume = v.AsSingle()), ("sound", "music", () => Music, v => Music = v.AsSingle()), ("sound", "effects", () => Effects, v => Effects = v.AsSingle()), ("sound", "voices", () => Voices, v => Voices = v.AsSingle()), ("sound", "chat", () => Chat, v => Chat = v.AsBool()), ("sound", "mic", () => Mic, v => Mic = v.AsString() is "push" or "open" ? v.AsString() : "off"), ("sound", "friends", () => Friends, v => Friends = Mathf.Clamp(v.AsSingle(), 0, 1)), ("sound", "plain_voices", () => PlainVoices, v => PlainVoices = v.AsBool()), ("sound", "mic_name", () => MicName, v => MicName = v.AsString()), ("sound", "new_music", () => NewMusic, v => NewMusic = v.AsBool()), ("sound", "subtitles", () => Subtitles, v => Subtitles = v.AsSingle() < 0.5f ? 0 : Mathf.Clamp(v.AsSingle(), 0.85f, 1.35f)), ("sound", "subtitle_field", () => SubField, v => SubField = Mathf.Clamp(v.AsSingle(), 0, 1)),
        ("controls", "look_speed", () => LookSpeed, v => LookSpeed = Mathf.Clamp(v.AsSingle(), 0.25f, 2.5f)), ("controls", "invert_look", () => InvertLook, v => InvertLook = v.AsBool()), ("controls", "vibration", () => Vibration, v => Vibration = v.AsBool()), ("controls", "press_once", () => PressOnce, v => PressOnce = v.AsBool()), ("controls", "hold_to_tap", () => HoldToTap, v => HoldToTap = v.AsBool()),
        ("game", "flashing", () => Flashing, v => Flashing = v.AsBool()), ("game", "hints", () => Hints, v => Hints = v.AsBool()), ("game", "show_all", () => ShowAll, v => ShowAll = v.AsBool()),
        ("game", "imperial", () => Imperial, v => Imperial = v.AsBool()), ("game", "colour_blind", () => ColourBlind, v => ColourBlind = v.AsBool()), ("game", "less_motion", () => LessMotion, v => LessMotion = v.AsBool()), ("game", "shake", () => Shake, v => Shake = v.AsSingle()), ("game", "gore", () => Gore, v => Gore = v.AsBool()), ("game", "hud", () => HudLook, v => HudLook = v.AsString()), ("game", "called", () => Called, v => Called = Deepmaw.Net.CardText.Clean(v.AsString())), ("game", "home", () => (long)home, v => home = (uint)v.AsInt64()),
        ("matches", "maker", () => Picked[4], v => Picked[4] = v.AsString()), ("matches", "duel", () => Picked[0], v => Picked[0] = v.AsString()), ("matches", "feast", () => Picked[1], v => Picked[1] = v.AsString()), ("matches", "free", () => Picked[2], v => Picked[2] = v.AsString()), ("matches", "survival", () => Picked[3], v => Picked[3] = v.AsString()),
    };
    /// <summary>Chance made it once on this PC; only the host of a match hears it, to give a friend whose game had to be started anew the old place (core/Net, GuestSession.Home).</summary>
    public static uint HomeNumber() { if (home == 0) { home = (uint)System.Random.Shared.NextInt64(1, 1L << 32); Save(); } return home; }
    static uint home;
    /// <summary>The last choice on the page of each mode (core/Modes/Choices.cs), in the order of ModeKind.</summary>
    public static readonly string[] Picked = { "", "", "", "", /* the maker */ "" };
    static bool Whole(string text) => text.Length > 0 && new ConfigFile().Parse(text) == Error.Ok;
    public static void Load()
    {
        /* numbers and capitals as they are written here, not as the PC's language would: "1.4 m" beside "1.5 million km", SKRITCH without a dotted I */ System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        cfg = new ConfigFile(); if (Core.Progress.SafeFile.Read(ProjectSettings.GlobalizePath(Path), Whole, out _) is { } text && cfg.Parse(text) == Error.Ok)
        {
            foreach (var (s, k, _, set) in Table) if (cfg.HasSectionKey(s, k)) set(cfg.GetValue(s, k));
            foreach (var a in Actions) if (cfg.HasSectionKey("keys", a.Id) && Enum.TryParse<Key>(cfg.GetValue("keys", a.Id).AsString(), out var key)) keys[a.Id] = key;
            foreach (var a in Actions) if (a.Pad != JoyButton.Invalid && cfg.HasSectionKey("pad", a.Id)) { int p = cfg.GetValue("pad", a.Id).AsInt32(); if (p is >= 0 and < 22 or Trigger + (int)JoyAxis.TriggerLeft or Trigger + (int)JoyAxis.TriggerRight) pads[a.Id] = p; }
        }
        Bind();
    }
    public static void Save()
    {
        foreach (var (s, k, get, _) in Table) cfg.SetValue(s, k, get()); if (cfg.HasSection("keys")) cfg.EraseSection("keys"); foreach (var (id, k) in keys) if (Array.Find(Actions, a => a.Id == id)?.Key != k) cfg.SetValue("keys", id, k.ToString());
        if (cfg.HasSection("pad")) cfg.EraseSection("pad"); foreach (var (id, p) in pads) if ((int)(Array.Find(Actions, a => a.Id == id)?.Pad ?? JoyButton.Invalid) != p) cfg.SetValue("pad", id, p);
        Core.Progress.SafeFile.Write(ProjectSettings.GlobalizePath(Path), cfg.EncodeToText(), Whole);   // a file cut off by a crash is never read
    }

    // ------------------------------------------------------------------ at work
    /// <summary>1 up to 900 lines, 1.2 at 1080, 1.6 at 1440, 2.4 at 2160, times the player's own size. Letters are drawn anew at every size.</summary>
    public static float Scale(Vector2I win) => Mathf.Clamp(Mathf.Max(1, Mathf.Min(win.X / 1500f, win.Y / 900f)) * (TextSize > 0 ? TextSize : Small ? 1.2f : 1), 0.8f, Mathf.Max(1, win.X / 1060f));
    /// <summary>A screen held in the hands: less than 15 cm high, or a computer that says so. Without a choice of the player everything is a step larger there.</summary>
    public static bool Small { get { small ??= OS.GetEnvironment("SteamDeck") == "1" || Handheld(DisplayServer.ScreenGetSize(), DisplayServer.ScreenGetDpi()); return small.Value; } set => small = value; } static bool? small;
    public static bool Handheld(Vector2I px, int dpi) => dpi > 120 && Mathf.Min(px.X, px.Y) / (float)dpi < 5.9f;
    public static void Apply(Window w, bool window = true)
    {
        w.ContentScaleFactor = Scale(w.Size); Engine.MaxFps = Cap;
        Bus("Master", Volume); Bus("Music", Music); Bus("Effects", Effects); Bus("Voices", Voices); { string to = MicName.Length > 0 && Array.IndexOf(AudioServer.GetInputDeviceList(), MicName) >= 0 ? MicName : "Default"; if (AudioServer.InputDevice != to) AudioServer.InputDevice = to; }
        if (!window || DisplayServer.GetName() == "headless") return; int m = Monitor < 0 ? DisplayServer.GetPrimaryScreen() : Mathf.Clamp(Monitor, 0, DisplayServer.GetScreenCount() - 1); if (w.CurrentScreen != m) w.CurrentScreen = m;
        var mode = Window == "window" ? Godot.Window.ModeEnum.Windowed : Godot.Window.ModeEnum.Fullscreen; if (w.Mode != mode) w.Mode = mode; if (mode == Godot.Window.ModeEnum.Windowed) { var u = DisplayServer.ScreenGetUsableRect(m); if (u.Size.X > 0 && (w.Size.X > u.Size.X || w.Size.Y > u.Size.Y)) { w.Size = u.Size * 9 / 10; w.Position = u.Position + u.Size / 20; } }
    }
    static void Bus(string name, float v) { int i = AudioServer.GetBusIndex(name); if (i < 0) return; AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Mathf.Max(v, 0.0001f))); AudioServer.SetBusMute(i, v <= 0 || Muted && name == "Master"); }
    /// <summary>The key "Sound off". Not written down: the next start is heard again.</summary>
    public static bool Muted { get; private set; } public static void Mute(bool on) { Muted = on; Bus("Master", Volume); }
    /// <summary>For checks: tells everybody that something was changed, without writing it down.</summary>
    public static void Touch(string what) => Changed?.Invoke(what);
    public static void Set(string what, Action change, Window w) { change(); Save(); Apply(w, what is "window" or "monitor"); Changed?.Invoke(what); }

    /// <summary>How tall a kaiju of radius r is said to be.</summary>
    public static string Tall(float r) => Length(Deepmaw.Core.Growth.ModelHeight * r);
    /// <summary>A HEIGHT or a size. From where the Earth is left on the told one runs ahead of the drawn one, up to light years (core Ladder.Height); distances go through Core.Play.Telling.</summary>
    public static string Length(float m)
    {
        if (m > Deepmaw.Core.Growth.ModelHeight * Deepmaw.Core.Ladder.Stages[4].From) return Deepmaw.Core.Play.Telling.Far(Deepmaw.Core.Ladder.Height(m / Deepmaw.Core.Growth.ModelHeight), Imperial);
        return Deepmaw.Core.Play.Telling.Near(m, Imperial);
    }
}
