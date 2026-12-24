using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The light of the cars' head lamps on the road: one flat card in front of each car near the lens, all in one draw call; nothing by day.</summary>
public partial class HeadLamps : Node3D
{
    const float Long = 15, Wide = 9, Reach = 260; readonly World w; MultiMesh many;
    public HeadLamps() { }
    public HeadLamps(World world) { w = world; }
    public override void _Ready()
    {
        var card = new PlaneMesh { Size = new Vector2(Wide, Long), CenterOffset = new Vector3(0, 0, Long / 2), Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/beam.gdshader"), RenderPriority = 1 } }; float h = w.Island.Half;
        many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = card, InstanceCount = Math.Max(1, w.Crowd.Cars), VisibleInstanceCount = 0 }; AddChild(new MultiMeshInstance3D { Multimesh = many, Layers = Fx.Bodies /* no burnt ground and no dust is painted on light: pale dust made it a white sheet */, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)) });
    }
    /// <summary>on: how far the lamps are lit, 0..1 (Look.LampLight).</summary>
    public void Draw(float blend, Vector3 eye, float on)
    {
        int n = 0; if (on > 0.01f) { var c = w.Crowd; float back = (1 - blend) * World.Dt; for (int i = 0; i < c.Cars; i++) { if (!w.Food.Alive[c.CarFood[i]]) continue; float s = MathF.Sin(c.Cyaw[i]), k = MathF.Cos(c.Cyaw[i]), front = c.CarKind[i] == 2 ? 5.2f : 2.1f, x = c.Cx[i] + s * (front - c.Cv[i] * back), z = c.Cz[i] + k * (front - c.Cv[i] * back), dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > Reach * Reach) continue; many.SetInstanceTransform(n++, new Transform3D(new Basis(Vector3.Up, c.Cyaw[i]), new Vector3(x, c.Cy[i] + 0.09f, z))); } }
        many.VisibleInstanceCount = n;
    }
}
