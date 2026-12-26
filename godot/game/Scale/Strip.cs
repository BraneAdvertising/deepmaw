using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.Linq;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>A check of the way up: -- --strip=folder [--at=60,120,...] --bot --r=26. The bot eats its way to each height (metres) and a picture is taken; round 276 m, where the web changes worlds, twelve
/// pictures in a row are compared with each other. Prints how long the rules and the island view took at most in one picture.</summary>
public partial class Strip : Node
{
    int looked; float cityX, cityZ;
    readonly Main main; readonly string dir; readonly float[] at; int i, settle; Image last; readonly List<string> row = new(); int across = -1; double worstWork; float worstAt;
    int patience = 150; float arm0;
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
        if (busy) return; if (settle > 0) { if (GetViewport().GetCamera3D() is ChaseCamera c && across is not (>= 0 and < 12)) { c.Yaw = MathF.Atan2(-main.Player.X, -main.Player.Z) + 0.22f; c.Pitch = 0.3f; } if (settle == 1 && main.Player.R > 4e4f && main.Isles.Left > 0) return; /* the last sea is made a little in every picture: before it stands there the picture shows less than play does */ if (settle == 1 && GetViewport().GetCamera3D() is { } eye && patience-- > 0) { var h = main.Player; float a = (eye.GlobalPosition - new Vector3(h.X, h.Y, h.Z)).Length() / h.R; bool still = MathF.Abs(a - arm0) < 0.002f * a; arm0 = a; if (!still) return; } /* the growth of the leap up to here is new to the camera: it draws back first */ settle--; if (settle == 0) { patience = 150; Take(); } return; }
        if (frames != null && i >= at.Length)   // --frames=520,3000: from each height on, sixty pictures as in play, the whole time of each
        {
            if (fi >= frames.Length) { frames = null; return; } long now = Stopwatch.GetTimestamp(); if (fn == 0) { main.Ahead(() => Height >= frames[fi]); fn = 1; times.Clear(); before = Stopwatch.GetTimestamp(); return; }
            if (fn > 8) { times.Add((Stopwatch.GetElapsedTime(before, now).TotalMilliseconds, main.Isles.Left)); } before = now; if (++fn < 68) return; var s = times.Select(x => x.ms).OrderBy(x => x).ToArray(); var busyOnes = times.Where(x => x.left > 0).Select(x => x.ms).DefaultIfEmpty(0).ToArray(); var calm = times.Where(x => x.left <= 0).Select(x => x.ms).DefaultIfEmpty(0).ToArray();
            GD.Print($"FRAMES from {frames[fi]:F0} m: whole picture median {s[s.Length / 2]:F0} ms, longest {s[^1]:F0} ms; while the next sea was being made {busyOnes.Length} pictures, longest {busyOnes.Max():F0} ms, of it at most {main.Isles.MostMs:F1} ms for making it; {calm.Length} other pictures, longest {calm.Max():F0} ms; left to do {times[0].left} -> {times[^1].left}"); fn = 0; fi++; return;
        }
        if (jump != null) { if (!main.Loading) { if (keyAt >= 0) Keys((float)delta); else Jump(); } return; }
        if (i >= at.Length) { GD.Print($"WORK most in one step (the first 120 left out: they are compiled then) {worstWork:F1} ms at {worstAt:F0} m; longest repainting of a bitten land {main.Isles.Bitten?.Longest:F1} ms"); QuitGuard.Now(GetTree()); return; }
        if (across < 0 && at[i] > 276) { main.Ahead(() => Height >= 274.2f); across = 0; last = null; settle = 14; return; }
        if (across is >= 0 and < 12) { settle = 1; return; }
        if (across == 12) { across = 13; GD.Print("ACROSS " + string.Join(" | ", row)); }
        main.Ahead(() => Height >= at[i]); settle = 14;
    }
    /* --jump=300,2000,2e5,star: no way up is played, the hero simply has that R; "star" and "star:3" are the end of the cosmos, so many seconds of it. All pictures in one start. --yaw=, --pitch= turn the lens */
    readonly string[] jump = Main.Arg("jump")?.Split(','); int ji; float jt = -1; string now; readonly List<double> took = new();
    int landT = -1, landN; float landArm;
    void Jump()
    {
        if (landT >= 0 && Main.Arg("film") != null) { Film(); return; }
        if (landT >= 0)   /* --land: the hero is set down on a continent and bites on, picture by picture; once the last sea and the camera are ready, three pictures */
        {
            var c = (ChaseCamera)GetViewport().GetCamera3D(); var h = main.Player; c.Yaw = h.Yaw + Main.ArgF("yaw", 0.6f); c.Pitch = Main.ArgF("pitch", 0.3f); float arm = (c.GlobalPosition - new Vector3(h.X, h.Y, h.Z)).Length() / h.R; bool still = MathF.Abs(arm - landArm) < 0.01f * arm; landArm = arm; landT++;
            if (landN == 0) { if (main.Isles.Left > 0 || !still || landT < 40) { if (landT < 900) return; } Put(); landN = 1; landT = 1; return; }
            if (landT < 24 + 5 * landN) return; string was = now; now = $"{float.Parse(was, CultureInfo.InvariantCulture):0}_{landN}"; Shot(); now = was; if (++landN > 3) { landT = -1; landN = 0; } return;
        }
        if (jt >= 0) { took.Add(Stopwatch.GetElapsedTime(before).TotalMilliseconds); before = Stopwatch.GetTimestamp(); var c = (ChaseCamera)GetViewport().GetCamera3D(); if (!now.StartsWith("star")) { c.Yaw = Main.ArgF("yaw", 0.6f); if (Main.Arg("look") == "chain" && main.World.Isles?.Herds is { Chain.Count: > 2 } hc) { var P = main.Player; var i0 = main.World.Isles.Islets[hc.Chain[0]]; var i2 = main.World.Isles.Islets[hc.Chain[2]]; if (looked++ == 0) { float l = MathF.Sqrt(i0.X * i0.X + i0.Z * i0.Z), k = 1 - 1500 / l; P.X = P.PrevX = i0.X * k; P.Z = P.PrevZ = i0.Z * k; } c.Yaw = MathF.Atan2(i2.X - P.X, i2.Z - P.Z); } if (Main.Arg("look") == "ice" && looked++ == 0) { main.Player.X = main.Player.PrevX = Main.ArgF("at_x", -40e3f); main.Player.Z = main.Player.PrevZ = Main.ArgF("at_z", -215e3f); } if (Main.Arg("look") == "city" && main.World.Isles is { } hl) { /* before a city of the next sea that lies near its coast, inland beyond it */ var P = main.Player; if (looked++ == 0) { float bd = 1e30f; foreach (var o in hl.All) if (o.Unit is > 2 and < 100 && o.R0 > 20000) foreach (int k in o.Patches) { var q = hl.Patches[k]; float inl = o.Inland(q.X - o.X, q.Z - o.Z), d = inl + 0.02f * MathF.Sqrt(q.X * q.X + q.Z * q.Z); if (q.City && d < bd) { bd = d; cityX = q.X; cityZ = q.Z; float l = MathF.Sqrt((q.X - o.X) * (q.X - o.X) + (q.Z - o.Z) * (q.Z - o.Z)) + 1; float nr = Main.ArgF("near", 5) * P.R; P.X = q.X + (q.X - o.X) / l * nr; P.Z = q.Z + (q.Z - o.Z) / l * nr; } } P.PrevX = P.X; P.PrevZ = P.Z; } c.Yaw = MathF.Atan2(cityX - P.X, cityZ - P.Z); } if (Main.Arg("look") == "storm" && main.World.Isles?.Herds is { } hs) { /* at the nearest cyclone */ var P = main.Player; float bd = 1e30f; foreach (var q in hs.Storms) { var (sx, sz) = q.At(main.World.Time); float dx = sx - P.X, dz = sz - P.Z; if (main.World.Isles.There(q.Food) && dx * dx + dz * dz < bd) { bd = dx * dx + dz * dz; c.Yaw = MathF.Atan2(dx, dz); } } if (Main.ArgF("near", 0) is > 0 and var nr) { /* it stands before the hero all the time, of a size he cannot swallow yet */ foreach (var q in hs.Storms) { var (sx, sz) = q.At(main.World.Time); if (main.World.Isles.There(q.Food) && q.Size > 1.5f * P.R) { P.X = P.PrevX = sx - nr * q.Size; P.Z = P.PrevZ = sz; c.Yaw = MathF.PI / 2; break; } } } if (looked++ % 40 == 0) GD.Print($"STORM {MathF.Sqrt(bd) / 1000:F0} km off, R {P.R:F0}"); } c.Pitch = Main.ArgF("pitch", 0.3f); if (Main.Arg("to") == "earth" && Ball.Top is { } top) { var h = main.Player; c.Yaw = MathF.Atan2(top.X - h.X, top.Y - h.Z) + Main.ArgF("aside", 0.35f); } } if (jt == 1 && (main.Player.R > 230 && main.Isles.Left != 0 || !Still() && patience-- > 0)) return; if (jt-- == 0) Shot(); return; }
        if (Main.Arg("run") != null && Main.Arg("press") == null) main.Drive = () => { var h = main.Player; bool dives = now != null && now.StartsWith("deep"); h.In = default; float go = dives || jt < 14 ? 0.7f : 0; /* the eye has to come up with it first */ h.In.MoveX = h.In.MoveZ = go; h.In.Run = go > 0; h.In.Down = dives; };   /* --run=1 without --press: at full thrust in every picture */
        if (ji >= jump.Length) { QuitGuard.Now(GetTree()); return; }
        now = jump[ji++]; var w = main.World; var m = main.Player;
        if (now.StartsWith("star")) { var sk = w.Isles.Skies; if (w.Match?.Finale == null) { int n = 0; foreach (var o in sk.Orbs) if (n++ % 20 != 0) w.Food.Remove(o.Food); main.Ahead(() => w.Match?.Finale != null || w.Time > 600); } float to = w.Time + (now.Contains(':') ? float.Parse(now[5..], CultureInfo.InvariantCulture) : 1); main.Ahead(() => w.Time >= to); jt = 6; return; }
        if (now.StartsWith("hide:"))   /* "hide:block": whatever is drawn by a shader or is of a class of that name goes, until the next one: who draws this? */
        {
            foreach (var q in hid) if (IsInstanceValid(q)) q.Visible = true; hid.Clear(); void Go(Node n) { if (n is GeometryInstance3D { Visible: true } g) { var m = g is MeshInstance3D a ? a.Mesh : (g as MultiMeshInstance3D)?.Multimesh?.Mesh; var sh = ((g.MaterialOverride ?? (m is { } && m.GetSurfaceCount() > 0 ? m.SurfaceGetMaterial(0) : null)) as ShaderMaterial)?.Shader?.ResourcePath ?? ""; if (sh.GetFile().StartsWith(now[5..]) || g.GetType().Name.StartsWith(now[5..]) || (g.GetParent()?.GetType().Name ?? "").StartsWith(now[5..])) { g.Visible = false; hid.Add(g); } } foreach (var c in n.GetChildren()) Go(c); }
            Go(GetTree().Root); GD.Print($"HID {hid.Count} for {now}"); jt = 2; patience = 0; return;
        }
        if (now.StartsWith("p:")) { var q = now[2..].Split('/'); m.X = m.PrevX = float.Parse(q[0], CultureInfo.InvariantCulture); m.Z = m.PrevZ = float.Parse(q[1], CultureInfo.InvariantCulture); m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); jt = 0; return; }   /* "p:3/-60": there */
        if (now.StartsWith("t:")) { float s = float.Parse(now[2..], CultureInfo.InvariantCulture); main.Ahead(() => w.Time >= s - 1); jt = 45; return; }   /* "t:200": the second 200 of the match, for weather that moves */
        if (now.StartsWith("deep"))   /* "deep:80" metres under water, off the coast */
        {
            float d = float.Parse(now[5..], CultureInfo.InvariantCulture), x = 600; while (x < 9000 && w.Island.HeightAt(x, 0) > -d - 2.5f * m.R) x += 50; m.X = m.PrevX = x; m.Z = m.PrevZ = 0; for (int i = 0; i < 90; i++) { m.Y = m.PrevY = -d; m.Vy = 0; m.In = default; m.In.MoveX = 1; m.In.Down = true; int left = 1; main.Ahead(() => left-- <= 0); } GD.Print($"JUMP bed there {w.Island.HeightAt(m.X, m.Z):F0}, hero at {m.Y:F0}"); jt = 6; return;
        }
        m.R = m.PrevR = m.PeakR = float.Parse(now, CultureInfo.InvariantCulture); m.Mass = Growth.MassOf(m.R); m.Form = Growth.Form(m.R); float till = w.Time + 0.4f; if (Main.Arg("land") != null) { m.GrowthMul = 0; Put(); landT = landN = 0; return; } main.Ahead(() => w.Time >= till); jt = 40; patience = 60; /* until the last sea stands and the eye has drawn back */
    }
    /* --press (with --fixed-fps 15 before the --, the pace of the rules here): after each picture every key is held for four seconds and let go for two, and how far the eye moves against the hero from picture to picture is told, in R */
    int keyAt = -1, keyFor; bool wet; Vector3 eyeWas; float jolt, high, low; string joltAt = ""; static readonly string[] KeyNames = { "dive", "jump", "dash", "stomp", "sweep", "ray", "atomic", "nothing" };
    void Keys(float dt)
    {
        var m = main.Player; var cam = GetViewport().GetCamera3D(); int key = keyAt, n = keyFor++; main.Drive = () => { m.In = default; m.In.MoveX = 0.7f; m.In.MoveZ = 0.7f; m.In.Run = Main.Arg("run") != null; bool now = n is >= 0 and < 60, first = n == 1; m.In.Down = key == 0 && now; m.In.Jump = key == 1 && now; m.In.Dash = key == 2 && first; m.In.Stomp = key == 3 && first; m.In.Sweep = key == 4 && first; m.In.Breath = key == 5 && now; m.In.Atomic = key == 6 && first; };
        for (int p = 0; p < 5; p++) m.Powers.SetLevel((Power)p, 3); var eye = (cam.GlobalPosition - new Vector3(m.X, m.Y, m.Z)) / m.R; if (n > 1) { float d = eye.DistanceTo(eyeWas); if (d > jolt) { jolt = d; joltAt = $"picture {n}"; } if (UnderWater.Deep >= 0 || Ball.Space < 0.99f) wet = true; high = MathF.Max(high, m.Y / m.R); low = MathF.Min(low, m.Y / m.R); } eyeWas = eye;
        if (n == 45) GetViewport().GetTexture().GetImage().SavePng($"{dir}/{now}_{KeyNames[key]}.png"); if (n < 90) return;
        GD.Print($"JUMP key {KeyNames[key]} at {now}: the eye moves at most {jolt:F3} R in a picture ({joltAt}), hero from {low:F2} to {high:F2} R, water or air {(wet ? "SEEN" : "none")}"); keyFor = 0; wet = false; jolt = high = low = 0; if (++keyAt == KeyNames.Length) { keyAt = -1; main.Drive = null; }
    }
    readonly List<Node3D> hid = new();
    void Put() { var w = main.World; var m = main.Player; var o = w.Isles.All.FindAll(q => q.Bites != null)[ji % 4]; float a = landN + ji; m.X = m.PrevX = o.X + 0.35f * o.R0 * MathF.Cos(a); m.Z = m.PrevZ = o.Z + 0.35f * o.R0 * MathF.Sin(a); m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); }
    bool Still() { var h = main.Player; float a = (GetViewport().GetCamera3D().GlobalPosition - new Vector3(h.X, h.Y, h.Z)).Length() / h.R; bool still = MathF.Abs(a - arm0) < 0.02f * a; arm0 = a; return still; }
    /* --film=12 with --land: the camera of play; the hero comes out of the sea to a coast and bites; that many pictures round the first bite, two steps of 1/15 s apart (--apart=), the first three from before it */
    readonly List<Image> reel = new(); int since = -1, had, pieces; Bites near; float headX, headZ;
    async void Film()
    {
        var h = main.Player; var w = main.World; landT++; if (near == null) { var all = w.Isles.All.FindAll(q => q.Bites != null); near = all[(int)Main.ArgF("which", 0)].Bites; var o = near.Land; float a = Main.ArgF("from", 3.14f), d = 0; while (o.Inland(MathF.Cos(a) * d, MathF.Sin(a) * d) > 0) d += 5000; d += 4.5f * h.R; h.X = h.PrevX = o.X + MathF.Cos(a) * d; h.Z = h.PrevZ = o.Z + MathF.Sin(a) * d; headX = -MathF.Cos(a); headZ = -MathF.Sin(a); h.Yaw = h.PrevYaw = MathF.Atan2(headX, headZ); had = near.Left; main.Drive = () => { h.In = default; h.Vx = h.Vz = 0; }; }
        var c = (ChaseCamera)GetViewport().GetCamera3D(); if (landN == 0 || Main.Arg("yaw") != null) { c.Yaw = h.Yaw + Main.ArgF("yaw", 0.5f); c.Pitch = Main.ArgF("pitch", 0.4f); } if (landN == 0) { if (main.Isles.Left > 0 || landT < 60) return; landN = 1; had = h.Meals; pieces = near.Left; main.Drive = () => { h.In = default; h.In.MoveX = headX; h.In.MoveZ = headZ; }; }
        busy = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); busy = false; int apart = (int)Main.ArgF("apart", 2), many = (int)Main.ArgF("film", 12); reel.Add(im); if (since < 0) { if (reel.Count > 3 * apart + 1) reel.RemoveAt(0); foreach (var o in w.Monsters) if (o != h) { o.X = o.PrevX = h.X - 9e6f * headX; o.Z = o.PrevZ = h.Z - 9e6f * headZ; } if (h.Meals != had && h.Ate.Food >= 0 && h.Ate.Food < w.Food.Count && Bites.Is(w.Food.Kind[h.Ate.Food])) since = 0; else if (landT > 900) { GD.Print("FILM no bite"); QuitGuard.Now(GetTree()); } return; }
        if (++since < (many - 3) * apart) return; for (int k = 0, n = 0; k < reel.Count && n < many; k += apart, n++) reel[k].SavePng($"{dir}/{n:00}.png"); GD.Print($"FILM {many} pictures, {pieces - near.Left} pieces, R {h.R:F0}"); busy = true; QuitGuard.Now(GetTree());
    }
    async void Shot()
    {
        busy = true; if (Main.Arg("what") != null) What(); var ms = took.Skip(took.Count / 2).OrderBy(x => x).ToArray(); took.Clear(); string name = now; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name.Replace(':', '_').Replace('/', '_')}.png"); if (Main.Arg("press") is { } late) { keyAt = 0; keyFor = late == "late" ? -90 : 0; /* late: first a way off from the Earth */ } GD.Print($"JUMP {name}: {(ms.Length > 0 ? ms[ms.Length / 2] : 0):F0} ms a picture, R {main.Player.R:G4}, eye {GetViewport().GetCamera3D().GlobalPosition.Y / 1000:F1} km, draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}"); busy = false;
    }
    /* --what: which nodes the triangles of the picture belong to (finest mesh, the engine may take a rougher one), thousands, by shader */
    void What()
    {
        GD.Print($"DRAWN {main.Isles.Drawn}, level {Quality.Now.Id}, lod {GetViewport().MeshLodThreshold}"); var sum = new Dictionary<string, (long t, int n)>(); void Go(Node n) { if (n is Node3D { Visible: false }) return; Mesh m = null; int many = 1; if (n is MeshInstance3D a) m = a.Mesh; else if (n is MultiMeshInstance3D { Multimesh: { } mm }) { m = mm.Mesh; many = mm.VisibleInstanceCount < 0 ? mm.InstanceCount : mm.VisibleInstanceCount; }
            if (m is PrimitiveMesh pm) { long t = pm.GetFaces().Length / 3; string k = $"{pm.GetType().Name} {n.GetParent()?.GetType().Name}"; sum.TryGetValue(k, out var o); sum[k] = (o.t + t * many, o.n + 1); } if (m is ArrayMesh am) { long t = 0; string sh = "?"; for (int i = 0; i < am.GetSurfaceCount(); i++) { int q = am.SurfaceGetArrayIndexLen(i); t += (q > 0 ? q : am.SurfaceGetArrayLen(i)) / 3; if ((((GeometryInstance3D)n).MaterialOverride ?? am.SurfaceGetMaterial(i)) is ShaderMaterial { Shader: { } s }) sh = s.ResourcePath.GetFile(); } string k = $"{sh} {n.GetType().Name}"; sum.TryGetValue(k, out var o); sum[k] = (o.t + t * many, o.n + 1); } foreach (var c in n.GetChildren()) Go(c); }
        Go(GetTree().Root); GD.Print("WHAT " + string.Join(", ", sum.OrderByDescending(x => x.Value.t).Take(40).Select(x => $"{x.Key} {x.Value.t / 1000}k in {x.Value.n}")));
    }
    async void Take()
    {
        busy = true; if (Main.Arg("what") != null) What(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); var m = main.Player; float arm = (GetViewport().GetCamera3D().GlobalPosition - new Vector3(m.X, m.Y + 1.35f * m.R, m.Z)).Length() / m.R;
        if (across is >= 0 and < 12) { var small = (Image)im.Duplicate(); small.Resize(160, 90, Image.Interpolation.Bilinear); float diff = 0; if (last != null) { var a = small.GetData(); var b = last.GetData(); int n = Math.Min(a.Length, b.Length); for (int k = 0; k < n; k++) diff += Math.Abs(a[k] - b[k]); diff /= n; } last = small; row.Add($"{Height:F2} m diff {diff:F2} camera {arm:F3} R speed {m.Speed:F0} draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); across++; }
        else { im.SavePng($"{dir}/{i}_{at[i]:F0}m.png"); GD.Print($"STRIP {at[i]:F0} m at {main.World.Time:F0} s, camera {arm:F3} R, home there {main.World.Isles.HomeThere}, draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB"); i++; }
        busy = false;
    }
}
