using Godot;
using System;
using Deepmaw.Core;

namespace Deepmaw.Ui;

/// <summary>Tells the HUD what is coming out of the water (core/Play/Below.cs): for a match, for a chapter and for a guest alike.</summary>
public sealed class BelowSign
{
    readonly Core.Play.Below look = new(); float soon, bitten = 99; int bites; bool was;
    public void Fill(HudState s, World w, Monster me, Core.Combat.Hunters pack, ChaseCamera cam, float dt)
    {
        look.Look(w, me, pack, cam.Mauls); var b = s.Below; if (look.Bites < bites) bites = look.Bites; if (look.Bites > bites) { bites = look.Bites; bitten = 0; b.X = look.X; } bitten += dt; b.Bite = Mathf.Clamp(1.4f - bitten / 1.8f, 0, 1); b.Told = bitten < 2.6f;
        soon = look.Soon && !was ? 1 : Mathf.MoveToward(soon, 0, dt * 1.7f); was = look.Soon; b.Pulse = UiSettings.Flashing ? soon : 0; b.On = Mathf.MoveToward(b.On, look.On && UiSettings.Hints ? 1 : 0, dt * 4); if (look.On) { b.Near = Mathf.Lerp(b.Near, look.Near, 1 - Mathf.Exp(-6 * dt)); b.Under = look.Under; b.Fin = look.Fin; b.Soon = look.Soon; } else b.Soon = false;
        if (look.On) { float yaw = MathF.Atan2(look.X - me.X, look.Z - me.Z) - cam.Yaw; b.Angle = -Mathf.Pi / 2 - yaw; /* ahead is up, what stands to the left of the look is at the left */ } var p = new Vector3(me.X, me.Y + 0.4f * me.R, me.Z); b.Y = cam.IsPositionBehind(p) ? 0.7f : Mathf.Clamp(cam.UnprojectPosition(p).Y / Mathf.Max(1, cam.GetViewport().GetVisibleRect().Size.Y), 0.45f, 0.72f);
    }
}
