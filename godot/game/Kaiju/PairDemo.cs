using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Monsters side by side in the real town, for looking at a new model beside an old one.
/// SCENE=res://demo/pair.tscn bash tools/port/shot.sh out.png --who=gormaul,deepmaw --r=8 --hour=14|22 --weather=clear|rain --near=1 (one face) --turn=0.4 --wounds=1 --charge=1 --space=1 --cracks=1 (all 0 to 1)</summary>
public partial class PairDemo : Node3D
{
    World w; Stage stage; Camera3D cam; float r; int wait = 24; readonly System.Collections.Generic.List<KaijuView> views = new(); string shot; Vector3 mid; float yaw;
    public override void _Ready()
    {
        r = Main.ArgF("r", 8); shot = Main.Arg("shot"); if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        w = new World(new MatchSetup { Seed = 7, Hour = Main.ArgF("hour", 14), StartR = r, Weather = Enum.Parse<Weather>(Main.Arg("weather", "clear"), true) }); Populate.Town(w);
        // the roomiest paved spot of the town, seen along the longest free line
        var g = new Random(3); float best = -1; Span<int> found = stackalloc int[64];
        float Free(float x, float z, float most) { float d = 2; while (d < most && w.Town.Near(x, z, d, stackalloc int[64]) == 0) d += 2; return d; }
        for (int i = 0; i < 1500; i++) { float x = (g.NextSingle() - .5f) * 700, z = (g.NextSingle() - .5f) * 700; if (!w.Town.Paved(x, z)) continue; float d = Free(x, z, 60); if (d <= best) continue; best = d; mid = new(x, w.Island.HeightAt(x, z), z); }
        float far = -1; for (int k = 0; k < 16; k++) { float a = k * MathF.PI / 8, q = 60; for (float d = r; d < 7 * r; d += r) q = MathF.Min(q, Free(mid.X + MathF.Sin(a) * d, mid.Z + MathF.Cos(a) * d, 60)); if (q > far) { far = q; yaw = a; } }
        if (Main.Arg("space") != null) KaijuView.Showing = new Vector2(Main.ArgF("space", 1), Main.ArgF("cracks", 0)); AddChild(new Quality()); AddChild(stage = new Stage(w, Main.ArgF("hour", 14))); var who = Main.Arg("who", "gormaul,deepmaw").Split(','); var side = new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw));
        for (int i = 0; i < who.Length; i++) { var p = mid + side * (i - (who.Length - 1) / 2f) * 3.1f * r; var m = w.Add(new Monster(Enum.Parse<Species>(who[i], true), p.X, p.Z, r, yaw + (i == 0 ? 1 : -1) * Main.ArgF("turn", 0.35f))); m.Y = m.PrevY = w.Island.HeightAt(p.X, p.Z); var v = new KaijuView(m, w); AddChild(v); views.Add(v); }
        AddChild(cam = new Camera3D { Fov = 40, Near = 0.03f * r, Far = 6000 }); var ahead = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); bool near = Main.Arg("near") != null; var at = near ? views[0].Position : mid;
        if (near) { var p = mid - side * (who.Length - 1) / 2f * 3.1f * r; at = new(p.X, w.Island.HeightAt(p.X, p.Z), p.Z); }
        cam.LookAtFromPosition(at + ahead * r * (near ? 2.9f : 6.2f) + Vector3.Up * r * (near ? 1.75f : 1.2f), at + Vector3.Up * r * (near ? 1.6f : 1.15f)); cam.Current = true; GD.Print($"READY room {best:F0} m, along {far:F0} m, at {mid}");
    }
    public override void _Process(double delta)
    {
        foreach (var v in views) { v.Draw(1, 1 / 15f); foreach (var n in v.FindChildren("*", "MeshInstance3D", true, false)) { var q = (MeshInstance3D)n; for (int i = 0; i < q.GetSurfaceOverrideMaterialCount(); i++) if (q.GetSurfaceOverrideMaterial(i) is ShaderMaterial h) { h.SetShaderParameter("hurt", Main.ArgF("wounds", 0)); h.SetShaderParameter("charge", Main.ArgF("charge", 0)); } } }
        if (--wait > 0) return;
        GetViewport().GetTexture().GetImage().SavePng(shot ?? "user://pair.png"); GD.Print($"SHOT {shot}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); SetProcess(false); GetTree().Quit();
    }
}
