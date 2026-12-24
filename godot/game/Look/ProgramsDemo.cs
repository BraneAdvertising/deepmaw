// Is anything compiled while playing? bash tools/port/programs.sh  (godot/demo/programs.tscn). A whole match with the bot, drawn small, with rivals, blows, rays, falling houses, every size on the way up. Prints each picture in which the
// engine built a drawing program after the loading was over, with what had just happened.
//   --mode=free|duel|feast --r=1.1 --seconds=480 --rivals=... --size=320x180 --skip=0.25 (0: every picture)
//   "draw" is what the player feels: the picture waits for it. "surface" and "mesh" are built when something new enters the scene, "specialization" in the background, without anybody waiting: it is printed and does not count as a failure.
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

public partial class ProgramsDemo : Node3D
{
    static readonly string[] Skies = { "clear", "rain", "storm", "mist" }; Look look; int sky = -1; Main main; long[] last; bool on; int pictures, bad; double worst; float next; readonly Dictionary<EventKind, int> seen = new(); readonly List<string> recent = new(); int fallen; ulong at; string[] names = { "canvas", "mesh", "surface", "draw", "specialization" }; readonly long[] total = new long[5];
    /// <summary>What can be drawn and was not there, was hidden or had another mesh or material in the picture before: one of these asked for the program.</summary>
    readonly Dictionary<ulong, string> there = new();
    List<string> New()
    {
        var o = new List<string>(); foreach (var g in main.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            Mesh m = g is MeshInstance3D a ? a.Mesh : g is MultiMeshInstance3D b ? b.Multimesh?.Mesh : null; string is_ = $"{g.IsVisibleInTree()} {m?.GetInstanceId()} {g.MaterialOverride?.GetInstanceId()} {g.MaterialOverlay?.GetInstanceId()} {g.CastShadow}"; if (there.TryGetValue(g.GetInstanceId(), out var was) && was == is_) continue; there[g.GetInstanceId()] = is_; if (was == null && !on || !g.IsVisibleInTree()) continue;
            var mat = g.MaterialOverride ?? (m != null && m.GetSurfaceCount() > 0 ? m.SurfaceGetMaterial(0) : null); if (g is MeshInstance3D c && g.MaterialOverride == null && c.GetSurfaceOverrideMaterialCount() > 0) mat = c.GetSurfaceOverrideMaterial(0) ?? mat; o.Add($"{(was == null ? "came" : "changed")} {main.GetPathTo(g)} {g.GetClass()} mesh {m?.GetClass()} form {(m is ArrayMesh q && q.GetSurfaceCount() > 0 ? ((long)q.SurfaceGetFormat(0)).ToString("x") : "")} material {(mat is ShaderMaterial h ? h.Shader?.ResourcePath : mat?.GetClass())} shadow {g.CastShadow}");
        }
        return o;
    }
    static long[] Count() => new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }.Select(i => (long)RenderingServer.GetRenderingInfo(i)).ToArray();
    int raised, page, moves; float shared;   /* --to=high: after two seconds the player asks for this level in the settings, then the match goes on */
    sealed class Ear : ISystem { public Action<World> Hear; public void Step(World w, float dt) => Hear(w); }
    public override void _Ready()
    {
        if (Main.Arg("quality") == null) Quality.ForgetPick(); AddChild(main = new Main { Name = "Main" }); next = 30;
        main.World.Systems.Add(new Ear { Hear = w => { foreach (var e in w.Events) if (e.Kind != EventKind.Step) { seen[e.Kind] = seen.GetValueOrDefault(e.Kind) + 1; if (!recent.Contains(e.Kind.ToString())) recent.Add(e.Kind.ToString()); } } });
    }
    public override void _Process(double delta)
    {
        if (main.World.Time < 0.05f) return; if (!on) { on = true; last = Count(); New(); GD.Print($"START after loading: {string.Join(" ", names.Zip(last, (n, c) => $"{n} {c}"))}"); return; }
        if (Main.Arg("to") is string to) { if (raised == 0 && main.World.Time > 2) { raised = 1; ProcessMode = ProcessModeEnum.Always; main.ProcessMode = ProcessModeEnum.Pausable; GetTree().Paused = true; GetTree().CreateTimer(0.1).Timeout += () => { Ui.UiSettings.Path = "user://no_settings.cfg"; Ui.UiSettings.Set("quality", () => Ui.UiSettings.Quality = to, GetWindow()); raised = 2; }; Readying.Begin(); }
            if (raised is 1 or 2) { if (raised == 2 && ++page == 4 && Main.Arg("pageshot") is string f) GetViewport().GetTexture().GetImage().SavePng(f); if (Readying.Share != shared) { shared = Readying.Share; moves++; } if (raised == 2 && Readying.Share >= 1) { raised = 3; GetTree().Paused = false; last = Count(); GD.Print($"RAISED to {Quality.Now.Id}, the bar moved {moves} times"); } else return; } }
        pictures++; var now = Count(); var m = main.Player; float T = main.World.Time; double ms = (Time.GetTicksUsec() - at) / 1000.0; at = Time.GetTicksUsec(); if (pictures > 2) worst = Math.Max(worst, ms);
        if (!now.SequenceEqual(last)) { if (!now.Take(4).SequenceEqual(last.Take(4))) bad++; for (int i = 0; i < 5; i++) total[i] += now[i] - last[i]; GD.Print($"BUILT at {T:F1} s, R {m.R:F1}, picture {ms:F0} ms: {string.Join(" ", names.Select((n, i) => (n, d: now[i] - last[i])).Where(x => x.d > 0).Select(x => $"{x.n} +{x.d}"))}; just before: {string.Join(" ", recent)}"); foreach (var x in New().Take(40)) GD.Print("  NEW " + x); last = now; } else New();
        /* the day runs round in the match, each hour of it in the next weather */
        if (look == null) look = main.FindChildren("*", "", true, false).OfType<Look>().FirstOrDefault(); if (look != null) { look.Hour = (main.Setup.Hour + T * 24 / Main.ArgF("day", 200)) % 24; int k = (int)(T / Main.ArgF("weather_every", 14)); if (k != sky) { sky = k; string name = Skies[k % Skies.Length]; look.Now = LookWeather.Of(name); recent.Add($"weather {name} at {look.Hour:F0} h"); } }
        recent.RemoveAll(x => !x.StartsWith("weather")); if (T > next) { next += 30; recent.Clear(); GD.Print($"AT {T:F0} s R {m.R:F1} alive {main.World.Monsters.Count(x => x.Alive)} houses down {main.World.Town?.Buildings.Count(b => b.Down > 0)}"); }
        float skip = Main.ArgF("skip", 0.25f); if (skip > 0) main.Ahead(() => main.World.Time >= T + skip);   // the time between two pictures is played, not drawn: an effect lasts longer than that
        if (T < Main.ArgF("seconds", 480) && main.World.Match is not { Ending: not Core.Modes.Ending.None } && m.Alive) return;
        string wrong = Main.Arg("quality") is string asked && Main.Arg("to") == null && Quality.Now.Id != asked ? $" LEVEL {Quality.Now.Id} instead of {asked}," : ""; GD.Print($"RESULT {(bad == 0 && wrong == "" ? "PASS" : "FAIL")}{wrong} level {Quality.Now.Id}, {pictures} pictures, {T:F0} s of a match, {bad} of them waited for new programs; built after loading: {string.Join(" ", names.Zip(total, (n, c) => $"{n} {c}"))}; seen: {string.Join(" ", seen.Select(k => $"{k.Key} {k.Value}"))}; houses down {main.World.Town?.Buildings.Count(b => b.Down > 0)}; at the end R {m.R:F1} at {m.X:F0},{m.Z:F0}"); OS.Kill(OS.GetProcessId());
    }
}
