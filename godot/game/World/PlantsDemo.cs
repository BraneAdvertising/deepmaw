using System;
using System.Collections.Generic;
using System.Diagnostics;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Trees alone, near. SCENE=res://demo/plants.tscn bash tools/port/shot.sh out.png --hour=15: the four kinds in a row; every second one is crushed at once, three others are pushed over and stay, and four pictures follow (out_0.png ...). Prints the cost of sorting 3000 trees. --portrait=1: fir, oak, birch and bush in a row, whole and undisturbed: near, from 30 m, from 75 m, near against the light.</summary>
public partial class PlantsDemo : Node3D
{
    World w; PlantsView view; Camera3D cam; Monster hero; int frames;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        w = new World(7); w.Sea.Gale = Main.ArgF("gale", 0); hero = w.Add(new Monster(Species.Deepmaw, 0, -30, 6)); float x0 = 32, z0 = 32; bool row4 = Main.Arg("portrait") != null; if (row4) { hero.X = hero.PrevX = -400; foreach (var (dx, form, size) in new[] { (-6.6f, 1, 2.4f), (0.6f, 2, 2.3f), (6f, 3, 2.3f), (9.6f, 4, 1f) }) { w.Food.Add(FoodKind.Tree, x0 + dx, w.Island.HeightAt(x0 + dx, z0), z0, dx, size, 0.18f); w.Food.Form[w.Food.Count - 1] = (byte)form; } } else for (int i = 0; i < 12; i++) { float x = x0 - 22 + i * 4, z = z0 + (i & 1) * 3; w.Food.Add(FoodKind.Tree, x, w.Island.HeightAt(x, z), z, i, i % 4 == 3 ? 0.9f : 2 + 0.1f * i, 0.18f); if (Main.Arg("row") != null) w.Food.Form[i] = 2; }
        foreach (var (rx, rz, rs) in new[] { (22f, 22f, 1.3f), (24.2f, 21f, 0.4f), (37f, 20f, 2.2f), (40.4f, 19f, 0.8f), (34.6f, 17.6f, 0.5f), (30f, 15f, 0.25f) }) w.Food.Add(FoodKind.Rock, rx, w.Island.HeightAt(rx, rz), rz, rx, rs, 0.25f);
        if (Main.Arg("moon") != null) Moon(); else AddChild(new LookStandIn(Main.ArgF("hour", 15))); AddChild(new IslandView(w.Island)); AddChild(view = new PlantsView(w)); AddChild(cam = new Camera3D { Fov = 50, Far = 5000 }); var eye = new Vector3(x0, w.Island.HeightAt(x0, z0 - 26) + 3.2f, z0 - 26); cam.LookAtFromPosition(eye, new Vector3(x0, eye.Y + 0.4f, z0)); cam.MakeCurrent(); if (Main.Arg("near") != null) { cam.LookAtFromPosition(new Vector3(35, w.Island.HeightAt(35, 11) + 2.2f, 11), new Vector3(38, w.Island.HeightAt(38, 20) + 0.6f, 20)); }
    }
    /// <summary>--moon: a plain night to judge the plants by, until the look lane's own is here (LookStandIn knows none).</summary>
    void Moon()
    {
        var m = new DirectionalLight3D { LightColor = new Color(0.62f, 0.74f, 1), LightEnergy = 0.32f, ShadowEnabled = true, DirectionalShadowMaxDistance = 300 }; AddChild(m); m.LookAtFromPosition(Vector3.Zero, new Vector3(-0.6f, -0.75f, 0.35f));
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.012f, 0.018f, 0.035f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.3f, 0.42f, 0.7f), AmbientLightEnergy = 0.12f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.6f, SsaoEnabled = true } });
    }
    public override void _Process(double delta) { view.Draw(cam, hero, 0); if (++frames == 6) { if (Main.Arg("portrait") != null) Portrait(); else Take(); } }
    async void Portrait()
    {
        string shot = Main.Arg("shot") ?? "plants.png"; int k = 0; foreach (float away in new[] { 13f, 30, 75, -13 })
        {
            float z = 32 - away; var eye = new Vector3(33, w.Island.HeightAt(33, z) + 1.8f, z); if (MathF.Abs(away) > 20) cam.Fov = away > 50 ? 25 : 40; else cam.Fov = 62; cam.LookAtFromPosition(eye, new Vector3(33, w.Island.HeightAt(33, 32) + 3.4f, 32)); for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(shot.Replace(".png", $"_{k++}.png"));
        }
        QuitGuard.Now(GetTree());
    }
    async void Take()
    {
        string shot = Main.Arg("shot") ?? "plants.png"; void Save(int i) => GetViewport().GetTexture().GetImage().SavePng(shot.Replace(".png", $"_{i}.png")); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Save(0);
        var e = new List<SimEvent>(); for (int i = 0; i < 12; i += 2) { e.Add(new SimEvent(EventKind.Crush, w.Food.X[i], w.Food.Y[i], w.Food.Z[i], w.Food.Size[i], hero.Id, i)); w.Food.Remove(i); } foreach (int i in new[] { 1, 5, 9 }) { w.Food.Fell(i, 0.5f - 0.12f * i); e.Add(new SimEvent(EventKind.Fell, w.Food.X[i], w.Food.Y[i], w.Food.Z[i], w.Food.Size[i], hero.Id, i)); } view.Apply(e); int k = 1;
        foreach (float dt in new[] { 0.45f, 0.35f, 1f }) { view.Draw(cam, hero, dt); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Save(k++); }
        for (int i = 0; i < 3000; i++) w.Food.Add(FoodKind.Tree, w.Rng.Range(-500, 500), 4, w.Rng.Range(-500, 500), i, w.Rng.Range(1.6f, 3.2f)); e.Clear(); view.Apply(e); var t = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) { cam.Position += new Vector3(5, 0, 0); view.Draw(cam, hero, 0); }
        GD.Print($"SHOT sorting 3000 trees {t.Elapsed.TotalMilliseconds / 20:F2} ms; triangles near {PlantMeshes.Fir(false).Triangles}, {PlantMeshes.Oak(false).Triangles}, {PlantMeshes.Birch(false).Triangles}, {PlantMeshes.Bush(false).Triangles}, far {PlantMeshes.Fir(true).Triangles}, {PlantMeshes.Oak(true).Triangles}, {PlantMeshes.Birch(true).Triangles}, {PlantMeshes.Bush(true).Triangles}"); QuitGuard.Now(GetTree());
    }
}
