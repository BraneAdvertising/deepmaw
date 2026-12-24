// The graphics levels on their own: godot/demo/quality.tscn. The running game with a street of test houses round the hero (the city lane's come later).
//   --quality=high --r=8 --shot=f.png       one picture             --with=sdfgi,ssil,ssr,air / --without=...   switches on top of the level, to compare
//   --pic=f.png --frames=30                 a picture after so many drawn ones (bounce light needs time to settle) and the usual time of one
//   --test=live [--trial]                   the first start, the resolution controller and a choice in the menu, as lines
//   --test=switch                           goes through all levels and resolutions in play and prints the longest picture and the programs the engine built after each
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Deepmaw;

public partial class QualityDemo : Node3D
{
    Main main; readonly List<(string name, Action act)> plan = new(); int at = -1, left; long last; double worst, sum; int n; long programs; string test;
    static long Programs() => (long)(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization));
    public override void _Ready()
    {
        test = Main.Arg("test"); if (test == "live") { Ui.UiSettings.Path = "user://quality_demo.cfg"; Quality.ForgetPick(); }
        AddChild(main = new Main { Name = "Main" }); main.AddChild(new Quality()); Quality.WantSsr = Main.Arg("wet") != null; Houses(); if (test == "live") { Quality.It.TooSlow += () => GD.Print("LIVE too slow at the smallest picture"); Quality.Changed += () => GD.Print($"LIVE level {Quality.Now.Id}"); } CallDeferred(nameof(Extras)); if (test != "switch") return;
        foreach (string id in new[] { "low", "medium", "high", "ultra", "high", "medium", "low", "ultra" }) plan.Add((id, () => Quality.It.Set(Quality.Find(id))));
        foreach (float s in new[] { 0.85f, 0.65f, 0.5f, 1f }) plan.Add(($"scale {s}", () => GetViewport().Scaling3DScale = s));
        foreach (string x in new[] { "sdfgi", "ssil", "ssr", "air" }) { plan.Add(($"{x} on", () => Turn(x, true))); plan.Add(($"{x} off", () => Turn(x, false))); }
        if (Main.Arg("only") == "scale") { plan.Clear(); foreach (string id in new[] { "low", "high" }) { plan.Add((id, () => Quality.It.Set(Quality.Find(id)))); foreach (float s in new[] { 0.5f, 0.74f, 0.5f, 0.74f, 0.65f }) plan.Add(($"{id} {s}", () => GetViewport().Scaling3DScale = s)); } plan.Add(("high taa", () => { var v = GetViewport(); v.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr; v.UseTaa = true; })); foreach (float s in new[] { 0.5f, 0.74f, 0.65f }) plan.Add(($"fsr1 {s}", () => GetViewport().Scaling3DScale = s)); }
        left = 12;
    }
    void Extras() { foreach (string x in (Main.Arg("with") ?? "").Split(',')) Turn(x, true); foreach (string x in (Main.Arg("without") ?? "").Split(',')) Turn(x, false); }
    void Turn(string what, bool on)
    {
        Godot.Environment e = null; foreach (var w in GetTree().Root.FindChildren("*", "WorldEnvironment", true, false)) e = ((WorldEnvironment)w).Environment ?? e; if (e == null) return;
        switch (what)
        {
            case "sdfgi": e.SdfgiEnabled = on; e.SdfgiUseOcclusion = true; e.SdfgiMinCellSize = Math.Clamp(0.12f * main.Player.R, 0.1f, 2); break;
            case "ssil": e.SsilEnabled = on; e.SsilRadius = 5; break; case "ssr": e.SsrEnabled = on; break; case "ssao": e.SsaoEnabled = on; break;
            case "air": e.VolumetricFogEnabled = on; e.VolumetricFogDensity = 0.004f; e.VolumetricFogLength = 160; break;
        }
    }
    /// <summary>A street canyon with a red and a white side, windows that shine and a wet strip: what bounce light, contact shade and mirrors have to show.</summary>
    void Houses()
    {
        var p = main.Player; float y0 = 0; var rnd = new Random(5); Color[] wall = { new(0.52f, 0.2f, 0.14f), new(0.78f, 0.75f, 0.68f), new(0.42f, 0.45f, 0.48f), new(0.66f, 0.55f, 0.36f) }; float yaw = p.Yaw; var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); var s = new Vector3(f.Z, 0, -f.X); var c = new Vector3(p.X, 0, p.Z);
        for (int side = -1; side <= 1; side += 2) for (int i = -2; i < 9; i++)
            {
                float w = 17, h = 9 + 4 * rnd.Next(1, side < 0 ? 5 : 9), gap = 9 + 1.1f * p.R; var pos = c + f * (i * 19) + s * side * (gap + 8); y0 = main.World.Island.HeightAt(pos.X, pos.Z);
                var body = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(16, h, w) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = wall[(i + 2 + (side + 1)) % 4], Roughness = 0.85f }, Position = pos + Vector3.Up * (y0 + h / 2 - 0.3f), Rotation = new Vector3(0, yaw, 0) }; AddChild(body);
                var win = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(0.24f, 1.5f, 1.3f) } }; int fl = (int)(h / 4), per = 6; win.InstanceCount = fl * per; for (int a = 0; a < fl; a++) for (int b = 0; b < per; b++) win.SetInstanceTransform(a * per + b, new Transform3D(Basis.Identity, new Vector3(-side * 8, a * 4 + 2.2f - h / 2, (b - 2.5f) * 2.6f)));
                bool lit = rnd.Next(3) == 0; body.AddChild(new MultiMeshInstance3D { Multimesh = win, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.07f, 0.09f), Roughness = 0.08f, Metallic = 0.2f, EmissionEnabled = lit, Emission = new Color(1, 0.75f, 0.45f), EmissionEnergyMultiplier = 0.8f } });
            }
        var road = c + f * 60; AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(7, 0.12f, 190) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.07f, 0.07f, 0.075f), Roughness = Main.Arg("wet") != null ? 0.12f : 0.8f }, Position = road + Vector3.Up * (main.World.Island.HeightAt(road.X, road.Z) + 0.05f), Rotation = new Vector3(0, yaw, 0) });
    }
    public override void _Process(double delta)
    {
        if (Main.Arg("pic") is string pic && !Quality.It.Warming)
        {
            long w = Stopwatch.GetTimestamp(); if (++n > 6) sum += Stopwatch.GetElapsedTime(last, w).TotalMilliseconds; last = w; if (n == 1) Extras(); if (n < (int)Main.ArgF("frames", 30)) return;
            GetViewport().GetTexture().GetImage().SaveJpg(pic, 0.92f); GD.Print($"PIC {System.IO.Path.GetFileName(pic)} usual {sum / (n - 6):F0} ms"); QuitGuard.Now(GetTree()); SetProcess(false); return;
        }
        if (test == "live") { var q = Quality.It; if (++n % 8 == 0) GD.Print($"LIVE {Time.GetTicksMsec() / 1000.0:F0} s level {Quality.Now.Id} scale {q.Scale:F2} = {GetViewport().Scaling3DScale:F2} card {q.GpuMs:F0} ms processor {q.CpuMs:F0} ms picking {q.Picking} warming {q.Warming}"); if (!q.Picking && !q.Warming && Main.Arg("trial") != null && left++ == 6) { GD.Print("LIVE the player chooses medium"); Ui.UiSettings.Set("quality", () => Ui.UiSettings.Quality = "medium", GetWindow()); } if (n > 240 || left > 20) QuitGuard.Now(GetTree()); return; }
        if (test != "switch" || Quality.It.Warming) return; long now = Stopwatch.GetTimestamp(); double ms = last == 0 ? 0 : Stopwatch.GetElapsedTime(last, now).TotalMilliseconds; last = now; if (n > 0) { sum += ms; } worst = Math.Max(worst, ms); n++;
        if (--left > 0) return; if (at >= 0) GD.Print($"SWITCH {plan[at].name,-11} longest {worst,6:F0} ms  usual {sum / Math.Max(1, n - 1),6:F0} ms  programs built {Programs() - programs}"); else GD.Print($"SWITCH start, {Programs()} programs"); if (++at >= plan.Count) { QuitGuard.Now(GetTree()); return; }
        programs = Programs(); worst = sum = 0; n = 0; left = 7; plan[at].act();
    }
}
