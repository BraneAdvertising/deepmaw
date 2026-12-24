// The speed test: loads and draws everything once behind the loading picture, flies the same way through the town at Low, Medium, High and Ultra, switches the level five times in a row, shows and saves the numbers.
// Arguments after "--":  shots=<folder>  pictures of each level at a few places and the end, short runs    secs=<s>  seconds for one level    only=<level>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace SpeedTest;

public sealed partial class Main : Node3D
{
    sealed class Result { public Level L; public float Avg, Low1, Worst, Sim, SimMax, Cpu, Gpu, Setup; public ulong Vram, Tex, Buf, Draws, Prims; public int Late; public string Size; public int Frames; }
    World _w; Camera3D _cam; Label _big, _small, _warn; const string NotReal = "This is not the real picture: the driver of the graphics card lacks Vulkan, so the simple renderer draws. Please install the newest driver."; ProgressBar _bar; Control _load, _end; RichTextLabel _table; string _text = "", _shots; float _secs = 22; readonly List<Result> _res = new(); readonly List<(string to, float worst, int late)> _switch = new(); readonly CultureInfo _c = CultureInfo.InvariantCulture;
    int _at = -1; float _t, _acc; bool _run; long _last; double _simMs; readonly List<float> _ms = new(), _sim = new(), _cpu = new(), _gpu = new(), _set = new(); Rid _vp; double _loadS; int _n; float _seenT; string _place; bool _fast;

    static ulong Info(RenderingServer.RenderingInfo i) => RenderingServer.GetRenderingInfo(i);
    /// <summary>Drawing programs the driver had to finish since the start. Any made while the test runs would be a stall.</summary>
    static int Pipes() => (int)(Info(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) + Info(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + Info(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + Info(RenderingServer.RenderingInfo.PipelineCompilationsDraw));

    public override async void _Ready()
    {
        try
        {
            var sw = Stopwatch.StartNew(); bool quick = OS.GetCmdlineUserArgs().Contains("stop"); /* pictures only: nothing is drawn beforehand */ foreach (var a in OS.GetCmdlineUserArgs()) { if (a.StartsWith("shots=")) { _shots = a[6..]; _fast = true; } if (a.StartsWith("secs=")) _secs = float.Parse(a[5..], _c); }
            if (_shots == null && DisplayServer.GetName() != "headless") DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized); { var win = GetWindow(); win.Title = "DEEPMAW Speed Test"; win.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems; win.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand; win.ContentScaleSize = new(1640, 923); /* letters grow with the window; the 3D picture keeps the window's own pixels */ } Engine.MaxFps = 0; _vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(_vp, true); Ui();
            _cam = new Camera3D { Fov = 62, Near = 0.3f, Far = 9000 }; AddChild(_cam); await Next(2); _w = new World(); AddChild(_w); int step = 0; foreach (var s in _w.Build()) { _bar.Value = 60.0 * ++step / 9; GD.Print("built ", s, " ", sw.ElapsedMilliseconds, " ms"); if (!quick) await Next(1); }
            // everything is drawn once at every level while the loading picture covers it
            for (int l = 0; l < Levels.All.Length && !quick; l++) { Levels.Apply(Levels.All[l], GetViewport(), _w.Env, _w.Sun, _w); int n = _fast ? 3 : 8; for (int k = 0; k < n; k++) { Reset(); Cut((k + 0.5f) / n * 20); Fly((k + 0.5f) / n * 20); _w.Dust.Restart(); _w.Giant.Walk(0.016f); _w.Draw(1, _cam.Position, 0); await Next(_fast ? 1 : 3); _bar.Value = 60 + 40.0 * (l * n + k + 1) / (n * Levels.All.Length); } }
            int had; do { had = Pipes(); await Next(_fast ? 2 : 20); } while (Pipes() != had && !quick); _loadS = sw.Elapsed.TotalSeconds; GD.Print("loaded ", _loadS.ToString("0.0", _c), " s, programs ", had);
            if (RenderingServer.GetCurrentRenderingMethod() != "forward_plus") { GD.Print("WARNING: " + NotReal); _warn.Text = NotReal; } _load.Hide(); Hud(true); if (OS.GetCmdlineUserArgs().Contains("probe")) { await Probe(); GetTree().Quit(); return; } if (_shots != null) await Shots(); await Test(); await Switches(); Finish(sw);
        }
        catch (Exception e) { GD.PrintErr(e.ToString()); _big.Text = "The test stopped: " + e.Message; Save("error.txt", e.ToString()); if (_shots != null) GetTree().Quit(1); }
    }
    async Task Next(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Until(Func<bool> f) { while (!f()) await Next(1); }

    // ---------------------------------------------------------------- the flight
    void Reset() { _t = 0; _acc = 0; _shot = -1; Cut(0); }
    int _shot; static readonly float[] Cuts = { 0, 6.5f, 13.5f }, From = { -470, -400, -84 };
    /// <summary>Three scenes; the giant begins each at its own place.</summary>
    void Cut(float t) { int k = t < Cuts[1] ? 0 : t < Cuts[2] ? 1 : 2; if (k == _shot) return; _shot = k; _w.Giant.Position = new(0, 0, From[k]); }
    /// <summary>The camera at second t of 20: in the street before the giant, up over the roofs, out over the sea.</summary>
    void Fly(float t)
    {
        var g = _w.Giant.Position; Vector3 p, at; float fov = 62;
        if (t < 6.5f) { float k = t / 6.5f; p = new(Mathf.Lerp(-12.4f, -3f, k), Mathf.Lerp(2.0f, 4.5f, k), g.Z + Mathf.Lerp(88, 66, k)); at = g + new Vector3(Mathf.Lerp(5, 0, k), Mathf.Lerp(21, 25, k), 8); fov = 64; }
        else if (t < 13.5f) { float k = (t - 6.5f) / 7, a = Mathf.Lerp(-0.22f, 0.3f, k), r = Mathf.Lerp(78, 215, k * k * (3 - 2 * k)); p = g + new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(34, 158, k * k * (3 - 2 * k)), Mathf.Cos(a) * r); at = g + new Vector3(0, Mathf.Lerp(27, 12, k), Mathf.Lerp(0, -70, k)); fov = 58; }
        else { float k = (t - 13.5f) / 6.5f; p = new(Mathf.Lerp(-62, 30, k), Mathf.Lerp(3.2f, 6.5f, k), Mathf.Lerp(4, 76, k)); at = g + new Vector3(Mathf.Lerp(10, -3, k), Mathf.Lerp(22, 21, k), -20); fov = 60; }
        if (_w.Shake > 0) { float s = _w.Shake * _w.Shake * 0.16f * Mathf.Clamp(90 / p.DistanceTo(g), 0, 1); p += new Vector3(Mathf.Sin(_seenT * 61) * s, Mathf.Sin(_seenT * 53 + 1) * s, 0); }
        _cam.Fov = fov; _cam.LookAtFromPosition(p, at);
    }
    public override void _Process(double delta)
    {
        long now = Stopwatch.GetTimestamp(); float ms = _last == 0 ? 0 : (float)((now - _last) * 1000.0 / Stopwatch.Frequency); _last = now; if (!_run) return; float dt = Mathf.Min((float)delta, 0.1f); _seenT += dt; _t += dt;
        // the simulation keeps its fixed step of 1/60 s whatever the picture does
        long s0 = Stopwatch.GetTimestamp(); _acc += dt; var c = _w.Crowd; var g = _w.Giant; g.Roar = Mathf.Clamp(Mathf.Min((_t - 2.2f) / 0.6f, (5.6f - _t) / 0.8f), 0, 1); Cut(_t * 20 / _secs); g.Walk(dt); c.GiantX = g.Position.X; c.GiantZ = g.Position.Z; for (int k = 0; k < 2; k++) { c.FootX[k] = g.Foot[k].X; c.FootZ[k] = g.Foot[k].Z; c.FootDown[k] = g.Down[k]; }
        int steps = 0; while (_acc >= Core.Crowd.Dt && steps++ < 4) { c.Step(); _acc -= Core.Crowd.Dt; } if (steps >= 4) _acc = 0; _simMs = (Stopwatch.GetTimestamp() - s0) * 1000.0 / Stopwatch.Frequency; Fly(Mathf.Min(_t * 20 / _secs, 19.99f)); _w.Draw(_acc / Core.Crowd.Dt, _cam.Position, dt);
        if (++_n > 3 && ms > 0) { _ms.Add(ms); _sim.Add((float)_simMs); _cpu.Add((float)RenderingServer.ViewportGetMeasuredRenderTimeCpu(_vp)); _gpu.Add((float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(_vp)); _set.Add((float)RenderingServer.GetFrameSetupTimeCpu()); }
        if (_n % 20 == 0 && _ms.Count > 0) { int k = Math.Min(30, _ms.Count); float a = 0; for (int i = _ms.Count - k; i < _ms.Count; i++) a += _ms[i]; _small.Text = (1000 * k / a).ToString("0", _c) + " frames per second"; }
    }
    void Clear() { _ms.Clear(); _sim.Clear(); _cpu.Clear(); _gpu.Clear(); _set.Clear(); _n = 0; }

    // ---------------------------------------------------------------- the runs
    async Task Test()
    {
        float secs = _fast ? 2 : _secs; for (int l = 0; l < Levels.All.Length; l++)
        {
            var q = Levels.All[l]; Levels.Apply(q, GetViewport(), _w.Env, _w.Sun, _w); _big.Text = q.Name; _small.Text = ""; Reset(); Fly(0); _w.Draw(1, _cam.Position, 0); await Next(_fast ? 1 : 30); int p0 = Pipes(); Clear(); _run = true; await Until(() => _t >= secs && _ms.Count > 2); _run = false; _res.Add(Sum(q, Pipes() - p0));
        }
    }
    static float Mean(List<float> l) => l.Count == 0 ? 0 : l.Average();
    Result Sum(Level q, int late)
    {
        var s = _ms.OrderByDescending(x => x).ToList(); int k = Math.Max(1, s.Count / 100); var size = (Vector2)DisplayServer.WindowGetSize(); const double M = 1048576;
        return new Result { L = q, Frames = s.Count, Avg = 1000 / Mean(_ms), Low1 = 1000 / s.Take(k).Average(), Worst = s[0], Sim = Mean(_sim), SimMax = _sim.Max(), Cpu = Mean(_cpu), Gpu = Mean(_gpu), Setup = Mean(_set), Vram = (ulong)(Info(RenderingServer.RenderingInfo.VideoMemUsed) / M), Tex = (ulong)(Info(RenderingServer.RenderingInfo.TextureMemUsed) / M), Buf = (ulong)(Info(RenderingServer.RenderingInfo.BufferMemUsed) / M), Draws = Info(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), Prims = Info(RenderingServer.RenderingInfo.TotalPrimitivesInFrame), Late = late, Size = $"{size.X * q.Scale:0} x {size.Y * q.Scale:0}" };
    }
    async Task Switches()
    {
        foreach (int l in new[] { 0, 3, 1, 2, 0 }) { var q = Levels.All[l]; _big.Text = "Switching to " + q.Name; _small.Text = ""; Reset(); _t = 4; Clear(); int p0 = Pipes(); _run = true; await Next(5); Clear(); Levels.Apply(q, GetViewport(), _w.Env, _w.Sun, _w); _n = 4; float end = _t + (_fast ? 0.5f : 2.5f); await Until(() => _t >= end && _ms.Count > 1); _run = false; _switch.Add((q.Name, _ms.Max(), Pipes() - p0)); }
    }

    /// <summary>probe: what each single setting costs at the moment it is changed.</summary>
    async Task Probe()
    {
        var e = _w.Env; var vp = GetViewport(); Levels.Apply(Levels.All[1], vp, e, _w.Sun, _w); Reset(); Cut(4); Fly(4); await Next(6); string Pi() => string.Join("/", new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization }.Select(i => Info(i).ToString()));
        async Task P(string n, Action a) { for (int k = 0; k < 2; k++) { string p0 = Pi(); long t = Stopwatch.GetTimestamp(); a(); await Next(1); await Next(1); double set = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; t = Stopwatch.GetTimestamp(); await Next(1); double f1 = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; t = Stopwatch.GetTimestamp(); await Next(1); double f2 = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; await Next(3); GD.Print($"{n,-22} first two pictures {set,6:0} ms  next pictures {f1,6:0} {f2,6:0}   {p0} -> {Pi()}"); } }
        int lv = 0; await P("nothing", () => { }); for (int k = 0; k < 4; k++) await P("next level", () => { lv = (lv + 1) % 4; Levels.Apply(Levels.All[lv], vp, e, _w.Sun, _w); GD.Print(Levels.All[lv].Name); });
        Levels.Apply(Levels.All[1], vp, e, _w.Sun, _w); await Next(4); bool b = false; await P("nothing", () => { }); await P("scale", () => { b = !b; vp.Scaling3DScale = b ? 0.8f : 0.67f; }); await P("fsr2 / bilinear", () => { b = !b; vp.Scaling3DMode = b ? Viewport.Scaling3DModeEnum.Bilinear : Viewport.Scaling3DModeEnum.Fsr2; }); await P("fxaa", () => { b = !b; vp.ScreenSpaceAA = b ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; });
        await P("shadow size", () => { b = !b; RenderingServer.DirectionalShadowAtlasSetSize(b ? 2048 : 4096, true); }); await P("shadow filter", () => { b = !b; RenderingServer.DirectionalSoftShadowFilterSetQuality(b ? RenderingServer.ShadowQuality.Hard : RenderingServer.ShadowQuality.SoftLow); }); await P("shadow splits", () => { b = !b; _w.Sun.DirectionalShadowMode = b ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits; });
        await P("ssao", () => { b = !b; e.SsaoEnabled = !b; }); await P("ssil", () => { b = !b; e.SsilEnabled = b; }); await P("ssr", () => { b = !b; e.SsrEnabled = b; }); await P("glow", () => { b = !b; e.GlowEnabled = !b; }); await P("volumetric fog", () => { b = !b; e.VolumetricFogEnabled = b; }); await P("ranges", () => { b = !b; if (b) _w.Range(130, 170, 320); else _w.Range(260, 300, 520); });
    }

    // ---------------------------------------------------------------- the report
    void Finish(Stopwatch sw)
    {
        var size = DisplayServer.WindowGetSize(); int hz = (int)DisplayServer.ScreenGetRefreshRate(); string drv = string.Join(" ", OS.GetVideoAdapterDriverInfo()); var b = new StringBuilder(); string N(float v, string f = "0.0") => v.ToString(f, _c);
        b.AppendLine("DEEPMAW speed test 1  (Godot " + Engine.GetVersionInfo()["string"] + ", " + Engine.GetArchitectureName() + ")"); b.AppendLine("Card: " + RenderingServer.GetVideoAdapterName() + " | " + drv + " | " + RenderingServer.GetCurrentRenderingDriverName() + " " + RenderingServer.GetVideoAdapterApiVersion() + " " + RenderingServer.GetCurrentRenderingMethod()); b.AppendLine($"Processor: {OS.GetProcessorName()}, {OS.GetProcessorCount()} threads | {OS.GetDistributionName()} {OS.GetVersion()}"); if (RenderingServer.GetCurrentRenderingMethod() != "forward_plus") b.AppendLine("WARNING: " + NotReal); b.AppendLine($"Window: {size.X} x {size.Y} | monitor {hz} Hz | loading {N((float)_loadS)} s"); b.AppendLine($"Scene: {_w.Plan.Buildings.Count} houses, {_w.Plan.Trees.Count} trees, {World.People} people, {World.Cars} cars ({_w.Crowd.Crushed} stepped on)"); b.AppendLine();
        b.AppendLine("level    drawn at      fps avg  1% low  longest   simulation     drawing CPU  drawing card  video memory  draws  triangles  late shaders"); foreach (var r in _res) b.AppendLine($"{r.L.Name,-8} {r.Size,-12} {N(r.Avg),7} {N(r.Low1),7} {N(r.Worst),6} ms {N(r.Sim, "0.00")} (max {N(r.SimMax)}) {N(r.Cpu + r.Setup, "0.00"),8} ms {N(r.Gpu, "0.00"),9} ms {r.Vram,9} MB {r.Draws,8} {r.Prims / 1e6,8:0.00} M {r.Late,7}"); b.AppendLine();
        b.AppendLine("Switching in play: " + string.Join(", ", _switch.Select(s => $"{s.to} {N(s.worst, "0")} ms"))+ " (longest picture after each switch)" + (_switch.Sum(s => s.late) is int z && z > 0 ? $", {z} late shaders" : "")); b.AppendLine("Finished without a crash."); _text = b.ToString().Replace("\r", ""); GD.Print(_text); string f = Save("result.txt", _text); Hud(false); _big.Text = ""; _small.Text = "";
        // the table on the screen, in words a player understands
        var best = _res.LastOrDefault(r => r.Low1 >= 50) ?? _res.LastOrDefault(r => r.Avg >= 55); var t = new StringBuilder(); t.Append("[table=6][cell][color=#8fa6b0]Level   [/color][/cell][cell][color=#8fa6b0]Average   [/color][/cell][cell][color=#8fa6b0]Slowest 1 %   [/color][/cell][cell][color=#8fa6b0]Longest picture   [/color][/cell][cell][color=#8fa6b0]Graphics card   [/color][/cell][cell][color=#8fa6b0]Video memory[/color][/cell]"); foreach (var r in _res) { string col = r.Low1 >= 55 ? "#8ff0b0" : r.Avg >= 50 ? "#ffe08a" : "#ff9a7a"; t.Append($"[cell][b]{r.L.Name}[/b]   [/cell][cell][color={col}]{N(r.Avg, "0")} fps[/color]   [/cell][cell][color={col}]{N(r.Low1, "0")} fps[/color]   [/cell][cell]{N(r.Worst, "0")} ms   [/cell][cell]{N(r.Gpu)} ms   [/cell][cell]{r.Vram} MB[/cell]"); } t.Append("[/table]");
        _table.Text = t.ToString(); bool real = RenderingServer.GetCurrentRenderingMethod() == "forward_plus"; _end.GetNode<Label>("%Say").Text = (real ? "" : NotReal + "\n") + (best != null ? $"Smooth on this computer: {best.L.Name}." : "This computer does not reach 60 pictures a second here. The numbers show why."); _end.GetNode<Label>("%File").Text = RenderingServer.GetVideoAdapterName() + "   " + size.X + " x " + size.Y + "\nSaved as " + f; _end.Show(); _run = false; Levels.Apply((best ?? _res[0]).L, GetViewport(), _w.Env, _w.Sun, _w); Reset(); Cut(17); for (int i = 0; i < 200; i++) _w.Giant.Walk(1 / 60f); Fly(17.5f); if (_shots != null) CallDeferred(nameof(EndShot));
    }
    async void EndShot() { await Next(3); await Shot("end"); GetTree().Quit(0); }
    static string Save(string name, string text)
    {
        foreach (var dir in new[] { OS.HasFeature("editor") ? null : OS.GetExecutablePath().GetBaseDir(), OS.GetUserDataDir() }) { if (dir == null) continue; try { string f = System.IO.Path.Combine(dir, "DEEPMAW speed test " + name); System.IO.File.WriteAllText(f, text); return f; } catch (Exception) { /* a folder that may not be written: the next one */ } } return "(could not be saved)";
    }
    async Task Shot(string n) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); System.IO.Directory.CreateDirectory(_shots); GetViewport().GetTexture().GetImage().SaveJpg(System.IO.Path.Combine(_shots, n + ".jpg"), 0.9f); GD.Print("shot ", n); }
    async Task Shots()
    {
        string only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("only="))?[5..]; string at = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("at="))?[3..]; foreach (var q in Levels.All) { if (only != null && !q.Name.Equals(only, StringComparison.OrdinalIgnoreCase)) continue; _big.Text = q.Name; Levels.Apply(q, GetViewport(), _w.Env, _w.Sun, _w); foreach (var ts in (at ?? "3,9,12.5,14,19").Split(',')) { float t = float.Parse(ts, _c); Reset(); _w.Giant.Roar = t is > 2.5f and < 5.5f ? 1 : 0; Cut(t); int n = (int)((t - Cuts[_shot]) * 60); for (int i = 0; i < n; i++) { var g = _w.Giant; g.Walk(1 / 60f); var c = _w.Crowd; c.GiantX = g.Position.X; c.GiantZ = g.Position.Z; for (int k = 0; k < 2; k++) { c.FootX[k] = g.Foot[k].X; c.FootZ[k] = g.Foot[k].Z; c.FootDown[k] = g.Down[k]; } c.Step(); } _w.Shake = 0; Fly(t); _w.Draw(1, _cam.Position, 0); await Next(q.Up == Viewport.Scaling3DModeEnum.Fsr2 ? 8 : 2); await Shot(q.Name.ToLower() + "_" + ts); } } if (OS.GetCmdlineUserArgs().Contains("stop")) { GetTree().Quit(); await Next(100000); }
    }

    // ---------------------------------------------------------------- what is written on the picture
    void Ui()
    {
        var ui = new CanvasLayer(); AddChild(ui); Label L(Control into, string text, int size, Color col) { var l = new Label { Text = text }; l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", col); l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f)); l.AddThemeConstantOverride("shadow_offset_y", 2); into.AddChild(l); return l; }
        var cream = new Color(0.925f, 0.898f, 0.827f); var dim = new Color(0.72f, 0.75f, 0.74f); var top = new VBoxContainer { Position = new(34, 24) }; ui.AddChild(top); _big = L(top, "", 46, cream); _small = L(top, "", 21, cream); _warn = L(top, "", 21, new Color(1, 0.62f, 0.4f));
        _load = new ColorRect { Color = new Color(0.008f, 0.03f, 0.05f) }; _load.SetAnchorsPreset(Control.LayoutPreset.FullRect); ui.AddChild(_load); var mid = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new(560, 0) }; var cc = new CenterContainer(); cc.SetAnchorsPreset(Control.LayoutPreset.FullRect); _load.AddChild(cc); cc.AddChild(mid); mid.AddThemeConstantOverride("separation", 16);
        L(mid, "DEEPMAW", 74, cream).HorizontalAlignment = HorizontalAlignment.Center; L(mid, "Speed test. It runs by itself for about two minutes.\nPlease leave the mouse and the keyboard alone until the table appears.", 19, dim).HorizontalAlignment = HorizontalAlignment.Center; _bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new(560, 8) }; _bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color(0.34f, 0.89f, 1) }); _bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.1f) }); mid.AddChild(_bar);
        _end = new CenterContainer { Visible = false }; _end.SetAnchorsPreset(Control.LayoutPreset.FullRect); ui.AddChild(_end); var card = new PanelContainer(); card.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.01f, 0.035f, 0.05f, 0.88f), ContentMarginLeft = 44, ContentMarginRight = 44, ContentMarginTop = 30, ContentMarginBottom = 34, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6 }); _end.AddChild(card); var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 18); card.AddChild(v);
        L(v, "SPEED TEST", 40, cream); var say = L(v, "", 23, cream); say.Name = "Say"; _table = new RichTextLabel { BbcodeEnabled = true, FitContent = true, AutowrapMode = TextServer.AutowrapMode.Off, ScrollActive = false }; foreach (var k in new[] { "normal_font_size", "bold_font_size" }) _table.AddThemeFontSizeOverride(k, 21); _table.AddThemeConstantOverride("table_v_separation", 9); v.AddChild(_table); var file = L(v, "", 15, dim); file.Name = "File"; foreach (var n in new Node[] { say, file }) { n.Owner = _end; n.UniqueNameInOwner = true; }
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 14); v.AddChild(row); Button B(string t, Action a, bool first) { var b = new Button { Text = t, CustomMinimumSize = new(190, 50) }; b.AddThemeFontSizeOverride("font_size", 19); foreach (var (st, al) in new[] { ("normal", first ? 0.92f : 0.1f), ("hover", first ? 1f : 0.2f), ("pressed", 0.7f), ("focus", 0f) }) b.AddThemeStyleboxOverride(st, new StyleBoxFlat { BgColor = new Color(cream, al), CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4 }); foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, first ? new Color(0.02f, 0.06f, 0.08f) : cream); b.Pressed += a; row.AddChild(b); return b; }
        Button copy = null; copy = B("Copy the result", () => { DisplayServer.ClipboardSet(_text); copy.Text = "Copied"; }, true); B("Run again", async () => { _end.Hide(); _res.Clear(); _switch.Clear(); Hud(true); await Test(); await Switches(); Finish(null); }, false); B("Quit", () => GetTree().Quit(), false);
    }
    void Hud(bool on) { _big.GetParent<Control>().Visible = on; }
    public override void _UnhandledKeyInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit(); }
}
