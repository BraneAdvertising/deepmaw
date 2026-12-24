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
    public double WorstUpload; public int Triangles;

    public HouseView() { }
    /// <summary>look: width, depth, height, skin + seed of a building, as the shader of whole houses takes them.</summary>
    public HouseView(Breaking b, ShaderMaterial material, Func<int, Vector4> look) { breaking = b; skin = material; this.look = look; }

    static Vector3 Foot(House h) => new(h.X0 + h.Nx * h.Cx / 2, h.Y0, h.Z0 + h.Nz * h.Cz / 2);
    void Ask(House h, Fall f)
    {
        var j = idle.Count > 0 ? idle.Pop() : null; if (j == null) { var k = j = new Job(); k.Run = () => { k.Ruin.Build(k.House, k.Cells, k.Mesh, k.Fall != null); Pack(k); done.Enqueue(k); }; }
        j.House = h; j.Fall = f; j.Version = h.Version; if (j.Cells == null || j.Cells.Length < h.Whole) j.Cells = new byte[h.Whole]; if (f == null) Array.Copy(h.Cells, j.Cells, h.Whole); else { Array.Clear(j.Cells); foreach (int k in f.Rooms) j.Cells[k] = 1; }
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
    MeshInstance3D Put(House h) { var n = new MeshInstance3D { Position = Foot(h) }; AddChild(n); n.SetInstanceShaderParameter(Names.Of("house"), look(h.Id)); return n; }

    /// <summary>Once per picture. blend: how far between the last two steps.</summary>
    public void Draw(float blend, float time, bool wait = false)
    {
        skin.SetShaderParameter(Names.Of("match_time"), time); breaking.Blows.Clear(); breaking.Landed.Clear();
        foreach (var f in breaking.Falls) if (seen.Add(f.Id)) { var h = breaking.Houses[f.House]; if (!drawn.TryGetValue(h.Id, out var d)) drawn[h.Id] = d = new Drawn(); d.Pieces++; Ask(h, f); }
        foreach (var (id, h) in breaking.Houses) { if (!drawn.TryGetValue(id, out var d)) drawn[id] = d = new Drawn(); if (d.Busy || d.Version == h.Version) continue; d.Busy = true; Ask(h, null); }
        if (wait) while (Waiting()) System.Threading.Thread.Sleep(1);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int most = wait ? 1000 : 3; most > 0 && done.TryDequeue(out var j); most--)
        {
            var d = drawn[j.House.Id];
            if (j.Fall != null) { var n = Put(j.House); n.Mesh = Hand(j); pieces.Add(new Piece { Node = n, Fall = j.Fall, House = j.House }); d.Pieces--; }
            else if (d.Pieces > 0 && !wait) { done.Enqueue(j); if (done.Count == 1) break; continue; }   // the piece first, or there would be a hole for a moment
            else { d.Node ??= Put(j.House); d.Node.Mesh = Hand(j); d.Version = j.Version; d.Busy = false; }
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
