using System; using System.Collections.Generic; using System.Threading.Tasks;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>
/// Draws the islands beyond the first one (core/Scale/Isles.cs). Everything is made while the game loads and stands at its real place from the first picture, so growing past the city brings nothing in.
/// What is swallowed flies into the mouth that took it.
/// </summary>
public partial class IslesView : Node3D
{
    readonly World world; readonly Isles isles;
    readonly Dictionary<int, Node3D> land = new(); readonly Dictionary<int, (MultiMeshInstance3D node, int slot)> small = new(); MultiMesh ships;
    sealed class Fly { public Node3D Node; public bool Once; /* made for this way only */ public MultiMeshInstance3D Of; public int Slot; public Transform3D From; public Monster To; public float T, Size, Tilt; /* radians it leans over on its way: one sees the rock underneath */ public IsleTrees.Grove Grove; }
    readonly List<Fly> flying = new(); readonly Dictionary<int, IsleTrees.Grove> groves = new();
    /// <summary>What belongs to the first island (ground, streets, things): goes when that is swallowed.</summary>
    public readonly List<Node3D> OfHome = new();
    public event Action HomeTaken;
    readonly List<FarTownView> towns = new(); Dictionary<int, int> blockOf;
    /// <summary>A house of a far town is drawn by HouseView from now on.</summary>
    public void Cut(int house, bool on) { foreach (var t in towns) if (t.Has(house)) t.Cut(house, on); }
    public void Open(int house) { foreach (var t in towns) if (t.Has(house)) t.Show(house, false); }
    /// <summary>How far the fine houses of the towns reach (World/Stage.cs).</summary>
    public void Range(float r) { foreach (var t in towns) t.Range(r); }
    Node3D Block(int food)
    {
        if (world.Town is not { FarBlocks: { Length: > 0 } B }) return null; if (blockOf == null) { blockOf = new(); for (int i = 0; i < B.Length; i++) if (B[i].Food >= 0) blockOf[B[i].Food] = i; }
        if (!blockOf.TryGetValue(food, out int k)) return null; foreach (var t in towns) if (t.Has(B[k].First) && t.Take(B[k]) is { } n) { AddChild(n); return n; } return null;
    }
    void Lift(Node3D n) { apart.Add(n.GetInstanceId()); n.Visible = true; if (n is MeshInstance3D m) m.SetInstanceShaderParameter(Names.Of("lifted"), 1f); foreach (var c in n.GetChildren()) if (c is MeshInstance3D k) k.SetInstanceShaderParameter(Names.Of("lifted"), 1f); }
    /// <summary>The herds and the burning mountains.</summary>
    public StirView Stir { get; private set; }
    public IslesView() { }
    public IslesView(World w) { world = w; isles = w.Isles; }

    /// <summary>From this radius on the next sea is made: long before the eye reaches it (it begins at 55 km; a hero this big sees about 45 km, and at 55 the haze has swallowed everything).</summary>
    public const float Ahead = 230; const float PerPicture = 1.5f;   // milliseconds a picture for handing it to the card
    readonly System.Collections.Concurrent.ConcurrentQueue<Action> waiting = new(); System.Threading.Tasks.Task making; readonly System.Collections.Concurrent.ConcurrentQueue<(int i, Godot.Collections.Array a, float top)> made = new(); int due; Shader shader; ArrayMesh islet2, plainBlock, islet3; BoxMesh block; ArrayMesh[] outlines; SkiesView skies; public SkiesView Skies => skies; bool loose; float swallowed = -1; Monster by;
    /// <summary>What is left to do for the next sea; -1 not begun.</summary>
    public double MostMs { get; private set; }
    public int Left => making == null ? -1 : due + waiting.Count + (making.IsCompleted ? 0 : 1);

    public override void _Ready()
    {
        Deck.Off = false; Ball.Again();         shader = GD.Load<Shader>("res://shaders/scale/isle.gdshader"); block = new BoxMesh { Size = Vector3.One }; block.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/block.gdshader") }; outlines = FarTown.Make(block.Material); plainBlock = Plain(block); islet2 = Islet(28, 9); islet2.SurfaceSetMaterial(0, Small(shader, Core.Isles.U2 / Core.Isles.U)); islet3 = Islet(28, 9); islet3.SurfaceSetMaterial(0, Small(shader, Core.Isles.U3 / Core.Isles.U)); rough2 = (Quality.Now.Trees < 0.5f ? Islet(10, 3, 0) : Islet(16, 4, 0)); rough2.SurfaceSetMaterial(0, islet2.SurfaceGetMaterial(0)); rough3 = (Quality.Now.Trees < 0.5f ? Islet(10, 3, 0) : Islet(16, 4, 0)); rough3.SurfaceSetMaterial(0, islet3.SurfaceGetMaterial(0)); if (isles.Open) { Bitten = new BitesView(this, world); foreach (var (shape, first) in new[] { (islet2, 0), (islet3, 3) }) { var bare = BitesView.Lump(5 + first); bare.SurfaceSetMaterial(0, shape.SurfaceGetMaterial(0)); for (int k = 0; k < 3; k++) AddChild(torn[first + k] = new MeshInstance3D { Mesh = bare, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); } Speck(islet3, false); Speck(islet2, false); Speck(Woods(), false); Speck(outlines[7], true); } if (isles.Skies != null) AddChild(skies = new SkiesView(world));
        var all = isles.All; int n = all.FindIndex(o => o.Unit > 1); if (n < 0) n = all.Count; var arrays = new Godot.Collections.Array[n]; var top = new float[n]; Parallel.For(0, n, i => arrays[i] = Land(all[i], out top[i])); for (int i = 0; i < n; i++) Isle(i, arrays[i], top[i]);
        Banks.Make(isles); Stones(); if (isles.Open && Main.Arg("calm") == null /* without herds and fires: what do they cost? */) AddChild(Stir = new StirView(world));
        if (Main.Arg("noplants") == null) foreach (var q in Squares(1, 2400)) if (IsleTrees.Clumps(isles, q.of, q.mid, 4200, Rise, groves) is { } g) { AddChild(g); clumps.Add(g); far.Add(new(g, IsleTrees.FineOf(q.mid.X, q.mid.Z), IsleTrees.SpeckOf(q.mid.X, q.mid.Z), 6, 1700, q.mid)); }
        ships = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Hull(), InstanceCount = isles.Ships.Length }; var fleet = new MultiMeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Multimesh = ships, CustomAabb = new Aabb(new Vector3(-5e4f, -100, -5e4f), new Vector3(1e5f, 400, 1e5f)) }; fleet.AddToGroup(ShadowGuard.Own); this.fleet = fleet; AddChild(fleet); for (int i = 0; i < isles.Ships.Length; i++) if (isles.Ships[i].Food >= 0) small[isles.Ships[i].Food] = (fleet, i); Sail();
        if (Main.Arg("nofolk") == null) AddChild(new FarPeople(world));   // people in the towns of the first sea (game/Street/FarPeople.cs)
    }
    /* one grain of each thing of the next seas, in the ground while the match loads: their programs were built when the first of them came into the picture, 3 and 9 s in software (programs.sh from R 60 000) */
    readonly List<Node3D> specks = new(); void Speck(Mesh m, bool colours) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = colours, Mesh = m, InstanceCount = 1 }; mm.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), Vector3.Down * 5)); if (colours) mm.SetInstanceColor(0, Colors.White); var n = new MultiMeshInstance3D { Multimesh = mm }; AddChild(n); RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); specks.Add(n); }
    /// <summary>A thing is left out where it would be smaller than about three points of the picture.</summary>
    T Seen<T>(T n, float size) where T : GeometryInstance3D { n.VisibilityRangeEnd = 320 * size; seen.Add(new Low { N = n, Thing = size }); if (loose) RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return n; }
    /* On the ball (Look/Ball.cs) a far thing is drawn lower than its box says. The engine is told by how much, a few things a picture: one wide margin for all doubled the draw calls. */
    sealed class Low { public GeometryInstance3D N; public Vector2 At; public bool Known, Deep; public float Margin, Thing, Wide = -1; public Vector3 Mid, At3 = new(1e30f, 0, 0); public Aabb Box; } readonly List<Low> seen = new(); int turn;
    /* From some kilometres up (Loose) the engine is no judge of what is in the picture, and drew everything, the far side of the Earth too: 4 million triangles over the continents. The same question asked on the ball: behind the horizon, out of the picture, too small?
       A land gets its box where the ball takes it, so that the engine chooses a rougher grid by the true distance. */
    readonly HashSet<ulong> apart = new(); public int Drawn { get; private set; }
    void Cull()
    {
        if (Gone || swallowed >= 0 || Ball.K <= 0 || GetViewport()?.GetCamera3D() is not { } cam) return; var eye = cam.GlobalPosition; var look = -cam.GlobalBasis.Z; float t = MathF.Tan(cam.Fov * MathF.PI / 360), open = MathF.Atan(t * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.05f, os = MathF.Sin(open), oc = MathF.Cos(open), R = 1 / Ball.K; var c = new Vector3(Ball.At.X, -R, Ball.At.Y); var up = eye - c; float high = up.Length(), rim = high > R ? MathF.Acos(R / high) : 0; up /= high;
        float range = 700 * MathF.Max(0.3f, MathF.Min(1, Quality.Now.Trees)) * 0.577f / t; Drawn = 0; for (int i = seen.Count - 1; i >= 0; i--)
        {
            var o = seen[i]; if (!IsInstanceValid(o.N)) { seen[i] = seen[^1]; seen.RemoveAt(seen.Count - 1); continue; } if (!o.N.IsInsideTree() || o.N.IsInGroup(IsleTrees.Woods) || apart.Contains(o.N.GetInstanceId())) continue;
            if (o.Wide < 0) { var b = o.Deep ? o.Box : o.N.GetAabb(); var g = o.N.GlobalPosition; o.Mid = new Vector3(g.X + b.Position.X + b.Size.X / 2, 0, g.Z + b.Position.Z + b.Size.Z / 2); o.Wide = 0.5f * MathF.Sqrt(b.Size.X * b.Size.X + b.Size.Z * b.Size.Z); }
            var p = Ball.Of(o.Mid); var d = p - eye; float far = d.Length(), wide = o.Wide * 1.05f + 0.02f * far; var q = (p - c) / MathF.Max(1, (p - c).Length()); bool on = far - o.Wide < range * o.Thing && MathF.Acos(Math.Clamp(q.Dot(up), -1, 1)) < rim + 0.09f + o.Wide * Ball.K;
            if (on && far > wide) { float along = d.Dot(look), side = MathF.Sqrt(MathF.Max(0, far * far - along * along)); on = side * oc - along * os < wide; }
            if (o.N.Visible != on) o.N.Visible = on; if (!on) continue; Drawn++; if (!o.Deep || p.DistanceTo(o.At3) < 0.03f * far) continue; o.At3 = p; float half = 0.62f * o.Wide, low = MathF.Min(half, 0.5f * half * half * Ball.K); o.N.CustomAabb = new Aabb(p - o.N.GlobalPosition - new Vector3(half, low, half), new Vector3(2 * half, low + 2e4f, 2 * half));
        }
    }
    void Sink()
    {
        if (loose) { Cull(); return; }
        for (int i = Math.Min(24, seen.Count); i > 0; i--)
        {
            if (turn >= seen.Count) turn = 0; var o = seen[turn]; if (!IsInstanceValid(o.N)) { seen[turn] = seen[^1]; seen.RemoveAt(seen.Count - 1); if (seen.Count == 0) return; continue; } turn++;
            if (!o.Known) { if (!o.N.IsInsideTree()) continue; var p = o.N.GlobalPosition; o.At = new Vector2(p.X, p.Z); o.Known = true; } float a = MathF.Min(3, o.At.DistanceTo(Ball.At) * Ball.K), low = Ball.K <= 0 ? 0 : 1.15f * (1 - MathF.Cos(a)) / Ball.K + 20; if (MathF.Abs(low - o.Margin) > 0.08f * o.Margin + 5) { o.Margin = low; if (o.Deep) o.N.CustomAabb = new Aabb(o.Box.Position + Vector3.Down * low, o.Box.Size + new Vector3(0, low, 0)); else o.N.ExtraCullMargin = low; }
        }
    }
    /// <summary>The ground plan of a town for the shader: one point for each square.</summary>
    static void Streets(FarPlan p, ShaderMaterial m)
    {
        var px = new byte[p.N * p.N]; for (int i = 0; i < px.Length; i++) px[i] = (byte)(p.Cells[i] * 60); m.SetShaderParameter(Names.Of("plan"), ImageTexture.CreateFromImage(Image.CreateFromData(p.N, p.N, false, Image.Format.R8, px))); m.SetShaderParameter(Names.Of("plan_n"), p.N); m.SetShaderParameter(Names.Of("plan_r0"), p.R0);
        m.SetShaderParameter(Names.Of("ground_col"), Surfaces.Layers("ground_col")); if (!p.Port) return; m.SetShaderParameter(Names.Of("beach_road"), new Vector4(p.RoadX0, p.RoadZ0, p.RoadX1, p.RoadZ1)); m.SetShaderParameter(Names.Of("yard"), new Vector4(p.YardX, p.YardZ, p.YardW, p.YardD));
    }
    /// <summary>From some kilometres up a land stands far from where the engine believes (the shaders put it on the ball), farther than a margin can make good: from then on that is no judge of what is in the picture.</summary>
    bool coned; readonly List<Node3D> clumps = new(); float shaped = -1;
    /// <summary>From R 260 on an islet of the first sea is a spot in the picture, and all were round and alike: within three seconds each gets the coast and the ridges of its own that those of the later seas have. Their trees stand on the round one and go.</summary>
    void Shape(float hero, float dt)
    {
        if (shaped >= 1 || shaped < 0 && hero < 260 || spot == null) return; if (shaped < 0) { shaped = EmptyGuard.Loading || dt <= 0 ? 1 : 0; foreach (var n in clumps) if (IsInstanceValid(n)) n.Visible = false; } shaped = MathF.Min(1, shaped + dt / 3);
        for (int k = 0; k < stoneCount; k++) if (isles.Islets[k].Unit == 1) { spot[k * 16 + 12] = Number(k); spot[k * 16 + 13] = spot[k * 16 + 14] > 0 ? 0 : 1 - shaped; }
    }
    void Loose() { if (loose) return; loose = true; foreach (var n in FindChildren("*", "GeometryInstance3D", true, false)) if (!n.IsInGroup(IsleTrees.Woods) && !(Stir?.IsAncestorOf(n) ?? false)) /* without culling their range does not count either: all 1956 groves were drawn, 13.6 million triangles at R 2000 */ RenderingServer.InstanceSetIgnoreCulling(((GeometryInstance3D)n).GetInstance(), true); }
    /// <summary>For a mesh with rougher versions of itself: its box reaches down to where the ball of the Earth may take it. ExtraCullMargin would do that to all sides, and then the camera always stands in the box and the engine draws the finest version however far off it is.</summary>
    void Deep(MeshInstance3D n) { var o = seen[^1]; o.Deep = true; o.Box = n.Mesh.GetAabb(); } /* right after Seen(n); Sink() does the rest */
    void Isle(int i, Godot.Collections.Array a, float top)
    {
        var o = isles.All[i]; if (o.Food >= 0 && !isles.There(o.Food)) { rougher.TryRemove(o, out _); return; }   /* eaten before it was drawn (chapters 12 and 13): a node made for it would never be freed */ var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, a, null, rougher.TryRemove(o, out var l) ? l : null); var mat = o.Bites != null && Bitten != null ? Bitten.Dress(o) : new ShaderMaterial { Shader = shader }; mat.SetShaderParameter(Names.Of("rise"), MathF.Max(40, top)); mat.SetShaderParameter(Names.Of("unit"), o.Unit); mat.SetShaderParameter(Names.Of("home_at"), new Vector2(o.X, o.Z)); if (o.Unit == 1) CoastTables.Of(isles.Coasts).Give(mat); if (o.Plan != null) Streets(o.Plan, mat); m.SurfaceSetMaterial(0, mat);
        var n = Seen(new MeshInstance3D { Mesh = m, Position = new Vector3(o.X, 0, o.Z) }, o.R0); Deep(n); if (o.Unit > 100) n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; /* a mountain of 15 km has no shadow one could see from 400 km */ if (o.Food >= 0) land[o.Food] = n; if (Main.Arg("noplants") == null) { if (IsleTrees.Grow(o, n) is { } trees) { trees.Visible = green; far.Add(new(trees, IsleTrees.FineOf(o.X, o.Z), IsleTrees.SpeckOf(o.X, o.Z), 8, 1.2f * o.R0, new Vector3(o.X, 0, o.Z))); } } AddChild(n);
        if (o.Blocks.Count > 0 && world.Town is { FarBlocks.Length: > 0 }) { var t = new FarTownView(world.Town, i, n.Position) { Plan = o.Plan }; n.AddChild(t); towns.Add(t); }
        else if (o.Blocks.Count > 0)
        {
            // each block of houses in one of a few outlines (game/City/FarTown.cs)
            var of = new List<int>[FarTown.Count]; for (int k = 0; k < o.Blocks.Count; k++) (of[FarTown.Pick(o.Blocks[k].Tall, k * 5 + i)] ??= new()).Add(k);
            for (int q = 0; q < of.Length; q++)
            {
                if (of[q] is not { } row) continue; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = outlines[q], InstanceCount = row.Count }; var town = Seen(new MultiMeshInstance3D { Multimesh = mm }, 200); n.AddChild(town); far.Add(new(town, outlines[q], plainBlock, 45, 1.1f * o.R0, new Vector3(o.X, 0, o.Z)));
                for (int at = 0; at < row.Count; at++) { int k = row[at]; var b = o.Blocks[k]; mm.SetInstanceTransform(at, new Transform3D(new Basis(Vector3.Up, k % 2 * Mathf.Pi) * Basis.FromScale(new Vector3(b.W, b.Tall, b.D)), new Vector3(b.X - o.X, b.Y + b.Tall / 2, b.Z - o.Z))); mm.SetInstanceColor(at, Paint(k * 7 + i * 131) * 1.25f); if (b.Food >= 0) small[b.Food] = (town, at); }
            }
        }
        if (o.Patches.Count == 0) return; waiting.Enqueue(() => Forests(o, n)); foreach (int k in o.Patches) if (isles.Patches[k].City) waiting.Enqueue(() => City(o, n, k));   // one thing at a time: a whole land at once took 7 ms
    }
    void Forests(Isle o, Node3D n)
    {
        /* forests: low domes of trees; cities: a crowd of blocks, all of one patch are one thing */
        var woods = new List<int>(); foreach (int k in o.Patches) if (!isles.Patches[k].City) woods.Add(k); var wm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Woods(), InstanceCount = woods.Count }; var wn = Seen(new MultiMeshInstance3D { Multimesh = wm }, 117 * o.Unit); if (o.Unit > 100) wn.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; n.AddChild(wn);
        for (int k = 0; k < woods.Count; k++) { var q = isles.Patches[woods[k]]; if (!isles.There(q.Food)) { wm.SetInstanceTransform(k, new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), Vector3.Down * 500)); continue; } wm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, woods[k] * 1.7f).Scaled(Vector3.One * q.Size), new Vector3(q.X - o.X, q.Y, q.Z - o.Z))); if (q.Food >= 0) small[q.Food] = (wn, k); }
    }
    void City(Isle o, Node3D n, int k)
    {
            var q = isles.Patches[k]; if (!isles.There(q.Food)) return; int N = o.Unit > 100 ? 120 : Quality.Now.Trees < 0.9f ? 260 : 420; var cm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = outlines[7], InstanceCount = N }; var cn = Seen(new MultiMeshInstance3D { Multimesh = cm, Position = new Vector3(q.X - o.X, q.Y, q.Z - o.Z) }, 0.6f * q.Size); if (o.Unit > 100) cn.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; n.AddChild(cn); var r = new Rng((uint)k * 91 + 7);
            for (int j = 0; j < N; j++) { float th = j * 2.39996f, d = MathF.Sqrt((j + 0.5f) / N) * 0.92f, mid = 1 - d, w = q.Size * r.Range(0.05f, 0.085f), h = q.Size * (0.02f + 0.2f * mid * mid * r.Range(0.3f, 1)); var at = new Vector3(MathF.Cos(th) * d * q.Size, 0, MathF.Sin(th) * d * q.Size); if (o.Unit < 100) { /* on a grid of streets, with towers in the middle */ float g = 1.75f * q.Size / MathF.Sqrt(N); at.X = MathF.Round(at.X / g) * g; at.Z = MathF.Round(at.Z / g) * g; at.X += 0.16f * g * r.Range(-1, 1); at.Z += 0.16f * g * r.Range(-1, 1); w = g * r.Range(0.40f, 0.80f); h = q.Size * (0.012f + 0.26f * MathF.Pow(mid, 2.4f) * MathF.Pow(r.Next(), 1.5f)); } at.Y = Core.Isles.Ground(o, q.X + at.X - o.X, q.Z + at.Z - o.Z) - q.Y; /* of its own land: whoever has left the Earth is told -1e10 by the rules, and every city made after that rained past the hero as pale boxes */ cm.SetInstanceTransform(j, new Transform3D(Basis.FromScale(new Vector3(w, h + 0.03f * q.Size, w)), at + Vector3.Up * h * 0.5f)); cm.SetInstanceColor(j, o.Unit < 100 ? Paint(j * 7 + k * 131) * 0.58f : Paint(j * 7 + k * 131)); }
            if (q.Food >= 0) land[q.Food] = cn;
    }
    static Color Paint(int i) { uint h = (uint)i * 2654435761; return Color.FromHsv(0.05f + (h >> 8 & 255) / 2600f, 0.05f + (h >> 16 & 255) / 1700f, 0.42f + (h >> 24 & 255) / 700f); }
    /* islets in squares, so that what is out of sight costs nothing */
    IEnumerable<(Vector3 mid, List<int> of)> Squares(float unit, float side)
    {
        var s = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < isles.Islets.Count; i++) { var q = isles.Islets[i]; if (MathF.Abs(q.Unit / unit - 1) > 0.01f) continue; var key = ((int)MathF.Floor(q.X / side), (int)MathF.Floor(q.Z / side)); if (!s.TryGetValue(key, out var l)) s[key] = l = new(); l.Add(i); }
        foreach (var (k, l) in s) yield return (new Vector3((k.Item1 + 0.5f) * side, 0, (k.Item2 + 0.5f) * side), l);
    }
    void Sector((Vector3 mid, List<int> of) s)
    {
        float big = 0; foreach (int i in s.of) big = MathF.Max(big, isles.Islets[i].Size); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true /* its number: the shader makes its shape of it */, Mesh = isles.Islets[s.of[0]].Unit > 100 ? islet3 : islet2, InstanceCount = s.of.Count }; var part = Seen(new MultiMeshInstance3D { Multimesh = mm, Position = s.mid }, big);
        for (int k = 0; k < s.of.Count; k++) { var q = isles.Islets[s.of[k]]; bool there = isles.There(q.Food); mm.SetInstanceCustomData(k, new Color(Number(s.of[k]), 0, 0)); mm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, Core.Isles.IsletYaw(s.of[k])).Scaled(Vector3.One * (there ? q.Size : 1e-4f)), new Vector3(q.X, there ? 0 : -500, q.Z) - s.mid)); if (q.Food >= 0 && there) { small[q.Food] = (part, k); numberOf[q.Food] = s.of[k]; } }
        if (s.of.Count > 0) far.Add(new(part, mm.Mesh, isles.Islets[s.of[0]].Unit > 100 ? rough3 : rough2, 0.25f * big, 6000 * isles.Islets[s.of[0]].Unit, s.mid)); part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; AddChild(part);
    }
    /* islets of the later seas on their way into a mouth: without the rings that run down under water, which one saw from below as a wide disc */ readonly MeshInstance3D[] torn = new MeshInstance3D[6]; int nextTorn;
    /// <summary>What the shader makes the shape of an islet of; never 0.</summary>
    static float Number(int islet) => 1 + islet % 4099;
    readonly Dictionary<int, int> numberOf = new(); ArrayMesh rough2, rough3; /// <summary>The next sea: shapes on other threads, then a little of it to the card in every picture.</summary>
    void Prepare(float r)
    {
        if (making == null)
        {
            if (r < Ahead) return; var all = isles.All; int n = all.FindIndex(o => o.Unit > 1); if (n < 0) { making = System.Threading.Tasks.Task.CompletedTask; return; } due = all.Count - n;
            making = System.Threading.Tasks.Task.Run(Crew.Of(() => { foreach (float u in new[] { Core.Isles.U2 / Core.Isles.U, Core.Isles.U3 / Core.Isles.U }) foreach (var q in Squares(u, 12000 * u)) waiting.Enqueue(() => Sector(q)); for (int i = n; i < all.Count && !left && !Crew.Over; i++) { var a = Land(all[i], out float top); Bitten?.Lay(all[i]); made.Enqueue((i, a, top)); } }));
        }
        if (Left <= 0) return; long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        while (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds < PerPicture) { if (made.TryDequeue(out var m)) { Isle(m.i, m.a, m.top); due--; } else if (waiting.TryDequeue(out var f)) f(); else break; }
        MostMs = Math.Max(MostMs, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
    }
    volatile bool left; public override void _ExitTree() => left = true;
    readonly System.Collections.Concurrent.ConcurrentDictionary<Isle, Godot.Collections.Dictionary> rougher = new();
    /// <summary>The grid of an island with every second, fourth and eighth point: the engine takes them by the size on the screen (the number is how far off the ground may be, metres).</summary>
    static Godot.Collections.Dictionary Rougher(Isle o)
    {
        var d = new Godot.Collections.Dictionary(); int w = o.N; float H(int i, int j) => o.H[j * w + i]; for (int s = 2; s <= 8 && (w - 1) % s == 0 && (w - 1) / s >= 6; s *= 2)
        {
            var ix = new List<int>(); double err = 0; int n = 0; for (int j = 0; j + s < w; j += s) for (int i = 0; i + s < w; i += s) { int a = j * w + i, u = s * w; float top = MathF.Max(MathF.Max(H(i, j), H(i + s, j)), MathF.Max(H(i, j + s), H(i + s, j + s))); if (top < -400) continue; ix.Add(a); ix.Add(a + s); ix.Add(a + u); ix.Add(a + s); ix.Add(a + u + s); ix.Add(a + u); float e = H(i + s / 2, j + s / 2) - 0.5f * (H(i + s, j) + H(i, j + s)); if (top > 0) { err += e * e; n++; } }
            if (n > 0) d[(float)Math.Max(o.Unit > 1 ? 0.12 * s * o.Cell /* the coast moves by about so much */ : 0.08 * s * o.Cell /* it was 0.05 * s, and from R 2000 on every island was a hexagon */, 2 * Math.Sqrt(err / n))] = ix.ToArray();
        }
        return d;
    }
    ShaderMaterial Small(Shader s, float unit) { var m = new ShaderMaterial { Shader = s }; if (unit == 1) CoastTables.Of(isles.Coasts).Give(m); m.SetShaderParameter(Names.Of("rise"), 70f * unit); m.SetShaderParameter(Names.Of("unit"), unit); return m; }

    // ------------------------------------------------------------------ each picture
    void Sail() { for (int i = 0; i < isles.Ships.Length; i++) { var s = isles.Ships[i]; if (!isles.There(s.Food)) continue; var (x, z, yaw) = isles.ShipAt(i, world.Time); ships.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * s.Length), Ball.Of(new Vector3(x, 0, z)))); } }
    /// <summary>The continents, bitten off piece by piece (BitesView.cs); null where the lands are only a view.</summary>
    public BitesView Bitten { get; private set; } readonly List<MeshInstance3D> busy = new(); List<MeshInstance3D> Busy() { busy.Clear(); foreach (var f in flying) if (f.Node is MeshInstance3D m) busy.Add(m); return busy; }
    /* without an event of its own: what stood on a piece that was bitten off */
    Action<int, Monster> fell; Func<int, bool> stands; void Fell(int food, Monster by)
    {
        if (land.Remove(food, out var n)) { by ??= world.Monsters[0]; { Lift(n); flying.Add(new Fly { Node = n, From = n.GlobalTransform, To = by, Size = world.Food.Size[food] }); } }
        else if (small.Remove(food, out var s) && by != null) flying.Add(new Fly { Of = s.node, Slot = s.slot, From = s.node.GlobalTransform * s.node.Multimesh.GetInstanceTransform(s.slot), To = by, Size = world.Food.Size[food] });
    }
    /// <summary>Call before World.Events is cleared.</summary>
    public void Apply(List<SimEvent> events)
    {
        skies?.Apply(events); foreach (var e in events)
        {
            if (e.Actor < 0 && (e.Kind is EventKind.Eat or EventKind.Crush)) continue;   // a guest hears that something is gone while nobody is alive
            if (isles.Skies != null && e.Kind == EventKind.Eat && isles.Skies.Of(e.Target) == 0) { swallowed = 0; by = world.Monsters[e.Actor]; continue; }   // the Earth
            if (e.Kind is not (EventKind.Eat or EventKind.Crush) || e.Target < 0 || world.Food.Kind[e.Target] < 16) continue; var to = world.Monsters[e.Actor];
            if (e.Target == isles.Home) { HomeTaken?.Invoke(); foreach (var n in OfHome) { Lift(n); flying.Add(new Fly { Node = n, From = n.GlobalTransform, To = to, Size = e.Size }); } }
            else if (land.Remove(e.Target, out var n)) { Lift(n); flying.Add(new Fly { Node = n, From = n.GlobalTransform, To = to, Size = e.Size }); }
            else if (world.Food.Kind[e.Target] == (byte)Isles.BlockKind && Block(e.Target) is { } houses) flying.Add(new Fly { Node = houses, Once = true, From = houses.GlobalTransform, To = to, Size = e.Size });
            else if (Bites.Is(world.Food.Kind[e.Target])) { if (Bitten?.Bitten(e.Target, to, Busy()) is { } piece) flying.Add(new Fly { Node = piece, Tilt = 0.5f + e.Target % 7 * 0.12f, From = piece.Transform, To = to, Size = e.Size }); }
            else if (world.Food.Kind[e.Target] is (byte)Herds.Kind or (byte)Cyclone.Kind) Stir?.Apply(e, to);
            else if (stoneOf.Remove(e.Target, out int no))
            {
                var rock = rocks[nextRock++ % rocks.Length]; flying.RemoveAll(f => f.Node == rock); var q = isles.Islets[no]; rock.Transform = new Transform3D(new Basis(Vector3.Up, Core.Isles.IsletYaw(no)).Scaled(Vector3.One * q.Size), new Vector3(q.X, 0, q.Z)); if (shaped > 0.5f) rock.SetInstanceShaderParameter(Names.Of("own_seed"), Number(no)); rock.Visible = true;
                flying.Add(new Fly { Node = rock, From = rock.Transform, To = to, Size = e.Size, Grove = groves.Remove(e.Target, out var its) ? its : null });
            }
            else if (torn[0] != null && world.Food.Kind[e.Target] == (byte)Isles.IsletKind && small.Remove(e.Target, out var its2))
            {
                var at = its2.node.GlobalTransform * its2.node.Multimesh.GetInstanceTransform(its2.slot); its2.node.Multimesh.SetInstanceTransform(its2.slot, new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), Vector3.Down * 500)); var rock = torn[(e.Size > 1.4e4f ? 3 : 0) + nextTorn++ % 3]; flying.RemoveAll(f => f.Node == rock); RenderingServer.InstanceSetIgnoreCulling(rock.GetInstance(), true); rock.Transform = at; rock.SetInstanceShaderParameter(Names.Of("own_seed"), numberOf.TryGetValue(e.Target, out int its3) ? Number(its3) : 1f); rock.Visible = true; flying.Add(new Fly { Node = rock, Tilt = 0.5f + e.Target % 7 * 0.12f, From = at, To = to, Size = e.Size }); if (groves.Remove(e.Target, out var lone)) flying[^1].Grove = lone;
            }
            else if (small.Remove(e.Target, out var s)) { flying.Add(new Fly { Of = s.node, Slot = s.slot, From = s.node.GlobalTransform * s.node.Multimesh.GetInstanceTransform(s.slot), To = to, Size = e.Size, Grove = groves.Remove(e.Target, out var g) ? g : null }); }
        }
    }
    /// <summary>The Earth has been swallowed: no sea, no land.</summary>
    public bool Gone { get; private set; }
    bool homeOff; bool shade; MultiMeshInstance3D fleet;
    /// <summary>Many things in one node that are drawn with a light mesh once the nearest of them is small on the screen. The same node and the same places, only the mesh is exchanged; no program is built for it.</summary>
    sealed class Far { public MultiMeshInstance3D Node; public Mesh Fine, Rough; public float Size, Radius; public Vector3 Mid; public bool Is; public Far(MultiMeshInstance3D n, Mesh fine, Mesh rough, float size, float radius, Vector3 mid) { Node = n; Fine = fine; Rough = rough; Size = size; Radius = radius; Mid = mid; } }
    readonly List<Far> far = new(); int farAt;
    void Distances(Camera3D cam)
    {
        var e = cam.GlobalPosition; float focal = 540 / MathF.Tan(cam.Fov * MathF.PI / 360) * Quality.Now.Trees; for (int k = Math.Min(far.Count, 40); k > 0; k--)
        {
            if (farAt >= far.Count) farAt = 0; var f = far[farAt++]; if (!IsInstanceValid(f.Node)) { far.RemoveAt(--farAt); if (far.Count == 0) return; continue; }
            float dx = f.Mid.X - e.X, dz = f.Mid.Z - e.Z, d = MathF.Max(1, MathF.Sqrt(dx * dx + dz * dz + e.Y * e.Y) - f.Radius), px = f.Size * focal / d; bool want = px < (f.Is ? 15 : 13); if (want == f.Is) continue; f.Is = want; f.Node.Multimesh.Mesh = want ? f.Rough : f.Fine;
        }
    }
    Herd stones; float[] spot; readonly Dictionary<int, int> stoneOf = new(); readonly MeshInstance3D[] rocks = new MeshInstance3D[6]; int nextRock, stoneCount;
    /// <summary>The islets of this sea, all in one herd: only those in the picture, rougher the smaller they are on the screen, a shadow only where one can be seen.</summary>
    void Stones()
    {
        var mat = Small(shader, 1); ArrayMesh One(int a, int r) { var m = Islet(a, r); m.SurfaceSetMaterial(0, mat); return m; } var l = isles.Islets; stoneCount = l.Count; var meshes = new Mesh[] { One(28, 9), One(16, 5), One(10, 3) }; spot = new float[Math.Max(1, stoneCount) * 16]; int own = 0;
        for (int k = 0; k < stoneCount; k++) { var q = l[k]; if (q.Unit > 1) continue; own++; Surfaces.Put(spot, k * 16, Core.Isles.IsletYaw(k), q.Size, q.X, 0, q.Z); if (q.Food >= 0) stoneOf[q.Food] = k; }
        if (own > 0) stones = new Herd(this, "Islets", new Aabb(new Vector3(-6e4f, -9000, -6e4f), new Vector3(1.2e5f, 11000, 1.2e5f)), stoneCount, 2.2f, meshes, new[] { 330f, 90, 2.5f }, new[] { own, own, own }, own) { ShadowFrom = 60 };
        var bareStone = Islet(28, 9, 0); bareStone.SurfaceSetMaterial(0, mat); for (int k = 0; k < rocks.Length; k++) AddChild(rocks[k] = new MeshInstance3D { Mesh = bareStone, Visible = false });   // the one that is on its way into a mouth
    }
    /// <summary>What is smaller lies as a crumb of six points in the picture and is no meal any more: thirteen hundred of them made every sea look like a strewn floor.</summary>
    float crumb;
    void Draw(Camera3D cam) { if (stones == null) return; stones.Begin(cam, 1, Quality.ShadowReach); for (int k = 0; k < stoneCount; k++) { var q = isles.Islets[k]; if (q.Unit == 1 && q.Size > crumb && isles.There(q.Food)) stones.Put(k, q.Size, spot, k * 16, false); } stones.End(); }
    /// <summary>A block of houses as a plain box, white, so that the colour of the block shows.</summary>
    static ArrayMesh Plain(BoxMesh b) { var a = b.GetMeshArrays(); var c = new Color[((Vector3[])a[(int)Mesh.ArrayType.Vertex]).Length]; Array.Fill(c, new Color(0.84f, 0.8f, 0.76f)); var o = new Godot.Collections.Array(); o.Resize((int)Mesh.ArrayType.Max); o[(int)Mesh.ArrayType.Vertex] = a[(int)Mesh.ArrayType.Vertex]; o[(int)Mesh.ArrayType.Normal] = a[(int)Mesh.ArrayType.Normal]; o[(int)Mesh.ArrayType.Color] = c; o[(int)Mesh.ArrayType.Index] = a[(int)Mesh.ArrayType.Index]; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, o); m.SurfaceSetMaterial(0, b.Material); return m; }
    /// <summary>The islands stand a kilometre away: their shadows are worked out only for a hero whose shadows reach that far.</summary>
    bool green = true;
    /// <summary>From R 700 on the eye is 3.4 km away and a tree lower than two points of the picture: the woods of the islands go.</summary>
    void Green(bool on) { if (on == green) return; green = on; foreach (var n in GetTree().GetNodesInGroup(IsleTrees.Woods)) ((Node3D)n).Visible = on && (shaped < 0 || !clumps.Contains((Node3D)n)); }
    void Shade(bool on) { if (on == shade) return; shade = on; fleet.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; }   // the islands: Look/ShadowGuard.cs by their distance; the islets: World/Herd.cs
    /// <summary>The Earth was swallowed before the picture began (story, chapter 13).</summary>
    public void NoEarth(Monster who) { by = who; Ball.Swallow(1, new Vector2(who.X, who.Z)); Gone = Deck.Off = true; foreach (var c in GetChildren()) if (c != skies && c is Node3D q) q.Visible = false; skies?.Forget(); }
    /// <param name="ahead">false: nothing of the next sea is made in this call (tests that play on without drawing)</param>
    public void Follow(float dt, bool ahead = true)
    {
        Sink(); if (towns.Count > 0 && GetViewport()?.GetCamera3D() is { } eye) foreach (var t in towns) t.Follow(eye);
        float hero = 0; foreach (var m in world.Monsters) if (m.IsPlayer) hero = m.R; Shade(hero > 30); crumb = hero < 700 ? 0 : 0.045f * hero; Green(hero < 700); Green(hero < 700);
        if (ahead) { float r = 0; foreach (var m in world.Monsters) if (m.Alive) r = MathF.Max(r, m.R); Prepare(r); }
        if (!isles.HomeThere && !homeOff && isles.Open) { homeOff = true; if (!flying.Exists(f => OfHome.Contains(f.Node))) { HomeTaken?.Invoke(); foreach (var n in OfHome) n.Visible = false; } }
        if (!coned && spot != null && isles.Herds != null) { coned = true; foreach (int k in isles.Herds.Chain) { spot[k * 16 + 12] = Number(k); spot[k * 16 + 14] = 1; } } Shape(hero, dt); if (hero > 2000) Loose(); if (specks.Count > 0 && !EmptyGuard.Loading) { foreach (var n in specks) n.QueueFree(); specks.Clear(); } Bitten?.Follow(dt, fell ??= Fell, stands ??= land.ContainsKey);
        if (skies != null) { skies.Follow(hero, dt); if (swallowed >= 0) { swallowed += dt / 1.1f; Ball.Swallow(swallowed, new Vector2(by.X, by.Z)); if (swallowed >= 1) { swallowed = -1; Gone = Deck.Off = true; foreach (var c in GetChildren()) if (c != skies && c is Node3D q) q.Visible = false; } } }
        if (isles.Ships.Length > 0 && !Gone) Sail(); if (GetViewport().GetCamera3D() is { } cam) { Distances(cam); Draw(cam); if (!Gone) Stir?.Follow(cam, hero, dt); }
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var f = flying[i]; f.T += dt / 0.9f; float k = Num.Clamp01(f.T), up = k * k * (3 - 2 * k); var mouth = new Vector3(f.To.X + MathF.Sin(f.To.Yaw) * 0.7f * f.To.R, f.To.Y + 1.7f * f.To.R, f.To.Z + MathF.Cos(f.To.Yaw) * 0.7f * f.To.R);
            var at = f.From.Origin.Lerp(mouth, up) + Vector3.Up * MathF.Sin(k * MathF.PI) * 0.25f * f.Size; float s = MathF.Max(1e-5f, 1 - up * up); var t = new Transform3D(f.From.Basis.Scaled(Vector3.One * s), at); if (f.Tilt > 0) t.Basis = new Basis(new Vector3(MathF.Cos(f.To.Yaw), 0, -MathF.Sin(f.To.Yaw)), -f.Tilt * MathF.Min(1, 2 * k)) * t.Basis; if (f.Tilt > 0) t.Origin += Vector3.Down * 0.10f * f.Size * (1 - Num.Smooth(0.08f, 0.32f, k)); /* it comes up out of the ground while that gives way */
            if (f.Node != null) f.Node.GlobalTransform = t; else { t.Origin -= f.Of.GlobalPosition; f.Of.Multimesh.SetInstanceTransform(f.Slot, t); }
            if (f.Grove is { } g) { var move = new Transform3D(t.Basis, at) * f.From.AffineInverse(); var o = g.Of.GlobalTransform; var back = o.AffineInverse(); for (int q = 0; q < g.Stood.Length; q++) g.Of.Multimesh.SetInstanceTransform(g.First + q, back * move * o * g.Stood[q]); }   // its trees come along
            if (k < 1) continue; if (f.Node != null) { f.Node.Visible = false; if (f.Once) f.Node.QueueFree(); } flying.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------ shapes
    Godot.Collections.Array Land(Isle o, out float top)
    {
        rougher[o] = Rougher(o);
        int w = o.N; var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var c = new Color[w * w]; var ix = new List<int>(w * w * 6); top = 0; float H(int i, int j) => o.H[Math.Clamp(j, 0, w - 1) * w + Math.Clamp(i, 0, w - 1)];
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) { float x = -o.Half + i * o.Cell, z = -o.Half + j * o.Cell, h = H(i, j); int k = j * w + i; top = MathF.Max(top, h); v[k] = new Vector3(x, h, z); nn[k] = new Vector3(H(i - 1, j) - H(i + 1, j), 2 * o.Cell, H(i, j - 1) - H(i, j + 1)).Normalized(); c[k] = new Color(Num.Clamp01(o.Inland(x, z) / (100 * o.Unit)), o.Town && h is > 2 and < 14 ? 1 : 0, Num.Clamp01(2 * o.Inland(x, z) / o.R0), 1 - Urban(o, x, z)); }
        for (int j = 0; j + 1 < w; j++) for (int i = 0; i + 1 < w; i++) { int a = j * w + i; if (MathF.Max(MathF.Max(v[a].Y, v[a + 1].Y), MathF.Max(v[a + w].Y, v[a + w + 1].Y)) < -400 * MathF.Sqrt(o.Unit)) continue; ix.Add(a); ix.Add(a + 1); ix.Add(a + w); ix.Add(a + 1); ix.Add(a + w + 1); ix.Add(a + w); }
        return Pack(v, nn, c, ix.ToArray());
    }
    /// <summary>How near to a city of this land, 0 to 1: for the suburbs in the picture of the ground.</summary>
    float Urban(Isle o, float x, float z) { if (o.Unit < 2 || o.Unit > 100) return 0; float u = 0; foreach (int k in o.Patches) { var q = isles.Patches[k]; if (!q.City) continue; float dx = o.X + x - q.X, dz = o.Z + z - q.Z; u = MathF.Max(u, 1 - Num.Smooth(0.7f, 2.3f, MathF.Sqrt(dx * dx + dz * dz) / q.Size)); } return u; }
    static readonly Core.Noise bumps = new(5);
    static float Rise(float cs, float sn, float q) => Isles.IsletAt(q) * (q < 1 ? 0.8f + 0.9f * (0.5f + 0.5f * bumps.Fbm(cs * q * 3 + 4, sn * q * 3, 3)) : 1);
    /// <summary>One islet of size 1, turned and scaled for all: the dome of Isles.IsletAt.</summary>
    static ArrayMesh Islet(int A, int R, int Foot = 3)
    {
        R += Foot; float Q(int r) => r < R - Foot ? (r + 1) * 1.35f / (R - Foot) : r == R - Foot ? 2.1f : r == R - Foot + 1 ? 3.6f : 9;   // more rings run down out of sight: the shallows ended in the open water with a hard edge; the last one falls off into the deep, or a diver saw a saucer hang in the water
        var v = new Vector3[A * R + 1]; var nn = new Vector3[v.Length]; var c = new Color[v.Length]; var ix = new List<int>();
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float th = a * Num.Tau / A, q = Q(r), cs = MathF.Cos(th), sn = MathF.Sin(th), wob = Isles.IsletRim(cs, sn), h = q > 4 ? -7 : Rise(cs, sn, q); v[r * A + a] = new Vector3(cs * q * wob, h, sn * q * wob); c[r * A + a] = new Color(Num.Clamp01((1 - q) * 1.6f), 0, 0); }
        v[A * R] = new Vector3(0, 0.27f, 0); c[A * R] = Colors.Red; for (int a = 0; a < A; a++) { ix.Add(A * R); ix.Add(a); ix.Add((a + 1) % A); } for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]); for (int k = 0; k < 3; k++) nn[ix[t + k]] += f; } for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].Normalized();
        var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, Pack(v, nn, c, ix.ToArray())); return m;
    }
    ArrayMesh woods;
    /// <summary>A forest of size 1 seen from kilometres up: a rough dark carpet.</summary>
    ArrayMesh Woods()
    {
        if (woods != null) return woods; const int A = 20, R = 6; var v = new Vector3[A * R + 1]; var nn = new Vector3[v.Length]; var ix = new List<int>(); var n = new Core.Noise(9); v[A * R] = new Vector3(0, 0.055f, 0);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float th = a * Num.Tau / A, q = (r + 1f) / R, cs = MathF.Cos(th), sn = MathF.Sin(th), wob = 1 + 0.3f * n.Fbm(cs * 1.6f, sn * 1.6f, 3); v[r * A + a] = new Vector3(cs * q * wob, r == R - 1 ? -0.12f : 0.045f + 0.03f * n.Fbm(cs * q * 5, sn * q * 5, 2), sn * q * wob); }
        for (int a = 0; a < A; a++) { ix.Add(A * R); ix.Add(a); ix.Add((a + 1) % A); } for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]); for (int k = 0; k < 3; k++) nn[ix[t + k]] += f; } for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].Normalized();
        woods = new ArrayMesh(); woods.Surface(Mesh.PrimitiveType.Triangles, Pack(v, nn, new Color[v.Length], ix.ToArray())); woods.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/woods.gdshader") }); return woods;
    }
    /// <summary>A freighter of length 1, bow towards +Z.</summary>
    static ArrayMesh Hull()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); void Box(float x, float y, float z, float w, float h, float d, Color c, float bow = 1) { Vector3 P(int i) { float sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? 0 : 1, sz = (i & 4) == 0 ? -1 : 1; return new Vector3(x + sx * w / 2 * (sz > 0 ? bow : 1), y + sy * h, z + sz * d / 2); } int[] f = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 2, 6, 7, 3 }; for (int q = 0; q < f.Length; q += 4) { var n = (P(f[q + 2]) - P(f[q])).Cross(P(f[q + 1]) - P(f[q])).Normalized(); foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) { st.SetColor(c); st.SetNormal(n); st.AddVertex(P(f[q + k])); } } }
        var red = new Color(0.32f, 0.09f, 0.07f); Box(0, -0.02f, -0.06f, 0.15f, 0.07f, 0.8f, red); Box(0, -0.02f, 0.42f, 0.15f, 0.08f, 0.16f, red, 0.12f); Box(0, 0.05f, -0.38f, 0.13f, 0.1f, 0.09f, new Color(0.8f, 0.8f, 0.77f)); Color[] cs = { new(0.16f, 0.27f, 0.42f), new(0.55f, 0.24f, 0.1f), new(0.2f, 0.36f, 0.24f), new(0.5f, 0.45f, 0.36f) }; for (int i = 0; i < 8; i++) Box(0, 0.05f, -0.27f + i * 0.082f, 0.135f, 0.03f + 0.014f * (i * 5 % 3), 0.074f, cs[i * 3 % 4]);
        var m = st.Commit(); m.SurfaceSetMaterial(0, Plain(Vector3.One, 0.7f)); return m;
    }
    static ShaderMaterial Plain(Vector3 tint, float rough) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/plain.gdshader") }; m.SetShaderParameter(Names.Of("tint"), tint); m.SetShaderParameter(Names.Of("rough"), rough); return m; }
    internal static Godot.Collections.Array Pack(Vector3[] v, Vector3[] n, Color[] c, int[] ix) { var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.Index] = ix; return arr; }
}
