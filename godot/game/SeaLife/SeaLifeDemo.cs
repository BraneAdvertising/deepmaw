using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw.SeaModels;

/// <summary>Sea life on its own: godot --path godot demo/sea_life.tscn -- [--show=line|school|giants|reef|thrown] [--only=great_white,orca] [--shot=file.png] [--after=1.5] [--size=1280x720] [--night]
/// Prints what each model costs. Without --shot: hold the right mouse button and use W A S D to swim round.</summary>
public partial class SeaLifeDemo : Node3D
{
    readonly Dictionary<string, string> arg = new(); Camera3D cam; double t, after; int frames; School school; Thrown thrown; SeaAnimal hunter; Vector2 look;
    string A(string k, string d) => arg.TryGetValue(k, out var v) ? v : d;

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { var p = a.TrimStart('-').Split('=', 2); arg[p[0]] = p.Length > 1 ? p[1] : "1"; }
        var size = A("size", "1280x720").Split('x').Select(int.Parse).ToArray(); if (arg.ContainsKey("shot")) { DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); DisplayServer.WindowSetSize(new Vector2I(size[0], size[1])); }
        after = double.Parse(A("after", "1.5"), System.Globalization.CultureInfo.InvariantCulture); bool night = arg.ContainsKey("night"); var deep = night ? new Color(.004f, .015f, .03f) : new Color(.03f, .20f, .28f);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = deep, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.35f, .75f, .9f), AmbientLightEnergy = night ? .10f : .55f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogLightColor = deep, FogDensity = .012f, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-68, 35, 0), LightColor = new Color(1, .96f, .86f), LightEnergy = night ? .15f : 2.4f, ShadowEnabled = true });
        cam = new Camera3D { Fov = 50, Far = 900 }; AddChild(cam); string show = A("show", "line");
        if (show == "thrown") { AddChild(thrown = new Thrown()); cam.Position = new Vector3(0, 12, 60); cam.LookAt(new Vector3(0, 8, 0)); }   // the torn water alone, from one place
        else if (show == "school") { school = new School { Kind = A("only", "sardine"), Count = 900, Radius = 2.6f, Fear = 3.2f }; AddChild(school); hunter = new SeaAnimal("yellowfin_tuna"); AddChild(hunter); cam.Position = new Vector3(5.5f, .8f, 4); cam.LookAt(Vector3.Zero); }
        else
        {
            var all = DirAccess.GetFilesAt("res://assets/sea_life").Select(f => f.Replace(".import", "")).Where(f => f.EndsWith(".glb")).Select(f => f[..^4]).Distinct().OrderBy(f => f).ToArray(); var pick = A("only", "") is { Length: > 0 } o ? o.Split(',') : all; int n = pick.Length, c = Mathf.CeilToInt(Mathf.Sqrt(n * 1.5f)); int row = 0;
            for (int i = 0; i < n; i++)
            {
                var s = new SeaAnimal(pick[i]); AddChild(s); var l = SeaAnimal.Levels(s); float k = 1.5f / s.Length; s.Scale = Vector3.One * k; row = i / c; s.Position = new Vector3((i % c - (c - 1) / 2f) * 1.9f, -(row - (n - 1) / c / 2f) * 1.25f, 0); s.RotationDegrees = new Vector3(0, -62, 0);
                GD.Print($"{pick[i]}: {s.Length:0.00} m, triangles {string.Join(" / ", l.Select(m => m == null ? "-" : (((ArrayMesh)m.Mesh).SurfaceGetArrayIndexLen(0) / 3).ToString()))}, clip {(s.Player == null ? "none" : s.Player.CurrentAnimation + " " + s.Player.CurrentAnimationLength.ToString("0.0") + " s")}");
            }
            var vr = GetViewport().GetVisibleRect().Size; float asp = vr.X / vr.Y, w = c * 1.9f, h = (row + 1) * 1.25f; cam.Position = new Vector3(0, 0, Mathf.Max(h * .55f, w * .55f / asp) / Mathf.Tan(Mathf.DegToRad(25)) + .6f);
        }
    }

    public override void _Input(InputEvent e) { if (e is InputEventMouseMotion m && Input.IsMouseButtonPressed(MouseButton.Right)) { look -= m.Relative * .003f; cam.Rotation = new Vector3(look.Y, look.X, 0); } }

    public override async void _Process(double dt)
    {
        t += dt; frames++;
        if (thrown != null) { thrown.Tear(Vector3.Zero, Vector3.Right, Vector3.Zero, 5, 16, 60, (float)dt); thrown.Follow(cam.Position, (float)t); }
        if (school != null) { float a = (float)t * .7f; var p = new Vector3(Mathf.Cos(a) * 3.2f, Mathf.Sin(a * .6f) * .6f, Mathf.Sin(a) * 3.2f - 1.4f * (float)t); hunter.LookAtFromPosition(p, p + new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a) - .6f)); school.Hunter = p; hunter.Effort = 2; }
        if (!arg.TryGetValue("shot", out var f)) { var v = new Vector3((Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0), 0, (Input.IsKeyPressed(Key.S) ? 1 : 0) - (Input.IsKeyPressed(Key.W) ? 1 : 0)); cam.Position += cam.Basis * v * (float)dt * 4; return; }
        if (t < after || frames < 6) return; arg.Remove("shot"); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(f);
        GD.Print($"drawn {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} triangles in {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} calls, video memory {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1e6:0} MB"); GetTree().Quit();
    }
}
