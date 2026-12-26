using System;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

/// <summary>Hunted (core/Modes/Prey.cs) on the screen: for the monster's player a red glow about each player in plain sight and the brackets of the aim; for a person the red edge that says: you are seen. The glow itself is drawn by the effects (Fx/FxSighted.cs). Hooks: SurvivalGame.Glow(person) 0 to 1, Lock() whom the aim holds, Spotted() 0 to 1; all of them 0 and -1 on every PC they do not concern.</summary>
public partial class HuntView : Control
{
    public SurvivalGame Of; float edge; /* since when this person is seen, for the sting */ public Action Stung; bool was;
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
    }
    public void Draw(float dt)
    {
        for (int i = 0; i < Of.Game.People.Count && i < 4; i++) if (Of.Glow(i) is > 0.02f and var v) { var p = Of.Game.People[i]; Of.Effects.Sighted(i, new Vector3(p.X, p.Y, p.Z), v, Of.Lock() == i, 1.75f - 0.65f * p.Crouch); }
        float s = Of.Spotted(); bool now = s > 0.05f; if (now && !was) Stung?.Invoke(); was = now; edge = Mathf.MoveToward(edge, s, dt * (s > edge ? 6 : 2.5f)); QueueRedraw();
    }
    public override void _Draw()
    {
        var z = GetViewportRect().Size; if (edge > 0.01f) { var red = new Color(0.95f, 0.08f, 0.04f, 0.5f * edge); var no = new Color(red, 0); float d = 0.13f * z.Y; void Side(Vector2 a, Vector2 b, Vector2 c, Vector2 e) => DrawPolygon(new[] { a, b, c, e }, new[] { red, red, no, no }); Side(Vector2.Zero, new(z.X, 0), new(z.X - d, d), new(d, d)); Side(new(z.X, 0), z, new(z.X - d, z.Y - d), new(z.X - d, d)); Side(z, new(0, z.Y), new(d, z.Y - d), new(z.X - d, z.Y - d)); Side(new(0, z.Y), Vector2.Zero, new(d, d), new(d, z.Y - d)); }
        int k = Of.Lock(); if (k < 0 || k >= Of.Game.People.Count) return; var p = Of.Game.People[k]; var low = new Vector3(p.X, p.Y, p.Z); var top = low + Vector3.Up * 1.9f; if (Of.Eye.IsPositionBehind(low)) return; Vector2 a0 = Of.Eye.UnprojectPosition(low), b0 = Of.Eye.UnprojectPosition(top), mid = (a0 + b0) / 2; float h = Mathf.Max(16, 0.62f * a0.DistanceTo(b0)), l = 0.45f * h; var ink = new Color(1, 0.25f, 0.12f, 0.95f);
        foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var c = mid + new Vector2(x * 0.75f * h, y * h); DrawLine(c, c - new Vector2(x * l, 0), ink, 3, true); DrawLine(c, c - new Vector2(0, y * l), ink, 3, true); }
        var f = UiStyle.Font(700); string say = UiSettings.Label("sweep"); int n = 0; for (int i = 0; i < Of.Game.People.Count; i++) if (Of.Glow(i) >= 1) n++; if (n > 1) DrawString(f, mid + new Vector2(0.75f * h + 8, h), say + "  next", HorizontalAlignment.Left, -1, 16, ink);
    }
}
