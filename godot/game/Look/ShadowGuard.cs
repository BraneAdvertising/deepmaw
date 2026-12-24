using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>Takes the shadow away from everything whose shadow cannot be seen: what stands further from the camera than the shadows of the sun reach (the engine draws it into the shadow maps all the same when it stands towards the sun),
/// and what is flat. Gives it back when the camera comes near. Looks at a few nodes in each picture; a switch builds no program. Quality owns it.</summary>
public sealed class ShadowGuard
{
    readonly List<GeometryInstance3D> all = new(); readonly HashSet<ulong> off = new(); int at; readonly SceneTree tree;
    /// <summary>Nodes of this group look after their shadow themselves (the islands: off until the hero is large).</summary>
    public static readonly StringName Own = "own_shadow";
    public int Off => off.Count; public int Watched => all.Count;
    public ShadowGuard(SceneTree t) { tree = t; Collect(t.Root); t.NodeAdded += Take; }
    public void Free() { tree.NodeAdded -= Take; all.Clear(); }
    void Collect(Node n) { Take(n); foreach (var c in n.GetChildren()) Collect(c); }
    void Take(Node n) { if (n is GeometryInstance3D g and (MeshInstance3D or MultiMeshInstance3D) && g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) all.Add(g); }
    /// <summary>Once a picture. reach: metres to which the shadows are drawn; up: height of the sun, sine.</summary>
    public void Step(Vector3 eye, float reach, float up)
    {
        float slant = MathF.Min(6, MathF.Sqrt(MathF.Max(0, 1 - up * up)) / MathF.Max(0.12f, up)); for (int k = Math.Min(all.Count, 48); k > 0; k--)
        {
            if (at >= all.Count) at = 0; var n = all[at]; if (!GodotObject.IsInstanceValid(n)) { all[at] = all[^1]; all.RemoveAt(all.Count - 1); if (all.Count == 0) return; continue; }
            at++; if (!n.IsInsideTree()) continue; if (n.IsInGroup(Own)) continue; ulong id = n.GetInstanceId(); bool mine = off.Contains(id); if (!mine && n.CastShadow != GeometryInstance3D.ShadowCastingSetting.On) continue;   // somebody else's choice
            var b = n.GlobalTransform * (n.CustomAabb.HasVolume() ? n.CustomAabb : n.GetAabb()); float far = eye.DistanceTo(eye.Clamp(b.Position, b.End)); bool want = b.Size.Y > 0.6f && far < (reach + slant * MathF.Min(b.Size.Y, 400)) * (mine ? 1 : 1.12f);
            if (!want && !mine) { n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; off.Add(id); } else if (want && mine) { n.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; off.Remove(id); }
        }
    }
}
