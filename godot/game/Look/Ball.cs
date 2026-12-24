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
    /// <summary>Once a picture, before anything is drawn. hero: what the ball touches.</summary>
    public static void Follow(Vector3 hero, float eye) { K = Bend(eye); At = new Vector2(hero.X, hero.Z); RenderingServer.GlobalShaderParameterSet(Names.Of("look_ball"), new Vector4(At.X, At.Y, K, Dip(eye))); var air = new Vector2(1 - Mathf.SmoothStep(12e3f, 90e3f, eye), 1 - Mathf.SmoothStep(3e3f, 16e3f, eye)); if (air != was) RenderingServer.GlobalShaderParameterSet(Names.Of("look_air"), was = air); }
    static Vector2 was = Vector2.One;
    /// <summary>Where a point of the flat world is seen, for whole objects (rivals, name plates).</summary>
    public static Vector3 Of(Vector3 w)
    {
        if (K <= 0) return w; var o = new Vector2(w.X, w.Z) - At; float d = o.Length(), a = MathF.Min(d * K, MathF.PI), s = MathF.Sin(a), g = MathF.Sin(a / 2); var dir = o / MathF.Max(d, 1e-3f) * (s * (1 / K + w.Y));
        return new Vector3(At.X + dir.X, w.Y * MathF.Cos(a) - 2 * g * g / K, At.Y + dir.Y);
    }
}
