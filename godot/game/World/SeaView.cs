using Godot;

namespace Deepmaw;

/// <summary>Stand-in for the sea lane: a flat sea that follows the camera.</summary>
public partial class SeaView : MeshInstance3D
{
    public override void _Ready() { Mesh = new PlaneMesh { Size = new Vector2(16000, 16000), SubdivideWidth = 8, SubdivideDepth = 8 }; MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea_standin.gdshader") }; CastShadow = ShadowCastingSetting.Off; }
    public void Follow(Vector3 eye) => Position = new Vector3(Mathf.Snapped(eye.X, 64), 0, Mathf.Snapped(eye.Z, 64));
}
