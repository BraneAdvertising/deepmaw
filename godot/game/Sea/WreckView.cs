using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws core/Sea/Wrecks: a mesh each, only when the lens is near. One that is eaten goes up in sand, rust and the air that was still in it.</summary>
public partial class WreckView : Node3D
{
    readonly World w; readonly List<MeshInstance3D> node = new(); const float Seen = 95;
    public WreckView() { }
    public WreckView(World world) { w = world; }
    public override void _Ready()
    {
        if (w?.Wrecks == null) return; var shader = GD.Load<Shader>("res://shaders/sea/wreck.gdshader"); var mesh = new ArrayMesh[Wrecks.Kinds]; foreach (var o in w.Wrecks.All)
        {
            var m = new ShaderMaterial { Shader = shader }; m.SetShaderParameter("size", o.Long); var at = new Vector3(o.X, o.Y - 0.03f * o.Long, o.Z); var b = new Basis(Vector3.Up, o.Yaw) * new Basis(Vector3.Right, o.Pitch) * new Basis(Vector3.Back, o.Lean);
            var n = new MeshInstance3D { Mesh = mesh[(int)o.Kind] ??= SeaLifeMesh.Of(o.Kind), MaterialOverride = m, Transform = new Transform3D(b.Scaled(Vector3.One * o.Long), at), VisibilityRangeEnd = Seen + 0.6f * o.Long }; AddChild(n); node.Add(n);
        }
    }
    public void Apply(List<SimEvent> events, Drift drift)
    {
        foreach (var e in events) if (e.Kind is EventKind.Eat or EventKind.Crush && e.Target >= 0 && e.Target < w.Food.Count && w.Food.Kind[e.Target] == (byte)Wrecks.Iron) { var at = new Vector3(e.X, e.Y + 1, e.Z); drift?.Silt(at, 5, 40); drift?.Bubbles(at, 4, 60); }
    }
    int turn; public void Follow() { if (node.Count == 0) return; turn = (turn + 1) % node.Count; bool there = w.Food.Alive[w.Wrecks.All[turn].Food]; if (node[turn].Visible != there) node[turn].Visible = there; }
}
