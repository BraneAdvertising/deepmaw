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
        who = s; path = File(s, form); var scene = Ui.Ahead.Copy<Node>(path); var bones = Find<Skeleton3D>(scene); int n = bones.GetBoneCount(); var names = new string[n]; var up = new int[n]; var off = new System.Numerics.Vector3[n];
        for (int i = 0; i < n; i++) { names[i] = bones.GetBoneName(i); up[i] = bones.GetBoneParent(i); var o = bones.GetBoneRest(i).Origin; off[i] = new(o.X, o.Y, o.Z); }
        var mouth = new System.Numerics.Vector3(0, -0.14f, 0.87f); foreach (var a in scene.FindChildren("*anchor_mouth*", "Node3D", true, false).OfType<Node3D>()) { mouth = new(a.Position.X, a.Position.Y, a.Position.Z); break; }
        Rig = new Rig(names, up, off, mouth, s); scene.Free();
    }
    /// <summary>A body to pose. The meshes are shared between monsters as far as KaijuPack can; what glows is its own, so that one can charge alone.</summary>
    public Node3D Body(out Skeleton3D bones, out KaijuPack pack, List<ShaderMaterial> hides, Dictionary<string, ShaderMaterial> plain)
    {
        var scene = Ui.Ahead.Copy<Node3D>(path); bones = Find<Skeleton3D>(scene); pack = KaijuPack.Of(scene, path); var own = new Dictionary<Material, Material>(); var room = new Aabb(new(-2.6f, -1, -4.2f), new(5.2f, 5, 8.4f)); pack.Shade = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_shade.gdshader") }; foreach (var s in pack.Shadows) { s.CustomAabb = room; s.MaterialOverride = pack.Shade; }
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
    /// <summary>How much of the light in the shade of houses the hide takes (shaders/look/body.gdshaderinc).</summary>
    float Street => who == Species.Gormaul ? 0 : 1;
    /// <summary>1: DEEPMAW is dark blue from the smallest size on, 0: green while young, as his picture is painted. Decision of the lead session of 26 December, open for the owner. --blueyoung=0 to compare.</summary>
    static readonly float Blue = Main.ArgF("blueyoung", 1);
    float Bump => who == Species.Gormaul ? 1 : 0.89f;
    /// <summary>One of the form's pictures (assets/kaiju/hide, cut out of the model by tools/port/kaiju_maps.py).</summary>
    Texture2D Picture(string n) => Sized.Load($"res://assets/kaiju/hide/{System.IO.Path.GetFileNameWithoutExtension(path)}_{n}.webp") /* path may be the joined model of the package */;
    /// <summary>The model's own pictures in the shader that can also show wounds and the charge (shaders/kaiju_skin.gdshader). One for each monster.</summary>
    ShaderMaterial Hide(string part)
    {
        var h = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_skin.gdshader"), ResourceName = part }; foreach (var n in new[] { "skin", "relief", "orm", "light", "when" }) h.SetShaderParameter(n, Picture(n)); h.SetShaderParameter("hurt_skin", Picture("hurt")); h.SetShaderParameter("hurt_relief", Picture("torn"));
        h.SetShaderParameter("bump", Bump); h.SetShaderParameter("colour", light[(int)who]); h.SetShaderParameter("kin", (int)who); h.SetShaderParameter("machine", who == Species.Ferrox ? 1f : 0f); { var k = Core.Body.Blood.Of(who); h.SetShaderParameter("blood_dark", new Vector3(k.Dark.R, k.Dark.G, k.Dark.B)); h.SetShaderParameter("blood_pale", new Vector3(k.Pale.R, k.Pale.G, k.Pale.B)); h.SetShaderParameter("blood_fat", new Vector3(k.Fat.R, k.Fat.G, k.Fat.B)); h.SetShaderParameter("repaint", who == Species.Gormaul ? 0f : 1f); } h.SetShaderParameter("hurt", 0f); h.SetShaderParameter("charge", 0f); h.SetShaderParameter("street_share", Street); h.SetShaderParameter("soak_dark", who == Species.Deepmaw ? 0f : 1f); if (who == Species.Deepmaw) h.SetShaderParameter("blue_young", Blue); return h;
    }
    /// <summary>Eyes, mouth, visor and fur: never wounded, but they thin out in the lens like the rest.</summary>
    ShaderMaterial Plain(string part)
    {
        var h = new ShaderMaterial { Shader = GD.Load<Shader>(part == "fur" ? "res://shaders/kaiju_fur.gdshader" : "res://shaders/kaiju_plain.gdshader"), ResourceName = part }; foreach (var n in new[] { "skin", "relief", "orm" }) h.SetShaderParameter(n, Picture(n)); h.SetShaderParameter("lamp", Picture("light")) /* light is the name of a function there */; h.SetShaderParameter("bump", Bump); h.SetShaderParameter("street_share", Street); h.SetShaderParameter("soak_dark", who == Species.Deepmaw ? 0f : 1f); if (part == "fur") h.SetShaderParameter("kin", (int)who); return h;
    }
    static T Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) { var r = Find<T>(c); if (r != null) return r; } return null; }
}
