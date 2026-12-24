using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Can one read the monsters at night? All four side by side in the real town at R 0.4, 1.4, 8 and 40, clear and in rain; three pictures each: without the light of Look.Bodies, with it, and the bodies as a flat mask, so that
/// tools/port/night.sh can measure them against what is behind them. --hour=23 --quality=low|high --out=folder/name</summary>
public partial class NightDemo : Node3D
{
    World w; Stage stage; ChaseCamera cam; readonly Monster[] who = new Monster[4]; readonly KaijuView[] body = new KaijuView[4]; bool ready;
    public override void _Ready()
    {
        GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(960, 540); w = new World(7); Populate.Town(w); var first = w.Add(new Monster(Species.Deepmaw, 0, 2000, 1, 0));
        AddChild(stage = new Stage(w, Main.ArgF("hour", 23), "rain")); AddChild(new Quality()); AddChild(new SeaView(w.Island, w.Sea)); AddChild(cam = new ChaseCamera(first) { Fov = 40, ProcessMode = ProcessModeEnum.Disabled }); cam.MakeCurrent(); _ = All();
    }
    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Save(string name) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(name); }
    async Task All()
    {
        string to = Main.Arg("out", "night"); bool shore = Main.Arg("shore") != null; foreach (float r in shore ? new[] { 2, 8f } : new[] { .4f, 1.4f, 8, 40 })   /* --shore: on the dark beach, where no lamp stands */
        {
            float z = shore ? w.Island.CoastAt(MathF.PI / 2) - 12 - 1.5f * r : r < 3 ? -60 : r < 20 ? 330 : 420, step = 2.35f * r; float high = 0; for (int i = 0; i < 4; i++) { if (body[i] != null) body[i].QueueFree(); float x = (i - 1.5f) * step; who[i] = new Monster((Species)i, x, z, r, .55f) { Y = w.Island.HeightAt(x, z) }; who[i].PrevX = x; who[i].PrevZ = z; who[i].PrevY = who[i].Y; who[i].PrevYaw = .55f; high = MathF.Max(high, who[i].Y); AddChild(body[i] = new KaijuView(who[i], w)); Look.Edge(body[i]); }
            cam.Near = .05f * r; cam.Far = 9000; cam.LookAtFromPosition(new Vector3(0, high + 1.7f * r, z + (shore ? -7.6f : 7.6f) * r), new Vector3(0, high + 1.25f * r, z)); ready = true; await Wait(3);
            foreach (var sky in new[] { "clear", "rain" }) { stage.Look.Now = LookWeather.Of(sky); stage.Look.Dry(stage.Look.Now); string f = $"{to}_{r.ToString(System.Globalization.CultureInfo.InvariantCulture)}_{sky}"; Look.Old = true; await Wait(18); await Save(f + "_old.png"); Look.Old = false; await Wait(9); await Save(f + "_new.png"); stage.Look.Mask = true; await Wait(9); await Save(f + "_mask.png"); stage.Look.Mask = false; GD.Print("SHOT " + f); }
        }
        QuitGuard.Now(GetTree());
    }
    public override void _Process(double delta) { if (!ready) return; foreach (var b in body) b.Draw(1, .016f); stage.Draw(1, cam, who[0], (float)delta); }
}
