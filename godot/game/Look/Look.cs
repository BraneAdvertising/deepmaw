using System;
using Godot;

namespace Deepmaw;

/// <summary>What the weather is, 0..1 each.</summary>
public struct LookWeather
{
    public float Rain, Dark, Fog, Wind, Storm;
    /// <summary>The kinds of the web version (ST in js/weather.js).</summary>
    public static LookWeather Of(string name) => name switch { "rain" => new() { Rain = .6f, Dark = .75f, Fog = .15f, Wind = .35f }, "storm" => new() { Rain = 1, Dark = 1, Fog = .15f, Wind = .85f, Storm = 1 }, "mist" => new() { Dark = .28f, Fog = 1, Wind = .1f }, _ => new() { Wind = .12f } };
}

/// <summary>Sun, moon, sky, clouds, haze, rain and the finishing of the picture. Everything follows Hour and Now, which may change at any time.</summary>
public partial class Look : Node3D
{
    public float Hour = 16; public LookWeather Now = LookWeather.Of("clear"); public LookLevel Level { get; private set; } = LookLevels.High;
    /// <summary>Direction to the light that throws the shadows (sun or moon), its strength 0..1 by day; for the sea and the depth.</summary>
    public Vector3 SunDir { get; private set; } = Vector3.Up; public Tone Tone { get; private set; }
    public float Wet { get; private set; }
    /// <summary>0 by day, 1 at night or under heavy clouds: street lamps and windows.</summary>
    public float LampLight => Mathf.SmoothStep(0.10f, -0.04f, 0.92f * MathF.Sin((Hour - 6) / 12 * MathF.PI) - 0.12f * Now.Dark);
    public Texture2D Picture => dome.A;
    DirectionalLight3D sun; Godot.Environment env; ShaderMaterial sky; SkyDome dome, next; Rain rain; Lamps lamps; DirectionalLight3D fill; float boltAt = -9, boltNext = 4, boltX = 1, boltZ; readonly RandomNumberGenerator luck = new() { Seed = 3 }; float seconds, stale; bool first = true;
    public Look() { }
    public Look(float hour, string weather = "clear", string level = null) { Hour = hour; Now = LookWeather.Of(weather); Wet = Now.Rain > 0 ? 1 : 0; if (level != null) Level = LookLevels.Named(level); }
    public override void _Ready()
    {
        AddChild(sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, LightAngularDistance = 0.55f, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.85f, ShadowBias = 0.04f, ShadowNormalBias = 1.2f });
        AddChild(fill = new DirectionalLight3D { ShadowEnabled = false, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, LightSpecular = 0, LightVolumetricFogEnergy = 0 /* otherwise wet streets mirror a lamp that is not there, and the haze glows */, LightColor = new Color(.62f, .76f, 1) });   // at night: a weak cool light from beyond what one looks at, so that bodies keep an edge against the dark; also the flash of lightning
        sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/sky.gdshader") }; sky.SetShaderParameter("moon_tex", GD.Load<Texture2D>("res://assets/sky/moon_near.png")); sky.SetShaderParameter("milky_tex", GD.Load<Texture2D>("res://assets/sky/milkyway.jpg")); sky.SetShaderParameter("shape_tex", GD.Load<Texture3D>("res://assets/sky/cloud_shape_128.png")); sky.SetShaderParameter("wind", SkyDome.Wind);
        env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size256, ProcessMode = Sky.ProcessModeEnum.Incremental }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapAgxContrast = 1.55f, TonemapAgxWhite = 14, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, GlowEnabled = true, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, GlowHdrThreshold = 1.1f, GlowHdrScale = 1.5f, AdjustmentEnabled = true };
        AddChild(new WorldEnvironment { Environment = env }); AddChild(rain = new Rain());
        Use(Level); Apply();
    }
    /// <summary>Switches the quality. Only values change, no shader is compiled.</summary>
    public void Use(LookLevel l)
    {
        Level = l; if (env == null) return;
        next?.QueueFree(); next = null; SkyDome Make(bool quiet) { Aim(); var d = new SkyDome(l.Dome, 16) { Quiet = quiet, Sun = SunDir, Cover = Cover(), Heavy = Now.Dark * Now.Dark }; if (quiet) d.Km = dome.Km; AddChild(d); return d; }
        if (dome == null) { dome = Make(false); dome.Changed = Pictures; Pictures(); } else if (dome.Size != l.Dome) next = Make(true);   // the old clouds stay until the new picture is whole
        sun.DirectionalShadowMaxDistance = l.ShadowReach; env.SsaoEnabled = l.Ao; env.SsaoRadius = 1.6f; env.SsaoIntensity = 1.8f; env.SsaoPower = 1.4f; env.SsilEnabled = l.Bounce; env.SsrEnabled = l.Mirror && Wet > 0.05f; env.SsrMaxSteps = l.MirrorSteps; env.SsrFadeIn = 0.1f; env.SsrFadeOut = 1.5f; env.SsrDepthTolerance = 0.6f; env.VolumetricFogEnabled = l.Volume; rain.Count(l.Drops);
        var v = GetViewport(); v.Scaling3DMode = l.Scale < 1 ? Viewport.Scaling3DModeEnum.Fsr2 : Viewport.Scaling3DModeEnum.Bilinear; v.Scaling3DScale = l.Scale; v.FsrSharpness = 0.3f; v.UseTaa = l.Taa && l.Scale >= 1; v.ScreenSpaceAA = l.Taa || l.Scale < 1 ? Viewport.ScreenSpaceAAEnum.Disabled : Viewport.ScreenSpaceAAEnum.Fxaa;
    }
    /// <summary>Street lamps: (foot of the pole, where the head points).</summary>
    public void Light(System.Collections.Generic.List<(Vector3, float)> places) { lamps?.QueueFree(); AddChild(lamps = new Lamps(places) { Lights = Level.Lights }); }
    /// <summary>Behind the loading screen: every level is drawn for a moment, so that a switch in play has nothing left to compile.</summary>
    public async System.Threading.Tasks.Task Warm() { var want = Level; foreach (var l in LookLevels.All) { Use(l); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } Use(want); }
    /// <summary>Pipelines the renderer has compiled so far.</summary>
    public static long Compiled() { long n = 0; foreach (var i in new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }) n += (long)RenderingServer.GetRenderingInfo(i); return n; }
    /// <summary>Waits until nothing is being compiled any more: a game told to quit in the middle of it never ends (Godot 4.8).</summary>
    public static async System.Threading.Tasks.Task Settled(Node n) { long last = -1; for (int calm = 0, i = 0; calm < 8 && i < 240; i++) { await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); long c = Compiled(); calm = c == last ? calm + 1 : 0; last = c; } GD.Print($"compiled {last}"); }
    float Cover() => Mathf.Lerp(0.44f, 1, Mathf.SmoothStep(0, 0.55f, Now.Dark));
    void Pictures() { sky.SetShaderParameter("dome_a", dome.A); sky.SetShaderParameter("dome_b", dome.B); }
    void Aim()
    {
        float a = (Hour - 6) / 12 * MathF.PI, up = 0.92f * MathF.Sin(a), n = Mathf.SmoothStep(-0.03f, -0.10f, up); Tone = Tone.At(up).Under(Now.Dark);
        var s = new Vector3(MathF.Cos(a), up, 0.45f).Normalized(); var m = new Vector3(0.62f, 0.42f, -0.55f).Normalized(); SunDir = n > 0.5f ? m : s; sky?.SetShaderParameter("moon_dir", m); sky?.SetShaderParameter("sun_dir", s);
    }
    void Apply()
    {
        Aim(); var t = Tone; float d = Now.Dark;
        sun.LookAtFromPosition(Vector3.Zero, -SunDir); sun.LightColor = C(t.Sun); sun.LightEnergy = t.Power * Mathf.SmoothStep(-0.01f, 0.05f, SunDir.Y); sun.Visible = sun.LightEnergy > 0.004f; sun.LightVolumetricFogEnergy = 1.2f; sun.ShadowOpacity = 1 - 0.75f * d * d; sun.LightSpecular = 0.7f * (1 - 0.95f * d);
        void S(string n, Variant v) => sky.SetShaderParameter(n, v);
        S("top", t.Top); S("horizon", t.Hor); S("away", t.Away); S("mid", t.Mid); S("ground", t.Ground); S("sun_col", t.Sun * MathF.Min(1, t.Power / 1.7f) * (1 - t.Night) * (1 - .97f * d)); S("disc", 1 - d); S("night", t.Night * (1 - 0.9f * Mathf.SmoothStep(0.2f, 0.7f, d))); S("lit", t.Lit); S("shade", t.Shade); S("city", new Vector3(.017f, .0145f, .0135f) * t.Night * d);
        env.AmbientLightSkyContribution = 1; env.AmbientLightEnergy = t.Ambient; env.TonemapExposure = t.Exposure; env.GlowIntensity = 0.30f + 0.10f * t.Night; env.GlowBloom = 0.01f; env.AdjustmentContrast = 1.05f; env.AdjustmentSaturation = 1.30f - 0.18f * d;
        var f = (t.Hor * 0.45f + t.Away * 0.55f); env.FogLightColor = C(f); env.FogLightEnergy = 1; env.FogSunScatter = 0.12f * (1 - d) * (1 - t.Night); env.FogDensity = 0.00028f * t.Fog + 0.0005f * Now.Rain + 0.012f * Now.Fog * Now.Fog; env.FogAerialPerspective = 0.55f * (1 - Now.Fog); env.FogSkyAffect = 0.6f * Now.Fog; env.FogHeight = 30; env.FogHeightDensity = 0.004f * Now.Fog;
        env.VolumetricFogDensity = 0.002f + 0.003f * Now.Rain + 0.03f * Now.Fog; env.VolumetricFogAlbedo = new Color(.9f, .93f, 1); env.VolumetricFogLength = 180; env.VolumetricFogAmbientInject = 0.05f; env.VolumetricFogSkyAffect = 0; env.SsrEnabled = Level.Mirror && Wet > 0.05f;
        dome.Sun = SunDir; dome.Cover = Cover(); dome.Heavy = d * d;
    }
    /// <summary>Raised with the seconds until the thunder is heard and how near it is, 0..1.</summary>
    public Action<float, float> Thunder; public bool Soft; // reduced motion: one slow swell instead of flickers
    void Flash(float dt)
    {
        var cam = GetViewport().GetCamera3D(); float k = 0;
        if (Now.Storm > .5f) { if ((boltNext -= dt) < 0) { boltNext = luck.RandfRange(4, 11); boltAt = seconds; float a = luck.RandfRange(-.8f, .8f), far = luck.RandfRange(.3f, 3.3f); var f = cam != null ? -cam.GlobalBasis.Z : Vector3.Forward; float y = MathF.Atan2(f.X, f.Z) + a; boltX = MathF.Sin(y); boltZ = MathF.Cos(y); Thunder?.Invoke(far / .34f, 1 - far / 3.3f); } }
        float s = seconds - boltAt; if (s >= 0 && s < 1.2f) k = Soft ? .35f * Mathf.SmoothStep(0, .35f, s) * (1 - Mathf.SmoothStep(.45f, 1.2f, s)) : s < .15f ? Mathf.SmoothStep(0, .03f, s) * (1 - .85f * Mathf.SmoothStep(.05f, .15f, s)) : .15f + .7f * Mathf.SmoothStep(.17f, .21f, s) - .85f * Mathf.SmoothStep(.24f, .8f, s);   // two flickers, never more than three in a second
        k = MathF.Max(0, k); RenderingServer.GlobalShaderParameterSet("look_flash", new Vector4(boltX, boltZ, k, 0)); var v = cam != null ? cam.GlobalBasis.Z : Vector3.Back;
        if (k > .01f) { fill.Visible = true; fill.LightEnergy = 1.6f * k * (Tone.Night > .5f ? .35f : 1); fill.LookAtFromPosition(Vector3.Zero, new Vector3(-boltX, -.7f, -boltZ)); }
        else { fill.LightEnergy = .16f * Tone.Night; fill.Visible = Tone.Night > .05f; fill.LookAtFromPosition(Vector3.Zero, new Vector3(v.X, -.55f, v.Z).Normalized()); }
    }
    /// <summary>For pictures: lightning now.</summary>
    public void Strike() { boltNext = 0; }
    public static Color C(Vector3 v) => new Color(v.X, v.Y, v.Z).LinearToSrgb();
    float shown = float.NaN; LookWeather last;
    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.1); seconds += dt; Wet = Now.Rain > 0.05f ? MathF.Min(1, Wet + dt * Now.Rain / 22) : MathF.Max(0, Wet - dt / 130);
        if (!last.Equals(Now) || MathF.Abs(Hour - shown) > 0.004f || float.IsNaN(shown)) { shown = Hour; last = Now; Apply(); }
        dome.Step(dt, seconds % 4096); if (next != null) { next.Step(dt, seconds % 4096); if (next.Whole) { dome.QueueFree(); dome = next; next = null; dome.Changed = Pictures; Pictures(); dome.Step(0, seconds % 4096); } } RenderingServer.GlobalShaderParameterSet("look_wet", new Vector4(Now.Rain, Wet, LampLight, seconds % 512));
        Flash(dt);
        stale += dt; if (stale > 6) { stale = 0; sky.SetShaderParameter("haze", 0.17f + 0.0001f * (seconds % 2)); }   // the light the sky gives is taken again now and then
        var cam = GetViewport().GetCamera3D(); rain.Follow(cam, Now, Tone, dt); lamps?.Follow(cam?.GlobalPosition ?? Vector3.Zero, LampLight, dt);
        if (cam != null) { float h = MathF.Max(1, cam.GlobalPosition.Y), want = MathF.Min(Level.ShadowReach, 70 + 14 * h), step = MathF.Pow(1.4f, MathF.Round(MathF.Log(want / 70) / MathF.Log(1.4f))) * 70; sun.DirectionalShadowMaxDistance = MathF.Min(step, Level.ShadowReach); }   // sharp shadows for a hatchling, far ones for a giant; in steps, or they would swim
    }
}
