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
        AddChild(stage = new Stage(w, Main.ArgF("hour", 23), Main.Arg("read") != null ? "clear" : "rain")); AddChild(new Quality()); AddChild(new SeaView(w.Island, w.Sea)); AddChild(cam = new ChaseCamera(first) { Fov = 40, ProcessMode = ProcessModeEnum.Disabled }); cam.MakeCurrent(); if (Main.Arg("read") != null) { AddChild(under = new UnderWater()); _ = Read(); } else _ = All();
    }
    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Save(string name) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(name); }
    UnderWater under; bool below;
    /// <summary>--read: is the hero read at once? Each monster alone, from the player's eye, in the shade, at noon, dusk and night, in snow, rain and under water; a picture and its mask each (tools/port/read.sh measures them). --only=shade,night --sizes=4,20</summary>
    async Task Read()
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture; RenderingServer.RenderLoopEnabled = false; string to = Main.Arg("out", "read"); var only = Main.Arg("only")?.Split(','); foreach (string size in Main.Arg("sizes", "0.6,4,20,100").Split(','))
        {
            float r = float.Parse(size, ci); foreach (var (name, hour, sky) in new[] { ("shade", 9f, "clear"), ("noon", 12f, "clear"), ("dusk", 17.9f, "clear"), ("night", 23f, "clear"), ("wetnight", 22f, "rain"), ("snow", 13f, "snow"), ("rain", 14f, "rain"), ("under", 13f, "clear") })
            {
                if (only != null && Array.IndexOf(only, name) < 0) continue; below = name == "under"; ready = false; float x = r < 10 ? 3 : 0, z = r < 10 ? -86 : r < 50 ? 270 : 430, y; if (below) { x = 700; z = 0; while (x < 9000 && w.Island.HeightAt(x, 0) > -6 * r - 8) x += 40; y = -3.2f * r - 4; } else y = w.Island.HeightAt(x, z);
                for (int i = 0; i < 4; i++) { if (body[i] != null) body[i].QueueFree(); float yaw = below ? 2 : MathF.PI + .35f; who[i] = new Monster((Species)i, x, z, r, yaw) { Y = y }; who[i].PrevX = x; who[i].PrevZ = z; who[i].PrevY = y; who[i].PrevYaw = yaw; if (below) who[i].Depth = 6 * r + 8; AddChild(body[i] = new KaijuView(who[i], w)); Look.Edge(body[i]); }
                float to_ = below ? 2 : MathF.PI, arm = 5.2f * r + 1.2f; var aim = new Vector3(x, y + 1.3f * r, z); var back = new Vector3(-MathF.Sin(to_), .25f, -MathF.Cos(to_)).Normalized(); cam.Near = .04f * r; cam.Far = 20000; cam.Fov = 55; cam.LookAtFromPosition(aim + back * arm, aim); if (eye == null) AddChild(eye = new Camera3D()); eye.Fov = 55; eye.Near = cam.Near; eye.Far = cam.Far; eye.GlobalTransform = cam.GlobalTransform; eye.MakeCurrent();   /* the player's own stands beside its line of sight */
                stage.Look.Hour = hour; stage.Look.Now = LookWeather.Of(sky); stage.Look.Dry(stage.Look.Now); UnderWater.Forget(); ready = true; alone = 0; RenderingServer.RenderLoopEnabled = false; await Wait(30); stage.Look.Whole(); RenderingServer.RenderLoopEnabled = true; await Wait(5);
                if (Main.Arg("cost") != null)   // what a picture of this place costs: --cost=60 pictures, the hero alone in it, after 10 to warm up; the sharpness is held still. On a software card the whole time is drawing
                {
                    var v = GetViewport(); alone = 0; float sharp = Main.ArgF("sharp", .75f); await Wait(10); int n = (int)Main.ArgF("cost", 60); var ms = new System.Collections.Generic.List<double>(); ulong was = Time.GetTicksUsec();
                    if (Main.Arg("costof") is string part && System.Linq.Enumerable.FirstOrDefault(FindChildren("*", "", true, false), q => q.GetType().Name == part) is Node3D view)   /* --costof=PlantsView: every other pair of pictures without that view, so that the machine's moods fall out; the second of each pair counts */
                    {
                        var with = new System.Collections.Generic.List<double>(); for (int i = 0; i < 4 * n; i++) { view.Visible = (i / 2 & 1) == 0; v.Scaling3DScale = sharp; await Wait(1); ulong now = Time.GetTicksUsec(); if ((i & 1) == 1) ((i / 2 & 1) == 0 ? with : ms).Add((now - was) / 1000.0); was = now; }
                        view.Visible = true; var diff = new System.Collections.Generic.List<double>(); for (int i = 0; i < n; i++) diff.Add(with[i] - ms[i]); diff.Sort(); with.Sort(); ms.Sort(); GD.Print(FormattableString.Invariant($"COSTOF {size} {name} {part} {diff[n / 2]:F1} ms, middle half {diff[n / 4]:F1} to {diff[n * 3 / 4]:F1}, of {with[n / 2]:F1} ms")); continue;
                    }
                    for (int i = 0; i < n; i++) { v.Scaling3DScale = sharp; await Wait(1); ulong now = Time.GetTicksUsec(); ms.Add((now - was) / 1000.0); was = now; }
                    ms.Sort(); GD.Print(FormattableString.Invariant($"COST {size} {name} median {ms[n / 2]:F1} ms, middle half {ms[n / 4]:F1} to {ms[n * 3 / 4]:F1}, sharp {v.Scaling3DScale:F2}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}")); continue;
                }
                for (alone = 0; alone < 4; alone++) { string f = $"{to}_{size}_{name}_{alone}"; await Wait(2); await Save(f + ".png"); stage.Look.Mask = true; await Wait(1); await Save(f + "_mask.png"); stage.Look.Mask = false; } GD.Print($"SHOT {size} {name}");
            }
        }
        QuitGuard.Now(GetTree());
    }
    int alone = -1; Camera3D eye;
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
    public override void _Process(double delta) { if (!ready) return; for (int i = 0; i < 4; i++) { body[i].Draw(1, .016f); body[i].Visible = alone < 0 || i == alone; } stage.Draw(1, cam, who[Math.Clamp(alone, 0, 3)], (float)delta); if (under != null) { var e = cam.GlobalPosition; under.Light(stage.Look.SunDir, stage.Look.Day); under.Follow(e, 0, w.Island.HeightAt(e.X, e.Z), 0, who[0].R); } }
}
