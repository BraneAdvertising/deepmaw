using System;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>The kaiju lane's own scene: one monster on a floor of squares one radius wide, filmed as a strip.
/// SCENE=res://demo/kaiju.tscn bash tools/port/shot.sh strip.png --act=walk|stand|turn|stop|start|hill|down|kerbs --r=8 --n=8 --cam=side|back|front --who=deepmaw</summary>
public partial class KaijuDemo : Node3D
{
    sealed class Floor : IGround { public Func<float, float, float> H; public float HeightAt(float x, float z, float y) => H(x, z); }
    World w; Monster m; KaijuView v; Camera3D cam; Floor g; float r, lead, dur, t; int n, taken, wait = 3; string act, side, shot; Image strip;
    public override void _Ready()
    {
        r = Main.ArgF("r", 8); act = Main.Arg("act", "walk"); side = Main.Arg("cam", "side"); n = (int)Main.ArgF("n", 8); shot = Main.Arg("shot"); lead = Main.ArgF("lead", act == "stand" ? 2 : 3); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(480, 320);
        w = new World(5); m = w.Add(new Monster(Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true), 0, 0, r) { IsPlayer = true }); g = new Floor { H = act switch { "hill" => (_, z) => 4 + 0.35f * z, "down" => (_, z) => 4 - 0.35f * z, "kerbs" => (_, z) => 4 + 0.15f * r * (((int)MathF.Floor(z / (1.7f * r)) % 3 + 3) % 3), _ => (_, _) => 4 } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { GroundBottomColor = new Color(0.3f, 0.3f, 0.28f), GroundHorizonColor = new Color(0.6f, 0.65f, 0.7f) } }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.1f, TonemapMode = Godot.Environment.ToneMapper.Aces, SsaoEnabled = true } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-42, 150, 0), LightEnergy = 1.6f, ShadowEnabled = true, DirectionalShadowMaxDistance = 40 * r });
        var img = Image.CreateEmpty(128, 128, true, Image.Format.Rgb8); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) img.SetPixel(x, y, x < 2 || y < 2 ? new Color(0.2f, 0.21f, 0.2f) : (x < 64) == (y < 64) ? new Color(0.42f, 0.44f, 0.41f) : new Color(0.5f, 0.52f, 0.48f)); img.GenerateMipmaps();
        var mat = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(img), Roughness = 1, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / r, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        float tilt = act == "hill" ? -MathF.Atan(0.35f) : act == "down" ? MathF.Atan(0.35f) : 0; if (act == "kerbs") for (int i = -12; i < 40; i++) { float h = 0.15f * r * ((i % 3 + 3) % 3); AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(30 * r, 4 * r, 1.7f * r) }, MaterialOverride = mat, Position = new Vector3(0, 4 + h - 2 * r, 1.7f * r * (i + 0.5f)) }); }
        else AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = Vector2.One * 1600 * r }, MaterialOverride = mat, Position = new Vector3(0, 4, 0), Rotation = new Vector3(tilt, 0, 0) });
        AddChild(v = new KaijuView(m, g)); AddChild(cam = new Camera3D { Fov = 34, Near = 0.05f * r, Far = 400 * r }); dur = Main.ArgF("t", act is "walk" or "hill" or "down" or "kerbs" ? 1.05f * m.StrideLength / m.Speed * 1.05f : 2.4f); GD.Print($"READY {act} R {r} card {RenderingServer.GetVideoAdapterName()}, {KaijuModel.Of(m.Species, m.Form).Triangles} triangles");
    }
    void Go()
    {
        bool on = t >= 0; m.In.MoveX = 0; m.In.MoveZ = act switch { "stand" => 0, "stop" => on ? 0 : 1, "start" => on ? 1 : 0, "turn" => 0, _ => 1 }; if (act == "turn" && on) m.In.MoveX = 1;
        m.Step(w, World.Dt); w.Events.Clear(); m.Y = m.PrevY = g.H(m.X, m.Z); m.Air = false; v.Draw(1, World.Dt); t += World.Dt;
    }
    public override void _Process(double delta)
    {
        if (wait-- > 0) { if (wait == 1) { t = -lead; while (t < 0) Go(); } if (wait < 2) Aim(); return; }
        if (strip == null) { strip = Image.CreateEmpty(480 * n, 320, false, Image.Format.Rgb8); }
        var pic = GetViewport().GetTexture().GetImage(); pic.Convert(Image.Format.Rgb8); strip.BlitRect(pic, new Rect2I(0, 0, 480, 320), new Vector2I(480 * taken++, 0));
        if (taken >= n) { strip.SavePng(shot ?? "user://strip.png"); GD.Print($"SHOT {shot}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); GetTree().Quit(); SetProcess(false); return; }
        float next = taken * dur / n; while (t < next) Go(); Aim(); wait = 2;
    }
    void Aim()
    {
        float a = side switch { "back" => 2.6f, "front" => 0.5f, _ => MathF.PI / 2 }, d = 7.2f * r; var at = new Vector3(m.X, g.H(m.X, m.Z), m.Z - 0.9f * r); cam.Position = at + new Vector3(MathF.Sin(a) * d, 1.5f * r, MathF.Cos(a) * d); cam.LookAt(at + Vector3.Up * 0.95f * r);
    }
}
