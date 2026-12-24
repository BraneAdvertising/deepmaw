using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Woods of the islands beyond the first one: palms in one quarter of the sea, firs, red autumn woods and oaks in the others. They hang on their island, so they go with it when it is swallowed; only to look at.</summary>
public static class IsleTrees
{
    static ArrayMesh[] shapes;
    static float Hash(float x, float y) { x *= 0.1234f; y *= 0.3456f; x -= MathF.Floor(x); y -= MathF.Floor(y); float d = x * (x + 45.32f) + y * (y + 45.32f); x += d; y += d; float p = x * y; return p - MathF.Floor(p); }
    static float Noise(float x, float y) { float i = MathF.Floor(x), j = MathF.Floor(y), f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g); return Num.Lerp(Num.Lerp(Hash(i, j), Hash(i + 1, j), f), Num.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), f), g); }
    static readonly Color[] Red = { new(1.6f, 0.62f, 0.4f), new(1.8f, 0.95f, 0.45f), new(1.2f, 0.45f, 0.38f), new(1.15f, 0.95f, 0.6f) };
    /// <summary>Which woods grow at this place of the sea: 0 palms, 1 firs, 2 autumn, 3 oaks.</summary>
    public static int Look(float x, float z) => (int)MathF.Floor((MathF.Atan2(z, x) / Num.Tau + 1) % 1 * 4) & 3;
    public static void Grow(Isle o, Node3D on)
    {
        if (shapes == null) { var leaf = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/plant.gdshader") }; leaf.SetShaderParameter(Names.Of("leaves"), GD.Load<Texture2D>("res://assets/plants/leaves.png")); shapes = new[] { PlantMeshes.Palm().Mesh(), PlantMeshes.Fir(true).Mesh(), PlantMeshes.Oak(true).Mesh(), PlantMeshes.Oak(true).Mesh() }; foreach (var m in shapes) m.SurfaceSetMaterial(0, leaf); }
        int look = Look(o.X, o.Z), most = Math.Clamp((int)(o.R0 * o.R0 / 110), 300, 4200), n = 0; var r = new Rng((uint)(o.X * 13 + o.Z * 7) ^ 0x7ee5); var buf = new float[most * 20]; float top = 40; foreach (float h in o.H) top = MathF.Max(top, h);
        for (int t = 0; t < most * 6 && n < most; t++)
        {
            float x = r.Range(-1.2f, 1.2f) * o.R0, z = r.Range(-1.2f, 1.2f) * o.R0, u = o.Inland(x, z), d0 = r.Next(), size = r.Range(0.8f, 1.5f), turn = r.Range(0, Num.Tau); if (u < (look == 0 ? 16 : 30)) continue;
            float gx = (x + o.Half) / o.Cell, gz = (z + o.Half) / o.Cell; int i = (int)gx, j = (int)gz; if (i < 0 || j < 0 || i + 1 >= o.N || j + 1 >= o.N) continue; gx -= i; gz -= j; float a = o.H[j * o.N + i], b = o.H[j * o.N + i + 1], c = o.H[(j + 1) * o.N + i], d = o.H[(j + 1) * o.N + i + 1], y = gx + gz < 1 ? a + (b - a) * gx + (c - a) * gz : d + (c - d) * (1 - gx) + (b - d) * (1 - gz);
            if (o.Town && y < 15 || y > 0.55f * top || y > 260 || MathF.Abs(b - a) + MathF.Abs(c - a) > 1.1f * o.Cell) continue; float wx = x + o.X, wz = z + o.Z, wood = 0.6f * Noise(wx / 210, wz / 210) + 0.4f * Noise(wx / 47 + 7, wz / 47 + 7); bool beach = look == 0 && u < 45; if (wood < 0.46f && d0 > (beach ? 0.5f : 0.015f)) continue;
            float cs = MathF.Cos(turn) * size, sn = MathF.Sin(turn) * size; int q = n++ * 20; buf[q] = cs; buf[q + 2] = sn; buf[q + 3] = x; buf[q + 5] = size; buf[q + 7] = y - 0.2f; buf[q + 8] = -sn; buf[q + 10] = cs; buf[q + 11] = z; var tint = look == 2 ? Red[r.Int(4)] : new Color(1, 1, 1) * r.Range(0.75f, 1.1f); buf[q + 12] = tint.R; buf[q + 13] = tint.G; buf[q + 14] = tint.B; buf[q + 15] = 1; buf[q + 16] = r.Next();
        }
        if (n == 0) return; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = shapes[look], InstanceCount = n }; mm.Buffer = buf.AsSpan(0, n * 20).ToArray();
        on.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 1.4f * o.R0 + 3200 });
    }
}
