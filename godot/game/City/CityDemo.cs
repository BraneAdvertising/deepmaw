using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The city lane's own scene: a street with houses on both sides, a monster that walks through them.  SCENE=res://demo/city.tscn bash tools/port/shot.sh out.png --r=8 --after=6 [--ray] --cam=x,y,z,tx,ty,tz --hour=15</summary>
public partial class CityDemo : Node3D, IHouses
{
    World world; Breaking breaking; HouseView view; KaijuView kaiju; Monster hero; Camera3D cam; readonly List<Vector4> looks = new(); readonly List<Vector3> feet = new(); readonly HashSet<int> gone = new(); float after; string shot; bool ray; float ground; double worst, all; int steps;
    static Texture2DArray Layers(string file) { var im = Image.LoadFromFile(ProjectSettings.GlobalizePath("res://speedtest/assets/" + file + ".jpg")); int w = im.GetWidth(), n = im.GetHeight() / w; var a = new Godot.Collections.Array<Image>(); for (int i = 0; i < n; i++) { var q = im.GetRegion(new Rect2I(0, i * w, w, w)); q.GenerateMipmaps(); a.Add(q); } var t = new Texture2DArray(); t.CreateFromImages(a); return t; }
    public override void _Ready()
    {
        shot = Main.Arg("shot"); after = Main.ArgF("after", 4); ray = Main.Arg("ray") != null; if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        world = new World((uint)Main.ArgF("seed", 7)); var r = new Rng(41); ground = Island.Plate; for (int side = -1; side <= 1; side += 2) for (float x = -130; x < 130;) { float w = 15 + 3 * r.Int(6), d = 18 + 3 * r.Int(3), hgt = 9 + 3 * r.Int(r.Chance(0.25f) ? 16 : 6); if (side < 0 && x is > -25 and < 5) hgt = 48; looks.Add(new(w, d, hgt, (r.Chance(0.4f) ? r.Int(10) : 10 + r.Int(6)) + r.Next() * 0.98f)); feet.Add(new(x + w / 2, ground, side * (11 + d / 2))); x += w + (r.Chance(0.2f) ? 5 : 0.4f); }
        world.Systems.Add(breaking = new Breaking(world, this)); float R = Main.ArgF("r", 8); hero = world.Add(new Monster(Species.Deepmaw, Main.ArgF("x", 0), Main.ArgF("z", 14), R, Main.ArgF("yaw", MathF.PI)));
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/city/ruin.gdshader") }; foreach (var n in new[] { "facade", "wall", "ground" }) { m.SetShaderParameter(n + "_col", Layers(n + (n == "ground" ? "" : "s") + "_col")); m.SetShaderParameter(n + "_nrm", Layers(n + (n == "ground" ? "" : "s") + "_nrm")); }
        AddChild(new LookStandIn(Main.ArgF("hour", 15))); AddChild(view = new HouseView(breaking, m, id => looks[id])); for (int i = 0; i < looks.Count; i++) breaking.Houses[i] = Open(i);   // the stand-in draws every house as rooms; the real town draws the whole ones itself
        AddChild(kaiju = new KaijuView(hero, world)); void Plane(float w, float d, float x, float y, float z, Color c) => AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(w, d) }, Position = new(x, y, z), MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Roughness = 0.95f } });
        Plane(900, 900, 0, ground - 0.02f, 0, new(0.3f, 0.29f, 0.27f)); Plane(900, 14, 0, ground, 0, new(0.075f, 0.075f, 0.08f)); AddChild(cam = new Camera3D { Fov = 60, Far = 3000 }); var q = (Main.Arg("cam") ?? "-16,8,-6,2,6,14").Split(','); float F(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); cam.LookAtFromPosition(new(F(0), ground + F(1), F(2)), new(F(3), ground + F(4), F(5))); cam.MakeCurrent();
        GD.Print($"READY {looks.Count} houses, card {RenderingServer.GetVideoAdapterName()}");
    }
    void Fell() { int t = -1; for (int i = 0; i < looks.Count; i++) if (feet[i].Z < 0 && MathF.Abs(feet[i].X) < 45 && (t < 0 || looks[i].Z > looks[t].Z)) t = i; var h = breaking.Houses[t]; for (float x = -looks[t].X / 2; x <= looks[t].X / 2; x += 3) breaking.Strike(BlowKind.Blow, feet[t].X + x, ground + 1.5f, feet[t].Z - looks[t].Y / 2, feet[t].X + x, ground + 1.5f, feet[t].Z + looks[t].Y / 2, 2, -1); GD.Print($"FELL house {t} at {feet[t]} {looks[t]}"); }
    void Step() { if (world.Tick == 20 && Main.Arg("fell") != null) Fell(); hero.In.MoveZ = ray ? 0 : world.Time < Main.ArgF("walk", 99) ? MathF.Cos(Main.ArgF("yaw", MathF.PI)) : 0; if (ray && world.Time > 0.5f && world.Time < 2.5f && world.Tick % 4 == 0) { float u = world.Time - 1.5f; breaking.Strike(BlowKind.Ray, u * 14 - 1, ground + 13 + u, -11, u * 14 + 1, ground + 13 + u, -22, 1.7f, 0); } var t = System.Diagnostics.Stopwatch.GetTimestamp(); world.Step(); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; worst = Math.Max(worst, world.Tick > 5 ? ms : 0); all += ms; steps++; world.Events.Clear(); }
    public override void _Process(double delta)
    {
        if (shot != null) { while (world.Time < after) { Step(); if (world.Tick % 6 == 0) view.Draw(1, world.Time, true); } } else Step();
        kaiju.Draw(1, (float)delta); view.Draw(1, world.Time, shot != null); if (shot == null || ++frames < 4) return; Shoot(shot); shot = null;
    }
    int frames; async void Shoot(string file) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file} R {hero.R:F1} rules {all / steps:F3} ms, worst {worst:F1}; houses hit {breaking.Houses.Count}, falling {breaking.Falls.Count}; draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, worst upload {view.WorstUpload:F1} ms"); QuitGuard.Now(GetTree()); }

    public int Near(float x, float z, float r, Span<int> found) { int n = 0; for (int i = 0; i < looks.Count && n < found.Length; i++) if (!gone.Contains(i) && MathF.Abs(x - feet[i].X) < r + looks[i].X / 2 && MathF.Abs(z - feet[i].Z) < r + looks[i].Y / 2) found[n++] = i; return n; }
    public House Open(int id) => new(id, feet[id].X, feet[id].Y, feet[id].Z, looks[id].X, looks[id].Y, looks[id].Z, looks[id].W >= 10 ? 3 : 4);
    public void Gone(int id) => gone.Add(id);
}
