using System; using Godot;
namespace Deepmaw.Story;

/// <summary>At night the hero carries its own light, the lure, and a cool one follows the lens, or it would be a black shape before black houses.</summary>
public partial class HeroLight : Node3D
{
    readonly OmniLight3D key = new() { LightColor = new Color(0.72f, 0.84f, 1), LightEnergy = 0.2f /* a trace: the light of the night on bodies comes from shaders/look/body.gdshaderinc now */, OmniAttenuation = 0.8f, LightSpecular = 0.3f }, lure = new() { LightColor = new Color(0.4f, 0.9f, 1), LightEnergy = 1 };
    public override void _Ready() { AddChild(key); AddChild(lure); }
    public void Follow(Vector3 at, float yaw, float r, Vector3 eye) { var to = (eye - at).Normalized(); key.Position = at + to * 2.6f * r + new Vector3(-to.Z, 0, to.X) * 1.8f * r + Vector3.Up * 3.4f * r; key.OmniRange = 7.5f * r; lure.Position = at + new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)) * 1.7f * r + Vector3.Up * 2.5f * r; lure.OmniRange = 5 * r; }
}
