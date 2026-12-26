using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the houses of the town: pieces of 200 m, each kind of house in two versions (fine near, plain far), and boxes that hide what lies behind them.
/// A house that something breaks is taken out of here and drawn by HouseView.</summary>
public partial class TownView : Node3D
{
    /* on far islands larger ones: less stands in the way there, and fewer are drawn */ float Piece => from == 0 ? 200 : 420; readonly Town town; readonly List<GeometryInstance3D> fine = new(), plain = new(), fineOwn = new(), plainOwn = new(); (MultiMesh a, MultiMesh b, int slot, Vector3 mid, (int, int) at)[] where; OccluderInstance3D[] hide;
    public TownView() { }
    public TownView(Town t) { town = t; count = t.Here; }
    /// <summary>Only the houses from .. from + count - 1: a town on a far island (FarTownView). Their boxes hide nothing.</summary>
    public TownView(Town t, int from, int count) { town = t; this.from = from; this.count = count; }
    readonly int from, count; static ArrayMesh[] nearShapes, farShapes; static ShaderMaterial skin;
    /// <summary>The material of whole houses, one for all towns.</summary>
    public static ShaderMaterial Skin() => skin ??= Surfaces.Mat("city/house", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png")));
    (int, int) At(Building b) => ((int)Mathf.Floor(b.X / Piece), (int)Mathf.Floor(b.Z / Piece));

    public override void _Ready()
    {
        var mat = Skin();
        var groups = new Dictionary<((int, int), int), List<int>>(); for (int i = from; i < from + count; i++) { var k = (At(town.Buildings[i]), Kind.Straight(town.Buildings[i].Shape)); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new(); l.Add(i); }
        where = new (MultiMesh, MultiMesh, int, Vector3, (int, int))[count]; var near = nearShapes ??= new ArrayMesh[Kind.Shapes]; var far = farShapes ??= new ArrayMesh[Kind.Shapes]; 
        foreach (var ((at, shape), l) in groups)
        {
            var mid = new Vector3((at.Item1 + 0.5f) * Piece, 0, (at.Item2 + 0.5f) * Piece); var buf = new float[l.Count * 16]; float top = 0; for (int i = 0; i < l.Count; i++) { var b = town.Buildings[l[i]]; int turn = Kind.Turn(b.Shape); Surfaces.Put(buf, i * 16, turn * Mathf.Pi / 2, 1, b.X - mid.X, b.Y, b.Z - mid.Z); buf[i * 16 + 12] = (turn & 1) == 0 ? b.W : b.D; buf[i * 16 + 13] = (turn & 1) == 0 ? b.D : b.W; buf[i * 16 + 14] = b.H; buf[i * 16 + 15] = Kind.Paint(b); top = Mathf.Max(top, b.Y + b.H); }
            var mm = new[] { Surfaces.Many(near[shape] ??= TownShapes.House(shape, true, mat), l.Count), Surfaces.Many(far[shape] ??= TownShapes.House(shape, false, mat), l.Count) }; foreach (var q in mm) for (int i = 0; i < l.Count; i++) { int o = i * 16; q.SetInstanceTransform(i, new Transform3D(new Basis(new(buf[o], buf[o + 4], buf[o + 8]), new(buf[o + 1], buf[o + 5], buf[o + 9]), new(buf[o + 2], buf[o + 6], buf[o + 10])), new(buf[o + 3], buf[o + 7], buf[o + 11]))); q.SetInstanceCustomData(i, new Color(buf[o + 12], buf[o + 13], buf[o + 14], buf[o + 15])); }   /* one by one, not as a whole buffer: else the engine reads the buffer back from the card when the first house is taken out, up to 26 ms */ bool own = Kind.Of(shape) != null; for (int v = 0; v < 2; v++)
            {   // near by a house is drawn with all its small parts; the shadows are those of the simple ones and are drawn by the herds below
                var n = new MultiMeshInstance3D { Multimesh = mm[Math.Min(v, 1)], Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 20, -3, -Piece / 2 - 20), new(Piece + 40, top + 40, Piece + 40)) }; n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; AddChild(n); (v == 1 ? own ? plainOwn : plain : own ? fineOwn : fine).Add(n);
            }
            for (int i = 0; i < l.Count; i++) where[l[i] - from] = (mm[0], mm[1], i, mid, at);
        }
        if (count > 0) Above(near, far); hide = new OccluderInstance3D[count]; if (from == 0) for (int i = 0; i < hide.Length; i++) Hide(i);
    }
    // ---------------------------------------------------------------- from high up
    /* The shadows of all houses come from here at any height: the houses close by with their own mesh, all others as plain blocks in one draw call, instead of every piece of every kind in every ring of the shadow map (303 draw calls in a street).
       In a street the pieces are right: whatever stands behind houses is left out with its whole piece. From above nothing hides anything, and 23 pieces of a dozen kinds are 275 draw calls: there every kind is one herd (World/Herd.cs), with the same two meshes. */
    Herd[] herd; int[] kindOf; float[] flat; bool[] off; readonly List<Node3D> pieces = new(); Node3D roof; bool above;
    void Above(ArrayMesh[] near, ArrayMesh[] far)
    {
        int n = count; foreach (var c in GetChildren()) if (c is MultiMeshInstance3D m) pieces.Add(m); AddChild(roof = new Node3D { Name = "Above", Visible = true }); herd = new Herd[near.Length]; kindOf = new int[n]; flat = new float[n * 16]; off = new bool[n]; var many = new int[near.Length]; for (int i = 0; i < n; i++) many[kindOf[i] = Kind.Straight(town.Buildings[from + i].Shape)]++;
        float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = from; i < from + n; i++) { var b = town.Buildings[i]; x0 = MathF.Min(x0, b.X); x1 = MathF.Max(x1, b.X); z0 = MathF.Min(z0, b.Z); z1 = MathF.Max(z1, b.Z); } var all = new Aabb(new(x0 - 60, -5, z0 - 60), new(x1 - x0 + 120, 400, z1 - z0 + 120)); for (int k = 0; k < herd.Length; k++) if (many[k] > 0) herd[k] = new Herd(roof, "Kind" + k, all, n, 1, new Mesh[] { near[k], far[k] }, new[] { 75f, 1.5f }, new[] { many[k], many[k] }, many[k]) { ShadowFrom = Exact, Long = 2.5f };
        for (int i = 0; i < n; i++) { var b = town.Buildings[from + i]; int turn = Kind.Turn(b.Shape), o = i * 16; Surfaces.Put(flat, o, turn * Mathf.Pi / 2, 1, b.X, b.Y, b.Z); flat[o + 12] = (turn & 1) == 0 ? b.W : b.D; flat[o + 13] = (turn & 1) == 0 ? b.D : b.W; flat[o + 14] = b.H; flat[o + 15] = Kind.Paint(b); }
        Boxes(near[kindOf[0]].SurfaceGetMaterial(0), all);
    }
    /// <summary>From this size on the screen (points of a picture 1080 high) a house throws the shadow of its own mesh, with every rim and tank; the smaller ones that of their plain blocks, all houses in one draw call.</summary>
    const float Exact = 350; Herd boxes; float[] box; int[] firstBox;
    void Boxes(Material mat, Aabb all)
    {
        var l = new List<float>(); firstBox = new int[count + 1]; var one = new float[16];
        for (int i = 0; i < count; i++)
        {
            var b = town.Buildings[from + i]; firstBox[i] = l.Count / 16; float w = b.W / 2, d = b.D / 2, h = b.H; void Add(float x0, float z0, float x1, float z1, float y0, float y1) { Array.Clear(one); one[0] = x1 - x0; one[5] = y1 - y0; one[10] = z1 - z0; one[3] = b.X + (x0 + x1) / 2; one[7] = b.Y + y0; one[11] = b.Z + (z0 + z1) / 2; one[12] = one[13] = one[14] = 1; l.AddRange(one); }
            if (Kind.Of(b.Shape) is { } k)
            {
                float kx = b.W / k.W, kz = b.D / k.D; foreach (var q in k.Blocks) Add(q.X0 * kx, q.Z0 * kz, q.X1 * kx, q.Z1 * kz, q.Y0, q.Y1);
                foreach (var q in k.Stands) if (q.Far && q.SX > 4 && q.SY > 3 && q.SZ > 4) { bool cross = (q.Turn & 1) == 1, slim = q.SY > 2 * q.SX; float wx = cross ? q.SZ : q.SX, wz = cross ? q.SX : q.SZ; void In(float t, float y0, float y1) => Add(q.X * kx - t * wx, q.Z * kz - t * wz, q.X * kx + t * wx, q.Z * kz + t * wz, q.Y + y0 * q.SY, q.Y + y1 * q.SY); In(slim ? .17f : .25f, 0, .45f); In(slim ? .07f : .13f, .45f, slim ? .78f : .7f); }   // domes, spires, slopes: two blocks, one on the other, that stay inside them with their corners too: one alone came through the slope and drew stripes of shadow on it
            }
            else if (b.Shape == 1) { Add(-w, -d, w, d, 0, 0.42f * h); Add(-0.76f * w, -0.76f * d, 0.76f * w, 0.76f * d, 0.42f * h, 0.8f * h); Add(-0.5f * w, -0.5f * d, 0.5f * w, 0.5f * d, 0.8f * h, h); }
            else if (b.Shape == 2) { Add(-w, -d, 0.1f * w, d, 0, h); Add(0.1f * w, -d, w, 0.04f * d, 0, 0.72f * h); }
            else if (b.Shape == 3) { Add(-w, -d, w, d, 0, h - 2.6f); Add(-w, -0.5f * d, w, 0.5f * d, h - 2.6f, h - 0.9f); }
            else if (b.Shape == 4) { Add(-w, -0.72f * d, w, 0.72f * d, 0, 0.94f * h); Add(-0.72f * w, -d, 0.72f * w, d, 0, 0.94f * h); Add(-0.6f * w, -0.6f * d, 0.6f * w, 0.6f * d, 0.94f * h, h); }
            else Add(-w, -d, w, d, 0, h);
        }
        box = l.ToArray(); int n = firstBox[^1] = box.Length / 16; boxes = new Herd(roof, "Boxes", all, n, 1, Array.Empty<Mesh>(), Array.Empty<float>(), Array.Empty<int>(), n, false, TownShapes.Block(mat)) { ShadowFrom = 0, Long = 2.5f };
    }
    /// <summary>Once a picture (the towns of far islands: FarTownView.Follow). shadow: metres to which the sun's shadows are drawn.</summary>
    public void Draw(Camera3D cam, float shadow)
    {
        float y = cam.GlobalPosition.Y; bool want = y > (above ? 58 : 70); if (herd == null) return; if (want != above) { above = want; foreach (var p in pieces) p.Visible = !want; }
        foreach (var q in herd) q?.Begin(cam, Quality.Now.Near, shadow); boxes.Begin(cam, Quality.Now.Near, shadow); var town1 = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(town.Buildings);
        for (int i = 0; i < off.Length; i++) if (!off[i])
        {
            ref readonly var b = ref town1[from + i]; int o = i * 16; float s = MathF.Max(b.H, 0.7f * MathF.Max(b.W, b.D)), px = boxes.Size(flat.AsSpan(o), s); if (above || px > Exact) herd[kindOf[i]].Put(i, s, flat, o, false, picture: above && !(cut != null && cut[i]));
            if (px <= Exact && px > 9) for (int j = firstBox[i]; j < firstBox[i + 1]; j++) boxes.Put(j, s, box, j * 16, false);
        }
        foreach (var q in herd) q?.End(); boxes.End();
    }
    /// <summary>A house that is open to the sky hides nothing any more; called when the city lane takes over its picture.</summary>
    public void Open(int house) { Show(house, false); if (hide[house] != null) hide[house].Visible = false; }
    /// <summary>A box a little smaller than the house, one for each of its high blocks. Each house has its own: taking one away costs nothing, building a shared one anew took up to 16 ms.</summary>
    /// <summary>The house is drawn elsewhere for a while (HouseView: with a window in it), but goes on throwing its shadow from here. Its box hides nothing meanwhile: the eye may stand inside.</summary>
    public void Cut(int house, bool on)
    {
        cut ??= new bool[count]; if (cut[house - from] == on || off != null && off[house - from]) return; Show(house, !on); cut[house - from] = on; if (off != null) off[house - from] = false;
    }
    bool[] cut;
    /// <summary>Its box hides what is behind it, or not.</summary>
    public void Blind(int house, bool on) { if (hide?[house - from] is { } h && !town.Opened.ContainsKey(house)) h.Visible = on; }
    /// <summary>Leaves a whole house out of the picture while it stands between the lens and what it looks at.</summary>
    public void Away(int house, bool away) { if (!(away ? left.Add(house) : left.Remove(house))) return; Show(house, !away); if (hide[house] != null) hide[house].Visible = !away; } readonly HashSet<int> left = new();
    void Hide(int q)
    {
        var b = town.Buildings[q]; if (b.Down > 0 || town.Opened.ContainsKey(q)) return; var v = new List<Vector3>(); var ix = new List<int>(); if (Kind.Of(b.Shape) is { } own) { foreach (var p in own.Blocks) if (p.Y1 > 9) { float kx = 0.98f * b.W / own.W, kz = 0.98f * b.D / own.D; Hide8(p.X0 * kx, p.Y0, p.Z0 * kz, p.X1 * kx, p.Y1 - 0.4f, p.Z1 * kz); } }
        else if (b.H >= 9 && b.Shape != 2) { float s = b.Shape == 4 ? 0.7f : 0.98f, h = b.Shape == 1 ? b.H * 0.42f : b.Shape == 3 ? b.H - 3 : b.H * 0.93f, w = b.W * s / 2, d = b.D * s / 2; Hide8(-w, 0, -d, w, h, d); }
        if (v.Count == 0) return; var o = new ArrayOccluder3D(); o.SetArrays(v.ToArray(), ix.ToArray()); AddChild(hide[q] = new OccluderInstance3D { Occluder = o, Position = new(b.X, b.Y, b.Z) });
        void Hide8(float x0, float y0, float z0, float x1, float y1, float z1) { int k = v.Count; for (int i = 0; i < 8; i++) v.Add(new((i & 1) != 0 ? x1 : x0, (i & 2) != 0 ? y1 : y0, (i & 4) != 0 ? z1 : z0)); foreach (int i in new[] { 0, 2, 3, 0, 3, 1, 5, 7, 6, 5, 6, 4, 4, 6, 2, 4, 2, 0, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3 }) ix.Add(k + i); }
    }
    /// <summary>Takes one house out of the picture, or puts it back: a damaged house is drawn by the city lane. Its box stops hiding what is behind it only once Building.Down is set.</summary>
    public void Show(int house, bool on)
    {
        if (off != null) off[house - from] = !on; if (cut != null) cut[house - from] = false; var (n, f, slot, mid, _) = where[house - from]; var b = town.Buildings[house]; var tr = on ? new Transform3D(new Basis(Vector3.Up, Kind.Turn(b.Shape) * Mathf.Pi / 2), new Vector3(b.X, b.Y, b.Z) - mid) : new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0)); n.SetInstanceTransform(slot, tr); f.SetInstanceTransform(slot, tr);
    }
    public void Range(float r) { foreach (var n in fine) n.VisibilityRangeEnd = 0.7f * r + 0.7071f * Piece; foreach (var n in plain) n.VisibilityRangeBegin = 0.7f * r + 0.7071f * Piece; float o = r * Small + 0.7071f * Piece; foreach (var n in fineOwn) n.VisibilityRangeEnd = o; foreach (var n in plainOwn) n.VisibilityRangeBegin = o; }
    /// <summary>Railings, awnings, furniture: how far they are drawn, as a share of the reach of the fine houses (350 m at High).</summary>
    public const float Small = 0.46f;
}
