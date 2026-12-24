using System;
using Godot;

namespace Deepmaw;

/// <summary>Stand-in for the look lane: one sun, sky, mist and film-like colours. By day the sky is a photograph and the sun stands where the photograph has it; at other hours the plain sky of the engine.</summary>
public partial class LookStandIn : Node3D
{
    readonly float hour; DirectionalLight3D sun; Godot.Environment env;
    public LookStandIn() { }
    public LookStandIn(float h) { hour = h; }
    public override void _Ready()
    {
        bool photo = hour is >= 9 and <= 17; float a = (hour - 6) / 12 * MathF.PI, up = MathF.Max(0.06f, MathF.Sin(a)), low = 1 - Math.Clamp(up * 1.8f, 0, 1); const float U = 0.5947f * MathF.Tau, P = 0.2334f * MathF.PI;
        var from = photo ? new Vector3(MathF.Sin(U) * MathF.Sin(P), MathF.Cos(P), -MathF.Cos(U) * MathF.Sin(P)) : new Vector3(MathF.Cos(a), up, 0.45f);
        AddChild(sun = new DirectionalLight3D { LightColor = photo ? new Color(1, 0.93f, 0.82f) : new Color(1, 0.96f, 0.9f).Lerp(new Color(1, 0.55f, 0.28f), low), LightEnergy = photo ? 2.6f : 1.6f, ShadowEnabled = true, LightAngularDistance = 0.5f, ShadowBias = 0.06f, ShadowNormalBias = 1.4f, DirectionalShadowFadeStart = 0.85f }); sun.LookAtFromPosition(from.Normalized() * 10, Vector3.Zero);
        Material dome = photo ? new PanoramaSkyMaterial { Panorama = GD.Load<Texture2D>("res://assets/town/sky.hdr"), EnergyMultiplier = 0.95f } : new PhysicalSkyMaterial { Turbidity = 4, EnergyMultiplier = 1 };
        env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = dome }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = photo ? 0.85f : 1, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.12f,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogLightColor = new Color(0.62f, 0.73f, 0.86f), FogLightEnergy = photo ? 0.95f : 0.5f, FogDensity = 0.00016f, FogAerialPerspective = 0.4f, FogSkyAffect = 0, FogSunScatter = 0.12f, SsaoRadius = 2, SsaoIntensity = 1.7f, SsaoPower = 1.4f, SsilRadius = 6, SsilIntensity = 0.8f, SsrMaxSteps = 40,
            GlowIntensity = 0.55f, GlowBloom = 0.02f, GlowHdrThreshold = 1.4f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight, VolumetricFogDensity = 0.0005f, VolumetricFogAlbedo = new Color(0.9f, 0.94f, 1), VolumetricFogLength = 600, VolumetricFogDetailSpread = 2.2f, VolumetricFogAnisotropy = 0.55f, VolumetricFogSkyAffect = 0, AdjustmentEnabled = true, AdjustmentContrast = 1.12f, AdjustmentSaturation = 1.1f
        };
        AddChild(new WorldEnvironment { Environment = env });
    }
    public void Apply(PictureLevel l)
    {
        env.SsaoEnabled = l.Ssao; env.SsilEnabled = l.Ssil; env.SsrEnabled = l.Ssr; env.GlowEnabled = l.Glow; env.VolumetricFogEnabled = l.Air; sun.DirectionalShadowMode = l.FourSplits ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowBlendSplits = l.FourSplits; far = l.ShadowFar; split = l.FourSplits;
    }
    float far = 650; bool split = true;
    /// <summary>The shadows' reach follows the size of the hero: sharp blades of grass for a hatchling, whole streets for a giant.</summary>
    public void Fit(float arm) { sun.DirectionalShadowMaxDistance = Mathf.Clamp(arm * 22, 60, far); sun.DirectionalShadowSplit1 = split ? 0.06f : 0.22f; sun.DirectionalShadowSplit2 = 0.17f; sun.DirectionalShadowSplit3 = 0.42f; }
}
