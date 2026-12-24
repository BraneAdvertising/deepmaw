using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>One form of one species, made once and shared by all who wear it: the visible parts of the pack's file joined to one skinned mesh with a surface per material (six draw calls instead of about ninety), and its bones.
/// The joining is by the core lane (godot/speedtest/src/Giant.cs).</summary>
public sealed class KaijuModel
{
    public Rig Rig; public ArrayMesh Mesh; public Skin Skin; public int Triangles; string[] order; Transform3D[] rest; int[] parents;
    static readonly Dictionary<(Species, int), KaijuModel> made = new();

    public static string PathOf(Species s, int form) { string who = s.ToString().ToLowerInvariant(), p = $"res://assets/kaiju/{who}_f{form}.glb"; return ResourceLoader.Exists(p) ? p : $"res://assets/kaiju/deepmaw_f{form}.glb"; }   // until all four are here
    public static KaijuModel Of(Species s, int form)
    {
        if (made.TryGetValue((s, form), out var m)) return m; string path = PathOf(s, form); if (!path.Contains(s.ToString().ToLowerInvariant())) { m = Of(Species.Deepmaw, form); return made[(s, form)] = m; }
        return made[(s, form)] = new KaijuModel(path, s);
    }

    sealed class Part { public Material M; public readonly List<Vector3> V = new(), N = new(); public readonly List<float> T = new(), W = new(); public readonly List<Vector2> U = new(); public readonly List<int> B = new(), I = new(); }

    KaijuModel(string path, Species s)
    {
        var scene = GD.Load<PackedScene>(path).Instantiate(); var bones = Find<Skeleton3D>(scene); var parts = new Dictionary<string, Part>();
        foreach (var node in All(bones)) if (node is MeshInstance3D mi) { string n = mi.Name; if (!n.Contains("_LOD0") || n.Contains("_broken")) continue; Skin ??= mi.Skin; for (int k = 0; k < mi.Mesh.GetSurfaceCount(); k++) Join(parts, mi.Mesh, k); }
        Mesh = new ArrayMesh(); int at = 0;
        foreach (var (name, p) in parts)
        {
            var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = p.V.ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = p.N.ToArray(); a[(int)Godot.Mesh.ArrayType.Tangent] = p.T.ToArray(); a[(int)Godot.Mesh.ArrayType.TexUV] = p.U.ToArray();
            a[(int)Godot.Mesh.ArrayType.Bones] = p.B.ToArray(); a[(int)Godot.Mesh.ArrayType.Weights] = p.W.ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = p.I.ToArray(); Mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); Triangles += p.I.Count / 3;
            if (p.M is BaseMaterial3D bm) bm.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic; Mesh.SurfaceSetMaterial(at++, p.M);
        }
        int count = bones.GetBoneCount(); order = new string[count]; parents = new int[count]; rest = new Transform3D[count]; var off = new System.Numerics.Vector3[count];
        for (int i = 0; i < count; i++) { order[i] = bones.GetBoneName(i); parents[i] = bones.GetBoneParent(i); rest[i] = bones.GetBoneRest(i); var o = rest[i].Origin; off[i] = new(o.X, o.Y, o.Z); }
        Rig = new Rig(order, parents, off, Mouth(scene), s); scene.QueueFree();
    }
    static System.Numerics.Vector3 Mouth(Node scene) { foreach (var n in All(scene)) if (n is Node3D d && d.Name.ToString().Contains("anchor_mouth")) return new(d.Position.X, d.Position.Y, d.Position.Z); return new(0, -0.14f, 0.87f); }
    public Skeleton3D Skeleton()
    {
        var s = new Skeleton3D(); for (int i = 0; i < order.Length; i++) { s.AddBone(order[i]); if (parents[i] >= 0) s.SetBoneParent(i, parents[i]); s.SetBoneRest(i, rest[i]); s.SetBonePose(i, rest[i]); }
        s.AddChild(new MeshInstance3D { Name = "Hide", Mesh = Mesh, Skin = Skin, Skeleton = new NodePath(".."), CustomAabb = new Aabb(new(-2.6f, -1, -4.2f), new(5.2f, 5, 8.4f)) }); return s;
    }
    static T Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) { var r = Find<T>(c); if (r != null) return r; } return null; }
    static IEnumerable<Node> All(Node n) { foreach (var c in n.GetChildren()) { yield return c; foreach (var d in All(c)) yield return d; } }
    static void Join(Dictionary<string, Part> parts, Mesh mesh, int k)
    {
        var mat = mesh.SurfaceGetMaterial(k); string name = mat?.ResourceName ?? "none"; if (!parts.TryGetValue(name, out var p)) parts[name] = p = new Part { M = mat }; var a = mesh.SurfaceGetArrays(k); int at = p.V.Count;
        var v = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); p.V.AddRange(v); p.N.AddRange(a[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array()); var t = a[(int)Godot.Mesh.ArrayType.Tangent].AsFloat32Array(); if (t.Length == v.Length * 4) p.T.AddRange(t); else for (int i = 0; i < v.Length; i++) { p.T.Add(1); p.T.Add(0); p.T.Add(0); p.T.Add(1); }
        var u = a[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array(); p.U.AddRange(u.Length == v.Length ? u : new Vector2[v.Length]); var b = a[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array(); var w = a[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array(); int per = b.Length / Math.Max(1, v.Length);
        for (int i = 0; i < v.Length; i++) for (int j = 0; j < 4; j++) { p.B.Add(b[i * per + j]); p.W.Add(w[i * per + j]); }
        foreach (int i in a[(int)Godot.Mesh.ArrayType.Index].AsInt32Array()) p.I.Add(i + at);
    }
}
