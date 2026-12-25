using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Mouse, keys and gamepad become one Command. Actions live in Godot's input map, so the settings screen can change them.</summary>
public partial class Controls : Node
{
    readonly ChaseCamera camera; Vector2 mouse; readonly System.Collections.Generic.Dictionary<string, ulong> press = new();
    /// <summary>A press lasts a few pictures: at 144 a second not every picture has a step of the rules. The rules take it once.</summary>
    bool Press(string a) { if (!InputMap.HasAction(Names.Of(a))) return false; ulong now = Time.GetTicksMsec(); if (Input.IsActionJustPressed(Names.Of(a))) press[a] = now + 50; return press.TryGetValue(a, out var end) && now < end; }
    public float MouseSpeed = 0.0026f, StickSpeed = 2.6f; public bool InvertY;
    public Controls() { }
    public Controls(ChaseCamera c) { camera = c; }

    public override void _Ready()
    {
        ProcessPriority = -10; var over = new CanvasLayer { Layer = 0 }; AddChild(over); over.AddChild(new AimRing(camera));   /* the ring in the middle while the ray burns (fight lane) */
        Axis("left", JoyAxis.LeftX, -1, Key.A, Key.Left); Axis("right", JoyAxis.LeftX, 1, Key.D, Key.Right); Axis("forward", JoyAxis.LeftY, -1, Key.W, Key.Up); Axis("back", JoyAxis.LeftY, 1, Key.S, Key.Down);
        Axis("look_left", JoyAxis.RightX, -1); Axis("look_right", JoyAxis.RightX, 1); Axis("look_up", JoyAxis.RightY, -1); Axis("look_down", JoyAxis.RightY, 1);
        Button("jump", JoyButton.A, 0, Key.Space); Button("run", JoyButton.LeftStick, 0, Key.Shift); Button("bite", JoyButton.X, MouseButton.Left); Button("sweep", JoyButton.B, 0, Key.E);
        Button("guard", JoyButton.LeftShoulder, 0, Key.G); Button("breath", JoyButton.RightShoulder, MouseButton.Right, Key.F); Button("zoom_in", JoyButton.DpadUp, MouseButton.WheelUp); Button("zoom_out", JoyButton.DpadDown, MouseButton.WheelDown); Button("pause", JoyButton.Start, 0, Key.Escape);
        if (Main.Arg("shot") == null) Input.MouseMode = Input.MouseModeEnum.Captured;
    }
    static void Add(string a, InputEvent e) { e.Device = -1; /* whichever controller, not only the first; and the wheel of the mouse */ if (!InputMap.HasAction(a)) InputMap.AddAction(a, 0.2f); InputMap.ActionAddEvent(a, e); }
    static void Keys(string a, Key[] keys) { foreach (var k in keys) Add(a, new InputEventKey { PhysicalKeycode = k }); }
    static void Axis(string a, JoyAxis axis, float dir, params Key[] keys) { Keys(a, keys); Add(a, new InputEventJoypadMotion { Axis = axis, AxisValue = dir }); }
    static void Button(string a, JoyButton pad, MouseButton mouse, params Key[] keys) { Keys(a, keys); Add(a, new InputEventJoypadButton { ButtonIndex = pad }); if (mouse != 0) Add(a, new InputEventMouseButton { ButtonIndex = mouse }); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) mouse += m.Relative;
        else if (e.IsActionPressed("zoom_in")) camera.Zoom = Math.Max(0.55f, camera.Zoom * 0.9f);
        else if (e.IsActionPressed("zoom_out")) camera.Zoom = Math.Min(2.2f, camera.Zoom * 1.1f);
        else if (e.IsActionPressed("pause")) Input.MouseMode = Input.MouseMode == Input.MouseModeEnum.Captured ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    /// <summary>With the heat ray one looks up to almost straight overhead; afterwards the eye comes back down by itself.</summary>
    float Low()
    {
        if (camera.Who is { Alive: true } m && m.Powers.Active(Power.Ray)) low = -1.35f; else if (low < -0.25f) low = Math.Min(-0.25f, Math.Max(low, Math.Min(camera.Pitch, -0.25f)) + 1.6f * (float)GetProcessDeltaTime()); return low;
    }
    float low = -0.25f;
    public Command Read()
    {
        var stick = Input.GetVector(Names.Of("look_left"), Names.Of("look_right"), Names.Of("look_up"), Names.Of("look_down")) * StickSpeed * (float)GetProcessDeltaTime();
        camera.Yaw -= mouse.X * MouseSpeed + stick.X; camera.Pitch = Math.Clamp(camera.Pitch + (mouse.Y * MouseSpeed + stick.Y) * (InvertY ? -1 : 1), Low(), 1.35f); mouse = Vector2.Zero;
        var mv = Input.GetVector(Names.Of("left"), Names.Of("right"), Names.Of("back"), Names.Of("forward")); float s = MathF.Sin(camera.Yaw), c = MathF.Cos(camera.Yaw);
        var c1 = new Command
        {
            MoveX = s * mv.Y - c * mv.X, MoveZ = c * mv.Y + s * mv.X, AimYaw = camera.Yaw, AimPitch = -camera.Pitch,
            Run = Ui.UiSettings.Held("run"), Dash = Press("run"), Stomp = Press("jump"), Atomic = Press("atomic"), Up = Input.IsActionPressed(Names.Of("jump")), Down = InputMap.HasAction(Names.Of("dive")) && Ui.UiSettings.Held("dive"), Jump = Input.IsActionPressed(Names.Of("jump")), Bite = Input.IsActionPressed(Names.Of("bite")) && (!Ui.UiSettings.HoldToTap || Time.GetTicksMsec() % 180 < 60), Sweep = Input.IsActionPressed(Names.Of("sweep")), Breath = Ui.UiSettings.Held("breath"), Guard = Ui.UiSettings.Held("guard"),
        };
        AimRing.Point(camera, ref c1); return c1;
    }
}
