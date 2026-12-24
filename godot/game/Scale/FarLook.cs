using System; using Godot;
using Deepmaw.Core;

namespace Deepmaw;

/// <summary>Distances of the light and the air that were set for a street grow with the hero, evenly and without a threshold: how far shadows reach, how thick the haze is, how wide the dark corners are. It changes whatever sun and sky it finds.</summary>
public sealed class FarLook
{
    readonly DirectionalLight3D sun; readonly Godot.Environment air; readonly float shadow, haze, corner; float last;
    public FarLook(Node root) { foreach (var n in root.FindChildren("*", "DirectionalLight3D", true, false)) { sun = (DirectionalLight3D)n; break; } foreach (var n in root.FindChildren("*", "WorldEnvironment", true, false)) { air = ((WorldEnvironment)n).Environment; break; } shadow = sun?.DirectionalShadowMaxDistance ?? 0; haze = air?.FogDensity ?? 0; corner = air?.SsaoRadius ?? 0; }
    /// <summary>1 while the hero is under 70 m, then in step with its size.</summary>
    public static float K(float r) => MathF.Max(1, MathF.Sqrt(1 + r * r / 900) / MathF.Sqrt(2));
    public void Follow(float r) { float k = K(r); if (MathF.Abs(k - last) < 0.002f * last) return; last = k; if (Look.It != null) { Look.It.Far = k; return; }   /* the look mixes light and haze anew at every hour, so it takes the factor in itself */ if (sun != null) sun.DirectionalShadowMaxDistance = shadow * k; if (air != null) { air.FogDensity = haze / MathF.Pow(k, 0.85f); air.SsaoRadius = MathF.Min(16, corner * k); } }
}
