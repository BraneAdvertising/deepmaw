using System; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>The light of a chapter until the look lane's own stands here: a clear day, a sunset with the sun over the sea, a night with a moon.</summary>
public partial class StoryLook : Node3D
{
    readonly string light; readonly Places places; public DirectionalLight3D Sun { get; private set; } public Vector3 ToSun { get; private set; } public float Power { get; private set; }
    public StoryLook() { } public StoryLook(string l, Places p) { light = l; places = p; }
    OmniLight3D key, lure;
    /// <summary>At night the hero carries its own light, the lure, and a cool one follows the lens, or it would be a black shape before black houses.</summary>
    public void Hero(Vector3 at, float yaw, float r, Vector3 eye) { if (key == null) return; var to = (eye - at).Normalized(); key.Position = at + to * 2.6f * r + new Vector3(-to.Z, 0, to.X) * 1.8f * r + Vector3.Up * 3.4f * r; key.OmniRange = 7.5f * r; lure.Position = at + new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)) * 1.7f * r + Vector3.Up * 2.5f * r; lure.OmniRange = 5 * r; }
    public override void _Ready()
    {
        if (light == "night") { AddChild(key = new OmniLight3D { LightColor = new Color(0.72f, 0.84f, 1), LightEnergy = 1.5f, OmniAttenuation = 0.8f, LightSpecular = 0.3f }); AddChild(lure = new OmniLight3D { LightColor = new Color(0.4f, 0.9f, 1), LightEnergy = 1.1f }); }
        bool night = light == "night", set = light == "sunset"; Vector3 o = new(places.Out.X, 0, places.Out.Z), a = new(places.Along.X, 0, places.Along.Z); ToSun = (set ? o + 0.55f * a + 0.24f * Vector3.Up : night ? 0.6f * o - 0.5f * a + 0.8f * Vector3.Up : 0.45f * o + 0.7f * a + 0.85f * Vector3.Up).Normalized(); Power = set ? 0.35f : night ? 0.04f : 0.9f;
        Color C(float r, float g, float b) => new(r, g, b); var top = night ? C(0.03f, 0.05f, 0.11f) : set ? C(0.16f, 0.24f, 0.46f) : C(0.13f, 0.33f, 0.68f); var rim = night ? C(0.09f, 0.12f, 0.19f) : set ? C(1, 0.55f, 0.27f) : C(0.66f, 0.79f, 0.90f);
        AddChild(Sun = new DirectionalLight3D { LightColor = night ? C(0.6f, 0.73f, 1) : set ? C(1, 0.62f, 0.34f) : C(1, 0.95f, 0.87f), LightEnergy = night ? 0.28f : set ? 1.9f : 1.9f, LightAngularDistance = 0.5f, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits }); Sun.LookAtFromPosition(Vector3.Zero, -ToSun);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = set ? 1.25f : 1, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = night ? 1.5f : set ? 1.45f : 1.2f, GlowEnabled = true, GlowIntensity = 0.4f, SsaoEnabled = true, SsaoRadius = 0.6f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.0003f, FogLightColor = rim, FogSkyAffect = 0, FogAerialPerspective = 0.7f,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = top, SkyHorizonColor = rim, SkyCurve = set ? 0.16f : 0.12f, GroundBottomColor = rim * 0.35f, GroundHorizonColor = rim, SunAngleMax = night ? 2 : set ? 14 : 6, SunCurve = 0.06f } } } });
    }
    public override void _EnterTree() => RenderingServer.GlobalShaderParameterSet("town_night", light == "night" ? 1f : light == "sunset" ? 0.25f : 0f); public override void _ExitTree() => RenderingServer.GlobalShaderParameterSet("town_night", 0f);
    /// <summary>Shadows reach as far as they matter: a hatchling's would otherwise be a smear beside its feet.</summary>
    public void Fit(float r, float eye) { float far = Math.Clamp(28 * r + 6 * eye + 6, 16, 700); if (MathF.Abs(far / Sun.DirectionalShadowMaxDistance - 1) < 0.15f) return; Sun.DirectionalShadowMaxDistance = far; Sun.ShadowNormalBias = Math.Clamp(1.2f * r + 0.35f, 0.4f, 2); Sun.ShadowBias = Math.Clamp(0.03f * r + 0.012f, 0.015f, 0.1f); }
}
