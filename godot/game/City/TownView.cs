using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the houses of the town: pieces of 200 m, each kind of house in two versions (fine near, plain far), and boxes that hide what lies behind them.
/// A house that something breaks is taken out of here and drawn by HouseView.</summary>
public partial class TownView : Node3D
{
    const float Piece = 200; readonly Town town; readonly List<GeometryInstance3D> fine = new(), plain = new(); (MultiMesh a, MultiMesh b, int slot, Vector3 mid, (int, int) at)[] where; readonly Dictionary<(int, int), OccluderInstance3D> hide = new();
    public TownView() { }
    public TownView(Town t) { town = t; }
    static (int, int) At(Building b) => ((int)Mathf.Floor(b.X / Piece), (int)Mathf.Floor(b.Z / Piece));

    public override void _Ready()
    {
        var mat = Surfaces.Mat("city/house", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")));
        var groups = new Dictionary<((int, int), int), List<int>>(); for (int i = 0; i < town.Buildings.Count; i++) { var k = (At(town.Buildings[i]), Kind.Straight(town.Buildings[i].Shape)); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new(); l.Add(i); }
        where = new (MultiMesh, MultiMesh, int, Vector3, (int, int))[town.Buildings.Count]; var near = new ArrayMesh[Kind.Shapes]; var far = new ArrayMesh[Kind.Shapes]; 
        foreach (var ((at, shape), l) in groups)
        {
            var mid = new Vector3((at.Item1 + 0.5f) * Piece, 0, (at.Item2 + 0.5f) * Piece); var buf = new float[l.Count * 16]; float top = 0; for (int i = 0; i < l.Count; i++) { var b = town.Buildings[l[i]]; int turn = Kind.Turn(b.Shape); Surfaces.Put(buf, i * 16, turn * Mathf.Pi / 2, 1, b.X - mid.X, b.Y, b.Z - mid.Z); buf[i * 16 + 12] = (turn & 1) == 0 ? b.W : b.D; buf[i * 16 + 13] = (turn & 1) == 0 ? b.D : b.W; buf[i * 16 + 14] = b.H; buf[i * 16 + 15] = Kind.Paint(b); top = Mathf.Max(top, b.Y + b.H); }
            var mm = new[] { Surfaces.Many(near[shape] ??= TownShapes.House(shape, true, mat), l.Count, buf), Surfaces.Many(far[shape] ??= TownShapes.House(shape, false, mat), l.Count, buf) }; for (int v = 0; v < 2; v++) { var n = new MultiMeshInstance3D { Multimesh = mm[v], Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 20, -3, -Piece / 2 - 20), new(Piece + 40, top + 12, Piece + 40)) }; AddChild(n); (v == 0 ? fine : plain).Add(n); }
            for (int i = 0; i < l.Count; i++) where[l[i]] = (mm[0], mm[1], i, mid, at);
        }
        foreach (var ((at, _), _) in groups) if (!hide.ContainsKey(at)) { AddChild(hide[at] = new OccluderInstance3D()); Hide(at); }
    }
    /// <summary>A house that is open to the sky hides nothing any more; called when the city lane takes over its picture.</summary>
    public void Open(int house) { Show(house, false); Hide(where[house].at); }
    /// <summary>Leaves a whole house out of the picture while it stands between the lens and what it looks at.</summary>
    public void Away(int house, bool away) { if (!(away ? left.Add(house) : left.Remove(house))) return; Show(house, !away); Hide(where[house].at); } readonly HashSet<int> left = new();
    void Hide((int, int) at)
    {
        var v = new List<Vector3>(); var ix = new List<int>(); for (int q = 0; q < town.Buildings.Count; q++)
        {
            var b = town.Buildings[q]; if (At(b) != at || b.Down > 0 || left.Contains(q) || town.Opened.ContainsKey(q)) continue; if (Kind.Of(b.Shape) is { } own) { foreach (var p in own.Blocks) if (p.Y1 > 9) { float kx = 0.98f * b.W / own.W, kz = 0.98f * b.D / own.D; Hide8(b.X + p.X0 * kx, b.Y + p.Y0, b.Z + p.Z0 * kz, b.X + p.X1 * kx, b.Y + p.Y1 - 0.4f, b.Z + p.Z1 * kz); } continue; }
            if (b.H < 9 || b.Shape == 2) continue; float s = b.Shape == 4 ? 0.7f : 0.98f, h = b.Y + (b.Shape == 1 ? b.H * 0.42f : b.Shape == 3 ? b.H - 3 : b.H * 0.93f), w = b.W * s / 2, d = b.D * s / 2; Hide8(b.X - w, b.Y, b.Z - d, b.X + w, h, b.Z + d);
        }
        void Hide8(float x0, float y0, float z0, float x1, float y1, float z1) { int k = v.Count; for (int i = 0; i < 8; i++) v.Add(new((i & 1) != 0 ? x1 : x0, (i & 2) != 0 ? y1 : y0, (i & 4) != 0 ? z1 : z0)); foreach (int i in new[] { 0, 2, 3, 0, 3, 1, 5, 7, 6, 5, 6, 4, 4, 6, 2, 4, 2, 0, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3 }) ix.Add(k + i); }
        if (v.Count == 0) { hide[at].Occluder = null; return; } var o = new ArrayOccluder3D(); o.SetArrays(v.ToArray(), ix.ToArray()); hide[at].Occluder = o;
    }
    /// <summary>Takes one house out of the picture, or puts it back: a damaged house is drawn by the city lane. Its box stops hiding what is behind it only once Building.Down is set.</summary>
    public void Show(int house, bool on)
    {
        var (n, f, slot, mid, _) = where[house]; var b = town.Buildings[house]; var tr = on ? new Transform3D(new Basis(Vector3.Up, Kind.Turn(b.Shape) * Mathf.Pi / 2), new Vector3(b.X, b.Y, b.Z) - mid) : new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0)); n.SetInstanceTransform(slot, tr); f.SetInstanceTransform(slot, tr);
    }
    public void Range(float r) { foreach (var n in fine) n.VisibilityRangeEnd = r + 141; foreach (var n in plain) n.VisibilityRangeBegin = r + 141; }
}
