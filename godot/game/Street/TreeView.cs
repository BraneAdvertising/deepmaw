using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Trees of streets, parks and woods, in pieces of 150 m, with a fine and a plain version. An eaten tree disappears.</summary>
public partial class TreeView : Node3D
{
    const float Piece = 150; readonly Town town; readonly List<GeometryInstance3D> fine = new(), plain = new(); readonly Dictionary<int, (MultiMesh a, MultiMesh b, int slot)> of = new();
    public TreeView() { }
    public TreeView(Town t) { town = t; }
    public override void _Ready()
    {
        var mat = Surfaces.Mat("street/tree", ("leaves", GD.Load<Texture2D>("res://assets/town/leaves.png"))); Mesh near = StreetShapes.Tree(true, mat), far = StreetShapes.Tree(false, mat); var groups = new Dictionary<(int, int), List<TreeSpot>>(); foreach (var t in town.Trees) { var k = ((int)Mathf.Floor(t.X / Piece), (int)Mathf.Floor(t.Z / Piece)); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new(); l.Add(t); }
        foreach (var ((cx, cz), l) in groups)
        {
            var mid = new Vector3((cx + 0.5f) * Piece, 0, (cz + 0.5f) * Piece); float lo = 1e9f, hi = -1e9f; var buf = new float[l.Count * 16]; for (int i = 0; i < l.Count; i++) { var t = l[i]; Surfaces.Put(buf, i * 16, t.Turn, t.Size * 1.15f, t.X - mid.X, t.Y - 0.05f, t.Z - mid.Z); buf[i * 16 + 12] = i * 0.6180339f % 1; lo = Mathf.Min(lo, t.Y); hi = Mathf.Max(hi, t.Y); }
            var mm = new[] { Surfaces.Many(near, l.Count, buf), Surfaces.Many(far, l.Count, buf) }; for (int v = 0; v < 2; v++) { var n = new MultiMeshInstance3D { Multimesh = mm[v], Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 8, lo - 1, -Piece / 2 - 8), new(Piece + 16, hi - lo + 15, Piece + 16)) }; AddChild(n); (v == 0 ? fine : plain).Add(n); } for (int i = 0; i < l.Count; i++) if (l[i].Food >= 0) of[l[i].Food] = (mm[0], mm[1], i);
        }
    }
    public void Apply(List<SimEvent> events) { foreach (var e in events) if (e.Kind is EventKind.Eat or EventKind.Crush && of.Remove(e.Target, out var t)) { var none = new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0)); t.a.SetInstanceTransform(t.slot, none); t.b.SetInstanceTransform(t.slot, none); } }
    public void Range(float r) { foreach (var n in fine) n.VisibilityRangeEnd = r + 106; foreach (var n in plain) n.VisibilityRangeBegin = r + 106; }
}
