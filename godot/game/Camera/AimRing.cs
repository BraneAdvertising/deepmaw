using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>The heat ray of the player: turns the look of the eye into the aim of the mouth, and draws the ring in the middle of the picture while it breathes (web: js/aim.js).</summary>
public partial class AimRing : Control
{
    readonly ChaseCamera eye; float shown; bool on; Fighter who; public AimRing() { } public AimRing(ChaseCamera c) { eye = c; }
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
    public static void Point(ChaseCamera eye, ref Command c)
    {
        var m = eye.Who; if (!c.Breath || m == null || !m.Alive || eye.Stage is not { } w || eye.Fight0 is not { } b || b[m.Id] is not { } a || !eye.Set) return;
        RayAim.At(w, b, m, eye.Eye.X, eye.Eye.Y, eye.Eye.Z, eye.Yaw, -eye.Pitch, out c.AimYaw, out c.AimPitch);
    }
    public override void _Process(double delta)
    {
        who = eye?.Who is { Alive: true } m && eye.Fight0 is { } b ? b[m.Id] : null; bool fire = who is { RayTime: > 0 } && eye.Current; float was = shown; shown = Num.Damp(shown, fire ? 1 : 0, 12, (float)delta); bool hit = who is { Beam: { Lit: true, Hit: >= 0 } }; if (shown > 0.01f || was > 0.01f || hit != on) QueueRedraw(); on = hit;
    }
    public override void _Draw()
    {
        if (shown <= 0.01f) return; var at = Size / 2; float k = Size.Y / 720; var ink = on ? new Color(1, 0.6f, 0.2f, 0.95f * shown) : new Color(1, 1, 1, 0.75f * shown); DrawArc(at, 11 * k, 0, MathF.Tau, 32, new Color(0, 0, 0, 0.35f * shown), 4 * k, true); DrawArc(at, 11 * k, 0, MathF.Tau, 32, ink, 1.8f * k, true); DrawCircle(at, 1.6f * k, ink);
    }
}
