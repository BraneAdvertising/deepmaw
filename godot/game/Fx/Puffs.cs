using System;
using System.Runtime.InteropServices;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The picture rows of the sheets (tools/port/fx_sheets.py).</summary>
public enum Pic : byte { Blast, Rough, Billow, Wisp, Flame, Lick, Glow, Star, Ring, Gun }

/// <summary>One soft thing in the air. Sizes are half widths in metres, times in seconds.</summary>
public struct Puff
{
    public float X, Y, Z, Vx, Vy, Vz, Age, Life, S0, S1, Tall, Turn, Spin, R, G, B, A, Heat, Lift, Drag, Lit, Soft, FadeIn, FadeOut, Start, Rate, Stretch; /* whose fire: 0 plain, or monster 1 to 4 plus strength 0 to 0.98 */ public float Own; /* over water: it fades towards the surface instead of being cut there */ public bool Sea;
    public Pic Pic;
}

/// <summary>Smoke, dust, steam, fire: all in one list and one draw call, sorted from far to near so that fire shines through the smoke in front of it as it should.</summary>
public partial class Puffs : MultiMeshInstance3D
{
    static readonly (int First, int Count, int Sheet, bool Loop)[] Rows = { (0, 25, 0, false), (25, 25, 0, false), (0, 32, 1, true), (32, 32, 1, true), (0, 64, 2, true), (64, 64, 2, true), (50, 1, 0, false), (51, 1, 0, false), (52, 1, 0, false), (53, 1, 0, false) };
    const int Stride = 20;
    Puff[] p; int n; float[] buf, key; int[] order; MultiMesh mm; public Vector3 Wind = new(0.8f, 0, 0.35f); float time;
    /// <summary>Left out of the last picture: the lens was inside.</summary>
    public int Hidden { get; private set; }
    public int Count => n; public int Dropped; int most;
    /// <summary>How often the puffs cover the whole picture together, in the last one drawn: the measure of what they cost the card. View: tangent of half the height of the view, and width by height.</summary>
    public float Layers { get; private set; } public Vector2 View = new(0.52f, 1.78f);
    public Puffs() { }
    public Puffs(int capacity) { most = capacity; p = new Puff[capacity]; buf = new float[capacity * Stride]; key = new float[capacity]; order = new int[capacity]; }

    public override void _Ready()
    {
        /* imported as BC7 with mipmaps (the .import files): the four channels do not belong together, simpler compression makes blocks */ var layers = new Godot.Collections.Array<Image>(); for (int i = 0; i < 3; i++) { var im = GD.Load<Texture2D>($"res://assets/fx/puff{i}.webp").GetImage(); layers.Add(im); }
        var sheet = new Texture2DArray(); sheet.CreateFromImages(layers); var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/puff.gdshader"), RenderPriority = 1 }; mat.SetShaderParameter(Names.Of("sheet"), sheet); var lit = new Godot.Collections.Array<Image>(); for (int i = 0; i < 2; i++) lit.Add(GD.Load<Texture2D>($"res://assets/fx/side{i}.webp").GetImage()); var sides = new Texture2DArray(); sides.CreateFromImages(lit); mat.SetShaderParameter(Names.Of("sides"), sides);
        Multimesh = mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Quad(mat), InstanceCount = most, VisibleInstanceCount = 0, CustomAabb = new Aabb(new Vector3(-5000, -500, -5000), new Vector3(10000, 5000, 10000)) /* as in Herd.cs */ };
        CustomAabb = Herd.Wide; CastShadow = ShadowCastingSetting.Off; GIMode = GIModeEnum.Disabled;
    }
    /// <summary>Four corners in the order the shaders count them: bottom left, bottom right, top left, top right.</summary>
    public static ArrayMesh Quad(Material m)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(-0.5f, 0.5f, 0), new(0.5f, 0.5f, 0), new(-0.5f, -0.5f, 0), new(0.5f, -0.5f, 0) };
        a[(int)Mesh.ArrayType.Normal] = new Vector3[] { Vector3.Back, Vector3.Back, Vector3.Back, Vector3.Back }; a[(int)Mesh.ArrayType.TexUV] = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) }; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 2, 1, 3 };
        var q = new ArrayMesh(); q.Surface(Mesh.PrimitiveType.Triangles, a); q.SurfaceSetMaterial(0, m); return q;
    }
    public Func<float, float, bool> Water; public void Add(in Puff q) { if (n + now < most) { p[n++] = q; if (Water != null) p[n - 1].Sea = Water(q.X, q.Z); } else Dropped++; }
    /// <summary>For this picture only: its place and look are reckoned anew by who draws it.</summary>
    public void Now(in Puff q) { if (n + now < most) { p[most - 1 - now++] = q; if (Water != null) p[most - now].Sea = Water(q.X, q.Z); } else Dropped++; }
    int now;
    /// <summary>What the smoke may cost, in layers over the whole picture. Above it the old, wide puffs go earlier, slowly, so that nobody sees it.</summary>
    public float Goal = 2.8f; float thin = 1;
    public void Clear() => n = 0;

    Vector3 side = Vector3.Right, up = Vector3.Up;
    /// <summary>Is it beside, above or below the picture? Generous: a puff leans along its way and the shadow of a doubt costs little.</summary>
    bool Outside(in Puff q, Vector3 eye, float d)
    { float r = 1.45f * MathF.Max(q.S0, q.S1) * MathF.Max(1, q.Tall) + q.Stretch * (MathF.Abs(q.Vx) + MathF.Abs(q.Vy) + MathF.Abs(q.Vz)), w = MathF.Max(d, 0) + r, x = q.X - eye.X, y = q.Y - eye.Y, z = q.Z - eye.Z; return MathF.Abs(x * side.X + z * side.Z + y * side.Y) - r > 1.1f * w * View.X * View.Y || MathF.Abs(x * up.X + y * up.Y + z * up.Z) - r > 1.1f * w * View.X; }
    static float Inside(float c, float half, float edge) => MathF.Max(0, MathF.Min(c + half, edge) - MathF.Max(c - half, -edge));
    /// <summary>Moves everything on and hands it to the card, seen from eye.</summary>
    public void Draw(Vector3 eye, Vector3 look, float dt)
    {
        side = look.Cross(Vector3.Up); side = side.LengthSquared() < 1e-6f ? Vector3.Right : side.Normalized(); up = side.Cross(look); thin = Num.Damp(thin, Math.Clamp(Goal / MathF.Max(0.1f, Layers) * thin, 0.35f, 1), 2.5f, dt); time += dt; int m = 0; float cover = 0, full = 4 * View.X * View.X * View.Y;
        for (int i = 0; i < n; i++)
        {
            ref var q = ref p[i]; q.Age += dt; if (q.Age >= q.Life) { p[i--] = p[--n]; continue; } if (q.Age < 0) continue; if (thin < 0.99f && q.Heat <= 0.05f && q.Age > thin * q.Life) q.Age += 5 * dt;   // it ages faster at the end
            float k = MathF.Exp(-q.Drag * dt), free = Num.Clamp01(q.Drag); q.Vx = Wind.X * free + (q.Vx - Wind.X * free) * k; q.Vz = Wind.Z * free + (q.Vz - Wind.Z * free) * k; q.Vy = q.Vy * k + q.Lift * dt; q.X += q.Vx * dt; q.Y += q.Vy * dt; q.Z += q.Vz * dt; q.Turn += q.Spin * dt;
            float d = (q.X - eye.X) * look.X + (q.Y - eye.Y) * look.Y + (q.Z - eye.Z) * look.Z; if (d < -q.S1 || Outside(q, eye, d)) continue; order[m] = i; key[m++] = -d;
        }
        for (int i = most - now; i < most; i++) { ref var q = ref p[i]; float d = (q.X - eye.X) * look.X + (q.Y - eye.Y) * look.Y + (q.Z - eye.Z) * look.Z; if (d < -q.S1 || Outside(q, eye, d)) continue; order[m] = i; key[m++] = -d; } now = 0;
        Array.Sort(key, order, 0, m);
        int drawn = 0; for (int i = 0, o = 0; i < m; i++)
        {
            ref var q = ref p[order[i]]; float u = q.Age / q.Life, s = q.S1 + (q.S0 - q.S1) * MathF.Pow(1 - u, 2.6f), a = q.A * (q.FadeIn > 0 ? MathF.Min(1, q.Age / q.FadeIn) : 1) * (u > q.FadeOut ? 1 - Num.Smooth(q.FadeOut, 1, u) : 1);
            if (s > 1.5f && q.Heat <= 0.05f)   // close to the lens a cloud is many small ones, not one ball as wide as the picture: it stops growing in the picture, and fades before the lens is inside it
            { float far = -key[i], n1 = Num.Smooth(0.5f, 1.4f, far / s), top = 0.42f * far; if (n1 <= 0.01f) continue; a *= n1; s = top * (1 - MathF.Exp(-s / top)); }
            else if (-key[i] < 0.75f * s) continue;   // the lens is inside it
            { float far = MathF.Max(-key[i], 0.5f * s), w = s / far, h1 = w * (q.Tall > 0 ? q.Tall : 1); var o1 = new Vector3(q.X - eye.X, q.Y - eye.Y, q.Z - eye.Z); cover += Inside(o1.Dot(side) / far, w, View.X * View.Y) * Inside(o1.Dot(up) / far, h1, View.X); }
            var row = Rows[(int)q.Pic]; float f = row.Loop ? (q.Start + q.Age * q.Rate) % row.Count : q.FadeOut >= 1 ? MathF.Min(q.Start, row.Count - 1.01f) : MathF.Min(MathF.Pow(u, q.Rate > 0 ? q.Rate : 0.8f) * (row.Count - 1), row.Count - 1.01f); if (row.Count == 1) f = 0; int g = (int)f, h = row.Count == 1 ? -1 : row.Loop ? (g + 1) % row.Count + row.First : Math.Min(g + 1, row.Count - 1) + row.First;
            float heat = q.Heat * (row.Count == 1 || row.Loop ? (u > q.FadeOut ? 1 - Num.Smooth(q.FadeOut, 1, u) : 1) * (q.FadeIn > 0 ? MathF.Min(1, q.Age / q.FadeIn) : 1) : (1 - u) * (1 - 0.4f * u));
            buf[o] = s; buf[o + 4] = s * (q.Tall > 0 ? q.Tall : 1); buf[o + 8] = q.Turn; buf[o + 1] = q.Vx * q.Stretch; buf[o + 5] = q.Vy * q.Stretch; buf[o + 9] = q.Vz * q.Stretch; buf[o + 2] = (q.Soft > 0 ? q.Soft : 0.6f * s) * (q.Sea ? -1 : 1); buf[o + 6] = q.Own; buf[o + 10] = q.Lit * MathF.Exp(-7 * u); buf[o + 3] = q.X; buf[o + 7] = q.Y; buf[o + 11] = q.Z;
            buf[o + 12] = q.R; buf[o + 13] = q.G; buf[o + 14] = q.B; buf[o + 15] = a; buf[o + 16] = g + row.First + (f - g) * 0.98f; buf[o + 17] = h; buf[o + 18] = heat; buf[o + 19] = row.Sheet; o += Stride; drawn++;
        }
        Hidden = m - drawn; Layers = cover / full; m = drawn; if (m > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); mm.VisibleInstanceCount = m;
    }
}
