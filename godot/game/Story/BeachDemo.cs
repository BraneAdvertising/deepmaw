using System; using System.Linq; using Godot;
namespace Deepmaw.Story;

/// <summary>All beach things in one row, for a look at the models: res://demo/beach.tscn -- --shots=dir [--only=dog,cone] [--turn=0.6]</summary>
public partial class BeachDemo : Node3D
{
    int n; public override void _Ready()
    {
        var w = new Core.World(new Core.MatchSetup { Seed = 7 }, 560); var only = Main.Arg("only")?.Split(','); var names = Core.Story.Shore.Kinds.Take(48).Select(k => k.Name).Where(k => !k.StartsWith("person") && (only == null || only.Contains(k))).ToArray(); ShoreView.Row(this, names, Main.ArgF("turn", 0.6f));
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.55f, 0.62f, 0.7f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.6f, 0.68f, 0.8f), AmbientLightEnergy = 0.7f, TonemapMode = Godot.Environment.ToneMapper.Filmic } }); var sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.6f, LightColor = new Color(1, 0.95f, 0.85f) }; sun.Rotation = new(-0.8f, 0.7f, 0); AddChild(sun);
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(60, 60) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.62f, 0.45f), Roughness = 1 } }); int c = (int)MathF.Ceiling(MathF.Sqrt(names.Length * 1.8f)), r = (names.Length + c - 1) / c; var cam = new Camera3D { Fov = 24, Position = new(0, 0.5f * c + 0.4f, 1.0f * c + 1.2f * r + 0.6f) }; AddChild(cam); cam.LookAt(new(0, 0.3f, 0)); cam.Current = true;
    }
    public override void _Process(double dt) { if (++n == 12) { GetViewport().GetTexture().GetImage().SavePng(Main.Arg("shots") + "/beach.png"); GD.Print("SHOT"); GetTree().Quit(); } }
}
