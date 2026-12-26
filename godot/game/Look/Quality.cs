// The four graphics levels: Low, Medium, High, Ultra. All data is in Levels; Quality puts it to work, holds 60 pictures a second with the resolution and picks a level at the first start.
// Rules of the engine measured by godot/speedtest: every switch used here acts from one picture to the next WITHOUT building programs again. RenderingServer.DirectionalSoftShadowFilterSetQuality
// is the exception (it throws the programs of all materials away, 5 s in software): the same at every level, never set here.
using System;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

/// <summary>One level. Min, Max: the resolution allowed (share of the window's height). ShadowArm: how far shadows reach in lengths of the camera's arm, up to ShadowFar metres. Near, Things, Trees: how far the other views draw, 1 = High.</summary>
public sealed record LookLevel(string Id, Viewport.Scaling3DModeEnum Up, float Min, float Max, int ShadowSize, float ShadowFar, bool FourSplits, bool Ssao, bool Ssil, bool Ssr, bool Sdfgi, bool Glow, bool Air, float Lod, bool Fxaa, float Near, float Things, float Trees)
{
    public float ShadowArm { get; init; } = 22;
    /// <summary>Steps by which panes and cars look for the houses they mirror (shaders/look/mirror.gdshaderinc); 0: a made-up row of houses; below 0: the same for panes, and wet streets look at the map of heights.</summary>
    public float Mirror { get; init; } = 0;
    /// <summary>Tufts of grass along one side of the meadow round the camera, 1 = High.</summary>
    public float Grass { get; init; } = 1;
    /// <summary>The ground of the town (shaders/city/ground.gdshader): 0 plain asphalt with its paint, 1 with patches, drains and covers, 2 everything.</summary>
    public int Road { get; init; } = 2;
    /// <summary>Side of the picture of the clouds; rain drops; street lamps that throw light; steps of the mirror in wet streets.</summary>
    public int Dome { get; init; } = 1024; public int Drops { get; init; } = 9000; public int Lights { get; init; } = 32; public int MirrorSteps { get; init; } = 40;
    /// <summary>Steps with which the sea looks for the shore, the houses and the monsters it mirrors; 0: it mirrors the sky alone.</summary>
    public int SeaMirror { get; init; }
    /// <summary>The largest side of a monster's pictures (Look/Sized.cs).</summary>
    public int Monsters { get; init; } = 4096;
}

public partial class Quality : Node
{
    // Chosen by pictures and time in godot/demo/quality.tscn, street of stand-in houses, R 0.4 to 20 (software renderer; look again when city and sky are in):
    //   SSIL (bounce light of the picture) changes at most 2 % of the pixels by more than 8 of 255 and costs 5 to 16 %: off. SSR shows on wet ground only: WantSsr. SDFGI darkens the ground of a street, costs 20 % and more,
    //   and builds 17 programs when it is switched on (6 s here): off, and never to be switched in play.
    //   FSR 2 makes the engine build most programs a second time (movement of points): Medium 10.4 GB and 120 s to load, without it 6.0 GB and 70 s (software driver, docs/PORT_SPEED.md). High and Ultra keep it.
    //   Shadows of 8192 points cost Ultra 18 % (software card, two rounds in turn) and cannot be told from 4096 in the street: 4096.
    public static readonly LookLevel[] Levels =
    {
        new("low",    Viewport.Scaling3DModeEnum.Bilinear, 0.50f, 0.74f, 2048, 260, false, false, false, false, false, false, false, 3, true, 0.35f, 0.4f, 0.4f)
            { ShadowArm = 14, Grass = 0.5f, Road = 0, Dome = 512, Drops = 1500, Lights = 0, MirrorSteps = 0, Monsters = 2048 },
        new("medium", Viewport.Scaling3DModeEnum.Bilinear, 0.55f, 0.75f, 4096, 360, false, true, false, false, false, true, false, 1.5f, true, 0.6f, 0.7f, 0.65f)
            { ShadowArm = 18, Grass = 0.75f, Road = 1, Dome = 768, Drops = 4000, Lights = 12, Mirror = -1, MirrorSteps = 0, Monsters = 2048 },
        new("high",   Viewport.Scaling3DModeEnum.Fsr2,     0.57f, 0.85f, 4096, 800, true, true, false, true, false, true, true, 1, false, 1, 1, 1) { Mirror = .3f /* cars only */ },
        new("ultra",  Viewport.Scaling3DModeEnum.Fsr2,     0.65f, 1.00f, 4096, 1300, true, true, false, true, false, true, true, 0.7f, false, 1.8f, 1.5f, 1.9f)
            { ShadowArm = 36, Grass = 1.5f, Dome = 1536, Drops = 14000, Lights = 64, Mirror = 26, MirrorSteps = 64, SeaMirror = 32 },
    };
    /// <summary>The level at work. Other views read their distances here and listen to Changed.</summary>
    public static LookLevel Now { get; private set; } = Levels[2]; public static event Action Changed;
    /// <summary>What the look of the moment asks for (weather, under water): a level can only take away. Whoever changes one of these calls Refresh.</summary>
    public static bool WantGlow = true, WantAir = true, WantSsr = false;   // WantSsr: set it when the ground is wet
    public static Quality It { get; private set; }

    /// <summary>What the governor sees, for the display of frames and for the speed test.</summary>
    public float GpuMs { get; private set; } public float CpuMs { get; private set; } public float Scale => gov.Scale; public bool Picking => pick != null;
    /// <summary>The level is too heavy even with the smallest picture: ten seconds long. The interface may offer the next lower one.</summary>
    public event Action TooSlow;
    /// <summary>What is really at work at this moment, read back from the engine, for everything that measures: null when it is the level asked for, else what is wrong.</summary>
    public static string Wrong(Node n, string asked)
    {
        var v = n.GetViewport(); var l = Now; if (l.Id != asked) return $"level {l.Id} instead of {asked}"; if (It == null || It.Warming || It.Picking) return "still loading or choosing"; if (v.Scaling3DMode != l.Up || MathF.Abs(v.MeshLodThreshold - l.Lod) > 0.001f) return $"the window is not set for {asked}"; if (!It.Dynamic && MathF.Abs(v.Scaling3DScale - l.Max) > 0.001f) return $"drawn at {v.Scaling3DScale:F2} instead of {l.Max:F2}";
        It.Find(n.GetTree().Root); return It.env == null ? null : It.env.VolumetricFogEnabled != (l.Air && WantAir) || It.env.SsaoEnabled != l.Ssao ? $"the air is not that of {asked}" : null;
    }
    /// <summary>The next lower level, null at the lowest.</summary>
    public static LookLevel Below { get { int i = Array.IndexOf(Levels, Now); return i > 0 ? Levels[i - 1] : null; } }
    /// <summary>TooSlow has been said for this level and nobody has answered yet: the interface offers Below for a while.</summary>
    public bool Offer { get; private set; }
    public void Decline() => Offer = false;
    /// <summary>The player took the offer: one level less, kept for the next start. Every level was drawn while the game loaded, so nothing is compiled.</summary>
    public void Lighter() { Offer = false; if (Below is not { } l) return; UiSettings.Quality = l.Id; UiSettings.Save(); Keep(); Set(l); }
    int grain; static readonly string Still = Main.Arg("stillgrain");   // to compare
    /// <summary>false: one fixed resolution (pictures, tests).</summary>
    public bool Dynamic = true;

    /// <summary>Metres to which the sun's shadows are drawn just now.</summary>
    public static float ShadowReach { get; private set; } = 300;
    /// <summary>The way the light goes that throws the shadows; zero while there is none.</summary>
    public static Vector3 Rays { get; private set; }

    const string File = "user://quality.cfg";
    readonly ResolutionGovernor gov = new(); QualityPicker pick; readonly float[] ms = new float[64]; int got, skip; bool told; Rid vp; ShadowGuard guard; EmptyGuard empty; DirectionalLight3D sun; Godot.Environment env;

    public static LookLevel Find(string id) => Array.Find(Levels, l => l.Id == id) ?? Levels[2];
    public override void _Ready()
    {
        /* the title picture still stands behind the Loading sheet while a match gets ready: its own goes, this one takes over */ if (IsInstanceValid(It) && It != this && It.GetParent() is Ui.TitleStage title) { if (It.Warming) warmed = false; var old = It; title.RemoveChild(old); old.QueueFree(); }
        if (IsInstanceValid(It) && It != this && It.IsInsideTree() && !It.IsQueuedForDeletion()) GD.PushError("TWO Quality nodes: they fight over the level. Main, the story and Survival bring their own."); guard = new ShadowGuard(GetTree()); empty = new EmptyGuard(GetTree()); It = this; ProcessMode = ProcessModeEnum.Always; vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); UiSettings.Changed += OnSetting;
        string fix = Main.Arg("quality"); if (fix != null || Main.Arg("shot") != null) { Dynamic = Main.Arg("dynamic") != null; Set(Find(fix ?? "high")); Warm(); return; }
        var f = new ConfigFile(); if (f.Load(File) == Error.Ok && f.GetValue("quality", "picked", false).AsBool()) { Set(Find(UiSettings.Quality)); Warm(); return; }
        pick = new QualityPicker(); { var (gb, shared, card) = Pc; bool packed = OS.HasFeature("bptc"); pick.Limit(QualityPicker.Fits(gb, shared, packed, card)); GD.Print(FormattableString.Invariant($"QUALITY at most {Levels[pick.Most].Id}: {gb:F0} GB, card {(shared ? "shares it" : card > 0 ? $"has its own, {card:F1} GB" : "has its own, size not known")}, packed pictures {packed}")); }
        if (RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.Cpu && Main.Arg("trial") == null) { pick.Weak(); Picked(); } else Try(); Warm();
    }
    static (double Gb, bool Shared, double Card)? pc;
    /// <summary>Main memory in GB, whether the graphics card shares it, and the card's own memory (0: not known).</summary>
    public static (double Gb, bool Shared, double Card) Pc => pc ??= (OS.GetMemoryInfo()["physical"].AsInt64() / 1073741824.0, OS.HasFeature("macos") || RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.IntegratedGpu, CardMemory.Gb(RenderingServer.GetVideoAdapterName()));
    /// <summary>What the settings say beside a level that is large for this PC.</summary>
    public static string Small(string id) { var (gb, shared, card) = Pc; return QualityPicker.Small(Array.FindIndex(Levels, l => l.Id == id), gb, shared, card); }
    public override void _ExitTree() { guard.Free(); empty.Free(); UiSettings.Changed -= OnSetting; if (It == this) It = null; }
    void OnSetting(string what)
    {
        if (what == "cap") Budget(); if (what != "quality") return; if (pick != null) { pick = null; Keep(); }   /* the player's own choice ends the trial */ var l = Find(UiSettings.Quality); if (Array.IndexOf(Levels, l) > top && Higher != null) Higher(l); else Set(l);
    }
    /// <summary>The highest level whose programs are there. A higher one is prepared by the stage that hears Higher (Stage.Higher).</summary>
    static int top = -1; public static event Action<LookLevel> Higher; public void Prepared(LookLevel l) => top = Math.Max(top, Array.IndexOf(Levels, l));
    void Budget() => gov.Budget = 1000f / (UiSettings.Cap > 0 ? Math.Min(60, UiSettings.Cap) : 60);

    /// <summary>A level at once, in play as well.</summary>
    public void Set(LookLevel l)
    {
        Now = l; told = Offer = false; Budget(); gov.Range(l.Min, l.Max); var v = GetViewport(); v.Scaling3DMode = l.Up; v.FsrSharpness = 0.3f; v.ScreenSpaceAA = l.Fxaa ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; v.MeshLodThreshold = l.Lod; v.Scaling3DScale = gov.Scale;
        RenderingServer.DirectionalShadowAtlasSetSize(l.ShadowSize, true); fitted = null; Refresh(); RenderingServer.GlobalShaderParameterSet(Names.Of("look_mirror"), Main.ArgF("mirror", l.Mirror)); Changed?.Invoke();
    }
    /// <summary>Sun and air of the running world; called again by whoever puts a new sun or a new Environment into the scene.</summary>
    DirectionalLight3D fitted;
    public void Refresh()
    {
        var l = Now; Find(GetTree().Root); if (sun != null) { sun.DirectionalShadowMode = l.FourSplits ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowMaxDistance = fitted == sun ? MathF.Min(sun.DirectionalShadowMaxDistance, l.ShadowFar) : l.ShadowFar; fitted = sun;   /* Look.Fit has set it for this picture already: rain or mist beginning may not undo that, all shadows were coarse for one picture */ sun.DirectionalShadowBlendSplits = l.FourSplits; sun.DirectionalShadowSplit1 = l.FourSplits ? 0.05f : 0.22f; sun.DirectionalShadowSplit2 = 0.15f; sun.DirectionalShadowSplit3 = 0.4f; }
        if (env == null) return; env.SsaoEnabled = l.Ssao; env.SsilEnabled = l.Ssil; env.SsrEnabled = l.Ssr && WantSsr; env.SdfgiEnabled = l.Sdfgi; env.GlowEnabled = l.Glow && WantGlow; env.VolumetricFogEnabled = l.Air && WantAir;
    }
    void Find(Node root)
    {
        if (!IsInstanceValid(sun) || !sun.IsInsideTree()) sun = null; env = GetViewport().World3D?.Environment ?? env; if (sun != null && env != null) return;
        foreach (var n in root.FindChildren("*", "DirectionalLight3D", true, false)) if (sun == null && n is DirectionalLight3D d && d.ShadowEnabled) sun = d;
        foreach (var n in root.FindChildren("*", "WorldEnvironment", true, false)) if (n is WorldEnvironment w && w.Environment != null) env = w.Environment;
    }

    // ---------------------------------------------------------------- loading: the level at work and all below it are drawn once, so that a switch down in play finds its programs made. Whoever chose Low does not wait for the programs of Ultra; the first start tries the levels and needs all
    /// <summary>True for the first pictures of the program: the loading screen stays up until it is false.</summary>
    public bool Warming => warm >= 0; int warm = -1; LookLevel after; static bool warmed;
    /// <summary>Does loading go through this level? (Stage.Warm asks too.)</summary>
    public static bool Wanted(LookLevel l) => Main.Arg("tour") == "all" || Main.Arg("alllevels") != null || It?.pick != null || Array.IndexOf(Levels, l) <= Array.IndexOf(Levels, It?.after ?? Now);
    void Warm() { if (warmed || Main.Arg("shot") != null) return; warmed = true; after = Now; warm = 0; }
    bool WarmStep() { if (warm < 0) return false; while (warm % 2 == 0 && warm < 2 * Levels.Length && !Wanted(Levels[warm / 2])) warm += 2; if (warm < 2 * Levels.Length) { if (warm % 2 == 0) { Set(Levels[warm / 2]); Prepared(Now); } warm++; return true; } warm = -1; if (pick != null) Try(); else Set(after); return true; }

    // ---------------------------------------------------------------- the first start
    void Try() { Set(Levels[pick.Level]); got = 0; skip = 12; }   // the first pictures after a switch are not typical
    /// <summary>The trial took too long: the lowest level.</summary>
    public void GiveUp() { bool half = warm >= 0; warm = -1; if (pick != null) { pick.Weak(); Picked(); } else if (half) Set(after); }
    void Picked() { UiSettings.Quality = Levels[pick.Level].Id; UiSettings.Save(); pick = null; Keep(); Set(Find(UiSettings.Quality)); GD.Print($"QUALITY picked {UiSettings.Quality}"); }
    public static void Keep() { var f = new ConfigFile(); f.SetValue("quality", "picked", true); f.Save(File); }
    public static void ForgetPick() { if (FileAccess.FileExists(File)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(File)); }

    public override void _Process(double delta)
    {
        RenderingServer.GlobalShaderParameterSet(Names.Of("look_grain"), Now.Up == Viewport.Scaling3DModeEnum.Fsr2 && Still == null ? 5.588238f * (grain = (grain + 1) % 64) : 0);
        if (sun != null && !IsInstanceValid(sun)) sun = null; if (sun == null) Refresh(); if (Main.Arg("empties") == null) empty.Step(); if (sun != null && GetViewport().GetCamera3D() is { } cam) guard.Step(cam.GlobalPosition, ShadowReach = sun.DirectionalShadowMaxDistance, sun.GlobalBasis.Z.Y); Rays = sun == null ? Vector3.Zero : -sun.GlobalBasis.Z;
        GpuMs = (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp); CpuMs = (float)(RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp) + RenderingServer.GetFrameSetupTimeCpu() + 1000 * Performance.GetMonitor(Performance.Monitor.TimeProcess));
        if (WarmStep()) return;
        if (pick != null)
        {
            if (skip-- > 0) return; ms[got++] = GpuMs > 0 ? GpuMs : (float)delta * 1000; if (got < 45 && !(got >= 8 && QualityPicker.Middle(ms, got) > 100)) return;   /* ten times too slow: no need to look longer */
            pick.Result(QualityPicker.Middle(ms, got)); if (pick.Done) Picked(); else Try(); return;
        }
        if (!Dynamic || GetTree().Paused) return;
        if (gov.Tick((float)delta, GpuMs, (float)delta * 1000, CpuMs)) GetViewport().Scaling3DScale = gov.Scale;
        if (gov.Stuck > 10 && !told) { told = true; if (Below != null) { Offer = true; TooSlow?.Invoke(); AddChild(new LevelOffer(this)); } }
    }
}
