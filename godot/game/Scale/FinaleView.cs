using System; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>The picture of core/Scale/Finale.cs, in the beats of the web version (js/starform.js): light breaks out of the seams, a star swells out of the body and burns for a while, its core gives way without a sound, it bursts, a torn shell flies out, a hole opens where it was and takes everything, black.
/// Three hulls that are made while loading (shaders/scale/end_*.gdshader); the sheet for the white and the dark lies over the game, under the menus.</summary>
public partial class FinaleView : Node3D
{
    MeshInstance3D star, shell, hole; ShaderMaterial starMat, shellMat, holeMat; ColorRect sheet; public FinaleView() { } public FinaleView(ShaderMaterial b, ShaderMaterial c) { }
    public override void _Ready()
    {
        var box = new BoxMesh { Size = Vector3.One * 2 }; (MeshInstance3D, ShaderMaterial) Hull(string s, int order) { var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/scale/end_{s}.gdshader"), RenderPriority = order }; m.SetShaderParameter(Names.Of("noise3"), Noise3.Tex); var n = new MeshInstance3D { Mesh = box, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Scale = Vector3.One * 1e-3f }; AddChild(n); RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return (n, m); }
        (shell, shellMat) = Hull("shell", 4); (star, starMat) = Hull("star", 5); (hole, holeMat) = Hull("hole", 6); var over = new CanvasLayer { Layer = 0 }; AddChild(over); over.AddChild(sheet = new ColorRect { Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false }); sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); Visible = false;
    }
    /// <summary>True while the body itself is still to be seen.</summary>
    public bool Body { get; private set; } = true;
    public bool Warming;
    static void Set(ShaderMaterial m, string n, float v) => m.SetShaderParameter(Names.Of(n), v);
    /// <summary>r: what one unit of the shader is; wide: the hull in such units.</summary>
    static void Place(MeshInstance3D n, ShaderMaterial m, float r, float wide, float most = 1e30f) { n.Visible = r > 0; if (r <= 0) return; n.Scale = Vector3.One * MathF.Min(r * wide, most); Set(m, "size", r); }
    public void Follow(Finale f, ChaseCamera cam)
    {
        if (f == null) { if (Visible && !Warming) { Visible = false; sheet.Visible = false; } return; }
        Visible = true; float t = f.T, R = f.Who.R; Position = new Vector3(f.Who.X, f.Who.Y + 1.2f * R, f.Who.Z); float Up(float a, float b) => Num.Smooth(a, b, t); const float S = Finale.Star; bool low = Quality.Now.Id == "low", calm = !Ui.UiSettings.Flashing || Ui.UiSettings.LessMotion;
        cam.Zoom = 1 + 0.9f * Up(1.2f, 5) + 2.1f * Up(S - 0.4f, S + 3.5f) - 1.2f * Up(11, 17); Body = t < 3.7f;
        // the star: a point of light in the body, swells past it, breathes, then falls in on itself within a second and grows blue
        float fall = Num.Clamp01((t - S + 0.95f) / 0.95f); fall *= fall * fall; float r = R * (0.55f + 1.55f * Up(1.8f, 4.2f) + 0.25f * Up(4, 6)) * (1 + 0.012f * MathF.Sin(2.9f * t)) * (1 - 0.90f * fall); bool there = t < S + 0.12f; Place(star, starMat, there ? r : 0, 5.3f);
        if (there) { Set(starMat, "t", t); Set(starMat, "star", Up(2.3f, 3.7f)); Set(starMat, "heat", MathF.Max(0.25f * (1 - Up(2.5f, 4.5f)), fall)); Set(starMat, "crown", Up(1.2f, 3.8f) * (1 - 0.35f * fall)); Set(starMat, "shafts", 1.25f * Up(0.1f, 2.2f) * (1 - Up(3.0f, 4.8f)) * (calm ? 0.6f : 1)); Set(starMat, "draw_in", Up(S - 1.1f, S - 0.1f)); }
        // what it throws off: fast at first, slower and slower, then the hole has it
        float q = MathF.Max(0, t - S), into = Up(10.6f, 15.5f), wide = t < S ? 0 : R * (0.9f + 14 * (1 - MathF.Exp(-0.45f * q)) + 0.3f * q) * (1 - 0.90f * into * into); Place(shell, shellMat, wide, 1.13f); if (wide > 0) { Set(shellMat, "t", t); Set(shellMat, "since", q); Set(shellMat, "strength", Up(S, S + 0.25f) * (1 - 0.45f * Up(S + 2, S + 6)) * (1 - Up(13.8f, 15.6f))); Set(shellMat, "point", (1 - Up(8.6f, 10.2f))); Set(shellMat, "drawn", into); Set(shellMat, "steps", low ? 18 : 40); if (t > 15.7f) shell.Visible = false; }
        // the hole opens where the last light was, grows, and at the end takes the picture; its disc goes out before the eye is inside it
        float open = Up(9.2f, 11.5f), h = t < 9.2f ? 0 : MathF.Max(0.02f * R, f.HoleR * open * 0.62f); Place(hole, holeMat, h, 9.2f, 60 * R); if (h > 0) { Set(holeMat, "t", t); Set(holeMat, "shown", Up(9.2f, 10)); Set(holeMat, "disc", 1 - Up(Finale.Falls - 3.0f, Finale.Falls - 1.5f)); Set(holeMat, "steps", low ? 44 : 70); }
        // white: a quarter of a second to rise, then half of it goes quickly and the rest slowly; it is an ease on both sides, never a cut
        float white = Up(S - 0.16f, S + 0.10f) * (0.62f * MathF.Exp(-2.6f * MathF.Max(0, q - 0.14f)) + 0.38f * MathF.Exp(-0.95f * MathF.Max(0, q - 0.14f))) * (1 - Up(S + 2.4f, S + 3.6f)); if (calm) white = 0.30f * Up(S - 0.5f, S + 0.7f) * (1 - Up(S + 0.9f, S + 3.2f)); float dark = Up(Finale.Falls - 1.1f, Finale.Falls + 0.4f);
        sheet.Visible = white > 0.004f || dark > 0.004f; sheet.Color = dark > 0.004f ? new Color(0, 0, 0, dark) : new Color(1, 0.98f, 0.95f, white);
    }
}
