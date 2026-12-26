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
    /// <summary>0 fir, 1 oak, 2 birch, 3 bush, 4 and 5: broadleaf trees of two other builds; for the rules all three are the same tree.</summary>
    const int Kinds = 6; static bool Broad(int k) => k is 1 or 4 or 5;
    readonly World w; readonly List<int> tree = new(); readonly List<byte> sort = new(); readonly Herd[] herd = new Herd[Kinds]; readonly MultiMesh[] down = new MultiMesh[Kinds]; readonly float[] tall = { 10.4f, 7.3f, 4.3f, 1.3f, 7.3f, 7.3f }; float[] buf = new float[1 << 14];
    readonly List<(int i, int k, float t, float dx, float dz, bool stays, float push)> falling = new(); readonly HashSet<int> busy = new(); RocksView rocks; LeafFall leaves; Blown blown; static readonly Color[] Lost = { new(0.10f, 0.17f, 0.09f), new(0.24f, 0.33f, 0.11f), new(0.42f, 0.46f, 0.17f), new(0.20f, 0.30f, 0.11f), new(0.24f, 0.33f, 0.11f), new(0.24f, 0.33f, 0.11f) }; ShaderMaterial leaf; readonly ShaderMaterial[] grass = new ShaderMaterial[2];
    int seen;
    void Shed(int i, int k, float dx, float dz, float push = 0) { float h = ScaleOf(i, k) * tall[k]; leaves.Shed(new Vector3(w.Food.X[i], w.Food.Y[i], w.Food.Z[i]), h, dx, dz, k == 3 ? 0 : 0.9f * MathF.Sqrt(h / 7) / (1 + 0.26f * push), Lost[k]); }
    public PlantsView() { }
    /// <param name="lawns">GrassMap.Of of this world, begun earlier</param>
    public PlantsView(World world, Task<float[]> lawns = null) { w = world; this.lawns = lawns; } Task<float[]> lawns;
    /// <summary>Bytes for one tree: a 3 x 4 matrix, a colour, four free numbers.</summary>
    const int Stride = 20;

    public override void _Ready()
    {
        leaf = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plants/plant.gdshader") }; leaf.SetShaderParameter(Names.Of("leaves"), GD.Load<Texture2D>("res://assets/plants/leaves.png"));
        var close = new Mesh[Kinds]; var fine = new Mesh[Kinds]; var plain = new Mesh[Kinds]; var shade = new Mesh[Kinds];
        for (int k = 0; k < Kinds; k++) { var a = PlantMeshes.Of(k, 0).Mesh(); a.SurfaceSetMaterial(0, leaf); var b = PlantMeshes.Of(k, 1).Mesh(); b.SurfaceSetMaterial(0, leaf); fine[k] = a; plain[k] = b; var s = PlantMeshes.Shade(k)?.Mesh(); s?.SurfaceSetMaterial(0, leaf); shade[k] = s ?? b; var c = PlantMeshes.Of(k, -1).Mesh(); c.SurfaceSetMaterial(0, leaf); close[k] = c; down[k] = Many(c, true); }
        Visible = Main.Arg("noplants") == null; Take(); Meadow(); var all = new Aabb(new(-3000, -60, -3000), new(6000, 400, 6000)); for (int k = 0; k < Kinds; k++) { int many = kinds[k] + 200; herd[k] = new Herd(this, "Trees" + k, all, many, tall[k], new[] { close[k], fine[k], plain[k], Speck(k) }, new[] { Making.Plant.Close, Making.Plant.Near, Making.Plant.Mid, k == 3 ? 5 : 1.6f }, new[] { 96, 320, many, many }, many, true, shade[k]) { ShadowFrom = 16 }; } { var b = PlantMeshes.Stump().Mesh(); b.SurfaceSetMaterial(0, leaf); stump = Many(b, true, 600); } AddChild(rocks = new RocksView(w)); AddChild(leaves = new LeafFall()); AddChild(blown = new Blown());
    }
    ArrayMesh Speck(int k) { var m = PlantMeshes.Of(k, 2).Mesh(); m.SurfaceSetMaterial(0, leaf); return m; }
    MultiMesh Many(Mesh m, bool shadow, int room = 64) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = m, InstanceCount = room, VisibleInstanceCount = 0 }; AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-w.Island.Half, -10, -w.Island.Half), new Vector3(2 * w.Island.Half, 140, 2 * w.Island.Half)) }); return mm; }
    static float Dice(int i, uint m) => (((uint)i * m ^ 0x9e3779b9u) * 2654435761u >> 8 & 65535) / 65536f;
    readonly Dictionary<(int, int), List<(float x, float z, byte k)>> stand = new();
    /// <summary>Which of the three builds a broadleaf tree gets: the one that stands furthest off among its neighbours, so that no two side by side are the same.</summary>
    byte Unlike(float x, float z, float dice)
    {
        const float C = 24; int cx = (int)MathF.Floor(x / C), cz = (int)MathF.Floor(z / C); Span<float> near = stackalloc float[3]; near.Fill(3 * C * C); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (stand.TryGetValue((cx + i, cz + j), out var l)) foreach (var (a, b, k) in l) { int n = k == 1 ? 0 : k - 3; near[n] = MathF.Min(near[n], (a - x) * (a - x) + (b - z) * (b - z)); }
        int first = (int)(dice * 97) % 3, best = first; for (int n = 1; n < 3; n++) { int m = (first + n) % 3; if (near[m] > near[best]) best = m; }
        byte kind = (byte)(best == 0 ? 1 : best + 3); if (!stand.TryGetValue((cx, cz), out var here)) stand[(cx, cz)] = here = new(); here.Add((x, z, kind)); return kind;
    }
    void Take()
    {
        var f = w.Food; for (; seen < f.Count; seen++) { if ((FoodKind)f.Kind[seen] != FoodKind.Tree) continue; float r = Dice(seen, 7919), hill = Num.Smooth(4.6f, 9, f.Y[seen]); tree.Add(seen); byte is_ = (byte)(f.Form[seen] is > 0 and < 5 ? f.Form[seen] - 1 : r < 0.12f + 0.6f * hill ? 0 : f.Size[seen] < 1.0f ? 3 : r < 0.75f ? 1 : 2); if (is_ == 1) is_ = Unlike(f.X[seen], f.Z[seen], r); sort.Add(is_); own.Add(kinds[sort[^1]]++); }
    }
    static readonly Color[] Tints = { new(1, 1, 1), new(0.93f, 0.86f, 0.66f), new(0.76f, 0.82f, 0.68f), new(0.86f, 0.8f, 0.6f), new(0.7f, 0.78f, 0.66f) }, Cold = { new(1, 1, 1), new(0.8f, 0.87f, 0.82f), new(0.7f, 0.76f, 0.74f), new(0.82f, 0.86f, 0.76f), new(0.62f, 0.7f, 0.64f) };
    void Put(int o, int i, int k, Basis b, Vector3 p, float lies = 0, float brk = 0)
    {
        var a = buf; a[o] = b.X.X; a[o + 1] = b.Y.X; a[o + 2] = b.Z.X; a[o + 3] = p.X; a[o + 4] = b.X.Y; a[o + 5] = b.Y.Y; a[o + 6] = b.Z.Y; a[o + 7] = p.Y; a[o + 8] = b.X.Z; a[o + 9] = b.Y.Z; a[o + 10] = b.Z.Z; a[o + 11] = p.Z;
        var c = (k == 0 ? Cold : Tints)[(int)(Dice(i, 104729) * 4.999f)]; a[o + 12] = c.R; a[o + 13] = c.G; a[o + 14] = c.B; a[o + 15] = 1; a[o + 16] = Dice(i, 1299709); a[o + 17] = 1 - w.Food.Left[i]; a[o + 18] = lies; a[o + 19] = brk;
    }
    /// <summary>Height above the foot, in metres of the mesh, at which the stem of this tree breaks; a bush goes over with its roots.</summary>
    static float Broke(int i, int k) => k == 3 ? 0 : (k == 2 ? 0.22f : 0.42f) * (0.8f + 0.7f * Dice(i, 15485863));
    float ScaleOf(int i, int k) => k == 3 ? w.Food.Size[i] * 1.4f / 1.3f : 3.2f * w.Food.Size[i] * (k == 2 ? 0.72f : 1) / tall[k];
    void Fill(MultiMesh m, int n) { if (n > m.InstanceCount) { m.VisibleInstanceCount = 0; m.InstanceCount = Math.Max(n + n / 4, 64); } if (n > 0) RenderingServer.MultimeshSetBuffer(m.GetRid(), new ReadOnlySpan<float>(buf, 0, m.InstanceCount * Stride)); m.VisibleInstanceCount = n; }
    void Need(int n) { if (buf.Length < n) Array.Resize(ref buf, n * 3 / 2); }

    /// <summary>Which tree is drawn with which mesh, and which throws a shadow (World/Herd.cs).</summary>
    void Stand(Camera3D cam, float shadow)
    {
        var f = w.Food; float fine = Quality.Now.Trees; foreach (var h in herd) h.Begin(cam, fine, shadow); leaf.SetShaderParameter(Names.Of("focal"), herd[0].Focal); var keep = buf;
        if (still.Length < tree.Count * Stride) { int was = still.Length / Stride; Array.Resize(ref still, (tree.Count + 200) * Stride); Array.Resize(ref laid, tree.Count + 200); } buf = still; for (; ready < tree.Count; ready++) Lay(ready);
        for (int j = 0; j < tree.Count; j++) { int i = tree[j]; if (!f.Alive[i] || (busy.Count > 0 && busy.Contains(i))) continue; int k = sort[j]; if (f.Felled[i] != laid[j] || f.Left[i] < 1 && still[j * Stride + 17] != 1 - f.Left[i]) { Lay(j); herd[k].Changed(own[j]); } if (herd[k].Put(own[j], ScaleOf(i, k), still, j * Stride, false) && !laid[j]) Foot(i, k); }
        buf = keep; foreach (var h in herd) h.End();
    }
    /// <summary>The shade a tree stands in: a wide faint one under its crown, a dark one round the stem. It goes when the tree makes way for the monster.</summary>
    void Foot(int i, int k)
    {
        var f = w.Food; float h = ScaleOf(i, k) * tall[k], x = f.X[i], z = f.Z[i], y = f.Y[i]; if (!Feet.Near(x, y, z, .4f * h)) return; float there = Mathf.SmoothStep(.5f, .95f, There(new Vector3(x, y, z), h)); if (there <= 0) return;
        if (!slopes.TryGetValue(i, out var n)) { float e = .3f * h; slopes[i] = n = ((w.Island.HeightAt(x + e, z) - w.Island.HeightAt(x - e, z)) / (2 * e), (w.Island.HeightAt(x, z + e) - w.Island.HeightAt(x, z - e)) / (2 * e)); }
        float r = h * (k == 3 ? .75f : Broad(k) ? .42f : k == 0 ? .26f : .28f); Feet.Put(x, y, z, 0, r, r, 0, (k == 3 ? .8f : .58f) * f.Left[i] * there, n.X, n.Z); if (k != 3) Feet.Put(x, y, z, 0, .12f * h, .12f * h, 0, .5f * there, n.X, n.Z);
    }
    /// <summary>The same question as `there_` in plants/plant.gdshader: 1 the tree is drawn, below it makes way.</summary>
    float There(Vector3 at, float high)
    {
        if (seenBy.Y <= -500) return 1; var L = new Vector3(seenBy.X, seenBy.Y, seenBy.Z) - lensAt; float far = MathF.Max(L.Length(), 1e-3f), r = 1.2f * seenBy.W + .8f, o = 1;
        for (int i = 0; i < 5; i++) { var q = at + Vector3.Up * ((.1f + .2f * i) * high) - lensAt; float d = q.Dot(L), u = Math.Clamp(d / (far * far), 0, .85f); o = MathF.Min(o, MathF.Max(Mathf.SmoothStep(.95f * r, 1.3f * r, (q - u * L).Length()), Mathf.SmoothStep(far - 1.5f * seenBy.W, far - .9f * seenBy.W, d / far))); } return o;
    }
    Vector4 seenBy = new(0, -999, 0, 1); Vector3 lensAt; readonly Dictionary<int, (float X, float Z)> slopes = new();
    float[] still = Array.Empty<float>(); bool[] laid = Array.Empty<bool>(); int ready; readonly List<int> own = new(); readonly int[] kinds = new int[Kinds];
    /// <summary>The numbers of a tree that stands or lies still, worked out once.</summary>
    void Lay(int j)
    {
        var f = w.Food; int i = tree[j], k = sort[j]; var b = new Basis(Vector3.Up, f.Yaw[i]).Scaled(Vector3.One * ScaleOf(i, k)); if (laid[j] = f.Felled[i]) { float ax = MathF.Sin(f.FallYaw[i]), az = MathF.Cos(f.FallYaw[i]); b = new Basis(new Vector3(az, 0, -ax), Lay(i, k, ax, az)) * b; float at = Broke(i, k); Put(j * Stride, i, k, b, Hinge(i, k, b, at), 1 + Flat(i), at); Stump(i, k); return; }
        Put(j * Stride, i, k, b, new Vector3(f.X[i], f.Y[i] - 0.05f, f.Z[i]));
    }
    /// <summary>Where the foot of the mesh is when the tree has turned about the place where it broke.</summary>
    Vector3 Hinge(int i, int k, Basis b, float at) => new Vector3(w.Food.X[i], w.Food.Y[i] - 0.05f + at * ScaleOf(i, k), w.Food.Z[i]) - b.Y * at;
    /// <summary>How hard a body drives a tree before it: its speed over its height, 0 to 5. By itself a tree of 7 m needs 0.9 s; whoever ran through one was long past, and the crown hung over his back.</summary>
    public static float Push(World w, in SimEvent e)
    {
        float best = 0; foreach (var m in w.Monsters) { if (!m.Alive) continue; float dx = e.X - m.X, dz = e.Z - m.Z; if (dx * dx + dz * dz > 6 * m.R * m.R + 4) continue; float vx = m.Vx + m.KnockX, vz = m.Vz + m.KnockZ; best = MathF.Max(best, MathF.Min(5, MathF.Sqrt(vx * vx + vz * vz) / (1.2f * m.R))); } return best;
    }
    /// <summary>Seconds until the crown of a tree of this height is down.</summary>
    /// <summary>Share of a fall in which the stem still holds and bows, before it breaks.</summary>
    const float Bends = 0.32f;
    public static float FallTime(float high, float push) => 0.9f * MathF.Sqrt(high / 7) / (1 + 0.26f * push);
    /// <summary>What is left standing of a broken tree, until the end of the match.</summary>
    void Stump(int i, int k)
    {
        if (k == 3 || stumps.Contains(i)) return; if (stumps.Count >= stump.InstanceCount) return; int n = stumps.Count; stumps.Add(i); float s = ScaleOf(i, k), high = Broke(i, k) * s, thick = (Broad(k) ? 0.6f : k == 0 ? 0.54f : 0.19f) * s;
        stump.SetInstanceTransform(n, new Transform3D(new Basis(Vector3.Up, 7 * Dice(i, 7919)).Scaled(new Vector3(thick, high, thick)), new Vector3(w.Food.X[i], w.Food.Y[i] - 0.05f, w.Food.Z[i]))); stump.SetInstanceColor(n, k == 2 ? new Color(1.5f, 1.6f, 1.7f) : Colors.White); stump.SetInstanceCustomData(n, new Color(0.5f, 0, 0, 0)); stump.VisibleInstanceCount = n + 1;
    }
    readonly HashSet<int> stumps = new(); MultiMesh stump;
    /// <summary>How far a tree goes over until it lies on the ground, uphill less, downhill more.</summary>
    float Lay(int i, int k, float dx, float dz) { float h = ScaleOf(i, k) * tall[k], x = w.Food.X[i], z = w.Food.Z[i]; return 1.5f - MathF.Atan2(MathF.Max(w.Island.HeightAt(x + dx * 0.8f * h, z + dz * 0.8f * h), 0) - w.Food.Y[i], 0.8f * h); }
    public void Apply(List<SimEvent> events)
    {
        if (seen < w.Food.Count) Take(); rocks.Apply(events);
        foreach (var e in events)
        {
            if (e.Target < 0 || e.Kind is not (EventKind.Eat or EventKind.Crush or EventKind.Fell or EventKind.Shake or EventKind.Nibble) || e.Target >= w.Food.Count || (FoodKind)w.Food.Kind[e.Target] != FoodKind.Tree) continue; int j = tree.BinarySearch(e.Target); if (j < 0) continue;
            if (e.Kind is EventKind.Shake or EventKind.Nibble) { float ax = 0, az = 1; foreach (var m in w.Monsters) if (m.Id == e.Actor) { ax = e.X - m.X; az = e.Z - m.Z; } float al = MathF.Sqrt(ax * ax + az * az) + 1e-4f; leaves.Shed(new Vector3(e.X, e.Y, e.Z), ScaleOf(e.Target, sort[j]) * tall[sort[j]], ax / al, az / al, 0, Lost[sort[j]]); if (!w.Food.Felled[e.Target] && falling.Count < 48 && busy.Add(e.Target)) falling.Add((e.Target, sort[j], -Sway, ax / al, az / al, true, 0)); continue; } if (e.Kind != EventKind.Fell && busy.Remove(e.Target)) falling.RemoveAll(a => a.i == e.Target); if (e.Kind == EventKind.Eat || e.Kind != EventKind.Fell && falling.Count >= 48) continue;
            if (e.Kind == EventKind.Fell) { if (!busy.Add(e.Target)) falling.RemoveAll(a => a.i == e.Target); /* it was still swaying from the blow that felled it: then it stood for 0.8 s and lay flat at once */ { float push = Push(w, e); if (sort[j] != 3) { if (lying.Count >= 64) lying.RemoveAt(0); lying.Add((e.Target, j, 0)); } falling.Add((e.Target, sort[j], 0, MathF.Sin(w.Food.FallYaw[e.Target]), MathF.Cos(w.Food.FallYaw[e.Target]), true, push)); Shed(e.Target, sort[j], MathF.Sin(w.Food.FallYaw[e.Target]), MathF.Cos(w.Food.FallYaw[e.Target]), push); } continue; } if (w.Food.Felled[e.Target]) continue;
            float dx = 0, dz = 1; foreach (var m in w.Monsters) if (m.Id == e.Actor) { dx = e.X - m.X + 0.6f * m.R * MathF.Sin(m.Yaw); dz = e.Z - m.Z + 0.6f * m.R * MathF.Cos(m.Yaw); } float l = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; float drive = Push(w, e); falling.Add((e.Target, sort[j], 0, dx / l, dz / l, false, drive)); Shed(e.Target, sort[j], dx / l, dz / l, drive);
        }
    }
    /// <summary>Seconds a tree shakes that was run against.</summary>
    const float Sway = 0.8f;
    /// <summary>Felled trees that somebody may still tread on: how flat each lies, 0 to 1. It stays so.</summary>
    readonly List<(int i, int j, float flat)> lying = new(); readonly Dictionary<int, float> flats = new(); float Flat(int i) => flats.TryGetValue(i, out float v) ? v : 0;
    void Tread(float dt)
    {
        for (int n = lying.Count - 1; n >= 0; n--)
        {
            var (i, j, flat) = lying[n]; var f = w.Food; if (!f.Alive[i] || flat >= 1) { lying.RemoveAt(n); continue; } int k = sort[j]; float h = ScaleOf(i, k) * tall[k], dx = MathF.Sin(f.FallYaw[i]), dz = MathF.Cos(f.FallYaw[i]), to = 0;
            bool falls = false; foreach (var a in falling) if (a.i == i) falls = a.t < 0.8f * FallTime(h, a.push); if (falls) continue;
            foreach (var m in w.Monsters) { if (!m.Alive || m.Air) continue; float x = m.X - f.X[i], z = m.Z - f.Z[i], u = Math.Clamp(x * dx + z * dz, 0.3f * h, 0.95f * h); x -= u * dx; z -= u * dz; if (x * x + z * z < (0.9f * m.R + 0.18f * h) * (0.9f * m.R + 0.18f * h)) to = MathF.Max(to, Num.Smooth(0.08f, 0.22f, m.R / h)); }
            if (to <= flat) continue; flat = MathF.Min(to, flat + 7 * dt); lying[n] = (i, j, flat); flats[i] = flat; if (!busy.Contains(i) && j < ready) { var keep = buf; buf = still; /* it lies among the still ones, not among the falling */ Lay(j); buf = keep; herd[k].Changed(own[j]); }
        }
    }
    void Fall(float dt)
    {
        if (lying.Count > 0 && dt > 0) Tread(dt);
        bool dines = false; foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++) dines |= eater.Prey(j).Kind == (byte)FoodKind.Tree;
        if (!dines && falling.Count == 0 && Array.TrueForAll(down, d => d.VisibleInstanceCount == 0)) return;
        for (int j = falling.Count - 1; j >= 0; j--) { var a = falling[j]; bool sways = a.t < 0; a.t += dt; if (sways && a.t >= 0 || a.t > (a.stays ? 3.5f : 9)) { falling.RemoveAt(j); busy.Remove(a.i); } else falling[j] = a; }
        for (int k = 0; k < Kinds; k++)
        {
            int n = 0; foreach (var a in falling) { if (a.k != k) continue; float s = ScaleOf(a.i, k), h = s * tall[k], fall = FallTime(h, a.push), snap = k == 3 ? 0 : Bends * fall, q = Math.Clamp((a.t - snap) / (fall - snap), 0, 1), ang = Lay(a.i, k, a.dx, a.dz) * MathF.Pow(q, Num.Lerp(2, 1, 0.3f * MathF.Min(a.push, 3.3f))), sink = a.stays ? 0.05f : Num.Smooth(7, 9, a.t) * 0.35f * h; if (a.t < 0) { ang = 0.07f * MathF.Exp(-4 * (a.t + Sway)) * MathF.Sin(17 * (a.t + Sway)); sink = 0.05f; } if (a.t > fall) ang += 0.05f * MathF.Exp(-(a.t - fall) * 5) * MathF.Sin((a.t - fall) * 14); var b = new Basis(new Vector3(a.dz, 0, -a.dx), ang) * new Basis(Vector3.Up, w.Food.Yaw[a.i]).Scaled(Vector3.One * s); float at = a.t < snap ? 0 : Broke(a.i, k), bow = a.t < 0 || k == 3 ? 0 : a.t < snap ? MathF.Sin(0.5f * MathF.PI * a.t / snap) : MathF.Max(0, 1 - (a.t - snap) / (0.35f * fall)); int way = (int)(((MathF.Atan2(a.dz, a.dx) / MathF.Tau + 1) % 1) * 64); if (at > 0) Stump(a.i, k); Put(n++ * Stride, a.i, k, b, Hinge(a.i, k, b, at) - new Vector3(0, sink - 0.05f, 0), a.t < 0 ? 0 : bow > 0 ? -(1 + way + 0.99f * bow) : a.t < fall ? Num.Smooth(0.75f, 1, a.t / fall) : 1 + MathF.Max(Flat(a.i), 0.5f * MathF.Exp(-4 * (a.t - fall)) * MathF.Abs(MathF.Cos(8 * (a.t - fall)))), at); }
            if (dines) n = Dine(k, n);
            Fill(down[k], n);
        }
    }
    /// <summary>Trees in the hands and jaws (core/Body/Mover.Eat.cs), from the place where the stem broke to the top, held by the middle; drawn with the falling ones.</summary>
    int Dine(int k, int n)
    {
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int m = 0; m < eater.Morsels; m++)
        {
            ref readonly var e = ref eater.Prey(m); int j; if (e.Kind != (byte)FoodKind.Tree || (j = tree.BinarySearch(e.Food)) < 0 || sort[j] != k) continue; int o = n++ * Stride; Need(n * Stride); float at = Broke(e.Food, k), s = ScaleOf(e.Food, k); CrowdView.Held(held, e, s, 0.5f * (at + tall[k]) * s);
            Put(o, e.Food, k, Basis.Identity, Vector3.Zero, 0, at); Array.Copy(held, 0, buf, o, 12); buf[o + 15] = 2; /* held, plant.gdshader */ buf[o + 17] = MathF.Min(0.6f, 1 - e.Left); /* it loses leaves with every bite */
        }
        return n;
    }
    readonly float[] held = new float[12];
    /// <summary>hero: crowns lean out of its way. watched: middle and radius of what the camera follows, if that is somebody else (Survival). shadow: metres to which the sun's shadows are drawn.</summary>
    public void Draw(Camera3D cam, Monster hero, float dt, Vector4? watched = null, float shadow = 300)
    {
        var eye = cam.GlobalPosition; Fall(dt); lensAt = eye; seenBy = watched ?? new Vector4(hero.X, hero.Y + 1.3f * hero.R, hero.Z, hero.R); Stand(cam, shadow); rocks.Draw(eye);
        var wind = new Vector4(0.8f, 0.6f, 1 + 1.6f * w.Sea.Gale, w.Time % 6283); var h = new Vector4(hero.X, hero.Y, hero.Z, hero.R); leaves.Draw(dt, wind); blown.Follow(cam, w.Sea.Gale, eye.DistanceTo(new Vector3(hero.X, hero.Y + hero.R, hero.Z)), w.Island.Inland(eye.X, eye.Z), wind, dt); leaf.SetShaderParameter(Names.Of("wind"), new Vector4(wind.X, wind.Y, 1 + 10 * w.Sea.Gale, wind.W)); leaf.SetShaderParameter(Names.Of("hero"), h); leaf.SetShaderParameter(Names.Of("lens"), eye); leaf.SetShaderParameter(Names.Of("watched"), watched ?? new Vector4(hero.X, hero.Y + 1.3f * hero.R, hero.Z, hero.R)); for (int i = 0; i < 2; i++) { grass[i].SetShaderParameter(Names.Of("wind"), wind); grass[i].SetShaderParameter(Names.Of("hero"), h); }
    }
    void Meadow()
    {
        var I = w.Island; const int S = GrassMap.S; var b = (lawns ?? Task.Run(() => GrassMap.Of(w))).Result; lawns = null;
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
