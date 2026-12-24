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
    sealed class Job { public House House; public Fall Fall; public int Version; public byte[] Cells; public readonly RuinMesh Mesh = new(); public readonly Ruin Ruin = new(); public Action Run; public Vector3[] P, N; public float[] D; public int[] I; }
    sealed class Drawn { public MeshInstance3D Node; public int Version = -1; public bool Busy; public int Pieces; }
    sealed class Piece { public MeshInstance3D Node; public Fall Fall; public House House; public float Rest; }
    const int Resting = 10; const float RestFor = 70;
    readonly Breaking breaking; readonly ShaderMaterial skin; readonly Func<int, Vector4> look; readonly Dictionary<int, Drawn> drawn = new(); readonly List<Piece> pieces = new(); readonly HashSet<int> seen = new(); readonly ConcurrentQueue<Job> done = new(); readonly Stack<Job> idle = new();
    /// <summary>Called when a house is first drawn here: whoever drew it whole takes it out of its picture.</summary>
    public Action<int> Took;
    readonly DustView dust = new(); public double WorstUpload; public int Triangles;

    public HouseView() { }
    /// <summary>look: width, depth, height, skin + seed of a building, as the shader of whole houses takes them.</summary>
    public HouseView(Breaking b, ShaderMaterial material, Func<int, Vector4> look) { breaking = b; skin = material; this.look = look; }

    public static HouseView Of(World w)
    {
        var m = Surfaces.Mat("city/ruin", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")));
        return new HouseView(w.Breaking, m, i => { var b = w.Town.Buildings[i]; return new Vector4(b.W, b.D, b.H, b.Skin + b.Seed); });
    }
    public override void _Ready()
    {
        AddChild(dust); /* one triangle of a broken house while the game loads, under the ground: the drawing programs of the first house that breaks are made then, not in the fight (tools/port/programs.sh found three) */
        AddChild(sample = new MeshInstance3D { Position = new Vector3(0, -30, 0), Mesh = Hand(new Job { P = new[] { Vector3.Zero, Vector3.Right, Vector3.Forward }, N = new[] { Vector3.Up, Vector3.Up, Vector3.Up }, D = new float[12], I = new[] { 0, 1, 2 } }) }); sample.SetInstanceShaderParameter("house", new Vector4(1, 1, 1, 0));
    }
    MeshInstance3D sample;
    static Vector3 Foot(House h) => new(h.X0 + h.Xs[h.Nx] / 2, h.Y0, h.Z0 + h.Zs[h.Nz] / 2);
    void Ask(House h, Fall f)
    {
        var j = idle.Count > 0 ? idle.Pop() : null; if (j == null) { var k = j = new Job(); k.Run = () => { k.Ruin.Build(k.House, k.Cells, k.Mesh, k.Fall != null); Pack(k); done.Enqueue(k); }; }
        j.House = h; j.Fall = f; j.Version = h.Version; if (j.Cells == null || j.Cells.Length < h.Cells.Length) j.Cells = new byte[h.Cells.Length]; if (f == null) Array.Copy(h.Cells, j.Cells, h.Cells.Length); else { Array.Clear(j.Cells); foreach (int k in f.Rooms) j.Cells[k] = 1; }
        Task.Run(j.Run);
    }
    static void Pack(Job j)
    {
        var m = j.Mesh; int n = m.Points; j.P = new Vector3[n]; j.N = new Vector3[n]; j.D = new float[n * 4]; j.I = new int[m.Corners]; for (int i = 0; i < n; i++) { j.P[i] = new(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]); j.N[i] = new(m.Nor[i * 3], m.Nor[i * 3 + 1], m.Nor[i * 3 + 2]); }
        Array.Copy(m.Data, j.D, n * 4); Array.Copy(m.Index, j.I, m.Corners);
    }
    ArrayMesh Hand(Job j)
    {
        var mesh = new ArrayMesh(); if (j.I.Length == 0) return mesh; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = j.P; a[(int)Mesh.ArrayType.Normal] = j.N; a[(int)Mesh.ArrayType.Custom0] = j.D; a[(int)Mesh.ArrayType.Index] = j.I;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, skin); return mesh;
    }
    MeshInstance3D Put(House h) { var n = new MeshInstance3D { Position = Foot(h) }; AddChild(n); n.SetInstanceShaderParameter("house", look(h.Id)); return n; }

    /// <summary>Once per picture. blend: how far between the last two steps.</summary>
    public void Draw(float blend, float time, bool wait = false)
    {
        skin.SetShaderParameter("match_time", time); if (sample != null && time > 3) { sample.QueueFree(); sample = null; }
        dust.Time(time); foreach (var b in breaking.Blows) { float s = MathF.Cbrt(b.Rooms) * 1.5f; if (b.Kind != BlowKind.Ray) dust.Puff(b.X, b.Y, b.Z, Math.Min(4 + b.Rooms / 6, 16), s, s * 0.8f, 1, 1.5f + s * 0.8f, 2.6f, time); else dust.Puff(b.X, b.Y, b.Z, 2, s, 1, 2, 1.4f + s * 0.4f, 1.8f, time); }
        foreach (var f in breaking.Landed) { float s = MathF.Min(f.Wide * 0.7f, 24), reach = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall * 0.55f, x = f.HingeX + f.DirX * reach, z = f.HingeZ + f.DirZ * reach; int n = Math.Clamp(f.Rooms.Length / 5, 5, 110); dust.Puff(x, f.Ground, z, n, s, 4 + s * 0.9f, 1.5f, 3 + s * 0.45f, 8, time, 0.5f); dust.Puff(x, f.Ground + s * 0.3f, z, n / 2, s * 0.8f, 2, 3 + f.Tall * 0.12f, 3 + s * 0.5f, 9, time, 0.8f); }
        breaking.Blows.Clear(); breaking.Landed.Clear();
        foreach (var f in breaking.Falls) if (seen.Add(f.Id)) { var h = breaking.Houses[f.House]; if (f.Rooms.Length > 13) dust.Puff(f.MidX, f.HingeY, f.MidZ, Math.Clamp(f.Rooms.Length / 8, 6, 60), f.Wide * 0.65f, f.Wide * 0.35f, 0.5f, 2 + f.Wide * 0.14f, 5, time, 0.7f); if (!drawn.TryGetValue(h.Id, out var d)) drawn[h.Id] = d = new Drawn(); d.Pieces++; Ask(h, f); }
        foreach (var (id, h) in breaking.Houses) { if (!drawn.TryGetValue(id, out var d)) drawn[id] = d = new Drawn(); if (d.Busy || d.Version == h.Version) continue; d.Busy = true; Ask(h, null); }
        if (wait) while (Waiting()) System.Threading.Thread.Sleep(1);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int most = wait ? 1000 : 3; most > 0 && done.TryDequeue(out var j); most--)
        {
            var d = drawn[j.House.Id];
            if (j.Fall != null) { var n = Put(j.House); n.Mesh = Hand(j); pieces.Add(new Piece { Node = n, Fall = j.Fall, House = j.House }); d.Pieces--; }
            else if (d.Pieces > 0 && !wait) { done.Enqueue(j); if (done.Count == 1) break; continue; }   // the piece first, or there would be a hole for a moment
            else { if (d.Node == null) { d.Node = Put(j.House); Took?.Invoke(j.House.Id); } d.Node.Mesh = Hand(j); d.Version = j.Version; d.Busy = false; }
            idle.Push(j); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; WorstUpload = Math.Max(WorstUpload, ms); if (ms > 2 && !wait) break;
        }
        int rest = 0; for (int i = pieces.Count - 1; i >= 0; i--) { var p = pieces[i]; Pose(p, blend); if (!p.Fall.Landed) continue; if (p.Rest == 0) p.Rest = time; float old = time - p.Rest; if (++rest > Resting || old > RestFor + 6 || p.Fall.Rooms.Length < 14 && old > 0.1f) { p.Node.QueueFree(); pieces.RemoveAt(i); } }
    }
    bool Waiting() { int busy = 0; foreach (var d in drawn.Values) busy += (d.Busy ? 1 : 0) + d.Pieces; return done.Count < busy; }
    void Pose(Piece p, float blend)
    {
        var f = p.Fall; float a = Num.Lerp(f.PrevAngle, f.Angle, blend), drop = Num.Lerp(f.PrevDrop, f.Drop, blend); if (f.Landed) { a = f.Angle; drop = f.Drop + MathF.Min(1.6f, f.Wide * 0.08f) + (p.Rest > 0 ? MathF.Max(0, breakingTime - p.Rest - RestFor) * f.Tall * 0.3f : 0); }
        var axis = new Vector3(f.DirZ, 0, -f.DirX).Normalized(); var hinge = new Vector3(f.HingeX, f.HingeY, f.HingeZ); var b = new Basis(axis, a); var foot = Foot(p.House); p.Node.Transform = new Transform3D(b, hinge + b * (foot - hinge) - new Vector3(0, drop, 0));
        if (f.Time < f.Hold) p.Node.Position += new Vector3(MathF.Sin(f.Time * 61), 0, MathF.Cos(f.Time * 53)) * 0.05f * (f.Time / f.Hold);
    }
    float breakingTime => (float)(skin.GetShaderParameter("match_time").AsDouble());
}
