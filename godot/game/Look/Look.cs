using System;
using Godot;

namespace Deepmaw;

/// <summary>What the weather is, 0..1 each.</summary>
public struct LookWeather
{
    public float Rain, Dark, Fog, Wind, Storm, Snow; /* how far it lies */ public float White;
    public static LookWeather Of(in Core.Air a) => new() { Rain = a.Rain, Dark = a.Dark, Fog = a.Fog, Wind = a.Wind, Storm = a.Storm, Snow = a.Snow, White = a.White };
    /// <summary>The kinds of the web version (ST in js/weather.js).</summary>
    public static LookWeather Of(string name) => name switch { "rain" => new() { Rain = .6f, Dark = .75f, Fog = .15f, Wind = .35f }, "storm" => new() { Rain = 1, Dark = 1, Fog = .15f, Wind = .85f, Storm = 1 }, "mist" => new() { Dark = .28f, Fog = 1, Wind = .1f }, "snow" => new() { Snow = .8f, Dark = .5f, Fog = .16f, Wind = .3f, White = 1 }, _ => new() { Wind = .12f } };
}

/// <summary>Sun, moon, sky, clouds, haze, rain and the finishing of the picture. Everything follows Hour and Now, which may change at any time.</summary>
public partial class Look : Node3D
{
    public float Hour = 16; public LookWeather Now = LookWeather.Of("clear"); public LookLevel Level { get; private set; } = Quality.Now;
    /// <summary>Direction to the light that throws the shadows (sun or moon), its strength 0..1 by day; for the sea and the depth.</summary>
    public Vector3 SunDir { get; private set; } = Vector3.Up; public Tone Tone { get; private set; }
    public float Wet { get; private set; }
    /// <summary>0 by day, 1 at night or under heavy clouds: street lamps and windows.</summary>
    public float LampLight => MathF.Max(Mathf.SmoothStep(0.10f, -0.04f, 0.92f * MathF.Sin((Hour - 6) / 12 * MathF.PI) - 0.12f * Now.Dark), .9f * Mathf.SmoothStep(.50f, .98f, Now.Dark) /* a storm at noon is dark enough for them */ + .6f * Mathf.SmoothStep(.5f, .9f, Now.Fog) * (1 - Now.Dark) /* in fog lamps and shops are lit */);
    /// <summary>Lamps are set for the wide open eye of the night; by day they have to be stronger to be seen at all.</summary>
    float Lamp(float most) => LampLight * Mathf.Clamp(3.6f / MathF.Max(.5f, Tone.Exposure), 1, most);
    public Texture2D Picture => dome.A;
    DirectionalLight3D sun; Godot.Environment env; ShaderMaterial sky; SkyDome dome, next; Rain rain; Bolt bolt; Deck deck; Mist mist; FarSea beyond; Lamps lamps; DirectionalLight3D fill, edge; float boltAt = -9, boltNext = 4, boltX = 1, boltZ; readonly RandomNumberGenerator luck = new() { Seed = 3 }; float seconds, stale; bool first = true;
    public Look() { }
    public Look(float hour, string weather = "clear", string level = null) { Hour = hour; Now = LookWeather.Of(weather); Wet = Now.Rain > 0 ? 1 : 0; if (level != null) Level = Quality.Find(level); }
    public override void _Ready()
    {
        AddChild(sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, LightAngularDistance = Main.ArgF("sunwide", 0) /* a wide sun shows as dots in the shade at the cheap shadow filter */, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.85f, ShadowBias = Main.ArgF("sbias", 0.04f), ShadowNormalBias = Main.ArgF("nbias", 1.2f) });
        AddChild(fill = new DirectionalLight3D { ShadowEnabled = false, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, LightSpecular = 0, LightVolumetricFogEnergy = 0 /* otherwise wet streets mirror a lamp that is not there, and the haze glows */, LightColor = new Color(.62f, .76f, 1) });   // at night: a weak cool light from beyond what one looks at, so that bodies keep an edge against the dark; also the flash of lightning
        AddChild(edge = new DirectionalLight3D { ShadowEnabled = false, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, LightCullMask = EdgeLayer, LightSpecular = .8f, LightVolumetricFogEnergy = 0, LightColor = cold });   // for the monsters alone: from behind them towards the lens, so that it draws their outline and leaves the body in the light of the street
        sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/sky.gdshader") }; sky.SetShaderParameter(Names.Of("moon_tex"), GD.Load<Texture2D>("res://assets/sky/moon_near.png")); sky.SetShaderParameter(Names.Of("milky_tex"), GD.Load<Texture2D>("res://assets/sky/milkyway.jpg")); sky.SetShaderParameter(Names.Of("shape_tex"), GD.Load<Texture3D>("res://assets/sky/cloud_shape_128.png")); sky.SetShaderParameter(Names.Of("wind"), SkyDome.Wind);
        env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size256, ProcessMode = Sky.ProcessModeEnum.Incremental }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapAgxContrast = 1.42f, TonemapAgxWhite = 14, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, GlowEnabled = true, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, GlowHdrThreshold = 1.1f, GlowHdrLuminanceCap = 6 /* one mirrored lamp must not flood its surroundings */, GlowHdrScale = 1.5f, AdjustmentEnabled = true };
        AddChild(new WorldEnvironment { Environment = env }); AddChild(rain = new Rain()); AddChild(bolt = new Bolt()); AddChild(deck = new Deck()); AddChild(mist = new Mist()); AddChild(beyond = new FarSea());
        Quality.Changed += Follow; Level = Quality.Now; Use(Level); Apply();
    }
    /// <summary>The next picture is the title, on a flat Earth and by its own light.</summary>
    public override void _ExitTree() { Streaks.Clear(); Quality.Changed -= Follow; Ball.Again(); Ball.Follow(Vector3.Zero, Vector3.Zero); RenderingServer.GlobalShaderParameterSet(Names.Of("look_body_sky"), Vector4.Zero); }
    /// <summary>Quality.cs is in charge of the window, the shadows and which effects are on; this follows its level with the sky, the rain and the lamps.</summary>
    void Follow() { var l = Quality.Now; if (l != Level) Use(l); }
    float far = 1, haze, air, stand = 20, thin = 1;
    /// <summary>The fine haze of the street reaches 180 m; whoever stands further off than a street is wide would see everything through the whole of it.</summary>
    void Air() => env.VolumetricFogDensity = air * thin / MathF.Max(1, MathF.Pow(stand / 30, 1.3f));
    /// <summary>The ground as this weather would have left it, at once.</summary>
    public void Dry(LookWeather w) => Wet = w.Rain > 0 ? 1 : 0;
    /// <summary>Daylight 0..1, for the sea.</summary>
    public float Day => MathF.Max(0.04f, MathF.Sin((Hour - 6) / 12 * MathF.PI) * (1 - .85f * Now.Dark * Now.Dark) /* closed clouds: no net of light on the bed */);
    /// <summary>The hero in this picture, for what surrounds its feet.</summary>
    /// <summary>0 with a clear sun .. 1 without any.</summary>
    public float Sunless => 1 - clearDay;
    public void Feet(Core.Monster hero, float blend) { size = hero.R; if (seconds - looked > .12f) { looked = seconds; hides = clearDay > 0 ? SkyShare.Shaded(new Vector3(hero.X, hero.Y + 1.2f * hero.R, hero.Z), .8f * hero.R, SunDir) : 0; closed = Mathf.SmoothStep(.01f, .06f, 1 - SkyShare.At(new Vector3(hero.X, hero.Y + 1.2f * hero.R, hero.Z), 80)); } if (lamps != null && LampLight > 0 && seconds - counted > .3f) { counted = seconds; lit = lamps.Near(hero.X, hero.Z, 45 + 4 * hero.R); } mist.Follow(hero, Tone, MathF.Min(1, .7f * Now.Rain + Now.Fog), blend, Warming); }
    float size = 1, closed, /* houses round the hero, 0..1 */ hides, shaded, looked = -9;   /* the hero stands in the shade of houses, 0..1 */
    float lit = 1, near = 1, counted = -9;   /* street lamps round the hero: on a dark beach a body lit as in the street looked pasted on */
    /// <summary>While everything is drawn once behind the dark sheet: also what is seen only later.</summary>
    public bool Warming;
    public float ShadowReach => sun.DirectionalShadowMaxDistance;
    /// <summary>Shadows and air fit the size of the hero. arm: how far the camera stands off; k: FarLook.K. The reach changes in steps, or the shadows would swim.</summary>
    public void Fit(float arm, float k)
    {
        float most = Quality.Now.ShadowFar * k, want = Mathf.Clamp(arm * Quality.Now.ShadowArm, Quality.Now.ShadowArm * 2.7f, most); sun.DirectionalShadowMaxDistance = MathF.Min(most, 60 * MathF.Pow(1.4f, MathF.Ceiling(MathF.Log(want / 60) / MathF.Log(1.4f) - 0.01f)));
        if (MathF.Abs(Ball.Air - thin) > .004f || Ball.Air != thin && Ball.Air is 0 or 1) { thin = Ball.Air; far = -1; Air(); }
        if (MathF.Abs(arm - stand) > .03f * stand) { stand = arm; Air(); env.FogDensity = Hazy(); } if (far < 0 || MathF.Abs(k - far) > 0.002f * far) { far = k; env.FogDensity = Hazy(); env.SsaoRadius = MathF.Min(16, 1.6f * far); }
    }
    /// <summary>From over the roofs the air shows: what stands farther off is paler and bluer, or a town from above is one even brown. Not in the street, and no longer once the whole island is in view.</summary>
    float Hazy() => haze * thin / MathF.Pow(far, 0.85f) * (1 - high) * (1 + .7f * Mathf.SmoothStep(.12f, .42f, Tone.Up) /* a low sun is hazy enough by itself */ * Mathf.SmoothStep(35, 110, stand) * (1 - Mathf.SmoothStep(140, 320, stand))) * (1 - .5f * Mathf.SmoothStep(140, 700, stand) * (1 - MathF.Min(1, Now.Fog + Now.Rain + Now.Snow))) /* from as high as a mountain a clear day is clear: islands and sea keep their colours */;
    /// <summary>Switches the quality. Only values change, no shader is compiled.</summary>
    public void Use(LookLevel l)
    {
        Level = l; if (env == null) return;
        env.Sky.RadianceSize = l.Dome < 1000 ? Sky.RadianceSizeEnum.Size128 : Sky.RadianceSizeEnum.Size256;   // 26 MB less on Low and Medium (demo/look.tscn -- --mem)
        next?.QueueFree(); next = null; SkyDome Make(bool quiet) { Aim(); var d = new SkyDome(l.Dome, 16) { Quiet = quiet, Sun = SunDir, Cover = Cover(), Heavy = Now.Dark * Now.Dark }; if (quiet) d.Km = dome.Km; AddChild(d); return d; }
        if (dome == null) { dome = Make(false); dome.Changed = Pictures; Pictures(); } else if (dome.Size != l.Dome) next = Make(true);   // the old clouds stay until the new picture is whole
        env.SsaoRadius = MathF.Min(16, 1.6f * far); env.SsaoIntensity = 2.4f; env.SsaoPower = 1.4f; env.SsaoDetail = 1; env.SsaoLightAffect = .15f; /* what stands on the ground is darker where it touches it, a little in the sun too */ env.SsrMaxSteps = Math.Max(8, l.MirrorSteps); env.SsrFadeIn = 0.1f; env.SsrFadeOut = 1.5f; env.SsrDepthTolerance = 0.6f; rain.Count(l.Drops); deck.Steps = Main.Arg("steps") is string sx ? int.Parse(sx) : l.Id switch { "low" => 14, "medium" => 18, "high" => 24, _ => 36 };
        if (lamps != null) lamps.Lights = l.Lights;
    }
    /// <summary>Street lamps: (foot of the pole, where the head points).</summary>
    public void Dine() => lamps?.Dine();
    public void Light(System.Collections.Generic.List<(Vector3, float)> places, System.Func<int, bool> stands = null, System.Func<int, float> lies = null, System.Func<int, bool> post = null) { lamps?.QueueFree(); AddChild(lamps = new Lamps(places) { Post = post, Stands = stands, Lies = lies, Lights = Level.Lights }); }
    /// <summary>Pipelines the renderer has compiled so far.</summary>
    public static long Compiled() { long n = 0; foreach (var i in new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }) n += (long)RenderingServer.GetRenderingInfo(i); return n; }
    /// <summary>Waits until nothing is being compiled any more: a game told to quit in the middle of it never ends (Godot 4.8).</summary>
    public static async System.Threading.Tasks.Task Settled(Node n) { long last = -1; for (int calm = 0, i = 0; calm < 8 && i < 240; i++) { await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); long c = Compiled(); calm = c == last ? calm + 1 : 0; last = c; } GD.Print($"compiled {last}"); }
    /// <summary>The end of every loading (Stage.Warm): what the warm-up has ordered is built by other threads, and the last of it (23 "mesh" programs) came up to four seconds into the match when the machine was busy. Waits until none has come for a while; a software card takes seconds for one. Those made from finished ones ("specialization") count too: they stand before the others in the same line.</summary>
    public static async System.Threading.Tasks.Task Built(Node n)
    {
        if (DisplayServer.GetName() == "headless") { Readying.End(); return; } ulong calm = RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.Cpu ? 2500u : 250u, from = Time.GetTicksMsec(), since = from; long first = Compiled(), last = first;
        while (Time.GetTicksMsec() is var now && now - since < calm && now - from < 60000) { await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); long c = Compiled(); Readying.Built(); if (c != last) { last = c; since = Time.GetTicksMsec(); } } Readying.End();
        if (last > first) GD.Print($"BUILT {last - first} more programs at the end of loading, {Time.GetTicksMsec() - from} ms");
    }
    float Cover() => Mathf.Lerp(0.44f, 1, Mathf.SmoothStep(0, 0.55f, Now.Dark));
    /// <summary>For pictures: the clouds of this weather at once.</summary>
    public void Whole() { dome.Cover = Cover(); dome.Heavy = Now.Dark * Now.Dark; dome.Sun = SunDir; dome.Fill(); }
    void Pictures() { sky.SetShaderParameter(Names.Of("dome_a"), dome.A); sky.SetShaderParameter(Names.Of("dome_b"), dome.B); }
    Vector3 star = Vector3.Up; float toStar, high;
    /// <summary>For whoever outgrows the Earth (game/Scale): where the sun stands that can be swallowed, and how far the light has turned to it, 0..1. Above the air there is no haze, and what light the sky gave comes from the ball and the stars.</summary>
    public void High(Vector3 sunAt, float turned) { float s = Ball.Space; if (MathF.Abs(s - high) < .004f && MathF.Abs(turned - toStar) < .004f && (turned <= 0 || star.Dot(sunAt) > .9986f) /* three degrees: each new light costs a little */ && (s > 0 && s < 1) == (high > 0 && high < 1)) return; high = s; star = sunAt; toStar = turned; shown = float.NaN; }
    /// <summary>How high the sun climbs at noon, as a sine before the way is made a unit: a sun of the north, so that streets have long shadows and houses a side in the light and one in the shade at every hour.</summary>
    float shot = 1, eyes, seen, clearDay; static readonly float Eyes = Main.ArgF("eyes", 1.1f);
    static readonly float SunZ = Main.ArgF("sunz", -.02f), SunHigh = Main.ArgF("sunhigh", .66f), Bounce = Main.ArgF("bounce", .13f), ShadeK = Main.ArgF("shade", .85f), SunK = Main.ArgF("sunk", 1.65f), ExpK = Main.ArgF("expk", .97f), NoonShade = Main.ArgF("noonshade", 1.35f), NoonFlat = Main.ArgF("noonflat", 0), NoonGrey = Main.ArgF("noongrey", .06f), TownK = Main.ArgF("town", .06f), WetBody = Main.ArgF("wetbody", .20f);
    void Aim()
    {
        float a = (Hour - 6) / 12 * MathF.PI, up = MathF.Sin(a) * (MathF.Sin(a) > 0 ? Mathf.Lerp(SunHigh, .92f, high) /* above the air there are no streets to light: the lower sun only lay as a white glare on the sea */ : 0.92f), n = Mathf.SmoothStep(-0.03f, -0.10f, up); Tone = Tone.At(up).Under(Now.Dark);
        var s = new Vector3(MathF.Cos(a), up, up <= 0 ? .45f : Mathf.Lerp(SunZ + (.54f - SunZ) * Mathf.SmoothStep(.75f, 1, MathF.Sin(a)), .45f, high)).Normalized(); /* across the avenues in the morning and evening: with the sun behind one's back every wall was equally bright */ if (toStar > 0) s = s.Lerp(star, toStar).Normalized(); var m = new Vector3(0.62f, 0.42f, -0.55f).Normalized(); SunDir = n > 0.5f ? m : s; if (skyToo) { sky?.SetShaderParameter(Names.Of("moon_dir"), m); sky?.SetShaderParameter(Names.Of("sun_dir"), s); }
    }
    /* Every new value of the sky makes the card take its light again, over several pictures. While a day passes the lamp moves in fine steps, the sky in coarser ones. */
    bool skyToo = true; float skyAt = float.NaN;
    void Apply()
    {
        skyToo = !last.Equals(skyLast) || !(MathF.Abs(Hour - skyAt) < .012f); if (skyToo) { skyAt = Hour; skyLast = last; } Aim(); var t = Tone; float d = Now.Dark;
        sun.LookAtFromPosition(Vector3.Zero, -SunDir); sun.LightColor = C(t.Sun); float clear = (1 - t.Night) * (1 - d) * Mathf.SmoothStep(.05f, .25f, t.Up) * (1 - high); sun.LightEnergy = t.Power * Mathf.SmoothStep(-0.01f, 0.05f, SunDir.Y) * Mathf.Lerp(1, SunK, clear); { var b = t.Sun * t.Power * Bounce * (1 - t.Night) * (1 - d) + new Vector3(1, .86f, .72f) * (TownK * LampLight * t.Night) /* at night what lamps and shop windows throw onto the street comes back from it: without it whole walls were black */; var h = new Vector2(SunDir.X, SunDir.Z).Normalized(); RenderingServer.GlobalShaderParameterSet(Names.Of("look_bounce"), new Vector4(b.X, b.Y, b.Z, MathF.Atan2(h.Y, h.X))); } sun.Visible = sun.LightEnergy > 0.004f; sun.LightVolumetricFogEnergy = 1.2f; sun.ShadowOpacity = 1 - 0.75f * d * d; sun.LightSpecular = 0.7f * (1 - 0.95f * d) * (1 - t.Night * Mathf.SmoothStep(0.1f, 0.5f, d)); /* no moon in the puddles under rain clouds: it was a white spot that stayed at one place of the screen */
        void S(string n, Variant v) { if (skyToo) sky.SetShaderParameter(Names.Of(n), v); }
        S("top", t.Top); S("horizon", t.Hor); S("away", t.Away); S("mid", t.Mid); S("ground", t.Ground); S("sun_col", t.Sun * MathF.Min(1, t.Power / 1.7f) * (1 - t.Night) * (1 - .97f * d)); S("disc", (1 - d) * (1 - toStar)); S("night", t.Night * (1 - 0.9f * Mathf.SmoothStep(0.2f, 0.7f, d))); S("lit", t.Lit); S("shade", t.Shade); S("closed", Mathf.SmoothStep(.5f, .85f, d)); S("city", new Vector3(.017f, .0145f, .0135f) * t.Night * d);
        float noon = clear * Mathf.SmoothStep(.36f, .58f, t.Up); env.AmbientLightSkyContribution = 1 - (.10f + .12f * Mathf.SmoothStep(.05f, .40f, t.Up)) * (1 - .5f * noon) /* the shade at noon is lit by the blue sky */ /* a low sun leaves the shade to the blue sky */ * (1 - t.Night) * (1 - d); env.AmbientLightColor = C((t.Sun * MathF.Min(1, t.Power / 2.6f) * new Vector3(.95f, .92f, .86f) + t.Away * .35f) * .62f); env.AmbientLightEnergy = t.Ambient * (1 + .25f * (1 - t.Night) * (1 - d)) * Mathf.Lerp(1, ShadeK, clear) * (1 + NoonShade * noon) /* at noon the whole sky lights the shade: pavement under a tree was 18 times darker than beside it, on a photograph it is 5 to 8 times */;   /* shade is not lit by the blue sky alone: sunlit walls and streets give warm light back */ { float low = Mathf.SmoothStep(.45f, .15f, t.Up) * (1 - t.Night) * (1 - d); if (low > 0) { env.AmbientLightSkyContribution -= .28f * low; var c = env.AmbientLightColor.SrgbToLinear(); float l = .3f * c.R + .6f * c.G + .1f * c.B; env.AmbientLightColor = env.AmbientLightColor.Lerp(new Color(.62f * l, .92f * l, 1.75f * l).LinearToSrgb(), .60f * low); } }   /* a low sun is red, but the shade is lit by the sky over it and stays bluer than the sun: it was red there too */ shot = t.Exposure * Mathf.Lerp(1, ExpK * (1 + .24f * Mathf.SmoothStep(.52f, .30f, t.Up)), clear); clearDay = clear; env.TonemapExposure = shot * eyes; env.GlowIntensity = 0.30f + 0.10f * t.Night; env.GlowBloom = 0.01f; env.AdjustmentContrast = 1.05f + .09f * (1 - t.Night) * (1 - d) - NoonFlat * noon /* a clear day looked washed; at night and in rain more only swallows what is in the dark */; env.AdjustmentSaturation = 1.22f - NoonGrey * noon /* paint-box colours made the town a toy */ - 0.12f * d - (.22f - .19f * d) * t.Night; /* by moonlight colours fade */
        var f = (t.Hor * 0.45f + t.Away * 0.55f); env.FogLightColor = C(f * new Vector3(1 - .22f * Now.Fog, 1 - .17f * Now.Fog, 1 - .10f * Now.Fog)); env.FogLightEnergy = 1; env.FogSunScatter = (0.12f + .5f * Now.Fog) * (1 - d) * (1 - t.Night) /* the sun behind the fog is a bright place in it */; haze = 0.00028f * t.Fog + 0.0021f * Now.Rain + 0.0011f * Now.Snow + 0.0075f * Now.Fog * Now.Fog; env.FogDensity = Hazy(); if (high > 0) { env.AmbientLightSkyContribution *= 1 - high; env.AmbientLightColor = env.AmbientLightColor.Lerp(new Color(.30f, .34f, .46f), high); env.AmbientLightEnergy = Mathf.Lerp(env.AmbientLightEnergy, .55f, high); } env.FogAerialPerspective = 0.55f * (1 - Now.Fog); env.FogSkyAffect = 0.88f * Now.Fog; env.FogHeight = 30; env.FogHeightDensity = 0.0008f * Now.Fog;
        air = 0.0016f * Now.Rain + 0.005f * Now.Fog + 0.0010f * LampLight; Air();   /* only High and Ultra have it: it may add beams of lamps in wet air, never another colour of the distance */ env.VolumetricFogAlbedo = new Color(.9f, .93f, 1); env.VolumetricFogLength = 180; env.VolumetricFogAmbientInject = 0.05f; env.VolumetricFogSkyAffect = 0;
        dome.Sun = SunDir; dome.Cover = Cover(); dome.Heavy = d * d;
    }
    /// <summary>Raised with the seconds until the thunder is heard and how near it is, 0..1.</summary>
    public Action<float, float> Thunder; public bool Soft; // reduced motion: one slow swell instead of flickers
    void Flash(float dt)
    {
        var cam = GetViewport().GetCamera3D(); float k = 0;
        if (Now.Storm > .5f) { if ((boltNext -= dt) < 0) { boltNext = luck.RandfRange(4, 11); boltAt = seconds; float a = luck.RandfRange(-.8f, .8f), far = luck.RandfRange(.3f, 3.3f); if (!float.IsNaN(wantSide)) { a = wantSide; far = wantKm; wantSide = float.NaN; } var f = cam != null ? -cam.GlobalBasis.Z : Vector3.Forward; float y = MathF.Atan2(f.X, f.Z) + a; boltX = MathF.Sin(y); boltZ = MathF.Cos(y); Thunder?.Invoke(far / .34f, 1 - far / 3.3f); if (cam != null) bolt.Strike(cam.GlobalPosition, new Vector2(boltX, boltZ), far * 1000 * MathF.Max(1, cam.GlobalPosition.Y / 250), 1250 * MathF.Max(1, cam.GlobalPosition.Y / 400), far < 2.4f ? 1 : 0, luck.RandfRange(0, 90)); } }
        float s = seconds - boltAt; if (s >= 0 && s < 1.2f) k = Soft || !Ui.UiSettings.Flashing || Ui.UiSettings.LessMotion ? .35f * Mathf.SmoothStep(0, .35f, s) * (1 - Mathf.SmoothStep(.45f, 1.2f, s)) : s < .15f ? Mathf.SmoothStep(0, .03f, s) * (1 - .85f * Mathf.SmoothStep(.05f, .15f, s)) : .15f + .7f * Mathf.SmoothStep(.17f, .21f, s) - .85f * Mathf.SmoothStep(.24f, .8f, s);   // two flickers, never more than three in a second
        k = MathF.Max(0, k); RenderingServer.GlobalShaderParameterSet(Names.Of("look_flash"), new Vector4(boltX, boltZ, k, 0)); var v = cam != null ? cam.GlobalBasis.Z : Vector3.Back;
        if (k > .01f) { fill.Visible = true; fill.LightEnergy = 1.6f * k * (Tone.Night > .5f ? .35f : 1); fill.LookAtFromPosition(Vector3.Zero, new Vector3(-boltX, -.7f, -boltZ)); }
        else { fill.LightEnergy = .42f * Tone.Night; fill.Visible = Tone.Night > .05f; fill.LookAtFromPosition(Vector3.Zero, new Vector3(v.X, -.55f, v.Z).Normalized()); }
    }
    /// <summary>For pictures: lightning now.</summary>
    public void Strike(float side = float.NaN, float km = 1) { boltNext = 0; wantSide = side; wantKm = km; }
    float wantSide = float.NaN, wantKm;
    /// <summary>For the test scene: the monsters as a flat mask. Old: the night as it was before, to compare.</summary>
    public bool Mask; public static bool Old = Main.Arg("oldlight") != null; Vector4 bs, bl, bd, was, bday; static readonly float DayBody = Main.ArgF("daybody", 1.3f), DaySheen = Main.ArgF("daysheen", .15f), NightRim = Main.ArgF("nightrim", .40f), NightTop = Main.ArgF("nighttop", 9f), NightLow = Main.ArgF("nightlow", .6f), DuskBody = Main.ArgF("duskbody", 1.1f), NightBig = Main.ArgF("nightbig", 2.8f), DeepBig = Main.ArgF("deepbig", .5f), DeepRed = Main.ArgF("deepred", .5f); /* set by game/Sea/GlowView.cs */ public static Vector4 Lure; public static float LurePower;
    /// <summary>What sky, bright clouds over the town and the wet street throw onto the monsters at night (shaders/look/body.gdshaderinc).</summary>
    void Bodies()
    {
        float d = Now.Dark, k = Old ? 0 : MathF.Max(Tone.Night, .60f * Mathf.SmoothStep(.6f, 1, d)), town = LampLight * k * near; FootShade.Need = Old || UnderWater.Deep >= 0 || high > 0 ? 0 : .8f * MathF.Max(MathF.Max(Tone.Night, .7f * Mathf.SmoothStep(.55f, 1, d)), hides /* in the shade of houses no sun draws his shadow either */); var a = new Vector3(.62f, .78f, 1) * (.72f + .28f * near) * (.19f * (1 - d) + WetBody * d) + new Vector3(1, .74f, .50f) * .035f * d * town / MathF.Max(k, .01f);
        var low = (new Vector3(.62f, .78f, 1) * .05f + new Vector3(1, .66f, .36f) * (.05f + .050f * Wet) * LampLight * near); var s = new Vector2(SunDir.X, SunDir.Z).Normalized();
        a *= k; low *= k; float rim = .22f, own = 0; if (high > 0) { a += new Vector3(.24f, .28f, .36f) * high * (1 + 1.8f * toStar); low += new Vector3(.12f, .20f, .34f) * high * (1 + .5f * toStar) /* the blue ball below, until it is left behind */; rim = Mathf.Lerp(rim, .45f, high); } if (!Old) { float dim = k * (1 - high), big = Mathf.SmoothStep(25, 90, size); a *= Vector3.One.Lerp(new Vector3(.55f, .86f, 1.12f) * NightBig, big * dim); /* bluer, or a giant is a grey rock */ own = NightTop * dim * (1 - big) * (1 - .65f * Wet) /* wet hides shine by themselves: with both the hero was mint */; low *= Mathf.Lerp(1, NightLow, dim * (1 - big)); /* a back stands before dark walls, legs before the lit street: light from above, little from below. From high up fields and roofs lie as bright as a body */ rim = Mathf.Lerp(rim, NightRim / Mathf.Lerp(1, NightBig * .5f, big), dim); } /* above the air: stars and the ball; a body was black there wherever the sun did not reach */
        var x = new Vector4(a.X, a.Y, a.Z, Mask ? 1 : 0); var y = new Vector4(low.X, low.Y, low.Z, rim); var z = new Vector4(s.X, s.Y, Old ? 0 : .8f * Wet, own);
        if (UnderWater.Deep is >= 0 and var down && !Old)   // under water: light from above, a rim, the lure. The layer over the picture (sea/under_dim) takes the light of day out of everything with the depth; what a body gives itself is lifted by just that share
        {
            float K(float least, float fade) => 1 / Mathf.Lerp(least, 1, MathF.Exp(-down * fade)); var up = new Vector3(K(.03f, .040f), K(.07f, .021f), K(.12f, .015f));
            float far = 1 + DeepBig * Mathf.SmoothStep(4, 20, size); /* a large one is seen through more water */ x = new Vector4(1.8f * up.X * far * (1 + DeepRed * (far - 1)) /* the water takes the red first: without more of it a body is of the water's own colour */, 2.1f * up.Y * far, 1.8f * up.Z * far, x.W); y = new Vector4(.05f * up.X, .16f * up.Y, .22f * up.Z, .34f); z.W = 1.6f * LurePower * up.Y;
        }
        /* by day: whoever stands in the shade of houses is lit by the open sky over the street and by what the sunlit walls opposite send back, as trees and people are; dark hides swallowed it. In the sun and in the open nothing: there a dark body stands out by itself */
        var day = Vector4.Zero; float late = DuskBody * (1 - Tone.Night) * (1 - Now.Dark) * (1 - high) * (1 - clearDay) * closed;   /* the sun has gone from the street, the sky not yet */ if (UnderWater.Deep < 0 && !Old && clearDay + late > 0) { float g = DayBody * clearDay * shaded; day = new Vector4(.80f * g, .95f * g, 1.05f * g, DaySheen); if (late > 0) day += new Vector4(.95f, .90f, 1.05f, 0) * late; day.W = DaySheen * clearDay * shaded; } if (day != bday) RenderingServer.GlobalShaderParameterSet(Names.Of("look_body_day"), bday = day);
        var lure = UnderWater.Deep >= 0 && !Old ? Lure : default; if (lure != was) RenderingServer.GlobalShaderParameterSet(Names.Of("look_lure"), was = lure);
        if (x != bs) RenderingServer.GlobalShaderParameterSet(Names.Of("look_body_sky"), bs = x); if (y != bl) RenderingServer.GlobalShaderParameterSet(Names.Of("look_body_street"), bl = y); if (z != bd) RenderingServer.GlobalShaderParameterSet(Names.Of("look_body_side"), bd = z);
    }
    static readonly Color cold = new(.80f, .87f, 1), warm = new(1, .70f, .42f);
    const uint EdgeLayer = 1u << 18;
    /// <summary>This monster gets an edge of light at night, so that it stands out against dark streets; nothing else is lit by it.</summary>
    public static void Edge(Node monster) { foreach (var n in monster.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)n).Layers |= EdgeLayer; }
    public static Color C(Vector3 v) => new Color(v.X, v.Y, v.Z).LinearToSrgb();
    void Lay() { if (Now.White != lies) { lies = Now.White; RenderingServer.GlobalShaderParameterSet(Names.Of("look_snow"), new Vector4(lies, 0, 0, 0)); } }
    /// <summary>The weather of this moment (core/World/Skyfall.cs).</summary>
    public void Take(in Core.Air a) { Now = LookWeather.Of(a); Lay(); }
    float lies = -1, shown = float.NaN; LookWeather last, skyLast;
    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.1); seconds += dt; Wet = Now.Rain > 0.05f ? MathF.Min(1, Wet + dt * Now.Rain / 22) : MathF.Max(0, Wet - dt / 130);
        High(star, toStar); /* above the air before there is a space to eat (chapter 11): nobody called it, and bodies were black away from the sun */ Lay(); var now = Now; now.White = 0; /* what lies is no new light of the sky */
        if (!last.Equals(now) || MathF.Abs(Hour - shown) > 0.002f || float.IsNaN(shown)) { shown = Hour; last = now; Apply(); }
        dome.Step(dt, seconds % 4096); if (next != null) { next.Step(dt, seconds % 4096); if (next.Whole) { dome.QueueFree(); dome = next; next = null; dome.Changed = Pictures; Pictures(); dome.Step(0, seconds % 4096); } }
        Flash(dt); { var e = GetViewport().GetCamera3D(); float low = Mathf.SmoothStep(.42f, .12f, Tone.Up) * (1 - Tone.Night) * (1 - Now.Dark), k = MathF.Max(MathF.Max(Mathf.SmoothStep(.25f, 1, LampLight), .8f * Mathf.SmoothStep(.6f, 1, Now.Dark)), MathF.Max(1.9f * low, .7f * high)); edge.LightColor = cold.Lerp(warm, low * (1 - high)); /* a low sun draws the outline of the monsters in its own colour, or they sink into the street */ edge.Visible = k > .01f && e != null; if (edge.Visible) { var b = e.GlobalBasis; edge.LightSpecular = .8f * (1 - .85f * Wet); edge.LightEnergy = (1 - .55f * Wet) * .6f * k; edge.LookAtFromPosition(Vector3.Zero, (b.Z * 1.0f - b.X * .55f + Vector3.Down * .45f).Normalized()); } }
        { /* the eye gets used to a dark street, in about a second */ var e = GetViewport().GetCamera3D(); float want = 1 + Eyes * clearDay * (e == null ? 0 : 1 - SkyShare.At(e.GlobalPosition)); eyes = first || eyes <= 0 ? want : Mathf.Lerp(eyes, want, 1 - MathF.Exp(-1.6f * dt)); if (MathF.Abs(eyes - seen) > .002f) { seen = eyes; env.TonemapExposure = shot * eyes; } }
        near = Mathf.MoveToward(near, lit, dt * .7f); shaded = Mathf.Lerp(shaded, hides, 1 - MathF.Exp(-3 * dt)); Bodies();
        RenderingServer.GlobalShaderParameterSet(Names.Of("look_wet"), new Vector4(Now.Rain, Wet, Lamp(1.8f), seconds % 512));
        stale += dt; if (stale > 6) { stale = 0; sky.SetShaderParameter(Names.Of("haze"), 0.17f + 0.0001f * (seconds % 2)); }   // the light the sky gives is taken again now and then
        var cam = GetViewport().GetCamera3D(); rain.Follow(cam, Now, Tone, dt, lamps, LampLight); bolt.Follow(cam, Now.Rain); float high1 = Ball.High((cam as ChaseCamera)?.Steady.Y ?? cam?.GlobalPosition.Y ?? 0); beyond.Follow(high1, SunDir, Warming); deck.Stand = stand; deck.Follow(cam, high1, Now, Tone, SunDir, dt, Warming); lamps?.Follow(cam?.GlobalPosition ?? Vector3.Zero, Lamp(3.2f), dt);
        Streaks.Air(MathF.Min(1, .8f * Now.Rain + .9f * Now.Fog));
        bool misty = env.VolumetricFogDensity > 0.0002f || Warming; if (misty != Quality.WantAir) { Quality.WantAir = misty; Quality.It?.Refresh(); }   /* a clear day needs none */
        bool wet = Wet > 0.05f; if (wet != Quality.WantSsr) { Quality.WantSsr = wet; Quality.It?.Refresh(); }
    }
}
