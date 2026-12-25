using System;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Things from recipes side by side, three seeds of each.  SCENE=res://demo/make.tscn bash tools/port/shot.sh out.png [--only=bench,bin --from=0 --count=11 --seeds=3 --age=0.2 (else by seed) --level=0 --hit=0.9 --gap=2.2 --hour=15]</summary>
public partial class MakeDemo : Node3D
{
    int frames; Medley medley; Camera3D cam; readonly System.Collections.Generic.List<(Depot.Goods G, float[] A)> stand = new(); readonly float since = Main.ArgF("since", 9); double put;
    /// <summary>Through the depot (one program, few calls); --old: a mesh of its own for each, as in the streets of version 10.</summary>
    void Stand(Making.Thing t, Making.Packed p, float[] a, Vector3 at) { a[3] = at.X; a[7] = at.Y; a[11] = at.Z; stand.Add((Depot.Add(p, t.Name), a)); }
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        Making.Words.Fill(); if (Main.Arg("order") is string wish) { Room(Island.Plate); cam = new Camera3D(); AddChild(cam); cam.LookAtFromPosition(new(0, Island.Plate + 3, 6), new(0, Island.Plate, 0)); cam.MakeCurrent(); wishes = new(wish.Replace('_', ' ').Split(',')); medley = new Medley(this, "Things", new Aabb(new(-2000, -100, -2000), new(4000, 400, 4000)), 64); Medley.Warm(this); return; } if (Main.Arg("hall") != null) { Hall((int)Main.ArgF("hall", 300)); return; } var names = Main.Arg("only") is string o ? o.Split(',') : Making.Recipes.Names.Skip((int)Main.ArgF("from", 0)).Take((int)Main.ArgF("count", 99)).ToArray(); int seeds = (int)Main.ArgF("seeds", 3), level = (int)Main.ArgF("level", 0); float y0 = Island.Plate, x = 0, hit = Main.ArgF("hit", 0), tall = 0; var clock = new System.Diagnostics.Stopwatch();
        foreach (string n in names)
        {
            float wide = 0; for (int k = 0; k < seeds; k++)
            {
                float age = Main.ArgF("age", 0.1f + 0.35f * k); clock.Restart(); var t = Making.Recipes.Make(n, (uint)(k + 1 + Main.ArgF("seed", 0)), age, k * 0.5f); var raw = Shown.Work(t, age); double ms = clock.Elapsed.TotalMilliseconds; var m = Shown.Build(raw[level], Shown.Skin); wide = MathF.Max(wide, t.Size.X); tall = MathF.Max(tall, t.Size.Y);
                var buf = new float[16]; Surfaces.Put(buf, 0, Main.ArgF("turn", -0.45f), 1, 0, 0, 0); buf[12] = k * 0.31f + 0.1f; if (hit > 0) { buf[13] = 3; buf[14] = hit; buf[15] = 3; } var place = new Vector3(x + MathF.Max(0.6f, t.Size.X / 2), y0, -k * Main.ArgF("row", 2.6f)); if (Main.Arg("old") == null) { clock.Restart(); var pack = Making.Packed.Of(t, age, level, level); ms = clock.Elapsed.TotalMilliseconds; Stand(t, pack, buf, place); } else AddChild(new MultiMeshInstance3D { Multimesh = Surfaces.Many(m, 1, buf), Position = place, CustomAabb = new Aabb(new(-6, -2, -6), new(12, 12, 12)) }); if (k == 0) GD.Print($"READY {n}: {t.Parts.Count} parts, {t.Weight:F0} kg, {raw[level].Index.Length / 3} triangles, {ms:F1} ms");
            }
            x += MathF.Max(1.2f, wide) + Main.ArgF("gap", 0.6f);
        }
        Room(y0); cam = new Camera3D { Fov = Main.ArgF("fov", 30), Far = 4000 }; AddChild(cam); float far = Main.ArgF("far", MathF.Max(x * 1.08f, 4.5f)); cam.LookAtFromPosition(new(x / 2 + Main.ArgF("side", 0), y0 + 1.2f + far * Main.ArgF("up", 0.28f), far), new(x / 2 - 0.3f, y0 + Main.ArgF("high", 0.45f), -1.4f)); cam.MakeCurrent(); Shelf();
    }
    void Room(float y0)
    {
        AddChild(new Look(Main.ArgF("hour", 15), Main.Arg("weather", "clear"))); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.23f, 0.225f, 0.215f), Roughness = 0.95f } });
    }
    void Shelf() { if (stand.Count == 0) return; var c = System.Diagnostics.Stopwatch.StartNew(); Depot.Send(); medley = new Medley(this, "Things", new Aabb(new(-2000, -100, -2000), new(4000, 400, 4000)), stand.Count, 4096); GD.Print($"READY {stand.Count} things in the depot: {Depot.Used * 16 / 1024} KB, {Depot.Used * 16f / 1024 / stand.Count:F0} KB each, to the card in {c.Elapsed.TotalMilliseconds:F1} ms"); }
    /// <summary>--hall=300: so many different recipes in rows, each brought to about the same size, and what they cost.</summary>
    void Hall(int n)
    {
        float y0 = Island.Plate; var names = Main.Arg("words") is string say ? say.Replace('_', ' ').Split(',') : Main.Arg("only") is string o ? o.Replace('_', ' ').Split(',') : Making.Recipes.Names.Take(n).ToArray(); bool talk = Main.Arg("words") != null; bool old = Main.Arg("old") != null; float Age(int i) => Main.ArgF("age", i % 5 * 0.2f); var made = new (Making.Thing T, Making.Packed P)[names.Length]; var clock = System.Diagnostics.Stopwatch.StartNew(); double worst = 0, sum = 0; string who = ""; for (int i = 0; i < names.Length; i++) { clock.Restart(); float age = Age(i); var t = talk ? MakeWord.Thing(names[i], 3, out age) : Making.Recipes.Make(names[i], (uint)i + 3, age, i % 3 * 0.5f, new Making.Wish()); made[i] = (t, Making.Packed.Of(t, age)); double ms = clock.Elapsed.TotalMilliseconds; sum += ms; if (i > 20 && ms > worst) { worst = ms; who = names[i]; } }
        int wide = (int)Main.ArgF("wide", MathF.Ceiling(MathF.Sqrt(names.Length * 1.8f))); for (int i = 0; i < names.Length; i++) { var a = new float[16]; float size = 1.5f / MathF.Max(0.02f, made[i].P.Long); Surfaces.Put(a, 0, -0.5f + i % 7 * 0.2f, size, 0, 0, 0); a[12] = i * 0.618f % 1; var at = new Vector3((i % wide - (wide - 1) / 2f) * Main.ArgF("dx", 2), y0, -(i / wide) * Main.ArgF("dz", 2.4f)); if (!old) Stand(made[i].T, made[i].P, a, at); else { var l = Shown.Work(made[i].T, Age(i))[0]; AddChild(new MultiMeshInstance3D { Multimesh = Surfaces.Many(Shown.Build(l, Shown.Skin), 1, a), Position = at, CustomAabb = new Aabb(new(-9, -9, -9), new(18, 18, 18)) }); } }
        Room(y0); cam = new Camera3D { Fov = 40, Far = 4000 }; AddChild(cam); float far = Main.ArgF("far", wide * 1.5f); cam.LookAtFromPosition(new(0, y0 + far * Main.ArgF("up", 0.45f), far * 0.75f), new(0, y0, -names.Length / (float)wide * 0.8f)); cam.MakeCurrent(); Shelf(); GD.Print($"READY hall: {names.Length} different things, recipe and packing {sum / names.Length:F2} ms on average, at most {worst:F1} ({who})");
    }
    System.Collections.Generic.Queue<string> wishes; Order order; string asked; double clock_, worst; int pictures, since0;
    /// <summary>--order=chair,castle,horse: one word after the other, asked for in the middle of the running picture: when it stands there coarse, when complete, and the longest picture meanwhile.</summary>
    void Orders(double delta)
    {
        clock_ += delta; pictures++; if (pictures < 20) return; if (order == null) { if (!wishes.TryDequeue(out asked)) { if (pictures > 30) QuitGuard.Now(GetTree()); return; } string w = asked; order = new Order(() => Making.Recipes.Make(w, 7, 0.2f, 0.5f, new Making.Wish()), 0.2f); worst = 0; since0 = pictures; coarseAt = 0; return; }
        worst = Math.Max(worst, delta * 1000); bool there = order.Poll(clock_); if (there && coarseAt == 0) coarseAt = pictures; medley.Begin(cam, 1, 100); if (there) { var a = new float[16]; Surfaces.Put(a, 0, 0.4f, 1, 0, Island.Plate, 0); medley.Put(0, order.Goods, a, 1, true, order.Since(clock_)); } medley.End();
        if (order.Full && order.Since(clock_) > 1.2f) { GD.Print($"SHOT order {asked}: coarse after {order.Coarse:F0} ms ({coarseAt - since0} pictures), complete after {order.Complete:F0} ms, longest picture {worst:F0} ms"); order.Drop(); order = null; }
    }
    int coarseAt;
    public override void _Process(double delta) { if (wishes != null) { Orders(delta); return; } if (medley != null) { var c = System.Diagnostics.Stopwatch.StartNew(); if (stand.Count > 0) medley.Begin(cam, 1, 150); for (int i = 0; i < stand.Count; i++) medley.Put(i, stand[i].G, stand[i].A, new Vector3(stand[i].A[0], stand[i].A[4], stand[i].A[8]).Length(), frames < 2, since); if (stand.Count > 0) medley.End(); put = c.Elapsed.TotalMilliseconds; } if (++frames == 8 && Main.Arg("shot") is string f) Shoot(f); }
    async void Shoot(string file) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); if (medley != null) { double Now(RenderingServer.RenderingInfo q) => RenderingServer.GetRenderingInfo(q); double c0 = Now(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), t0 = Now(RenderingServer.RenderingInfo.TotalPrimitivesInFrame); foreach (var n in GetChildren()) if (n is MultiMeshInstance3D m) m.Visible = false; stand.Clear(); for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GD.Print($"SHOT {medley}; {c0 - Now(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls, {t0 - Now(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles with shadows and empty ends, our own work {put:F2} ms"); } GD.Print($"SHOT {file}"); QuitGuard.Now(GetTree()); }
}
