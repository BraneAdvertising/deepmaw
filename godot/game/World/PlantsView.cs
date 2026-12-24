using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws every Food of kind Tree: firs on the hills, oaks, birches and bushes below; a full shape near the camera, a light one far off, one draw call each. What is crushed falls away from the foot that crushed it; what a body pushed over (Food.Felled) lies there until it is eaten. The rocks hang on it too (RocksView).
/// Also the standing grass, which the picture card places by itself.</summary>
public partial class PlantsView : Node3D
{
    readonly World w; readonly List<int> tree = new(); readonly List<byte> sort = new(); readonly Herd[] herd = new Herd[4]; readonly MultiMesh[] down = new MultiMesh[4]; readonly float[] tall = { 10.4f, 7.3f, 4.3f, 1.3f }; float[] buf = new float[1 << 14];
    readonly List<(int i, int k, float t, float dx, float dz, bool stays)> falling = new(); readonly HashSet<int> busy = new(); RocksView rocks; LeafFall leaves; Blown blown; static readonly Color[] Lost = { new(0.10f, 0.17f, 0.09f), new(0.24f, 0.33f, 0.11f), new(0.42f, 0.46f, 0.17f), new(0.20f, 0.30f, 0.11f) }; ShaderMaterial leaf; readonly ShaderMaterial[] grass = new ShaderMaterial[2];
    int seen;
    void Shed(int i, int k, float dx, float dz) { float h = ScaleOf(i, k) * tall[k]; leaves.Shed(new Vector3(w.Food.X[i], w.Food.Y[i], w.Food.Z[i]), h, dx, dz, k == 3 ? 0 : 0.9f * MathF.Sqrt(h / 7), Lost[k]); }
    public PlantsView() { }
    public PlantsView(World world) { w = world; }
    /// <summary>Bytes for one tree: a 3 x 4 matrix, a colour, four free numbers.</summary>
    const int Stride = 20;

    public override void _Ready()
    {
        leaf = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/plant.gdshader") }; leaf.SetShaderParameter(Names.Of("leaves"), GD.Load<Texture2D>("res://assets/plants/leaves.png"));
        var fine = new Mesh[4]; var plain = new Mesh[4]; Func<bool, PlantMeshes>[] make = { PlantMeshes.Fir, PlantMeshes.Oak, PlantMeshes.Birch, PlantMeshes.Bush };
        for (int k = 0; k < 4; k++) { var a = make[k](false).Mesh(); a.SurfaceSetMaterial(0, leaf); var b = make[k](true).Mesh(); b.SurfaceSetMaterial(0, leaf); fine[k] = a; plain[k] = b; down[k] = Many(a, true); }
        Visible = Main.Arg("noplants") == null; Take(); Meadow(); var all = new Aabb(new(-3000, -60, -3000), new(6000, 400, 6000)); for (int k = 0; k < 4; k++) { int many = kinds[k] + 200; herd[k] = new Herd(this, "Trees" + k, all, many, tall[k], new[] { fine[k], plain[k], Speck(k) }, new[] { 130f, 24, k == 3 ? 5 : 1.6f }, new[] { 220, many, many }, many, true, plain[k]) { ShadowFrom = 16 }; } AddChild(rocks = new RocksView(w)); AddChild(leaves = new LeafFall()); AddChild(blown = new Blown());
    }
    ArrayMesh Speck(int k) { var m = PlantMeshes.Speck(k).Mesh(); m.SurfaceSetMaterial(0, leaf); return m; }
    MultiMesh Many(Mesh m, bool shadow) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = m, InstanceCount = 64, VisibleInstanceCount = 0 }; AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-w.Island.Half, -10, -w.Island.Half), new Vector3(2 * w.Island.Half, 140, 2 * w.Island.Half)) }); return mm; }
    static float Dice(int i, uint m) => (((uint)i * m ^ 0x9e3779b9u) * 2654435761u >> 8 & 65535) / 65536f;
    void Take()
    {
        var f = w.Food; for (; seen < f.Count; seen++) { if ((FoodKind)f.Kind[seen] != FoodKind.Tree) continue; float r = Dice(seen, 7919), hill = Num.Smooth(4.6f, 9, f.Y[seen]); tree.Add(seen); sort.Add((byte)(f.Form[seen] is > 0 and < 5 ? f.Form[seen] - 1 : r < 0.12f + 0.6f * hill ? 0 : f.Size[seen] < 1.0f ? 3 : r < 0.75f ? 1 : 2)); own.Add(kinds[sort[^1]]++); }
    }
    static readonly Color[] Tints = { new(1, 1, 1), new(0.93f, 0.86f, 0.66f), new(0.76f, 0.82f, 0.68f), new(0.86f, 0.8f, 0.6f), new(0.7f, 0.78f, 0.66f) }, Cold = { new(1, 1, 1), new(0.8f, 0.87f, 0.82f), new(0.7f, 0.76f, 0.74f), new(0.82f, 0.86f, 0.76f), new(0.62f, 0.7f, 0.64f) };
    void Put(int o, int i, int k, Basis b, Vector3 p)
    {
        var a = buf; a[o] = b.X.X; a[o + 1] = b.Y.X; a[o + 2] = b.Z.X; a[o + 3] = p.X; a[o + 4] = b.X.Y; a[o + 5] = b.Y.Y; a[o + 6] = b.Z.Y; a[o + 7] = p.Y; a[o + 8] = b.X.Z; a[o + 9] = b.Y.Z; a[o + 10] = b.Z.Z; a[o + 11] = p.Z;
        var c = (k == 0 ? Cold : Tints)[(int)(Dice(i, 104729) * 4.999f)]; a[o + 12] = c.R; a[o + 13] = c.G; a[o + 14] = c.B; a[o + 15] = 1; a[o + 16] = Dice(i, 1299709); a[o + 17] = a[o + 18] = a[o + 19] = 0;
    }
    float ScaleOf(int i, int k) => k == 3 ? w.Food.Size[i] * 1.4f / 1.3f : 3.2f * w.Food.Size[i] * (k == 2 ? 0.72f : 1) / tall[k];
    void Fill(MultiMesh m, int n) { if (n > m.InstanceCount) { m.VisibleInstanceCount = 0; m.InstanceCount = Math.Max(n + n / 4, 64); } if (n > 0) RenderingServer.MultimeshSetBuffer(m.GetRid(), new ReadOnlySpan<float>(buf, 0, m.InstanceCount * Stride)); m.VisibleInstanceCount = n; }
    void Need(int n) { if (buf.Length < n) Array.Resize(ref buf, n * 3 / 2); }

    /// <summary>Which tree is drawn with which mesh, and which throws a shadow (World/Herd.cs).</summary>
    void Stand(Camera3D cam, float shadow)
    {
        var f = w.Food; float fine = Quality.Now.Trees; foreach (var h in herd) h.Begin(cam, fine, shadow); var keep = buf;
        if (still.Length < tree.Count * Stride) { int was = still.Length / Stride; Array.Resize(ref still, (tree.Count + 200) * Stride); Array.Resize(ref laid, tree.Count + 200); } buf = still; for (; ready < tree.Count; ready++) Lay(ready);
        for (int j = 0; j < tree.Count; j++) { int i = tree[j]; if (!f.Alive[i] || (busy.Count > 0 && busy.Contains(i))) continue; int k = sort[j]; if (f.Felled[i] != laid[j]) { Lay(j); herd[k].Changed(own[j]); } herd[k].Put(own[j], ScaleOf(i, k), still, j * Stride, false); }
        buf = keep; foreach (var h in herd) h.End();
    }
    float[] still = Array.Empty<float>(); bool[] laid = Array.Empty<bool>(); int ready; readonly List<int> own = new(); readonly int[] kinds = new int[4];
    /// <summary>The numbers of a tree that stands or lies still, worked out once.</summary>
    void Lay(int j)
    {
        var f = w.Food; int i = tree[j], k = sort[j]; var b = new Basis(Vector3.Up, f.Yaw[i]).Scaled(Vector3.One * ScaleOf(i, k)); if (laid[j] = f.Felled[i]) { float ax = MathF.Sin(f.FallYaw[i]), az = MathF.Cos(f.FallYaw[i]); b = new Basis(new Vector3(az, 0, -ax), Lay(i, k, ax, az)) * b; }
        Put(j * Stride, i, k, b, new Vector3(f.X[i], f.Y[i] - 0.05f, f.Z[i]));
    }
    /// <summary>How far a tree goes over until it lies on the ground, uphill less, downhill more.</summary>
    float Lay(int i, int k, float dx, float dz) { float h = ScaleOf(i, k) * tall[k], x = w.Food.X[i], z = w.Food.Z[i]; return 1.5f - MathF.Atan2(MathF.Max(w.Island.HeightAt(x + dx * 0.8f * h, z + dz * 0.8f * h), 0) - w.Food.Y[i], 0.8f * h); }
    public void Apply(List<SimEvent> events)
    {
        if (seen < w.Food.Count) Take(); rocks.Apply(events);
        foreach (var e in events)
        {
            if (e.Target < 0 || e.Kind is not (EventKind.Eat or EventKind.Crush or EventKind.Fell) || e.Target >= w.Food.Count || (FoodKind)w.Food.Kind[e.Target] != FoodKind.Tree) continue; int j = tree.BinarySearch(e.Target); if (j < 0) continue; if (e.Kind != EventKind.Fell && busy.Remove(e.Target)) falling.RemoveAll(a => a.i == e.Target); if (e.Kind == EventKind.Eat || falling.Count >= 48) continue;
            if (e.Kind == EventKind.Fell) { if (busy.Add(e.Target)) falling.Add((e.Target, sort[j], 0, MathF.Sin(w.Food.FallYaw[e.Target]), MathF.Cos(w.Food.FallYaw[e.Target]), true)); Shed(e.Target, sort[j], MathF.Sin(w.Food.FallYaw[e.Target]), MathF.Cos(w.Food.FallYaw[e.Target])); continue; } if (w.Food.Felled[e.Target]) continue;
            float dx = 0, dz = 1; foreach (var m in w.Monsters) if (m.Id == e.Actor) { dx = e.X - m.X + 0.6f * m.R * MathF.Sin(m.Yaw); dz = e.Z - m.Z + 0.6f * m.R * MathF.Cos(m.Yaw); } float l = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; falling.Add((e.Target, sort[j], 0, dx / l, dz / l, false)); Shed(e.Target, sort[j], dx / l, dz / l);
        }
    }
    void Fall(float dt)
    {
        if (falling.Count == 0 && down[0].VisibleInstanceCount + down[1].VisibleInstanceCount + down[2].VisibleInstanceCount + down[3].VisibleInstanceCount == 0) return;
        for (int j = falling.Count - 1; j >= 0; j--) { var a = falling[j]; a.t += dt; if (a.t > (a.stays ? 3.5f : 9)) { falling.RemoveAt(j); busy.Remove(a.i); } else falling[j] = a; }
        for (int k = 0; k < 4; k++)
        {
            int n = 0; foreach (var a in falling) { if (a.k != k) continue; float s = ScaleOf(a.i, k), h = s * tall[k], fall = 0.9f * MathF.Sqrt(h / 7), q = MathF.Min(1, a.t / fall), ang = Lay(a.i, k, a.dx, a.dz) * q * q, sink = a.stays ? 0.05f : Num.Smooth(7, 9, a.t) * 0.35f * h; if (a.t > fall) ang += 0.05f * MathF.Exp(-(a.t - fall) * 5) * MathF.Sin((a.t - fall) * 14); Put(n++ * Stride, a.i, k, new Basis(new Vector3(a.dz, 0, -a.dx), ang) * new Basis(Vector3.Up, w.Food.Yaw[a.i]).Scaled(Vector3.One * s), new Vector3(w.Food.X[a.i], w.Food.Y[a.i] - sink, w.Food.Z[a.i])); }
            Fill(down[k], n);
        }
    }
    /// <summary>hero: crowns lean out of its way. watched: middle and radius of what the camera follows, if that is somebody else (Survival). shadow: metres to which the sun's shadows are drawn.</summary>
    public void Draw(Camera3D cam, Monster hero, float dt, Vector4? watched = null, float shadow = 300)
    {
        var eye = cam.GlobalPosition; Fall(dt); Stand(cam, shadow); rocks.Draw(eye);
        var wind = new Vector4(0.8f, 0.6f, 1 + 1.6f * w.Sea.Gale, w.Time % 6283); var h = new Vector4(hero.X, hero.Y, hero.Z, hero.R); leaves.Draw(dt, wind); blown.Follow(cam, w.Sea.Gale, eye.DistanceTo(new Vector3(hero.X, hero.Y + hero.R, hero.Z)), w.Island.Inland(eye.X, eye.Z), wind, dt); leaf.SetShaderParameter(Names.Of("wind"), new Vector4(wind.X, wind.Y, 1 + 10 * w.Sea.Gale, wind.W)); leaf.SetShaderParameter(Names.Of("hero"), h); leaf.SetShaderParameter(Names.Of("watched"), watched ?? new Vector4(hero.X, hero.Y + 1.3f * hero.R, hero.Z, hero.R)); for (int i = 0; i < 2; i++) { grass[i].SetShaderParameter(Names.Of("wind"), wind); grass[i].SetShaderParameter(Names.Of("hero"), h); }
    }
    void Meadow()
    {
        var I = w.Island; const int S = 1024; var b = new float[S * S * 2]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) { float x = -I.Half + (i + 0.5f) * 2 * I.Half / S, z = -I.Half + (j + 0.5f) * 2 * I.Half / S; b[2 * (j * S + i)] = I.HeightAt(x, z); b[2 * (j * S + i) + 1] = w.Town != null && w.Town.Edge.RoadAt(x, z) < 0.8f ? 0 : w.Town != null && w.Town.Garden(x, z) ? 1000 : w.Town != null && w.Town.Park(x, z) && !(w.Town.Meadow(x, z - 0.9f) && w.Town.Meadow(x, z + 0.9f)) ? 0 : w.Town != null && !w.Town.Meadow(x, z) ? 0 : w.Town != null && w.Town.Park(x, z) ? 1000 : w.Town != null && w.Town.Farm.Track(x, z) ? 0 : w.Town?.Farm.Crop(x, z) switch { Farm.Kind.Wheat => 2000, Farm.Kind.Ploughed or Farm.Kind.Rows => 0, Farm.Kind.Orchard or Farm.Kind.Mown => 1000, _ => I.Inland(x, z) }; } });
        if (w.Town != null) foreach (var q in w.Town.Gardens.Beds) { int C(float v) => Math.Clamp((int)MathF.Round((v + I.Half) / (2 * I.Half) * S - 0.5f), 0, S - 1); for (int j = C(q.Z - q.B + 0.5f); j <= C(q.Z + q.B - 0.5f); j++) for (int i = C(q.X - q.A + 0.5f); i <= C(q.X + q.A - 0.5f); i++) b[2 * (j * S + i) + 1] = q.Rows ? 1200 : 1400; }
        var by = new byte[b.Length * 4]; Buffer.BlockCopy(b, 0, by, 0, by.Length); var tex = ImageTexture.CreateFromImage(Image.CreateFromData(S, S, false, Image.Format.Rgf, by));
        for (int g = 0; g < 2; g++)
        {
            var mat = grass[g] = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/grass.gdshader") }; int side = SideOf(g, Most); mat.SetShaderParameter(Names.Of("ground"), tex); mat.SetShaderParameter(Names.Of("half_size"), I.Half); mat.SetShaderParameter(Names.Of("side"), side); mat.SetShaderParameter(Names.Of("cell"), g == 0 ? 0.27f : 0.9f); mat.SetShaderParameter(Names.Of("grow"), g == 0 ? 0.8f : 1.35f); mat.SetShaderParameter(Names.Of("inner"), g == 0 ? 0f : 12f); mat.SetShaderParameter(Names.Of("block"), Scatter.Block); mat.SetShaderParameter(Names.Of("street"), w.Town != null ? -20 : Scatter.Street);
            var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Tuft(mat, g), InstanceCount = side * side }; for (int i = 0; i < side * side; i++) m.SetInstanceTransform(i, Transform3D.Identity); meadow[g] = m; AddChild(new MultiMeshInstance3D { Multimesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-I.Half, -10, -I.Half), new Vector3(2 * I.Half, 120, 2 * I.Half)) });
        }
        Quality.Changed += Mow; Mow();
    }
    const float Most = 1.5f; readonly MultiMesh[] meadow = new MultiMesh[2]; static int SideOf(int g, float k) => (int)((g == 0 ? 110 : 90) * k);
    /// <summary>The meadow is as wide as the graphics level says; the room for the widest is there from the start.</summary>
    void Mow() { for (int g = 0; g < 2; g++) { int side = SideOf(g, MathF.Min(Most, Quality.Now.Grass)); grass[g].SetShaderParameter(Names.Of("side"), side); meadow[g].VisibleInstanceCount = side * side; } }
    public override void _ExitTree() => Quality.Changed -= Mow;
    /// <summary>Seven blades of one triangle. CUSTOM0: where the blade stands in the tuft, where its tip leans.</summary>
    static ArrayMesh Tuft(Material mat, int coarse)
    {
        const int B = 7; var v = new Vector3[B * 3]; var c = new float[B * 12]; float wide = coarse == 0 ? 0.009f : 0.012f; for (int i = 0; i < B; i++) { float a = i * 2.39996f, r = 0.03f * MathF.Sqrt(i), h = 0.4f * (0.55f + 0.45f * (i * 5 % B) / (B - 1f)), le = h * (0.18f + 0.34f * (i * 3 % B) / B); v[i * 3] = new Vector3(-wide, 0, 0); v[i * 3 + 1] = new Vector3(wide, 0, 0); v[i * 3 + 2] = new Vector3(0, h, 0); for (int e = 0; e < 3; e++) { int o = (i * 3 + e) * 4; c[o] = MathF.Cos(a) * r; c[o + 1] = MathF.Sin(a) * r; c[o + 2] = MathF.Cos(a) * le; c[o + 3] = MathF.Sin(a) * le; } }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Custom0] = c; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); m.SurfaceSetMaterial(0, mat); return m;
    }
}
