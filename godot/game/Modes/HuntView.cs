using System;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

/// <summary>Hunted (core/Modes/Prey.cs) on the screen: for the monster's player a red glow about each player in plain sight and the brackets of the aim; for a person the red edge that says: you are seen. A first look; the effects lane may put its own in place of it. Hooks: SurvivalGame.Glow(person) 0 to 1, Lock() whom the aim holds, Spotted() 0 to 1; all of them 0 and -1 on every PC they do not concern.</summary>
public partial class HuntView : Control
{
    public SurvivalGame Of; readonly Sprite3D[] glows = new Sprite3D[4]; float edge; /* since when this person is seen, for the sting */ public Action Stung; bool was;
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; var g = new Gradient(); g.SetColor(0, new Color(1, 0.16f, 0.08f, 0.55f)); g.SetColor(1, new Color(1, 0.05f, 0, 0)); g.AddPoint(0.35f, new Color(1, 0.12f, 0.05f, 0.3f)); var t = new GradientTexture2D { Gradient = g, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0) };
        for (int i = 0; i < 4; i++) Of.AddChild(glows[i] = new Sprite3D { Texture = t, PixelSize = 3f / 128, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Shaded = false, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    public void Draw(float dt)
    {
        for (int i = 0; i < 4; i++) { float v = i < Of.Game.People.Count ? Of.Glow(i) : 0; glows[i].Visible = v > 0.02f; if (v <= 0.02f) continue; var p = Of.Game.People[i]; var at = new Vector3(p.X, p.Y + 0.95f - 0.3f * p.Crouch, p.Z); var eye = Of.Eye.GlobalPosition; /* just perceivable from afar as well: it does not shrink as fast as the person */ glows[i].Position = at + (eye - at).Normalized() * -0.35f; glows[i].Scale = Vector3.One * (1 + 0.012f * eye.DistanceTo(at)); glows[i].Modulate = new Color(1, 1, 1, v); }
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
