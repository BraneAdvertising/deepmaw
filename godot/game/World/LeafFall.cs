using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Leaves and splinters of falling trees: eight trees at a time, 150 pieces each, all made at the start; the oldest gives way. PlantsView calls it. Dust is the effects lane's.</summary>
public partial class LeafFall : Node3D
{
    const int Pieces = 260, Bursts = 8; readonly MultiMeshInstance3D[] b = new MultiMeshInstance3D[Bursts]; readonly float[] age = new float[Bursts]; int next; float dice; ShaderMaterial mat;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/leaffall.gdshader") }; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = Vector2.One, Material = mat }, InstanceCount = Pieces }; for (int i = 0; i < Pieces; i++) mm.SetInstanceTransform(i, Transform3D.Identity);
        for (int i = 0; i < Bursts; i++) { AddChild(b[i] = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); age[i] = 100; }
    }
    /// <summary>high: height of the tree in metres; dx, dz: where its top falls; hits: seconds until it lies.</summary>
    public void Shed(Vector3 foot, float high, float dx, float dz, float hits, Color leaf)
    {
        int i = next; next = (i + 1) % Bursts; age[i] = 0; dice = (dice + 0.618f) % 1; var n = b[i]; n.Position = foot; n.CustomAabb = new Aabb(new Vector3(-2 * high, -1, -2 * high), new Vector3(4 * high, 2.5f * high, 4 * high)); n.SetInstanceShaderParameter(Names.Of("lie"), new Vector4(dx, dz, high, dice)); n.SetInstanceShaderParameter(Names.Of("tint"), leaf); n.SetInstanceShaderParameter(Names.Of("hits"), hits); n.SetInstanceShaderParameter(Names.Of("age"), 0f); n.Visible = true;
    }
    public void Draw(float dt, Vector4 wind) { mat.SetShaderParameter(Names.Of("wind"), wind); for (int i = 0; i < Bursts; i++) { if (!b[i].Visible) continue; age[i] += dt; if (age[i] > 7) b[i].Visible = false; else b[i].SetInstanceShaderParameter(Names.Of("age"), age[i]); } }
}
