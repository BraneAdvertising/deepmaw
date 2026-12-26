using System;
using Deepmaw.Core; using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>What drives FERROX (web: js/ferrox_jets.js): two ducted thrusters behind its shins while it swims, two burners on its back in the dash. A child of its KaijuView, so lengths are in radii. Looks only.</summary>
public partial class FerroxJets : Node3D
{
    readonly MeshInstance3D[] flame = new MeshInstance3D[4], duct = new MeshInstance3D[4]; readonly MeshInstance3D[] screw = new MeshInstance3D[2]; readonly ShaderMaterial[] fire = new ShaderMaterial[2]; float swim, dash, unfold, boost, spin; bool wasSpace;
    public override void _Ready()
    {
        var cone = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 16, Rings = 1 /* the box the flame burns in */ }; var shape = new SurfaceTool(); shape.Append(cone, 0, new Transform3D(Basis.Identity, new Vector3(0, 0.5f, 0))); var up = shape.Commit();
        var ring = new TorusMesh { InnerRadius = 0.78f, OuterRadius = 1.12f, Rings = 24, RingSegments = 8 }; var metal = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.11f, 0.12f), Metallic = 0.9f, Roughness = 0.38f };
        for (int i = 0; i < 2; i++) { fire[i] = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_jet.gdshader") }; fire[i].SetShaderParameter(Names.Of("wet"), i == 0 ? 1f : 0f); fire[i].SetShaderParameter(Names.Of("colour"), i == 0 ? new Color(0.55f, 0.85f, 1) /* a screw throws foam, not fire */ : new Color(1, 0.42f, 0.12f)); }
        for (int i = 0; i < 4; i++)
        {
            AddChild(flame[i] = new MeshInstance3D { Mesh = up, MaterialOverride = fire[i / 2], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 }); AddChild(duct[i] = new MeshInstance3D { Mesh = ring, MaterialOverride = metal, ExtraCullMargin = 2 });
        }
        var bronze = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.36f, 0.16f), Metallic = 0.85f, Roughness = 0.32f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; var blades = Screw(); for (int i = 0; i < 2; i++) AddChild(screw[i] = new MeshInstance3D { Mesh = blades, MaterialOverride = bronze, ExtraCullMargin = 2 });
        Visible = false;
    }
    /// <summary>A ship's screw of five twisted blades with its hub, one radius wide, turning about y.</summary>
    static ArrayMesh Screw()
    {
        var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.Triangles); const int N = 5, K = 6; Vector3 P(float a, float r, float off, float pitch) => new((float)Math.Cos(a + off * MathF.Cos(pitch)) * r, off * r * MathF.Sin(pitch), (float)Math.Sin(a + off * MathF.Cos(pitch)) * r);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { foreach (var v in new[] { a, b, c, a, c, d }) s.AddVertex(v); }
        for (int n = 0; n < N; n++) for (int k = 0; k < K; k++)
        {
            float a = n * MathF.Tau / N, r0 = 0.16f + 0.82f * k / K, r1 = 0.16f + 0.82f * (k + 1) / K; float Wide(float r) => 0.52f * MathF.Sqrt(MathF.Max(0.02f, 1 - MathF.Pow(MathF.Abs(r - 0.55f) / 0.5f, 3))); float Pitch(float r) => MathF.Atan(0.42f / r); float sweep = 0.35f * r0 * r0, sweep1 = 0.35f * r1 * r1;
            Quad(P(a + sweep, r0, -Wide(r0), Pitch(r0)), P(a + sweep1, r1, -Wide(r1), Pitch(r1)), P(a + sweep1, r1, Wide(r1), Pitch(r1)), P(a + sweep, r0, Wide(r0), Pitch(r0)));
        }
        for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10, b = (i + 1) * MathF.Tau / 10; Vector3 C(float t, float r, float y) => new(MathF.Cos(t) * r, y, MathF.Sin(t) * r); Quad(C(a, 0.2f, -0.35f), C(b, 0.2f, -0.35f), C(b, 0.17f, 0.3f), C(a, 0.17f, 0.3f)); Quad(C(a, 0.17f, 0.3f), C(b, 0.17f, 0.3f), new(0, 0.62f, 0), new(0, 0.62f, 0)); }
        s.GenerateNormals(); return s.Commit();
    }
    /// <param name="space">out there is no water for a screw: the same two burn like rockets</param>
    public void Draw(Mover mv, bool dashes, float speed, bool runs, float dt, bool space = false)
    {
        if (space != wasSpace) { wasSpace = space; fire[0].SetShaderParameter(Names.Of("wet"), space ? 0f : 1f); fire[0].SetShaderParameter(Names.Of("colour"), space ? new Color(1, 0.36f, 0.10f) : new Color(0.55f, 0.85f, 1)); } fire[0].SetShaderParameter(Names.Of("calm"), Ui.UiSettings.Flashing ? 1f : 0.2f); fire[1].SetShaderParameter(Names.Of("calm"), Ui.UiSettings.Flashing ? 1f : 0.2f);
        boost = Num.Damp(boost, mv.Swim > 0.6f && (runs && speed > 0.2f || dashes) ? 1 : 0, 3.5f, dt); /* the run key in the water: full thrust */ spin = (spin + dt * (2 + 9 * Math.Clamp(speed, 0, 2) + 14 * boost)) % MathF.Tau;
        unfold = Num.Damp(unfold, mv.Swim > 0.6f ? 1 : 0, 3, dt); swim = Num.Damp(swim, mv.Swim > 0.6f ? Math.Clamp(0.25f + 0.6f * speed, 0, 1.3f) : 0, 4, dt); dash = Num.Damp(dash, dashes ? 1.3f : 0, dashes ? 22 : 5, dt); Visible = unfold > 0.02f || dash > 0.02f; if (!Visible) return;
        { int order = UnderWater.Deep >= 0 ? 112 : 0; if (fire[0].RenderPriority != order) fire[0].RenderPriority = fire[1].RenderPriority = order; } /* with the lens under water: after the water that is painted over the picture, or nothing is seen of them (as Sea/GlowView.cs) */
        fire[0].SetShaderParameter(Names.Of("power"), (1.6f + 1.6f * boost) * swim); fire[1].SetShaderParameter(Names.Of("power"), 2.6f * dash);
        var chest = mv.Pose.P[mv.Rig.Chest]; var turn = mv.Pose.Q[mv.Rig.Chest]; var hips = mv.Pose.Q[mv.Rig.Hips];
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? 1 : -1; System.Numerics.Vector3 at, way;
            if (i < 2) { var l = mv.Rig.Limbs[i]; at = mv.Pose.P[l.End]; way = System.Numerics.Vector3.Transform(new(0, -1, 0), hips); at += 0.2f * way; }   // lying down, its underside of old points back
            else { at = chest + System.Numerics.Vector3.Transform(new(0.36f * side, 0.12f, -0.62f), turn); way = System.Numerics.Vector3.Transform(System.Numerics.Vector3.Normalize(new(0.05f * side, -0.35f, -1)), turn); }
            float k = i < 2 ? unfold : Num.Clamp01(3 * dash), wide = (i < 2 ? 0.27f : 0.15f) * k, far = i < 2 ? (0.25f + 0.75f * swim) * (1 + 1.1f * boost) * (space ? 0.9f : 1) : 1.5f * dash; bool on = k > 0.02f; flame[i].Visible = on && far > 0.03f; duct[i].Visible = on; if (i < 2) screw[i].Visible = on && !space; if (!on) continue;
            var y = new Vector3(way.X, way.Y, way.Z).Normalized(); var x = y.Cross(Mathf.Abs(y.Y) > 0.9f ? Vector3.Forward : Vector3.Up).Normalized(); var z = x.Cross(y); var p = new Vector3(at.X, at.Y, at.Z); duct[i].Transform = new Transform3D(new Basis(x * wide, y * wide * 1.6f, z * wide), p); if (i < 2 && !space) { screw[i].Transform = new Transform3D(new Basis(x * wide * 0.8f, y * wide * 0.8f, z * wide * 0.8f) * new Basis(Vector3.Up, side * spin), p + y * wide * 0.35f); } flame[i].Transform = new Transform3D(new Basis(x * wide * 1.35f, y * far, z * wide * 1.35f), p);
        }
    }
}
