using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using System.Text; using System.Text.Json; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body;
/// <summary>Houses break where the visible body touches them: the real mesh in the pose that is shown, against the first room that goes (FEEDBACK36, point 8).</summary>
static class Touch
{
    /// <summary>The finest mesh as it is shown, with its bones: read from the .glb without the engine.</summary>
    public sealed class Skin
    {
        public Rig Rig; public Vector3[] At; public byte[] Bone; public float[] Share; public Vector3[] Out; Vector3[] rest;
        public Skin(string file, Species s)
        {
            byte[] b = File.ReadAllBytes(file); int n = BitConverter.ToInt32(b, 12), bin = 28 + n; using var j = JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, n)); var root = j.RootElement; var nodes = root.GetProperty("nodes").EnumerateArray().ToArray(); var up = new Dictionary<int, int>();
            for (int i = 0; i < nodes.Length; i++) if (nodes[i].TryGetProperty("children", out var c)) foreach (var k in c.EnumerateArray()) up[k.GetInt32()] = i;
            Vector3 At0(int i) => nodes[i].TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : default; string Name(int i) => nodes[i].GetProperty("name").GetString(); int Depth(int i) => up.TryGetValue(i, out int p) ? 1 + Depth(p) : 0;
            var skin = root.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(e => e.GetInt32()).ToList(); var joints = skin.OrderBy(Depth).ToList(); int mouth = Array.FindIndex(nodes, e => e.TryGetProperty("name", out var q) && q.GetString() == "anchor_mouth");
            Rig = new Rig(joints.Select(Name).ToArray(), joints.Select(i => up.TryGetValue(i, out int p) ? joints.IndexOf(p) : -1).ToArray(), joints.Select(At0).ToArray(), At0(mouth), s); rest = Rig.At;
            var acc = root.GetProperty("accessors"); var views = root.GetProperty("bufferViews"); int Start(int a) { var x = acc[a]; var v = views[x.GetProperty("bufferView").GetInt32()]; return bin + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (x.TryGetProperty("byteOffset", out var q) ? q.GetInt32() : 0); }
            int Stride(int a, int own) => views[acc[a].GetProperty("bufferView").GetInt32()].TryGetProperty("byteStride", out var q) ? q.GetInt32() : own;
            var at = new List<Vector3>(); var bone = new List<byte>(); var share = new List<float>(); var seen = new HashSet<int>();
            foreach (var node in nodes) if (node.TryGetProperty("mesh", out var me)) { var ex = node.GetProperty("extras"); if (ex.GetProperty("lod").GetInt32() != 0 || ex.TryGetProperty("initiallyVisible", out var vis) && !vis.GetBoolean()) continue; foreach (var pr in root.GetProperty("meshes")[me.GetInt32()].GetProperty("primitives").EnumerateArray()) { var a = pr.GetProperty("attributes"); int P = a.GetProperty("POSITION").GetInt32(), J = a.GetProperty("JOINTS_0").GetInt32(), W = a.GetProperty("WEIGHTS_0").GetInt32(); if (!seen.Add(P)) continue; int m = acc[P].GetProperty("count").GetInt32(), p0 = Start(P), j0 = Start(J), w0 = Start(W), ps = Stride(P, 12), js = Stride(J, 4), ws = Stride(W, 8); for (int i = 0; i < m; i++) { at.Add(new(BitConverter.ToSingle(b, p0 + i * ps), BitConverter.ToSingle(b, p0 + i * ps + 4), BitConverter.ToSingle(b, p0 + i * ps + 8))); for (int k = 0; k < 4; k++) { bone.Add((byte)joints.IndexOf(skin[b[j0 + i * js + k]])); share.Add(BitConverter.ToUInt16(b, w0 + i * ws + 2 * k) / 65535f); } } } }
            At = at.ToArray(); Bone = bone.ToArray(); Share = share.ToArray(); Out = new Vector3[At.Length];
        }
        public void Pose(Mover m) { var P = m.Pose; for (int i = 0; i < At.Length; i++) { Vector3 v = default; for (int k = 0; k < 4; k++) { float w = Share[4 * i + k]; if (w == 0) continue; int b = Bone[4 * i + k]; v += w * (P.P[b] + Vector3.Transform(At[i] - rest[b], P.Q[b])); } Out[i] = m.ToWorld(v); } }
    }
    /// <summary>One long house.</summary>
    sealed class One : IHouses, IObstacles
    {
        public Building B; public House H; public One(float x, float z, float y, float w, float d, float h) { B = new Building { X = x, Z = z, Y = y, W = w, D = d, H = h }; H = new House(0, x, y, z, w, d, h); }
        public int Near(float x, float z, float r, Span<int> found) { if (MathF.Abs(x - B.X) > B.W / 2 + r || MathF.Abs(z - B.Z) > B.D / 2 + r) return 0; found[0] = 0; return 1; }
        House IHouses.Open(int id) => H; public void Gone(int id) { }
        public void Collide(ref float x, ref float z, float radius, float y0, float y1) => H.Collide(ref x, ref z, radius, y0, y1); public float FloorAt(float x, float z, float y, float radius) => H.FloorAt(x, z, y); public void Walls(ref float x, ref float z, float radius, float y0, float y1) { } public float FloorOver(float x, float z, float y, float low) => H.FloorAt(x, z, low);
    }
    public static string Models() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; return d.FullName + "/assets/kaiju/"; }
    static float Far(Vector3 p, House h, int k) { int y = k / h.Layer, r = k % h.Layer, i = r % h.Nx, j = r / h.Nx; float dx = MathF.Max(0, MathF.Max(h.X0 + h.Xs[i] - p.X, p.X - h.X0 - h.Xs[i + 1])), dy = MathF.Max(0, MathF.Max(h.Y0 + h.Ys[y] - p.Y, p.Y - h.Y0 - h.Ys[y + 1])), dz = MathF.Max(0, MathF.Max(h.Z0 + h.Zs[j] - p.Z, p.Z - h.Z0 - h.Zs[j + 1])); return MathF.Sqrt(dx * dx + dy * dy + dz * dz); }

    public readonly record struct Found(Species S, float R, string Way, float Gap, float Deep, float Time, int Rooms);
    /// <summary>Until the first room goes: how far the body then is from that room, and how deep it had got into the house (both in R).</summary>
    public static Found Walk(Skin skin, Species sp, float r, string way, float later = 0)
    {
        var w = new World(7, 4000); float y = w.Island.HeightAt(0, 0), wide = 7 * r, deep = MathF.Min(30, 2 * r), tall = 3.2f * r; float z = way switch { "front" => 5 * r, "side" => 2.2f * r, "tail" => (sp == Species.Ferrox ? 1.5f : sp == Species.Gormaul ? 2.2f : 2.9f) * r, _ => (sp == Species.Ferrox ? 1.8f : sp == Species.Gormaul ? 2.6f : 1.5f) * r } + later * r; var h = new One(0, z + deep / 2, y, wide, deep, tall); var b = new Breaking(w, h); w.Breaking = b; w.Systems.Add(b); w.Obstacles = h;
        var m = w.Add(new Monster(sp, way == "side" ? -2 * r : 0, 0, r, way is "front" ? 0 : way == "tail" ? MathF.PI / 2 : MathF.PI / 2)); m.Y = m.PrevY = y; var mv = new Mover(skin.Rig, sp, (uint)m.Id + 1); var g = new WorldGround(w.Island, w, m); int i = 0;
        for (; i < 60 * 120 && b.Wrecked == 0; i++)
        {
            float a = way == "side" ? MathF.PI / 2 - 0.45f : way == "tail" ? MathF.PI / 2 + i / 60f * 0.8f : 0; if (way == "grow") { m.R *= 1 + 0.03f / 60; m.Mass = Growth.MassOf(m.R); m.PeakR = m.R; } else { m.In.MoveX = MathF.Sin(a); m.In.MoveZ = MathF.Cos(a); } if (way == "tail") { m.X = m.PrevX = 0; m.Z = m.PrevZ = 0; }
            w.Step(); w.Events.Clear(); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
        }
        float gap = 1e9f, into = 0; int rooms = h.H.Whole - h.H.Count; if (rooms > 0) { skin.Pose(mv); var gone = Enumerable.Range(0, h.H.Whole).Where(k => h.H.Cells[k] == 0).ToArray(); foreach (var p in skin.Out) { into = MathF.Max(into, MathF.Min(p.Z - h.H.Z0, h.B.X + wide / 2 - MathF.Abs(p.X))); if (gap > 0) foreach (int k in gone) gap = MathF.Min(gap, Far(p, h.H, k)); } }
        return new(sp, r, way, gap / m.R, into / m.R, i / 60f, rooms);
    }
    public static List<Found> All(params float[] sizes)
    {
        string d = Models(); var jobs = Enum.GetValues<Species>().SelectMany(s => sizes.Select(r => (s, r))).ToArray(); var all = new List<Found>[jobs.Length]; Parallel.For(0, jobs.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var (sp, r) = jobs[i]; var l = all[i] = new(); var skin = new Skin($"{d}{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); foreach (string way in new[] { "front", "side", "tail", "grow" }) foreach (float later in way is "front" or "side" ? new[] { 0, 0.51f, 0.8f } : new[] { 0f }) l.Add(Walk(skin, sp, r, way, later)); }); return all.SelectMany(x => x).ToList();
    }
    public static void Print(IEnumerable<Found> l) { foreach (var g in l.GroupBy(f => (f.S, f.R))) Console.WriteLine($"  {g.Key.S,-8} R {g.Key.R,3}  " + string.Join("   ", g.Select(f => $"{f.Way} {(f.Rooms == 0 ? "none" : $"{f.Gap:F3}")} (in {f.Deep:F2})"))); }

    /// <summary>A tail sweep with a wall beside, before or behind the body: rooms the tail one sees passes through, and how many of them stand afterwards; how far from its point the tail comes (R).</summary>
    public static (int Met, int Left, float Reach) Sweep(Skin skin, Species sp, float r, float wall, float yaw)
    {
        var w = new World(7, 4000); float y = w.Island.HeightAt(0, 0), deep = MathF.Max(9, 1.5f * r); var h = new One(0, wall * r + deep / 2, y, 7 * r, deep, 2.5f * r); var b = new Breaking(w, h); w.Breaking = b; w.Systems.Add(b); w.Obstacles = h; var f = new Deepmaw.Core.Combat.Brawl(); w.Systems.Add(f); w.Fights = f; w.Systems.Add(new Deepmaw.Core.Combat.Collateral(f, null));
        var m = w.Add(new Monster(sp, 0, 0, r, yaw)); m.Y = m.PrevY = y; f.Enter(m, Deepmaw.Core.Modes.Skill.Of(Deepmaw.Core.Modes.Level.Normal), false); m.Powers.SetLevel(Power.Sweep, 2); var mv = new Mover(skin.Rig, sp, (uint)m.Id + 1); var g = new WorldGround(w.Island, w, m); var met = new HashSet<int>(); float reach = 0;
        var tail = new List<int>(); for (int q = 0; q < skin.At.Length; q++) { int k = 0; for (int e = 1; e < 4; e++) if (skin.Share[4 * q + e] > skin.Share[4 * q + k]) k = e; if (skin.Rig.Names[skin.Bone[4 * q + k]].Contains("tail")) tail.Add(q); }
        for (int i = 0; i < 240; i++)
        {
            m.In.Sweep = i == 30; w.Step(); w.Events.Clear(); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, f[0]); if (!f[0].Sweeping) continue; skin.Pose(mv);
            foreach (int q in tail) { var p = skin.Out[q]; reach = MathF.Max(reach, MathF.Sqrt((p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z)) / r); int k = h.H.RoomAt(p.X, p.Y, p.Z); if (k >= 0 && h.H.Was[k] != 0) met.Add(k); }
        }
        return (met.Count, met.Count(k => h.H.Cells[k] != 0), reach);
    }
    public static void Sweeps() { string d = Models(); foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 4f, 9, 40 }) { var skin = new Skin($"{d}{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); Console.WriteLine($"  {sp,-8} R {r,3}: " + string.Join("   ", new[] { (0f, 0.8f, "ahead"), (0f, 1.2f, "ahead"), (MathF.PI / 2, 1f, "beside"), (MathF.PI / 2, 1.6f, "beside"), (MathF.PI, 2.6f, "behind") }.Select(c => { var s = Sweep(skin, sp, r, c.Item2, c.Item1); return $"{c.Item3} {c.Item2:F1}: {s.Left} of {s.Met} left, reach {s.Reach:F2}"; }))); } }

    /// <summary>Straight into a house, eight seconds long: what comes down with how much weight. A large body fells what it runs into, a small one only opens it.</summary>
    public static float Hung;
    /// <summary>A giant walks through the middle of a town for 14 s: the longest time a falling mass stays up, sinking slower than 3 m/s, although nothing of its house touches it any more from below or from the side.</summary>
    public static (float Worst, int Masses, string Who) Adrift(uint seed)
    {
        float worst = 0; string who = ""; var w = new World(seed); Populate.Town(w); var m = w.Add(new Monster(Species.Deepmaw, -10, 54, 20, MathF.PI / 2)); var up = new Dictionary<Fall, float>(); var was = new Dictionary<Fall, float>();
        for (int t = 0; t < 60 * 14; t++)
        {
            m.In.MoveX = t < 132 ? 1 : 0; if (t > 300) { m.In.MoveX = MathF.Cos(t / 150f); m.In.MoveZ = MathF.Sin(t / 110f); } w.Step(); w.Events.Clear(); w.Breaking.Blows.Clear(); w.Breaking.Landed.Clear(); if (t % 6 != 0) continue;
            foreach (var f in w.Breaking.Falls)
            {
                if (f.Only || f.Rooms.Length < 14 || f.Lowest == 0) continue; up.TryAdd(f, 0); float mid = f.HingeY - f.Drop + (f.MidY - f.HingeY) * MathF.Cos(f.Angle), v = was.TryGetValue(f, out var o) ? (o - mid) / 0.1f : 0; was[f] = mid;
                if (w.Breaking.Rests(f) || v >= 3 || f.HingeY - f.Drop - f.Ground <= 3) continue; if ((up[f] += 0.1f) > worst) { worst = up[f]; who = $"house {f.House}, {f.Rooms.Length} rooms, {f.HingeY - f.Ground:F0} m up"; }
            }
        }
        return (worst, up.Count, who);
    }
    public static IEnumerable<(bool Ok, string Name, string Info)> Felled(uint seed = 7)
    {
        var town = new World(seed); Populate.Town(town); var B = town.Town.Buildings; float stands = 0, late = 0, longest = 0, quick = 9, seen = 0, lost = 0; int runs = 0, hard = 0, most = 0; string all = "";
        foreach (float r in new[] { 5f, 20, 100 }) foreach (var (lo, hi) in new[] { (18f, 32f), (60f, 140f) })
        {
            if (r == 100 && lo < 50) continue; /* ankle high */ var some = new List<int>(); for (int i = 0; i < town.Town.Here; i++) if (B[i].H >= lo && B[i].H < hi && B[i].W > 10 && B[i].D > 10 && B[i].X * B[i].X + B[i].Z * B[i].Z < 90000) some.Add(i);
            for (int u = 0; u < 3; u++)
            {
                int id = some[(int)((u + 0.5f) / 3 * some.Count)]; var b = B[id]; var w = new World(seed); Populate.Town(w); var m = w.Add(new Monster((Species)u, b.X, b.Z - b.D / 2 - 1.6f * r, r, 0)); m.Y = w.Island.HeightAt(m.X, m.Z); float hit = -1, first = -1, hangs = 0; var weak = new List<int>(); var known = new HashSet<Fall>();
                for (int t = 0; t < 600 && (hit < 0 || w.Time < hit + 8); t++) { m.In.MoveZ = 1; w.Step(); w.Events.Clear(); w.Breaking.Blows.Clear(); w.Breaking.Landed.Clear(); if (hit < 0 && w.Breaking.Houses.ContainsKey(id)) hit = w.Time; if (r > 6 && t % 6 == 0 && w.Breaking.Houses.TryGetValue(id, out var it)) { Statics.Weak(it, weak); hangs = weak.Count >= 14 ? hangs + 0.1f : 0; late = MathF.Max(late, hangs); } int only = 0; foreach (var f in w.Breaking.Falls) { if (f.Only) only++; if (!known.Add(f) || f.House != id) continue; if (!f.Only && f.Rooms.Length >= 14) hangs = 0; /* that part is down: the next has a time of its own */ if (f.Felled) hard += r < 6 ? 1 : 0; if (!f.Only && f.Rooms.Length >= 14 && first < 0) first = w.Time - hit; if (r > 6 && f.Only) seen += f.Rooms.Length; } most = Math.Max(most, only); }
                if (r < 6 || hit < 0) continue; var h = w.Breaking.Houses[id]; runs++; stands += h.Count / (float)h.Whole; lost += h.Whole; if (lo > 50) foreach (var f in known) if (f.House == id && f.Landed && !f.Only && f.Rooms.Length >= 100) { longest = MathF.Max(longest, f.Time); quick = MathF.Min(quick, f.Time); } all += $" {r}:{h.Count}/{h.Whole} after {first:F1}";
            }
        }
        Hung = late;
        yield return (stands / runs < 0.3f, "a large body fells the house it runs into", $"{stands / runs:P0} of the rooms still stand 8 s later, middle of {runs};{all}"); yield return (late < 1.8f /* 1.2 s of notice for the largest (Statics.Notice), two verdicts, a tenth for looking; `hangs` prints ten towns */, "what cannot hold does not hang", $"14 rooms and more at most {late:F1} s, however often it is struck again");   /* the time to the first fall was counted before: a stump whose top a giant has cut off stands, and may */ yield return (quick > 1.2f && longest < 8 /* towers are to look huge (the lead, Dec 26): 109 m in 6 s */, "the large parts of a tower take their time to come down", $"{quick:F2} to {longest:F2} s");
        var a1 = Adrift(1); var a3 = Adrift(3); var a6 = Adrift(6); yield return (MathF.Max(a1.Worst, MathF.Max(a3.Worst, a6.Worst)) < 1.2f, "no falling mass stays in the air with nothing under it", $"at most {a1.Worst:F1} s ({a1.Who}), {a3.Worst:F1} s ({a3.Who}), {a6.Worst:F1} s ({a6.Who})");   /* 3.2, 3.3 and 2.5 s before (Dec 26) */
        yield return (seen > 0.15f * lost && most <= 36, "what a large body breaks loose is seen to fall", $"{seen / lost:P0} of all rooms, at most {most} such pieces at once"); yield return (hard == 0, "a small one (R 5) fells nothing by running into it", $"{hard} masses");
    }
    /// <summary>Straight on through the real town: how far, how much it ate and how many rooms went, in 20 s.</summary>
    public static void Blocks() => Through(2.5f, 5, 8, 14, 30, 60);
    /// <summary>Slow steps of all, and the least fed as a share of what the two balls gave before (Dec 25, commit d2718ccd).</summary>
    public static (long Slow, double Fed) Through(params float[] sizes)
    {
        long slow = 0; double least = 9; var before = new Dictionary<float, double> { [2.5f] = 370, [5] = 2568, [8] = 7653, [14] = 20878, [30] = 42599, [60] = 90864 };
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in sizes) { double way = 0, gain = 0, rooms = 0, ms = 0, worst = 0; long still = 0; foreach (float z in new[] { 36f, 108, -36 }) { var w = new World(7); Populate.Town(w); float x0 = 22; var m = w.Add(new Monster(sp, x0, z, r, MathF.PI / 2)); m.In.MoveX = 1; double m0 = m.Mass; var t = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 1200; i++) { double a = t.Elapsed.TotalMilliseconds; w.Step(); a = t.Elapsed.TotalMilliseconds - a; ms += a; worst = Math.Max(worst, a); float v = MathF.Sqrt((m.X - m.PrevX) * (m.X - m.PrevX) + (m.Z - m.PrevZ) * (m.Z - m.PrevZ)); if (i > 60 && v < 0.2f * m.Speed / 60) still++; w.Breaking.Landed.Clear(); w.Breaking.Blows.Clear(); w.Events.Clear(); } way += m.X - x0; gain += w.Breaking.Fed; rooms += w.Breaking.Wrecked / Breaking.RoomMass; } slow += still; least = Math.Min(least, gain / 3 / before[r]); Console.WriteLine($"  {sp,-8} R {r,3}: {way / 3:F0} m in 20 s, fed {gain / 3:F0}, rooms wrecked {rooms / 3:F0}, slow steps {still / 3}, step {ms / 3600:F3} ms, worst {worst:F1}"); }
        return (slow, least);
    }
}
