using System;
using Godot;

namespace Deepmaw;

/// <summary>Stand-in for the look lane: one sun, a plain sky, mist and film-like colours.</summary>
public partial class LookStandIn : Node3D
{
    readonly float hour;
    public LookStandIn() { }
    public LookStandIn(float h) { hour = h; }
    public override void _Ready()
    {
        float a = (hour - 6) / 12 * MathF.PI, up = MathF.Max(0.06f, MathF.Sin(a)), low = 1 - Math.Clamp(up * 1.8f, 0, 1);
        var sun = new DirectionalLight3D { LightColor = new Color(1, 0.96f, 0.9f).Lerp(new Color(1, 0.55f, 0.28f), low), LightEnergy = 1.6f, ShadowEnabled = true, DirectionalShadowMaxDistance = 700, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, LightAngularDistance = 0.5f };
        AddChild(sun); sun.LookAtFromPosition(Vector3.Zero, new Vector3(-MathF.Cos(a), -up, -0.45f));
        var sky = new Sky { SkyMaterial = new PhysicalSkyMaterial { Turbidity = 4, EnergyMultiplier = 1 } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.1f,
            SsaoEnabled = true, SsaoRadius = 2, GlowEnabled = true, GlowIntensity = 0.5f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.00035f, FogAerialPerspective = 0.7f, FogSkyAffect = 0 } });
    }
}
