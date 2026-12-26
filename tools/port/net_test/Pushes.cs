#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>What pushes a guest's own body where its PC had not guessed it: for every cause how large the correction is and what the player sees of it. Seen is the change of the step from picture to picture that the host's own body does not make, in body sizes: a jump is a large one.</summary>
public static class Pushes
{
    public static readonly string[] Names = { "blow", "throw", "held or let go", "own dash", "hatched", "stomp, ray, blast", "nothing of these" }; static readonly List<float>[] size = Names.Select(_ => new List<float>()).ToArray(), seen = Names.Select(_ => new List<float>()).ToArray(); static readonly int[] put = new int[Names.Length];
    public static void Run(Action<bool, string, string> ok, float R, int secs = 90)
    {
        World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; World hw = Make(); var hs = new WorldSim(hw, true, (s, k) => { var m = WorldSim.Shore(hw, s, k, R); m.GrowthMul = 0; foreach (Power p in new[] { Power.Dash, Power.Sweep, Power.Ray, Power.Stomp }) m.Powers.SetLevel(p, 2); return m; }); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        var gs = Enumerable.Range(0, 3).Select(_ => new WorldSim(Make(), false)).ToArray(); var g = gs.Select((s, i) => new GuestSession(L.Guest(), s, i + 1, (ulong)i + 3)).ToArray(); var bots = Enumerable.Range(0, 4).Select(i => new Sparrer(i + 1)).ToArray(); var what = new Dictionary<(int who, int cause), int>(); /* the last step at which it happened */ var step = new Dictionary<(int tick, int who), (float x, float y, float z, bool alive)>();
        var way = new List<(int tick, float x, float y, float z)>[3]; var open = new List<(int cause, int until, float most)>[3]; for (int k = 0; k < 3; k++) { way[k] = new(); open[k] = new(); int q = k; g[k].Corrected = (tick, mine, truth, d, at) => { int who = g[q].Actor; float r = MathF.Max(0.1f, NetConst.Big(truth.Size)); if (d < 0.1f * r) return; int cause = 6, near = 45; for (int c = 0; c < 6; c++) if (what.TryGetValue((who, c), out int t) && t <= tick + 3 && tick - t < near) { near = tick - t; cause = c; } size[cause].Add(d / r); if (at) put[cause]++; open[q].Add((cause, 24, 0)); }; }
        var held = new int[8]; Array.Fill(held, -1); var lived = new bool[8]; for (int i = 0; i < secs * 60; i++)
        {
            L.Now += 1 / 60.0; H.Input = WorldSim.Pack(bots[0].Think(hw, hs, 0)); H.Step(); foreach (SimEvent e in hw.Events) { int v = e.Target; if (e.Kind is EventKind.Blow or EventKind.Sweep or EventKind.Counter && v >= 0) what[(v, 0)] = H.Tick; if (e.Kind == EventKind.Throw && v >= 0) what[(v, 1)] = H.Tick; if (e.Kind is EventKind.Quake or EventKind.Blast or EventKind.Impact or EventKind.Land) foreach (Monster m in hw.Monsters) if (m.Id != e.Actor && MathF.Abs(m.X - e.X) + MathF.Abs(m.Z - e.Z) < 8 * R) what[(m.Id, 5)] = H.Tick; } hw.Events.Clear();
            foreach (Monster m in hw.Monsters) { step[(H.Tick, m.Id)] = (m.X, m.Y, m.Z, m.Alive); if (hs.Brawl[m.Id] is not { } f) continue; if (f.Holder != held[m.Id]) what[(m.Id, 2)] = H.Tick; held[m.Id] = f.Holder; if (f.DashT > 0) what[(m.Id, 3)] = H.Tick; if (m.Alive && !lived[m.Id]) what[(m.Id, 4)] = H.Tick; lived[m.Id] = m.Alive; }
            for (int k = 0; k < 3; k++)
            {
                if (g[k].State == GuestState.Playing) g[k].Input = WorldSim.Pack(bots[k + 1].Think(gs[k].World, gs[k], g[k].Actor)); g[k].Update(1 / 60.0); if (g[k].State != GuestState.Playing) continue; gs[k].Show(g[k]); gs[k].World.Events.Clear(); if (gs[k].World.Monsters.Count <= g[k].Actor) continue; Monster me = gs[k].World.Monsters[g[k].Actor]; var w = way[k]; if (!me.Alive) { w.Clear(); open[k].Clear(); continue; } w.Add((g[k].Tick, me.X, me.Y, me.Z)); if (w.Count > 3) w.RemoveAt(0); if (w.Count < 3) continue;
                float jx = w[2].x - 2 * w[1].x + w[0].x, jy = w[2].y - 2 * w[1].y + w[0].y, jz = w[2].z - 2 * w[1].z + w[0].z, j = MathF.Sqrt(jx * jx + jy * jy + jz * jz) / MathF.Max(0.1f, me.R); for (int o = open[k].Count - 1; o >= 0; o--) { var (c, n, m) = open[k][o]; m = MathF.Max(m, j); if (n == 0) { seen[c].Add(m); open[k].RemoveAt(o); } else open[k][o] = (c, n - 1, m); }
            }
        }
        /* what a push looks like where nothing is guessed: on the host */ foreach (Monster m in hw.Monsters) for (int t = 300; t < H.Tick - 3; t++) if (step.TryGetValue((t, m.Id), out var a) && step.TryGetValue((t + 1, m.Id), out var b) && step.TryGetValue((t + 2, m.Id), out var c) && a.alive && b.alive && c.alive) { float x = c.x - 2 * b.x + a.x, y = c.y - 2 * b.y + a.y, z = c.z - 2 * b.z + a.z; host.Add(MathF.Sqrt(x * x + y * y + z * z) / m.R); }
        ok(g.All(q => q.State == GuestState.Playing), $"four of R {R} fight, all stay in", "");
    }
    static readonly List<float> host = new(); static float At(List<float> l, double p) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[(int)Math.Min(s.Count - 1, p * s.Count)]; }
    /// <summary>Three bad lines for each size. Judged is what one correction in 100 shows (0.17 to 0.22 on six times three lines before the shorter fights, 0.18 to 0.25 after), not the worst one: the worst of 1,500 was over 0.35 on 8 of 20 lines before the fights became shorter and on 9 of 20 after, and the host's own bodies jerk by 0.36 to 0.39 at worst themselves (266e550b). The worst has a wide limit, against a real jump.</summary>
    public static void All(Action<bool, string, string> ok)
    {
        int was = BadLine.Seed, more = int.Parse(Environment.GetEnvironmentVariable("SHIFT") ?? "0"); for (int k = 0; k < 3; k++) foreach (var (r, s) in new[] { (3f, 5), (5f, 6), (14f, 7), (40f, 8) }) { BadLine.Seed = s + 100 * (k + more); Run(ok, r); } BadLine.Seed = was; Table();
        var all = seen.SelectMany(l => l).ToList(); float usual = At(all, 0.99), top = At(all, 1); ok(put.Sum() == 0 && size[0].Count > 150 && size[1].Count > 15, "who is hit or thrown is never put somewhere else at once", $"{put.Sum()} of {size.Sum(l => l.Count)} corrections"); ok(usual < 0.3f && top < 0.8f, "a correction glides: one in 100 jerks by less than 0.3 of a body from picture to picture", $"one in 100 {usual:0.000}, at most {top:0.000} of {all.Count}; the host's own bodies at most {At(host, 1):0.000}");
    }
    static void Table() { for (int c = 0; c < Names.Length; c++) Console.WriteLine($"PUSH {Names[c],-18} {size[c].Count,5} corrections, middle {At(size[c], 0.5):0.00}, one in twenty {At(size[c], 0.95):0.00}, at most {At(size[c], 1):0.00} bodies; put there at once {put[c]}; seen: change of step middle {At(seen[c], 0.5):0.000}, one in twenty {At(seen[c], 0.95):0.000}, at most {At(seen[c], 1):0.000} bodies"); Console.WriteLine($"PUSH the host's own bodies: change of step, one in a hundred {At(host, 0.99):0.000}, one in a thousand {At(host, 0.999):0.000}, at most {At(host, 1):0.000} bodies"); }
}
