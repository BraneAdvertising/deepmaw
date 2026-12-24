using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>What the soldiers bring along (core/Story/Garrison.cs): the fire of their rifles, what they have noticed, and in chapter 5 the roadblocks, whose pieces fly apart when they break, and the red line on the ground.</summary>
public partial class CordonView : Node3D
{
    struct Piece { public int Block, Slot; public MultiMesh Mesh; public Transform3D At; public Vector3 V, Spin; public bool Flies, Rests; }
    readonly World w; readonly Garrison army; readonly Cordon ring; TraceView shots; readonly List<Piece> pieces = new(); readonly Label3D[] mark = new Label3D[14]; readonly List<(Label3D Text, Node3D Lamp)>[] signs; StandardMaterial3D line; float t; bool[] broken; readonly RandomNumberGenerator rnd = new() { Seed = 4 };
    public CordonView() { } public CordonView(World world, Garrison g) { w = world; army = g; ring = g as Cordon; signs = new List<(Label3D, Node3D)>[ring?.Blocks.Count ?? 0]; broken = new bool[signs.Length]; }
    float Ground(float x, float z) => MathF.Max(0, w.Island.HeightAt(x, z));
    public override void _Ready()
    {
        AddChild(shots = new TraceView(new Color(3, 2.3f, 1.2f), 0.06f)); for (int i = 0; i < mark.Length; i++) AddChild(mark[i] = new Label3D { Text = "?", Font = Ui.UiStyle.Font(900), FontSize = 96, PixelSize = 0.007f, OutlineSize = 18, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Position = new(0, -500, 0) }); if (ring == null) return;
        var parts = new List<(string Name, float X, float Y, float Z, float Yaw)>(); void Bags(string set, float x, float z, float yaw) { for (int i = 0; i < 3; i++) { float c = (i - 1) * 3.5f, d = i == 1 ? 0 : 0.18f, s = yaw == 0 ? 1 : -1; parts.Add((set + i, x + s * c, 0, z + s * d, yaw)); } }
        Bags("bagsA", -4.2f, -1.6f, 0); Bags("bagsB", 4.2f, 2.2f, MathF.PI); parts.Add(("post", 9.6f, 0, -4.8f, 0)); parts.Add(("boom", 9.6f, 1, -4.8f, 0)); parts.Add(("jersey", -9.4f, 0, -4.5f, 0.15f)); parts.Add(("jersey", 9.4f, 0, 4.6f, -0.12f)); parts.Add(("floodlight", -10.6f, 0, 3.4f, MathF.PI)); parts.Add(("signpost", 6.2f, 0, -6.4f, 0));
        var models = ShoreView.Models("res://assets/story/army.glb"); var paint = ShoreView.Paint(0.9f); var all = new Aabb(new(-2000, -50, -2000), new(4000, 200, 4000)); foreach (var (name, x, y, z, yaw) in parts)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = models[name], InstanceCount = ring.Blocks.Count * 3 }; AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = paint, CustomAabb = all, VisibilityRangeEnd = 420 }); int n = 0;
            foreach (var b in ring.Blocks) { bool wide = MathF.Abs(b.X) < 4 && MathF.Abs(b.IntoZ) > 0.5f; foreach (float off in wide && name.StartsWith("bags") || wide && name == "jersey" ? new[] { 0f, name[^1] == 'y' ? 9 * MathF.Sign(x) : 13f, name[^1] == 'y' ? 5 * MathF.Sign(x) : -13f } : new[] { 0f }) { var p = b.At(x + off, z); var at = new Transform3D(new Basis(Vector3.Up, b.Yaw + yaw), new Vector3(p.X, Ground(p.X, p.Z) + y, p.Z)); mm.SetInstanceTransform(n, at); pieces.Add(new Piece { Block = b.No, Mesh = mm, Slot = n++, At = at }); } } mm.VisibleInstanceCount = n;
        }
        for (int i = 0; i < ring.Blocks.Count; i++)
        {
            var b = ring.Blocks[i]; signs[i] = new(); foreach (int side in new[] { 1, -1 }) { var p = b.At(6.2f, -6.4f + 0.09f * side); var l = new Label3D { Text = "MILITARY CHECKPOINT\nNO ENTRY", Font = Ui.UiStyle.Font(900), FontSize = 64, PixelSize = 0.0024f, OutlineSize = 0, Modulate = new(0.62f, 0.07f, 0.05f), Position = new(p.X, Ground(p.X, p.Z) + 1.55f, p.Z), Rotation = new(0, b.Yaw + (side > 0 ? 0 : MathF.PI), 0), DoubleSided = false, Shaded = true, VisibilityRangeEnd = 90 }; AddChild(l); signs[i].Add((l, null)); }
            var q = b.At(6.2f, -6.4f); var board = new MeshInstance3D { Mesh = new BoxMesh { Size = new(2.2f, 1.1f, 0.1f) }, Position = new(q.X, Ground(q.X, q.Z) + 1.55f, q.Z), Rotation = new(0, b.Yaw, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.86f, 0.84f, 0.76f), Roughness = 0.6f }, VisibilityRangeEnd = 300 }; AddChild(board); signs[i].Add((null, board));
        }
        /* the quarantine line, a painted light that follows the ground */
        var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.Triangles); const int N = 420; for (int i = 0; i <= N; i++) foreach (float r in new[] { Cordon.Radius - 0.6f, Cordon.Radius + 0.6f }) { float a = i * MathF.Tau / N, x = ring.Cx + MathF.Sin(a) * r, z = ring.Cz + MathF.Cos(a) * r; s.SetNormal(Vector3.Up); s.AddVertex(new(x, Ground(x, z) + 0.14f, z)); }
        for (int i = 0; i < N; i++) { int k = 2 * i; foreach (int j in new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }) s.AddIndex(j); } AddChild(new MeshInstance3D { Mesh = s.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = line = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoColor = new(1, 0.16f, 0.1f, 0.5f) } });
    }
    /// <summary>After each step of the world.</summary>
    public void Apply() { foreach (var b in army.Bangs) shots.Add(b); }
    public void Draw(Vector3 eye, float dt)
    {
        t += dt; shots.Draw(dt); int n = 0; foreach (var q in army.Troops) { if (q.Food < 0 || q.Aware < 0.3f || n == mark.Length || !w.Food.Alive[q.Food]) continue; var at = new Vector3(q.X, w.Food.Y[q.Food] + 2.45f, q.Z); if (at.DistanceTo(eye) > 90) continue; mark[n].Position = at; mark[n].Text = q.Sees ? "!" : "?"; mark[n++].Modulate = q.Sees ? new(1, 0.3f, 0.22f) : new(1, 0.83f, 0.25f); } for (; n < mark.Length; n++) mark[n].Position = new(0, -500, 0);
        if (ring == null) return; line.AlbedoColor = new(1, 0.16f, 0.1f, ring.Out ? 0.12f : 0.42f + 0.14f * MathF.Sin(3 * t));
        for (int i = 0; i < broken.Length; i++) if (!broken[i] && ring.Blocks[i].Broken)
            {
                broken[i] = true; var b = ring.Blocks[i]; foreach (var (l, m) in signs[i]) { if (l != null) l.Visible = false; if (m != null) m.Visible = false; }
                for (int k = 0; k < pieces.Count; k++) { var p = pieces[k]; if (p.Block != i) continue; float dx = p.At.Origin.X - b.FromX, dz = p.At.Origin.Z - b.FromZ, d = MathF.Sqrt(dx * dx + dz * dz) + 1, f = b.Force + rnd.RandfRange(0, 6); p.V = new(dx / d * f + rnd.RandfRange(-2, 2), rnd.RandfRange(4, 9), dz / d * f + rnd.RandfRange(-2, 2)); p.Spin = new(rnd.RandfRange(-4, 4), rnd.RandfRange(-2, 2), rnd.RandfRange(-4, 4)); p.Flies = true; pieces[k] = p; }
            }
        for (int k = 0; k < pieces.Count; k++)
        {
            var p = pieces[k]; if (!p.Flies || p.Rests) continue; p.V.Y -= 20 * dt; var o = p.At.Origin + p.V * dt; float g = Ground(o.X, o.Z), l = p.Spin.Length(); if (l > 0.01f) p.At.Basis = new Basis(p.Spin / l, l * dt) * p.At.Basis;
            if (o.Y < g + 0.1f) { o.Y = g + 0.1f; p.V = new(p.V.X * 0.45f, MathF.Abs(p.V.Y) > 4 ? -0.25f * p.V.Y : 0, p.V.Z * 0.45f); p.Spin *= 0.45f; if (p.V.Length() < 0.5f) p.Rests = true; } p.At.Origin = o; p.Mesh.SetInstanceTransform(p.Slot, p.At); pieces[k] = p;
        }
    }
}
