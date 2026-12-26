using System;
using Godot;
using Making;
using Making.Life;

namespace Deepmaw;

/// <summary>
/// A thing from words that moves its limbs while somebody else decides where it is: a living one walks, and any one dances when its deeds or the caller say so (Moves, core/Make/Life/Dancer.cs). Three calls:
///   var w = Walker.Of(node, thing, age);   gives the node its mesh (ready: one that is worked out already; else it comes some pictures later); null when the thing neither lives nor has a way of moving (then MakeView.Of as before; dances: true gives any thing its limbs)
///   w.Show(at, dt, stands);                each picture, with the transform the node would have had; stands: false while it flies or lies on its side, then it keeps its last pose
///   w.End();                               it does this by itself when the node leaves the tree
/// The points are bent on the graphics card by the same bones as in core/Make/Life (Beast.Bind); each picture only the places of the bones are handed over.
/// </summary>
public sealed class Walker
{
    public readonly Mover Mover; public readonly Dancer Dancer; /// <summary>How it is to move, and a second way beside it; default: what its deeds say (Dancer.Of).</summary>
    public Moves Moves, Also; bool dances; float age, fade = 1; readonly Pose[] from; readonly Making.Thing thing; readonly MeshInstance3D node; Rid bones; readonly Pose[] last; readonly float reach; bool hung;
    Walker(MeshInstance3D node, Making.Thing t) { this.node = node; thing = t; if (t.Alive is { } b) Mover = new Mover(b); if (t.Alive is not { Wheel: > 0 }) Dancer = new Dancer(t); last = new Pose[t.Parts.Count]; from = new Pose[last.Length]; Array.Fill(last, Pose.Origin); reach = 2.5f * t.Size.Length + (t.Alive?.Span ?? 0); node.TreeExiting += End; }
    /// <summary>While loading, on any thread: runs what the first moving thing needs, so that the first picture of it does not wait for the compiler.</summary>
    public static void Warm(Making.Thing t) { if (t.Alive is { } b) { var m = new Mover(b); m.Follow(1 / 60f, default, 0); } var d = new Dancer(t); d.Follow(1 / 60f, default, 0, default, default); Dancer.Of(t.Deeds, 0, false, false, false, false, false, false); }
    /// <summary>It lives, or its deeds want limbs for it: then its mesh must be made with bones.</summary>
    public static bool Wants(Making.Thing t) { if (t.Alive != null) return true; if (t.Deeds != null) foreach (var d in t.Deeds) if (d.Verb == Verb.Move) return true; return false; }
    public static Walker Of(MeshInstance3D node, Making.Thing t, float age = 0, ArrayMesh ready = null, bool dances = false)
    {
        if (!dances && !Wants(t)) return null; var w = new Walker(node, t); if (ready != null) { node.Mesh = ready; return w; }
        /* nobody has worked it out yet: that takes many milliseconds and is done beside the picture, what is slow as from afar first; Show puts it on */ System.Threading.Tasks.Task.Run(Crew.Of(() => Making.Quit.Unless(() => w.ended, () => { if (t.Slow) w.coming = MakeView.Ahead(MakeView.Work(t, 2, age, bones: true)); w.coming = MakeView.Ahead(MakeView.Work(t, 0, age, bones: true)); }))); return w;
    }
    /// <param name="own">false: somebody else has put the node there already</param>
    public void Show(Transform3D at, float dt, bool stands = true, bool own = true, bool near = false, bool touched = false, bool hurt = false, bool night = false, bool wet = false, bool told = false)
    {
        if (coming != null && System.Threading.Interlocked.Exchange(ref coming, null) is { } raw) { using (Hitch.Of("walker")) node.Mesh = MakeView.Build(raw); } if (own) node.Transform = at; if (!hung) { hung = true; bones = RenderingServer.SkeletonCreate(); RenderingServer.SkeletonAllocateData(bones, last.Length); RenderingServer.InstanceAttachSkeleton(node.GetInstance(), bones); node.CustomAabb = new Aabb(-reach * Vector3.One, 2 * reach * Vector3.One); }
        if (stands) { var o = at.Origin; var z = at.Basis.Z; var spot = new V(o.X, o.Y, o.Z); float way = MathF.Atan2(z.X, z.Z); age += dt; var (a, b) = Moves != default ? (Moves, Also) : Dancer.Of(thing.Deeds, age, near, touched, hurt, night, wet, told); if (dt > 0) { float dx = o.X - was.X, dz = o.Z - was.Z, v = MathF.Sqrt(dx * dx + dz * dz) / dt; was = o; quick += (v - quick) * MathF.Min(1, 6 * dt); }
            /* on its way somewhere a living thing walks; in its place it dances; from one into the other in a third of a second */
            bool will = Dancer != null && (Mover == null || a != default && quick < 0.35f * Hurries() || dances && !Dancer.Quiet && quick < 0.35f * Hurries()); if (will != dances) { dances = will; Array.Copy(last, from, last.Length); fade = 0; } if (dances) Dancer.Follow(dt, spot, way, a, b); else Mover?.Follow(dt, spot, way); var now = dances ? Dancer.Now : Mover?.Now; if (dt > 0 && now != null) { var root = new Pose(To(at.Basis.X), To(at.Basis.Y), To(at.Basis.Z), To(o)); fade = MathF.Min(1, fade + 3 * dt); float f = fade * fade * (3 - 2 * fade); for (int i = 0; i < last.Length; i++) { var p = now[i]; p = new Pose(In(root, p.Right), In(root, p.Up), In(root, p.Ahead), root.Own(p.At)); if (f < 1) { var q = from[i]; p = new Pose(V.Mix(q.Right, p.Right, f), V.Mix(q.Up, p.Up, f), V.Mix(q.Ahead, p.Ahead, f), V.Mix(q.At, p.At, f)); } last[i] = p; } } }
        for (int i = 0; i < last.Length; i++) { var p = last[i]; RenderingServer.SkeletonBoneSetTransform(bones, i, new Transform3D(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z), new Vector3(p.At.X, p.At.Y, p.At.Z))); }
    }
    Vector3 was; float quick; float Hurries() => Mover == null ? 1e9f : MathF.Max(0.2f, Gait.Cruise(Mover.Beast));
    static V To(Vector3 v) => new(v.X, v.Y, v.Z);
    static V In(in Pose root, V way) => new(V.Dot(way, root.Right), V.Dot(way, root.Up), V.Dot(way, root.Ahead));
    MakeView.Raw coming; volatile bool ended;
    public void End() { ended = true; if (!hung) return; hung = false; if (GodotObject.IsInstanceValid(node)) RenderingServer.InstanceAttachSkeleton(node.GetInstance(), default); RenderingServer.FreeRid(bones); }
}
