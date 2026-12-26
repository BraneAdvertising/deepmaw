using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the houses that core/City/Breaking has opened, and the masses that fall out of them. Meshes are worked out on worker threads and handed to the card a few at a time.</summary>
public partial class HouseView : Node3D
{
    sealed class Job { public House House; public Piece Piece; public Chunk Lump; public int Version; public byte[] Cells; /* a piece or a lump needs the first alone, and there are ten to twenty of them at once: small, and it grows if it must */ public readonly RuinMesh Mesh, Plain, Dark; public Job(bool whole) { Mesh = new(whole ? 4096 : 1024); if (whole) { Plain = new(1024); Dark = new(1024); } } public ArrayMesh MadePlain, MadeDark; public readonly Ruin Ruin = new(); public Action Run; public ArrayMesh Made; }
    sealed class Drawn { /* near, with all that is in the rooms; from afar; its shadow */ public MeshInstance3D Node, Plain, Shade; /* the shadow mesh as numbers, for Together */ public float[] Pos = Array.Empty<float>(); public int[] Index = Array.Empty<int>(); /* lent; so many of them count */ public int Numbers, Corners; public float Since; public int Joined = -1; public Shadows In; public int Version = -1, Sagged = -1; public bool Busy; public int Pieces, Lumps; /* meshes that are coming; the house itself waits for the first only, or a tower's dome was seen twice for as long as its twelve lumps took */ public float Next; }
    /// <summary>A falling mass. It starts as one mesh; the lumps it breaks into are worked out while it leans, take over when it has turned a little, and slump into a pile where it lands.</summary>
    sealed class Piece { public MeshInstance3D Node; public Fall Fall; public House House; public float Rest = -1; public Chunk[] Lumps = Array.Empty<Chunk>(); public int Ready; public float Broken = -1; public bool Apart, Still; }
    sealed class Chunk { public MeshInstance3D Node; public Lump Is; public Vector3 Mid, Half, Axis, Rest; /* how much later than the first it lets go, s */ public float Late; }
    /// <summary>The shadows of all torn houses of one region in one mesh. A house that has just been bitten throws its own until it has been quiet for a while.</summary>
    sealed class Shadows { public MeshInstance3D Node; public Vector3 At; public readonly List<int> Of = new(); public bool Busy; public ArrayMesh Made; public readonly List<(int Id, int Version)> Has = new(); public readonly List<(Vector3 At, float[] Pos, int Numbers, int[] Index, int Corners)> Parts = new(); public readonly RuinMesh All = new(); /* arrays a house has replaced while they were being joined: back on the shelf afterwards */ public readonly List<(float[], int[])> Old = new(); }
    readonly Dictionary<(bool, int, int), Shadows> regions = new(); const float Quiet = 0.6f;
    void Together(float time, bool wait)
    {
        foreach (var s in regions.Values)
        {
            if (s.Made != null) { s.Node.Mesh = s.Made; s.Made.Dispose(); s.Made = null; s.Busy = false; foreach (var (a, b) in s.Old) { Lent<float>.Back(a); Lent<int>.Back(b); } s.Old.Clear(); foreach (int id in s.Of) drawn[id].Joined = -1; foreach (var (id, v) in s.Has) { var d = drawn[id]; d.Joined = v; if (d.Version == v) d.Shade.Visible = false; } }
            if (s.Busy) continue; bool news = false; foreach (int id in s.Of) { var d = drawn[id]; news |= d.Joined != d.Version && (d.Joined >= 0 /* it has changed: the old shadow of a house that has fallen made a black pit of its floor */ || time - d.Since > (wait ? 0 : Quiet)); } if (!news) continue;
            s.Busy = true; var l = s.Parts; l.Clear(); s.Has.Clear(); foreach (int id in s.Of) { var d = drawn[id]; if (d.Joined != d.Version && time - d.Since <= (wait ? 0 : Quiet)) continue; l.Add((d.Shade.Position - s.At, d.Pos, d.Numbers, d.Index, d.Corners)); s.Has.Add((id, d.Version)); }
            void Join() { var m = s.All; m.Clear(); foreach (var (at, pos, numbers, index, corners) in l) { int p0 = m.Points; for (int i = 0; i < numbers; i += 3) m.Add(pos[i] + at.X, pos[i + 1] + at.Y, pos[i + 2] + at.Z, 0, 1, 0, Face.Plaster, 0, 0, 0); for (int i = 0; i < corners; i += 3) m.Tri(p0 + index[i], p0 + index[i + 1], p0 + index[i + 2]); } s.Made = Hand(m); }
            if (wait) Join(); else Masons.Do(() => { try { Join(); } catch (Exception e) { GD.PrintErr($"ERROR shadows of torn houses: {e}"); s.Made = new ArrayMesh(); } });
        }
    }
    Shadows Region(House h) { var f = Foot(h); var key = (h.Id < Here, (int)MathF.Round(f.X / 1500), (int)MathF.Round(f.Z / 1500)); if (!regions.TryGetValue(key, out var s)) { regions[key] = s = new Shadows { Node = Put(h), At = f }; s.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; } s.Of.Add(h.Id); return s; }
    static Vector3 V(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
    readonly List<Job> held = new(), waiting = new(); const int Resting = 10; float drew;
    /// <summary>The next mesh for the picture. Every third one is a lump of a mass that is about to break or lies already: behind all others they came seconds late, and a tower lay there as one clean box.</summary>
    bool Next(int turn, out Job j)
    {
        while (lumps.TryDequeue(out j)) waiting.Add(j); int best = -1; float most = -1; for (int i = 0; i < waiting.Count; i++) { var f = waiting[i].Piece.Fall; float now = f.Landed ? 3 : f.Angle; if (now > most) { most = now; best = i; } }
        if (best >= 0 && (most > 0.4f && turn % 3 != 0 || done.IsEmpty)) { j = waiting[best]; waiting.RemoveAt(best); return true; } return done.TryDequeue(out j);
    }
    readonly Breaking breaking; readonly ShaderMaterial skin; readonly Func<int, Vector4> look; readonly Dictionary<int, Drawn> drawn = new(); readonly List<Piece> pieces = new(); readonly HashSet<int> seen = new(); readonly ConcurrentQueue<Job> done = new(), lumps = new(); /* the lumps of what falls wait until houses and whole masses are in the picture: else a house stood beside its own fall */ readonly Stack<Job> idle = new(), idlePieces = new();
    /// <summary>Called when a house is first drawn here: whoever drew it whole takes it out of its picture.</summary>
    public Action<int> Took; /* a giant's blow: the effects raise a cloud as large as goes with it */ public static Action<Blow, float> Heavy;
    readonly DustView dust = new(); public double WorstUpload; public int Triangles; int handed, over;

    public HouseView() { }
    /// <summary>look: width, depth, height, skin + seed of a building, as the shader of whole houses takes them.</summary>
    public HouseView(Breaking b, ShaderMaterial material, Func<int, Vector4> look) { breaking = b; skin = material; this.look = look; if (material == null) return; falling = new ShaderMaterial { Shader = Seen("city/ruin_fall") }; windowed = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/city/ruin_window.gdshader") }; heaped = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/city/ruin_heap.gdshader") }; foreach (var u in material.Shader.GetShaderUniformList()) { var k = u.AsGodotDictionary()["name"].AsStringName(); var v = material.GetShaderParameter(k); if (v.VariantType != Variant.Type.Nil) { falling.SetShaderParameter(k, v); windowed.SetShaderParameter(k, v); heaped.SetShaderParameter(k, v); } } }
    /* what falls has a program of its own: it is crushed on the ground, and gives way before the camera */ readonly ShaderMaterial falling, heaped;
    /// <summary>A shader of falling parts; with --mask=1 it paints them in one colour, to count what they hide.</summary>
    public static Shader Seen(string name) { var s = GD.Load<Shader>($"res://shaders/{name}.gdshader"); return Main.Arg("mask") == null ? s : new Shader { Code = s.Code.Replace("shader_type spatial;", "shader_type spatial;\n#define MASK" + (Main.Arg("nofade") != null ? "\n#define NOFADE" : "")) }; }

    public static HouseView Of(World w)
    {
        var m = Surfaces.Mat("city/ruin", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png")));
        return new HouseView(w.Breaking, m, i => { var b = w.Town.Buildings[i]; bool odd = (Kind.Turn(b.Shape) & 1) != 0; return new Vector4(odd ? b.D : b.W, odd ? b.W : b.D, b.H, Kind.Paint(b)); }) { world = w };
    }
    MoundView mounds;
    /// <summary>What stands or lies on the first island: goes into the mouth with it. Ruins on other islands stay. Here: the first house that is not on the first island.</summary>
    public readonly Node3D Home = new() { Name = "Home" }; public int Here = int.MaxValue;
    public override void _Ready() { if (world != null) now = marked = this; AddChild(dust); AddChild(Home); Home.AddChild(mounds = new MoundView(breaking.Mounds, breaking.GroundAt, heaped)); }
    public override void _ExitTree() { if (marked == this) marked = null; hurt.Free(); if (now == this) { now = null; RenderingServer.GlobalShaderParameterSet(Names.Of("look_open"), Vector4.Zero); } foreach (var c in cuts.Values) c.Mesh?.Dispose(); if (cutMade > 0 && (Main.Arg("play") ?? Main.Arg("go")) != null) GD.Print($"READY windows: {cutMade} houses made ready, at most {mostOpen} open at once, {cutAll / cutTimes:F3} ms a picture, {cutSlow} over 2 ms, worst {cutWorst:F1} ms"); if (Main.Arg("play") != null) GD.Print($"READY houses: {handed} meshes handed over, {over} pictures over 2 ms, worst {WorstUpload:F1} ms"); }
    readonly HurtMap hurt = new(); static HouseView marked; /* the marks on the houses that still stand */
    /// <summary>A giant's step or a blow shakes the houses round it: they keep the marks.</summary>
    public static void Mark(float x, float z, float r, float strength, float high) => marked?.hurt.Add(x, z, r, strength, high);
    MoundView[] farMounds;
    void FarMounds(bool wait) { var m = breaking.Mounds; farMounds ??= new MoundView[m.Lands]; for (int i = 0; i < m.Lands; i++) if (m.Far(i) is { } f) { if (farMounds[i] == null) AddChild(farMounds[i] = new MoundView(f, breaking.GroundAt, heaped)); farMounds[i].Draw(wait); } }
    MeshInstance3D sample, sampleFalls, sampleCut;
    /// <summary>In loading: a torn house and some dust at that place, so that their drawing programs exist before the first bite. EndSample takes them away.</summary>
    public void Sample(Vector3 at, float now)
    {
        if (sample == null) { var h = new House(0, 0, 0, 0, 9, 9, 9, 3); Span<int> cut = stackalloc int[64]; h.Carve(4.5f, 4.5f, 4.5f, 4.5f, 4.5f, 4.5f, 2, cut, 0, 0); var j = new Job(true) { House = h, Cells = (byte[])h.Cells.Clone() }; j.Ruin.Build(h, j.Cells, j.Mesh, false); sample = new MeshInstance3D { Mesh = Hand(j.Mesh) }; AddChild(sample); sampleFalls = new MeshInstance3D { Mesh = Hand(j.Mesh, true), Position = new(2, 0, 0) }; sample.AddChild(sampleFalls); sampleCut = new MeshInstance3D { Mesh = sample.Mesh, Position = new(-2, 0, 0), MaterialOverride = windowed }; sample.AddChild(sampleCut); { var heap = new MeshInstance3D { Mesh = sample.Mesh, Position = new(-4, 0, 0), MaterialOverride = heaped }; sample.AddChild(heap); heap.SetInstanceShaderParameter(Names.Of("house"), new Vector4(9, 9, 9, 11.3f)); } sampleCut.SetInstanceShaderParameter(Names.Of("house"), new Vector4(9, 9, 9, 11.3f)); sampleCut.SetInstanceShaderParameter(Names.Of("window"), 0.5f); sampleFalls.SetInstanceShaderParameter(Names.Of("house"), new Vector4(9, 9, 9, 11.3f)); sampleFalls.SetInstanceShaderParameter(Names.Of("pile"), new Vector4(at.Y - 4, 3, at.X, at.Z)); sample.SetInstanceShaderParameter(Names.Of("house"), new Vector4(9, 9, 9, 11.3f)); }
        sample.Position = at - new Vector3(0, 4, 0); windowed.SetShaderParameter(Names.Of("window_to"), at); windowed.SetShaderParameter(Names.Of("window_wide"), 3f); dust.Puff(at.X, at.Y, at.Z, 3, 2, 0, 0, 3, 1, now - 0.3f);
    }
    public void EndSample() { sample?.QueueFree(); sample = sampleCut = null; dust.Clear(); }
    /// <summary>A ruin's mesh at once, for pictures.</summary>
    public static ArrayMesh MeshOf(RuinMesh m, ShaderMaterial skin) { var v = new HouseView(null, skin, null); var mesh = v.Hand(m); v.Home.Free(); v.Free(); return mesh; }
    static Vector3 Foot(House h) => new(h.X0 + h.Xs[h.Nx] / 2, h.Y0, h.Z0 + h.Zs[h.Nz] / 2);
    Job Blank(House h, bool whole)
    {
        var free = whole ? idle : idlePieces; var j = free.Count > 0 ? free.Pop() : null; if (j == null) { var k = j = new Job(whole); k.Run = () => { try { k.Ruin.Build(k.House, k.Cells, k.Mesh, k.Piece != null, k.Piece != null); k.Made = Hand(k.Mesh, k.Piece != null); if (k.Piece == null) { k.Ruin.Build(k.House, k.Cells, k.Plain, false, true); k.MadePlain = Hand(k.Plain); k.Ruin.Dark(k.House, k.Cells, k.Dark); k.MadeDark = Hand(k.Dark); } } catch (Exception e) { GD.PrintErr($"ERROR ruin of house {k.House.Id}: {e}"); k.Made = new ArrayMesh(); k.MadePlain = new ArrayMesh(); k.MadeDark = new ArrayMesh(); } (k.Lump != null ? lumps : done).Enqueue(k); }; }
        j.House = h; j.Piece = null; j.Lump = null; j.Version = h.Version; if (j.Cells == null || j.Cells.Length < h.Cells.Length) j.Cells = new byte[h.Cells.Length]; return j;
    }
    void Ask(House h) { var j = Blank(h, true); Array.Copy(h.Cells, j.Cells, h.Cells.Length); Masons.Do(j.Run); }
    /// <summary>Asks for the mesh of a falling mass and of the lumps it breaks into (core/City/Lumps.cs). Returns how many meshes are coming.</summary>
    int Ask(House h, Piece p)
    {
        var f = p.Fall; Send(null, f.Rooms); p.Lumps = new Chunk[f.Lumps.Length]; for (int i = 0; i < p.Lumps.Length; i++) { var l = f.Lumps[i]; Send(p.Lumps[i] = new Chunk { Is = l, Mid = V(l.Mid), Half = V(l.Half), Axis = V(l.Axis) }, l.Rooms); } return 1 + p.Lumps.Length;
        void Send(Chunk of, int[] rooms) { var j = Blank(h, false); j.Piece = p; j.Lump = of; Array.Clear(j.Cells); foreach (int k in rooms) j.Cells[k] = 1; Masons.Do(j.Run); }
    }
    /// <summary>Threads of their own for the meshes, below all others. In the common pool twenty meshes stood before the verdict on a house (Breaking.Verdict) for which the rules wait at a set step: the step then took 20 to 30 ms.</summary>
    static class Masons
    {
        static readonly BlockingCollection<Action> line = new(); static int hired; static readonly int many = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 4);
        public static void Do(Action a)
        {
            line.Add(Crew.Of(a)); /* waited for at the end */ if (hired < many) { hired++; new System.Threading.Thread(() => { foreach (var x in line.GetConsumingEnumerable()) x(); }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "houses" }.Start(); }
        }
    }
    /* Arrays for the engine are lent and taken back: new ones for every bite are big enough to start a full collection each time (17 a minute). Sizes go in quarter steps, so that they fit again; what is over is a point nobody uses and triangles without area. */
    static class Lent<T>
    {
        static readonly ConcurrentDictionary<int, ConcurrentBag<T[]>> shelf = new();
        public static T[] Take(int n) => shelf.TryGetValue(n, out var b) && b.TryTake(out var a) ? a : new T[n];
        public static void Back(T[] a) { var b = shelf.GetOrAdd(a.Length, _ => new()); if (b.Count < 6) b.Add(a); }
    }
    static int Step(int n, int unit) { int k = unit; while (k * 2 <= n) k *= 2; int q = Math.Max(k / 4, unit); return (n + q - 1) / q * q; }
    /// <summary>Runs on a worker thread: sorting and packing the points is the dear part (up to 9 ms), putting the mesh into the picture is not.</summary>
    ArrayMesh Hand(RuinMesh m, bool falls = false)
    {
        var mesh = new ArrayMesh(); if (m.Corners == 0) return mesh; int n = m.Points, all = Step(n, 64), corners = Step(m.Corners, 192);
        var P = Lent<Vector3>.Take(all); var N = Lent<Vector3>.Take(all); var D = Lent<float>.Take(all * 4); var I = Lent<int>.Take(corners);
        for (int i = 0; i < n; i++) { P[i] = new(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]); N[i] = new(m.Nor[i * 3], m.Nor[i * 3 + 1], m.Nor[i * 3 + 2]); }
        for (int i = n; i < all; i++) { P[i] = P[0]; N[i] = N[0]; } Array.Copy(m.Data, D, n * 4); Array.Clear(D, n * 4, (all - n) * 4); Array.Copy(m.Index, I, m.Corners); Array.Clear(I, m.Corners, corners - m.Corners);
        using var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); using Variant p = P, q = N, d = D, x = I;   /* each is a copy in the engine's memory, let go when .NET collects or here. With the lent arrays .NET hardly ever collects: 1 GB a minute among falling houses */
        a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.Normal] = q; a[(int)Mesh.ArrayType.Custom0] = d; a[(int)Mesh.ArrayType.Index] = x;
        mesh.Surface(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, falls ? falling : skin);
        Lent<Vector3>.Back(P); Lent<Vector3>.Back(N); Lent<float>.Back(D); Lent<int>.Back(I); return mesh;
    }
    MeshInstance3D Put(House h) { var n = new MeshInstance3D { Position = Foot(h) }; (h.Id < Here ? Home : this).AddChild(n); n.SetInstanceShaderParameter(Names.Of("house"), look(h.Id)); n.SetInstanceShaderParameter(Names.Of("house_turn"), (float)Kind.Turn(h.Shape)); return n; }

    float reach = 160; void Reach(Drawn d) { d.Node.VisibilityRangeEnd = reach; d.Plain.VisibilityRangeBegin = reach; }
    /// <summary>How far one sees what is in the rooms.</summary>
    public void Range(float r) { reach = r; foreach (var d in drawn.Values) if (d.Node != null) Reach(d); }
    /// <summary>Once per picture. blend: how far between the last two steps.</summary>
    public void Draw(float blend, float time, bool wait = false)
    {
        breakingTime = time; skin.SetShaderParameter(Names.Of("match_time"), time); falling.SetShaderParameter(Names.Of("match_time"), time); heaped.SetShaderParameter(Names.Of("match_time"), time); mounds.Draw(wait); if (breaking.Mounds.Fields > 0) FarMounds(wait);
        dust.Time(time); foreach (var b in breaking.Blows) { float s = MathF.Cbrt(b.Rooms) * 1.5f, giant = Math.Clamp(breaking.SizeOf(b.By) / 25, 1, 5); if (giant > 1.6f && b.Rooms >= 12) Heavy?.Invoke(b, giant); if (b.Kind != BlowKind.Ray) dust.Puff(b.X, b.Y, b.Z, Math.Min(4 + b.Rooms / 6, 16), s, s * 0.8f, 1, (1.5f + s * 0.8f) * MathF.Sqrt(giant), 2.6f, time); else dust.Puff(b.X, b.Y, b.Z, 2, s, 1, 2, 1.4f + s * 0.4f, 1.8f, time); }
        foreach (var f in breaking.Landed) if (!f.Only && f.Rooms.Length >= 14)
            {   /* along the line where it came down, wider than it lies: the houses on both sides */
                float lies = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall, side = Math.Clamp(f.Wide * 0.85f + 13, 16, 44), hard = Math.Clamp(0.35f + 0.09f * MathF.Sqrt(f.Rooms.Length) * 0.5f, 0.4f, 0.95f), high = Math.Clamp(0.6f * f.Tall + 6, 9, 70); int spots = 1 + (int)(lies / 10);
                for (int i = 0; i < spots; i++) { float u = spots == 1 ? 0.5f * lies : lies * (0.15f + 0.85f * i / (spots - 1)); hurt.Add((f.Sinks ? f.MidX : f.HingeX) + f.DirX * u, (f.Sinks ? f.MidZ : f.HingeZ) + f.DirZ * u, side, hard, f.Sinks ? high : Math.Clamp((f.HingeY - f.Ground) + f.Tall * (0.95f - 0.7f * u / MathF.Max(lies, 1)) + 5, 9, 120)); } /* near its foot it passed high over the roofs, at its end it struck low */
            }
        foreach (var b in breaking.Blows) if (b.Kind != BlowKind.Bite && b.Kind != BlowKind.Fall)
            {   /* shells, blasts and rays: smaller, and black. The hole itself is the rules' */
                float up = b.Y - breaking.GroundAt(b.X, b.Z); hurt.Add(b.X, b.Z, Math.Clamp(2.4f * b.Radius + 5, 8, 40), b.Kind == BlowKind.Ray ? 0.3f : 0.55f, Math.Clamp(up + 2.5f * b.Radius + 3, 6, 120), b.Kind == BlowKind.Ray ? 0.5f : 0.75f);
            }
        hurt.Draw(time, wait);
        foreach (var f in breaking.Landed) { if (f.Rooms.Length >= Fx.Told && Fx.TellsFalls) continue; /* Fx/FxTower.cs */ float s = MathF.Min(f.Wide * 0.7f, 24), reach = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall * 0.55f, x = f.HingeX + f.DirX * reach, z = f.HingeZ + f.DirZ * reach; int n = Math.Clamp(f.Rooms.Length / 5, 5, 110); dust.Puff(x, f.Ground, z, n, s, 4 + s * 0.9f, 1.5f, 3 + s * 0.45f, 8, time, 0.5f); dust.Puff(x, f.Ground + s * 0.3f, z, n / 2, s * 0.8f, 2, 3 + f.Tall * 0.12f, 3 + s * 0.5f, 9, time, 0.8f); }
        foreach (var (id, s) in breaking.Sags)
        {
            bool over = time > s.Since + s.Lasts + 0.6f || time < s.Since - 1; if (!drawn.TryGetValue(id, out var d) || d.Node == null) { if (over) breaking.Sags.Remove(id); /* or those nobody saw stay in the list for the whole match */ continue; } float go = Math.Clamp((time - s.Since) / MathF.Max(s.Lasts, 0.1f), 0, 1); if (over) { go = 0; breaking.Sags.Remove(id); } var h = breaking.Houses[id];
            var at = new Vector4(s.X - h.Xs[h.Nx] / 2, s.Z - h.Zs[h.Nz] / 2, s.Wide, s.Y); if (d.Sagged != d.Version && go >= 1) go = 0; if (go < 1) d.Sagged = d.Version; /* a new picture of the house: what sagged is gone from it */ foreach (var n in new[] { d.Node, d.Plain }) { n.SetInstanceShaderParameter(Names.Of("sag"), at); n.SetInstanceShaderParameter(Names.Of("sag_go"), go * go); }
        }
        breaking.Blows.Clear(); breaking.Landed.Clear();
        foreach (var f in breaking.Falls) if (seen.Add(f.Id)) { var h = breaking.Houses[f.House]; if (f.Rooms.Length > 13 && !f.Only && !Fx.TellsFalls) dust.Puff(f.MidX, f.HingeY, f.MidZ, Math.Clamp(f.Rooms.Length / 8, 6, 60), f.Wide * 0.65f, f.Wide * 0.35f, 0.5f, 2 + f.Wide * 0.14f, 5, time, 0.7f); if (!drawn.TryGetValue(h.Id, out var d)) drawn[h.Id] = d = new Drawn(); var p = new Piece { Fall = f, House = h }; pieces.Add(p); d.Lumps += Ask(h, p) - 1; d.Pieces++; }
        foreach (var (id, h) in breaking.Houses) { if (!drawn.TryGetValue(id, out var d)) drawn[id] = d = new Drawn(); if (d.Busy || d.Version == h.Version || time < d.Next && !wait || atWork >= Most && !wait) continue; atWork++; d.Busy = true; d.Next = time + 0.1f; Ask(h); }
        if (wait) while (Waiting()) System.Threading.Thread.Sleep(1);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); int turn = 0; /* 180 a second, however many pictures there are */ int many = Math.Clamp((int)MathF.Round((time - drew) * 180), 3, 12); drew = time; for (int most = wait ? 1000 : many; most > 0 && Next(turn++, out var j); most--)
        {
            var d = drawn[j.House.Id];
            if (j.Piece != null) { if (j.Lump == null) d.Pieces--; else d.Lumps--; if (!j.Piece.Fall.Landed || j.Piece.Rest < 0 || pieces.Contains(j.Piece)) { var n = Put(j.House); n.Mesh = j.Made; { var f = j.Piece.Fall; bool sinks = f.Sinks; float zone = f.Only ? Math.Clamp(0.12f * f.Tall + 0.12f * f.Wide, 1.5f, 6) : sinks ? Math.Clamp(0.13f * f.Tall + 0.10f * f.Wide, 2.5f, 9) : f.Tower ? Math.Clamp(0.25f * f.Wide, 3, 8) /* the foot of the heap is ground up, no whole block stands on a corner */ : 2.2f; n.SetInstanceShaderParameter(Names.Of("pile"), new Vector4(f.Ground, zone, sinks ? f.MidX : f.MidX + f.DirX * 0.5f * f.Tall, sinks ? f.MidZ : f.MidZ + f.DirZ * 0.5f * f.Tall)); } if (j.Piece.Fall.Only) n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; if (j.Lump == null) j.Piece.Node = n; else { n.Visible = false; j.Lump.Node = n; j.Piece.Ready++; } } }
            else if (d.Pieces > 0 && !wait) { held.Add(j); most++; continue; }   // the piece first, or there would be a hole for a moment
            else { if (d.Node == null) { d.Node = Put(j.House); d.Plain = Put(j.House); d.Shade = Put(j.House); d.Node.CastShadow = d.Plain.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; d.Shade.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; d.In = Region(j.House); Reach(d); Took?.Invoke(j.House.Id); } d.Node.Mesh = j.Made; d.Plain.Mesh = j.MadePlain; d.Shade.Mesh = j.MadeDark; d.Shade.Visible = true; d.Since = time; Keep(d, j.Dark); d.Version = j.Version; d.Busy = false; atWork--; }
            j.Made.Dispose(); j.MadePlain?.Dispose(); j.MadeDark?.Dispose(); j.Made = j.MadePlain = j.MadeDark = null; (j.Plain != null ? idle : idlePieces).Push(j);   /* the node holds the mesh; our own hold on it would last until .NET collects, and it does not see how large the engine's things are */ double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; handed++; if (ms > WorstUpload) WorstUpload = ms; if (ms > 2) { over++; if (!wait) break; }
        }
        foreach (var j in held) done.Enqueue(j); held.Clear();
        Together(time, wait);
        int rest = 0; for (int i = pieces.Count - 1; i >= 0; i--) { var p = pieces[i]; Pose(p, blend); if (!p.Fall.Landed) continue; if (p.Rest < 0) p.Rest = time; float old = time - p.Rest; if (p.Lumps.Length == 0 && ++rest > Resting || time > p.Fall.GoneAt + 6 || p.Fall.Rooms.Length < 14 && !p.Fall.Only && old > 0.1f) { p.Node?.QueueFree(); foreach (var l in p.Lumps) l.Node?.QueueFree(); pieces.RemoveAt(i); } }
    }
    /// <summary>The shadow as numbers, in lent arrays; the ones before go back at once, or when nobody joins them any more.</summary>
    static void Keep(Drawn d, RuinMesh m)
    {
        if (d.Pos.Length > 0) { if (d.In.Busy) d.In.Old.Add((d.Pos, d.Index)); else { Lent<float>.Back(d.Pos); Lent<int>.Back(d.Index); } }
        d.Numbers = m.Points * 3; d.Corners = m.Corners; d.Pos = Lent<float>.Take(Step(Math.Max(d.Numbers, 192), 192)); d.Index = Lent<int>.Take(Step(Math.Max(d.Corners, 192), 192)); Array.Copy(m.Pos, d.Pos, d.Numbers); Array.Copy(m.Index, d.Index, d.Corners);
    }
    /* so many houses at once: each holds 0.4 MB and more while it is worked on, and more than there are cores only wait for each other. The others follow a picture or two later */ const int Most = 8; int atWork;
    bool Waiting() { int busy = 0; foreach (var d in drawn.Values) busy += (d.Busy ? 1 : 0) + d.Pieces + d.Lumps; return done.Count + lumps.Count + waiting.Count < busy; }
    void Pose(Piece p, float blend)
    {
        if (p.Node == null) return; var f = p.Fall; float a = Num.Lerp(f.PrevAngle, f.Angle, blend), drop = Num.Lerp(f.PrevDrop, f.Drop, blend), since = p.Rest < 0 ? 0 : breakingTime - p.Rest, gone = MathF.Max(0, breakingTime - f.GoneAt) * 2; if (f.Landed) { a = f.Angle; drop = f.Drop; }
        var axis = new Vector3(f.DirZ, 0, -f.DirX).Normalized(); var hinge = new Vector3(f.HingeX, f.HingeY, f.HingeZ); var b = new Basis(axis, a); var foot = Foot(p.House); var t = new Transform3D(b, hinge + b * (foot - hinge) - new Vector3(0, drop, 0));
        if (f.Time < f.Hold) t.Origin += new Vector3(MathF.Sin(f.Time * 61), 0, MathF.Cos(f.Time * 53)) * 0.05f * (f.Time / f.Hold);
        float apart = Math.Clamp((f.Time + since - f.Hold) / (f.Tower ? 2.6f : 0.55f), 0, 1) + Math.Clamp(since / 0.7f, 0, 1); if (apart != p.Broken) { p.Broken = apart; p.Node.SetInstanceShaderParameter(Names.Of("broken"), apart); foreach (var l in p.Lumps) l.Node?.SetInstanceShaderParameter(Names.Of("broken"), apart); }
        if (!p.Apart && p.Lumps.Length > 0 && p.Ready == p.Lumps.Length && (a > (f.Tower ? 0.8f : 0.3f) || f.Drop > (f.Tower ? 12 : f.Straight ? 0.05f : 3) || f.Landed)) { p.Apart = true; float low = 1e9f, high = -1e9f; foreach (var l in p.Lumps) { low = MathF.Min(low, l.Mid.Y); high = MathF.Max(high, l.Mid.Y); } if (f.Straight) foreach (var l in p.Lumps) l.Late = 0.30f * (l.Mid.Y - low) / MathF.Max(high - low, 3) + 0.05f * l.Is.Turn; /* one floor gives way, the ones above follow */ p.Node.Visible = false; foreach (var l in p.Lumps) l.Node.Visible = true; }
        if (!p.Apart) { if (f.Landed) t.Origin -= new Vector3(0, (f.Sinks || f.Only ? 0 : f.Tower ? 0.65f * f.Wide * MathF.Min(since / 1.6f, 1) /* its lumps are not here yet: it goes down into the heap all the same */ : MathF.Min(1.6f, f.Wide * 0.08f)) + gone, 0); p.Node.Transform = t; return; }
        // in the air the lumps work loose; on the ground each finds its own rest, half sunk into the pile, in about a second
        float k = Math.Clamp(since / 0.9f, 0, 1); k *= k * (3 - 2 * k); float loose = MathF.Min(MathF.Max(0, a - (f.Tower ? 0.8f : 0.3f)), 1) * 0.16f + (f.Straight ? 0.7f * MathF.Min(drop / 7, 1) : 0); /* what drops tumbles as it goes */
        if (k >= 1 && !p.Still) { p.Still = true; float most = 0; foreach (var l in p.Lumps) most = MathF.Max(most, l.Half.X * l.Half.Y * l.Half.Z); foreach (var l in p.Lumps) if (l.Half.X * l.Half.Y * l.Half.Z < most * 0.5f) l.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }   // in the pile only the big ones throw a shadow: every shadow is up to four more draw calls
        foreach (var l in p.Lumps)
        {
            var turn = new Basis(l.Axis, l.Is.Turn * loose) * t.Basis; var at = t * l.Mid; if (l.Late > 0) { float s = MathF.Max(0, f.Time + since - (f.Landed ? 0 : (1 - blend) / 60) - f.Hold - l.Late); at.Y += MathF.Max(0, drop - 13 * s * s); } if (k > 0)
            {
                var rest = new Basis(l.Axis, l.Is.Turn) * t.Basis; at = at.Lerp(V(l.Is.Rest), k); turn = new Basis(turn.GetRotationQuaternion().Slerp(rest.GetRotationQuaternion(), k));
            }
            if (l.Is.CrushedAt > 0) { float c = (breakingTime - l.Is.CrushedAt) * 3; at.Y -= MathF.Min(c, 1) * (l.Is.Top - f.Ground + l.Half.Length()) * 0.8f; l.Node.Visible = c < 1; }   // trodden flat
            at.Y -= gone; l.Node.Transform = new Transform3D(turn, at - turn * l.Mid);
        }
    }
    float breakingTime;   /* the time of the picture being drawn; asking the shader for it by name made up to 5000 engine handles a second */
}
