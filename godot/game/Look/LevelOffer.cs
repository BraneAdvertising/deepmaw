using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

/// <summary>Ten slow seconds although the picture is as small as the level allows: a line at the lower edge offers the next lower level, F9 or the Back button takes it. It never switches by itself, asks once for each level and goes after fifteen seconds.
/// Quality makes it; it works in every mode, because it needs no part of the interface.</summary>
public partial class LevelOffer : CanvasLayer
{
    readonly Quality of; CenterContainer c; double left = 15; bool down = true;
    public LevelOffer() { }
    public LevelOffer(Quality q) { of = q; Layer = 60; ProcessMode = ProcessModeEnum.Always; }
    static string Name(LookLevel l) => char.ToUpper(l.Id[0]) + l.Id[1..];
    public override void _Ready()
    {
        c = new CenterContainer { AnchorLeft = 0, AnchorRight = 1, AnchorTop = 1, AnchorBottom = 1, OffsetTop = -230, OffsetBottom = -170, MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(c); var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.86f), 4, null, 1, 22, 11)); c.AddChild(p);
        p.AddChild(UiStyle.Text($"{Name(Quality.Now)} is running slowly here.   {(UiSettings.PadInUse ? UiSettings.PadName((int)JoyButton.Back) : "F9")}: change to {Name(Quality.Below)}", 19, 700));
    }
    public override void _Process(double dt)
    {
        if (!of.Offer || (left -= dt) < 0) { of.Decline(); QueueFree(); return; } bool menu = Input.MouseMode != Input.MouseModeEnum.Captured; /* in a menu beside the list, not on it */ c.AnchorLeft = menu ? 1 : 0; c.GrowHorizontal = menu ? Control.GrowDirection.Begin : Control.GrowDirection.Both; c.OffsetRight = menu ? -20 : 0; c.OffsetLeft = menu ? -20 : 0; c.OffsetTop = menu ? -80 : -230; c.OffsetBottom = menu ? -20 : -170; bool now = Input.IsKeyPressed(Key.F9) || Input.IsJoyButtonPressed(UiSettings.Pad, JoyButton.Back); if (now && !down) { of.Lighter(); QueueFree(); return; } down = now;
    }
}
