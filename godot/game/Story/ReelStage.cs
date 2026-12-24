using System; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot; using Vector3 = Godot.Vector3;
namespace Deepmaw.Story;

/// <summary>What stood on the sea before OPERATION DEEPWATER (web: js/story_reel.js): a tower on a barge with the device on top, grey ships "a safe distance away", a launch going home; and the cloud.</summary>
public partial class ReelStage : Node3D
{
    readonly Places places; Node3D tower, boat; readonly System.Collections.Generic.List<(Node3D n, float sway, float far)> all = new(); ShaderMaterial cloud; MeshInstance3D box, ring; OmniLight3D glow; float t, age = -1; public float Flash => age < 0 ? 0 : MathF.Max(0, 1 - age / 1.1f);
    public ReelStage() { } public ReelStage(Places p) { places = p; }
    public override void _Ready()
    {
        var m = ShoreView.Models("res://assets/story/reel.glb"); var mat = ShoreView.Paint(0.6f); float f = MathF.Atan2(places.Out.X, places.Out.Z);
        Node3D Put(string name, float across, float near, float yaw, float sway) { var p = places.Device + across * places.Along - near * places.Out; var n = new MeshInstance3D { Mesh = m[name], MaterialOverride = mat, Position = new(p.X, 0, p.Z), RotationOrder = EulerOrder.Yxz, Rotation = new(0, yaw, 0) }; AddChild(n); all.Add((n, sway, MathF.Sqrt(across * across + near * near))); return n; }
        tower = Put("tower", 0, 0, f + 0.5f, 0.25f); Put("warship", -120, 120, f + 1.75f, 1); Put("warship", 118, 70, f - 1.35f, 1); Put("warship", 250, -30, f - 1.2f, 1); Put("warship", -270, -10, f + 1.9f, 1); Put("warship", 66, 262, f + 1.25f, 1); boat = Put("launch", -26, 190, f + 2.6f, 2.4f);
        cloud = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/blast.gdshader") }; var d = places.Device; AddChild(box = new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One }, MaterialOverride = cloud, Position = new(d.X, 0, d.Z), CustomAabb = new Aabb(new(-170, 0, -170), new(340, 680, 340)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.93f, OuterRadius = 1, Rings = 96, RingSegments = 8 }, Position = new(d.X, 1, d.Z), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1, 1, 1, 0.7f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } });
        AddChild(glow = new OmniLight3D { Position = new(d.X, 90, d.Z), OmniRange = 900, LightEnergy = 0, LightColor = new Color(1, 0.93f, 0.8f) });
    }
    public void Sun(Vector3 to) => cloud.SetShaderParameter(Names.Of("to_sun"), to);
    public void Blast() { age = 0; tower.Visible = false; }
    public void Step(float dt)
    {
        t += dt; if (age >= 0) age += dt; cloud.SetShaderParameter(Names.Of("age"), MathF.Max(0, age)); glow.LightEnergy = age < 0 ? 0 : 60 * MathF.Exp(-1.3f * age); ring.Visible = age is > 0.05f and < 9; if (ring.Visible) { float r = 95 * age; ring.Scale = new(r, 9 * MathF.Exp(-0.25f * age), r); ((StandardMaterial3D)ring.MaterialOverride).AlbedoColor = new Color(1, 1, 1, 0.6f * MathF.Exp(-0.35f * age)); }
        foreach (var (n, sway, far) in all) { float w = 0.012f * sway, k = age < 0 ? 0 : MathF.Max(0, age - far / 95), a = k > 0 ? 0.3f * MathF.Exp(-0.42f * k) * MathF.Sin(1.9f * k) * MathF.Min(1, 1.5f * k) : 0;   /* the blast's sea reaches it and lays it over */ n.Rotation = new(0.4f * w * MathF.Sin(0.9f * t + 2 * far) + 0.35f * a, n.Rotation.Y, w * MathF.Sin(0.7f * t + far) + a * MathF.Min(1, sway)); n.Position = new(n.Position.X, 0.25f * sway * MathF.Sin(0.8f * t + far) + 4 * a, n.Position.Z); }
        float y = boat.Rotation.Y; boat.Position += new Vector3(MathF.Sin(y), 0, MathF.Cos(y)) * 5 * dt;
    }
}
