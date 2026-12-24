using System;
using Godot;

namespace Deepmaw;

/// <summary>The clouds of the whole sky as three pictures that take turns (web: class Dome in js/sky.js). The one being drawn grows by one tile now and then; the last two fade into each other,
/// each shifted by how far the clouds have moved since it was drawn. So the costly walk through the clouds never happens for a whole screen in one frame.</summary>
public partial class SkyDome : Node
{
    public readonly int Size, Tiles; public Texture2D A => view[a].GetTexture(); public Texture2D B => view[b].GetTexture();
    /// <summary>Raised when A or B is another picture than before.</summary>
    public Action Changed;
    /// <summary>Set before it enters the tree: grow the first picture tile by tile instead of drawing it at once. Whole tells when it is there.</summary>
    public bool Quiet; public bool Whole { get; private set; } public float Km { get => km; set => km = value; }
    public float Cover = 0.45f, Heavy; public Vector3 Sun = Vector3.Up; public static readonly Vector2 Wind = new(0.9f, 0.436f);
    /// <summary>Kilometres the clouds move in a second.</summary>
    public const float Speed = 0.012f; public float Every = 0.05f;
    readonly SubViewport[] view = new SubViewport[3]; readonly ColorRect[] rect = new ColorRect[3]; readonly ShaderMaterial[] mat = new ShaderMaterial[3]; readonly float[] seen = new float[3];
    int a, b, w = 1, tile; float km = 300, wait, fade; int full = 3;
    public SkyDome() { Size = 1024; Tiles = 16; }
    public SkyDome(int size, int tiles) { Size = size; Tiles = tiles; }
    public override void _Ready()
    {
        var shader = GD.Load<Shader>("res://shaders/look/dome.gdshader"); var shape = GD.Load<Texture3D>("res://assets/sky/cloud_shape_128.png"); var detail = GD.Load<Texture3D>("res://assets/sky/cloud_detail_32.png");
        for (int i = 0; i < 3; i++)
        {
            view[i] = new SubViewport { Size = new Vector2I(Size, Size), Disable3D = true, TransparentBg = true, RenderTargetClearMode = SubViewport.ClearMode.Never, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, GuiDisableInput = true };
            mat[i] = new ShaderMaterial { Shader = shader }; mat[i].SetShaderParameter(Names.Of("shape_tex"), shape); mat[i].SetShaderParameter(Names.Of("detail_tex"), detail);
            rect[i] = new ColorRect { Material = mat[i], Size = new Vector2(Size, Size) }; view[i].AddChild(rect[i]); AddChild(view[i]);
        }
        if (Quiet) { a = b = 1; w = 0; } else Fill();
    }
    /// <summary>The whole picture at once: while loading, or when the weather is set from outside.</summary>
    public void Fill() { a = b = 0; w = 1; tile = 0; fade = 0; See(0); Part(0, 0, 0, Size); Whole = true; Changed?.Invoke(); }
    void See(int i) { seen[i] = km; var m = mat[i]; m.SetShaderParameter(Names.Of("sun"), Sun); m.SetShaderParameter(Names.Of("cover"), Cover); m.SetShaderParameter(Names.Of("heavy"), Heavy); m.SetShaderParameter(Names.Of("drift"), Wind * km); }
    void Part(int i, int x, int y, int s) { rect[i].Position = new Vector2(x, y); rect[i].Size = new Vector2(s, s); mat[i].SetShaderParameter(Names.Of("part"), new Vector4((float)x / Size, (float)y / Size, (float)s / Size, (float)s / Size)); view[i].RenderTargetUpdateMode = SubViewport.UpdateMode.Once; }
    public void Step(float dt, float seconds)
    {
        km += Speed * dt; wait += dt;
        if (!Whole)
        {
            if (tile == Tiles * Tiles) { a = b = 0; w = 1; tile = 0; fade = 0; Whole = true; return; }
            if (tile == 0) See(0); int s = Size / Tiles; Part(0, tile % Tiles * s, tile / Tiles * s, s); tile++; return;   // one tile a picture
        }
        if (wait >= Every)
        {
            wait = 0; if (tile == Tiles * Tiles) { a = b; b = w; w = 3 - a - b; if (w == a || w == b || w > 2) w = 0; while (w == a || w == b) w++; tile = 0; fade = 0; Changed?.Invoke(); }
            if (tile == 0) See(w); int c = Size / Tiles; Part(w, tile % Tiles * c, tile / Tiles * c, c); tile++; fade = a == b ? 0 : (float)tile / (Tiles * Tiles);
        }
        RenderingServer.GlobalShaderParameterSet(Names.Of("look_sky"), new Vector4(fade, km - seen[a], km - seen[b], seconds));
    }
}
