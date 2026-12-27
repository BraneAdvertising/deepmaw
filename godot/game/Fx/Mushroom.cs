using System; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>
/// One Atomic blast (web: js/nuke.js, the same phases in the same seconds): the cloud (shaders/fx/blast.gdshader) and what it does on the ground (front.gdshader). Two hulls that are made while loading and only moved later.
/// All sizes are parts of the radius of the blast and stand on the curved Earth, so it looks the same at every size; a very large one is a third slower, no more: the beats are what the player knows.
/// </summary>
public partial class Mushroom : Node3D
{
    MeshInstance3D cloud, front; ShaderMaterial c, f; float t; Vector3 at; public float R { get; private set; } public bool Alive { get; private set; } public float Age => t; public float Slow { get; private set; } = 1; bool space;
    public static float Pace(float r) => Math.Clamp(MathF.Pow(r / 110, 0.05f), 0.92f, 1.35f);
    public override void _Ready()
    {
        ShaderMaterial Mat(string s, int order) { var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/fx/{s}.gdshader"), RenderPriority = order }; m.SetShaderParameter(Names.Of("noise3"), Noise3.Tex); return m; } var box = new BoxMesh();
        MeshInstance3D Hull(Material m) { var n = new MeshInstance3D { Mesh = box, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; AddChild(n); RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return n; }
        front = Hull(f = Mat("front", 1)); cloud = Hull(c = Mat("blast", 2)); TopLevel = true; Visible = false;
    }
    void Both(StringName n, Variant v) { c.SetShaderParameter(n, v); f.SetShaderParameter(n, v); }
    /// <summary>foot: on the flat map, where the rules have it.</summary>
    public void Start(Vector3 foot, float r, bool sea, bool airless, float dice, float calm)
    { at = foot; R = r; t = 0; Slow = Pace(r); Alive = true; space = airless; float a = dice * Num.Tau; Both(Names.Of("wet"), sea ? 1f : 0f); Both(Names.Of("space"), space ? 1f : 0f); Both(Names.Of("seed"), dice * 7.31f); Both(Names.Of("calm"), calm); c.SetShaderParameter(Names.Of("wind"), new Vector2(MathF.Cos(a), MathF.Sin(a))); c.SetShaderParameter(Names.Of("half_"), space ? Vector3.One * 0.8f : new Vector3(1.75f, 1.45f, 1.75f)); c.SetShaderParameter(Names.Of("mid"), space ? Vector3.Zero : new Vector3(0, 1.12f, 0)); f.SetShaderParameter(Names.Of("mid"), space ? Vector3.Zero : new Vector3(0, 0.35f, 0)); }
    /// <summary>Drawn once, too small to see, so that no program is built in play.</summary>
    public void Warm(Vector3 p) { Visible = true; cloud.Visible = front.Visible = true; Transform = new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), p); Both(Names.Of("u"), 1f); }
    public void Draw(float dt, float steps, Vector3 sunTo, Color sun, Color sky)
    {
        if (!Alive) { Visible = false; return; } t += dt; float u = t / Slow; if (u >= 15) { Alive = false; Visible = false; return; }
        var up = Vector3.Up; var p = at; float curve = 0; if (Ball.K > 0 && !space) { p = Ball.Of(at); var mid = new Vector3(Ball.At.X, -1 / Ball.K, Ball.At.Y); up = (p - mid).Normalized(); curve = R * Ball.K; }
        var side = (MathF.Abs(up.X) > 0.9f ? Vector3.Forward : Vector3.Right).Cross(up).Normalized(); var b = new Basis(side.Cross(up).Normalized() * -1, up, side); if (b.Determinant() < 0) b = new Basis(-b.X, b.Y, b.Z); Transform = new Transform3D(b.Scaled(Vector3.One * R), p); Visible = true;
        Both(Names.Of("u"), u); Both(Names.Of("curve"), curve); c.SetShaderParameter(Names.Of("steps"), steps); c.SetShaderParameter(Names.Of("sun_to"), b.Transposed() * sunTo); c.SetShaderParameter(Names.Of("sun"), new Vector3(sun.R, sun.G, sun.B)); c.SetShaderParameter(Names.Of("sky"), new Vector3(sky.R, sky.G, sky.B)); f.SetShaderParameter(Names.Of("air"), 1 - Ball.Space); var l = 0.75f * new Vector3(sun.R, sun.G, sun.B) + new Vector3(sky.R, sky.G, sky.B); f.SetShaderParameter(Names.Of("light_"), l);
        float wide = space ? 2.4f : u < 3 ? 0.35f + 1.95f * (1 - MathF.Exp(-1.3f * u)) + 0.1f : 1.75f, tall = 0.95f + 0.5f * curve * wide * wide; f.SetShaderParameter(Names.Of("half_"), new Vector3(wide, space ? wide : tall, wide));   // only as large as what it shows
    }
}
