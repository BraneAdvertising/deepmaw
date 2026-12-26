using System;
using System.Collections.Generic;
using Deepmaw.Core.Modes;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Draws what the person of the maker's mode has made (core/Modes/Maker): the mesh of the recipe where the rules say the thing is; fire, current, slippery and sticky ground by the states of Fx (game/Fx/FxStates.cs).</summary>
public partial class MakerView : Node3D
{
    sealed class One { public MeshInstance3D Mesh; /* the limbs of a living thing (game/Make/Walker.cs) */ public Walker Walks; public float Born, Shocks; public bool Lit, Wet; }
    public Maker Maker; public Fx Fx; readonly Dictionary<Maker.Made, One> shown = new(); readonly List<Maker.Made> gone = new();
    public override void _Ready() { MakeView.Skin(); MakeView.Clear(); }
    static Transform3D At(Body b, float t)
    {
        Quaternion Q(Pose p) => new Basis(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z)).Orthonormalized().GetRotationQuaternion(); var turn = new Basis(Q(b.WasTurn).Slerp(Q(b.Turn), t)); var c = new Vector3(b.Was.X + (b.At.X - b.Was.X) * t, b.Was.Y + (b.At.Y - b.Was.Y) * t, b.Was.Z + (b.At.Z - b.Was.Z) * t); var o = b.Thing.Balance; return new Transform3D(turn, c - turn * new Vector3(o.X, o.Y, o.Z));
    }
    /// <summary>Meshes that were worked out with the preview (MakerPanel); all others are made beside the picture and come some pictures later.</summary>
    public static readonly Dictionary<Making.Thing, ArrayMesh> Shapes = new(); sealed class Job { public Maker.Made M; public One O; public ArrayMesh Mesh; } readonly System.Collections.Concurrent.ConcurrentQueue<Job> done = new();
    void Wear(Maker.Made m, One o, ArrayMesh mesh) { var b = m.Body; if (b.Gone) return; o.Mesh.Mesh = mesh; if (b.Piece) return; o.Walks = Walker.Of(o.Mesh, b.Thing, m.Age, mesh); Fx.Build(o.Mesh, b.Thing); }
    static Vector3 To(V v) => new(v.X, v.Y, v.Z);
    public void Draw(float blend, float dt)
    {
        for (int i = 0; i < 2 && done.TryDequeue(out var j); i++) if (IsInstanceValid(j.O.Mesh)) Wear(j.M, j.O, j.Mesh);   /* two pieces a picture */
        foreach (var m in Maker.All)
        {
            var b = m.Body; if (!shown.TryGetValue(m, out var o)) { shown[m] = o = new One { Mesh = new MeshInstance3D(), Born = b.Piece ? 9 : 0, Shocks = m.Shocks }; AddChild(o.Mesh); if (Shapes.Remove(b.Thing, out var mesh)) Wear(m, o, mesh); else { var job = new Job { M = m, O = o }; System.Threading.Tasks.Task.Run(Crew.Of(() => { job.Mesh = MakeView.Build(MakeView.Work(job.M.Body.Thing, 0, job.M.Age, bones: !job.M.Body.Piece && job.M.Body.Thing.Alive != null)); done.Enqueue(job); })); } }
            o.Born += dt; var at = At(b, blend); if (o.Walks == null) o.Mesh.Transform = at; else o.Walks.Show(at, dt, o.Born >= 0.5f && b.Turn.Up.Y > 0.9f && MathF.Abs(b.Speed.Y) < 2); if (o.Born < 0.5f || o.Mesh.Mesh == null) continue;
            bool lit = m.Burn > 0 && m.Sense.Fire > 0; if (lit != o.Lit) { o.Lit = lit; Fx.Set(o.Mesh, State.Burning, lit ? Mathf.Max(0.4f, m.Sense.Fire) : 0, To(b.Centre), b.Thing); }
            if (m.Shocks > 0 && !o.Wet) { o.Wet = true; Fx.Set(o.Mesh, State.Charged, 0.6f, null, b.Thing); } if (m.Shocks < o.Shocks) { o.Shocks = m.Shocks; var a = Maker.Moods[0].Hunter.M; Fx.Leap(To(b.Centre), new Vector3(a.X, a.Y + 0.6f * a.R, a.Z), 1); if (m.Shocks <= 0) Fx.Set(o.Mesh, State.Charged, 0); }
            if (b.Rests && !o.Wet && (m.Sense.Slip > 0 || m.Sense.Stick > 0) && b.Reach > 0.8f) { o.Wet = true; Fx.Patch(To(b.Centre), b.Reach * 0.95f, m.Sense.Stick > 0, 1, 120); }
        }
        gone.Clear(); foreach (var m in shown.Keys) if (m.Body.Gone || !Maker.All.Contains(m)) gone.Add(m); foreach (var m in gone) { var o = shown[m]; if (m.Broken) Fx.Splinters(m.Body.Thing, o.Mesh.Transform, To(m.Body.Centre), 0.8f); Fx.Clear(o.Mesh); o.Walks?.End(); o.Mesh.QueueFree(); shown.Remove(m); }
    }
}
