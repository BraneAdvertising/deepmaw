using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The picture while the lens is under water: haze, colour and shafts of light over everything (shaders/sea/under_*.gdshader), and the values the bed uses for the light the waves gather on it.</summary>
public partial class UnderWater : Node3D
{
    ShaderMaterial dim, haze; MeshInstance3D a, b; Vector3 sun = Vector3.Up; float strength = 1;
    public bool Under { get; private set; }
    /// <summary>Metres the lens lies under water, as the layer over the picture counts them for a giant; below 0: it is in the air (Look.Bodies).</summary>
    public static float Deep { get; private set; } = -1; public static void Forget() => Deep = -1;
    public override void _ExitTree() => Deep = -1;
    public override void _Ready() { (a, dim) = Layer("under_dim", 100); (b, haze) = Layer("under_haze", 101); Visible = false; }
    (MeshInstance3D, ShaderMaterial) Layer(string name, int order)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/sea/{name}.gdshader"), RenderPriority = order }; var q = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = m, ExtraCullMargin = 16000, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(q); return (q, m);
    }
    /// <param name="toSun">direction to the sun in air</param><param name="power">0 at night .. 1 at noon</param>
    public void Light(Vector3 toSun, float power)
    {
        float h = MathF.Sqrt(toSun.X * toSun.X + toSun.Z * toSun.Z), s = MathF.Min(0.72f, h / 1.33f), k = h > 1e-3f ? s / h : 0; sun = new Vector3(toSun.X * k, MathF.Sqrt(1 - s * s), toSun.Z * k); strength = power;   // seen from the water it stands higher
    }
    /// <summary>How much farther a monster of radius r sees in the water than one of ordinary size.</summary>
    public static float Big(float r) => MathF.Max(1, r / 5.5f);
    /// <summary>Once a frame, after the camera. level: height of the water over the lens; bed: height of the ground there; clear: how much farther one sees than a small animal would (a hero of 46 m is filmed from 150 m).</summary>
    public void Follow(Vector3 eye, float level, float bed, float gale, float r = 1, float clear = 1)
    { if (global::Deepmaw.Ball.Space > 0.5f) level = -1e30f; /* no water among the stars: the light for bodies under water made the monsters pale grey there */
        Under = eye.Y < level + 0.25f; Visible = Under; float shallow = 1 - Num.Smooth(12, 60, (level - bed) / Big(r)), night = 1 - Num.Smooth(0, 0.25f, strength);
        var tint = new Vector3(0.015f, 0.120f, 0.170f).Lerp(new Vector3(0.022f, 0.190f, 0.200f), shallow) * Num.Lerp(1, 0.10f, night) * (1 - 0.45f * gale) * MathF.Min(2, MathF.Sqrt(clear)); if (night > 0) tint = new Vector3(tint.X * Num.Lerp(1, 0.6f, night), tint.Y * Num.Lerp(1, 0.75f, night), tint.Z * Num.Lerp(1, 1.5f, night));   // moonlight is blue, never turquoise
        RenderingServer.GlobalShaderParameterSet(Names.Of("sea_sun"), new Vector4(sun.X, sun.Y, sun.Z, strength)); RenderingServer.GlobalShaderParameterSet(Names.Of("sea_tint"), new Vector4(tint.X, tint.Y, tint.Z, Num.Lerp(75, 48, shallow) * (1 - 0.35f * gale) * Big(r) * clear));
        Deep = Under ? MathF.Max(0, level - eye.Y) / clear / MathF.Max(1, Num.Lerp(75, 48, shallow) * (1 - 0.35f * gale) * Big(r) * clear / 75) : -1;
        if (Under) { dim.SetShaderParameter(Names.Of("clear"), clear); haze.SetShaderParameter(Names.Of("clear"), clear); dim.SetShaderParameter(Names.Of("level"), level); haze.SetShaderParameter(Names.Of("level"), level); }
    }
}
