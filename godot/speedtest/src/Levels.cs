// The four levels as plain data, and the one place that applies them. Switching touches switches of the engine only: no material, mesh or shader is made again.
// MEASURED (Main.Probe, Godot 4.8): every setting here changes within one picture, except RenderingServer.DirectionalSoftShadowFilterSetQuality. That one throws the drawing programs of ALL
// materials away and builds them anew, every time, also for a quality used before (5 s in software for this scene). It is therefore the same at every level (project.godot) and never set in play.
using Godot;

namespace SpeedTest;

public sealed record Level(string Name, Viewport.Scaling3DModeEnum Up, float Scale, int ShadowSize, float ShadowFar, bool FourSplits, bool Ssao, bool Ssil, bool Ssr, bool Glow, bool Air, float Near, float People, float Trees, float Lod, bool Fxaa);

public static class Levels
{
    public static readonly Level[] All =
    {
        new("Low",    Viewport.Scaling3DModeEnum.Bilinear, 0.70f, 2048, 260, false, false, false, false, false, false, 130, 170, 320, 3, true),
        new("Medium", Viewport.Scaling3DModeEnum.Fsr2,     0.67f, 4096, 480, true,  true,  false, false, true,  false, 260, 300, 520, 1.5f, false),
        new("High",   Viewport.Scaling3DModeEnum.Fsr2,     0.80f, 4096, 800, true,  true,  false, false, true,  true,  420, 420, 800, 1, false),
        new("Ultra",  Viewport.Scaling3DModeEnum.Fsr2,     1.00f, 8192, 1300, true, true,  true,  true,  true,  true,  750, 650, 1500, 0.7f, false),
    };
    public static void Apply(Level l, Viewport vp, Environment e, DirectionalLight3D sun, World w)
    {
        vp.Scaling3DMode = l.Up; vp.Scaling3DScale = l.Scale; vp.FsrSharpness = 0.4f; vp.ScreenSpaceAA = l.Fxaa ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; vp.MeshLodThreshold = l.Lod;
        RenderingServer.DirectionalShadowAtlasSetSize(l.ShadowSize, true);
        sun.DirectionalShadowMode = l.FourSplits ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowMaxDistance = l.ShadowFar; sun.DirectionalShadowBlendSplits = l.FourSplits; sun.DirectionalShadowSplit1 = l.FourSplits ? 0.05f : 0.22f; sun.DirectionalShadowSplit2 = 0.15f; sun.DirectionalShadowSplit3 = 0.4f;
        e.SsaoEnabled = l.Ssao; e.SsilEnabled = l.Ssil; e.SsrEnabled = l.Ssr; e.GlowEnabled = l.Glow; e.VolumetricFogEnabled = l.Air; w.Range(l.Near, l.People, l.Trees);
    }
}
