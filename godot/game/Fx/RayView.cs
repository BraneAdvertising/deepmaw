using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>One heat ray: the light itself. What it does to its target is in Fx.RayAt.</summary>
public partial class RayView : Node3D
{
    static Texture2D noise; ShaderMaterial mat; MeshInstance3D part; Decal under; static Texture2D strip; OmniLight3D near, far; float on, t; public bool Shown => on > 0.01f;
    /// <summary>Set every frame by the one who breathes; without it the ray dies away within a tenth of a second.</summary>
    public bool Wanted; /* metres of full light; it dies away over the next three such lengths */ public float Reach = 1e6f; Vector3 from, dir = Vector3.Forward; float length = 1, radius = 1, sag; int lev = 1, kind; Color hue = new(0.4f, 0.95f, 1);

    public override void _Ready()
    {
        noise ??= new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 5, Frequency = 0.022f, FractalOctaves = 4 } };
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/ray.gdshader"), RenderPriority = 3 }; mat.SetShaderParameter(Names.Of("noise"), noise);
        AddChild(part = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4.4f, 4.4f, 1) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        AddChild(under = new Decal { TextureEmission = strip ??= Strip(), AlbedoMix = 0, CullMask = ~Fx.Bodies & 0xfffff, Visible = false, UpperFade = 0.02f, LowerFade = 0.3f, NormalFade = 0.15f }); AddChild(near = new OmniLight3D { LightVolumetricFogEnergy = 0, LightEnergy = 0, OmniAttenuation = 1.4f, Visible = false }); AddChild(far = new OmniLight3D { LightVolumetricFogEnergy = 0, LightEnergy = 0, OmniAttenuation = 1.4f, Visible = false });
    }
    /// <summary>What a long body of light throws on the ground beneath it: a lamp is a point, and two of them leave the middle dark.</summary>
    static Texture2D Strip()
    {
        const int S = 64; var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, side = 1 - u * u, k = side * side / (1 + 2 * u * u) * Num.Smooth(0, 0.65f, 1 - MathF.Abs(v)) * (0.75f + 0.25f * v);   /* no edge anywhere, a little more towards the target */ img.SetPixel(x, y, new Color(k, k, k, 1)); } img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img);
    }
    public Func<float, float, float> Ground = (_, _) => 0; public float Night;
    public void Set(Vector3 origin, Vector3 direction, float len, float rad, int level, Color colour, Species who) { kind = (int)who; from = origin; dir = direction; length = len; sag = 0; if (Ball.K > 0 && Ball.Top == null /* out in space nobody stands on the ball any more */) { var end = Ball.Of(origin + direction * len); from = Ball.Of(origin); var way = end - from; sag = 0.5f * len * len * Ball.K; float l = way.Length(); if (l > 1e-3f) { dir = way / l; length = l; } } /* it ends where the thing it hits is drawn, on the curved ground */ radius = rad; lev = level; hue = colour; Wanted = true; }
    public void Draw(float dt)
    {
        t = (t + dt) % 600; on = Num.Damp(on, Wanted ? 1 : 0, Wanted ? 30 : 22, dt); bool show = on > 0.01f; Wanted = false; part.Visible = near.Visible = far.Visible = under.Visible = show; if (!show) return;
        var b = Basis.LookingAt(dir, MathF.Abs(dir.Y) > 0.9999f ? Vector3.Right : Vector3.Up); float w = radius * (0.25f + 0.75f * on), l = length + 1.2f * w; part.Transform = new Transform3D(b * Basis.FromScale(new Vector3(w, w, l)), from + dir * 0.5f * l); mat.SetShaderParameter(Names.Of("origin"), from); mat.SetShaderParameter(Names.Of("len"), l); mat.SetShaderParameter(Names.Of("reach"), Reach); mat.SetShaderParameter(Names.Of("width"), w); mat.SetShaderParameter(Names.Of("t"), t); mat.SetShaderParameter(Names.Of("power"), on * (0.94f + 0.06f * MathF.Sin(t * 71))); mat.SetShaderParameter(Names.Of("level"), (float)lev); mat.SetShaderParameter(Names.Of("colour"), hue); mat.SetShaderParameter(Names.Of("kind"), kind);
        float e = 3.2f * on * (0.9f + 0.1f * MathF.Sin(t * 53)); near.Position = from + dir * 0.42f * MathF.Min(length, Reach); near.OmniRange = MathF.Max(12 * w, 0.75f * MathF.Min(length, Reach)); near.LightColor = hue; near.LightEnergy = Fx.Energy(e, near.OmniRange, 1.4f); far.Position = from + dir * MathF.Max(0, length - 1.6f * w); far.OmniRange = 16 * w; far.LightColor = hue.Lerp(new Color(1, 0.8f, 0.6f), 0.35f); far.LightEnergy = Fx.Energy(1.3f * e, far.OmniRange, 1.4f);
        /* the ground beneath: as wide as the ray stands high */ var flat = new Vector3(dir.X, 0, dir.Z); float run = flat.Length() * MathF.Min(length, Reach); if (run < 2 * w || sag > 0.5f * w) { under.Visible = false; return; } flat = flat.Normalized(); var mid = from + dir * 0.5f * MathF.Min(length, Reach); float g = Ground(mid.X, mid.Z), low = MathF.Min(from.Y, from.Y + dir.Y * length), high = MathF.Max(w, mid.Y - g), top = MathF.Max(from.Y, mid.Y + 0.5f * dir.Y * length); float wide = 8 * w + 4 * high; under.Size = new Vector3(wide, top - g + 0.5f * w + 6, run); under.Transform = new Transform3D(new Basis(Vector3.Up.Cross(flat), Vector3.Up, flat), new Vector3(mid.X, (top + g - 5) / 2, mid.Z)); under.Modulate = hue; under.EmissionEnergy = (1.5f - 1.2f * Night) * on / (1 + 0.25f * high / w);
    }
}
