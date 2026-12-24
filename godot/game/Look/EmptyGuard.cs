using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>The engine draws a MultiMesh whose VisibleInstanceCount is 0 once all the same, in the picture and in every shadow map: some sixty draw calls for nothing. This hides such a node in the picture in which it is empty and shows it in the one in which
/// it is not. It watches the nodes that come into the scene empty or nearly so. Quality runs it after Main has drawn everything.</summary>
public sealed class EmptyGuard
{
    /// <summary>True while a world goes through the loading tour (Stage.Warm): empty nodes stay in the picture then, because that single drawing builds their programs. Hidden from the start, 23 programs were built at the first bite instead (programs.sh).</summary>
    public static bool Loading;   // Stage.Warm sets and clears it; whatever loads without that tour (pictures, films, demo scenes) hides at once
    readonly List<(MultiMeshInstance3D n, bool mine)> all = new(); readonly SceneTree tree; public int Hidden { get; private set; }
    public EmptyGuard(SceneTree t) { tree = t; Collect(t.Root); t.NodeAdded += Take; }
    public void Free() { tree.NodeAdded -= Take; foreach (var (n, mine) in all) if (mine && GodotObject.IsInstanceValid(n)) n.Visible = true; all.Clear(); }
    void Collect(Node n) { Take(n); foreach (var c in n.GetChildren()) Collect(c); }
    void Take(Node n) { if (n is MultiMeshInstance3D { Multimesh: { VisibleInstanceCount: 0 or 1 } } m) all.Add((m, false)); }
    public void Step()
    {
        Hidden = 0; if (Loading) { for (int i = 0; i < all.Count; i++) if (all[i].mine && GodotObject.IsInstanceValid(all[i].n)) { all[i].n.Visible = true; all[i] = (all[i].n, false); } return; } for (int i = all.Count - 1; i >= 0; i--)
        {
            var (n, mine) = all[i]; if (!GodotObject.IsInstanceValid(n)) { all[i] = all[^1]; all.RemoveAt(all.Count - 1); continue; }
            bool empty = n.Multimesh == null || n.Multimesh.VisibleInstanceCount == 0; if (empty) Hidden++; if (empty && n.Visible) { n.Visible = false; all[i] = (n, true); } else if (!empty && mine) { n.Visible = true; all[i] = (n, false); }
        }
    }
}
