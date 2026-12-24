// What a picture costs, place by place: bash tools/port/budget.sh (godot/demo/budget.tscn). The running game at a fixed place; numbers that do not depend on the card: triangles, draw calls, shadows, memory, work of the processor.
//   --spot=beach|walk|street|houses|town|isles|under|fight|rain   --pic=f.png   --quality=high   --size=1920x1080   --play=20 (seconds played for the times)
// Counts are taken from a picture that stands still, each view's share by hiding it. The times are taken with drawing switched off, so that a software renderer does not disturb them.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

public partial class BudgetDemo : Node3D
{
    /// <summary>One fixed place. X, Z NaN: where the match starts. The speed test for the owner uses the same list.</summary>
    public sealed record Spot(string Id, string Text, float R, float X, float Z, float Yaw, float Pitch, bool Fight = false, float Hour = 16, string Weather = "clear");
    public static readonly Spot[] Spots =
    {
        new("beach",  "beach, R 0.4",          0.4f, float.NaN, float.NaN, float.NaN, 0.2f), new("walk",   "street, R 0.8", 0.8f, 6, 60, MathF.PI, 0.2f), new("street", "street, R 3", 3, 60, 72, -MathF.PI / 2, 0.22f), new("houses", "street, R 8", 8, 0, 100, MathF.PI, 0.24f),
        new("town",   "over the town, R 20",   20, 0, 260, MathF.PI, 0.45f), new("isles",  "isles, R 100", 100, 0, 700, MathF.PI, 0.3f), new("under",  "under water, R 3", 3, float.NaN, float.NaN, float.NaN, -0.25f), new("fight",  "fight with ray, R 8", 8, 0, 100, MathF.PI, 0.24f, true),
        new("giant",  "over the isles, R 600", 600, 0, 900, MathF.PI, 0.24f),
        new("rain",   "street, night, rain", 3, 6, 60, MathF.PI, 0.2f, false, 22, "rain"),
        new("clouds", "above the clouds, R 1200", 1200, 0, 9000, MathF.PI, 0.3f, false, 14), new("battle", "battle, everything, R 14", 14, 0, -60, 0.2f, 0.24f, false, 17.6f),
    };
    /// <summary>Views from high up, for budget.sh alone: over the town, and from the town across the sea.</summary>
    public static readonly Spot[] High =
    {
        new("over30", "over the town, R 30", 30, 0, 330, MathF.PI, 0.42f), new("over60", "over the town, R 60", 60, 0, 480, MathF.PI, 0.4f), new("sea60", "across the sea, R 60", 60, 0, 0, 0.3f, 0.28f), new("sea100", "across the sea, R 100", 100, 0, 0, 0.3f, 0.28f), new("sea150", "across the sea, R 150", 150, 0, 0, 0.3f, 0.28f),
    };
    readonly string asked = Main.Arg("quality", "high"); Main main; Spot spot; int frame; bool still; Vector2I full; Rid vp; readonly List<(string name, Node3D node)> views = new(); readonly List<(string name, Count c)> shares = new(); Count all, noShadow; DirectionalLight3D sun; int turn = -1;
    readonly record struct Count(long Tris, long Calls, long ShadowTris, long ShadowCalls) { public static Count operator -(Count a, Count b) => new(a.Tris - b.Tris, a.Calls - b.Calls, a.ShadowTris - b.ShadowTris, a.ShadowCalls - b.ShadowCalls); public override string ToString() => $"{Tris}|{Calls}|{ShadowTris}|{ShadowCalls}"; }

    public override void _Ready()
    {
        spot = Array.Find(Spots, s => s.Id == Main.Arg("spot", "beach")) ?? Array.Find(High, s => s.Id == Main.Arg("spot")); GetWindow().Mode = Window.ModeEnum.Windowed; var wh = Main.Arg("size", "1920x1080").Split('x'); full = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); GetWindow().Size = new Vector2I(480, 270);   /* loading is drawn small */ vp = GetViewport().GetViewportRid();
        AddChild(main = new Main { Name = "Main", Setup = Setup(spot) }); Stand(main, spot);   /* Main has its own Quality; a second one here made every table one of Low: loading remembered the level while the first was still walking through all of them */
    }
    public static MatchSetup Setup(Spot s)
    {
        var m = new MatchSetup { Seed = 7, Hour = s.Hour, StartR = s.R }; Main.Force = s.Weather == "clear" ? null : new() { ["weather"] = s.Weather }; if (s.Id == "battle") { Main.Force = new() { ["battle"] = "1", ["at"] = "0,-60", ["yaw"] = "0.2" }; m.Rules = Core.Modes.Setup.Free(7, 3); m.Rules.StartR = s.R; return m; } if (!s.Fight) return m; m.Rules = Core.Modes.Setup.Duel(7); m.Rules.StartR = s.R; m.Rules.Truce = 0; m.StartR = s.R; return m;
    }
    /// <summary>Puts the hero and the camera of a new match on the place.</summary>
    public static void Stand(Main main, Spot s)
    {
        if (s.Id == "battle") return;   // Fx/Battle.cs leads the hero and has played 26 s already
        var I = main.World.Island; float x = s.X, z = s.Z, yaw = s.Yaw; if (s.Id == "beach") { z = I.CoastAt(MathF.PI / 2) - 8; x = 6; yaw = MathF.PI; }
        if (s.Id == "under") { x = 0; for (z = I.CoastAt(MathF.PI / 2); z < I.CoastAt(MathF.PI / 2) + 300 && I.HeightAt(0, z) > -11; z += 2) { } yaw = 2.4f; }
        Put(main.Player, x, z, yaw, I); foreach (var m in main.World.Monsters) if (m != main.Player) Put(m, x + MathF.Sin(yaw) * 5 * s.R, z + MathF.Cos(yaw) * 5 * s.R, yaw + MathF.PI, I);
        if (s.Fight) main.Player.Powers.SetLevel(Power.Ray, 3); var c = Cam(main); c.Yaw = yaw; c.Pitch = s.Pitch; if (!InputMap.HasAction("dive")) InputMap.AddAction("dive"); if (s.Id == "under") Input.ActionPress("dive"); else Input.ActionRelease("dive"); if (s.Id == "under") { main.Player.Y = main.Player.PrevY = I.HeightAt(x, z); }
    }
    static void Put(Monster m, float x, float z, float yaw, Island I) { m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = MathF.Max(I.HeightAt(x, z), -0.72f * m.R); m.Yaw = m.PrevYaw = yaw; m.Vx = m.Vz = 0; }
    static ChaseCamera Cam(Main main) => main.GetChildren().OfType<ChaseCamera>().First();

    Count Now()
    {
        long I(RenderingServer.ViewportRenderInfoType t, RenderingServer.ViewportRenderInfo i) => RenderingServer.ViewportGetRenderInfo(vp, t, i); const RenderingServer.ViewportRenderInfoType V = RenderingServer.ViewportRenderInfoType.Visible, S = RenderingServer.ViewportRenderInfoType.Shadow;
        long st = I(S, RenderingServer.ViewportRenderInfo.PrimitivesInFrame), sc = I(S, RenderingServer.ViewportRenderInfo.DrawCallsInFrame); return new(I(V, RenderingServer.ViewportRenderInfo.PrimitivesInFrame) + st, I(V, RenderingServer.ViewportRenderInfo.DrawCallsInFrame) + sc, st, sc);
    }
    /// <summary>Every view that draws: the children of Main, and of a plain container (Stage) its children.</summary>
    void Collect(Node n)
    {
        foreach (var c in n.GetChildren()) if (c is Node3D v and not Camera3D and not Light3D) { if (v.GetType().Name is "Stage" or "Node3D" or "Look") Collect(v); else if (v is VisualInstance3D || v.FindChildren("*", "VisualInstance3D", true, false).Any(x => x is not Light3D)) views.Add((v.GetType().Name, v)); }
    }
    static long Programs() => (long)(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization));
    static long MB(RenderingServer.RenderingInfo i) => (long)(RenderingServer.GetRenderingInfo(i) / 1048576);

    bool Loading => Quality.It is { Warming: true }; double startTime = -1;
    public override void _Process(double delta)
    {
        if (turn == -1)
        {
            if (startTime < 0) { if (main.Loading || Quality.It == null || Quality.It.Warming || Quality.It.Picking || main.World.Time < 0.05f) return; Quality.It.Set(Quality.Find(asked)); startTime = main.World.Time; GetWindow().Size = full; Quality.It.Dynamic = false; Stand(main, spot); } if (main.World.Time < startTime + (spot.Id == "under" ? 4 : 1.2f)) { if (spot.Id == "fight") Input.ActionPress("breath"); return; }
            if (Quality.Wrong(this, asked) is { } bad) { GD.Print($"FAIL {spot.Id}: {bad}"); OS.Kill(OS.GetProcessId()); return; } main.SetProcess(false); if (still = frame++ > 3) { all = Now(); Collect(main); sun = GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().FirstOrDefault(l => l.ShadowEnabled); if (Main.Arg("pic") is string f) GetViewport().GetTexture().GetImage().SaveJpg(f, 0.85f); turn = 0; frame = 0; Hide(); } return;
        }
        if (turn < views.Count) { if (frame++ < 3) return; shares.Add((views[turn].name, all - Now())); views[turn].node.Visible = was; turn++; frame = 0; if (turn < views.Count) Hide(); else if (sun != null) sun.ShadowEnabled = false; return; }
        if (turn == views.Count) { if (frame++ < 3) return; noShadow = Now(); if (sun != null) sun.ShadowEnabled = true; turn++; Report(); Play(); OS.Kill(OS.GetProcessId()); }
    }
    bool was; void Hide() { was = views[turn].node.Visible; views[turn].node.Visible = false; }
    void Report()
    {
        if (Quality.Wrong(this, asked) is { } bad) { GD.Print($"FAIL {spot.Id}: {bad}"); OS.Kill(OS.GetProcessId()); return; }
        var c = GetViewport().GetCamera3D().GlobalPosition; GD.Print($"PLACE|{spot.Id}|{spot.Text}|{Quality.Now.Id}|{GetViewport().Scaling3DScale:F2}|{main.Player.R:F2}|{c.X:F0},{c.Y:F1},{c.Z:F0}"); GD.Print($"ALL|{all}"); GD.Print($"MEMORY|{MB(RenderingServer.RenderingInfo.VideoMemUsed)}|{MB(RenderingServer.RenderingInfo.TextureMemUsed)}|{MB(RenderingServer.RenderingInfo.BufferMemUsed)}|{Programs()}");
        foreach (var g in shares.GroupBy(s => s.name).Select(g => (g.Key, g.Aggregate(new Count(), (a, b) => new(a.Tris + b.c.Tris, a.Calls + b.c.Calls, a.ShadowTris + b.c.ShadowTris, a.ShadowCalls + b.c.ShadowCalls)))).OrderByDescending(g => g.Item2.Tris)) GD.Print($"VIEW|{g.Key}|{g.Item2}"); GD.Print($"REST|{noShadow}"); Heaps();
    }

    /// <summary>The largest heaps of triangles in the picture, by view and mesh (worked out from the boxes, without the engine's own rougher versions and without shadows).</summary>
    void Heaps()
    {
        var cam = GetViewport().GetCamera3D(); var planes = cam.GetFrustum(); var sum = new Dictionary<string, (long tris, int nodes, long things)>(); foreach (var (name, view) in views) foreach (var n in view.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (!n.IsVisibleInTree()) continue; Mesh mesh; int count = 1; if (n is MultiMeshInstance3D { Multimesh: { } mm }) { mesh = mm.Mesh; count = mm.VisibleInstanceCount < 0 ? mm.InstanceCount : mm.VisibleInstanceCount; } else if (n is MeshInstance3D mi) mesh = mi.Mesh; else continue; if (mesh == null || count == 0) continue; var box = n.GlobalTransform * (n.CustomAabb.HasVolume() ? n.CustomAabb : n.GetAabb());
            float d = cam.GlobalPosition.DistanceTo(box.GetCenter()); if (n.VisibilityRangeEnd > 0 && d > n.VisibilityRangeEnd || d < n.VisibilityRangeBegin) continue; bool seen = true; foreach (var p in planes) { var c = new Vector3(p.Normal.X > 0 ? box.Position.X : box.End.X, p.Normal.Y > 0 ? box.Position.Y : box.End.Y, p.Normal.Z > 0 ? box.Position.Z : box.End.Z); if (p.DistanceTo(c) > n.ExtraCullMargin) { seen = false; break; } } if (!seen) continue;
            long t = 0; for (int q = 0; q < mesh.GetSurfaceCount(); q++) t += mesh is ArrayMesh a ? a.SurfaceGetArrayIndexLen(q) / 3 : ((int[])mesh.SurfaceGetArrays(q)[(int)Mesh.ArrayType.Index]).Length / 3; string key = $"{name}, mesh of {t}"; var old = sum.GetValueOrDefault(key); sum[key] = (old.tris + t * count, old.nodes + 1, old.things + count);
        }
        foreach (var (k, v) in sum.OrderByDescending(x => x.Value.tris).Take(14)) GD.Print($"HEAP|{k}|{v.tris}|{v.nodes} nodes|{v.things} things");
    }

    // ---------------------------------------------------------------- times: the hero walks and turns, the rules and the views work, nothing is drawn
    sealed class Timed : ISystem { public ISystem Of; public string Name; public void Step(World w, float dt) { long b = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp(); Of.Step(w, dt); double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; if (!On) return; if (!Sum.TryGetValue(Name, out var p)) Sum[Name] = p = new Lap.Part(); p.Ms += ms; p.N++; p.Worst = Math.Max(p.Worst, ms); p.Bytes += GC.GetAllocatedBytesForCurrentThread() - b; } }
    static readonly Dictionary<string, Lap.Part> Sum = new(); static bool On;
    void Play()
    {
        RenderingServer.RenderLoopEnabled = false; var s = main.World.Systems; var keep = s.ToArray(); for (int i = 0; i < s.Count; i++) s[i] = new Timed { Of = keep[i], Name = "rules: " + keep[i].GetType().Name };
        const float dt = 1 / 60f; int n = (int)(60 * Main.ArgF("play", 20)), warm = 180, slow = 0, big = 0; double sum = 0, worst = 0; long bytes = 0; var ms = new List<double>(); int gc0 = 0, gc1 = 0, gc2 = 0; var cam = Cam(main); Input.ActionPress("forward");
        for (int i = -warm; i < n; i++)
        {
            if (i == 0) { On = Lap.On = true; Lap.Parts.Clear(); Sum.Clear(); GC.Collect(); gc0 = GC.CollectionCount(0); gc1 = GC.CollectionCount(1); gc2 = GC.CollectionCount(2); }
            cam.Yaw += 0.25f * dt * MathF.Sin(i * 0.01f); if (spot.Fight) { if (i % 240 == 0) Input.ActionPress("breath"); else if (i % 240 == 120) Input.ActionRelease("breath"); }
            long b = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp(); main._Process(dt); double q = Stopwatch.GetElapsedTime(t).TotalMilliseconds; if (i < 0) continue; bytes += GC.GetAllocatedBytesForCurrentThread() - b; ms.Add(q); sum += q; if (q > 4) slow++; if (q > 8) big++; worst = Math.Max(worst, q);
        }
        ms.Sort(); GD.Print(FormattableString.Invariant($"TIME|{sum / n:F2}|{ms[n / 2]:F2}|{ms[n * 99 / 100]:F2}|{worst:F1}|{slow}|{big}|{bytes / n}|{GC.CollectionCount(0) - gc0}|{GC.CollectionCount(1) - gc1}|{GC.CollectionCount(2) - gc2}|{n}"));
        foreach (var (k, p) in Sum.Concat(Lap.Parts).OrderByDescending(x => x.Value.Ms)) GD.Print(FormattableString.Invariant($"PART|{k}|{p.Ms / n:F3}|{p.Worst:F2}|{p.Bytes / n}"));
        for (int i = 0; i < keep.Length; i++) s[i] = keep[i]; RenderingServer.RenderLoopEnabled = true;
    }
}
