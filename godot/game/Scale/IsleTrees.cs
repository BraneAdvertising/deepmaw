using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Woods of the islands beyond the first one: palms in one quarter of the sea, firs, red autumn woods and oaks in the others. They hang on their island, so they go with it when it is swallowed; only to look at.</summary>
public static class IsleTrees
{
    /// <summary>Group of all of them: never drawn beyond their range, and gone when the hero is very large.</summary>
    public static readonly StringName Woods = "isle_woods";
    static ArrayMesh[] shapes, specks;
    /// <summary>The light mesh that stands for a tree of these woods far off.</summary>
    public static Mesh SpeckOf(float x, float z) => specks[Look(x, z)];
    public static Mesh FineOf(float x, float z) => shapes[Look(x, z)];
    static float Hash(float x, float y) { x *= 0.1234f; y *= 0.3456f; x -= MathF.Floor(x); y -= MathF.Floor(y); float d = x * (x + 45.32f) + y * (y + 45.32f); x += d; y += d; float p = x * y; return p - MathF.Floor(p); }
    static float Noise(float x, float y) { float i = MathF.Floor(x), j = MathF.Floor(y), f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g); return Num.Lerp(Num.Lerp(Hash(i, j), Hash(i + 1, j), f), Num.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), f), g); }
    static readonly Color[] Red = { new(1.6f, 0.62f, 0.4f), new(1.8f, 0.95f, 0.45f), new(1.2f, 0.45f, 0.38f), new(1.15f, 0.95f, 0.6f) };
    /// <summary>Which woods grow at this place of the sea: 0 palms, 1 firs, 2 autumn, 3 oaks.</summary>
    public static int Look(float x, float z) => (int)MathF.Floor((MathF.Atan2(z, x) / Num.Tau + 1) % 1 * 4) & 3;
    static void Shapes()
    {
        if (shapes == null) { var leaf = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/plant.gdshader") }; leaf.SetShaderParameter(Names.Of("leaves"), GD.Load<Texture2D>("res://assets/plants/leaves.png")); shapes = new[] { PlantMeshes.Palm().Mesh(), PlantMeshes.Fir(true).Mesh(), PlantMeshes.Oak(true).Mesh(), PlantMeshes.Oak(true).Mesh() }; specks = new[] { PlantMeshes.Speck(4).Mesh(), PlantMeshes.Speck(0).Mesh(), PlantMeshes.Speck(1).Mesh(), PlantMeshes.Speck(1).Mesh() }; foreach (var m in shapes) m.SurfaceSetMaterial(0, leaf); foreach (var m in specks) m.SurfaceSetMaterial(0, leaf); }
    }
    public static MultiMeshInstance3D Grow(Isle o, Node3D on)
    {
        Shapes();
        int look = Look(o.X, o.Z), most = Math.Clamp((int)(o.R0 * o.R0 / 110), 300, 4200), n = 0, wild = most; most += o.Plan == null ? 0 : 26 * 40; var r = new Rng((uint)(o.X * 13 + o.Z * 7) ^ 0x7ee5); var buf = new float[most * 20]; float top = 40; foreach (float h in o.H) top = MathF.Max(top, h);
        for (int t = 0; t < wild * 6 && n < wild; t++)
        {
            float x = r.Range(-1.2f, 1.2f) * o.R0, z = r.Range(-1.2f, 1.2f) * o.R0, u = o.Inland(x, z), d0 = r.Next(), size = r.Range(0.8f, 1.5f), turn = r.Range(0, Num.Tau); if (u < (look == 0 ? 16 : 30)) continue;
            float gx = (x + o.Half) / o.Cell, gz = (z + o.Half) / o.Cell; int i = (int)gx, j = (int)gz; if (i < 0 || j < 0 || i + 1 >= o.N || j + 1 >= o.N) continue; gx -= i; gz -= j; float a = o.H[j * o.N + i], b = o.H[j * o.N + i + 1], c = o.H[(j + 1) * o.N + i], d = o.H[(j + 1) * o.N + i + 1], y = gx + gz < 1 ? a + (b - a) * gx + (c - a) * gz : d + (c - d) * (1 - gx) + (b - d) * (1 - gz);
            if (o.Town && y < 15 || o.Plan != null && o.Plan.Of(x, z) != FarPlan.Empty || y > 0.55f * top || y > 260 || MathF.Abs(b - a) + MathF.Abs(c - a) > 1.1f * o.Cell) continue; float wx = x + o.X, wz = z + o.Z, wood = 0.6f * Noise(wx / 210, wz / 210) + 0.4f * Noise(wx / 47 + 7, wz / 47 + 7); bool beach = look == 0 && u < 45; if (wood < 0.46f && d0 > (beach ? 0.5f : 0.015f)) continue;
            float cs = MathF.Cos(turn) * size, sn = MathF.Sin(turn) * size; int q = n++ * 20; buf[q] = cs; buf[q + 2] = sn; buf[q + 3] = x; buf[q + 5] = size; buf[q + 7] = y - 0.2f; buf[q + 8] = -sn; buf[q + 10] = cs; buf[q + 11] = z; var tint = look == 2 ? Red[r.Int(4)] : new Color(1, 1, 1) * r.Range(0.75f, 1.1f); buf[q + 12] = tint.R; buf[q + 13] = tint.G; buf[q + 14] = tint.B; buf[q + 15] = 1; buf[q + 16] = r.Next();
        }
        // the parks and the beds of the squares are planted by hand: a fixed number of trees each
        if (o.Plan is { } plan) for (int ck = 0; ck < plan.N; ck++) for (int ci = 0; ci < plan.N; ci++)
        {
            byte cell = plan.At(ci, ck); if (cell != FarPlan.Park && cell != FarPlan.Square) continue; for (int t = 0; t < (cell == FarPlan.Park ? 26 : 4) && n < most; t++)
            {
                float lx = cell == FarPlan.Square ? ((t & 1) == 0 ? 20 : -20) : r.Range(-24, 24), lz = cell == FarPlan.Square ? ((t & 2) == 0 ? 20 : -20) : r.Range(-24, 24), size = r.Range(0.65f, 1.05f), turn = r.Range(0, Num.Tau); if (cell == FarPlan.Park && (MathF.Abs(MathF.Abs(lx) - MathF.Abs(lz)) < 3.4f || MathF.Abs(MathF.Sqrt(lx * lx + lz * lz) - 11) < 2.4f)) continue; float x = ci * FarPlan.Pitch - o.R0 + lx, z = ck * FarPlan.Pitch - o.R0 + lz;
                float gx = (x + o.Half) / o.Cell, gz = (z + o.Half) / o.Cell; int i = (int)gx, j = (int)gz; if (i < 0 || j < 0 || i + 1 >= o.N || j + 1 >= o.N) continue; gx -= i; gz -= j; float a = o.H[j * o.N + i], b = o.H[j * o.N + i + 1], c = o.H[(j + 1) * o.N + i], d = o.H[(j + 1) * o.N + i + 1], y = gx + gz < 1 ? a + (b - a) * gx + (c - a) * gz : d + (c - d) * (1 - gx) + (b - d) * (1 - gz);
                float cs = MathF.Cos(turn) * size, sn = MathF.Sin(turn) * size; int q = n++ * 20; buf[q] = cs; buf[q + 2] = sn; buf[q + 3] = x; buf[q + 5] = size; buf[q + 7] = y - 0.2f; buf[q + 8] = -sn; buf[q + 10] = cs; buf[q + 11] = z; var tint = new Color(1, 1, 1) * r.Range(0.75f, 1.1f); buf[q + 12] = tint.R; buf[q + 13] = tint.G; buf[q + 14] = tint.B; buf[q + 15] = 1; buf[q + 16] = r.Next();
            }
        }
        if (n == 0) return null; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = shapes[look], InstanceCount = n }; mm.Buffer = buf.AsSpan(0, n * 20).ToArray();
        var node = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 1.4f * o.R0 + 3200 }; node.AddToGroup(Woods); on.AddChild(node); GC.KeepAlive(mm); /* its last use was the call that gives it to the node: the collector freed it within that call now and then ("Handle is not initialized", tools/port/hammer_net.sh) */ return node;
    }

    /// <summary>The trees of one islet: which places of a picture's list are its, and where they stood.</summary>
    public sealed class Grove { public MultiMeshInstance3D Of; public int First; public Transform3D[] Stood; }
    /// <summary>A few trees for every islet of one square of the sea: a clump off the middle, bare ground round it. up(cos, sin, q): height of an islet of size 1 as it is drawn.</summary>
    public static MultiMeshInstance3D Clumps(Isles isles, List<int> of, Vector3 mid, float reach, Func<float, float, float, float> up, Dictionary<int, Grove> groves)
    {
        Shapes(); var at = new List<Transform3D>(); var tints = new List<Color>(); var dice = new List<float>(); var node = new MultiMeshInstance3D { Position = mid, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = reach }; int look = Look(mid.X, mid.Z);
        foreach (int k in of)
        {
            var q = isles.Islets[k]; if (q.Unit > 1 || q.Size < 9 || isles.Herds?.Chain.Contains(k) == true || !isles.There(q.Food)) continue; var r = new Rng((uint)k * 7919 ^ 0x15e7); bool sparse = r.Chance(0.15f);   // some carry a few lone trees only
            int most = Math.Clamp((int)(q.Size * q.Size / 120), 4, 90), first = at.Count; float yaw = Isles.IsletYaw(k), cy = MathF.Cos(yaw), sy = MathF.Sin(yaw), off = r.Range(0.05f, 0.3f), oa = r.Range(0, Num.Tau), ox = MathF.Cos(oa) * off, oz = MathF.Sin(oa) * off, wide = sparse ? 0.8f : r.Range(0.35f, 0.6f), tall = Math.Clamp(q.Size / 34, 0.42f, 1.15f);
            if (sparse) most = 3 + r.Int(4); for (int n = 0; n < most; n++)
            {
                float a = r.Range(0, Num.Tau), d = MathF.Sqrt(r.Next()) * wide, x = ox + MathF.Cos(a) * d, z = oz + MathF.Sin(a) * d, p = MathF.Sqrt(x * x + z * z) + 1e-5f, c = x / p, s = z / p; p /= Isles.IsletRim(c, s); if (p > 0.8f) continue; float y = up(c, s, p) * q.Size, size = tall * r.Range(0.65f, 1.25f), turn = r.Range(0, Num.Tau);
                at.Add(new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * size), new Vector3(q.X + (cy * x + sy * z) * q.Size, y - 0.03f * q.Size * 0.3f - 0.15f, q.Z + (cy * z - sy * x) * q.Size) - mid)); tints.Add(look == 2 ? Red[r.Int(4)] : new Color(1, 1, 1) * r.Range(0.75f, 1.1f)); dice.Add(r.Next());
            }
            if (q.Food >= 0 && at.Count > first) groves[q.Food] = new Grove { Of = node, First = first, Stood = at.GetRange(first, at.Count - first).ToArray() };
        }
        if (at.Count == 0) { node.Free(); return null; } var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = shapes[look], InstanceCount = at.Count };
        var buf = new float[at.Count * 20]; for (int i = 0; i < at.Count; i++) { var (b, o) = (at[i].Basis, at[i].Origin); int e = i * 20; buf[e] = b.X.X; buf[e + 1] = b.Y.X; buf[e + 2] = b.Z.X; buf[e + 3] = o.X; buf[e + 4] = b.X.Y; buf[e + 5] = b.Y.Y; buf[e + 6] = b.Z.Y; buf[e + 7] = o.Y; buf[e + 8] = b.X.Z; buf[e + 9] = b.Y.Z; buf[e + 10] = b.Z.Z; buf[e + 11] = o.Z; buf[e + 12] = tints[i].R; buf[e + 13] = tints[i].G; buf[e + 14] = tints[i].B; buf[e + 15] = 1; buf[e + 16] = dice[i]; } mm.Buffer = buf;
        node.AddToGroup(Woods); node.Multimesh = mm; return node;
    }
}
