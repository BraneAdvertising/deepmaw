using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Mouse, keys and gamepad become one Command. Actions live in Godot's input map, so the settings screen can change them.</summary>
public partial class Controls : Node
{
    readonly ChaseCamera camera; Vector2 mouse;
    public float MouseSpeed = 0.0026f, StickSpeed = 2.6f; public bool InvertY;
    public Controls() { }
    public Controls(ChaseCamera c) { camera = c; }

    public override void _Ready()
    {
        ProcessPriority = -10;
        Axis("left", JoyAxis.LeftX, -1, Key.A, Key.Left); Axis("right", JoyAxis.LeftX, 1, Key.D, Key.Right); Axis("forward", JoyAxis.LeftY, -1, Key.W, Key.Up); Axis("back", JoyAxis.LeftY, 1, Key.S, Key.Down);
        Axis("look_left", JoyAxis.RightX, -1); Axis("look_right", JoyAxis.RightX, 1); Axis("look_up", JoyAxis.RightY, -1); Axis("look_down", JoyAxis.RightY, 1);
        Button("jump", JoyButton.A, 0, Key.Space); Button("run", JoyButton.LeftStick, 0, Key.Shift); Button("bite", JoyButton.X, MouseButton.Left); Button("sweep", JoyButton.B, 0, Key.E);
        Button("guard", JoyButton.LeftShoulder, 0, Key.G); Button("breath", JoyButton.RightShoulder, MouseButton.Right, Key.F); Button("zoom_in", JoyButton.DpadUp, MouseButton.WheelUp); Button("zoom_out", JoyButton.DpadDown, MouseButton.WheelDown); Button("pause", JoyButton.Start, 0, Key.Escape);
        if (Main.Arg("shot") == null) Input.MouseMode = Input.MouseModeEnum.Captured;
    }
    static void Add(string a, InputEvent e) { if (!InputMap.HasAction(a)) InputMap.AddAction(a, 0.2f); InputMap.ActionAddEvent(a, e); }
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
    /* made once: a text that becomes a name in every picture is garbage with a finalizer, 40 to 80 KB a second */
    static readonly StringName NLookLeft = "look_left", NLookRight = "look_right", NLookUp = "look_up", NLookDown = "look_down", NLeft = "left", NRight = "right", NBack = "back", NForward = "forward", NRun = "run", NJump = "jump", NBite = "bite", NSweep = "sweep", NBreath = "breath", NGuard = "guard";

    public Command Read()
    {
        var stick = Input.GetVector(NLookLeft, NLookRight, NLookUp, NLookDown) * StickSpeed * (float)GetProcessDeltaTime();
        camera.Yaw -= mouse.X * MouseSpeed + stick.X; camera.Pitch = Math.Clamp(camera.Pitch + (mouse.Y * MouseSpeed + stick.Y) * (InvertY ? -1 : 1), -0.25f, 1.35f); mouse = Vector2.Zero;
        var mv = Input.GetVector(NLeft, NRight, NBack, NForward); float s = MathF.Sin(camera.Yaw), c = MathF.Cos(camera.Yaw);
        return new Command
        {
            MoveX = s * mv.Y - c * mv.X, MoveZ = c * mv.Y + s * mv.X, AimYaw = camera.Yaw, AimPitch = -camera.Pitch,
            Run = Input.IsActionPressed(NRun), Jump = Input.IsActionPressed(NJump), Bite = Input.IsActionPressed(NBite), Sweep = Input.IsActionPressed(NSweep), Breath = Input.IsActionPressed(NBreath), Guard = Input.IsActionPressed(NGuard),
        };
    }
}
