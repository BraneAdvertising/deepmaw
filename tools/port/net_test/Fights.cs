#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Four players fight each other over a bad line. Every beginning and end of a fall, a hold, a throw, a shoving match, a sweep, a ray and a bite is written down with its step on the host and on every guest, and compared.</summary>
public static class Fights
{
    /// <summary>begun and broken off, or stopped and begun again, within four steps: between two snapshots</summary>
    static bool Short(List<(int who, int what, bool on, int tick, int before)> l, (int who, int what, bool on, int tick, int before) h) => l.Any(e => e.who == h.who && e.what == h.what && e.on != h.on && Math.Abs(e.tick - h.tick) < 5);
    public static void Run(Action<bool, string, string> ok, float R, double delay, double jit, double loss, bool grow = false, int secs = 120)
    {
        Console.WriteLine($"-- fights: four players of R {R}, {delay * 1000:0} to {(delay + jit) * 1000:0} ms each way, {loss * 100:0} % lost, {secs} s"); World Make() { var w = new World(7); Scatter.Fill(w); return w; }
        var L = new BadLine { Delay = delay, Jitter = jit, Loss = loss }; World hw = Make(); var hs = new WorldSim(hw, true, (s, k) => { var m = WorldSim.Shore(hw, s, k, R); if (!grow) m.GrowthMul = 0; foreach (Power p in new[] { Power.Dash, Power.Sweep, Power.Ray, Power.Stomp }) m.Powers.SetLevel(p, 2); return m; }); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        var gs = Enumerable.Range(0, 3).Select(_ => new WorldSim(Make(), false)).ToArray(); var ends = gs.Select(_ => L.Guest()).ToArray(); var g = gs.Select((s, i) => new GuestSession(ends[i], s, i + 1, (ulong)i + 3)).ToArray(); var bots = Enumerable.Range(0, 4).Select(i => new Sparrer(i + 1)).ToArray(); var hb = new FightBook(); var gb = gs.Select(_ => new FightBook()).ToArray(); double leap = 0; string when = ""; var leapsAll = new List<(double d, double at, int k, string what, float corr)>(); var hlast = new (float x, float z)[4]; double hostMost = 0; string hostWhen = ""; string bf(Fighter f) => string.Join("+", Enumerable.Range(0, 7).Where(q => FightBook.Is(f, q)).Select(q => FightBook.Names[q])) + $" dash {f.DashT:0.0} air {f.M.Air}"; int moments = 0, seen = 0; var last = new (float x, float z)[3]; int own = 0, answered = 0; var dead = new int[3]; var free = new HashSet<(int, int)>(); var health = new Dictionary<(int, int), int>(); int hOff = 0, hN = 0;
        for (int i = 0; i < secs * 60; i++)
        {
            L.Now += 1 / 60.0; H.Input = WorldSim.Pack(bots[0].Think(hw, hs, 0)); H.Step(); foreach (SimEvent e in hw.Events) if (e.Kind is EventKind.Blow or EventKind.Throw or EventKind.Tear or EventKind.Free) moments++; foreach (SimEvent e in hw.Events) if (e.Kind == EventKind.Bite && e.Actor > 0 && Enumerable.Range(0, 3).Any(d => free.Contains((e.Actor, H.Tick - d)))) own++; hw.Events.Clear(); hb.Look(hs, H.Tick); for (int q = 0; q < Math.Min(4, hw.Monsters.Count); q++) { Monster hm = hw.Monsters[q]; double hd = Math.Sqrt((hm.X - hlast[q].x) * (hm.X - hlast[q].x) + (hm.Z - hlast[q].z) * (hm.Z - hlast[q].z)); if (i > 180 && hm.Alive && hd > hostMost && hd < 200) { hostMost = hd; hostWhen = $"{L.Now:0.0} s, {bf(hs.Brawl[q])}"; } hlast[q] = (hm.X, hm.Z); } for (int a = 0; a < hw.Monsters.Count; a++) health[(H.Tick, a)] = hs.Actor(a).Health;
            for (int k = 0; k < 3; k++)
            {
                if (g[k].State == GuestState.Playing) g[k].Input = WorldSim.Pack(bots[k + 1].Think(gs[k].World, gs[k], g[k].Actor)); g[k].Update(1 / 60.0); if (g[k].State != GuestState.Playing) continue; gs[k].Show(g[k]); int v = (int)Math.Floor(g[k].ViewTick); if (i > 180) gb[k].Look(gs[k], v, g[k].Actor); foreach (SimEvent e in gs[k].World.Events) if (e.Kind is EventKind.Blow or EventKind.Throw or EventKind.Tear or EventKind.Free) seen++;
                if (gs[k].World.Monsters.Count <= g[k].Actor) continue; Monster me = gs[k].World.Monsters[g[k].Actor]; if ((g[k].Input.Buttons & WorldSim.Bite) != 0 && gs[k].Brawl[me.Id].Able) free.Add((me.Id, g[k].Tick)); if (!me.Alive) dead[k] = i; if (i > 180 && me.Alive && i - dead[k] > 90) { double d = Math.Sqrt((me.X - last[k].x) * (me.X - last[k].x) + (me.Z - last[k].z) * (me.Z - last[k].z)); leapsAll.Add((d, L.Now, k, bf(gs[k].Brawl[me.Id]), g[k].LargestCorrection)); if (d > leap) { leap = d; when = $"{L.Now:0.0} s, {bf(gs[k].Brawl[me.Id])}"; } } last[k] = (me.X, me.Z);
                foreach (SimEvent e in gs[k].World.Events) if (e.Kind == EventKind.Bite && e.Actor == g[k].Actor) answered++; gs[k].World.Events.Clear();
                foreach (Monster m in gs[k].World.Monsters) if (m.Alive && m.Id != g[k].Actor && health.TryGetValue((v, m.Id), out int hh)) { hN++; if (Math.Abs(hh - m.Health * 1000) > 60) hOff++; }
            }
        }
        ok(g.All(q => q.State == GuestState.Playing), "all stay in", $"views {string.Join(" ", g.Select(q => q.ViewLag * 1000 / 60))} ms back, largest packet {H.LargestPacket} bytes, {H.BytesOut * 8 / 1000 / secs / 3} kbit/s to each guest, next state not there yet in {string.Join(" ", g.Select(q => (100.0 * q.Starved / q.Pictures).ToString("0.0")))} % of the pictures, {g[0].Clock}");
        for (int k = 0; k < 7; k++) foreach (bool on in new[] { true, false })
            {
                int n = 0, miss = 0, extra = 0, worst = 0, off = 0; double sum = 0; int end = H.Tick - 120; for (int q = 0; q < 3; q++) { var mine = gb[q].L.Where(e => e.what == k && e.on == on).ToList(); foreach (var h in hb.L) { if (h.what != k || h.on != on || h.tick < 260 || Short(hb.L, h) || h.tick > end || h.who == g[q].Actor && k >= 4) continue; n++; int best = -1; for (int j = 0; j < mine.Count; j++) if (mine[j].who == h.who && Math.Abs(mine[j].tick - h.tick) < 20 && (best < 0 || Math.Abs(mine[j].tick - h.tick) < Math.Abs(mine[best].tick - h.tick))) best = j; if (best < 0) { miss++; continue; } int d = FightBook.Off(mine[best], h.tick); sum += d; worst = Math.Max(worst, d); if (d > 1) off++; mine.RemoveAt(best); } extra += mine.Count(e => e.tick is >= 280 && e.tick < end - 20 && !hb.L.Any(h => h.who == e.who && h.what == k && h.on == on && Math.Abs(h.tick - e.tick) < 8)); }
                ok(miss + extra <= n / 50 && off <= (k < 4 ? 0 : Math.Max(1, n / 50)), $"{FightBook.Names[k]} {(on ? "begins" : "ends")} on the same step", $"{n} compared, on average {(n > miss ? sum / (n - miss) : 0):0.00} and at most {worst} steps apart, {miss} not shown, {extra} shown that were none");
            }
        ok(seen >= 0.95 * 3 * moments, "blows, throws, torn parts are heard everywhere", $"{moments} on the host, {seen / 3.0:0} on a guest, late {gs.Sum(s => s.LateMoments)}"); ok(answered > 0.85 * own && answered < 1.3 * own + 5, "an own bite answers in the same picture (a few are shown that the host refuses: it was held or dazed already)", $"{answered} shown at once, {own} on the host"); ok(hOff < hN / 50, "the others' health", $"off by more than 6 % in {100.0 * hOff / Math.Max(1, hN):0.0} % of the pictures"); Console.WriteLine($"   host itself most {hostMost:0.00} m a step at {hostWhen}; guests over 3 m: {leapsAll.Count(q => q.d > 3)}, largest: " + string.Join("; ", leapsAll.OrderByDescending(q => q.d).Take(6).Select(q => $"{q.d:0.0} at {q.at:0.00} g{q.k} {q.what}"))); ok(leap < 0.6 * R + 0.5, "nobody's own body leaps", $"at most {leap:0.00} m from picture to picture, body of {R} m, at {when}");
        for (int k = 0; k < 3; k++) g[k].Input = default; for (int i = 0; i < 300; i++) { L.Now += 1 / 60.0; H.Input = default; H.Step(); hw.Events.Clear(); for (int k = 0; k < 3; k++) { g[k].Input = default; g[k].Update(1 / 60.0); gs[k].Show(g[k]); gs[k].World.Events.Clear(); } }
        ok(gs.All(s => s.WorldHash() == hs.WorldHash() && WorldSim.ListOf(s.World) == WorldSim.ListOf(hw)), "the same list of things afterwards, torn flesh and all", $"{hw.Food.Count} things"); Console.WriteLine($"     falls {string.Join(" ", hw.Monsters.Select(m => hs.Brawl[m.Id].Falls))}, swallowed {string.Join(" ", hs.Swallowed.Take(4))}, R {string.Join(" ", hw.Monsters.Select(m => m.R.ToString("0.0")))}, corrections {string.Join(" ", g.Select(q => $"{q.Corrections / (double)secs:0.0}/s max {q.LargestCorrection:0.0}"))}");
    }
}
