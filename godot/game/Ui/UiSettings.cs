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
    const string Path = "user://settings.cfg";
    public static event Action<string> Changed;

    // picture
    public static string Quality = "high"; public static string Window = "full"; public static int Monitor = 0; public static int Cap = 0; public static float Fov = 62; public static float TextSize = 1; public static bool ShowFps;
    // sound
    public static float Volume = 0.8f, Music = 1, Effects = 1, Voices = 1; public static float Subtitles = 1;
    // controls
    public static float LookSpeed = 1; public static bool InvertLook, Vibration = true;
    // game
    public static bool Imperial, ColourBlind, LessMotion; public static float Shake = 1; public static bool Gore = true; public static string HudLook = "quiet";

    public record Act(string Id, string Name, Key Key, JoyButton Pad = JoyButton.Invalid, MouseButton Mouse = MouseButton.None, JoyAxis Axis = JoyAxis.Invalid);
    public static readonly Act[] Actions =
    {
        new("move_forward", "Forward", Key.W), new("move_back", "Back", Key.S), new("move_left", "Left", Key.A), new("move_right", "Right", Key.D),
        new("bite", "Bite", Key.J, Mouse: MouseButton.Left, Axis: JoyAxis.TriggerRight), new("ray", "Heat Ray", Key.F, Mouse: MouseButton.Right, Axis: JoyAxis.TriggerLeft),
        new("atomic", "Atomic Breath", Key.Q, JoyButton.Y), new("dash", "Dash", Key.Shift, JoyButton.B), new("stomp", "Stomp / rise", Key.Space, JoyButton.A), new("sweep", "Tail Sweep", Key.E, JoyButton.X),
        new("dive", "Dive / sink", Key.C, JoyButton.DpadDown), new("pause", "Pause", Key.P, JoyButton.Start), new("mute", "Sound off", Key.M),
    };
    static readonly Dictionary<string, Key> keys = new();
    public static Key KeyOf(string id) => keys.TryGetValue(id, out var k) ? k : Array.Find(Actions, a => a.Id == id)?.Key ?? Key.None;

    /// <summary>What is printed on the key, on the player's own keyboard (AZERTY, QWERTZ ...).</summary>
    public static string KeyName(string id)
    {
        var k = KeyOf(id); var shown = DisplayServer.GetName() == "headless" ? k : DisplayServer.KeyboardGetLabelFromPhysical(k); if (shown == Key.None) shown = k;
        return shown switch { Key.Space => "Space", Key.Shift => "Shift", Key.Ctrl => "Ctrl", Key.Up => "\u2191", Key.Down => "\u2193", Key.Left => "\u2190", Key.Right => "\u2192", _ => OS.GetKeycodeString(shown) };
    }

    static bool sony; public static bool PadInUse { get; private set; }
    /// <summary>Called for every input event: the screen shows keys or gamepad buttons, whichever was used last.</summary>
    public static void Saw(InputEvent e)
    {
        bool? pad = e switch { InputEventJoypadButton => true, InputEventJoypadMotion m => Mathf.Abs(m.AxisValue) > 0.4f ? true : null, InputEventKey or InputEventMouseButton => false, InputEventMouseMotion mm => mm.Relative.LengthSquared() > 9 ? false : null, _ => null };
        if (pad is not { } p || p == PadInUse) return; PadInUse = p; if (p) { var n = Input.GetJoyName(e.Device).ToLower(); sony = n.Contains("ps4") || n.Contains("ps5") || n.Contains("dual") || n.Contains("sony"); }
        Changed?.Invoke("device");
    }
    /// <summary>The key or button of an action, as the player has to press it now.</summary>
    public static string Label(string id)
    {
        if (!PadInUse) return id == "bite" ? "Left click" : KeyName(id); var a = Array.Find(Actions, x => x.Id == id); if (a == null) return "";
        if (a.Axis == JoyAxis.TriggerRight) return sony ? "R2" : "RT"; if (a.Axis == JoyAxis.TriggerLeft) return sony ? "L2" : "LT";
        return a.Pad switch { JoyButton.A => sony ? "\u2715" : "A", JoyButton.B => sony ? "\u25cb" : "B", JoyButton.X => sony ? "\u25a1" : "X", JoyButton.Y => sony ? "\u25b3" : "Y", JoyButton.DpadDown => "\u2193", JoyButton.Start => "Start", _ => id.StartsWith("move") ? "Left stick" : "" };
    }

    /// <summary>Puts an action on a key. If the key was in use, the two actions change places.</summary>
    public static void SetKey(string id, Key k)
    {
        var was = KeyOf(id); foreach (var a in Actions) if (a.Id != id && KeyOf(a.Id) == k) keys[a.Id] = was; keys[id] = k; Bind(); Save(); Changed?.Invoke("keys");
    }
    public static void ResetKeys() { keys.Clear(); Bind(); Save(); Changed?.Invoke("keys"); }

    static void Bind()
    {
        foreach (var (act, btn) in new[] { ("ui_accept", JoyButton.A), ("ui_cancel", JoyButton.B) }) { bool has = false; foreach (var e in InputMap.ActionGetEvents(act)) has |= e is InputEventJoypadButton b && b.ButtonIndex == btn; if (!has) InputMap.ActionAddEvent(act, new InputEventJoypadButton { ButtonIndex = btn, Device = -1 }); }
        foreach (var a in Actions)
        {
            if (!InputMap.HasAction(a.Id))
            {
                InputMap.AddAction(a.Id, 0.3f); if (a.Pad != JoyButton.Invalid) InputMap.ActionAddEvent(a.Id, new InputEventJoypadButton { ButtonIndex = a.Pad, Device = -1 }); if (a.Mouse != MouseButton.None) InputMap.ActionAddEvent(a.Id, new InputEventMouseButton { ButtonIndex = a.Mouse, Device = -1 });
                if (a.Axis != JoyAxis.Invalid) InputMap.ActionAddEvent(a.Id, new InputEventJoypadMotion { Axis = a.Axis, AxisValue = 1, Device = -1 });
            }
            foreach (var e in InputMap.ActionGetEvents(a.Id)) if (e is InputEventKey) InputMap.ActionEraseEvent(a.Id, e);
            InputMap.ActionAddEvent(a.Id, new InputEventKey { PhysicalKeycode = KeyOf(a.Id), Device = -1 });
        }
    }

    // ------------------------------------------------------------------ file
    static ConfigFile cfg = new();
    static readonly (string sec, string key, Func<Variant> get, Action<Variant> set)[] Table =
    {
        ("picture", "quality", () => Quality, v => Quality = v.AsString()), ("picture", "window", () => Window, v => Window = v.AsString()), ("picture", "monitor", () => Monitor, v => Monitor = v.AsInt32()), ("picture", "cap", () => Cap, v => Cap = v.AsInt32()), ("picture", "fov", () => Fov, v => Fov = Mathf.Clamp(v.AsSingle(), 50, 80)), ("picture", "text_size", () => TextSize, v => TextSize = Mathf.Clamp(v.AsSingle(), 0.85f, 1.2f)), ("picture", "show_fps", () => ShowFps, v => ShowFps = v.AsBool()),
        ("sound", "volume", () => Volume, v => Volume = v.AsSingle()), ("sound", "music", () => Music, v => Music = v.AsSingle()), ("sound", "effects", () => Effects, v => Effects = v.AsSingle()), ("sound", "voices", () => Voices, v => Voices = v.AsSingle()), ("sound", "subtitles", () => Subtitles, v => Subtitles = Mathf.Clamp(v.AsSingle(), 0.85f, 1.35f)),
        ("controls", "look_speed", () => LookSpeed, v => LookSpeed = Mathf.Clamp(v.AsSingle(), 0.25f, 2.5f)), ("controls", "invert", () => InvertLook, v => InvertLook = v.AsBool()), ("controls", "vibration", () => Vibration, v => Vibration = v.AsBool()),
        ("game", "imperial", () => Imperial, v => Imperial = v.AsBool()), ("game", "colour_blind", () => ColourBlind, v => ColourBlind = v.AsBool()), ("game", "less_motion", () => LessMotion, v => LessMotion = v.AsBool()), ("game", "shake", () => Shake, v => Shake = v.AsSingle()), ("game", "gore", () => Gore, v => Gore = v.AsBool()), ("game", "hud", () => HudLook, v => HudLook = v.AsString()),
    };
    public static void Load()
    {
        cfg = new ConfigFile(); if (cfg.Load(Path) == Error.Ok)
        {
            foreach (var (s, k, _, set) in Table) if (cfg.HasSectionKey(s, k)) set(cfg.GetValue(s, k));
            foreach (var a in Actions) if (cfg.HasSectionKey("keys", a.Id) && Enum.TryParse<Key>(cfg.GetValue("keys", a.Id).AsString(), out var key)) keys[a.Id] = key;
        }
        Bind();
    }
    public static void Save()
    {
        foreach (var (s, k, get, _) in Table) cfg.SetValue(s, k, get()); if (cfg.HasSection("keys")) cfg.EraseSection("keys"); foreach (var (id, k) in keys) if (Array.Find(Actions, a => a.Id == id)?.Key != k) cfg.SetValue("keys", id, k.ToString());
        cfg.Save(Path);
    }

    // ------------------------------------------------------------------ at work
    /// <summary>1 up to 900 lines, 1.2 at 1080, 1.6 at 1440, 2.4 at 2160, times the player's own size. Letters are drawn anew at every size.</summary>
    public static float Scale(Vector2I win) => Mathf.Clamp(Mathf.Max(1, Mathf.Min(win.X / 1500f, win.Y / 900f)) * TextSize, 0.8f, Mathf.Max(1, win.X / 1060f));
    public static void Apply(Window w, bool window = true)
    {
        w.ContentScaleFactor = Scale(w.Size); Engine.MaxFps = Cap;
        Bus("Master", Volume); Bus("Music", Music); Bus("Effects", Effects); Bus("Voices", Voices);
        if (!window || DisplayServer.GetName() == "headless") return; int m = Mathf.Clamp(Monitor, 0, DisplayServer.GetScreenCount() - 1); if (w.CurrentScreen != m) w.CurrentScreen = m;
        var mode = Window == "window" ? Godot.Window.ModeEnum.Windowed : Godot.Window.ModeEnum.Fullscreen; if (w.Mode != mode) w.Mode = mode;
    }
    static void Bus(string name, float v) { int i = AudioServer.GetBusIndex(name); if (i < 0) return; AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Mathf.Max(v, 0.0001f))); AudioServer.SetBusMute(i, v <= 0); }
    public static void Set(string what, Action change, Window w) { change(); Save(); Apply(w, what is "window" or "monitor"); Changed?.Invoke(what); }

    public static string Length(float m)
    {
        if (Imperial) { float ft = m * 3.28084f; return ft < 1 ? $"{ft * 12:0} in" : ft < 10 ? $"{ft:0.0} ft" : ft < 5280 ? $"{ft:0} ft" : $"{ft / 5280:0.0} mi"; }
        return m < 1 ? $"{m * 100:0} cm" : m < 10 ? $"{m:0.0} m" : m < 1000 ? $"{m:0} m" : $"{m / 1000:0.0} km";
    }
}
