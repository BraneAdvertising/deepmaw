using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>One form of one species: where its file is, its bones for core/Body, and a body of its own for each monster (joined and thinned out by KaijuPack).</summary>
public sealed class KaijuModel
{
    public readonly Rig Rig; readonly string path; readonly Species who; static readonly Color[] light = { new(0.22f, 0.94f, 1), new(1, 0.23f, 0.29f), new(1, 0.69f, 0.23f), new(0.71f, 1, 0.23f) }; static readonly Dictionary<(Species, int), KaijuModel> made = new();
    public static KaijuModel Of(Species s, int form) => made.TryGetValue((s, form), out var m) ? m : made[(s, form)] = new KaijuModel(s, form);
    /// <summary>The model of a form: in an exported game the one that is joined already (KaijuBake), in a working copy the .glb.</summary>
    public static string File(Species s, int form) { string n = $"{s.ToString().ToLowerInvariant()}_f{form}", j = $"{Joined}{n}.scn"; return Prepared.Forms is { } own && FileAccess.FileExists(own + n + ".scn") ? own + n + ".scn" : ResourceLoader.Exists(j) ? j : $"res://assets/kaiju/{n}.glb"; }
    public const string Joined = "res://assets/kaiju/joined/";
    KaijuModel(Species s, int form)
    {
        who = s; path = File(s, form); var scene = GD.Load<PackedScene>(path).Instantiate(); var bones = Find<Skeleton3D>(scene); int n = bones.GetBoneCount(); var names = new string[n]; var up = new int[n]; var off = new System.Numerics.Vector3[n];
        for (int i = 0; i < n; i++) { names[i] = bones.GetBoneName(i); up[i] = bones.GetBoneParent(i); var o = bones.GetBoneRest(i).Origin; off[i] = new(o.X, o.Y, o.Z); }
        var mouth = new System.Numerics.Vector3(0, -0.14f, 0.87f); foreach (var a in scene.FindChildren("*anchor_mouth*", "Node3D", true, false).OfType<Node3D>()) { mouth = new(a.Position.X, a.Position.Y, a.Position.Z); break; }
        Rig = new Rig(names, up, off, mouth, s); scene.Free();
    }
    /// <summary>A body to pose. The meshes are shared between monsters as far as KaijuPack can; what glows is its own, so that one can charge alone.</summary>
    public Node3D Body(out Skeleton3D bones, out KaijuPack pack, List<ShaderMaterial> hides, Dictionary<string, ShaderMaterial> plain)
    {
        var scene = GD.Load<PackedScene>(path).Instantiate<Node3D>(); bones = Find<Skeleton3D>(scene); pack = KaijuPack.Of(scene, path); var own = new Dictionary<Material, Material>(); var room = new Aabb(new(-2.6f, -1, -4.2f), new(5.2f, 5, 8.4f)); foreach (var s in pack.Shadows) s.CustomAabb = room;
        foreach (var p in pack.Pictures)
        {
            p.CustomAabb = room; for (int i = 0; i < p.Mesh.GetSurfaceCount(); i++) if (p.Mesh.SurfaceGetMaterial(i) is { } b)
            {
                string part = b.ResourceName; if (part is "eye" or "mouth" or "visor" or "fur") { if (!plain.TryGetValue(part, out var q)) plain[part] = q = Plain(part); p.SetSurfaceOverrideMaterial(i, q); continue; }
                if (!own.TryGetValue(b, out var g)) { var h = Hide(part); own[b] = g = h; hides.Add(h); } p.SetSurfaceOverrideMaterial(i, g);
            }
        }
        return scene;
    }
    float Bump => who == Species.Gormaul ? 1 : 0.89f;
    /// <summary>One of the form's pictures (assets/kaiju/hide, cut out of the model by tools/port/kaiju_maps.py).</summary>
    Texture2D Picture(string n) { string f = $"res://assets/kaiju/hide/{System.IO.Path.GetFileNameWithoutExtension(path)}_{n}.webp" /* path may be the joined model of the package */; return (Quality.Now.Id is "low" or "medium" ? Smaller(f) : null) ?? GD.Load<Texture2D>(f); }
    static readonly Dictionary<string, System.WeakReference<Texture2D>> small = new();
    /// <summary>A picture wider than 2048 at half its size, for Low and Medium: the packed file holds every smaller size behind the large one, so the large one is never read. Null if it is not that large or the file is of another kind.</summary>
    public static Texture2D Smaller(string file)
    {
        if (small.TryGetValue(file, out var have) && have.TryGetTarget(out var t)) return t; string list = FileAccess.GetFileAsString(file + ".import"); int a = list.IndexOf("path", System.StringComparison.Ordinal), b = a < 0 ? -1 : list.IndexOf("\"res://", a, System.StringComparison.Ordinal), c = b < 0 ? -1 : list.IndexOf('"', b + 1); if (c < 0) return null;
        using var f = FileAccess.Open(list[(b + 1)..c], FileAccess.ModeFlags.Read); if (f == null || f.GetLength() < 52) return null; var head = f.GetBuffer(52); int N(int at) => System.BitConverter.ToInt32(head, at); int w = N(8), h = N(12); var kind = (Image.Format)N(48);
        if (head[0] != 'G' || head[1] != 'S' || head[2] != 'T' || head[3] != '2' || N(36) != 0 || N(44) < 2 || w <= 2048 || kind is not (Image.Format.Dxt1 or Image.Format.Dxt5 or Image.Format.RgtcRg or Image.Format.BptcRgba)) return null;
        long first = (long)w * h / (kind == Image.Format.Dxt1 ? 2 : 1); f.Seek((ulong)(52 + first)); var made = ImageTexture.CreateFromImage(Image.CreateFromData(w / 2, h / 2, true, kind, f.GetBuffer((long)f.GetLength() - 52 - first))); small[file] = new(made); return made;
    }
    /// <summary>The model's own pictures in the shader that can also show wounds and the charge (shaders/kaiju_skin.gdshader). One for each monster.</summary>
    ShaderMaterial Hide(string part)
    {
        var h = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_skin.gdshader"), ResourceName = part }; foreach (var n in new[] { "skin", "relief", "orm", "light", "when" }) h.SetShaderParameter(n, Picture(n)); h.SetShaderParameter("hurt_skin", Picture("hurt")); h.SetShaderParameter("hurt_relief", Picture("torn"));
        h.SetShaderParameter("bump", Bump); h.SetShaderParameter("colour", light[(int)who]); h.SetShaderParameter("machine", who == Species.Ferrox ? 1f : 0f); h.SetShaderParameter("hurt", 0f); h.SetShaderParameter("charge", 0f); return h;
    }
    /// <summary>Eyes, mouth, visor and fur: never wounded, but they thin out in the lens like the rest.</summary>
    ShaderMaterial Plain(string part)
    {
        var h = new ShaderMaterial { Shader = GD.Load<Shader>(part == "fur" ? "res://shaders/kaiju_fur.gdshader" : "res://shaders/kaiju_plain.gdshader"), ResourceName = part }; foreach (var n in new[] { "skin", "relief", "orm", "light" }) h.SetShaderParameter(n, Picture(n)); h.SetShaderParameter("bump", Bump); return h;
    }
    static T Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) { var r = Find<T>(c); if (r != null) return r; } return null; }
}
