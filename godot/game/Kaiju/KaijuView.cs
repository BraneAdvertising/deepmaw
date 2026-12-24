using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Stand-in for the kaiju lane: shows the right model for the size at the right place, without its own movement.</summary>
public partial class KaijuView : Node3D
{
    readonly Monster m; readonly Node3D[] forms = new Node3D[4]; int shown = -1; public bool Borrowed { get; private set; }
    public KaijuView() { }
    public KaijuView(Monster monster) { m = monster; }
    public override void _Ready()
    {
        string who = m.Species.ToString().ToLowerInvariant(); if (!ResourceLoader.Exists($"res://assets/kaiju/{who}_f0.glb")) { who = "deepmaw"; Borrowed = true; }   // its own models are still to come
        for (int i = 0; i < 4; i++) { forms[i] = GD.Load<PackedScene>($"res://assets/kaiju/{who}_f{i}.glb").Instantiate<Node3D>(); forms[i].Visible = false; AddChild(forms[i]); }
    }
    public void Draw(float blend, float dt)
    {
        if (shown != m.Form) { if (shown >= 0) forms[shown].Visible = false; forms[shown = m.Form].Visible = true; }
        float r = Num.Lerp(m.PrevR, m.R, blend);
        Position = new Vector3(Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend), Num.Lerp(m.PrevZ, m.Z, blend));
        Rotation = new Vector3(0, m.PrevYaw + Num.AngDiff(m.PrevYaw, m.Yaw) * blend, 0); Scale = Vector3.One * r;
    }
}
