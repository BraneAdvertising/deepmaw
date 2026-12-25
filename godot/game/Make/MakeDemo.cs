using System;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Things from recipes side by side, three seeds of each.  SCENE=res://demo/make.tscn bash tools/port/shot.sh out.png [--only=bench,bin --from=0 --count=11 --seeds=3 --age=0.2 (else by seed) --level=0 --hit=0.9 --gap=2.2 --hour=15]</summary>
public partial class MakeDemo : Node3D
{
    int frames;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        Making.Street.Fill(); var names = Main.Arg("only") is string o ? o.Split(',') : Making.Recipes.Names.Skip((int)Main.ArgF("from", 0)).Take((int)Main.ArgF("count", 99)).ToArray(); int seeds = (int)Main.ArgF("seeds", 3), level = (int)Main.ArgF("level", 0); float y0 = Island.Plate, x = 0, hit = Main.ArgF("hit", 0), tall = 0; var clock = new System.Diagnostics.Stopwatch();
        foreach (string n in names)
        {
            float wide = 0; for (int k = 0; k < seeds; k++)
            {
                float age = Main.ArgF("age", 0.1f + 0.35f * k); clock.Restart(); var t = Making.Recipes.Make(n, (uint)(k + 1 + Main.ArgF("seed", 0)), age, k * 0.5f); var raw = Shown.Work(t, age); double ms = clock.Elapsed.TotalMilliseconds; var m = Shown.Build(raw[level], Shown.Skin); wide = MathF.Max(wide, t.Size.X); tall = MathF.Max(tall, t.Size.Y);
                var buf = new float[16]; Surfaces.Put(buf, 0, Main.ArgF("turn", -0.45f), 1, 0, 0, 0); buf[12] = k * 0.31f + 0.1f; if (hit > 0) { buf[13] = 3; buf[14] = hit; buf[15] = 3; } AddChild(new MultiMeshInstance3D { Multimesh = Surfaces.Many(m, 1, buf), Position = new(x + MathF.Max(0.6f, t.Size.X / 2), y0, -k * Main.ArgF("row", 2.6f)), CustomAabb = new Aabb(new(-6, -2, -6), new(12, 12, 12)) }); if (k == 0) GD.Print($"READY {n}: {t.Parts.Count} parts, {t.Weight:F0} kg, {raw[level].Index.Length / 3} triangles, {ms:F1} ms");
            }
            x += MathF.Max(1.2f, wide) + Main.ArgF("gap", 0.6f);
        }
        AddChild(new Look(Main.ArgF("hour", 15), Main.Arg("weather", "clear"))); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.23f, 0.225f, 0.215f), Roughness = 0.95f } });
        var cam = new Camera3D { Fov = 30, Far = 4000 }; AddChild(cam); float far = Main.ArgF("far", MathF.Max(x * 1.08f, 4.5f)); cam.LookAtFromPosition(new(x / 2, y0 + 1.2f + far * Main.ArgF("up", 0.28f), far), new(x / 2 - 0.3f, y0 + Main.ArgF("high", 0.45f), -1.4f)); cam.MakeCurrent();
    }
    public override void _Process(double delta) { if (++frames == 8 && Main.Arg("shot") is string f) Shoot(f); }
    async void Shoot(string file) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file}"); QuitGuard.Now(GetTree()); }
}
