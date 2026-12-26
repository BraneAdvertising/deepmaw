using System;
using Godot;
using Making;
using Making.Life;

namespace Deepmaw;

/// <summary>
/// A living thing from words that moves its limbs while somebody else decides where it is. Three calls:
///   var w = Walker.Of(node, thing, age);   gives the node its mesh; null when the thing does not live (then MakeView.Of as before)
///   w.Show(at, dt, stands);                each picture, with the transform the node would have had; stands: false while it flies or lies on its side, then it keeps its last pose
///   w.End();                               it does this by itself when the node leaves the tree
/// The points are bent on the graphics card by the same bones as in core/Make/Life (Beast.Bind); each picture only the places of the bones are handed over.
/// </summary>
public sealed class Walker
{
    public readonly Mover Mover; readonly MeshInstance3D node; Rid bones; readonly Pose[] last; readonly float reach; bool hung;
    Walker(MeshInstance3D node, Beast b) { this.node = node; Mover = new Mover(b); last = new Pose[Mover.Now.Length]; Array.Fill(last, Pose.Origin); reach = b.Thing.Size.Length + b.Span; node.TreeExiting += End; }
    public static Walker Of(MeshInstance3D node, Making.Thing t, float age = 0, ArrayMesh ready = null)
    {
        if (t.Alive == null) return null; node.Mesh = ready ?? MakeView.Build(MakeView.Work(t, 0, age, bones: true)); return new Walker(node, t.Alive);
    }
    public void Show(Transform3D at, float dt, bool stands = true)
    {
        node.Transform = at; if (!hung) { hung = true; bones = RenderingServer.SkeletonCreate(); RenderingServer.SkeletonAllocateData(bones, last.Length); RenderingServer.InstanceAttachSkeleton(node.GetInstance(), bones); node.CustomAabb = new Aabb(-reach * Vector3.One, 2 * reach * Vector3.One); }
        if (stands) { var o = at.Origin; var z = at.Basis.Z; Mover.Follow(dt, new V(o.X, o.Y, o.Z), MathF.Atan2(z.X, z.Z)); if (dt > 0) { var root = new Pose(To(at.Basis.X), To(at.Basis.Y), To(at.Basis.Z), To(o)); for (int i = 0; i < last.Length; i++) { var p = Mover.Now[i]; last[i] = new Pose(In(root, p.Right), In(root, p.Up), In(root, p.Ahead), root.Own(p.At)); } } }
        for (int i = 0; i < last.Length; i++) { var p = last[i]; RenderingServer.SkeletonBoneSetTransform(bones, i, new Transform3D(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z), new Vector3(p.At.X, p.At.Y, p.At.Z))); }
    }
    static V To(Vector3 v) => new(v.X, v.Y, v.Z);
    static V In(in Pose root, V way) => new(V.Dot(way, root.Right), V.Dot(way, root.Up), V.Dot(way, root.Ahead));
    public void End() { if (!hung) return; hung = false; if (GodotObject.IsInstanceValid(node)) RenderingServer.InstanceAttachSkeleton(node.GetInstance(), default); RenderingServer.FreeRid(bones); }
}
