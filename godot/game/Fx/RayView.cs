using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>One heat ray: the light itself. What it does to its target is in Fx.RayAt.</summary>
public partial class RayView : Node3D
{
    static Texture2D noise; ShaderMaterial mat; MeshInstance3D part; OmniLight3D near, far; float on, t; public bool Shown => on > 0.01f;
    /// <summary>Set every frame by the one who breathes; without it the ray dies away within a tenth of a second.</summary>
    public bool Wanted; Vector3 from, dir = Vector3.Forward; float length = 1, radius = 1; int lev = 1, kind; Color hue = new(0.4f, 0.95f, 1);

    public override void _Ready()
    {
        noise ??= new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 5, Frequency = 0.022f, FractalOctaves = 4 } };
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/ray.gdshader"), RenderPriority = 3 }; mat.SetShaderParameter(Names.Of("noise"), noise);
        AddChild(part = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4.4f, 4.4f, 1) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        AddChild(near = new OmniLight3D { LightVolumetricFogEnergy = 0, LightEnergy = 0, OmniAttenuation = 1.4f, Visible = false }); AddChild(far = new OmniLight3D { LightVolumetricFogEnergy = 0, LightEnergy = 0, OmniAttenuation = 1.4f, Visible = false });
    }
    // The loading tour draws at zero elapsed time. Set a visible strength explicitly so
    // the ray shader is exercised before combat, even with the game clock paused.
    public void Warm(Vector3 p, Vector3 look)
    {
        from = p; dir = look; length = 0.002f; radius = 0.0002f;
        on = 0.02f; hue = Colors.Black; Wanted = true;
    }
    public void Set(Vector3 origin, Vector3 direction, float len, float rad, int level, Color colour, Species who)
    {
        if (Ball.K > 0 && Ball.Top == null)
        {
            // Join the same two points the camera sees on the curved surface.
            var end = Ball.Of(origin + direction * len);
            origin = Ball.Of(origin);
            var path = end - origin;
            len = path.Length();
            if (len < 0.001f) return;
            direction = path / len;
        }
        kind = (int)who; from = origin; dir = direction; length = len;
        radius = rad; lev = level; hue = colour; Wanted = true;
    }
    public void Draw(float dt)
    {
        t = (t + dt) % 600; on = Num.Damp(on, Wanted ? 1 : 0, Wanted ? 30 : 22, dt); bool show = on > 0.01f; Wanted = false; part.Visible = near.Visible = far.Visible = show; if (!show) return;
        bool gentle = !Ui.UiSettings.Flashing || Ui.UiSettings.LessMotion;
        mat.SetShaderParameter(Names.Of("gentle"), gentle);
        var b = Basis.LookingAt(dir, MathF.Abs(dir.Y) > 0.97f ? Vector3.Right : Vector3.Up); float w = radius * (0.25f + 0.75f * on), l = length + 1.2f * w; part.Transform = new Transform3D(b * Basis.FromScale(new Vector3(w, w, l)), from + dir * 0.5f * l); mat.SetShaderParameter(Names.Of("origin"), from); mat.SetShaderParameter(Names.Of("len"), l); mat.SetShaderParameter(Names.Of("width"), w); mat.SetShaderParameter(Names.Of("t"), gentle ? t * 0.35f : t); mat.SetShaderParameter(Names.Of("power"), on * (gentle ? 0.9f : 0.94f + 0.06f * MathF.Sin(t * 71))); mat.SetShaderParameter(Names.Of("level"), (float)lev); mat.SetShaderParameter(Names.Of("colour"), hue); mat.SetShaderParameter(Names.Of("kind"), kind);
        float e = 3.2f * on * (gentle ? 0.9f : 0.9f + 0.1f * MathF.Sin(t * 53)); near.Position = from + dir * 1.5f * w; near.OmniRange = 12 * w; near.LightColor = hue; near.LightEnergy = Fx.Energy(e, near.OmniRange, 1.4f); far.Position = from + dir * MathF.Max(0, length - 1.6f * w); far.OmniRange = 16 * w; far.LightColor = hue.Lerp(new Color(1, 0.8f, 0.6f), 0.35f); far.LightEnergy = Fx.Energy(1.3f * e, far.OmniRange, 1.4f);
    }
}
