using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.Linq;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>A check of the way up: -- --strip=folder [--at=60,120,...] --bot --r=26. The bot eats its way to each height (metres) and a picture is taken; round 276 m, where the web changes worlds, twelve
/// pictures in a row are compared with each other. Prints how long the rules and the island view took at most in one picture.</summary>
public partial class Strip : Node
{
    readonly Main main; readonly string dir; readonly float[] at; int i, settle; Image last; readonly List<string> row = new(); int across = -1; double worstWork; float worstAt;
    public Strip() { }
    public Strip(Main m, string d) { main = m; dir = d; at = (Main.Arg("at") ?? "80,140,200,270,300,420,800,1500").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); ProcessPriority = -5; Directory(); }
    /* the camera looks back to the first island, so that the old city can be seen getting small */
    void Directory() => System.IO.Directory.CreateDirectory(dir);
    float[] frames = Main.Arg("frames")?.Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); int fi, fn; long before; readonly List<(double ms, int left)> times = new();
    float Height => main.Player.R * Growth.ModelHeight; bool busy;
    /// <summary>Main tells it how long the work of a picture took (rules and island view, without drawing).</summary>
    int steps; public void Work(double ms) { if (++steps > 120 && ms > worstWork) { worstWork = ms; worstAt = Height; } }
    public override void _Process(double delta)
    {
        if (busy) return; if (settle > 0) { if (GetViewport().GetCamera3D() is ChaseCamera c && across is not (>= 0 and < 12)) { c.Yaw = MathF.Atan2(-main.Player.X, -main.Player.Z) + 0.22f; c.Pitch = 0.3f; } settle--; if (settle == 0) Take(); return; }
        if (frames != null && i >= at.Length)   // --frames=520,3000: from each height on, sixty pictures as in play, the whole time of each
        {
            if (fi >= frames.Length) { frames = null; return; } long now = Stopwatch.GetTimestamp(); if (fn == 0) { main.Ahead(() => Height >= frames[fi]); fn = 1; times.Clear(); before = Stopwatch.GetTimestamp(); return; }
            if (fn > 8) { times.Add((Stopwatch.GetElapsedTime(before, now).TotalMilliseconds, main.Isles.Left)); } before = now; if (++fn < 68) return; var s = times.Select(x => x.ms).OrderBy(x => x).ToArray(); var busyOnes = times.Where(x => x.left > 0).Select(x => x.ms).DefaultIfEmpty(0).ToArray(); var calm = times.Where(x => x.left <= 0).Select(x => x.ms).DefaultIfEmpty(0).ToArray();
            GD.Print($"FRAMES from {frames[fi]:F0} m: whole picture median {s[s.Length / 2]:F0} ms, longest {s[^1]:F0} ms; while the next sea was being made {busyOnes.Length} pictures, longest {busyOnes.Max():F0} ms, of it at most {main.Isles.MostMs:F1} ms for making it; {calm.Length} other pictures, longest {calm.Max():F0} ms; left to do {times[0].left} -> {times[^1].left}"); fn = 0; fi++; return;
        }
        if (jump != null) { if (!main.Loading) Jump(); return; }
        if (i >= at.Length) { GD.Print($"WORK most in one step (the first 120 left out: they are compiled then) {worstWork:F1} ms at {worstAt:F0} m"); QuitGuard.Now(GetTree()); return; }
        if (across < 0 && at[i] > 276) { main.Ahead(() => Height >= 274.2f); across = 0; last = null; settle = 14; return; }
        if (across is >= 0 and < 12) { settle = 1; return; }
        if (across == 12) { across = 13; GD.Print("ACROSS " + string.Join(" | ", row)); }
        main.Ahead(() => Height >= at[i]); settle = 14;
    }
    /* --jump=300,2000,2e5,star: no way up is played, the hero simply has that R; "star" and "star:3" are the end of the cosmos, so many seconds of it. All pictures in one start. --yaw=, --pitch= turn the lens */
    readonly string[] jump = Main.Arg("jump")?.Split(','); int ji; float jt = -1; string now; readonly List<double> took = new();
    void Jump()
    {
        if (jt >= 0) { took.Add(Stopwatch.GetElapsedTime(before).TotalMilliseconds); before = Stopwatch.GetTimestamp(); var c = (ChaseCamera)GetViewport().GetCamera3D(); if (!now.StartsWith("star")) { c.Yaw = Main.ArgF("yaw", 0.6f); c.Pitch = Main.ArgF("pitch", 0.3f); } if (jt-- == 0) Shot(); return; }
        if (ji >= jump.Length) { QuitGuard.Now(GetTree()); return; }
        now = jump[ji++]; var w = main.World; var m = main.Player;
        if (now.StartsWith("star")) { var sk = w.Isles.Skies; if (w.Match?.Finale == null) { int n = 0; foreach (var o in sk.Orbs) if (n++ % 20 != 0) w.Food.Remove(o.Food); main.Ahead(() => w.Match?.Finale != null || w.Time > 600); } float to = w.Time + (now.Contains(':') ? float.Parse(now[5..], CultureInfo.InvariantCulture) : 1); main.Ahead(() => w.Time >= to); jt = 6; return; }
        if (now.StartsWith("p:")) { var q = now[2..].Split('/'); m.X = m.PrevX = float.Parse(q[0], CultureInfo.InvariantCulture); m.Z = m.PrevZ = float.Parse(q[1], CultureInfo.InvariantCulture); m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); jt = 0; return; }   /* "p:3/-60": there */
        if (now.StartsWith("t:")) { float s = float.Parse(now[2..], CultureInfo.InvariantCulture); main.Ahead(() => w.Time >= s - 1); jt = 45; return; }   /* "t:200": the second 200 of the match, for weather that moves */
        if (now.StartsWith("deep"))   /* "deep:80" metres under water, off the coast */
        {
            float d = float.Parse(now[5..], CultureInfo.InvariantCulture), x = 600; while (x < 9000 && w.Island.HeightAt(x, 0) > -d - 2.5f * m.R) x += 50; m.X = m.PrevX = x; m.Z = m.PrevZ = 0; for (int i = 0; i < 90; i++) { m.Y = m.PrevY = -d; m.Vy = 0; m.In = default; m.In.MoveX = 1; m.In.Down = true; int left = 1; main.Ahead(() => left-- <= 0); } GD.Print($"JUMP bed there {w.Island.HeightAt(m.X, m.Z):F0}, hero at {m.Y:F0}"); jt = 6; return;
        }
        m.R = m.PrevR = m.PeakR = float.Parse(now, CultureInfo.InvariantCulture); m.Mass = Growth.MassOf(m.R); m.Form = Growth.Form(m.R); float till = w.Time + 0.4f; main.Ahead(() => w.Time >= till); jt = 9;
    }
    async void Shot()
    {
        busy = true; var ms = took.Skip(took.Count / 2).OrderBy(x => x).ToArray(); took.Clear(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{now.Replace(':', '_').Replace('/', '_')}.png"); GD.Print($"JUMP {now}: {(ms.Length > 0 ? ms[ms.Length / 2] : 0):F0} ms a picture, R {main.Player.R:G4}, eye {GetViewport().GetCamera3D().GlobalPosition.Y / 1000:F1} km, draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}"); busy = false;
    }
    async void Take()
    {
        busy = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); var m = main.Player; float arm = (GetViewport().GetCamera3D().GlobalPosition - new Vector3(m.X, m.Y + 1.35f * m.R, m.Z)).Length() / m.R;
        if (across is >= 0 and < 12) { var small = (Image)im.Duplicate(); small.Resize(160, 90, Image.Interpolation.Bilinear); float diff = 0; if (last != null) { var a = small.GetData(); var b = last.GetData(); int n = Math.Min(a.Length, b.Length); for (int k = 0; k < n; k++) diff += Math.Abs(a[k] - b[k]); diff /= n; } last = small; row.Add($"{Height:F2} m diff {diff:F2} camera {arm:F3} R speed {m.Speed:F0} draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); across++; }
        else { im.SavePng($"{dir}/{i}_{at[i]:F0}m.png"); GD.Print($"STRIP {at[i]:F0} m at {main.World.Time:F0} s, camera {arm:F3} R, home there {main.World.Isles.HomeThere}, draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB"); i++; }
        busy = false;
    }
}
