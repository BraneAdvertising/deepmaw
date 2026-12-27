using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The sea alone, looked at from the beach. SCENE=res://demo/sea.tscn bash tools/port/shot.sh out.png --hour=16 --t=20 --eye=1.7 --back=14 --turn=0.4 --pitch=-0.06; --isle=100 --tilt=0.3: from the beach of another island (0 to 94) or islet instead; --back below 0: from the water; hour above 20: moonlight</summary>
public partial class SeaDemo : Node3D
{
    SeaView view; LipSpray spray; Camera3D cam; float t; int frames; string shot;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        shot = Main.Arg("shot"); t = Main.ArgF("t", 20); float hour = Main.ArgF("hour", 16); isle = new Island(7, 560); Light(hour); if (Main.Arg("isle") != null) { Elsewhere((int)Main.ArgF("isle", 0)); return; }
        AddChild(new IslandView(isle)); sea = new Core.Sea(isle) { Gale = Main.ArgF("gale", 0) }; AddChild(view = new SeaView(isle, sea)); AddChild(spray = new LipSpray(isle, sea));
        float th = Main.ArgF("place", 1), d = isle.CoastAt(th) - Main.ArgF("back", 14), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, look = th + Main.ArgF("turn", 0.35f), p = Main.ArgF("pitch", -0.06f);
        if (Main.ArgF("swim", 0) is var r && r > 0) { Swimmer(isle, sea, r, th); return; }
        AddChild(cam = new Camera3D { Fov = 60, Far = 20000, Near = 0.1f }); var eye = new Vector3(x, MathF.Max(isle.HeightAt(x, z), 0) + Main.ArgF("eye", 1.7f), z); cam.LookAtFromPosition(eye, eye + new Vector3(MathF.Cos(look), MathF.Tan(p), MathF.Sin(look))); cam.MakeCurrent();
        if (Main.ArgF("splash", 0) is var q && q > 0) { var sw = new World(7); AddChild(splash = new Splashes(sw) { Sea = view }); float far = 14 + 9 * q; float bx = x + MathF.Cos(look) * far, bz = z + MathF.Sin(look) * far; var still = new Monster(Species.Deepmaw, bx, bz, q); view.Body(still, null, 0); splash.Burst(bx, bz, q); int n = (int)(Main.ArgF("age", 0.3f) * 30); for (int i = 0; i < n; i++) { splash.Draw(1 / 30f); view.Body(still, null, 1 / 30f); } }
    }
    /// <summary>The coast of another island: the same surf has to come in there.</summary>
    void Elsewhere(int k)
    {
        var w = new World(7); w.Isles = new Isles(w, false); isle = w.Island; sea = w.Sea; sea.Gale = Main.ArgF("gale", 0); AddChild(new IslandView(isle)); AddChild(new IslesView(w)); AddChild(view = new SeaView(isle, sea)); AddChild(spray = new LipSpray(isle, sea));
        var (cx, cz, r, _) = w.Isles.Coasts.Of(k); float th = Main.ArgF("place", 1), d = r; for (int i = 0; i < 12; i++) if (w.Isles.Coasts.At(cx + MathF.Cos(th) * d, cz + MathF.Sin(th) * d, out float off, out _)) d -= off; coastAt = new Vector2(cx + MathF.Cos(th) * d, cz + MathF.Sin(th) * d);
        d -= Main.ArgF("back", 14); float x = cx + MathF.Cos(th) * d, z = cz + MathF.Sin(th) * d, look = th + Main.ArgF("turn", 0.35f); var eye = new Vector3(x, MathF.Max(isle.HeightAt(x, z), 0) + Main.ArgF("eye", 1.7f), z);
        AddChild(cam = new Camera3D { Fov = 60, Far = 60000, Near = 0.1f }); cam.LookAtFromPosition(eye, eye + new Vector3(MathF.Cos(look), MathF.Tan(Main.ArgF("pitch", -0.06f)), MathF.Sin(look))); cam.MakeCurrent(); GD.Print($"isle {k} of {w.Isles.Coasts.Count}, radius {r:F0} m, at {cx:F0}, {cz:F0}");
    }
    Vector2 coastAt;
    /// <summary>--swim=R --who=Gormaul [--strip=8 --every=0.25 --side=1.2 --pace=0.6]: one of the four swims out to sea and is drawn as in the game, step by step; the camera goes along (side: how far beside him it looks from, 0 from behind).</summary>
    KaijuView swimmer; Vector3 eyeOff;
    void Swimmer(Island isle, Core.Sea sea, float r, float th)
    {
        float d = isle.CoastAt(th) + 60 + 8 * r, go = MathF.PI / 2 - th - 0.5f; var m = new Monster(Enum.TryParse<Species>(Main.Arg("who") ?? "Deepmaw", true, out var sp) ? sp : Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r, go) { SpeedNow = Growth.Speed(r) * Main.ArgF("pace", 0.6f), Depth = 9 * r }; m.Y = -1.25f * r; m.R *= Main.ArgF("grown", 1); m.PrevR = m.R; /* --grown=1.02: the same place, time and eye, only he is larger: the sea must lie still */
        AddChild(swimmer = new KaijuView(m, isle)); body = m; m.PrevX = m.X; m.PrevY = m.Y; m.PrevZ = m.Z; swimmer.Draw(1, 0); if (swimmer.Mover != null) swimmer.Mover.Sea = (x, z) => sea.Height(x, z, t);
        AddChild(cam = new Camera3D { Fov = 55, Far = 20000, Near = 0.05f * r }); float a = go + Main.ArgF("side", 0.55f), arm = Main.ArgF("arm", 7.5f) * r; eyeOff = new Vector3(-MathF.Sin(a) * arm, Main.ArgF("high", 2.2f) * r, -MathF.Cos(a) * arm); Watch(); cam.MakeCurrent();
    }
    void Watch() { float r = body.R / Main.ArgF("grown", 1); /* the eye stays where it was */ var at = new Vector3(body.X, 0.3f * r, body.Z); cam.LookAtFromPosition(at + eyeOff, at - new Vector3(MathF.Sin(body.Yaw), 0, MathF.Cos(body.Yaw)) * 0.6f * r); }
    void Swims(float dt)
    {
        const float h = 1 / 60f; for (int n = (int)MathF.Round(dt / h); n > 0; n--) { t += h; body.PrevX = body.X; body.PrevZ = body.Z; body.PrevYaw = body.Yaw; float bend = Main.ArgF("bend", 0); body.TurnNow = 2 * bend; body.Yaw += bend * h; body.X += MathF.Sin(body.Yaw) * body.SpeedNow * h; body.Z += MathF.Cos(body.Yaw) * body.SpeedNow * h; body.Vx = MathF.Sin(body.Yaw) * body.SpeedNow; body.Vz = MathF.Cos(body.Yaw) * body.SpeedNow; swimmer.Draw(1, h); if (n % 2 == 1) { view.Body(body, null, 2 * h); spray.Run(cam.GlobalPosition, t); } } Watch();
    }
    /// <summary>A light of the demo's own, so that the sea can be judged before the look lane is merged: day, low sun, moon.</summary>
    void Light(float hour)
    {
        float place = Main.ArgF("place", 1); bool night = hour > 20; float gale = Main.ArgF("gale", 0); float up = night ? 0.45f : MathF.Max(0.035f, MathF.Sin((hour - 6) / 12.6f * MathF.PI)), low = 1 - Num.Smooth(0.05f, 0.45f, up), a = place + (night ? 0.45f : 0.75f - 0.35f * low);
        Color C(float r, float g, float b) => new(r, g, b); var top = night ? C(0.07f, 0.11f, 0.21f) : C(0.10f, 0.24f, 0.52f).Lerp(C(0.09f, 0.13f, 0.27f), low); var rim = night ? C(0.21f, 0.28f, 0.39f) : C(0.56f, 0.68f, 0.80f).Lerp(C(0.86f, 0.42f, 0.18f), low);
        if (!night) { top = top.Lerp(C(0.30f, 0.34f, 0.38f), gale); rim = rim.Lerp(C(0.42f, 0.46f, 0.49f), gale); }
        var sun = new DirectionalLight3D { LightColor = night ? C(0.62f, 0.75f, 1) : C(1, 0.95f, 0.87f).Lerp(C(1, 0.5f, 0.22f), low), LightEnergy = night ? 0.42f : (2.2f - 0.9f * low) * (1 - 0.8f * gale), LightAngularDistance = 0.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 300 }; AddChild(sun); sun.LookAtFromPosition(Vector3.Zero, new Vector3(-MathF.Cos(a), -up, -MathF.Sin(a)));
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = night ? 1.5f : 1.25f, GlowEnabled = true, GlowIntensity = 0.4f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.00018f, FogLightColor = rim, FogSkyAffect = 0, FogAerialPerspective = 0.8f,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = top, SkyHorizonColor = rim, SkyCurve = 0.13f, GroundBottomColor = rim * 0.4f, GroundHorizonColor = rim, SunAngleMax = night ? 3 : 12, SunCurve = 0.05f } } } });
    }
    Monster body; Splashes splash; Core.Sea sea; Island isle; int strip, made;
    /// <summary>--strip=8 --every=0.3: that many pictures with the same camera (file_0.png ...). --splash=2: a body of that radius has just fallen into the water 30 m out. --bend=0.3: the swimmer turns, in radians a second. --gale=1: storm. --probe: heights of card and rules compared, no picture.</summary>
    public override void _Process(double delta)
    {
        if (frames == 0 && Main.Arg("probe") != null) { frames = -100000; Probe(); return; } if (frames < 0) return;
        if (swimmer != null && frames == 0 && shot != null) Swims(6);
        if (shot == null) t += (float)delta; view.Follow(cam.GlobalPosition, t); spray.Run(cam.GlobalPosition, t); if (shot != null && ++frames == 6) Take();
    }
    async void Take()
    {
        int n = (int)Main.ArgF("strip", 1); for (int i = 0; i < n; i++) { if (i > 0) { if (swimmer != null) Swims(Main.ArgF("every", 0.3f)); else t += Main.ArgF("every", 0.3f); splash?.Draw(Main.ArgF("every", 0.3f)); view.Follow(cam.GlobalPosition, t); spray.Run(cam.GlobalPosition, t); for (int k = 0; k < 2; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(n > 1 ? shot.Replace(".png", $"_{i}.png") : shot); }
        GD.Print($"SHOT {shot} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} card {RenderingServer.GetVideoAdapterName()}"); QuitGuard.Now(GetTree());
    }
    async void Probe()
    {
        const int N = 128; float th = Main.ArgF("place", 1), c = isle.CoastAt(th); var area = new Vector4(MathF.Cos(th) * (c + 60) - 80, MathF.Sin(th) * (c + 60) - 80, 160, 160); if (coastAt != default) area = new Vector4(coastAt.X - 80, coastAt.Y - 80, 160, 160); bool good = true;
        foreach (float at in new[] { 3f, 47.3f, 611f }) { view.Follow(Vector3.Zero, at); var vp = new SubViewport { Size = new Vector2I(N, N), UseHdr2D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, TransparentBg = true }; AddChild(vp); vp.AddChild(new ColorRect { Size = new Vector2(N, N), Material = view.Probe(area) }); for (int k = 0; k < 4; k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var im = vp.GetTexture().GetImage(); float worst = 0, sum = 0, shift = 0, wx = 0, wz = 0; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { var p = im.GetPixel(i, j); float x = area.X + (i + 0.5f) / N * area.Z, z = area.Y + (j + 0.5f) / N * area.W, e = MathF.Abs(p.R - 8 - sea.Height(x, z, at)); sum += e; shift = MathF.Max(shift, p.G); if (e > worst) { worst = e; wx = x; wz = z; } }
            good &= sum / N / N < 0.02f; GD.Print($"SHOT probe t {at}: mean {sum / N / N:F4} m, worst {worst:F3} m at {-isle.Inland(wx, wz):F1} m off, waves shift points by up to {shift:F2} m"); vp.QueueFree(); }
        GD.Print(good ? "SHOT PASS card and rules agree" : "SHOT FAIL card and rules differ"); QuitGuard.Now(GetTree(), good ? 0 : 1);
    }
}
