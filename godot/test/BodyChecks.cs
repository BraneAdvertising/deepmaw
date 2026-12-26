using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Numerics; using System.Text; using System.Text.Json; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>What the feet of the posed skeleton really do (kaiju lane; the web's tools/test/gait.js): slip of the ball of a standing foot, clearance, speed of the head, cost, garbage.</summary>
static class BodyChecks
{
    public sealed class Plane : IGround { public Func<float, float, float> H = (_, _) => Island.Plate; public float HeightAt(float x, float z, float y) => H(x, z); }

    /// <summary>The skeleton out of a GLB file, without the engine.</summary>
    public static Rig Load(string file, Species s)
    {
        byte[] b = File.ReadAllBytes(file); int n = BitConverter.ToInt32(b, 12); using var j = JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, n)); var nodes = j.RootElement.GetProperty("nodes").EnumerateArray().ToArray(); var up = new Dictionary<int, int>();
        for (int i = 0; i < nodes.Length; i++) if (nodes[i].TryGetProperty("children", out var c)) foreach (var k in c.EnumerateArray()) up[k.GetInt32()] = i;
        Vector3 At(int i) => nodes[i].TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : default; string Name(int i) => nodes[i].GetProperty("name").GetString();
        var joints = j.RootElement.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(e => e.GetInt32()).ToList(); int Depth(int i) => up.TryGetValue(i, out int p) ? 1 + Depth(p) : 0; joints = joints.OrderBy(Depth).ToList();
        int mouth = Array.FindIndex(nodes, e => e.TryGetProperty("name", out var q) && q.GetString() == "anchor_mouth");
        return new Rig(joints.Select(Name).ToArray(), joints.Select(i => up.TryGetValue(i, out int p) ? joints.IndexOf(p) : -1).ToArray(), joints.Select(At).ToArray(), At(mouth), s);
    }
    public static string Root() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; return d?.FullName; }

    public static void Run()
    {
        string root = Root(); if (root == null) { Check("body: models found", false, "no assets/kaiju"); return; } var rigs = Enumerable.Range(0, 4).Select(f => Load($"{root}/assets/kaiju/deepmaw_f{f}.glb", Species.Deepmaw)).ToArray();
        Web(root); Carry(root); Earth(root); Acting(root); Steps(root); Knuckles(root); Paws(root, Species.Deepmaw, 0.01f, 0.01f); Paws(root, Species.Skritch, 0.01f, 0.01f); Paws(root, Species.Gormaul, 0.01f, 0.01f); Paws(root, Species.Ferrox, 0.01f, 0.01f); Moods(root); Waters(root); Shores(root); Aloft(root);
        foreach (var sp in Enum.GetValues<Species>()) { string who = sp.ToString().ToLowerInvariant(); if (!File.Exists($"{root}/assets/kaiju/{who}_f0.glb")) continue; var own = Enumerable.Range(0, 4).Select(f => Load($"{root}/assets/kaiju/{who}_f{f}.glb", sp)).ToArray(); foreach (float r in new[] { 0.4f, 1.4f, 8, 40 }) foreach (string act in new[] { "walk", "turn", "stop", "hill", "down", "kerbs" }) One(sp, own[Growth.Form(r)], r, act); foreach (float r in new[] { 0.3f, 1, 3, 12, 30, 120 }) One(sp, own[Growth.Form(r)], r, "walk"); }
        foreach (var sp in Enum.GetValues<Species>()) { string who = sp.ToString().ToLowerInvariant(); if (!File.Exists($"{root}/assets/kaiju/{who}_f0.glb")) continue; foreach (float r in new[] { 1.4f, 8, 40 }) { var rig = Load($"{root}/assets/kaiju/{who}_f{Growth.Form(r)}.glb", sp); foreach (string act in new[] { "swim", "float", "ashore", "in" }) Wet(sp, rig, r, act); } }
        {   // cost and garbage
            var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, 8)); var mv = new Mover(rigs[2], Species.Deepmaw); var g = new Plane(); m.In.MoveZ = 1; for (int i = 0; i < 300; i++) { m.Step(w, World.Dt); w.Events.Clear(); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); }
            long a = GC.GetAllocatedBytesForCurrentThread(); var t = Stopwatch.StartNew(); for (int i = 0; i < 4000; i++) { m.In.MoveX = MathF.Sin(i * 0.01f); m.In.MoveZ = MathF.Cos(i * 0.01f); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); } double ms = t.Elapsed.TotalMilliseconds / 4000; a = GC.GetAllocatedBytesForCurrentThread() - a - 40 /* the watch */;
            Check("body: a pose costs little and makes no garbage", ms < 0.1 && a == 0, $"{ms:F4} ms, {a} bytes");
        }
    }

    /// <summary>In deep water, and through the shallows both ways: the mouth stays over the water, the body moves without a snap, the bed is not cut through, and on land it stands again.</summary>
    static void Wet(Species sp, Rig rig, float r, string act)
    {
        var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); float sea = Island.Plate, tilt = act == "ashore" ? 0.22f : act == "in" ? -0.22f : 0; var g = new Plane { H = (_, z) => tilt == 0 ? sea - 6 * r : Math.Clamp(sea + tilt * (z - (tilt > 0 ? 8 : 9) * r), sea - 6 * r, sea + 9 * r) };
        float mouth = 9, hips = -9, chestUp = -9, bed = 9, jerk = 0; Vector3 last = default, v = default; int n = 0; var hist = new List<float>();
        for (int i = 0; i < 60 * 90; i++)
        {
            m.In.MoveX = 0; m.In.MoveZ = act == "float" ? 0 : 1; m.Step(w, World.Dt); w.Events.Clear(); float h = g.H(m.X, m.Z); m.Air = false; m.Depth = MathF.Max(0, sea - h); m.Y = MathF.Max(h, sea - 1.25f * r); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, World.Dt); if (i < 120) continue;
            var hd = mv.ToWorld(mv.Pose.P[rig.Head] + Vector3.Transform(rig.Mouth, mv.Pose.Q[rig.Head])); mouth = MathF.Min(mouth, (hd.Y - sea) / r); if (mv.Swim > 0.99f) { chestUp = MathF.Max(chestUp, (mv.ToWorld(mv.Pose.P[rig.Chest]).Y - sea) / r); } if (m.Depth > 2 * r) hips = MathF.Max(hips, (mv.ToWorld(mv.Pose.P[rig.Hips]).Y - sea) / r); foreach (int b in new[] { rig.Hips, rig.Chest, rig.Neck1 }) { var p = mv.ToWorld(mv.Pose.P[b]); bed = MathF.Min(bed, (p.Y - g.H(p.X, p.Z)) / r); }
            var at = (mv.ToWorld(mv.Pose.P[rig.Chest]) - new Vector3(m.X, 0, m.Z)) / r; if (n > 0) { var q = (at - last) * 60; if (n > 1) hist.Add((q - v).Length()); v = q; } last = at; n++; if (act is "swim" or "float" ? i > 60 * 8 : act == "ashore" ? m.Z > 13 * r : m.Z > 24 * r) break;
        }
        hist.Sort(); jerk = hist[(int)(hist.Count * 0.998f)]; bool there = act switch { "ashore" => mv.Swim == 0 && m.Z > 13 * r, "in" => mv.Swim > 0.9f, _ => mv.Swim > 0.99f };
        Check($"body: {sp.ToString().ToUpper()} R {r} {act}", float.IsFinite(mouth + jerk) && there && mouth > 0.03f && (act == "ashore" || hips < 0) && bed > 0.05f && chestUp < 0.55f && jerk < (r < 2 ? 5 : 1.5f), $"mouth over the water {mouth:F2}, hips in deep water {hips:F2}, chest while it swims up to {chestUp:F2}, over the bed {bed:F2}, jerk {jerk:F2}, swims {mv.Swim:F2}, {n / 60f:F0} s");
    }

    static void One(Species sp, Rig rig, float r, string act)
    {
        if (r == 8 && act == "walk") Console.WriteLine($"  {sp} stands {rig.Behind:F2} behind its point");
        var w = new World(5); var m = w.Add(new Monster(sp, 0, r > 100 ? -700 : 0, r)); /* a giant would walk off the island in seven seconds */ var mv = new Mover(rig, sp); int legs = sp is Species.Gormaul or Species.Skritch ? 4 : 2; var g = new Plane(); float base0 = Island.Plate;
        g.H = act switch { "hill" => (_, z) => base0 + 0.35f * z, "down" => (_, z) => base0 - 0.35f * z, "kerbs" => (_, z) => base0 + 0.15f * r * (((int)MathF.Floor(z / (1.7f * r)) % 3 + 3) % 3), _ => (_, _) => base0 };
        var last = new Vector3[4]; var stood = new bool[4]; float slip = 0, way = 0, low = 9, clear = 9, jerk = 0, short1 = 0, bend = 9, old = 9, trunk = 9, hLo = 9, hHi = 0, cLo = 9, cHi = 0; int n = 0, steps = 0, both = 0; Vector3 head = default, hv = default; var hist = new List<float>(); int warm = 60 * 3, dur = 60 * 4;
        for (int i = 0; i < warm + dur; i++)
        {
            bool on = i >= warm; m.In.MoveX = 0; m.In.MoveZ = 1; if (act == "stop" && on) m.In.MoveZ = 0; if (act == "turn") { m.In.MoveZ = on ? 0 : 0; if (on) { m.In.MoveX = i < warm + dur / 2 ? 1 : -1; } }
            float x0 = m.X, z0 = m.Z; m.Step(w, World.Dt); w.Events.Clear(); m.Y = MathF.Max(m.Y, base0); m.Air = false; float y = g.H(m.X, m.Z); mv.Update(m, g, m.X, y, m.Z, m.Yaw, m.R, World.Dt); if (!on) { for (int k = 0; k < 4; k++) stood[k] = false; continue; }
            way += MathF.Sqrt((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0)) / r; n++; int down = 0;
            for (int k = 0; k < legs; k++)
            {
                var l = rig.Limbs[k]; ref var f = ref mv.Feet[k]; var ball = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new Vector3(0, -l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); float h = (ball.Y - g.H(ball.X, ball.Z)) / r; if (k < 2 && (mv.Landed >> k & 1) != 0) steps++;
                if (f.Down) { down++; if (stood[k]) slip += new Vector2(ball.X - last[k].X, ball.Z - last[k].Z).Length() / r; if (act is not "kerbs") short1 = MathF.Max(short1, MathF.Abs(h)); }
                low = MathF.Min(low, h); if (f.Air is > 0.3f and < 0.7f && act is "walk") clear = MathF.Min(clear, h); last[k] = ball; stood[k] = f.Down;
                var knee = mv.Pose.P[l.Lower] - (mv.Pose.P[l.Upper] + mv.Pose.P[l.End]) / 2; var kn = rig.At[l.Lower] - (rig.At[l.Upper] + rig.At[l.End]) / 2; var line = Vector3.Normalize(mv.Pose.P[l.End] - mv.Pose.P[l.Upper]); var off = knee - line * Vector3.Dot(knee, line); /* off the line from hip to ankle: thigh and shin differ in length, so the middle of the line is no measure when the leg reaches far */ if (!l.Fore) { old = MathF.Min(old, knee.Z * MathF.Sign(kn.Z)); bend = MathF.Min(bend, off.Z * MathF.Sign(kn.Z)); }
            }
            foreach (int b0 in new[] { rig.Hips, rig.Chest, rig.Neck1, rig.Head }) { var p = mv.ToWorld(mv.Pose.P[b0]); trunk = MathF.Min(trunk, (p.Y - g.H(p.X, p.Z)) / r); } { float a = mv.Pose.P[rig.Hips].Y, b = mv.Pose.P[rig.Chest].Y; hLo = MathF.Min(hLo, a); hHi = MathF.Max(hHi, a); cLo = MathF.Min(cLo, b); cHi = MathF.Max(cHi, b); } if (down == 0) both++; var hd = (mv.ToWorld(mv.Pose.P[rig.Head]) - new Vector3(m.X, 0, m.Z)) / r; if (n > 1) { var v = (hd - head) * 60; if (n > 2) hist.Add((v - hv).Length()); hv = v; } head = hd;
        }
        hist.Sort(); jerk = hist[(int)(hist.Count * 0.995f)]; float per = act is "turn" or "stop" ? n / 60f : MathF.Max(0.1f, way); string info = $"trunk over the ground {trunk:F2}, slip {slip / per:F3}, steps/s {steps * 60f / n:F2}, speed {way * 60 / n:F2} R/s, lowest {low:F3}, off the ground {short1:F3}, swing {(clear > 8 ? 0 : clear):F3}, flight {both * 100 / n} %, jerk {jerk:F2}, knee {bend:F2} (from the middle {old:F2}), hips {hLo:F2}-{hHi:F2} of {rig.Rest[rig.Hips].Y:F2}, chest {cLo:F2}-{cHi:F2} of {rig.At[rig.Chest].Y:F2}";
        bool finite = float.IsFinite(slip + low + jerk + mv.Pose.Hips.Y), ok = finite && slip / per / (legs / 2) < (act == "turn" ? r < 1 ? 0.85f : r < 2 ? 0.8f : 0.52f /* a light body spins round in half a second */ : act is "hill" or "down" ? 0.2f : 0.1f) && low > (act == "kerbs" ? -0.26f : act is "hill" or "down" ? -0.12f : -0.05f) && jerk < (r < 2 ? act == "turn" ? r < 0.5f ? 10.5f /* it steps 5.5 times a second there */ : 10 : 5 : 1.5f) && bend > -0.12f && trunk > (act == "kerbs" ? -0.12f : 0.1f) /* the throat may brush the edge of a step as high as a third of the body */ && (act != "walk" || clear > 0.06f) && (r < 5 || both == 0) && (r < 5 || steps * 60f / n < (r > 20 ? 1.05f : 1.3f)) /* the slow steps are the owner's: a giant never hurries them, not in a turn either */;
        Check($"body: {sp.ToString().ToUpper()} R {r} {act}", ok, info);
    }

    /// <summary>The walk of the web version by size, measured with tools/dev/gait.js (DEEPMAW): speed, steps a second. Beside it what the owner saw as awkward in file 8: more than half the time in the air, hips that sank by a third of a leg in every step, a foot that stepped twice in a row. R 300: our own pace on dry land (Monster.GiantPace), the web's steps.</summary>
    /// <summary>The run of a small one on two legs shows its weight: short in the air, the body lowest while a foot carries it and highest about the flight.</summary>
    static void Bounds(string root)
    {
        foreach (var sp in new[] { Species.Deepmaw, Species.Ferrox }) foreach (float r in new[] { 0.4f, 0.6f, 1, 2, 4 })
        {
            var rig = Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Plane { H = (_, _) => Island.Plate }; int air = 0, n = 0, k = 0, f = 0; float mid = 0, fly = 0, land = 0;
            for (int i = 0; i < 1200; i++)
            {
                m.In.MoveZ = 1; m.In.Run = true; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if ((mv.Landed & 3) != 0) land = 2 * m.Stride; if (i < 400) continue;
                float u = 2 * m.Stride - land, h = mv.Pose.P[rig.Hips].Y; bool up = !mv.Feet[0].Down && !mv.Feet[1].Down; n++; if (up) { air++; fly += h; f++; } else if (u is > 0.3f and < 0.55f) { mid += h; k++; }
            }
            float bounce = fly / Math.Max(1, f) - mid / Math.Max(1, k); Check($"body: {sp.ToString().ToUpper()} R {r} runs with weight", 100f * air / n < 20 && f > 0 && bounce > 0.03f, $"{100f * air / n:F0} % in the air, the hips {bounce:F2} R higher there than over the foot that carries");
        }
    }
    static void Web(string root)
    {
        Bounds(root);
        foreach (float r in new[] { 8f, 12, 20, 50, 100, 300, 1000 })   /* the slow steps of the large ones: those on two legs walk by the very same clock as GORMAUL, whose steps nobody shortened */
        {
            float Steps(Species sp, bool runs) { var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); float a = 0, t = 0; for (int i = 0; i < 1500; i++) { m.In.MoveZ = 1; m.In.Run = runs; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; if (i == 600) a = m.Stride; if (i > 600) t += World.Dt; } return 2 * (m.Stride - a) / t / (m.Speed / m.R); }
            float ape = Steps(Species.Gormaul, false), dee = Steps(Species.Deepmaw, false), fer = Steps(Species.Ferrox, false); Check($"body: at R {r} nobody steps more often than before", MathF.Abs(dee / ape - 1) < 0.01f && MathF.Abs(fer / ape - 1) < 0.01f, $"steps for each R of way: GORMAUL {ape:F3}, DEEPMAW {dee:F3}, FERROX {fer:F3}");
            ape = Steps(Species.Gormaul, true); dee = Steps(Species.Deepmaw, true); fer = Steps(Species.Ferrox, true); Check($"body: at R {r} nobody steps more often than before in the run", MathF.Abs(dee / ape - 1) < 0.01f && MathF.Abs(fer / ape - 1) < 0.01f, $"GORMAUL {ape:F3}, DEEPMAW {dee:F3}, FERROX {fer:F3}");
        }
        if (!File.Exists($"{root}/assets/kaiju/deepmaw_f0.glb")) return;
        foreach (var (r, speed, rate, fly, sink) in new[] { (0.4f, 8.6f, 4.4f /* 4.4: shorter steps than the web's, so that a foot is always down. The web: counted by its soles at R 0.3 and 0.6: 3.6 and 2.8 (docs/WEB_MEASURES.md). 2.39 before, from gait.js, whose body hung 0.5 R in the air at this size: there the clock runs without the feet */, 0.04f, 0.16f), (1.5f, 5.1f, 2.45f, 0.06f, 0.16f), (4, 2.85f, 1.4f, 0.08f, 0.17f), (12, 1.65f, 1.06f, 0, 0.16f), (50, 1.24f, 0.9f, 0, 0.16f), (300, 1.75f, 1.05f, 0, 0.17f) })
        {
            var sp = Species.Deepmaw; var rig = Load($"{root}/assets/kaiju/deepmaw_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Plane(); g.H = (_, _) => Island.Plate;
            int steps = 0, air = 0, n = 0, twice = 0, last = -1; float way = 0, lo = 9, hi = 0;
            for (int i = 0; i < 60 * 12; i++)
            {
                m.In.MoveZ = 1; float z0 = m.Z; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
                for (int k = 0; k < 2; k++) if ((mv.Landed >> k & 1) != 0) { if (k == last && i > 60 /* the first second may hold a step that catches the body */) twice++; last = k; if (i >= 120) steps++; }
                if (i < 120) continue; n++; way += (m.Z - z0) / r; if (!mv.Feet[0].Down && !mv.Feet[1].Down) air++; if (i > 240) { /* the first two steps of a giant still sink deeper: 0.56 at R 50 */ lo = MathF.Min(lo, mv.Pose.P[rig.Hips].Y); hi = MathF.Max(hi, mv.Pose.P[rig.Hips].Y); }
            }
            float v = way * 60 / n, s = steps * 60f / n, a = air / (float)n;
            Check($"body: walks like the web version at R {r}", MathF.Abs(v / speed - 1) < 0.08f && MathF.Abs(s / rate - 1) < 0.16f && a <= fly && hi - lo < sink && twice == 0, $"{v:F2} R/s ({speed}), {s:F2} steps/s ({rate}), {100 * a:F0} % in the air, hips {lo:F2}-{hi:F2}, the same foot twice in a row {twice} times");
        }
    }

    /// <summary>At 1500 miles (R 1.05e6) the Earth in the picture is a ball six times as large as the body. Everybody floated over it: the feet of a SKRITCH three lengths from the hero 1.7 R (the owner's point 17).</summary>
    static void Earth(string root)
    {
        const float Bend = 1 / 6371e3f;
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 1.5e5f, 1.05e6f })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f3.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); int legs = sp is Species.Gormaul or Species.Skritch ? 4 : 2; float up = 0, low = 0, flat = 0;
            foreach (float d in new[] { 0, 1.5f, 2.4f, 3.2f, 4.5f })
            {
                var w = new World(5); var m = w.Add(new Monster(sp, d * r, 0, r)); var mv = new Mover(rig, sp); var g = new Plane { H = (_, _) => 0 }; var ball = new RoundGround { Flat = g };
                for (int i = 0; i < 60 * 9; i++)
                {
                    m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.X = d * r; m.Y = 0; m.Air = false; m.Depth = 0; ball.Set(Bend, 1, 0, m.Z, m.X, m.Z, r); mv.Rolls = ball.Rolls; mv.Update(m, ball, m.X, 0, m.Z, m.Yaw, r, World.Dt); if (i < 240) continue; var (at, lean) = ball.Place(mv.Root);
                    for (int k = 0; k < legs; k++)
                    {
                        if (!mv.Feet[k].Down) continue; var l = rig.Limbs[k]; var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new Vector3(0, (sp == Species.Gormaul ? 0.046f : 0) /* it stands on its knuckles */ - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); var q = at + Vector3.Transform(p - mv.Root, lean);
                        float Off(Vector3 v) { double x = v.X, z = v.Z - m.Z, y = v.Y + 1.0 / Bend; return (float)((Math.Sqrt(x * x + y * y + z * z) - 1.0 / Bend) / r); }
                        up = MathF.Max(up, Off(q)); low = MathF.Min(low, Off(q)); flat = MathF.Max(flat, Off(p));
                    }
                }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r:0.##E0} stands on the Earth as it is drawn, up to 4.5 R from the hero", up < 0.13f && low > -0.12f, $"standing soles {low:F3} to {up:F3} R over the ball (put down flat: up to {flat:F2})");
        }
    }

    /// <summary>How high the other three carry hips and chest at a walk, measured in the web version (docs/FEEDBACK36.md, "poor on all four"). FERROX did the splits (hips down to 0.73 at R 1.5 and 0.63 at R 12, web 0.93 and 0.88), a large SKRITCH dragged its chest along (0.39, web 0.62).</summary>
    static void Carry(string root)
    {
        foreach (var (sp, r, hips, chest) in new[] { (Species.Ferrox, 1.5f, 0.74f, 1.18f) /* his knees give, or his feet would leave the ground: 0.88 with no foot down 31 % of the time */, (Species.Ferrox, 12, 0.82f, 1.27f), (Species.Ferrox, 50, 0.85f, 1.3f), (Species.Gormaul, 1.5f, 0.75f, 1.2f), (Species.Gormaul, 12, 0.65f, 1.15f), (Species.Gormaul, 50, 0.58f, 1.05f), (Species.Skritch, 1.5f, 0.6f, 0.42f /* it bounds */), (Species.Skritch, 12, 0.6f, 0.56f), (Species.Skritch, 50, 0.58f, 0.5f) })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Plane { H = (_, _) => Island.Plate }; float h = 9, c = 9;
            for (int i = 0; i < 60 * 12; i++) { m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < 300) continue; h = MathF.Min(h, mv.Pose.P[rig.Hips].Y); c = MathF.Min(c, mv.Pose.P[rig.Chest].Y); }
            Check($"body: {sp.ToString().ToUpper()} R {r} carries itself at a walk", h > hips && c > chest, $"hips never under {h:F2} (limit {hips}), chest {c:F2} ({chest})");
        }
    }

    /// <summary>The clips (docs/MOTION.md): the body takes part in walk, start, stop and turn, the weight goes over the standing foot, and nothing jumps when one clip passes into another.</summary>
    static void Acting(string root)
    {
        if (!File.Exists($"{root}/assets/kaiju/deepmaw_f0.glb")) return;
        foreach (float r in new[] { 1.5f, 4, 50 })
        {
            var with = Run(r, true); var without = Run(r, false);
            Check($"body: DEEPMAW R {r} acts with its whole body", with.head > 1.2f * without.head && with.tail > 1.2f * without.tail && with.over > 0.02f && with.pop < 12, $"head goes up and down {with.head:F2} R (formulas alone {without.head:F2}), tip of the tail {with.tail:F2} ({without.tail:F2}), hips {with.over:F3} R towards the standing foot ({without.over:F3}), most a joint turns in a 60th of a second {with.pop:F1} degrees ({without.pop:F1}) by {with.who}");
        }
        (float head, float tail, float over, float pop, string who) Run(float r, bool clips)
        {
            Mover.Clips = clips; var rig = Load($"{root}/assets/kaiju/deepmaw_f{Growth.Form(r)}.glb", Species.Deepmaw); var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); var mv = new Mover(rig, Species.Deepmaw); var g = new Plane { H = (_, _) => Island.Plate };
            float h0 = 9, h1 = -9, t0 = 9, t1 = -9, over = 0, pop = 0; int n = 0; string who = ""; var was = new Quaternion[rig.Names.Length];
            for (int i = 0; i < 60 * 20; i++)
            {
                float t = i / 60f; m.In.MoveZ = t is > 1 and < 9 or > 12 and < 14 ? 1 : 0; m.In.MoveX = t is > 14 and < 16 ? 1 : t is > 16 and < 18 ? -1 : 0; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); var P = mv.Pose;
                if (t is > 5 and < 9) { float y = P.P[rig.Head].Y; h0 = MathF.Min(h0, y); h1 = MathF.Max(h1, y); y = P.P[rig.Tail[^1]].Y; t0 = MathF.Min(t0, y); t1 = MathF.Max(t1, y); if (mv.Feet[0].Down != mv.Feet[1].Down) { over += P.Hips.X * (mv.Feet[0].Down ? 1 : -1); n++; } }
                foreach (int b in new[] { rig.Hips, rig.Spine1, rig.Spine2, rig.Chest, rig.Neck1, rig.Neck2, rig.Head, rig.Tail[0], rig.Tail[4], rig.Tail[^1] }) { if (i > 5) { float a = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(was[b], P.Turn[b])))) * 180 / MathF.PI; if (a > pop) { pop = a; who = $"{rig.Names[b]} at {t:F1} s"; } } was[b] = P.Turn[b]; }
            }
            Mover.Clips = true; return (h1 - h0, t1 - t0, over / MathF.Max(1, n), pop, who);
        }
    }

    /// <summary>Legs in the clip: the ball of a standing foot stays where it is, no two steps are quite the same, and two computers with different picture rates see the same steps.</summary>
    static void Steps(string root)
    {
        if (!File.Exists($"{root}/assets/kaiju/deepmaw_f0.glb")) return;
        foreach (var (r, most) in new[] { (1f, 0.01f), (4, 0.01f), (6, 0.01f), (12, 0.01f), (50, 0.01f) })
        {
            var a = Go(r, 1); var b = Go(r, 2); float lo = a.tops.Min(), hi = a.tops.Max(), far = 0; int n = Math.Min(a.tops.Count, b.tops.Count); for (int i = 0; i < n; i++) far = MathF.Max(far, MathF.Abs(a.tops[i] - b.tops[i]));
            Check($"body: DEEPMAW R {r} steps by the clip", a.slip < most && hi / lo > 1.05f && hi / lo < 1.5f && far < 0.3f * (hi - lo), $"a standing foot slides {a.slip:F3} R per R of way (limit {most}), {a.tops.Count} steps lift {lo:F2} to {hi:F2} R, at 30 pictures a second the same within {far:F3} R");
        }
        (float slip, List<float> tops) Go(float r, int skip)
        {
            var rig = Load($"{root}/assets/kaiju/deepmaw_f{Growth.Form(r)}.glb", Species.Deepmaw); var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); var mv = new Mover(rig, Species.Deepmaw); var g = new Plane { H = (_, _) => Island.Plate };
            float slip = 0, way = 0, z0 = 0; var top = new float[2]; var tops = new List<float>(); var last = new Vector3[2]; var was = new bool[2];
            for (int i = 0; i < 60 * 22; i++)
            {
                m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; if (i % skip != 0) continue; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt * skip); bool counts = i > 300; if (counts) way += (m.Z - z0) / r; z0 = m.Z;
                for (int k = 0; k < 2; k++)
                {
                    var l = rig.Limbs[k]; bool down = mv.Feet[k].Down; var ball = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Ball, mv.Pose.Q[l.End])); if (counts && down && was[k]) slip += new Vector2(ball.X - last[k].X, ball.Z - last[k].Z).Length() / r;
                    if (!down) top[k] = MathF.Max(top[k], mv.Feet[k].Lift); else if (!was[k]) { if (counts && top[k] > 0) tops.Add(top[k]); top[k] = 0; } last[k] = ball; was[k] = down;
                }
            }
            return (slip / way, tops);
        }
    }

    /// <summary>GORMAUL on its knuckles: they stay where they are set down, at every size, while the arm rolls over them (before the clips a small one's slid 0.042 R per R of way).</summary>
    static void Knuckles(string root)
    {
        foreach (float r in new[] { 0.4f, 1.5f, 4, 12, 50, 300 })
        {
            string file = $"{root}/assets/kaiju/gormaul_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) return; var rig = Load(file, Species.Gormaul); var w = new World(5); var m = w.Add(new Monster(Species.Gormaul, 0, 0, r)); var mv = new Mover(rig, Species.Gormaul); var g = new Plane { H = (_, _) => Island.Plate };
            float slip = 0, way = 0, roll0 = 9, roll1 = -9; var last = new Vector3[4]; var was = new bool[4];
            for (int i = 0; i < 60 * 16; i++)
            {
                float z0 = m.Z; m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < 300) continue; way += (m.Z - z0) / r;
                for (int k = 2; k < 4; k++) { var l = rig.Limbs[k]; bool down = mv.Feet[k].Down; var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(new Vector3(0, 0.046f - l.Home.Y, 0), mv.Pose.Q[l.End])); if (down && was[k]) { slip += new Vector2(p.X - last[k].X, p.Z - last[k].Z).Length() / r; roll0 = MathF.Min(roll0, mv.Feet[k].Roll); roll1 = MathF.Max(roll1, mv.Feet[k].Roll); } last[k] = p; was[k] = down; }
            }
            Check($"body: GORMAUL R {r} walks on its knuckles", slip / way < 0.01f && roll1 - roll0 > 0.5f, $"they slide {slip / way:F4} R per R of way, the fist rolls over them from {57.3f * roll0:F0} to {57.3f * roll1:F0} degrees");
        }
    }
    /// <summary>No foot slides while it stands, at every size (some: the limit at R 4, where it runs).</summary>
    static void Paws(string root, Species sp, float most, float some)
    {
        foreach (bool runs in new[] { false, true }) foreach (float r in runs ? new[] { 0.4f, 1, 2, 3, 4 } : new[] { 0.4f, 1.5f, 4, 6, 12, 50, 300 })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) return; var rig = Load(file, sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Plane { H = (_, _) => Island.Plate };
            float slip = 0, way = 0; var last = new Vector3[4]; var was = new bool[4];
            for (int i = 0; i < 60 * 16; i++)
            {
                float z0 = m.Z; m.In.MoveZ = 1; m.In.Run = runs; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < 300) continue; way += (m.Z - z0) / r;
                for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; bool down = mv.Feet[k].Down; var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new Vector3(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); if (down && was[k]) slip += new Vector2(p.X - last[k].X, p.Z - last[k].Z).Length() / r; last[k] = p; was[k] = down; }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} {(runs ? "runs" : "walks")} without sliding", slip / way < (r == 4 ? some : most), $"all feet together {slip / way:F4} R per R of way");
        }
    }
    /// <summary>Start, stop and turn of the other three: the whole body takes part (how far head and chest stray from what the formulas alone do), nothing jumps, no nose in the ground.</summary>
    static void Moods(string root)
    {
        foreach (var sp in new[] { Species.Gormaul, Species.Ferrox, Species.Skritch }) foreach (float r in new[] { 1.5f, 12, 50 })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var a = new Mover(rig, sp); var b = new Mover(rig, sp); var g = new Plane { H = (_, _) => Island.Plate };
            var far = new float[3]; float pop = 0, old = 0, low = 9; string who = ""; var was = new Quaternion[2][] { new Quaternion[rig.Names.Length], new Quaternion[rig.Names.Length] };
            for (int i = 0; i < 60 * 16; i++)
            {
                float t = i / 60f; m.In.MoveZ = t is > 1 and < 6 ? 1 : 0; m.In.MoveX = t is > 10 and < 12 ? 1 : t is > 12 and < 14 ? -1 : 0; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0;
                Mover.Clips = true; a.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); Mover.Clips = false; b.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); Mover.Clips = true;
                int part = t is > 1 and < 5 ? 0 : t is > 6 and < 9 ? 1 : t > 10 ? 2 : -1; if (part >= 0) far[part] = MathF.Max(far[part], (a.Pose.P[rig.Head] - b.Pose.P[rig.Head]).Length()); low = MathF.Min(low, (a.ToWorld(a.Pose.P[rig.Head]).Y - Island.Plate) / r);
                foreach (int n in new[] { rig.Hips, rig.Spine1, rig.Spine2, rig.Chest, rig.Neck1, rig.Neck2, rig.Head }) for (int k = 0; k < 2; k++) { var q = (k == 0 ? a : b).Pose.Turn[n]; if (i > 5) { float d = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(was[k][n], q)))) * 180 / MathF.PI; if (k == 1) old = MathF.Max(old, d); else if (d > pop) { pop = d; who = $"{rig.Names[n]} at {t:F1} s"; } } was[k][n] = q; }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} acts when it starts, stops and turns", far[0] > 0.1f && far[1] > 0.1f && far[2] > 0.1f && pop < 12 && low > 0.1f, $"head up to {far[0]:F2}, {far[1]:F2}, {far[2]:F2} R from where the formulas alone have it; most a joint turns in a 60th of a second {pop:F1} degrees ({old:F1}) by {who}; head never under {low:F2} R");
        }
    }

    /// <summary>The clips in the water: swimming straight, a circle, going under, along under water and up again. The whole body takes part (how far head and tail stray from what the wave alone does) and nothing jumps.</summary>
    static void Waters(string root)
    {
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 4f, 50 })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var a = new Mover(rig, sp); var b = new Mover(rig, sp); float sea = 0, bed = -40 * r; var g = new Plane { H = (_, _) => bed };
            var far = new float[4]; float pop = 0, old = 0, slowly = MathF.Sqrt(MathF.Max(1, r / 4)); string who = ""; var was = new Quaternion[2][] { new Quaternion[rig.Names.Length], new Quaternion[rig.Names.Length] }; var bones = new List<int> { rig.Hips, rig.Spine1, rig.Spine2, rig.Chest, rig.Neck1, rig.Neck2, rig.Head }; if (rig.Tail.Length > 0) { bones.Add(rig.Tail[0]); bones.Add(rig.Tail[^1]); }
            float sunk = 0, v = 0; for (int i = 0; i < 60 * 24 * slowly; i++)
            {
                float t = i / 60f / slowly; m.In.MoveZ = 1; m.In.MoveX = 0; m.PrevYaw = m.Yaw; if (t is > 6 and < 10) m.Yaw += 0.7f / slowly / 60; float want = t is > 13 and < 18 ? 3 * r : 0; v += Math.Clamp((want - sunk) * 2 - 2.5f * v, -3 * r, 3 * r) / 60 / slowly; float d = v / 60; sunk = MathF.Max(0, sunk + d);
                m.Sunk = sunk; m.Depth = sea - bed; m.Vy = -d * 60; m.Y = sea - 1.25f * r - sunk; m.Air = false; m.SpeedNow = 1.2f * r; m.Vx = MathF.Sin(m.Yaw) * 1.2f * r; m.Vz = MathF.Cos(m.Yaw) * 1.2f * r; m.X += m.Vx / 60; m.Z += m.Vz / 60;
                Mover.Clips = true; a.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); Mover.Clips = false; b.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); Mover.Clips = true;
                int part = t is > 3 and < 6 ? 0 : t is > 6 and < 9 ? 1 : t is > 13 and < 16 ? 2 : t > 18 ? 3 : -1; if (part >= 0) { far[part] = MathF.Max(far[part], (a.Pose.P[rig.Head] - b.Pose.P[rig.Head]).Length()); if (rig.Tail.Length > 0) far[part] = MathF.Max(far[part], (a.Pose.P[rig.Tail[^1]] - b.Pose.P[rig.Tail[^1]]).Length()); }
                foreach (int n in bones) for (int k = 0; k < 2; k++) { var q = (k == 0 ? a : b).Pose.Turn[n]; if (i > 60) { float e = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(was[k][n], q)))) * 180 / MathF.PI; if (k == 1) old = MathF.Max(old, e); else if (e > pop) { pop = e; who = $"{rig.Names[n]} at {t:F1}"; } } was[k][n] = q; }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} acts in the water", a.Swim > 0.99f && far[1] > 0.08f && far[2] > 0.15f && far[3] > 0.08f && pop < 12, $"head or tail up to {far[0]:F2} R (straight), {far[1]:F2} (turn), {far[2]:F2} (going under), {far[3]:F2} (coming up) from the wave alone; most a joint turns in a 60th of a second {pop:F1} degrees ({old:F1}) by {who}");
        }
    }

    /// <summary>Out of the sea and into it, eight times each with another number and another moment (other glances, another phase of the stroke): braking where it runs aground used to press bow and neck down faster than the breath could lift them (SKRITCH R 40: mouth 0.01 R under the water).</summary>
    static void Shores(string root)
    {
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 4f, 40, 120 })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); float worst = 9; string at = "";
            foreach (bool ashore in new[] { true, false }) for (int seed = 0; seed < 8; seed++)
            {
                var w = new World(5); Monster m = null; for (int k = 0; k <= seed; k++) { m = w.Add(new Monster(sp, 0, -0.37f * seed * r, r)); m.Alive = k == seed; } var mv = new Mover(rig, sp); float sea = Island.Plate, tilt = ashore ? 0.22f : -0.22f; var g = new Plane { H = (_, z) => Math.Clamp(sea + tilt * (z - (ashore ? 8 : 9) * r), sea - 6 * r, sea + 9 * r) };
                for (int i = 0; i < 60 * 120 && m.Z < (ashore ? 13 : 24) * r; i++)
                {
                    m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); float h = g.H(m.X, m.Z); m.Air = false; m.Depth = MathF.Max(0, sea - h); m.Y = MathF.Max(h, sea - 1.25f * r); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, World.Dt); if (i < 120) continue;
                    float o = (mv.ToWorld(mv.Pose.P[rig.Head] + Vector3.Transform(rig.Mouth, mv.Pose.Q[rig.Head])).Y - sea) / r; if (o < worst) { worst = o; at = $"{(ashore ? "ashore" : "into the sea")}, number {seed}, {i / 60f:F1} s, {m.Depth / r:F2} R deep"; }
                }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} keeps its mouth out of the water at every shore", worst > 0.07f, $"never nearer than {worst:F2} R in 16 ways ({at})");
        }
    }

    /// <summary>A small one that walks: how long no foot stands, and how long one sees it, the lowest sole more than 0.05 R up. For those on two legs it cannot be nothing at the speed and the steps a second the rules give them: a step at R 0.4 is 3.6 R long and a foot covers 1.7 to 1.9 R of ground, so 48 to 52 % is the least without sliding or a crouch.</summary>
    static void Aloft(string root)
    {
        foreach (var (sp, r0, none, seen) in new[] { (Species.Ferrox, -1f, 0.31f, 0.08f) /* below 0: a run; the machine stamps */, (Species.Ferrox, -2, 0.2f, 0.02f), (Species.Ferrox, -4, 0.15f, 0.02f), (Species.Ferrox, -20, 0, 0), (Species.Skritch, 0.4f, 0.37f, 0.1f), (Species.Skritch, 1, 0.18f, 0.02f), (Species.Skritch, 2, 0.12f, 0.02f), (Species.Skritch, 3, 0.12f, 0.02f), (Species.Gormaul, 0.4f, 0.24f, 0.06f), (Species.Gormaul, 1, 0.04f, 0.02f), (Species.Ferrox, 0.4f, 0.55f, 0.45f), (Species.Ferrox, 1, 0.41f, 0.22f), (Species.Ferrox, 3, 0.35f, 0.1f), (Species.Deepmaw, 0.4f, 0.4f, 0.43f), (Species.Deepmaw, 1, 0.22f, 0.21f), (Species.Deepmaw, 3, 0.2f, 0.14f) })
        {
            float r = MathF.Abs(r0); string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = Load(file, sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Plane { H = (_, _) => Island.Plate }; int n = 0, up = 0, high = 0;
            for (int i = 0; i < 60 * 14; i++)
            {
                m.In.MoveZ = 1; m.In.Run = r0 < 0; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < 240) continue; n++; bool any = false; float low = 9;
                for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; any |= mv.Feet[k].Down; low = MathF.Min(low, (mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new Vector3(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])).Y - Island.Plate) / r); }
                if (!any) up++; if (low > 0.05f) high++;
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} {(r0 < 0 ? "runs" : "walks")} close to the ground", up <= none * n && high <= seen * n, $"no foot stands {100f * up / n:F0} % of the time (limit {100 * none:F0}), every sole more than 0.05 R up {100f * high / n:F0} % ({100 * seen:F0})");
        }
    }
}
