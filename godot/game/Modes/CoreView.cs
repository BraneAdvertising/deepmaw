using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>What a match adds to the island: the core that glows, with a beam that shows it from afar and light on what stands round it. And a coat of its own colour for a rival that still wears DEEPMAW's body.</summary>
public partial class CoreView : Node3D
{
    readonly World world; MeshInstance3D core, beam; OmniLight3D light; static readonly Vector3 Away = new(0, -400, 0);
    public CoreView() { }
    public CoreView(World w) { world = w; }
    public override void _Ready()
    {
        /* made and drawn while the match loads, under the ground, so that nothing has to be compiled when the first core lies there */
        AddChild(core = new MeshInstance3D { Position = Away, Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 1.7f, RadialSegments = 16 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 1, 0.2f), EmissionEnabled = true, Emission = new Color(0.35f, 1, 0.25f), EmissionEnergyMultiplier = 3 } });
        AddChild(beam = new MeshInstance3D { Position = Away, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Mesh = new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.5f, Height = 1, RadialSegments = 12, CapTop = false, CapBottom = false }, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(0.3f, 1, 0.25f, 0.22f), CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
        AddChild(light = new OmniLight3D { Position = Away, LightColor = new Color(0.4f, 1, 0.3f), LightEnergy = 0 });
    }
    public override void _Process(double dt)
    {
        var p = world.Match?.Happenings?.Prize; if (p == null) { if (light.LightEnergy > 0) { core.Position = beam.Position = light.Position = Away; light.LightEnergy = 0; } return; }
        float y = world.Food.Y[p.Food], s = p.Size; core.Position = new Vector3(p.X, y + 0.8f * s, p.Z); core.Scale = Vector3.One * s; core.Rotation = new Vector3(0.5f, 0.6f, 0); beam.Position = new Vector3(p.X, y + 12 * s, p.Z); beam.Scale = new Vector3(2 * s, 24 * s, 2 * s); light.Position = core.Position + Vector3.Up * s; light.OmniRange = 9 * s + 6; light.LightEnergy = 3 + MathF.Sin(world.Time * 5);
    }
    static Color Coat(Species s) => s switch { Species.Gormaul => new Color(0.75f, 0.16f, 0.05f, 0.55f), Species.Skritch => new Color(0.55f, 0.6f, 0.05f, 0.55f), Species.Ferrox => new Color(0.55f, 0.58f, 0.65f, 0.6f), _ => new Color(0.1f, 0.3f, 0.6f, 0.4f) };
    /// <summary>Nothing to do once the species has its own models.</summary>
    public static void Dress(Node view, Species s) { if (ResourceLoader.Exists($"res://assets/kaiju/{s.ToString().ToLowerInvariant()}_f0.glb")) return; Put(view, new StandardMaterial3D { AlbedoColor = Coat(s), Roughness = 0.8f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }); }
    static void Put(Node n, Material coat) { if (n is GeometryInstance3D g) g.MaterialOverlay = coat; foreach (var c in n.GetChildren()) Put(c, coat); }
}
