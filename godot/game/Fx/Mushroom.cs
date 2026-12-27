using System;
using Godot;

namespace Deepmaw;

/// <summary>A blast in units of its radius. The front follows the depth of the scene.
/// The second volume holds the fireball, the water column or the gas expanding in space.</summary>
public partial class Mushroom : Node3D
{
    MeshInstance3D cloud, front;
    ShaderMaterial gas, wave;
    Vector3 foot;
    bool space;
    float radius;
    public bool Alive { get; private set; }
    public float Age { get; private set; }
    public float Slow { get; private set; } = 1;

    public override void _Ready()
    {
        var box = new BoxMesh();
        MeshInstance3D Hull(string name, int order, out ShaderMaterial mat)
        {
            mat = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/fx/{name}.gdshader"), RenderPriority = order };
            mat.SetShaderParameter(Names.Of("noise3"), Noise3.Tex);
            var node = new MeshInstance3D
            {
                Mesh = box, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                GIMode = GeometryInstance3D.GIModeEnum.Disabled
            };
            AddChild(node);
            RenderingServer.InstanceSetIgnoreCulling(node.GetInstance(), true);
            return node;
        }
        front = Hull("front", 1, out wave);
        cloud = Hull("blast", 2, out gas);
        TopLevel = true;
        Visible = false;
    }

    void Both(string key, float value)
    {
        var name = Names.Of(key);
        gas.SetShaderParameter(name, value);
        wave.SetShaderParameter(name, value);
    }

    public void Warm(Vector3 at)
    {
        Visible = cloud.Visible = front.Visible = true;
        Transform = new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), at);
        Both("u", 1);
    }

    public void Start(Vector3 at, float r, bool sea, bool airless, float dice, float calm)
    {
        foot = at;
        radius = r;
        space = airless;
        Age = 0;
        Slow = Math.Clamp(MathF.Pow(r / 110, 0.05f), 0.92f, 1.35f);
        Alive = true;
        Both("wet", sea ? 1 : 0);
        Both("space", space ? 1 : 0);
        Both("seed", dice * 7.31f);
        Both("calm", calm);
        gas.SetShaderParameter(Names.Of("wind"), Vector2.FromAngle(dice * Mathf.Tau));
        gas.SetShaderParameter(Names.Of("half_"), space ? Vector3.One * 0.8f : new Vector3(1.75f, 1.45f, 1.75f));
        gas.SetShaderParameter(Names.Of("mid"), space ? Vector3.Zero : Vector3.Up * 1.12f);
        wave.SetShaderParameter(Names.Of("mid"), space ? Vector3.Zero : Vector3.Up * 0.35f);
    }

    public void Draw(float dt, int steps, Vector3 sunTo, Vector3 sun, Vector3 sky)
    {
        if (!Alive) { Visible = false; return; }
        Age += dt;
        float u = Age / Slow;
        if (u >= (space ? 7 : 15)) { Alive = Visible = false; return; }

        // Build a tangent frame at the impact, including the change of vertical across a continent.
        var at = foot;
        var basis = Basis.Identity;
        float curve = 0;
        if (!space && Ball.K > 0)
        {
            at = Ball.Of(foot);
            var up = (at - new Vector3(Ball.At.X, -1 / Ball.K, Ball.At.Y)).Normalized();
            var side = (MathF.Abs(up.X) > 0.9f ? Vector3.Forward : Vector3.Right).Cross(up).Normalized();
            basis = new Basis(up.Cross(side), up, side);
            curve = radius * Ball.K;
        }
        Transform = new Transform3D(basis.Scaled(Vector3.One * radius), at);
        Visible = true;
        Both("u", u);
        Both("curve", curve);
        gas.SetShaderParameter(Names.Of("steps"), (float)steps);
        gas.SetShaderParameter(Names.Of("sun_to"), basis.Transposed() * sunTo);
        gas.SetShaderParameter(Names.Of("sun"), sun);
        gas.SetShaderParameter(Names.Of("sky"), sky);
        wave.SetShaderParameter(Names.Of("air"), 1 - Ball.Space);
        wave.SetShaderParameter(Names.Of("light_"), 0.75f * sun + sky);
        float wide = space ? 2.4f : 0.45f + 1.95f * (1 - MathF.Exp(-1.3f * u));
        float tall = space ? wide : 0.95f + 0.5f * curve * wide * wide;
        wave.SetShaderParameter(Names.Of("half_"), new Vector3(wide, tall, wide));
    }
}
