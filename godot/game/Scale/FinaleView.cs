using System; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>The player ignites, collapses, throws off a shell of gas and becomes a black hole.
/// Each shader traces light inside one box. The final fade is under the menus.</summary>
public partial class FinaleView : Node3D
{
    MeshInstance3D star, shell, hole;
    ShaderMaterial starMat, shellMat, holeMat;
    ColorRect sheet;

    public override void _Ready()
    {
        var box = new BoxMesh { Size = Vector3.One * 2 };
        (MeshInstance3D, ShaderMaterial) Hull(string name, int order)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/scale/end_{name}.gdshader"), RenderPriority = order };
            mat.SetShaderParameter(Names.Of("noise3"), Noise3.Tex);
            var node = new MeshInstance3D
            {
                Mesh = box, MaterialOverride = mat, Scale = Vector3.One * 1e-3f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled
            };
            AddChild(node);
            RenderingServer.InstanceSetIgnoreCulling(node.GetInstance(), true);
            return (node, mat);
        }
        (shell, shellMat) = Hull("shell", 4);
        (star, starMat) = Hull("star", 5);
        (hole, holeMat) = Hull("hole", 6);
        var over = new CanvasLayer { Layer = 0 };
        AddChild(over);
        sheet = new ColorRect { Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        over.AddChild(sheet);
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Visible = false;
    }

    public bool Body { get; private set; } = true;
    public bool Warming { get; private set; }
    public void Warm(bool on)
    {
        Warming = Visible = on;
        sheet.Visible = on;
        if (!on) return;
        // Submit the flash overlay and all three materials behind the loading screen.
        sheet.Color = new Color(0, 0, 0, 0.01f);
        star.Visible = shell.Visible = hole.Visible = true;
        star.Scale = shell.Scale = hole.Scale = Vector3.One * 1e-3f;
    }

    static void Set(ShaderMaterial m, string n, float v) => m.SetShaderParameter(Names.Of(n), v);
    static void Place(MeshInstance3D node, ShaderMaterial mat, float radius, float width)
    {
        node.Visible = radius > 0;
        if (!node.Visible) return;
        node.Scale = Vector3.One * (radius * width);
        Set(mat, "size", radius);
    }

    public void Follow(Finale f, ChaseCamera cam)
    {
        if (f == null)
        {
            if (Visible && !Warming) { Visible = sheet.Visible = false; Body = true; cam.Zoom = 1; }
            return;
        }
        Visible = true;
        float t = f.T, R = f.Who.R;
        Position = new Vector3(f.Who.X, f.Who.Y + 1.2f * R, f.Who.Z);
        float Up(float a, float b) => Num.Smooth(a, b, t);
        const float S = Finale.Star;
        bool low = Quality.Now.Id == "low", calm = !Ui.UiSettings.Flashing || Ui.UiSettings.LessMotion;
        cam.Zoom = 1 + 0.9f * Up(1.2f, 5) + 2.1f * Up(S - 0.4f, S + 3.5f) - 1.2f * Up(11, 17);
        Body = t < 3.7f;

        // The surface swells past the body, pulses, then contracts and turns blue.
        float fall = f.Collapse;
        Place(star, starMat, f.StarR, 5.3f);
        if (star.Visible)
        {
            Set(starMat, "t", t);
            Set(starMat, "star", Up(2.3f, 3.7f));
            Set(starMat, "heat", MathF.Max(0.25f * (1 - Up(2.5f, 4.5f)), fall));
            Set(starMat, "crown", Up(1.2f, 3.8f) * (1 - 0.35f * fall));
            Set(starMat, "shafts", 1.25f * Up(0.1f, 2.2f) * (1 - Up(3, 4.8f)) * (calm ? 0.6f : 1));
            Set(starMat, "draw_in", Up(S - 1.1f, S - 0.1f));
        }

        // The shell expands rapidly, slows and falls back into the hole.
        float q = MathF.Max(0, t - S), into = Up(10.6f, 15.5f);
        float wide = R * (0.9f + 14 * (1 - MathF.Exp(-0.45f * q)) + 0.3f * q) * (1 - 0.90f * into * into);
        Place(shell, shellMat, t >= S && t < 15.6f ? wide : 0, 1.13f);
        if (shell.Visible)
        {
            Set(shellMat, "t", t);
            Set(shellMat, "since", q);
            Set(shellMat, "strength", Up(S, S + 0.25f) * (1 - 0.45f * Up(S + 2, S + 6)) * (1 - Up(13.8f, 15.6f)));
            Set(shellMat, "point", 1 - Up(8.6f, 10.2f));
            Set(shellMat, "drawn", into);
            Set(shellMat, "steps", low ? 18 : 40);
        }

        // Fade the disc as its last light reaches the edges of the picture.
        Place(hole, holeMat, f.HoleR, 9.2f);
        if (hole.Visible)
        {
            Set(holeMat, "t", t);
            Set(holeMat, "shown", Up(Finale.Burst - 0.3f, Finale.Burst + 0.5f));
            Set(holeMat, "disc", 1 - Up(Finale.Falls - 1.4f, Finale.Falls));
            Set(holeMat, "steps", low ? 44 : 70);
        }

        float white = calm ? 0.30f * Up(S - 0.5f, S + 0.7f) * (1 - Up(S + 0.9f, S + 3.2f))
            : Up(S - 0.16f, S + 0.10f) * (0.62f * MathF.Exp(-2.6f * MathF.Max(0, q - 0.14f))
            + 0.38f * MathF.Exp(-0.95f * MathF.Max(0, q - 0.14f))) * (1 - Up(S + 2.4f, S + 3.6f));
        float dark = Up(Finale.Falls - 1.1f, Finale.Falls + 0.4f);
        sheet.Visible = white > 0.004f || dark > 0.004f;
        sheet.Color = dark > 0.004f ? new Color(0, 0, 0, dark) : new Color(1, 0.98f, 0.95f, white);
    }
}
