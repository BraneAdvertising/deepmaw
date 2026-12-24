using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Joins every form of every monster once and saves it under assets/kaiju/joined, so that an exported game need not do it at every start: $GODOT --headless --path godot res://demo/bake.tscn. Only tools/port/game.sh runs it, and takes the
/// files away again: in a working copy they would hide a changed .glb.</summary>
public partial class KaijuBake : Node
{
    public override void _Ready()
    {
        int n = 0, bad = 0; DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(KaijuModel.Joined)); foreach (var s in Enum.GetValues<Species>()) for (int i = 0; i < 4; i++)
            {
                string name = $"{s.ToString().ToLowerInvariant()}_f{i}", glb = $"res://assets/kaiju/{name}.glb"; if (!FileAccess.FileExists(glb) && !ResourceLoader.Exists(glb)) continue;
                var e = Save(Main.Arg("import") != null ? GD.Load<PackedScene>(glb).Instantiate<Node3D>() : Read(FileAccess.GetFileAsBytes(glb)), (Main.Arg("to") ?? KaijuModel.Joined) + name + ".scn"); if (e == Error.Ok) n++; else { bad++; GD.PrintErr($"ERROR bake {name}: {e}"); }
            }
        GD.Print($"BAKED {n} forms, {bad} failed"); GetTree().Quit(bad);
    }
    /// <summary>A .glb as it lies on the disk, without the editor's import.</summary>
    public static Node3D Read(byte[] glb) { var d = new GltfDocument(); var st = new GltfState(); var e = d.AppendFromBuffer(glb, "", st); if (e != Error.Ok) throw new Exception($"glb: {e}"); return (Node3D)d.GenerateScene(st); }
    /// <summary>Joins it, saves it as a scene and frees it.</summary>
    public static Error Save(Node3D form, string to)
    {
        form.SceneFilePath = ""; KaijuPack.Store(form); Own(form, form); var p = new PackedScene(); var e = p.Pack(form); if (e == Error.Ok) e = ResourceSaver.Save(p, to, ResourceSaver.SaverFlags.Compress); form.Free(); return e;
    }
    static void Own(Node n, Node root) { foreach (var c in n.GetChildren()) { c.Owner = root; Own(c, root); } }
}
