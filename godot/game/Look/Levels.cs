using System;
using Godot;

namespace Deepmaw;

/// <summary>One graphics level: how the picture is scaled up, shadows, effects, and how far the fine versions of things reach (metres).</summary>
public sealed record Level(string Name, Viewport.Scaling3DModeEnum Up, float Scale, int ShadowSize, float ShadowFar, bool FourSplits, bool Ssao, bool Ssil, bool Ssr, bool Glow, bool Air, float Near, float People, float Trees, float Lod, bool Fxaa);

/// <summary>The graphics levels as data. Levels.Set works at any moment in play: it touches switches of the engine only.
/// Never set RenderingServer.DirectionalSoftShadowFilterSetQuality here: it builds the drawing programs of ALL materials anew every time (measured: godot/speedtest, "probe"). It is fixed in project.godot.</summary>
public static class Levels
{
    public static readonly Level[] All =
    {
        new("low",    Viewport.Scaling3DModeEnum.Bilinear, 0.70f, 2048, 260, false, false, false, false, false, false, 110, 170, 45, 3, true),
        new("medium", Viewport.Scaling3DModeEnum.Fsr2,     0.67f, 4096, 420, true,  true,  false, false, true,  false, 220, 300, 90, 1.5f, false),
        new("high",   Viewport.Scaling3DModeEnum.Fsr2,     0.80f, 4096, 650, true,  true,  false, false, true,  true,  350, 420, 150, 1, false),
        new("ultra",  Viewport.Scaling3DModeEnum.Fsr2,     1.00f, 8192, 1000, true, true,  true,  true,  true,  true,  600, 650, 300, 0.7f, false),
    };
    public static Level Now { get; private set; } = All[2]; public static event Action<Level> Changed;
    public static void Set(string name) { var l = Array.Find(All, x => x.Name == name); if (l == null) return; Now = l; Changed?.Invoke(l); }
    /// <summary>The window's own part; Stage does the rest.</summary>
    public static void Apply(Viewport v)
    {
        var l = Now; v.Scaling3DMode = l.Up; v.Scaling3DScale = l.Scale; v.FsrSharpness = 0.4f; v.ScreenSpaceAA = l.Fxaa ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; v.MeshLodThreshold = l.Lod; RenderingServer.DirectionalShadowAtlasSetSize(l.ShadowSize, true);
    }
}
