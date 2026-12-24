using System;
using Godot;

namespace Deepmaw;

/// <summary>Leaves and spume that a storm carries past the lens: one draw call, 700 pieces at most. PlantsView calls it.</summary>
public partial class Blown : MultiMeshInstance3D
{
    const int Most = 700; ShaderMaterial mat; Vector3 moved;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/blown.gdshader"), RenderPriority = 2 }; var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Material = mat }, InstanceCount = Most };
        var rnd = new RandomNumberGenerator { Seed = 11 }; for (int i = 0; i < Most; i++) { m.SetInstanceTransform(i, Transform3D.Identity); m.SetInstanceCustomData(i, new Color(rnd.Randf(), rnd.Randf(), rnd.Randf(), rnd.Randf())); }
        Multimesh = m; CustomAabb = new Aabb(new Vector3(-1e5f, -1e5f, -1e5f), new Vector3(2e5f, 2e5f, 2e5f)); CastShadow = ShadowCastingSetting.Off; Visible = false; TopLevel = true;
    }
    /// <summary>arm: metres from the lens to the hero; inland: metres from the lens to the waterline.</summary>
    public void Follow(Camera3D cam, float gale, float arm, float inland, Vector4 wind, float dt)
    {
        var eye = cam.GlobalPosition; Visible = gale > 0.15f && eye.Y > 0 && arm < 60 && inland > -80; if (!Visible) return; float box = 3.2f * arm + 8; moved += new Vector3(wind.X, -0.10f, wind.Y) * (0.7f * box * gale) * dt;
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); S("eye", eye); S("moved", moved); S("box", box); S("amount", gale * 0.85f); S("shore", Mathf.SmoothStep(70f, 25f, inland)); S("wind", wind);
    }
}
