using System;
using System.Globalization;
using System.Linq;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>A sheet of things from words, each in a field of its own, without names, to judge them by eye. SCENE=res://demo/make_sheet.tscn: --words="red boat,cow,..." [--cols=10] [--turn=0.6] [--tip=0.35] --shot=out.png --size=1600x960</summary>
public partial class MakeSheet : Node3D
{
    int frames; string shot;
    public override void _Ready()
    {
        RenderingServer.DirectionalShadowAtlasSetSize(8192, true); shot = Main.Arg("shot"); var s = (Main.Arg("size") ?? "1600x960").Split('x').Select(int.Parse).ToArray(); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new(s[0], s[1]); string list = Main.Arg("words") ?? "chair"; if (list.StartsWith('@')) list = System.IO.File.ReadAllText(list[1..]); var words = list.Split(',', '\n').Select(q => q.Trim()).Where(q => q != "").ToArray();
        int cols = (int)Main.ArgF("cols", 10), rows = (words.Length + cols - 1) / cols; float turn = Main.ArgF("turn", 0.6f), tip = Main.ArgF("tip", 0.35f); float h = MathF.Max(rows, cols * s[1] / (float)s[0]);
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0.80f, 0.82f, 0.84f), AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.75f, TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.05f, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new(0.45f, 0.58f, 0.78f), SkyHorizonColor = new(0.86f, 0.88f, 0.9f), GroundBottomColor = new(0.36f, 0.33f, 0.3f), GroundHorizonColor = new(0.8f, 0.79f, 0.76f) } }, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, SsaoEnabled = true, SsaoRadius = 0.05f, SsaoIntensity = 2 };
        AddChild(new WorldEnvironment { Environment = env }); AddChild(new DirectionalLight3D { Rotation = new(-0.6f, 0.5f, 0), LightEnergy = 1.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 24, ShadowNormalBias = 3, ShadowBias = 0.06f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal }); AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = h, Position = new(cols / 2f, -rows / 2f, 6), Far = 12, Current = true });
        for (int i = 0; i < words.Length; i++)
        {
            var t = MakeWord.Thing(words[i], (uint)Main.ArgF("seed", 1), out float age); var mesh = MakeView.Of(t, (int)Main.ArgF("level", 0), age); var basis = new Basis(Vector3.Right, tip) * new Basis(Vector3.Up, -turn); Vector3 lo = new(1e9f, 1e9f, 1e9f), hi = -lo; for (int f = 0; f < mesh.GetSurfaceCount(); f++) foreach (var v in mesh.SurfaceGetArrays(f)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array()) { var q = basis * v; lo = lo.Min(q); hi = hi.Max(q); }
            if (Main.Arg("face") != null && t.Parts.Find(q => q.Name == "head") is { } face) { var m = face.Pose.Place(face.Middle); var e = face.Half; var mid0 = basis * new Vector3(m.X, m.Y, m.Z); float w = 1.5f * MathF.Max(e.X, MathF.Max(e.Y, e.Z)); lo = mid0 - Vector3.One * w; hi = mid0 + Vector3.One * w; } /* the head only: one thing a picture */ float k = 0.86f / MathF.Max(hi.X - lo.X, hi.Y - lo.Y); var mid = (lo + hi) / 2; AddChild(new MeshInstance3D { Mesh = mesh, Transform = new(basis.Scaled(new Vector3(k, k, k)), new Vector3(i % cols + 0.5f, -(i / cols) - 0.5f, 0) - mid * k) });
        }
    }
    public override void _Process(double delta)
    {
        if (++frames < 6 || shot == null) return; GetViewport().GetTexture().GetImage().SavePng(shot); GD.Print("SHOT ", shot); GetTree().Quit();
    }
}
