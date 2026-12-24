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
    public static string File(Species s, int form) { string n = $"{s.ToString().ToLowerInvariant()}_f{form}", j = $"{Joined}{n}.scn"; return ResourceLoader.Exists(j) ? j : $"res://assets/kaiju/{n}.glb"; }
    public const string Joined = "res://assets/kaiju/joined/";
    KaijuModel(Species s, int form)
    {
        who = s; path = File(s, form); var scene = GD.Load<PackedScene>(path).Instantiate(); var bones = Find<Skeleton3D>(scene); int n = bones.GetBoneCount(); var names = new string[n]; var up = new int[n]; var off = new System.Numerics.Vector3[n];
        for (int i = 0; i < n; i++) { names[i] = bones.GetBoneName(i); up[i] = bones.GetBoneParent(i); var o = bones.GetBoneRest(i).Origin; off[i] = new(o.X, o.Y, o.Z); }
        var mouth = new System.Numerics.Vector3(0, -0.14f, 0.87f); foreach (var a in scene.FindChildren("*anchor_mouth*", "Node3D", true, false).OfType<Node3D>()) { mouth = new(a.Position.X, a.Position.Y, a.Position.Z); break; }
        Rig = new Rig(names, up, off, mouth, s); scene.Free();
    }
    /// <summary>A body to pose. The meshes are shared between monsters as far as KaijuPack can; what glows is its own, so that one can charge alone.</summary>
    public Node3D Body(out Skeleton3D bones, out KaijuPack pack, List<ShaderMaterial> hides)
    {
        var scene = GD.Load<PackedScene>(path).Instantiate<Node3D>(); bones = Find<Skeleton3D>(scene); pack = KaijuPack.Of(scene, path); var own = new Dictionary<Material, Material>(); var room = new Aabb(new(-2.6f, -1, -4.2f), new(5.2f, 5, 8.4f)); foreach (var s in pack.Shadows) s.CustomAabb = room;
        foreach (var p in pack.Pictures)
        {
            p.CustomAabb = room; for (int i = 0; i < p.Mesh.GetSurfaceCount(); i++) if (p.Mesh.SurfaceGetMaterial(i) is BaseMaterial3D b) { b.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic; if (b.ResourceName is "eye" or "mouth" or "visor") continue; if (!own.TryGetValue(b, out var g)) { var h = Hide((StandardMaterial3D)b); own[b] = g = h; hides.Add(h); } p.SetSurfaceOverrideMaterial(i, g); }
        }
        return scene;
    }
    /// <summary>The model's own pictures in the shader that can also show wounds and the charge (shaders/kaiju_skin.gdshader).</summary>
    ShaderMaterial Hide(StandardMaterial3D b)
    {
        var h = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/kaiju_skin.gdshader"), ResourceName = b.ResourceName }; string more = "res://assets/kaiju/" + System.IO.Path.GetFileNameWithoutExtension(path);   /* beside the .glb, also when the joined form is used */ Texture2D T(string n) => GD.Load<Texture2D>(more + n + ".webp");
        h.SetShaderParameter(Names.Of("skin"), b.AlbedoTexture); h.SetShaderParameter(Names.Of("relief"), b.NormalTexture); h.SetShaderParameter(Names.Of("orm"), b.RoughnessTexture); h.SetShaderParameter(Names.Of("light"), b.EmissionTexture); h.SetShaderParameter(Names.Of("bump"), b.NormalScale); h.SetShaderParameter(Names.Of("hurt_skin"), T("_hurt")); h.SetShaderParameter(Names.Of("hurt_relief"), T("_torn")); h.SetShaderParameter(Names.Of("when"), T("_when"));
        h.SetShaderParameter(Names.Of("colour"), light[(int)who]); h.SetShaderParameter(Names.Of("machine"), who == Species.Ferrox ? 1f : 0f); h.SetShaderParameter(Names.Of("hurt"), 0f); h.SetShaderParameter(Names.Of("charge"), 0f); return h;
    }
    static T Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) { var r = Find<T>(c); if (r != null) return r; } return null; }
}
