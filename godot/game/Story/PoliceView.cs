using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Cruisers' blue and red, the officers' torches, what they have noticed, and their shots. Bodies and cars are drawn by ShoreView like everything else that can be eaten.</summary>
public partial class PoliceView : Node3D
{
    readonly World w; readonly Police police; readonly OmniLight3D[] red = new OmniLight3D[4], blue = new OmniLight3D[4]; readonly MeshInstance3D[] bar = new MeshInstance3D[8]; readonly SpotLight3D[] torch = new SpotLight3D[8]; readonly SpotLight3D[] beam = new SpotLight3D[4]; readonly MeshInstance3D[] cone = new MeshInstance3D[8]; readonly Label3D[] mark = new Label3D[8]; readonly MeshInstance3D[] trace = new MeshInstance3D[12]; readonly float[] life = new float[12]; readonly OmniLight3D flash = new() { LightColor = new Color(1, 0.8f, 0.5f), OmniRange = 9, LightEnergy = 0 }; int nt; float t; static readonly Vector3 Away = new(0, -500, 0);
    public PoliceView() { } public PoliceView(World world, Police p) { w = world; police = p; }
    public override void _Ready()
    {
        for (int i = 0; i < 4; i++) { AddChild(red[i] = new OmniLight3D { LightColor = new Color(1, 0.08f, 0.05f), OmniRange = 26, Position = Away }); AddChild(blue[i] = new OmniLight3D { LightColor = new Color(0.1f, 0.25f, 1), OmniRange = 26, Position = Away }); AddChild(beam[i] = new SpotLight3D { LightColor = new Color(1, 0.95f, 0.85f), LightEnergy = 5, LightSpecular = .06f, SpotRange = 34, SpotAngle = 24, Position = Away });
            for (int k = 0; k < 2; k++) AddChild(bar[2 * i + k] = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.62f, 0.14f, 0.32f) }, Position = Away, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = k == 0 ? new Color(1, 0.05f, 0.03f) : new Color(0.08f, 0.2f, 1) } }); }
        var air = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/beam.gdshader") };
        for (int i = 0; i < 8; i++) { AddChild(torch[i] = new SpotLight3D { LightColor = new Color(0.92f, 0.96f, 1), LightEnergy = 7, LightSpecular = .06f /* more, and a wet street mirrors it as a white ball bigger than a car */, SpotRange = 30, SpotAngle = 17, SpotAngleAttenuation = 0.7f, Position = Away, ShadowEnabled = i < 4 }); AddChild(cone[i] = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 2.6f, Height = 10, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false }, MaterialOverride = air, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Away });
            AddChild(mark[i] = new Label3D { Text = "?", Font = Ui.UiStyle.Font(900), FontSize = 96, PixelSize = 0.006f, OutlineSize = 18, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Position = Away }); }
        for (int i = 0; i < trace.Length; i++) AddChild(trace[i] = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.03f, 0.03f, 1) }, Position = Away, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(3, 2.4f, 1.4f) } }); AddChild(flash);
    }
    /// <summary>After each step of the world: its shots.</summary>
    public void Apply()
    {
        foreach (var b in police.Bangs) { var a = new Vector3(b.X, b.Y, b.Z); var z = new Vector3(b.Tx, b.Ty, b.Tz); var m = trace[nt]; life[nt] = 0.07f; nt = (nt + 1) % trace.Length; m.LookAtFromPosition((a + z) / 2, z); m.Scale = new(1, 1, a.DistanceTo(z)); flash.Position = a; flash.LightEnergy = 6; }
    }
    public void Draw(float dt)
    {
        t += dt; flash.LightEnergy = Mathf.MoveToward(flash.LightEnergy, 0, 80 * dt); for (int i = 0; i < trace.Length; i++) if (life[i] > 0 && (life[i] -= dt) <= 0) trace[i].Position = Away;
        for (int i = 0; i < 4; i++)
        {
            var c = police.Fleet[i]; bool on = c.State != Drive.Off && c.Food >= 0; float y = on ? w.Food.Y[c.Food] : 0; var at = new Vector3(c.X, y, c.Z); var f = new Vector3(MathF.Sin(c.Yaw), 0, MathF.Cos(c.Yaw)); var s = new Vector3(f.Z, 0, -f.X); bool phase = (int)(t * 5 + i * 0.4f) % 2 == 0;
            if (!on) { red[i].Position = blue[i].Position = beam[i].Position = bar[2 * i].Position = bar[2 * i + 1].Position = Away; continue; }
            red[i].Position = at + Vector3.Up * 2 + s * 0.5f; blue[i].Position = at + Vector3.Up * 2 - s * 0.5f; red[i].LightEnergy = c.Lights && phase ? 5 : 0; blue[i].LightEnergy = c.Lights && !phase ? 7 : 0; beam[i].LookAtFromPosition(at + f * 2.3f + Vector3.Up * 0.7f, at + f * 12); for (int k = 0; k < 2; k++) { bar[2 * i + k].Position = at + Vector3.Up * 1.62f + s * (k == 0 ? 0.38f : -0.38f); bar[2 * i + k].Rotation = new(0, c.Yaw, 0); ((StandardMaterial3D)bar[2 * i + k].MaterialOverride).EmissionEnergyMultiplier = c.Lights && phase == (k == 0) ? 7 : 0.15f; }
        }
        for (int i = 0; i < 8; i++)
        {
            var o = police.Fleet[i / 2].Crew[i % 2]; if (o.Food < 0) { torch[i].Position = cone[i].Position = mark[i].Position = Away; continue; } var f = new Vector3(MathF.Sin(o.Yaw), 0, MathF.Cos(o.Yaw)); var hand = new Vector3(o.X, w.Food.Y[o.Food] + 1.4f, o.Z) + f * 0.45f + new Vector3(f.Z, 0, -f.X) * 0.2f; var aim = (f + Vector3.Down * 0.12f).Normalized(); torch[i].LookAtFromPosition(hand, hand + aim);
            cone[i].GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Down, aim)), hand + aim * 5); bool sees = o.Sees; mark[i].Position = o.Aware > 0.3f ? new Vector3(o.X, w.Food.Y[o.Food] + 2.45f, o.Z) : Away; mark[i].Text = sees ? "!" : "?"; mark[i].Modulate = sees ? new Color(1, 0.3f, 0.22f) : new Color(1, 0.83f, 0.25f);
        }
    }
}
