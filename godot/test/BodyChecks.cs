using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Numerics; using System.Text; using System.Text.Json; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>What the feet of the posed skeleton really do (kaiju lane; the web's tools/test/gait.js): slip of the ball of a standing foot, clearance, speed of the head, cost, garbage.</summary>
static class BodyChecks
{
    sealed class Plane : IGround { public Func<float, float, float> H = (_, _) => Island.Plate; public float HeightAt(float x, float z, float y) => H(x, z); }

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
    static string Root() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; return d?.FullName; }

    public static void Run()
    {
        string root = Root(); if (root == null) { Check("body: models found", false, "no assets/kaiju"); return; } var rigs = Enumerable.Range(0, 4).Select(f => Load($"{root}/assets/kaiju/deepmaw_f{f}.glb", Species.Deepmaw)).ToArray();
        foreach (float r in new[] { 0.4f, 1.4f, 8, 40 }) foreach (string act in new[] { "walk", "turn", "stop", "hill", "down", "kerbs" }) One(rigs[Growth.Form(r)], r, act);
        {   // cost and garbage
            var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, 8)); var mv = new Mover(rigs[2], Species.Deepmaw); var g = new Plane(); m.In.MoveZ = 1; for (int i = 0; i < 300; i++) { m.Step(w, World.Dt); w.Events.Clear(); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); }
            long a = GC.GetAllocatedBytesForCurrentThread(); var t = Stopwatch.StartNew(); for (int i = 0; i < 4000; i++) { m.In.MoveX = MathF.Sin(i * 0.01f); m.In.MoveZ = MathF.Cos(i * 0.01f); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); } double ms = t.Elapsed.TotalMilliseconds / 4000; a = GC.GetAllocatedBytesForCurrentThread() - a - 40 /* the watch */;
            Check("body: a pose costs little and makes no garbage", ms < 0.1 && a == 0, $"{ms:F4} ms, {a} bytes");
        }
    }

    static void One(Rig rig, float r, string act)
    {
        var w = new World(5); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); var mv = new Mover(rig, Species.Deepmaw); var g = new Plane(); float base0 = Island.Plate;
        g.H = act switch { "hill" => (_, z) => base0 + 0.35f * z, "down" => (_, z) => base0 - 0.35f * z, "kerbs" => (_, z) => base0 + 0.15f * r * (((int)MathF.Floor(z / (1.7f * r)) % 3 + 3) % 3), _ => (_, _) => base0 };
        var last = new Vector3[4]; var stood = new bool[4]; float slip = 0, way = 0, low = 9, clear = 9, jerk = 0, short1 = 0, bend = 9; int n = 0, steps = 0, both = 0; Vector3 head = default, hv = default; var hist = new List<float>(); int warm = 60 * 3, dur = 60 * 4;
        for (int i = 0; i < warm + dur; i++)
        {
            bool on = i >= warm; m.In.MoveX = 0; m.In.MoveZ = 1; if (act == "stop" && on) m.In.MoveZ = 0; if (act == "turn") { m.In.MoveZ = on ? 0 : 0; if (on) { m.In.MoveX = i < warm + dur / 2 ? 1 : -1; } }
            float x0 = m.X, z0 = m.Z; m.Step(w, World.Dt); w.Events.Clear(); m.Y = MathF.Max(m.Y, base0); m.Air = false; float y = g.H(m.X, m.Z); mv.Update(m, g, m.X, y, m.Z, m.Yaw, m.R, World.Dt); if (!on) { for (int k = 0; k < 4; k++) stood[k] = false; continue; }
            way += MathF.Sqrt((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0)) / r; n++; int down = 0;
            for (int k = 0; k < 2; k++)
            {
                var l = rig.Limbs[k]; ref var f = ref mv.Feet[k]; var ball = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Ball, mv.Pose.Q[l.End])); float h = (ball.Y - g.H(ball.X, ball.Z)) / r; if ((mv.Landed >> k & 1) != 0) steps++;
                if (f.Down) { down++; if (stood[k]) slip += new Vector2(ball.X - last[k].X, ball.Z - last[k].Z).Length() / r; if (act is not "kerbs") short1 = MathF.Max(short1, MathF.Abs(h)); }
                low = MathF.Min(low, h); if (f.Air is > 0.3f and < 0.7f && act is "walk") clear = MathF.Min(clear, h); last[k] = ball; stood[k] = f.Down;
                var knee = mv.Pose.P[l.Lower] - (mv.Pose.P[l.Upper] + mv.Pose.P[l.End]) / 2; bend = MathF.Min(bend, knee.Z);
            }
            if (down == 0) both++; var hd = (mv.ToWorld(mv.Pose.P[rig.Head]) - new Vector3(m.X, 0, m.Z)) / r; if (n > 1) { var v = (hd - head) * 60; if (n > 2) hist.Add((v - hv).Length()); hv = v; } head = hd;
        }
        hist.Sort(); jerk = hist[(int)(hist.Count * 0.995f)]; float per = act is "turn" or "stop" ? n / 60f : MathF.Max(0.1f, way); string info = $"slip {slip / per:F3}, steps/s {steps * 60f / n:F2}, speed {way * 60 / n:F2} R/s, lowest {low:F3}, off the ground {short1:F3}, swing {(clear > 8 ? 0 : clear):F3}, flight {both * 100 / n} %, jerk {jerk:F2}, knee {bend:F2}";
        bool finite = float.IsFinite(slip + low + jerk + mv.Pose.Hips.Y), ok = finite && slip / per < (act == "turn" ? r < 2 ? 0.8f : 0.25f /* a light body spins round in half a second */ : act is "hill" or "down" ? 0.2f : 0.1f) && low > (act == "kerbs" ? -0.2f : -0.05f) && jerk < (r < 2 ? act == "turn" ? 12 : 5 : 1.5f) && bend > -0.06f && (act != "walk" || clear > 0.06f) && (r < 5 || both == 0);
        Check($"body: DEEPMAW R {r} {act}", ok, info);
    }
}
