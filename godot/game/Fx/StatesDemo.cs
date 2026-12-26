using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Deepmaw.Core;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>A chair, a car, a piano, a tree and a monster in every state, one picture for each.  SCENE=res://demo/states.tscn bash tools/port/shot.sh out.png [--only=burning,frozen,... --times=2,6 --hour=15 --far=1 --one=2 (only that thing)]
/// The recipes here are for this picture alone; those of the game are core/Make's.</summary>
public partial class StatesDemo : Node3D
{
    Fx fx; Camera3D eye; readonly List<(Node3D Node, Making.Thing T, Func<int, Vector3> Live)> things = new(); KaijuView hero; string shot; string[] list; float[] times; int now, taken, frames; float t; bool busy, begun; const float Dt = 1 / 60f;
    static void Recipe()
    {
        static V P(float x, float y, float z) => new(x, y, z);
        Recipes.Add("demo chair", b => { uint w = 0x7a5230; var seat = b.Box("seat", "wood", P(0.44f, 0.03f, 0.42f), P(0, 0.45f, 0), 0.008f, w); foreach (int x in new[] { -1, 1 }) { b.Bar("front leg", "wood", P(x * 0.19f, 0.44f, 0.18f), P(x * 0.2f, 0, 0.2f), 0.02f, w); b.Bar("post", "wood", P(x * 0.19f, 0, -0.21f), P(x * 0.19f, 0.95f, -0.26f), 0.02f, w); b.Bar("rung", "wood", P(x * 0.195f, 0.2f, 0.19f), P(x * 0.19f, 0.2f, -0.22f), 0.012f, w); } for (int i = 0; i < 3; i++) b.Box("slat", "wood", P(0.38f, 0.07f, 0.016f), P(0, 0.6f + 0.13f * i, -0.225f - 0.012f * i), 0.005f, w); b.Box("cushion", "cloth", P(0.4f, 0.05f, 0.38f), P(0, 0.49f, 0.005f), 0.02f, 0x8c2f27); });
        Recipes.Add("demo car", b =>
        {
            uint c = 0x2f5f8a; var floor = b.Box("body", "paint", P(1.72f, 0.52f, 4.1f), P(0, 0.58f, 0), 0.12f, c); b.Box("cabin", "glass", P(1.5f, 0.5f, 2.0f), P(0, 1.08f, -0.25f), 0.1f, taper: 0.16f, wall: 0.005f); b.Box("roof", "paint", P(1.3f, 0.06f, 1.55f), P(0, 1.35f, -0.25f), 0.03f, c); foreach (int x in new[] { -1, 1 }) { foreach (float z in new[] { 1.28f, -1.28f }) b.Wheel("wheel", P(x * 0.8f, 0.32f, z), 0.32f, 0.2f); b.Box("lamp", "light", P(0.34f, 0.12f, 0.05f), P(x * 0.62f, 0.68f, 2.04f), 0.02f); b.Bar("pillar", "paint", P(x * 0.72f, 0.84f, 0.72f), P(x * 0.62f, 1.34f, 0.42f), 0.03f, c); b.Bar("pillar", "paint", P(x * 0.72f, 0.84f, -1.22f), P(x * 0.62f, 1.34f, -0.95f), 0.03f, c); }
            b.Box("bumper", "plastic", P(1.7f, 0.16f, 0.12f), P(0, 0.38f, 2.08f), 0.04f, 0x202224); b.Box("bumper", "plastic", P(1.7f, 0.16f, 0.12f), P(0, 0.38f, -2.08f), 0.04f, 0x202224); foreach (int x in new[] { -1, 1 }) b.Box("seat", "cloth", P(0.5f, 0.6f, 0.5f), P(x * 0.35f, 1.0f, -0.3f), 0.08f, 0x3a3836);
        });
        /* --set=stuff: one thing for each way of giving in */ Recipes.Add("demo pane", b => { b.Box("sill", "wood", P(1.0f, 0.08f, 0.14f), P(0, 0.04f, 0), 0.01f, 0x7a5230); b.Box("pane", "glass", P(0.92f, 1.3f, 0.012f), P(0, 0.73f, 0), 0); foreach (int x in new[] { -1, 1 }) b.Box("post", "wood", P(0.06f, 1.36f, 0.08f), P(x * 0.49f, 0.76f, 0), 0.008f, 0x7a5230); });
        Recipes.Add("demo crate", b => { var core = b.Box("floor", "wood", P(0.8f, 0.03f, 0.8f), P(0, 0.03f, 0), 0.004f); for (int i = 0; i < 5; i++) foreach (int x in new[] { -1, 1 }) { float y = 0.12f + 0.16f * i; b.Box("board", "wood", P(0.84f, 0.14f, 0.025f), P(0, y, x * 0.41f), 0.004f); b.Box("board", "wood", P(0.025f, 0.14f, 0.8f), P(x * 0.41f, y, 0), 0.004f); } foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box("post", "wood", P(0.06f, 0.84f, 0.06f), P(x * 0.37f, 0.43f, z * 0.37f), 0.004f, 0x6a4426); });
        Recipes.Add("demo safe", b => { b.Box("body", "paint", P(0.8f, 1.0f, 0.7f), P(0, 0.5f, 0), 0.03f, 0x3d6b4a); });
        Recipes.Add("demo column", b => { b.Box("foot", "stone", P(0.66f, 0.16f, 0.66f), P(0, 0.08f, 0), 0.02f); b.Bar("shaft", "stone", P(0, 0.16f, 0), P(0, 1.2f, 0), 0.22f); b.Box("head", "stone", P(0.6f, 0.14f, 0.6f), P(0, 1.27f, 0), 0.02f); });
        Recipes.Add("demo cheese", b => { b.Bar("cheese", "cheese", P(0, 0, 0), P(0, 0.62f, 0), 0.42f, 0xf0bc3c); });
        Recipes.Add("demo piano", b => { uint k = 0x1a1410; var box = b.Box("case", "plank", P(1.5f, 0.95f, 0.42f), P(0, 0.62f, -0.12f), 0.02f, k); b.Box("lid", "plank", P(1.54f, 0.03f, 0.46f), P(0, 1.11f, -0.12f), 0.01f, k); b.Box("key bed", "plank", P(1.5f, 0.09f, 0.34f), P(0, 0.62f, 0.24f), 0.015f, k); b.Box("keys", "plastic", P(1.3f, 0.025f, 0.15f), P(0, 0.678f, 0.3f), 0.004f, 0xf0ece0); for (int i = 0; i < 18; i++) if (i % 7 is not (2 or 6)) b.Box("black key", "plank", P(0.03f, 0.02f, 0.09f), P(-0.6f + 0.07f * i, 0.698f, 0.27f), 0.003f, 0x0c0c0c); foreach (int x in new[] { -1, 1 }) { b.Box("leg", "plank", P(0.07f, 0.58f, 0.07f), P(x * 0.68f, 0.29f, 0.36f), 0.01f, k); b.Bar("pedal", "steel", P(x * 0.08f, 0.09f, 0.05f), P(x * 0.08f, 0.06f, 0.24f), 0.014f, 0xb08a3a); } b.Box("plinth", "plank", P(1.46f, 0.15f, 0.4f), P(0, 0.075f, -0.12f), 0.01f, k); b.Box("harp", "iron", P(1.3f, 0.02f, 0.3f), P(0, 1.13f, -0.12f), 0.004f, 0x8a6a2a); b.Box("sheet", "paper", P(0.3f, 0.24f, 0.004f), P(0, 0.83f, 0.12f), 0, 0xf4f0e6, tip: -0.2f); });
        Recipes.Add("demo tree", b => { uint k = 0x5a4632; var stem = b.Put("stem", "wood", new Making.Pipe(new[] { P(0, 0, 0), P(0.05f, 1.2f, 0), P(-0.03f, 2.3f, 0.04f) }, 0.16f, 12, end: 0.09f), Pose.Origin, k); for (int i = 0; i < 7; i++) { float a = i * 2.4f, h = 1.7f + 0.13f * i; V from = P(0, h, 0), to = P(1.0f * MathF.Cos(a), h + 0.75f, 1.0f * MathF.Sin(a)); b.On(stem); var limb = b.Bar("limb", "wood", from, to, 0.045f, k); b.On(limb); b.Green("leaves", to + P(0, 0.12f, 0), P(0.62f, 0.45f, 0.62f), 110, 0.17f, 0x4a7a2c); } b.On(stem); b.Green("crown", P(0, 3.0f, 0), P(0.8f, 0.6f, 0.8f), 150, 0.17f, 0x55852f); });
    }
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        shot = Main.Arg("shot"); list = Main.Arg("only", "none,burning,frozen,wet,charged,hot,smoking,ground,breaking").Split(','); times = Main.Arg("times", "5").Split(',').Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray(); Recipe(); float y0 = Island.Plate, x = 0; int one = (int)Main.ArgF("one", -1); bool stuffs = Main.Arg("set") == "stuff"; var names = stuffs ? new[] { "demo pane", "demo crate", "demo safe", "demo column", "demo cheese" } : new[] { "demo chair", "demo car", "demo piano", "demo tree" }; var turn = stuffs ? new[] { 0.3f, 0.5f, 0.4f, 0.3f, 0 } : new[] { 0.5f, 0.75f, 0.35f, 0 };
        for (int i = 0; i < names.Length; i++) { if (one >= 0 && one != i) continue; var t = Recipes.Make(names[i], 3, 0.1f); float w = i == 1 && !stuffs ? 3.9f : MathF.Max(t.Size.X, t.Size.Z); var n = new MeshInstance3D { Mesh = Shown.Build(Shown.Work(t, 0.1f)[0], Shown.Skin), Position = new(x + w / 2, y0, 0), Rotation = new(0, turn[i], 0) }; AddChild(n); things.Add((n, t, null)); x += w + 0.6f; }
        if (one is < 0 or 4 && !stuffs) { var m = new Monster(Species.Deepmaw, x + 1.2f, 0, 1, 0.35f); AddChild(hero = new KaijuView(m)); m.Y = m.PrevY = y0; hero.Draw(1, 0); Fx.Body(hero); things.Add((hero, null, Skin(hero))); x += 2.6f; }
        for (int i = 0; i < (int)Main.ArgF("many", 0); i++) { var t = Recipes.Make(names[i % names.Length], (uint)i, 0.1f); var n = new MeshInstance3D { Mesh = Shown.Build(Shown.Work(t, 0.1f)[1], Shown.Skin), Position = new(0.6f + i % 8 * 2.1f, y0, -5 - i / 8 * 5), Rotation = new(0, i, 0) }; AddChild(n); things.Add((n, t, null)); }
        AddChild(new Look(Main.ArgF("hour", 15), Main.Arg("weather", "clear"))); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.23f, 0.225f, 0.215f), Roughness = 0.95f } }); AddChild(fx = new Fx { Ground = (_, _) => y0, Night = Main.ArgF("hour", 15) is < 6 or > 20 ? 1 : 0 });
        AddChild(eye = new Camera3D { Fov = 26, Far = 4000 }); float wide = MathF.Max(2.2f, x) * Main.ArgF("far", 1), far = wide / (2 * MathF.Tan(0.227f) * Main.ArgF("ratio", 2.6f)); eye.LookAtFromPosition(new(x / 2 - 0.3f, y0 + 1.1f + 0.16f * far, far), new(x / 2 - 0.3f, y0 + (one is 0 or 2 ? 0.6f : 1.15f), 0)); eye.MakeCurrent(); GD.Print($"READY {things.Count} things"); if (hero != null) hero.Draw(1, 0);
    }
    /// <summary>Places on a monster: its bones, moved with it.</summary>
    static Func<int, Vector3> Skin(Node3D v) { Skeleton3D Find(Node n) { if (n is Skeleton3D k && k.IsVisibleInTree()) return k; foreach (var c in n.GetChildren()) if (Find(c) is { } q) return q; return null; } var bones = Find(v); return bones == null ? null : i => { int n = bones.GetBoneCount(); return bones.GlobalTransform * bones.GetBoneGlobalPose(i * 7 % n).Origin; }; }
    static ulong Made() { ulong n = 0; foreach (var k in new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }) n += RenderingServer.GetRenderingInfo(k); return n; }
    ulong made;
    /// <summary>--only=deeds1,deeds2,... : five things in a row, each does one thing it was told to.</summary>
    sealed class Flat : IGround { public float Floor(float x, float y, float z) => Core.Island.Plate; public void Walls(ref float x, ref float z, float radius, float low, float high) { } }
    static readonly (Verb Verb, string Of)[][] Pages = { new[] { (Verb.Blow, "fire"), (Verb.Blow, "ice"), (Verb.Blow, ""), (Verb.Blow, "battery"), (Verb.Blow, "water") }, new[] { (Verb.Pour, "water"), (Verb.Drop, "egg"), (Verb.Shine, ""), (Verb.Sound, ""), (Verb.Heal, "") }, new[] { (Verb.Vanish, ""), (Verb.Burst, "fire"), (Verb.Scare, ""), (Verb.Lure, ""), (Verb.Push, "") } };
    readonly List<(Making.Body Body, Verb Verb, string Of, Making.Thing What)> doers = new(); float deedAt; readonly List<Node3D> stands = new();
    void Deeds(float dt)
    {
        if (doers.Count == 0 || (deedAt -= dt) > 0) return; bool stream = doers[0].Verb == Verb.Blow; deedAt = stream ? 0.25f : 1.2f; foreach (var (b, v, of, t) in doers) fx.Deed(new Done(new Making.Deed(v, About.Foe, of), b, v is Verb.Blow ? b.Centre : b.Centre + new V(0, 0, 0.6f), new V(1, 0.05f, 0.35f).Unit, null), t, of == "fire", of == "battery", 0.9f);
    }
    void Begin(string what)
    {
        doers.Clear(); foreach (var q in stands) q.QueueFree(); stands.Clear(); if (what.StartsWith("deeds")) { deedAt = 0; Words.Fill(); var all = new Bodies(new Flat()); int page = what[^1] - '1'; for (int i = 0; i < 5; i++) { var (v, of) = Pages[page][i]; var t = Words.Understand(new[] { "frog", "duck", "chair", "robot", "cat" }[i]).Make(1); var b = all.Put(t, new V(1 + 2.6f * i, Island.Plate, 0), 1.2f); doers.Add((b, v, of, of == "" ? null : Words.Understand(of == "fire" ? "camp fire" : of == "ice" ? "block of ice" : of).Make(1))); var n = new MeshInstance3D { Mesh = MakeView.Of(t, 0), Position = new(1 + 2.6f * i, Island.Plate, 0), Rotation = new(0, 1.2f, 0) }; AddChild(n); stands.Add(n); } }
        fx.Dry(); fx.Sweep(); made = Made();
        foreach (var (n, t, live) in things)
        {
            if (what.StartsWith("deeds")) { fx.Clear(n); n.Visible = false; continue; }
            fx.Clear(n); n.Visible = true; var foot = n.GlobalPosition; if (what == "ground") { fx.Patch(foot, t == null ? 1.1f : 0.6f * MathF.Max(t.Size.X, t.Size.Z), things.IndexOf((n, t, live)) % 2 == 0); continue; }
            if (what == "breaking") { if (t == null) continue; fx.Break(n, t, n.GlobalTransform * new Vector3(0.3f * t.High.X, t.Low.Y + 0.6f * t.Size.Y, 0.8f * t.High.Z), 1); continue; } if (what == "making") { if (t != null) fx.Build((MeshInstance3D)n, t); continue; } if (!Enum.TryParse<State>(what == "burnbreak" ? "burning" : what, true, out var st)) continue;
            Vector3? at = t == null ? foot + new Vector3(0.3f, 0.6f, 0.4f) : n.GlobalTransform * new Vector3(t.High.X, st is State.Burning or State.Hot ? 0.35f * t.High.Y : 0.5f * t.High.Y, t.High.Z); if (st is State.Frozen or State.Charged) at = null; fx.Set(n, st, 1, at, t, null, live);
        }
    }
    public override void _Process(double delta)
    {
        if (busy) return; if (frames++ < 16) { fx.Draw(eye, frames < 8 ? 0.001f : 0.5f); return; } if (now >= list.Length) return; if (!begun) { begun = true; t = 0; Begin(list[now]); fx.Watch(); }
        if (shot == null) { hero?.Draw(1, (float)delta); fx.Draw(eye, (float)delta); if ((t += (float)delta) > 12) { begun = false; now = (now + 1) % list.Length; } return; }
        if (Main.Arg("live") != null && t < times[taken]) { hero?.Draw(1, Dt); fx.Draw(eye, Dt); t += Dt; return; } while (t < times[taken]) { if (list[now] == "burnbreak" && t < 5 && t + Dt >= 5) foreach (var (n, q, _) in things) if (q != null) fx.Break(n, q, n.GlobalTransform * new Vector3(0.3f * q.High.X, q.Low.Y + 0.6f * q.Size.Y, 0.8f * q.High.Z), 0.8f); if (t is > 5 and < 5.2f) System.Threading.Thread.Sleep(15); System.Threading.Thread.Sleep(t < 0.1f ? 20 : 0); hero?.Draw(1, Dt); Deeds(Dt); fx.Draw(eye, Dt); t += Dt; } busy = true; Take();
    }
    async void Take()
    {
        for (int i = 0; i < 2; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); string f = shot.Replace(".png", times.Length > 1 ? $"_{list[now]}_{taken}.png" : $"_{list[now]}.png"); GetViewport().GetTexture().GetImage().SavePng(f); GD.Print($"SHOT {f} at {t:F1} s: {fx.StatesNow} in a state, puffs {fx.Puffs.Count} in {fx.Puffs.Layers:F2} layers, sparks {fx.Sparks.Count}, pieces {fx.Chunks.Count}, effects {fx.Average:F2} ms on average, {fx.Longest:F2} at most, programs built in this state {Made() - made}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
        if (++taken >= times.Length) { taken = 0; begun = false; if (++now >= list.Length) QuitGuard.Now(GetTree()); } busy = false;
    }
}
