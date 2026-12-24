using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The soft dark patch where a monster meets the ground, for nights and closed clouds: no lamp and no moon throws a shadow there, and a body without one looks pasted on. A decal, no lamp and no program of its own.</summary>
public partial class FootShade : Decal
{
    /// <summary>How much of it is needed now, 0 by a clear day (Look.Bodies).</summary>
    public static float Need; static ImageTexture soft; readonly Monster m; float shown = -1;
    public FootShade() { } public FootShade(Monster who) { m = who; }
    public override void _Ready()
    {
        if (soft == null) { const int N = 64; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1, r = MathF.Sqrt(dx * dx + dy * dy); im.SetPixel(x, y, new Color(0, 0, 0, MathF.Pow(1 - Mathf.SmoothStep(.05f, 1, r), 1.3f))); } im.GenerateMipmaps(); soft = ImageTexture.CreateFromImage(im); }
        TextureAlbedo = soft; TopLevel = true; UpperFade = .8f; LowerFade = .3f; NormalFade = 0; Visible = false;
    }
    /// <summary>After the body has its place for this picture.</summary>
    public void Follow(Vector3 at, float yaw, float ground)
    {
        float off = MathF.Max(0, at.Y - ground) / m.R, on = Need * (1 - Mathf.SmoothStep(0, 1.6f, off)) * (1 - Mathf.SmoothStep(.1f, .7f, m.Depth / m.R)) * (1 - Mathf.SmoothStep(60, 200, m.R)); if (MathF.Abs(on - shown) > .004f) { shown = on; Visible = on > .01f; AlbedoMix = on; }
        if (!Visible) return; Size = new Vector3(3.0f, .9f, 4.2f) * m.R * (1 + .4f * off); GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(at.X, ground + .12f * m.R, at.Z));
    }
}
