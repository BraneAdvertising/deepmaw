using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The effects alone, from the player's camera: demo/fx.tscn.
/// -- --show=ray|boom|fire|curtain|dust|guns|battle --level=3 --r=8 --hour=16 --times=0.2,0.6,1.5 --shot=file.png (writes file_0.png, file_1.png ...). Without --shot it runs live and repeats every eight seconds.</summary>
public partial class FxDemo : Node3D
{
    Fx fx; Camera3D eye; KaijuView hero; Monster m; Label text; readonly List<(Vector3 at, Vector3 half)> houses = new(); string show, shot; int level; float r, t, sweep; float[] times; int taken; bool busy; double worst;
    const float Dt = 1 / 30f; Vector3 front;

    public override void _Ready()
    {
        show = Main.Arg("show", "battle"); shot = Main.Arg("shot"); level = (int)Main.ArgF("level", 3); r = Main.ArgF("r", 8); sweep = Main.ArgF("sweep", 0.25f); times = Main.Arg("times", "0.8").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        if (Main.Arg("size") is string z && z.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        var look = new LookStandIn(Main.ArgF("hour", 16)); AddChild(look); foreach (var k in look.GetChildren()) if (k is DirectionalLight3D sun) { float y = Main.ArgF("hour", 16) is var hr && hr > 5 && hr < 19 ? MathF.Max(0.08f, MathF.Sin((hr - 6) / 12 * MathF.PI)) : 0.5f; sun.LookAtFromPosition(Vector3.Zero, new Vector3(-0.55f, -y, 0.75f)); if (hr is < 5 or > 19) { sun.LightEnergy = 0.05f; sun.LightColor = new Color(0.6f, 0.75f, 1); } }   // the light from behind the player
        var street = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.2f, 0.21f), Roughness = 0.95f }; AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(3000, 3000), Material = street } });
        float D = 5 * r + 9; front = new Vector3(0, 0, D); var rng = new Rng(4); House(new Vector3(0, 0, D + 9), new Vector3(9, MathF.Max(14, 2.6f * r), 9), rng); for (int i = 0; i < 40; i++) { float a = rng.Range(-1.35f, 1.35f), q = rng.Range(D + 34, D + 220); House(new Vector3(MathF.Sin(a) * q, 0, MathF.Cos(a) * q), new Vector3(rng.Range(7, 13), rng.Range(5, 34), rng.Range(7, 13)), rng); }
        m = new Monster(Species.Deepmaw, 0, 0, r) { IsPlayer = true }; AddChild(hero = new KaijuView(m)); hero.Draw(1, 0); Fx.Body(hero);
        AddChild(fx = new Fx()); AddChild(eye = new Camera3D { Fov = 55, Far = 6000, Near = 0.05f }); float arm = 4.8f * r + 5.5f * Growth.Small(r), yaw = Main.ArgF("yaw", 0.3f), p = 0.2f; var target = new Vector3(0, 1.35f * r, 0);
        eye.LookAtFromPosition(target + new Vector3(-MathF.Sin(yaw) * MathF.Cos(p), MathF.Sin(p), -MathF.Cos(yaw) * MathF.Cos(p)) * arm, target + new Vector3(0, 0.1f * arm, 0)); eye.MakeCurrent();
        var c = new CanvasLayer(); AddChild(c); c.AddChild(text = new Label { Position = new Vector2(14, 10) }); GD.Print($"READY {RenderingServer.GetVideoAdapterName()}");
    }
    void House(Vector3 at, Vector3 half, Rng g)
    {
        float v = g.Range(0.3f, 0.6f); var mat = new StandardMaterial3D { AlbedoColor = new Color(v, v * 0.95f, v * 0.88f), Roughness = 0.9f }; AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = 2 * half, Material = mat }, Position = at + new Vector3(0, half.Y, 0) }); houses.Add((at, half));
        var glass = new StandardMaterial3D { AlbedoColor = new Color(0.07f, 0.09f, 0.11f), Roughness = 0.2f }; for (float y = 2.2f; y < 2 * half.Y - 1; y += 3.2f) AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2 * half.X + 0.12f, 1.5f, 2 * half.Z + 0.12f), Material = glass }, Position = at + new Vector3(0, y, 0) });
    }
    /// <summary>First wall or the street along a ray.</summary>
    (float, Vector3, RayHit) Cast(Vector3 o, Vector3 d)
    {
        float best = 6 * 60; var n = Vector3.Up; var hit = RayHit.None; if (d.Y < -1e-4f && -o.Y / d.Y < best) { best = -o.Y / d.Y; hit = RayHit.Ground; }
        foreach (var (at, h) in houses) { var box = new Aabb(at - new Vector3(h.X, 0, h.Z), new Vector3(2 * h.X, 2 * h.Y, 2 * h.Z)); float l = 0, z = 1e9f; for (int i = 0; i < 3; i++) { float u = (box.Position[i] - o[i]) / d[i], v = (box.End[i] - o[i]) / d[i]; l = MathF.Max(l, MathF.Min(u, v)); z = MathF.Min(z, MathF.Max(u, v)); } if (l > z || l <= 0 || l >= best) continue; var q = o + d * l; best = l; hit = RayHit.Wall; var c = (q - box.GetCenter()) / (0.5f * box.Size); n = MathF.Abs(c.X) > MathF.Abs(c.Z) && MathF.Abs(c.X) > MathF.Abs(c.Y) ? new Vector3(MathF.Sign(c.X), 0, 0) : MathF.Abs(c.Y) > MathF.Abs(c.Z) ? Vector3.Up : new Vector3(0, 0, MathF.Sign(c.Z)); }
        return (best, n, hit);
    }
    bool Once(float at) => t >= at && t - Dt < at;
    void Script()
    {
        if (show is "ray" or "battle") { var o = new Vector3(0, 1.32f * r, 0.95f * r); float a = sweep * MathF.Sin(t * 1.3f); var d = new Vector3(MathF.Sin(a), -0.02f + 0.05f * MathF.Sin(t * 0.7f), MathF.Cos(a)).Normalized(); var (l, n, h) = Cast(o, d); fx.RayAt(0, o, d, l, r, level, new Color(0.35f, 0.92f, 1), h, n, Dt); }
        if (show == "boom") { if (Once(0)) fx.Boom(new Vector3(-0.7f * r - 4, 1, front.Z * 0.8f), 0.35f * r + 1.2f); if (Once(0.25f)) fx.Boom(new Vector3(0.5f * r + 4, 0.5f, front.Z * 0.6f), 1.6f); }
        if (show is "fire" && Once(0)) { fx.Fire(new Vector3(-6, 0, front.Z * 0.7f), 1.2f, 99); fx.Fire(new Vector3(5, 0, front.Z * 0.8f), 2.6f, 99); fx.Fire(new Vector3(-3, 7, front.Z - 0.2f), 1.8f, 99); }
        if (show is "curtain" && Once(0)) fx.Curtain(front + new Vector3(0, 0, -4), 12, 30, new Vector3(0, 0, -0.6f));
        if (show is "dust") { if (Once(0)) fx.Dust(new Vector3(0, 0.8f * r + 3, front.Z), 0.3f * r + 1, new Vector3(0, 0, -3)); if (Once(0.3f)) fx.Foot(new Vector3(0.6f * r, 0, 0.8f * r), r); }
        if (show is "guns" or "battle") for (int i = 0; i < 7; i++) { var at = new Vector3((i - 3) * 9 + (i > 2 ? 12 : -12), 2, front.Z * 0.85f + 6 * (i & 1)); var d = (new Vector3(0, r, 0) - at).Normalized(); if (Once(0.3f + 0.31f * i) || Once(2.6f + 0.27f * i)) { fx.Muzzle(at, d, 2.6f); fx.Shot(at, d * 160, at.Length() / 160, 0.12f); } if (Once(0.3f + 0.31f * i + at.Length() / 160)) fx.Boom(d * -1.05f * r + new Vector3(0, 1.1f * r, 0), 1.4f); }
        if (show == "battle") { if (Once(0.6f)) fx.Boom(new Vector3(-22, 1, front.Z * 0.9f), 4); if (Once(1)) fx.Fire(new Vector3(-22, 0, front.Z * 0.9f), 2.4f, 99); if (Once(1.2f)) fx.Curtain(new Vector3(34, 0, front.Z + 22), 13, 28, Vector3.Zero); if (Once(2)) fx.Boom(new Vector3(16, 1, front.Z * 0.7f), 2.8f); if (Once(2.2f)) fx.Fire(new Vector3(16, 0, front.Z * 0.7f), 1.6f, 99); }
    }
    void Tick() { Script(); fx.Draw(eye, Dt); worst = Math.Max(worst, fx.CpuMs); t += Dt; }
    public override void _Process(double delta)
    {
        if (busy) return; if (shot == null) { Tick(); if (t > 8) t = 0; text.Text = $"{Engine.GetFramesPerSecond()} pictures a second, effects {fx.CpuMs:F2} ms, {fx.Puffs.Count} puffs"; return; }
        if (Engine.GetProcessFrames() < 4) { fx.Draw(eye, 0.0001f); return; } if (taken >= times.Length) return; while (t < times[taken]) Tick(); busy = true; Take();
    }
    async void Take()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); string f = times.Length == 1 ? shot : shot.Replace(".png", $"_{taken}.png"); GetViewport().GetTexture().GetImage().SavePng(f);
        GD.Print($"SHOT {f} t {t:F2} puffs {fx.Puffs.Count} dropped {fx.Puffs.Dropped} sparks {fx.Sparks.Count} chunks {fx.Chunks.Count} effects {fx.CpuMs:F3} ms on one core, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB");
        busy = false; if (++taken >= times.Length) GetTree().Quit();
    }
}
