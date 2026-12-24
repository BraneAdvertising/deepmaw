using System;
using System.Collections.Generic;
using System.Diagnostics;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Trees alone, near. SCENE=res://demo/plants.tscn bash tools/port/shot.sh out.png --hour=15: the four kinds in a row; every second one is crushed at once and four pictures follow (out_0.png ...). Prints the cost of sorting 3000 trees.</summary>
public partial class PlantsDemo : Node3D
{
    World w; PlantsView view; Camera3D cam; Monster hero; int frames;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        w = new World(7); hero = w.Add(new Monster(Species.Deepmaw, 0, -30, 6)); float x0 = 32, z0 = 32; for (int i = 0; i < 12; i++) { float x = x0 - 22 + i * 4, z = z0 + (i & 1) * 3; w.Food.Add(FoodKind.Tree, x, w.Island.HeightAt(x, z), z, i, i % 4 == 3 ? 0.9f : 2 + 0.1f * i, 0.18f); }
        AddChild(new LookStandIn(Main.ArgF("hour", 15))); AddChild(new IslandView(w.Island)); AddChild(view = new PlantsView(w)); AddChild(cam = new Camera3D { Fov = 50, Far = 5000 }); var eye = new Vector3(x0, w.Island.HeightAt(x0, z0 - 26) + 3.2f, z0 - 26); cam.LookAtFromPosition(eye, new Vector3(x0, eye.Y + 0.4f, z0)); cam.MakeCurrent();
    }
    public override void _Process(double delta) { view.Draw(cam, hero, 0); if (++frames == 6) Take(); }
    async void Take()
    {
        string shot = Main.Arg("shot") ?? "plants.png"; void Save(int i) => GetViewport().GetTexture().GetImage().SavePng(shot.Replace(".png", $"_{i}.png")); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Save(0);
        var e = new List<SimEvent>(); for (int i = 0; i < 12; i += 2) { e.Add(new SimEvent(EventKind.Crush, w.Food.X[i], w.Food.Y[i], w.Food.Z[i], w.Food.Size[i], hero.Id, i)); w.Food.Remove(i); } view.Apply(e); int k = 1;
        foreach (float dt in new[] { 0.45f, 0.35f, 1f }) { view.Draw(cam, hero, dt); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Save(k++); }
        for (int i = 0; i < 3000; i++) w.Food.Add(FoodKind.Tree, w.Rng.Range(-500, 500), 4, w.Rng.Range(-500, 500), i, w.Rng.Range(1.6f, 3.2f)); e.Clear(); view.Apply(e); var t = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) { cam.Position += new Vector3(5, 0, 0); view.Draw(cam, hero, 0); }
        GD.Print($"SHOT sorting 3000 trees {t.Elapsed.TotalMilliseconds / 20:F2} ms; triangles near {PlantMeshes.Fir(false).Triangles}, {PlantMeshes.Oak(false).Triangles}, {PlantMeshes.Birch(false).Triangles}, {PlantMeshes.Bush(false).Triangles}, far {PlantMeshes.Fir(true).Triangles}, {PlantMeshes.Oak(true).Triangles}, {PlantMeshes.Birch(true).Triangles}, {PlantMeshes.Bush(true).Triangles}"); GetTree().Quit();
    }
}
