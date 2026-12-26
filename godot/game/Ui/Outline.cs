using System.Collections.Generic;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Where the living stand in the picture, in the units of the HUD: a small circle for every joint of every monster on show, and the person on foot. Words that may stand anywhere look here first, so that they never lie over the hero or a foe.</summary>
public sealed class Outline
{
    readonly List<(Vector2 At, float R)> spots = new(); readonly List<Vector3> joints = new(); ulong at = ulong.MaxValue; public IReadOnlyList<(Vector2 At, float R)> Spots => spots;
    /// <summary>Flesh round a joint, in R of the monster.</summary>
    const float Flesh = 0.3f;
    public void Look(Hud hud)
    {
        ulong now = Engine.GetProcessFrames(); if (at == now) return; at = now; spots.Clear(); float k = 1 / Mathf.Max(0.1f, hud.Scale.X); var eye = hud.GetViewport()?.GetCamera3D(); if (eye == null) return; var right = eye.GlobalTransform.Basis.X.Normalized();
        foreach (var v in KaijuView.Live)
        {
            if (v.Whose == null || v.GetViewport() != hud.GetViewport()) continue; joints.Clear(); v.Joints(joints); if (joints.Count == 0) continue; float r = Flesh * v.Whose.R; foreach (var j in joints) { if (eye.IsPositionBehind(j) || j.Y < -r - 6 && eye.GlobalPosition.Y > 0 /* the feet of a giant that wades: nobody sees them through the sea */) continue; var p = eye.UnprojectPosition(j); float px = (eye.UnprojectPosition(j + right * r) - p).Length() * k; if (px < 1.5f) break; /* far away: a speck */ spots.Add((p * k, px)); }
        }
        if (hud.S.Person is { } body) spots.Add((new Vector2(body.GetCenter().X, body.Position.Y + 0.15f * body.Size.Y), 0.18f * body.Size.Y)); if (hud.S.Person is { } b) for (float q = 0.3f; q < 1; q += 0.2f) spots.Add((new Vector2(b.GetCenter().X, b.Position.Y + q * b.Size.Y), 0.2f * b.Size.Y));
    }
    public bool Touches(Rect2 r, float off) { foreach (var (p, q) in spots) { float dx = Mathf.Max(0, Mathf.Max(r.Position.X - p.X, p.X - r.End.X)), dy = Mathf.Max(0, Mathf.Max(r.Position.Y - p.Y, p.Y - r.End.Y)), d = q + off; if (dx * dx + dy * dy < d * d) return true; } return false; }
    /// <summary>How much of the living lies under it: the sum over the circles it meets.</summary>
    public float Covers(Rect2 r) { float sum = 0; foreach (var (p, q) in spots) { float dx = Mathf.Max(0, Mathf.Max(r.Position.X - p.X, p.X - r.End.X)), dy = Mathf.Max(0, Mathf.Max(r.Position.Y - p.Y, p.Y - r.End.Y)), d = Mathf.Sqrt(dx * dx + dy * dy); if (d < q) sum += q - d; } return sum; }
    /// <summary>For tests: a body put there by hand.</summary>
    public void Put(params (Vector2, float)[] all) { at = Engine.GetProcessFrames(); spots.Clear(); spots.AddRange(all); }
}
