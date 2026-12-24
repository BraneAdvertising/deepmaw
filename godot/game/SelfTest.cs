using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>`DEEPMAW.exe -- --selftest`: plays five places for some seconds each with the level the game has chosen, measures the pictures a second, works out the world's fingerprint and writes it all to selftest.txt beside the save.
/// --seconds=12 a place, --quit: closes by itself.</summary>
public partial class SelfTest : Node
{
    static readonly (string name, string args)[] Places =
    {
        ("beach, 0.9 m", "r=0.4 hour=14 bot=1"), ("street, 7 m", "r=3 at=4,60 hour=14 walk=0"), ("over the town, 46 m", "r=20 at=0,200 hour=17.6 bot=1"), ("street at night in the rain", "r=3 at=4,60 hour=22 weather=rain walk=0"), ("sea and islands, 200 m", "r=90 at=0,900 hour=11 bot=1"), ("battle with everything, 32 m", "mode=free battle=1 r=14 at=0,-60 yaw=0.2 hour=17.6"),   /* Fx/Battle.cs: army, soldiers, ray, burning houses, an Atomic blast after 4 s */
    };
    readonly List<double> ms = new(); readonly Stopwatch clock = new(); bool take; double gpu, scale; Label text;
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; var l = new CanvasLayer { Layer = 50 }; AddChild(l); l.AddChild(text = new Label { Position = new Vector2(40, 40) }); text.AddThemeFontSizeOverride("font_size", 22); text.AddThemeConstantOverride("outline_size", 8); text.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f)); Run(); }
    public override void _Process(double delta) { if (!take) return; ms.Add(clock.Elapsed.TotalMilliseconds); clock.Restart(); gpu += Quality.It?.GpuMs ?? 0; scale += Quality.It?.Scale ?? 1; }
    /// <summary>Drawing programs built so far. The first four kinds hold up the picture; the fifth replaces a general one, in the background, while that one draws.</summary>
    static long[] Built() => Array.ConvertAll(new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }, i => (long)RenderingServer.GetRenderingInfo(i));
    async void Run()
    {
        var o = new StringBuilder(); void Say(string s) { GD.Print("SELFTEST " + s); o.AppendLine(s); text.Text = o + "\n(the test is running, please wait)"; } async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); int cap = Engine.MaxFps; Engine.MaxFps = 0; float secs = Main.ArgF("seconds", 12); foreach (var s in Log.Machine()) Say(s); await Frame(); await Frame();
        var t = Stopwatch.StartNew(); var (a, b) = await Task.Run(() => Fingerprint.Run()); Say($"world {a:x16} {b:x16}, 30 s of rules in {t.ElapsedMilliseconds} ms");
        int which = 0; string only = Main.Arg("places");   // --places=2,4
        foreach (var (name, args) in Places)
        {
            which++; if (only != null && !only.Contains(which.ToString())) continue;
            Main.Force = new(); foreach (var p in args.Split(' ')) { var kv = p.Split('='); Main.Force[kv[0]] = kv[1]; } t.Restart(); var game = GD.Load<PackedScene>("res://game/main.tscn").Instantiate<Main>(); AddChild(game); await Frame(); while (game.Loading) await Frame(); long loaded = t.ElapsedMilliseconds;
            for (int i = 0; i < 10; i++) await Frame(); var made = Built(); ms.Clear(); gpu = scale = 0; clock.Restart(); take = true; t.Restart(); while (t.Elapsed.TotalSeconds < secs || ms.Count < 5) await Frame(); take = false;
            double total = 0; foreach (var x in ms) total += x; var by = new List<double>(ms); by.Sort(); int n = ms.Count; double low = 0; int k = Math.Max(1, n / 100); for (int i = 0; i < k; i++) low += by[n - 1 - i]; var now = Built(); var late = new long[5]; for (int i = 0; i < 5; i++) late[i] = now[i] - made[i];
            Say($"{name}: {1000 * n / total:F0} pictures a second, slowest hundredth {1000 * k / low:F0}, longest picture {by[n - 1]:F0} ms, card {gpu / n:F1} ms, resolution {100 * scale / n:F0} %, late programs {late[0] + late[1] + late[2] + late[3]}, in the background {late[4]}, loading {loaded / 1000.0:F1} s, level {Quality.Now.Id}");
            RemoveChild(game); game.QueueFree(); await Frame(); await Frame();
        }
        Main.Force = null; Engine.MaxFps = cap; string file = "user://selftest.txt"; using (var f = FileAccess.Open(file, FileAccess.ModeFlags.Write)) f?.StoreString(o.ToString().Replace("\n", "\r\n").Replace("\r\r", "\r"));
        text.Text = o + $"\nDone. The same text is in {ProjectSettings.GlobalizePath(file)}\nPress Esc to close."; done = true; GD.Print("SELFTEST done"); if (Main.Arg("quit") != null) QuitGuard.Now(GetTree());
    }
    bool done; public override void _UnhandledKeyInput(InputEvent e) { if (done && e.IsPressed()) QuitGuard.Now(GetTree()); }
}
