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
    sealed class Job { public House House; public Piece Piece; public Lump Lump; public int Version; public byte[] Cells; public readonly RuinMesh Mesh = new(); public readonly Ruin Ruin = new(); public Action Run; public ArrayMesh Made; }
    sealed class Drawn { public MeshInstance3D Node; public int Version = -1; public bool Busy; public int Pieces; public float Next; }
    /// <summary>A falling mass. It starts as one mesh; the lumps it breaks into are worked out while it leans, take over when it has turned a little, and slump into a pile where it lands.</summary>
    sealed class Piece { public MeshInstance3D Node; public Fall Fall; public House House; public float Rest = -1; public Lump[] Lumps = Array.Empty<Lump>(); public int Ready; public bool Apart, Still; }
    sealed class Lump { public MeshInstance3D Node; public Vector3 Mid, Half, Axis; public float Turn; }
    const int Resting = 8, Lumps = 12; const float RestFor = 70;
    readonly Breaking breaking; readonly ShaderMaterial skin; readonly Func<int, Vector4> look; readonly Dictionary<int, Drawn> drawn = new(); readonly List<Piece> pieces = new(); readonly HashSet<int> seen = new(); readonly ConcurrentQueue<Job> done = new(); readonly Stack<Job> idle = new();
    /// <summary>Called when a house is first drawn here: whoever drew it whole takes it out of its picture.</summary>
    public Action<int> Took;
    readonly DustView dust = new(); public double WorstUpload; public int Triangles; int handed, over;

    public HouseView() { }
    /// <summary>look: width, depth, height, skin + seed of a building, as the shader of whole houses takes them.</summary>
    public HouseView(Breaking b, ShaderMaterial material, Func<int, Vector4> look) { breaking = b; skin = material; this.look = look; }

    public static HouseView Of(World w)
    {
        var m = Surfaces.Mat("city/ruin", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")));
        return new HouseView(w.Breaking, m, i => { var b = w.Town.Buildings[i]; return new Vector4(b.W, b.D, b.H, b.Skin + b.Seed); });
    }
    MoundView mounds;
    public override void _Ready() { AddChild(dust); AddChild(mounds = new MoundView(breaking.Mounds, breaking.GroundAt, skin)); }
    public override void _ExitTree() { if (Main.Arg("play") != null) GD.Print($"READY houses: {handed} meshes handed over, {over} pictures over 2 ms, worst {WorstUpload:F1} ms"); }
    MeshInstance3D sample;
    /// <summary>In loading: a torn house and some dust at that place, so that their drawing programs exist before the first bite. EndSample takes them away.</summary>
    public void Sample(Vector3 at, float now)
    {
        if (sample == null) { var h = new House(0, 0, 0, 0, 9, 9, 9, 3); Span<int> cut = stackalloc int[64]; h.Carve(4.5f, 4.5f, 4.5f, 4.5f, 4.5f, 4.5f, 2, cut, 0, 0); var j = new Job { House = h, Cells = (byte[])h.Cells.Clone() }; j.Ruin.Build(h, j.Cells, j.Mesh, false); sample = new MeshInstance3D { Mesh = Hand(j.Mesh) }; AddChild(sample); sample.SetInstanceShaderParameter("house", new Vector4(9, 9, 9, 11.3f)); }
        sample.Position = at - new Vector3(0, 4, 0); dust.Puff(at.X, at.Y, at.Z, 3, 2, 0, 0, 3, 1, now - 0.3f);
    }
    public void EndSample() { sample?.QueueFree(); sample = null; dust.Clear(); }
    static Vector3 Foot(House h) => new(h.X0 + h.Xs[h.Nx] / 2, h.Y0, h.Z0 + h.Zs[h.Nz] / 2);
    Job Blank(House h)
    {
        var j = idle.Count > 0 ? idle.Pop() : null; if (j == null) { var k = j = new Job(); k.Run = () => { try { k.Ruin.Build(k.House, k.Cells, k.Mesh, k.Piece != null); k.Made = Hand(k.Mesh); } catch (Exception e) { GD.PrintErr($"ERROR ruin of house {k.House.Id}: {e}"); k.Made = new ArrayMesh(); } done.Enqueue(k); }; }
        j.House = h; j.Piece = null; j.Lump = null; j.Version = h.Version; if (j.Cells == null || j.Cells.Length < h.Cells.Length) j.Cells = new byte[h.Cells.Length]; return j;
    }
    void Ask(House h) { var j = Blank(h); Array.Copy(h.Cells, j.Cells, h.Cells.Length); Task.Run(j.Run); }
    /// <summary>Asks for the mesh of a falling mass and of the lumps it will break into: every room goes to the nearest of a few seeds, and some of those on the seams are crushed. Returns how many meshes are coming.</summary>
    int Ask(House h, Piece p)
    {
        var f = p.Fall; var j = Blank(h); j.Piece = p; Array.Clear(j.Cells); foreach (int k in f.Rooms) j.Cells[k] = 1; Task.Run(j.Run); int rooms = f.Rooms.Length; if (rooms < 24) return 1;
        int n = Math.Clamp(2 + rooms / 28, 2, Lumps); var seeds = new Vector3[n]; var foot = Foot(h); for (int i = 0; i < n; i++) seeds[i] = Mid(h, f.Rooms[(int)((i + h.Hash(f.Id, i, 21)) / n * rooms)], foot);
        var parts = new Job[n]; var lo = new Vector3[n]; var hi = new Vector3[n]; var count = new int[n]; for (int i = 0; i < n; i++) { parts[i] = Blank(h); Array.Clear(parts[i].Cells); lo[i] = Vector3.One * 1e6f; hi[i] = -lo[i]; }
        var half = new Vector3(h.Cx, h.Cy, h.Cz) * 0.5f; foreach (int k in f.Rooms)
        {
            var q = Mid(h, k, foot); int at = 0; float d1 = 1e9f, d2 = 1e9f; for (int i = 0; i < n; i++) { float d = q.DistanceTo(seeds[i]); if (d < d1) { d2 = d1; d1 = d; at = i; } else if (d < d2) d2 = d; }
            if (d2 - d1 < 3.2f && h.Hash(f.Id, k, 22) < 0.45f) continue; parts[at].Cells[k] = 1; count[at]++; lo[at] = lo[at].Min(q - half); hi[at] = hi[at].Max(q + half);
        }
        var made = new List<Lump>(n); for (int i = 0; i < n; i++) { if (count[i] == 0) { idle.Push(parts[i]); continue; } float w = h.Hash(f.Id, i, 23) * Num.Tau; var l = new Lump { Mid = (lo[i] + hi[i]) / 2, Half = (hi[i] - lo[i]) / 2, Axis = new Vector3(MathF.Cos(w), 0.4f * (h.Hash(f.Id, i, 24) - 0.5f), MathF.Sin(w)).Normalized(), Turn = 0.12f + 0.38f * h.Hash(f.Id, i, 25) }; made.Add(l); parts[i].Piece = p; parts[i].Lump = l; Task.Run(parts[i].Run); }
        p.Lumps = made.ToArray(); return 1 + p.Lumps.Length;
    }
    static Vector3 Mid(House h, int k, Vector3 foot) { var (x, y, z) = h.Middle(k); return new Vector3(x, y, z) - foot; }
    /* Arrays for the engine are lent and taken back: new ones for every bite are big enough to start a full collection each time (17 a minute). Sizes go in quarter steps, so that they fit again; what is over is a point nobody uses and triangles without area. */
    static class Lent<T>
    {
        static readonly ConcurrentDictionary<int, ConcurrentBag<T[]>> shelf = new();
        public static T[] Take(int n) => shelf.TryGetValue(n, out var b) && b.TryTake(out var a) ? a : new T[n];
        public static void Back(T[] a) { var b = shelf.GetOrAdd(a.Length, _ => new()); if (b.Count < 6) b.Add(a); }
    }
    static int Step(int n, int unit) { int k = unit; while (k * 2 <= n) k *= 2; int q = Math.Max(k / 4, unit); return (n + q - 1) / q * q; }
    /// <summary>Runs on a worker thread: sorting and packing the points is the dear part (up to 9 ms), putting the mesh into the picture is not.</summary>
    ArrayMesh Hand(RuinMesh m)
    {
        var mesh = new ArrayMesh(); if (m.Corners == 0) return mesh; int n = m.Points, all = Step(n, 64), corners = Step(m.Corners, 192);
        var P = Lent<Vector3>.Take(all); var N = Lent<Vector3>.Take(all); var D = Lent<float>.Take(all * 4); var I = Lent<int>.Take(corners);
        for (int i = 0; i < n; i++) { P[i] = new(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]); N[i] = new(m.Nor[i * 3], m.Nor[i * 3 + 1], m.Nor[i * 3 + 2]); }
        for (int i = n; i < all; i++) { P[i] = P[0]; N[i] = N[0]; } Array.Copy(m.Data, D, n * 4); Array.Clear(D, n * 4, (all - n) * 4); Array.Copy(m.Index, I, m.Corners); Array.Clear(I, m.Corners, corners - m.Corners);
        using var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = N; a[(int)Mesh.ArrayType.Custom0] = D; a[(int)Mesh.ArrayType.Index] = I;   // the engine takes copies
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, skin);
        Lent<Vector3>.Back(P); Lent<Vector3>.Back(N); Lent<float>.Back(D); Lent<int>.Back(I); return mesh;
    }
    MeshInstance3D Put(House h) { var n = new MeshInstance3D { Position = Foot(h) }; AddChild(n); n.SetInstanceShaderParameter(Names.Of("house"), look(h.Id)); return n; }

    /// <summary>Once per picture. blend: how far between the last two steps.</summary>
    public void Draw(float blend, float time, bool wait = false)
    {
        skin.SetShaderParameter(Names.Of("match_time"), time); mounds.Draw(wait);
        dust.Time(time); foreach (var b in breaking.Blows) { float s = MathF.Cbrt(b.Rooms) * 1.5f; if (b.Kind != BlowKind.Ray) dust.Puff(b.X, b.Y, b.Z, Math.Min(4 + b.Rooms / 6, 16), s, s * 0.8f, 1, 1.5f + s * 0.8f, 2.6f, time); else dust.Puff(b.X, b.Y, b.Z, 2, s, 1, 2, 1.4f + s * 0.4f, 1.8f, time); }
        foreach (var f in breaking.Landed) { float s = MathF.Min(f.Wide * 0.7f, 24), reach = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall * 0.55f, x = f.HingeX + f.DirX * reach, z = f.HingeZ + f.DirZ * reach; int n = Math.Clamp(f.Rooms.Length / 5, 5, 110); dust.Puff(x, f.Ground, z, n, s, 4 + s * 0.9f, 1.5f, 3 + s * 0.45f, 8, time, 0.5f); dust.Puff(x, f.Ground + s * 0.3f, z, n / 2, s * 0.8f, 2, 3 + f.Tall * 0.12f, 3 + s * 0.5f, 9, time, 0.8f); }
        breaking.Blows.Clear(); breaking.Landed.Clear();
        foreach (var f in breaking.Falls) if (seen.Add(f.Id)) { var h = breaking.Houses[f.House]; if (f.Rooms.Length > 13) dust.Puff(f.MidX, f.HingeY, f.MidZ, Math.Clamp(f.Rooms.Length / 8, 6, 60), f.Wide * 0.65f, f.Wide * 0.35f, 0.5f, 2 + f.Wide * 0.14f, 5, time, 0.7f); if (!drawn.TryGetValue(h.Id, out var d)) drawn[h.Id] = d = new Drawn(); var p = new Piece { Fall = f, House = h }; pieces.Add(p); d.Pieces += Ask(h, p); }
        foreach (var (id, h) in breaking.Houses) { if (!drawn.TryGetValue(id, out var d)) drawn[id] = d = new Drawn(); if (d.Busy || d.Version == h.Version || time < d.Next && !wait) continue; d.Busy = true; d.Next = time + 0.1f; Ask(h); }
        if (wait) while (Waiting()) System.Threading.Thread.Sleep(1);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int most = wait ? 1000 : 3; most > 0 && done.TryDequeue(out var j); most--)
        {
            var d = drawn[j.House.Id];
            if (j.Piece != null) { d.Pieces--; if (!j.Piece.Fall.Landed || j.Piece.Rest < 0 || pieces.Contains(j.Piece)) { var n = Put(j.House); n.Mesh = j.Made; if (j.Lump == null) j.Piece.Node = n; else { n.Visible = false; j.Lump.Node = n; j.Piece.Ready++; } } }
            else if (d.Pieces > 0 && !wait) { done.Enqueue(j); if (done.Count == 1) break; continue; }   // the piece first, or there would be a hole for a moment
            else { if (d.Node == null) { d.Node = Put(j.House); Took?.Invoke(j.House.Id); } d.Node.Mesh = j.Made; d.Version = j.Version; d.Busy = false; }
            j.Made = null; idle.Push(j); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; handed++; if (ms > WorstUpload) WorstUpload = ms; if (ms > 2) { over++; if (!wait) break; }
        }
        int rest = 0; for (int i = pieces.Count - 1; i >= 0; i--) { var p = pieces[i]; Pose(p, blend); if (!p.Fall.Landed) continue; if (p.Rest < 0) p.Rest = time; float old = time - p.Rest; if (++rest > Resting || old > RestFor + 6 || p.Fall.Rooms.Length < 14 && old > 0.1f) { p.Node?.QueueFree(); foreach (var l in p.Lumps) l.Node?.QueueFree(); pieces.RemoveAt(i); } }
    }
    bool Waiting() { int busy = 0; foreach (var d in drawn.Values) busy += (d.Busy ? 1 : 0) + d.Pieces; return done.Count < busy; }
    void Pose(Piece p, float blend)
    {
        if (p.Node == null) return; var f = p.Fall; float a = Num.Lerp(f.PrevAngle, f.Angle, blend), drop = Num.Lerp(f.PrevDrop, f.Drop, blend), since = p.Rest < 0 ? 0 : breakingTime - p.Rest, gone = MathF.Max(0, since - RestFor) * 2; if (f.Landed) { a = f.Angle; drop = f.Drop; }
        var axis = new Vector3(f.DirZ, 0, -f.DirX).Normalized(); var hinge = new Vector3(f.HingeX, f.HingeY, f.HingeZ); var b = new Basis(axis, a); var foot = Foot(p.House); var t = new Transform3D(b, hinge + b * (foot - hinge) - new Vector3(0, drop, 0));
        if (f.Time < f.Hold) t.Origin += new Vector3(MathF.Sin(f.Time * 61), 0, MathF.Cos(f.Time * 53)) * 0.05f * (f.Time / f.Hold);
        if (!p.Apart && p.Lumps.Length > 0 && p.Ready == p.Lumps.Length && (a > 0.3f || f.Drop > 3 || f.Landed)) { p.Apart = true; p.Node.Visible = false; foreach (var l in p.Lumps) l.Node.Visible = true; }
        if (!p.Apart) { if (f.Landed) t.Origin -= new Vector3(0, MathF.Min(1.6f, f.Wide * 0.08f) + gone, 0); p.Node.Transform = t; return; }
        // in the air the lumps work loose; on the ground each finds its own rest, half sunk into the pile, in about a second
        float k = Math.Clamp(since / 0.9f, 0, 1); k *= k * (3 - 2 * k); var heart = t * new Vector3(0, f.MidY - foot.Y, 0); float loose = MathF.Min(MathF.Max(0, a - 0.3f), 1) * 0.16f;
        if (k >= 1 && !p.Still) { p.Still = true; float most = 0; foreach (var l in p.Lumps) most = MathF.Max(most, l.Half.X * l.Half.Y * l.Half.Z); foreach (var l in p.Lumps) if (l.Half.X * l.Half.Y * l.Half.Z < most * 0.5f) l.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }   // in the pile only the big ones throw a shadow: every shadow is up to four more draw calls
        foreach (var l in p.Lumps)
        {
            var turn = new Basis(l.Axis, l.Turn * loose) * t.Basis; var at = t * l.Mid; if (k > 0)
            {
                var rest = new Basis(l.Axis, l.Turn) * t.Basis; float e = MathF.Abs(rest.X.Y) * l.Half.X + MathF.Abs(rest.Y.Y) * l.Half.Y + MathF.Abs(rest.Z.Y) * l.Half.Z, y = f.Ground + MathF.Max(e * 0.35f, (at.Y - f.Ground) * 0.3f); var off = at - heart; off.Y = 0;
                at = at.Lerp(new Vector3(at.X, MathF.Min(at.Y, y), at.Z) + off * 0.14f, k); turn = new Basis(turn.GetRotationQuaternion().Slerp(rest.GetRotationQuaternion(), k));
            }
            at.Y -= gone; l.Node.Transform = new Transform3D(turn, at - turn * l.Mid);
        }
    }
    float breakingTime => (float)(skin.GetShaderParameter("match_time").AsDouble());
}
