using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Mist round the legs of a giant in the sea, so that it stands in the water and not before it: one draw call of soft sprites that go by the clock.</summary>
public partial class Mist : MultiMeshInstance3D
{
    ShaderMaterial mat; const int Many = 26;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/mist.gdshader"), RenderPriority = 21 /* after the sea and the clouds */ }; var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One, Material = mat }, InstanceCount = Many }; var r = new RandomNumberGenerator { Seed = 21 };
        for (int i = 0; i < Many; i++) { m.SetInstanceTransform(i, Transform3D.Identity); m.SetInstanceCustomData(i, new Color(i / (float)Many, r.Randf(), r.Randf(), r.Randf())); } Multimesh = m; CustomAabb = new Aabb(new Vector3(-1e7f, -1e7f, -1e7f), new Vector3(2e7f, 2e7f, 2e7f)); CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false;
    }
    /// <param name="damp">how much water is in the air, 0 a clear day .. 1</param>
    public void Follow(Monster hero, Tone t, float damp, float blend, bool warm)
    {
        float on = Mathf.SmoothStep(60, 260, hero.R) * Mathf.Lerp(.55f, 1.6f, damp) * Mathf.SmoothStep(.02f, .15f, hero.Depth / hero.R) * (1 - 0.92f * Mathf.SmoothStep(.35f, 1.1f, hero.Depth / hero.R) * Mathf.SmoothStep(.02f, .2f, hero.SpeedNow / Mathf.Sqrt(9.81f * hero.R))) /* who swims breaks through it: round him it lay like a skirt of ice */ * (hero.Alive ? 1 : 0) * (1 - Ball.Space) /* no sea to stand in up there */; Visible = on > .01f || warm; if (!Visible) return;
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); S("at", new Vector3(Num.Lerp(hero.PrevX, hero.X, blend), 0, Num.Lerp(hero.PrevZ, hero.Z, blend))); S("big", hero.R); S("amount", on); S("lit", t.Lit); S("shade", t.Shade);
    }
}
