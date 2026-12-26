using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Sparks, molten drops and tracers: streaks of light that fly, fall and bounce once. No sorting: light only adds.</summary>
public partial class Sparks : MultiMeshInstance3D
{
    struct S { public float X, Glint, Y, Z, Vx, Vy, Vz, Age, Life, W, R, G, B, Power, Fall, Drag, Floor, Long; }
    const int Stride = 16; S[] p; int n, most; float[] buf; MultiMesh mm; public int Count => n; public void Empty() => n = 0;
    public Sparks() { }
    public Sparks(int capacity) { most = capacity; p = new S[capacity]; buf = new float[capacity * Stride]; }
    public override void _Ready()
    {
        Multimesh = mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Puffs.Quad(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/spark.gdshader"), RenderPriority = 2 }), InstanceCount = most, VisibleInstanceCount = 0, CustomAabb = new Aabb(new Vector3(-5000, -500, -5000), new Vector3(10000, 5000, 10000)) /* as in Herd.cs */ };
        CustomAabb = Herd.Wide; CastShadow = ShadowCastingSetting.Off;
    }
    /// <summary>width: half width in metres; stretch: seconds of movement the streak shows; floor: height it bounces on.</summary>
    public void Add(Vector3 at, Vector3 v, float life, float width, Color c, float power, float fall = 9.8f, float drag = 0.4f, float floor = -1e9f, float stretch = 0.03f, float glint = 0 /* glass: keeps its colour and flashes so many times a second */)
    { if (n < most) p[n++] = new S { Glint = glint, X = at.X, Y = at.Y, Z = at.Z, Vx = v.X, Vy = v.Y, Vz = v.Z, Life = life, W = width, R = c.R, G = c.G, B = c.B, Power = power, Fall = fall, Drag = drag, Floor = floor, Long = stretch }; }
    public void Draw(float dt)
    {
        int o = 0;
        for (int i = 0; i < n; i++)
        {
            ref var q = ref p[i]; q.Age += dt; if (q.Age >= q.Life) { p[i--] = p[--n]; continue; }
            float k = MathF.Exp(-q.Drag * dt); q.Vx *= k; q.Vz *= k; q.Vy = q.Vy * k - q.Fall * dt; q.X += q.Vx * dt; q.Y += q.Vy * dt; q.Z += q.Vz * dt; if (q.Y < q.Floor && q.Vy < 0) { q.Y = q.Floor; q.Vy *= -0.35f; q.Vx *= 0.5f; q.Vz *= 0.5f; }
            float u = q.Age / q.Life, cool = 1 - u, shine = 1; if (q.Glint > 0) { float w = MathF.Sin(q.Age * q.Glint + i * 1.7f); shine = 0.06f + w * w * w * w; cool = u > 0.8f ? (1 - u) * 5 : 1; } buf[o] = q.W * (0.55f + 0.45f * cool); buf[o + 4] = q.Power * cool * cool * shine; buf[o + 8] = 0; buf[o + 1] = q.Vx * q.Long; buf[o + 5] = q.Vy * q.Long; buf[o + 9] = q.Vz * q.Long; buf[o + 2] = buf[o + 6] = buf[o + 10] = 0; buf[o + 3] = q.X; buf[o + 7] = q.Y; buf[o + 11] = q.Z;
            buf[o + 12] = q.R; buf[o + 13] = q.G * (0.35f + 0.65f * cool); buf[o + 14] = q.B * cool; buf[o + 15] = 1; o += Stride;
        }
        if (n > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); mm.VisibleInstanceCount = n;
    }
}

/// <summary>Small solid pieces that fly, bounce, lie for a moment and sink away. The large pieces of houses belong to the city.</summary>
public partial class Chunks : MultiMeshInstance3D
{
    struct C { public Vector3 P, V, Axis; public float Age, Life, Size, Angle, Spin, Heat, Floor, Flat, Metal, Long; public Color Tint; public int Seed; public bool Breaks, Lies; public Basis Turned; }
    const int Stride = 20; C[] p; int n, most; float[] buf; MultiMesh mm; public int Count => n; public void Empty() => n = 0;
    public Chunks() { }
    public Chunks(int capacity) { most = capacity; p = new C[capacity]; buf = new float[capacity * Stride]; }
    public override void _Ready()
    {
        Multimesh = mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Shape(new ShaderMaterial { Shader = HouseView.Seen("fx/chunk") }), InstanceCount = most, VisibleInstanceCount = 0, CustomAabb = new Aabb(new Vector3(-5000, -500, -5000), new Vector3(10000, 5000, 10000)) /* as in Herd.cs */ };
        CustomAabb = Herd.Wide;
    }
    /// <summary>A broken block: a cube whose corners are knocked in, with flat faces.</summary>
    public static ArrayMesh Shape(Material m)
    {
        var r = new Rng(11); var v = new Vector3[8]; for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f) * r.Range(0.62f, 1.12f) + new Vector3(r.Range(-0.12f, 0.12f), r.Range(-0.12f, 0.12f), r.Range(-0.12f, 0.12f));
        int[][] f = { new[] { 0, 1, 3, 2 }, new[] { 5, 4, 6, 7 }, new[] { 4, 0, 2, 6 }, new[] { 1, 5, 7, 3 }, new[] { 2, 3, 7, 6 }, new[] { 4, 5, 1, 0 } }; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetSmoothGroup(uint.MaxValue);
        foreach (var q in f) foreach (var t in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 3 } }) { Vector3 a = v[q[t[0]]], c = v[q[t[1]]], d = v[q[t[2]]]; if ((c - a).Cross(d - a).Dot(a + c + d) > 0) (c, d) = (d, c); st.AddVertex(a); st.AddVertex(c); st.AddVertex(d); }   // clockwise seen from outside
        st.GenerateNormals(); st.SetMaterial(m); return st.Commit();
    }
    public void Add(Vector3 at, Vector3 v, float size, Color tint, float life, float floor, float heat = 0, float metal = 0, float flat = 1, bool breaks = false, float longer = 1 /* a splinter: so many times as long as thick */)
    { if (n < most) { var r = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f).Normalized(); p[n++] = new C { P = at, V = v, Axis = r.LengthSquared() < 0.5f ? Vector3.Up : r, Size = size, Tint = tint, Life = life, Floor = floor, Heat = heat, Metal = metal, Flat = flat, Long = longer, Breaks = breaks, Spin = (GD.Randf() - 0.5f) * 14 / (1 + 2.5f * size) /* a heavy one turns slowly */, Angle = GD.Randf() * 6, Seed = n }; } }
    static Basis Pose(in C q) { var b = new Basis(q.Axis, q.Angle).Scaled(new Vector3(q.Size, q.Size, q.Size)); return q.Flat != 1 || q.Long != 1 ? b * Basis.FromScale(new Vector3(1, q.Flat, q.Long)) : b; }
    /// <summary>A heavy piece has struck the ground: where, how fast it was, how large, its colour. The piece itself goes on, smaller.</summary>
    public Action<Vector3, Vector3, float, Color> Broke; readonly System.Collections.Generic.List<(Vector3 At, Vector3 V, float Size, Color C)> broken = new(16);
    public void Draw(float dt)
    {
        int o = 0; foreach (var q in broken) Broke?.Invoke(q.At, q.V, q.Size, q.C); broken.Clear();
        for (int i = 0; i < n; i++)
        {
            ref var q = ref p[i]; q.Age += dt; if (q.Age >= q.Life) { p[i--] = p[--n]; continue; } q.Heat = q.Heat < 0.002f ? 0 : q.Heat * MathF.Exp(-0.9f * dt); float h = q.Floor + 0.3f * q.Size; if (!q.Lies) { q.V.Y -= 9.8f * dt; q.P += q.V * dt; q.Angle += q.Spin * dt; }
            if (!q.Lies && q.P.Y < h) { q.P.Y = h; if (q.Breaks) { q.Breaks = false; if (q.V.Y < -5) { broken.Add((q.P, q.V, q.Size, q.Tint)); q.Size *= 0.72f; } } if (q.V.Y < -1.2f) { q.V = new Vector3(q.V.X * 0.55f, -q.V.Y * 0.28f, q.V.Z * 0.55f); q.Spin *= 0.6f; } else { q.V = Vector3.Zero; q.Spin = 0; q.Lies = true; q.Turned = Pose(q); /* from now on nothing about it changes until it sinks */ } }
            float gone = Num.Smooth(0.8f, 1, q.Age / q.Life); var b = q.Lies ? q.Turned : Pose(q); var at = q.P - new Vector3(0, gone * q.Size * 1.2f, 0);
            buf[o] = b.X.X; buf[o + 1] = b.Y.X; buf[o + 2] = b.Z.X; buf[o + 3] = at.X; buf[o + 4] = b.X.Y; buf[o + 5] = b.Y.Y; buf[o + 6] = b.Z.Y; buf[o + 7] = at.Y; buf[o + 8] = b.X.Z; buf[o + 9] = b.Y.Z; buf[o + 10] = b.Z.Z; buf[o + 11] = at.Z;
            buf[o + 12] = q.Tint.R; buf[o + 13] = q.Tint.G; buf[o + 14] = q.Tint.B; buf[o + 15] = 1; buf[o + 16] = q.Heat; buf[o + 17] = q.Seed & 63; buf[o + 18] = q.Metal; buf[o + 19] = 0; o += Stride;
        }
        if (n > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); mm.VisibleInstanceCount = n;
    }
}
