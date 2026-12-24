using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws every Food of kind Rock: four boulders (web: js/flora_models.js), each turned and grained by its own dice; a fine shape near the camera, a coarse one far off.</summary>
public partial class RocksView : Node3D
{
    const int Shapes = 4, Stride = 20; readonly World w; readonly List<int> rock = new(); readonly MultiMesh[] near = new MultiMesh[Shapes], far = new MultiMesh[Shapes]; float[] buf = new float[4096]; int seen; bool dirty = true; Vector3 last = new(1e9f, 0, 0);
    public RocksView() { }
    public RocksView(World world) { w = world; }
    public override void _Ready()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/rock.gdshader") }; uint[] tint = { 0x696762, 0x5f5e5b, 0x716e67, 0x64625c };
        for (int k = 0; k < Shapes; k++) { var c = new Color((tint[k] >> 16 & 255) / 255f, (tint[k] >> 8 & 255) / 255f, (tint[k] & 255) / 255f).SrgbToLinear(); near[k] = Many(Boulder(k * 9 + 3, 3, c, 11), mat, true); far[k] = Many(Boulder(k * 9 + 3, 1, c, 11), mat, false); }
        Take();
    }
    MultiMesh Many(ArrayMesh m, Material mat, bool shadow) { m.SurfaceSetMaterial(0, mat); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = m, InstanceCount = 64, VisibleInstanceCount = 0 }; float H = w.Island.Half; AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-H, -10, -H), new Vector3(2 * H, 140, 2 * H)) }); return mm; }
    void Take() { for (; seen < w.Food.Count; seen++) if ((FoodKind)w.Food.Kind[seen] == FoodKind.Rock) { rock.Add(seen); dirty = true; } }
    public void Apply(List<SimEvent> events) { if (seen < w.Food.Count) Take(); foreach (var e in events) if (e.Kind is EventKind.Eat or EventKind.Crush && e.Target >= 0 && e.Target < w.Food.Count && (FoodKind)w.Food.Kind[e.Target] == FoodKind.Rock) dirty = true; }
    static float Dice(int i, uint m) => (((uint)i * m ^ 0x9e3779b9u) * 2654435761u >> 8 & 65535) / 65536f;
    public void Draw(Vector3 eye)
    {
        if (!dirty && eye.DistanceSquaredTo(last) < 16) return; dirty = false; last = eye; var f = w.Food; if (buf.Length < (rock.Count * 5 / 4 + 80) * Stride) buf = new float[(rock.Count * 3 / 2 + 80) * Stride];
        for (int k = 0; k < Shapes; k++) for (int lod = 0; lod < 2; lod++)
            {
                int n = 0; foreach (int i in rock)
                {
                    if (!f.Alive[i] || (int)(Dice(i, 7919) * Shapes) != k) continue; float s = f.Size[i]; var p = new Vector3(f.X[i], f.Y[i], f.Z[i]); if (p.DistanceTo(eye) < 12 + 16 * s != (lod == 0)) continue;
                    var b = new Basis(Vector3.Up, f.Yaw[i]).Scaled(Vector3.One * s); int o = n++ * Stride; var a = buf; a[o] = b.X.X; a[o + 1] = b.Y.X; a[o + 2] = b.Z.X; a[o + 3] = p.X; a[o + 4] = b.X.Y; a[o + 5] = b.Y.Y; a[o + 6] = b.Z.Y; a[o + 7] = p.Y; a[o + 8] = b.X.Z; a[o + 9] = b.Y.Z; a[o + 10] = b.Z.Z; a[o + 11] = p.Z;
                    float t = 0.9f + 0.2f * Dice(i, 104729); a[o + 12] = a[o + 13] = a[o + 14] = t; a[o + 15] = 1; a[o + 16] = Dice(i, 1299709); a[o + 17] = a[o + 18] = a[o + 19] = 0;
                }
                var m = lod == 0 ? near[k] : far[k]; if (n > m.InstanceCount) { m.VisibleInstanceCount = 0; m.InstanceCount = n + n / 4; } if (n > 0) RenderingServer.MultimeshSetBuffer(m.GetRid(), new ReadOnlySpan<float>(buf, 0, m.InstanceCount * Stride)); m.VisibleInstanceCount = n;
            }
    }
    /// <summary>A ball gone lumpy, then broken along a few planes; edges between the breaks stay sharp, the rest is round. Radius 1, its foot in the ground.</summary>
    static ArrayMesh Boulder(int seed, int detail, Color col, int cuts)
    {
        var r = new Rng((uint)(seed * 7919 + 13)); var N = new (Vector3 n, float d)[cuts]; for (int i = 0; i < cuts; i++) { float u = 1.5f * r.Next() - 0.45f, a = r.Next() * MathF.Tau, h = MathF.Sqrt(MathF.Max(0, 1 - u * u)); N[i] = (new Vector3(MathF.Cos(a) * h, u, MathF.Sin(a) * h), 0.6f + 0.3f * r.Next()); }
        float f0 = r.Next() * 9, f1 = r.Next() * 9, f2 = r.Next() * 9; var tri = Ball(detail); var P = tri.Select(v => { float a = v.X, b = v.Y, c = v.Z, l = 1 + 0.13f * MathF.Sin(2.1f * a + f0 + 1.3f * b) + 0.1f * MathF.Sin(2.9f * c + f1 - 1.7f * a) + 0.06f * MathF.Sin(5.3f * b + f2 + 3.1f * c); var p = v * l; foreach (var q in N) { float d = p.Dot(q.n) - q.d; if (d > 0) p -= q.n * d * 0.93f; } p += v * 0.066f * MathF.Sin(9 * a + f1) * MathF.Sin(8 * b + f2) * MathF.Sin(9 * c + f0); return new Vector3(p.X * 1.14f, 0.3f + p.Y * 0.95f, p.Z); }).ToArray();
        var F = new Vector3[P.Length / 3]; var at = new Dictionary<Vector3I, List<int>>(); Vector3I Key(Vector3 p) => new((int)MathF.Round(p.X * 500), (int)MathF.Round(p.Y * 500), (int)MathF.Round(p.Z * 500));
        for (int i = 0; i < P.Length; i += 3) { F[i / 3] = (P[i + 1] - P[i]).Cross(P[i + 2] - P[i]); for (int e = 0; e < 3; e++) { var k = Key(P[i + e]); if (!at.TryGetValue(k, out var l)) at[k] = l = new(); l.Add(i / 3); } }
        var V = new List<Vector3>(); var Q = new List<Vector3>(); var C = new List<Color>();
        for (int i = 0; i < P.Length; i += 3)
        {
            if (P[i].Y < -0.3f && P[i + 1].Y < -0.3f && P[i + 2].Y < -0.3f) continue; var me = F[i / 3].Normalized();
            foreach (int e in new[] { 0, 2, 1 }) { var p = P[i + e]; var n = Vector3.Zero; foreach (int o in at[Key(p)]) if (F[o].Normalized().Dot(me) > 0.8f) n += F[o]; float s = 0.62f + 0.38f * Math.Clamp(p.Y / 0.6f, 0, 1); V.Add(p); Q.Add(n.Normalized()); C.Add(new Color(col.R * s, col.G * s, col.B * s)); }   // the engine wants the other way round than three.js
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = V.ToArray(); arr[(int)Mesh.ArrayType.Normal] = Q.ToArray(); arr[(int)Mesh.ArrayType.Color] = C.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
    /// <summary>A ball of 20 * 4^detail triangles, wound outwards.</summary>
    static List<Vector3> Ball(int detail)
    {
        float g = (1 + MathF.Sqrt(5)) / 2; var v = new Vector3[] { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
        int[] ix = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        var t = ix.Select(i => v[i].Normalized()).ToList(); for (; detail > 0; detail--) { var u = new List<Vector3>(t.Count * 4); for (int i = 0; i < t.Count; i += 3) { Vector3 a = t[i], b = t[i + 1], c = t[i + 2], ab = (a + b).Normalized(), bc = (b + c).Normalized(), ca = (c + a).Normalized(); u.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }); } t = u; }
        return t;
    }
}
