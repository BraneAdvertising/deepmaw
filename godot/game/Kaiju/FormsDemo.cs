// Are two sets of joined monsters the same?  $GODOT --headless --path godot res://demo/forms.tscn -- --a=user://a/ --b=user://b/
using System; using System.Linq; using Godot;
namespace Deepmaw;
public partial class FormsDemo : Node
{
    public override void _Ready()
    {
        int bad = 0; string A = Main.Arg("a"), B = Main.Arg("b"); foreach (string f in DirAccess.GetFilesAt(A))
        {
            var a = GD.Load<PackedScene>(A + f).Instantiate(); var b = GD.Load<PackedScene>(B + f).Instantiate(); string say = ""; double far = 0; var x = a.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList(); var y = b.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
            var ba = (Skeleton3D)a.FindChildren("*", "Skeleton3D", true, false)[0]; var bb = (Skeleton3D)b.FindChildren("*", "Skeleton3D", true, false)[0]; if (ba.GetBoneCount() != bb.GetBoneCount()) say += " bones"; else for (int i = 0; i < ba.GetBoneCount(); i++) if (ba.GetBoneName(i) != bb.GetBoneName(i) || ba.GetBoneParent(i) != bb.GetBoneParent(i) || !ba.GetBoneRest(i).IsEqualApprox(bb.GetBoneRest(i))) { say += $" bone {i} {ba.GetBoneName(i)}/{bb.GetBoneName(i)}"; break; }
            string N(Node n) => string.Join(",", n.FindChildren("*", "Node3D", true, false).Select(q => (string)q.Name)); if (N(a) != N(b)) say += " nodes"; if (x.Count != y.Count) say += $" meshes {x.Count}/{y.Count}";
            else for (int i = 0; i < x.Count; i++)
            {
                var m = (ArrayMesh)x[i].Mesh; var n = (ArrayMesh)y[i].Mesh; if (x[i].Name != y[i].Name || m.GetSurfaceCount() != n.GetSurfaceCount() || m.GetBlendShapeCount() != n.GetBlendShapeCount()) { say += $" {x[i].Name}: surfaces or shapes"; continue; } for (int k = 0; k < m.GetBlendShapeCount(); k++) if (m.GetBlendShapeName(k) != n.GetBlendShapeName(k)) say += " shape name";
                var pa = x[i].GetMeta("part").AsGodotArray()[3].AsGodotArray(); var pb = y[i].GetMeta("part").AsGodotArray()[3].AsGodotArray(); if (pa.Count != pb.Count || !pa.Select(q => q.AsGodotArray()[0].AsString()).SequenceEqual(pb.Select(q => q.AsGodotArray()[0].AsString()))) say += $" {x[i].Name}: parts"; if (x[i].Skin.GetBindCount() != y[i].Skin.GetBindCount()) say += " skin";
                for (int s = 0; s < m.GetSurfaceCount(); s++)
                {
                    if (m.SurfaceGetMaterial(s)?.ResourceName != n.SurfaceGetMaterial(s)?.ResourceName) say += $" material {m.SurfaceGetMaterial(s)?.ResourceName}/{n.SurfaceGetMaterial(s)?.ResourceName}"; var p = m.SurfaceGetArrays(s); var q = n.SurfaceGetArrays(s); var va = p[0].AsVector3Array(); var vb = q[0].AsVector3Array(); if (va.Length != vb.Length || p[12].AsInt32Array().Length != q[12].AsInt32Array().Length) { say += $" {x[i].Name}/{s}: {va.Length}/{vb.Length} points"; continue; }
                    // the editor's import sorts the points, a plain read does not: for every point here there must be one there with the same place, normal, picture place, bones and shapes
                    var grid = new System.Collections.Generic.Dictionary<Vector3I, System.Collections.Generic.List<int>>(); Vector3I C(Vector3 v) => new((int)MathF.Floor(v.X * 100), (int)MathF.Floor(v.Y * 100), (int)MathF.Floor(v.Z * 100)); for (int k = 0; k < vb.Length; k++) { if (!grid.TryGetValue(C(vb[k]), out var l)) grid[C(vb[k])] = l = new(); l.Add(k); }
                    bool plain = p[1].VariantType == Variant.Type.Nil; var na = plain ? null : p[1].AsVector3Array(); var nb = plain ? null : q[1].AsVector3Array(); var ta = plain ? null : p[4].AsVector2Array(); var tb = plain ? null : q[4].AsVector2Array(); var ga = p[10].AsInt32Array(); var gb = q[10].AsInt32Array(); var wa = p[11].AsFloat32Array(); var wb = q[11].AsFloat32Array();
                    var sa = m.GetBlendShapeCount() > 0 ? m.SurfaceGetBlendShapeArrays(s).Select(o => o[0].AsVector3Array()).ToArray() : Array.Empty<Vector3[]>(); var sb = n.GetBlendShapeCount() > 0 ? n.SurfaceGetBlendShapeArrays(s).Select(o => o[0].AsVector3Array()).ToArray() : Array.Empty<Vector3[]>(); int lost = 0;
                    for (int k = 0; k < va.Length; k++)
                    {
                        double best = 9; var c = C(va[k]); for (int d = 0; d < 27; d++) if (grid.TryGetValue(c + new Vector3I(d % 3 - 1, d / 3 % 3 - 1, d / 9 - 1), out var l)) foreach (int o in l)
                                {
                                    double e = va[k].DistanceTo(vb[o]); if (!plain) e = Math.Max(e, Math.Max(na[k].DistanceTo(nb[o]) * 0.05, ta[k].DistanceTo(tb[o]))); if (e >= best) continue; foreach (int z in Enumerable.Range(0, sa.Length)) e = Math.Max(e, sa[z][k].DistanceTo(sb[z][o])); double Weight(int[] g, float[] w, int at, int bone) { double r = 0; for (int u = 0; u < 4; u++) if (g[at * 4 + u] == bone) r += w[at * 4 + u]; return r; } for (int u = 0; u < 4; u++) e = Math.Max(e, 0.05 * Math.Abs(Weight(ga, wa, k, ga[k * 4 + u]) - Weight(gb, wb, o, ga[k * 4 + u]))); best = Math.Min(best, e);
                                }
                        if (best > 0.002) lost++; else far = Math.Max(far, best);
                    }
                    if (lost > 0) say += $" {x[i].Name}/{s}: {lost} of {va.Length} points without a twin";
                }
            }
            if (far > 0.0021) say += $" up to {far:F4} apart"; GD.Print($"{(say == "" ? "SAME" : "DIFFERENT")} {f}{say}, farthest point {far:F6}"); if (say != "") bad++; a.Free(); b.Free();
        }
        GD.Print($"FORMS {bad} different"); GetTree().Quit(bad);
    }
}
