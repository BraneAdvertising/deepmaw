using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The living lights of deep water: jellyfish that drift in the dark round the lens, one draw call. Each belongs to a cell of the sea and follows from its number and the clock, so they stand still in the world and nothing is remembered.
/// They come where no sunlight comes: below some 45 m by day, much higher at night. Only a picture; nobody eats them.</summary>
public partial class GlowView : Node3D
{
    const int Most = 130; float Cell = 15; readonly Island isle; MultiMeshInstance3D node; readonly float[] data = new float[Most * 16]; int warm;
    public int Shown { get; private set; }
    public GlowView() { }
    public GlowView(Island island) { isle = island; }
    public override void _ExitTree() { Look.Lure = default; Look.LurePower = 0; }
    public override void _Ready()
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/jelly.gdshader"), RenderPriority = 111 };
        AddChild(node = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Bell(), InstanceCount = Most, VisibleInstanceCount = 1 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-40000, -900, -40000, 80000, 1000, 80000) }); for (int i = 0; i < 2; i++) { haloMat[i] = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/halo.gdshader"), RenderPriority = 112 }; AddChild(halo[i] = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = haloMat[i], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, -390, 0) }); AddChild(lamp[i] = new OmniLight3D { LightColor = new Color(0.35f, 0.9f, 1), OmniAttenuation = 1.1f, LightSpecular = 0.4f, Visible = false }); }
        node.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));
    }
    readonly MeshInstance3D[] halo = new MeshInstance3D[2]; readonly ShaderMaterial[] haloMat = new ShaderMaterial[2]; readonly OmniLight3D[] lamp = new OmniLight3D[2];
    /// <summary>A lure in the dark (which 0: DEEPMAW's own, 1: the nightgape's): the water glows round it and it lights what is near. It is off by day near the surface.</summary>
    public void Lure(int which, Vector3? tip, float r, float level, float day)
    {
        float dark = tip is { } p ? Num.Smooth(Num.Lerp(1, 16, day), Num.Lerp(6, 60, day), (level - p.Y) / UnderWater.Big(r)) : 0; if (which == 0) { if (tip is { } q) dark = MathF.Max(dark, 0.6f * Num.Smooth(0.6f * r, 2.2f * r, level - q.Y)); /* the hero's own is seen as soon as it is well under */ Look.Lure = tip is { } u ? new Vector4(u.X, u.Y, u.Z, 6 * r) : default; Look.LurePower = dark; } bool on = dark > 0.01f; var h = halo[which]; var l = lamp[which]; if (h.Visible != on && warm >= 3) h.Visible = l.Visible = on; if (!on) return; h.Position = l.Position = tip.Value; h.Scale = Vector3.One * 5 * r; haloMat[which].SetShaderParameter(Names.Of("power"), dark); l.OmniRange = 11 * r; l.LightEnergy = 9 * dark;
    }
    static float Lot(int x, int y, int z, int k) { uint n = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ k * 961748927) * 1597334677u; n ^= n >> 15; n *= 3812015801u; n ^= n >> 14; return (n & 65535) / 65536f; }
    /// <summary>day: 1 at noon, 0 at night.</summary>
    public void Follow(Vector3 eye, float level, float time, float day, float r = 1)
    {
        float big = UnderWater.Big(r); big = MathF.Pow(2, MathF.Floor(MathF.Log2(big) + 0.01f)); Cell = 15 * big;   // in steps, or all of them would slide while it grows
        if (warm < 3) { warm++; return; } float from = Num.Lerp(12, 42, day) * big; bool on = eye.Y < level && level - eye.Y > from - 30 * big; if (!on) { if (node.Visible) node.Visible = false; Shown = 0; return; }
        int n = 0, cx = (int)MathF.Floor(eye.X / Cell), cy = (int)MathF.Floor(eye.Y / Cell), cz = (int)MathF.Floor(eye.Z / Cell); for (int y = cy - 2; y <= cy + 2; y++) for (int z = cz - 4; z <= cz + 4; z++) for (int x = cx - 4; x <= cx + 4 && n < Most; x++)
                {
                    float deep = -(y + 0.5f) * Cell, much = 0.45f * Num.Smooth(from, from + 45 * big, deep); float lot = Lot(x, y, z, 1); if (lot >= much) continue; float q = Lot(x, y, z, 2), s = (0.22f + 0.75f * MathF.Pow(Lot(x, y, z, 3), 4)) * big, t = time * 0.05f + q * 40;
                    var p = new Vector3((x + 0.15f + 0.7f * Lot(x, y, z, 4) + 0.12f * MathF.Sin(t)) * Cell, (y + 0.15f + 0.7f * Lot(x, y, z, 5) + 0.10f * MathF.Sin(1.7f * t)) * Cell, (z + 0.15f + 0.7f * Lot(x, y, z, 6) + 0.12f * MathF.Cos(0.8f * t)) * Cell); float d = p.DistanceTo(eye), show = Num.Smooth(3.6f * Cell, 2.6f * Cell, d) * MathF.Min(1, (much - lot) * 20); if (show < 0.01f || p.Y < isle.HeightAt(p.X, p.Z) + 4 * s || p.Y > -3) continue;
                    var b = new Basis(new Vector3(MathF.Sin(q * 50), 0, MathF.Cos(q * 50)), 0.25f + 0.25f * MathF.Sin(t * 1.3f)).Scaled(Vector3.One * s); int o = n++ * 16; data[o] = b.X.X; data[o + 1] = b.Y.X; data[o + 2] = b.Z.X; data[o + 3] = p.X; data[o + 4] = b.X.Y; data[o + 5] = b.Y.Y; data[o + 6] = b.Z.Y; data[o + 7] = p.Y; data[o + 8] = b.X.Z; data[o + 9] = b.Y.Z; data[o + 10] = b.Z.Z; data[o + 11] = p.Z; data[o + 12] = Lot(x, y, z, 7); data[o + 13] = q; data[o + 14] = show; data[o + 15] = 0;
                }
        Shown = n; node.Visible = n > 0; node.Multimesh.VisibleInstanceCount = n; if (n > 0) RenderingServer.MultimeshSetBuffer(node.Multimesh.GetRid(), data);
    }
    static ArrayMesh Bell()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int A = 20, R = 7; void P(int r, int a) { float t = r / (float)R * MathF.PI * 0.5f, th = a * Num.Tau / A, s = MathF.Sin(t), frill = r == R ? 1 + 0.05f * MathF.Cos(a * MathF.PI) : 1; var p = new Vector3(MathF.Cos(th) * s * frill, MathF.Cos(t) * 0.8f, MathF.Sin(th) * s * frill); st.SetNormal(p.Normalized()); st.AddVertex(p); }
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { P(r, a); P(r + 1, a); P(r + 1, a + 1); P(r, a); P(r + 1, a + 1); P(r, a + 1); }
        for (int k = 0; k < 14; k++) { bool thick = k >= 10; float th = k * 2.4f, d = thick ? 0.22f : 0.92f, w = thick ? 0.10f : 0.016f, len = thick ? 2.4f : 4.2f; var o = new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d); var side = new Vector3(-MathF.Sin(th), 0, MathF.Cos(th)); const int S = 9; void Q(int s, float e) { float t = s / (float)S; st.SetNormal(new Vector3(MathF.Cos(th), 0, MathF.Sin(th))); st.AddVertex(o * (1 - 0.3f * t) + new Vector3(0, -0.001f - len * t, 0) + side * (e * w * (1 - 0.8f * t))); } for (int s = 0; s < S; s++) { Q(s, -1); Q(s + 1, -1); Q(s + 1, 1); Q(s, -1); Q(s + 1, 1); Q(s, 1); } }
        return st.Commit();
    }
}
