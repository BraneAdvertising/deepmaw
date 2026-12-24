using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>--savemats=shaders/plain: writes one file for each kind of the engine's plain material that is on the stage (its switches make the shader, colours and pictures do not), for the exporter: it translates only shaders of materials that lie in files (tools/port/bake.py).
/// Run it from a working copy, in each mode, when a new kind of plain material was made; what is missing is translated on the player's PC, nothing worse.</summary>
public static class PlainMaterials
{
    static readonly HashSet<string> seen = new();
    public static void Save(Node root, string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute("res://" + dir); int n = 0; void Look(Material m)
        {
            if (m is ShaderMaterial or null) return; if (m.NextPass != null) Look(m.NextPass); if (m is not BaseMaterial3D b) return; var c = (BaseMaterial3D)b.Duplicate(); c.NextPass = null; c.ResourceName = ""; string key = "";
            foreach (var p in c.GetPropertyList()) { string name = p["name"].AsString(); var type = (Variant.Type)p["type"].AsInt32(); if (((PropertyUsageFlags)p["usage"].AsInt64() & PropertyUsageFlags.Storage) == 0 || name.StartsWith("resource_") || name == "render_priority") continue; if (type is Variant.Type.Bool or Variant.Type.Int) key += $"{name}={c.Get(name)};"; else if (type == Variant.Type.Object) c.Set(name, default); }
            string id = ((uint)key.GetStableHash()).ToString("x8"); if (!seen.Add(id)) return; string f = $"res://{dir}/plain_{id}.tres"; if (!FileAccess.FileExists(f)) { ResourceSaver.Save(c, f); n++; }
        }
        void Walk(Node x)
        {
            if (x is GeometryInstance3D g) { Look(g.MaterialOverride); Look(g.MaterialOverlay); } if (x is MeshInstance3D i && i.Mesh != null) for (int k = 0; k < i.Mesh.GetSurfaceCount(); k++) { Look(i.GetSurfaceOverrideMaterial(k)); Look(i.Mesh.SurfaceGetMaterial(k)); }
            if (x is MultiMeshInstance3D { Multimesh.Mesh: { } q }) for (int k = 0; k < q.GetSurfaceCount(); k++) Look(q.SurfaceGetMaterial(k)); if (x is CpuParticles3D { Mesh: { } r }) for (int k = 0; k < r.GetSurfaceCount(); k++) Look(r.SurfaceGetMaterial(k)); foreach (var c in x.GetChildren(true)) Walk(c);
        }
        Walk(root); GD.Print($"SAVEMATS {n} new kinds, {seen.Count} on the stage");
    }
    static int GetStableHash(this string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return (int)h; }
}
