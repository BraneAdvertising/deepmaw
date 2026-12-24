using System; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>The picture of core/Scale/Finale.cs: the hero catches fire, is a star, bursts, and a hole is left that takes everything. A few cards and balls that are made while loading; the sheets for the flash and the dark lie over the game, under the menus.</summary>
public partial class FinaleView : Node3D
{
    readonly ShaderMaterial ball, card; MultiMesh balls, cards; ColorRect sheet; public FinaleView() { } public FinaleView(ShaderMaterial b, ShaderMaterial c) { ball = b; card = c; }
    public override void _Ready()
    {
        MultiMesh Make(Mesh m, params Color[] what) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = what.Length }; for (int i = 0; i < what.Length; i++) { mm.SetInstanceTransform(i, None); mm.SetInstanceCustomData(i, what[i]); } var n = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return mm; }
        balls = Make(new SphereMesh { Radius = 1, Height = 2, RadialSegments = 72, Rings = 36, Material = ball }, new Color(5, 0, 0.42f, 0.06f), new Color(11, 0, 0.5f, 0));
        cards = Make(new QuadMesh { Size = new Vector2(2, 2), Material = card }, new Color(5, 0, 0.42f, 0), new Color(10, 0, 0.31f, 0), new Color(10, 0, 0.77f, 0), new Color(11, 0, 0.5f, 0), new Color(12, 0, 0.5f, 0));
        var over = new CanvasLayer { Layer = 0 }; AddChild(over); over.AddChild(sheet = new ColorRect { Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false }); sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); Visible = false;
    }
    static readonly Transform3D None = new(Basis.FromScale(Vector3.One * 1e-3f), Vector3.Zero);
    /// <summary>True while the body itself is still to be seen.</summary>
    public bool Body { get; private set; } = true;
    public void Follow(Finale f, ChaseCamera cam)
    {
        if (f == null) { if (Visible && !Warming) { Visible = false; sheet.Visible = false; } return; } Visible = true; float t = f.T, R = f.Who.R; Position = new Vector3(f.Who.X, f.Who.Y + 1.2f * R, f.Who.Z); float Up(float a, float b) => Num.Smooth(a, b, t);
        float star = f.StarR, hole = f.HoleR; Body = t < Finale.Star - 1.6f; cam.Zoom = 1 + 1.6f * Up(0.5f, 5) + 1.4f * Up(Finale.Burst - 1, Finale.Burst + 2);
        void Set(MultiMesh m, int i, float s, Basis b) => m.SetInstanceTransform(i, s <= 0 ? None : new Transform3D(b.Scaled(Vector3.One * s), Vector3.Zero)); var I = Basis.Identity; var lie = new Basis(Vector3.Right, -MathF.PI / 2 - 0.42f);
        Set(balls, 0, star, I); Set(cards, 0, star > 0 ? star * 3.3f /* cloud.gdshader sets the crown on the edge of a ball of this share */ : 0, I);
        float shell = t < Finale.Star ? 0 : R * (2 + 26 * MathF.Pow(Num.Clamp01((t - Finale.Star) / 9), 0.55f)); if (t > Finale.Falls - 4) shell *= 1 - Up(Finale.Falls - 4, Finale.Falls - 1); Set(cards, 1, shell, I); Set(cards, 2, shell * 0.72f, I);
        Set(balls, 1, hole, I); Set(cards, 3, hole * 3.4f, lie); Set(cards, 4, t < Finale.Burst ? 0 : hole * 6.5f, lie);
        bool calm = !Ui.UiSettings.Flashing || Ui.UiSettings.LessMotion; float white = calm ? 0.35f * Up(Finale.Star - 0.4f, Finale.Star + 0.6f) * (1 - Up(Finale.Star + 1, Finale.Star + 3)) : Up(Finale.Star - 0.15f, Finale.Star + 0.1f) * (1 - Up(Finale.Star + 0.35f, Finale.Star + 2.2f)), dark = Up(Finale.Falls - 0.8f, Finale.Falls + 0.6f); sheet.Visible = white > 0.004f || dark > 0.004f; sheet.Color = dark > 0.004f ? new Color(0, 0, 0, dark) : new Color(1, 0.97f, 0.92f, white);
    }
    public bool Warming;
}
