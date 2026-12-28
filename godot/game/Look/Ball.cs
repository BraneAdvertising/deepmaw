using System;
using Godot;

namespace Deepmaw;

/// <summary>The Earth as a ball, for the picture only (shaders/look/ball.gdshaderinc has the same sums). The rules know nothing of it.</summary>
public static class Ball
{
    public const float Earth = 6371e3f; public static float K { get; private set; } public static Vector2 At { get; private set; }
    /// <summary>1 / radius for a camera this high. Up to 250 m the world is flat; at 1 km the ball has 300 km, more than true so that one sees it; from about 160 km on it is the Earth.</summary>
    public static float Bend(float y) => y <= 250 ? 0 : Mathf.SmoothStep(250, 1100, y) / MathF.Min(Earth, 300e3f * MathF.Pow(MathF.Max(y, 1000) / 1000, 0.6f));
    /// <summary>How far the horizon lies below eye level, as the sine of the angle.</summary>
    public static float Dip(float y) { if (K <= 0 || y <= 0) return 0; float c = 1 / (1 + y * K); return MathF.Sqrt(MathF.Max(0, 1 - c * c)); }
    /// <summary>How much of the air is still above the eye: 1 on the ground, 0 in space. Haze goes with it.</summary>
    public static float Air => was.X; static Vector2 was = Vector2.One;
    /// <summary>The eye's height as the looks of ground, sea and clouds are chosen by it: once the Earth is let go it is always far off.</summary>
    public static float High(float y) => Top != null ? MathF.Max(y, 3e6f) : y;
    /// <summary>Once a picture, before anything is drawn. hero: what the ball touches; eye: the camera, which stands off to one side of that point and so has an upright of its own.</summary>
    public static void Follow(Vector3 hero, Vector3 eye)
    {
        /* once the Earth is let go there is no ground, whatever the height: an eye below the old sea level saw a flat sea above it, and haze */ K = Bend(High(eye.Y)); At = new Vector2(hero.X, hero.Z); Held = Top is null ? 1 : MathF.Max(0, Held - (float)((SceneTree)Engine.GetMainLoop()).Root.GetProcessDeltaTime() / 3); /* where the ball really lies comes first: version 13 took the upright and the horizon of a ball under the hero, and once the Earth was let go its rim of light hung beside it, far too wide */
        if (Top is { } top) { At = top; K /= shrink; if (shrink < 1) At = mouth.Lerp(top, shrink); }
        var up = Vector3.Up; float high = eye.Y;
        if (K > 0) { double r = 1.0 / K, x = eye.X - At.X, y = eye.Y + r, z = eye.Z - At.Y, l = Math.Sqrt(x * x + y * y + z * z); up = new Vector3((float)(x / l), (float)(y / l), (float)(z / l)); high = (float)(l - r); }
        float rim = (Top != null && shrink <= 1e-3f ? 0 /* swallowed: no rim of air is left, wherever one stands */ : 1) * (1 - Mathf.SmoothStep(1e7f, 5e7f, high)); RenderingServer.GlobalShaderParameterSet(Names.Of("look_ball"), new Vector4(At.X, At.Y, K, FarSea.Seen ? 1 : 0)); RenderingServer.GlobalShaderParameterSet(Names.Of("look_up"), new Vector4(up.X, up.Y, up.Z, Dip(high)));
        var air = new Vector2(1 - Mathf.SmoothStep(12e3f, 90e3f, high), 1 - Mathf.SmoothStep(3e3f, 16e3f, high)); if (Top != null) air = Vector2.Zero; Space = 1 - air.X; if (Space > .999f) air.X = rim - 1; /* below 0: out of the ball's own rim of light */ if (air != was) RenderingServer.GlobalShaderParameterSet(Names.Of("look_air"), was = air);
    }
    /// <summary>Where the ball lies once somebody has outgrown it (core/Scale/Skies.cs); null: under the hero.</summary>
    public static Vector2? Top; static float shrink = 1; static Vector2 mouth;
    /// <summary>0 on the ground, 1 where there is no air left.</summary>
    public static float Space { get; private set; }
    /// <summary>It goes into a mouth: 0 to 1.</summary>
    public static void Swallow(float t, Vector2 to) { t = Math.Clamp(t, 0, 1); shrink = MathF.Max(1e-3f, 1 - t * t * (3 - 2 * t)); mouth = to; }
    /// <summary>A new match begins.</summary>
    public static void Again() { Top = null; shrink = Held = 1; }
    /// <summary>1 while monsters stand on it; it lets go of them within three seconds once somebody has outgrown it.</summary>
    public static float Held { get; private set; } = 1;
    /// <summary>Where a point of the flat world is seen, for whole objects (rivals, name plates).</summary>
    public static Vector3 Of(Vector3 w)
    {
        if (K <= 0) return w; var o = new Vector2(w.X, w.Z) - At; float d = o.Length(), a = MathF.Min(d * K, MathF.PI), s = MathF.Sin(a), g = MathF.Sin(a / 2); var dir = o / MathF.Max(d, 1e-3f) * (s * (1 / K + w.Y));
        return new Vector3(At.X + dir.X, w.Y * MathF.Cos(a) - 2 * g * g / K, At.Y + dir.Y);
    }
}
