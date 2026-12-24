using System;
using Deepmaw.Core; using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>What drives FERROX (web: js/ferrox_jets.js): two ducted thrusters behind its shins while it swims, two burners on its back in the dash. A child of its KaijuView, so lengths are in radii. Looks only.</summary>
public partial class FerroxJets : Node3D
{
    readonly MeshInstance3D[] flame = new MeshInstance3D[4], duct = new MeshInstance3D[4]; readonly ShaderMaterial[] fire = new ShaderMaterial[2]; float swim, dash, unfold;
    public override void _Ready()
    {
        var cone = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 1, Height = 1, RadialSegments = 20, Rings = 8, CapTop = false, CapBottom = false }; var shape = new SurfaceTool(); shape.AppendFrom(cone, 0, new Transform3D(Basis.Identity, new Vector3(0, 0.5f, 0))); var up = shape.Commit();
        var ring = new TorusMesh { InnerRadius = 0.78f, OuterRadius = 1.12f, Rings = 24, RingSegments = 8 }; var metal = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.11f, 0.12f), Metallic = 0.9f, Roughness = 0.38f };
        for (int i = 0; i < 2; i++) { fire[i] = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_jet.gdshader") }; fire[i].SetShaderParameter(Names.Of("wet"), i == 0 ? 1f : 0f); fire[i].SetShaderParameter(Names.Of("colour"), i == 0 ? new Color(1, 0.3f, 0.2f) : new Color(1, 0.42f, 0.12f)); }
        for (int i = 0; i < 4; i++)
        {
            AddChild(flame[i] = new MeshInstance3D { Mesh = up, MaterialOverride = fire[i / 2], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 }); AddChild(duct[i] = new MeshInstance3D { Mesh = ring, MaterialOverride = metal, ExtraCullMargin = 2 });
        }
        Visible = false;
    }
    public void Draw(Mover mv, bool dashes, float speed, float dt)
    {
        unfold = Num.Damp(unfold, mv.Swim > 0.6f ? 1 : 0, 3, dt); swim = Num.Damp(swim, mv.Swim > 0.6f ? Math.Clamp(0.25f + 0.6f * speed, 0, 1.3f) : 0, 4, dt); dash = Num.Damp(dash, dashes ? 1.3f : 0, dashes ? 22 : 5, dt); Visible = unfold > 0.02f || dash > 0.02f; if (!Visible) return;
        fire[0].SetShaderParameter(Names.Of("power"), 1.6f * swim); fire[1].SetShaderParameter(Names.Of("power"), 2.6f * dash);
        var chest = mv.Pose.P[mv.Rig.Chest]; var turn = mv.Pose.Q[mv.Rig.Chest]; var hips = mv.Pose.Q[mv.Rig.Hips];
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? 1 : -1; System.Numerics.Vector3 at, way;
            if (i < 2) { var l = mv.Rig.Limbs[i]; at = mv.Pose.P[l.End]; way = System.Numerics.Vector3.Transform(new(0, -1, 0), hips); at += 0.12f * way; }   // lying down, its underside of old points back
            else { at = chest + System.Numerics.Vector3.Transform(new(0.36f * side, 0.12f, -0.62f), turn); way = System.Numerics.Vector3.Transform(System.Numerics.Vector3.Normalize(new(0.05f * side, -0.35f, -1)), turn); }
            float k = i < 2 ? unfold : Num.Clamp01(3 * dash), wide = (i < 2 ? 0.17f : 0.15f) * k, far = i < 2 ? 0.25f + 0.75f * swim : 1.5f * dash; bool on = k > 0.02f; flame[i].Visible = on && far > 0.03f; duct[i].Visible = on; if (!on) continue;
            var y = new Vector3(way.X, way.Y, way.Z).Normalized(); var x = y.Cross(Mathf.Abs(y.Y) > 0.9f ? Vector3.Forward : Vector3.Up).Normalized(); var z = x.Cross(y); var p = new Vector3(at.X, at.Y, at.Z); duct[i].Transform = new Transform3D(new Basis(x * wide, y * wide * 1.6f, z * wide), p); flame[i].Transform = new Transform3D(new Basis(x * wide * 0.85f, y * far, z * wide * 0.85f), p);
        }
    }
}
