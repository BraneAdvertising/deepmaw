using System;
using System.Collections.Generic;
using Deepmaw.Core.Modes;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Draws what the person of the maker's mode has made (core/Modes/Maker): the mesh of the recipe where the rules say the thing is; fire, current, slippery and sticky ground by the states of Fx (game/Fx/FxStates.cs).</summary>
public partial class MakerView : Node3D
{
    /* an animal on its feet: its bones, its mesh at rest and as it stands now */ sealed class Beast1 { public Making.Life.Mover Move; public Making.Mesh Rest; public (int, float)[] Bind; public V[] At, Normal; public MakeView.Raw Raw; public float Yaw; }
    sealed class One { public Beast1 Beast; public MeshInstance3D Mesh; /* the limbs of a living thing (game/Make/Walker.cs) */ public Walker Walks; public float Born, Shocks; public bool Lit, Wet; }
    public Maker Maker; public Fx Fx; readonly Dictionary<Maker.Made, One> shown = new(); readonly List<Maker.Made> gone = new();
    public override void _Ready() { MakeView.Skin(); MakeView.Clear(); }
    static Transform3D At(Body b, float t)
    {
        Quaternion Q(Pose p) => new Basis(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z)).Orthonormalized().GetRotationQuaternion(); var turn = new Basis(Q(b.WasTurn).Slerp(Q(b.Turn), t)); var c = new Vector3(b.Was.X + (b.At.X - b.Was.X) * t, b.Was.Y + (b.At.Y - b.Was.Y) * t, b.Was.Z + (b.At.Z - b.Was.Z) * t); var o = b.Thing.Balance; return new Transform3D(turn, c - turn * new Vector3(o.X, o.Y, o.Z));
    }
    int lively;
    /// <summary>Its legs follow the way the rules move it (core/Make/Life/Gait.cs). A few at a time: each is bent point by point.</summary>
    void Walk(Maker.Made m, One o, float blend, float dt)
    {
        var b = m.Body; if (b.Turn.Up.Y < 0.85f || lively++ > 3 || dt <= 0) { o.Beast = null; return; } float yaw = Mathf.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), x = b.Was.X + (b.At.X - b.Was.X) * blend, z = b.Was.Z + (b.At.Z - b.Was.Z) * blend;
        if (o.Beast is not { } w) { var t = b.Thing; if (t.Alive.Roles.Count != t.Parts.Count) return; var rest = t.Draw(1); o.Beast = w = new Beast1 { Move = new Making.Life.Mover(t.Alive), Rest = rest, Bind = t.Alive.Bind(rest), At = new V[rest.At.Count], Normal = new V[rest.At.Count], Raw = MakeView.Work(t, 1, m.Age), Yaw = yaw }; w.Move.X = x; w.Move.Z = z; w.Move.Heading = yaw; }
        var g = w.Move; float speed = Mathf.Sqrt(b.Speed.X * b.Speed.X + b.Speed.Z * b.Speed.Z), turn = Mathf.AngleDifference(g.Heading, yaw) / dt; if (m.Sense.Asleep) g.Does = Making.Life.Doing.Lie; g.X = x - Mathf.Sin(yaw) * speed * dt; g.Z = z - Mathf.Cos(yaw) * speed * dt; g.Step(dt, speed, Mathf.Clamp(turn, -8, 8), (p, q) => Maker.Floor(p, b.Foot + 0.4f, q)); Making.Life.Beast.Bend(w.Rest, w.Bind, g.Now, w.At, w.Normal);
        for (int i = 0; i < w.At.Length; i++) { w.Raw.At[i] = new(w.At[i].X - x, w.At[i].Y, w.At[i].Z - z); w.Raw.Normal[i] = new(w.Normal[i].X, w.Normal[i].Y, w.Normal[i].Z); } var old = o.Mesh.Mesh; o.Mesh.Mesh = MakeView.Build(w.Raw); old?.Dispose(); o.Mesh.Transform = new Transform3D(Basis.Identity, new Vector3(x, 0, z));
    }
    static Vector3 To(V v) => new(v.X, v.Y, v.Z);
    public void Draw(float blend, float dt)
    {
        foreach (var m in Maker.All)
        {
            var b = m.Body; if (!shown.TryGetValue(m, out var o)) { shown[m] = o = new One { Mesh = new MeshInstance3D(), Born = b.Piece ? 9 : 0, Shocks = m.Shocks }; if (b.Piece || (o.Walks = Walker.Of(o.Mesh, b.Thing, m.Age)) == null) o.Mesh.Mesh = MakeView.Of(b.Thing, 0, m.Age); AddChild(o.Mesh); if (!b.Piece) Fx.Build(o.Mesh, b.Thing); }
            o.Born += dt; var at = At(b, blend); if (o.Walks == null) o.Mesh.Transform = at; else o.Walks.Show(at, dt, o.Born >= 0.5f && b.Turn.Up.Y > 0.9f && MathF.Abs(b.Speed.Y) < 2); if (o.Born < 0.5f) continue; if (o.Walks == null && b.Thing.Alive != null && !b.Piece) Walk(m, o, blend, dt);
            bool lit = m.Burn > 0 && m.Sense.Fire > 0; if (lit != o.Lit) { o.Lit = lit; Fx.Set(o.Mesh, State.Burning, lit ? Mathf.Max(0.4f, m.Sense.Fire) : 0, To(b.Centre), b.Thing); }
            if (m.Shocks > 0 && !o.Wet) { o.Wet = true; Fx.Set(o.Mesh, State.Charged, 0.6f, null, b.Thing); } if (m.Shocks < o.Shocks) { o.Shocks = m.Shocks; var a = Maker.Moods[0].Hunter.M; Fx.Leap(To(b.Centre), new Vector3(a.X, a.Y + 0.6f * a.R, a.Z), 1); if (m.Shocks <= 0) Fx.Set(o.Mesh, State.Charged, 0); }
            if (b.Rests && !o.Wet && (m.Sense.Slip > 0 || m.Sense.Stick > 0) && b.Reach > 0.8f) { o.Wet = true; Fx.Patch(To(b.Centre), b.Reach * 0.95f, m.Sense.Stick > 0, 1, 120); }
        }
        lively = 0; gone.Clear(); foreach (var m in shown.Keys) if (m.Body.Gone || !Maker.All.Contains(m)) gone.Add(m); foreach (var m in gone) { var o = shown[m]; if (m.Broken) Fx.Splinters(m.Body.Thing, o.Mesh.Transform, To(m.Body.Centre), 0.8f); Fx.Clear(o.Mesh); o.Walks?.End(); o.Mesh.QueueFree(); shown.Remove(m); }
    }
}
