using System.Collections.Generic;
using Deepmaw.Core.Modes;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Draws what the person of the maker's mode has made (core/Modes/Maker): the mesh of the recipe where the rules say the thing is, fire on what burns; a new one builds itself, a broken one splinters (game/Fx).</summary>
public partial class MakerView : Node3D
{
    sealed class One { public MeshInstance3D Mesh; public bool Fire; public float Born; }
    public Maker Maker; public Fx Fx; readonly Dictionary<Maker.Made, One> shown = new(); readonly List<Maker.Made> gone = new(); OmniLight3D glow;

    public override void _Ready()
    {
        MakeView.Skin(); AddChild(glow = new OmniLight3D { LightColor = new Color(1, 0.5f, 0.2f), OmniRange = 14, LightEnergy = 0 });
    }
    static Transform3D At(Body b, float t)
    {
        Quaternion Q(Pose p) => new Basis(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z)).Orthonormalized().GetRotationQuaternion(); var turn = new Basis(Q(b.WasTurn).Slerp(Q(b.Turn), t)); var c = new Vector3(b.Was.X + (b.At.X - b.Was.X) * t, b.Was.Y + (b.At.Y - b.Was.Y) * t, b.Was.Z + (b.At.Z - b.Was.Z) * t); var o = b.Thing.Balance; return new Transform3D(turn, c - turn * new Vector3(o.X, o.Y, o.Z));
    }
    public void Draw(float blend, float dt)
    {
        Maker.Made bright = null; bool parted = false; float most = 0; foreach (var m in Maker.All)
        {
            var at = At(m.Body, blend); if (!shown.TryGetValue(m, out var o)) { shown[m] = o = new One { Mesh = new MeshInstance3D { Mesh = MakeView.Of(m.Body.Thing, 0), Transform = at } }; AddChild(o.Mesh); if (!m.Body.Piece) Fx.Build(o.Mesh, m.Body.Thing); else parted = true; }
            o.Born += dt; o.Mesh.Transform = at; float fire = m.Burn > 0 && o.Born > 0.6f ? m.Sense.Fire : 0; /* once it stands */ if (fire > 0 || o.Fire) { Fx.Set(o.Mesh, State.Burning, fire, null, m.Body.Thing); o.Fire = fire > 0; } if (fire > most) { most = fire; bright = m; }
        }
        glow.LightEnergy = bright == null ? 0 : 3.2f * most * (Ui.UiSettings.Flashing ? 0.85f + 0.15f * Mathf.Sin(Maker.World.Time * 23) : 1); if (bright != null) { var c = bright.Body.Centre; glow.Position = new Vector3(c.X, bright.Body.Foot + 1.45f, c.Z); }
        gone.Clear(); foreach (var m in shown.Keys) if (m.Body.Gone || !Maker.All.Contains(m)) gone.Add(m); foreach (var m in gone) { if (parted) { var c = m.Body.Centre; Fx.Splinters(m.Body.Thing, At(m.Body, 1), new Vector3(c.X, c.Y, c.Z), 0.8f); } /* it is gone and pieces came in the same step: it broke */ Fx.Clear(shown[m].Mesh); shown[m].Mesh.QueueFree(); shown.Remove(m); }
    }
}
