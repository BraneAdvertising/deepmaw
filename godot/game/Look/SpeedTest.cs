// The speed test for players' computers, made of the real game: DEEPMAW -- --speedtest (in the package: "Speed test.cmd"). The hero walks at the fixed places of tools/port/budget.sh, at each level, then switches levels in play;
// a table, a button that copies it, a file beside the program.
//   --speedsecs=3.5  seconds for each place and level     --speedshot=f.jpg  a picture of the end, then quit     --levels=high,low
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Deepmaw.Core;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

public partial class SpeedTest : Node
{
    /// <summary>--places=beach,street: only these (tests).</summary>
    static readonly BudgetDemo.Spot[] Places = Main.Arg("places") is string p ? Array.FindAll(BudgetDemo.Spots, x => Array.IndexOf(p.Split(','), x.Id) >= 0) : BudgetDemo.Spots;
    sealed class Row { public BudgetDemo.Spot At; public string Level; public string Drawn; public float Avg, Low, Worst, Gpu, Cpu, Code; public long Draws, Tris, Memory; public int Late; }
    readonly List<Row> rows = new(); readonly List<(string to, float ms, int late)> switches = new(); readonly List<float> ms = new(), gpu = new(), cpu = new(), code = new(); Main main; Rid vp; bool run; long last; int seen; float secs, loading, scaleEnd, dynFps; string text = "", trouble = "", same = "";
    Label big, small; Control cover, end; ProgressBar bar; VBoxContainer card; static readonly CultureInfo C = CultureInfo.InvariantCulture; static string N(float v, string f = "0") => v.ToString(f, C);
    static long Info(RenderingServer.RenderingInfo i) => (long)RenderingServer.GetRenderingInfo(i);
    /// <summary>Programs a picture had to wait for.</summary>
    static int Late() => (int)(Info(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) + Info(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + Info(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + Info(RenderingServer.RenderingInfo.PipelineCompilationsDraw));

    public override async void _Ready()
    {
        ProcessPriority = 1000; secs = Main.ArgF("speedsecs", 3.5f); vp = GetViewport().GetViewportRid(); Engine.MaxFps = 0; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); Look();
        try
        {
            if (RenderingServer.GetCurrentRenderingMethod() != "forward_plus") trouble = "The driver of the graphics card lacks Vulkan, so a simple renderer draws: these numbers say nothing about the game. Please install the newest driver.";
            await Next(3); same = await Task.Run(() => { var (a, z) = Fingerprint.Run(); return $"{a:x16} {z:x16}"; }); var sw = Stopwatch.StartNew(); await Load(Places[0]); loading = (float)sw.Elapsed.TotalSeconds; var levels = (Main.Arg("levels") ?? "low,medium,high,ultra").Split(','); int all = Places.Length * levels.Length, done = 0;
            foreach (var s in Places)
            {
                if (s.Fight || s.Weather != "clear" || s.Id is "clouds" or "battle") { Cover(true); await Load(s); }
                foreach (var l in levels) { Quality.It.Dynamic = false; Quality.It.Set(Quality.Find(l)); GetViewport().Scaling3DScale = Quality.Now.Max; Place(s); big.Text = $"{s.Text}  ·  {l}"; small.Text = $"{++done} of {all}"; await Next(12); int late = Late(); await Measure(secs, s.Fight); rows.Add(Sum(s, l, Late() - late)); if (Quality.Wrong(this, l) is { } bad) { rows[^1].Level = Quality.Now.Id + "?"; trouble = $"{s.Text}, {l}: {bad}. This row is not valid."; } }
            }
            Cover(true); await Load(Places[0]); var street = Places.First(s => s.Id == "street"); foreach (var l in new[] { "low", "ultra", "medium", "high", "low" }) { Place(street); big.Text = "Switching to " + l; small.Text = ""; await Next(10); int late = Late(); Clear(); run = true; await Next(2); Quality.It.Set(Quality.Find(l)); await Wait(1.2f); run = false; switches.Add((l, ms.Max(), Late() - late)); }
            Quality.It.Set(Quality.Find("high")); Quality.It.Dynamic = true; Place(street); big.Text = "High, the game chooses the resolution"; await Wait(6); await Measure(secs, false); scaleEnd = GetViewport().Scaling3DScale; dynFps = 1000 / ms.Average(); Quality.It.Dynamic = false;
        }
        catch (Exception e) { trouble = "The test stopped: " + e.Message; GD.PrintErr(e.ToString()); }
        Finish();
    }
    async Task Next(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Wait(float s) { var sw = Stopwatch.StartNew(); do await Next(1); while (sw.Elapsed.TotalSeconds < s); }
    async Task Load(BudgetDemo.Spot s)
    {
        if (main != null) { main.QueueFree(); main = null; await Next(3); } main = new Main { Name = "Main", Setup = BudgetDemo.Setup(s) }; AddChild(main); foreach (var n in main.GetChildren().OfType<CanvasLayer>()) n.Layer = -1; bar.Value = 30; var sw = Stopwatch.StartNew(); while (main.Loading) { bar.Value = Math.Min(95, 30 + sw.Elapsed.TotalSeconds * 2); await Next(1); }
        foreach (var n in main.GetChildren().OfType<CanvasLayer>()) foreach (var c in n.GetChildren().OfType<Label>()) c.Visible = false; Input.MouseMode = Input.MouseModeEnum.Visible; RenderingServer.ViewportSetMeasureRenderTime(vp, true); Cover(false);
    }
    void Place(BudgetDemo.Spot s) { if (s.Id == "battle") return; var p = main.Player; p.Mass = Growth.MassOf(s.R); p.R = p.PrevR = p.PeakR = s.R; p.Form = Growth.Form(s.R); BudgetDemo.Stand(main, s); }
    async Task Measure(float s, bool ray) { Clear(); Input.ActionPress("forward"); if (ray) Input.ActionPress("breath"); run = true; await Wait(s); while (ms.Count < 8) await Next(1); run = false; Input.ActionRelease("forward"); if (ray) Input.ActionRelease("breath"); }
    void Clear() { ms.Clear(); gpu.Clear(); cpu.Clear(); code.Clear(); seen = 0; }
    public override void _Process(double delta)
    {
        long now = Stopwatch.GetTimestamp(); float d = last == 0 ? 0 : (float)((now - last) * 1000.0 / Stopwatch.Frequency); last = now; if (!run || ++seen < 2) return;
        ms.Add(d); gpu.Add((float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp)); cpu.Add((float)(RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp) + RenderingServer.GetFrameSetupTimeCpu())); code.Add((float)(1000 * Performance.GetMonitor(Performance.Monitor.TimeProcess)));
    }
    Row Sum(BudgetDemo.Spot s, string level, int late) { var m = ms.OrderByDescending(x => x).ToList(); return new Row { Drawn = $"{Quality.Now.Id} {GetViewport().Scaling3DScale * DisplayServer.WindowGetSize().Y:F0}p", At = s, Level = level, Avg = 1000 / m.Average(), Low = 1000 / m.Take(Math.Max(1, m.Count / 100)).Average(), Worst = m[0], Gpu = gpu.DefaultIfEmpty().Average(), Cpu = cpu.DefaultIfEmpty().Average(), Code = code.DefaultIfEmpty().Average(), Draws = Info(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), Tris = Info(RenderingServer.RenderingInfo.TotalPrimitivesInFrame), Memory = Info(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576, Late = late }; }

    void Finish()
    {
        var w = DisplayServer.WindowGetSize(); var b = new StringBuilder(); b.AppendLine($"DEEPMAW speed test 2, the real game  (Godot {Engine.GetVersionInfo()["string"]})"); b.AppendLine($"Card: {RenderingServer.GetVideoAdapterName()} | {string.Join(" ", OS.GetVideoAdapterDriverInfo())} | {RenderingServer.GetCurrentRenderingDriverName()} {RenderingServer.GetVideoAdapterApiVersion()}"); b.AppendLine($"Processor: {OS.GetProcessorName()}, {OS.GetProcessorCount()} threads | {OS.GetDistributionName()} {OS.GetVersion()}");
        b.AppendLine($"Window {w.X} x {w.Y} | loading {N(loading, "0.0")} s | world {same}"); if (trouble != "") b.AppendLine("WARNING: " + trouble); b.AppendLine(); b.AppendLine($"{"place",-24}{"level",-8}{"read back",-13}{"fps",6}{"1% low",8}{"longest",10}{"card",10}{"drawing",10}{"game",9}{"calls",7}{"tris",8}{"memory",9}{"late",6}");
        foreach (var r in rows) b.AppendLine($"{r.At.Text,-24}{r.Level,-8}{r.Drawn,-13}{N(r.Avg),6}{N(r.Low),8}{N(r.Worst, "0.0"),7} ms{N(r.Gpu, "0.0"),7} ms{N(r.Cpu, "0.0"),7} ms{N(r.Code, "0.0"),6} ms{r.Draws,7}{N(r.Tris / 1e6f, "0.00"),6} M{r.Memory,6} MB{r.Late,6}");
        b.AppendLine(); b.AppendLine("Switching in play, longest picture: " + string.Join(", ", switches.Select(s => $"{s.to} {N(s.ms)} ms" + (s.late > 0 ? $" ({s.late} late programs)" : "")))); b.AppendLine($"High with the resolution chosen by the game: {N(dynFps)} fps at {N(scaleEnd * 100)} %"); b.AppendLine("drawn at: " + string.Join(", ", Quality.Levels.Select(l => $"{l.Id} {N(l.Max * w.X)} x {N(l.Max * w.Y)}"))); text = b.ToString().Replace("\r", ""); GD.Print(text); string f = Save(text); big.Text = small.Text = ""; Cover(false); if (main != null) main.ProcessMode = ProcessModeEnum.Disabled; Table(f);
        if (Main.Arg("speedshot") is string pic) Shot(pic);
    }
    async void Shot(string f) { await Next(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SaveJpg(f, 0.9f); GetTree().Quit(); }
    static string Save(string t)
    {
        foreach (var dir in new[] { OS.HasFeature("editor") ? null : OS.GetExecutablePath().GetBaseDir(), OS.GetUserDataDir() }) { if (dir == null) continue; try { string f = System.IO.Path.Combine(dir, "DEEPMAW speed test result.txt"); System.IO.File.WriteAllText(f, t); return f; } catch (Exception) { /* a folder that may not be written: the next one */ } } return "(could not be saved)";
    }

    // ---------------------------------------------------------------- what is on the screen
    void Cover(bool on) { cover.Visible = on; bar.Value = 5; }
    void Look()
    {
        var ui = new CanvasLayer { Layer = 100 }; AddChild(ui); var top = new VBoxContainer { Position = new(34, 24) }; ui.AddChild(top); top.AddChild(big = UiStyle.Text("", 34, 700)); top.AddChild(small = UiStyle.Text("", 18, 600, UiStyle.Dim)); foreach (var l in new[] { big, small }) { l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f)); l.AddThemeConstantOverride("shadow_offset_y", 2); }
        cover = new ColorRect { Color = new Color(0.008f, 0.03f, 0.05f) }; cover.SetAnchorsPreset(Control.LayoutPreset.FullRect); ui.AddChild(cover); var cc = new CenterContainer(); cc.SetAnchorsPreset(Control.LayoutPreset.FullRect); cover.AddChild(cc); var mid = new VBoxContainer { CustomMinimumSize = new(560, 0) }; mid.AddThemeConstantOverride("separation", 16); cc.AddChild(mid);
        foreach (var l in new[] { UiStyle.Text("DEEPMAW", 64, 800), UiStyle.Text("Speed test. It runs by itself for five to six minutes.\nPlease leave the mouse and the keyboard alone until the table appears.", 18, 600, UiStyle.Dim) }) { l.HorizontalAlignment = HorizontalAlignment.Center; mid.AddChild(l); } mid.AddChild(bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new(560, 8), Value = 5 });
        end = new CenterContainer { Visible = false }; end.SetAnchorsPreset(Control.LayoutPreset.FullRect); ui.AddChild(end); var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.01f, 0.035f, 0.05f, 0.92f), 6, null, 1, 40, 28)); end.AddChild(p); p.AddChild(card = new VBoxContainer()); card.AddThemeConstantOverride("separation", 14);
    }
    /// <summary>Places down, levels across: pictures a second, and the slowest 1 % behind it.</summary>
    void Table(string file)
    {
        var levels = rows.Select(r => r.Level).Distinct().ToList(); var best = levels.LastOrDefault(l => rows.Where(r => r.Level == l).All(r => r.Low >= 50)); card.AddChild(UiStyle.Text("SPEED TEST", 34, 800)); card.AddChild(UiStyle.Text(trouble != "" ? trouble : best != null ? $"Smooth everywhere on this computer: {best}." : "No level stays above 50 pictures a second everywhere. The numbers show where.", 19, 600, null, trouble != "")); if (trouble != "") card.GetChild<Label>(1).CustomMinimumSize = new(760, 0);
        var g = new GridContainer { Columns = levels.Count + 1 }; g.AddThemeConstantOverride("h_separation", 34); g.AddThemeConstantOverride("v_separation", 7); card.AddChild(g); void Cell(string t, Color c, int weight = 600) => g.AddChild(UiStyle.Text(t, 18, weight, c)); Cell("pictures a second (slowest 1 %)", UiStyle.Dim); foreach (var l in levels) Cell(l, UiStyle.Dim, 700);
        foreach (var at in rows.Select(r => r.At).Distinct()) { Cell(at.Text, UiStyle.Bone); foreach (var l in levels) { var r = rows.FirstOrDefault(x => x.At == at && x.Level == l); if (r == null) Cell("", UiStyle.Dim); else Cell($"{N(r.Avg)} ({N(r.Low)})", r.Low >= 55 ? new Color("8ff0b0") : r.Avg >= 50 ? new Color("ffe08a") : new Color("ff9a7a"), 700); } }
        card.AddChild(UiStyle.Text(RenderingServer.GetVideoAdapterName() + "\nSaved as " + file, 14, 600, UiStyle.Dim)); var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 14); card.AddChild(row); Button B(string t, Action a) { var b = new Button { Text = t, CustomMinimumSize = new(190, 46) }; b.Pressed += a; row.AddChild(b); return b; } Button copy = null; copy = B("Copy the result", () => { DisplayServer.ClipboardSet(text); copy.Text = "Copied"; }); B("Quit", () => GetTree().Quit()); end.Show(); copy.GrabFocus();
    }
    public override void _UnhandledKeyInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit(); }
}
