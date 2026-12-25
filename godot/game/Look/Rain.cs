using System;
using Godot;

namespace Deepmaw;

/// <summary>Rain round the lens: one draw call of streaks.</summary>
public partial class Rain : MultiMeshInstance3D
{
    const int Most = 14000; ShaderMaterial mat; Vector3 moved; float arm = 4, clock;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/rain.gdshader") }; var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Material = mat }, InstanceCount = Most };
        var rnd = new RandomNumberGenerator { Seed = 5 }; for (int i = 0; i < Most; i++) { m.SetInstanceTransform(i, Transform3D.Identity); m.SetInstanceCustomData(i, new Color(rnd.Randf(), rnd.Randf(), rnd.Randf(), rnd.Randf())); }
        Multimesh = m; CustomAabb = new Aabb(new Vector3(-1e5f, -1e5f, -1e5f), new Vector3(2e5f, 2e5f, 2e5f)); CastShadow = ShadowCastingSetting.Off; Visible = false; TopLevel = true;
    }
    /// <summary>A roof that keeps the rain out although the picture leaves it away (the hospital of the story): middle x and z, cos and sin of its turn; half width, half depth, height. Size zero: none.</summary>
    public static Vector4 Roof; public static Vector3 RoofSize;
    public void Count(int n) { if (Multimesh != null) Multimesh.VisibleInstanceCount = Math.Min(n, Most); }
    readonly Vector4[] lit = new Vector4[8];
    public void Follow(Camera3D cam, LookWeather w, Tone t, float dt, Lamps lamps = null, float power = 0)
    {
        bool snow = w.Snow > w.Rain; float much = snow ? w.Snow : w.Rain; Visible = much > 0.02f && cam != null && cam.GlobalPosition.Y > 0; if (!Visible) return;
        float h = Math.Clamp(cam.GlobalPosition.Y, 3, 400); arm = h * 1.2f; var fall = new Vector3((snow ? 2.2f : 0.5f) * w.Wind, -1, 0.25f * w.Wind).Normalized(); moved += fall * ((snow ? 1.7f : 11) * MathF.Pow(MathF.Max(0.6f, arm / 14), 0.7f)) * dt;
        if (lamps == null || cam.GlobalPosition.Y > 60) power = 0; if (power > 0) lamps.Heads(lit); mat.SetShaderParameter(Names.Of("lamp_power"), 3.2f * power); if (power > 0) mat.SetShaderParameter(Names.Of("lamps"), lit);
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); var a = (t.Hor + t.Away) * 0.5f;
        S("roof", Roof); S("roofs", RoofSize); S("fall", fall); S("moved", moved); S("eye", cam.GlobalPosition); S("ahead", -cam.GlobalBasis.Z); S("arm", arm); S("flakes", snow ? 1 : 0); S("clock", (clock += dt) % 6283); S("amount", snow ? 1.2f * much : 0.25f + 0.50f * much); S("tint", (snow ? 1.5f : 1) * (a * (1.25f - .45f * (1 - t.Night)) + new Vector3(.02f, .022f, .026f) + t.Top * 0.3f)); S("pixel", 2 * MathF.Tan(Mathf.DegToRad(cam.Fov) / 2) / GetViewport().GetVisibleRect().Size.Y);
    }
}
