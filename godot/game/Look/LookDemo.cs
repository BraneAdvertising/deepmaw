using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>demo/look.tscn: a stand-in city with the hero, for the light alone. -- --hour=17 --weather=rain --quality=high --view=street|sky|sun|high|dome --r=2 --shot=file.png; --day=60 lets a day pass in that many seconds.</summary>
public partial class LookDemo : Node3D
{
    Look look; Camera3D cam; int frames; readonly string shot = Main.Arg("shot"); float day = Main.ArgF("day", 0);
    public override void _Ready()
    {
        if (Main.Arg("size") is string z && z.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        AddChild(new Quality()); AddChild(look = new Look(Main.ArgF("hour", 17), Main.Arg("weather", "clear")));
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(3000, 3000), Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/standin_ground.gdshader") } } });
        var rnd = new RandomNumberGenerator { Seed = 11 }; var t = new List<Transform3D>(); var id = new List<Color>(); var places = new List<(Vector3, float)>();
        for (int bx = -9; bx < 9; bx++) for (int bz = -9; bz < 9; bz++)
            {
                float cx = bx * 64 + 32, cz = bz * 64 + 32, mid = MathF.Exp(-(cx * cx + (cz - 170) * (cz - 170)) / 42000);
                for (int k = 0; k < 4; k++) { float w = rnd.RandfRange(17, 20), d = rnd.RandfRange(17, 20), h = 3.4f * MathF.Round(rnd.RandfRange(3, 7) + mid * rnd.RandfRange(4, 34)); t.Add(new Transform3D(Basis.FromScale(new Vector3(w, h, d)), new Vector3(cx + (k % 2 * 2 - 1) * (22 - w / 2 + 0.3f), h / 2, cz + (k / 2 * 2 - 1) * (22 - d / 2 + 0.3f)))); id.Add(new Color(rnd.Randf(), 0, 0)); }
                for (int s = -12; s <= 12; s += 24) { places.Add((new(cx + s, 0, cz - 24.4f), MathF.PI)); places.Add((new(cx - s, 0, cz + 24.4f), 0)); places.Add((new(cx - 24.4f, 0, cz - s), -MathF.PI / 2)); places.Add((new(cx + 24.4f, 0, cz + s), MathF.PI / 2)); }
            }
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new BoxMesh { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/standin_house.gdshader") } }, InstanceCount = t.Count };
        for (int i = 0; i < t.Count; i++) { m.SetInstanceTransform(i, t[i]); m.SetInstanceCustomData(i, id[i]); } AddChild(new MultiMeshInstance3D { Multimesh = m }); look.Light(places);
        float r = Main.ArgF("r", 2); var hero = new KaijuView(new Monster(Species.Deepmaw, 0, 0, r, 0.1f)); AddChild(hero); hero.Draw(1, 0);
        AddChild(cam = new Camera3D { Fov = 55, Near = 0.05f, Far = 9000, Current = true }); float arm = 4.8f * r + 2; var at = new Vector3(0, 1.35f * r, 0);
        switch (Main.Arg("view", "street"))
        {
            case "sky": cam.LookAtFromPosition(new Vector3(0, 260, 0), new Vector3(0.2f, 260.42f, 1)); break;
            case "sun": { var s = look.SunDir; cam.LookAtFromPosition(new Vector3(0, 60, 0), new Vector3(s.X, 60.18f, s.Z)); break; }
            case "high": cam.LookAtFromPosition(new Vector3(-60, 95, -190), new Vector3(20, 45, 60)); break;
            case "mist": cam.Far = 90000; cam.LookAtFromPosition(new Vector3(0, 1500, -2400), new Vector3(0, 300, 0)); look.Feet(new Monster(Species.Deepmaw, 0, 0, 1000, 0) { Depth = 500 }, 1); break;
            case "deck": cam.Far = 90000; cam.LookAtFromPosition(new Vector3(0, 2600, 0), new Vector3(0, 2360, 1000)); if (Main.Arg("high") != null) { float h = Main.ArgF("high", 2600); cam.Near = h / 3000; cam.Far = 9000 + 60 * h; cam.LookAtFromPosition(new Vector3(0, h, 0), new Vector3(0, h - 260, 1000)); } look.Fit(cam.Position.Y, cam.Position.Y / 60); Ball.Follow(new Vector3(0, 0, 3 * cam.Position.Y), cam.Position.Y); break;   // above the clouds
            case "dome": { var l = new CanvasLayer(); AddChild(l); l.AddChild(new TextureRect { Texture = look.Picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new Vector2(540, 540) }); break; }
            default: cam.LookAtFromPosition(at + new Vector3(-0.1f * arm, 0.22f * arm, -arm), at + new Vector3(0, 0.15f * arm, 0)); break;
        }
    }
    public override void _Process(double delta)
    {
        if (Main.Arg("mem") != null) { if (!asked) { asked = true; Memory(); } return; }
        if (day > 0) look.Hour = (look.Hour + (float)delta * 24 / day) % 24;
        if (Main.Arg("flash") != null && frames == (int)Main.ArgF("frames", 12) - 2) { if (Main.Arg("bolt") != null) look.Strike(Main.ArgF("bolt", .2f), Main.ArgF("km", 1)); else look.Strike(); }
        if (Main.Arg("switch") != null) Switch(delta); else if (shot != null && ++frames == (int)Main.ArgF("frames", 12)) Shoot();
    }
    bool asked;
    /// <summary>--mem: what the sky, the shadows and the haze take on the card at each level, in MB: the whole, then the change when one part is made as small as it goes.</summary>
    async void Memory()
    {
        async System.Threading.Tasks.Task<double> Mb() { for (int i = 0; i < 9; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576.0; }
        await Mb(); foreach (var l in Quality.Levels)
        {
            Quality.It.Set(l); var e = GetViewport().World3D.Environment; for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); double all = await Mb(); var line = $"MEM {l.Id}: all {all:F0}";
            RenderingServer.DirectionalShadowAtlasSetSize(256, true); line += $", shadows {all - await Mb():F1}"; RenderingServer.DirectionalShadowAtlasSetSize(l.ShadowSize, true); await Mb();
            var r = e.Sky.RadianceSize; e.Sky.RadianceSize = Sky.RadianceSizeEnum.Size32; line += $", light of the sky {all - await Mb():F1}"; e.Sky.RadianceSize = Sky.RadianceSizeEnum.Size128; line += $" (with 128: {all - await Mb():F1} less)"; e.Sky.RadianceSize = r; await Mb();
            e.VolumetricFogEnabled = false; line += $", haze {all - await Mb():F1}"; e.SsaoEnabled = false; line += $", dark corners {all - await Mb():F1} with it"; e.GlowEnabled = false; line += $", glow {all - await Mb():F1} with them"; Quality.It.Refresh(); await Mb();
            GetViewport().Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear; line += $", FSR 2 {all - await Mb():F1}"; GD.Print(line);
        }
        GetTree().Quit();
    }
    /// <summary>--switch: goes through all levels and says how long the slowest picture after each change took and what was compiled.</summary>
    int turn = -1, wait = 25; double worst, calm; long had, tick;
    void Switch(double delta)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp(); double ms = tick == 0 ? 0 : System.Diagnostics.Stopwatch.GetElapsedTime(tick, now).TotalMilliseconds; tick = now;   // delta itself is capped by the engine
        if (turn >= 0) worst = Math.Max(worst, ms); if (wait < 10) calm = calm == 0 ? ms : calm * .8 + ms * .2; if (--wait > 0) return; wait = 25;
        if (turn >= 0) GD.Print($"SWITCH to {Quality.Now.Id}: slowest {worst:F0} ms, usual there {calm:F0} ms, compiled {Look.Compiled() - had}"); worst = calm = 0; had = Look.Compiled();
        if (++turn >= 9) { Shoot(); return; } Quality.It.Set(Quality.Levels[turn % 4]);
    }
    async void Shoot()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(shot);
        GD.Print($"SHOT draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB"); await Look.Settled(this); QuitGuard.Now(GetTree());
    }
}
