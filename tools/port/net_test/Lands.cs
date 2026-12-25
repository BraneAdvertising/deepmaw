#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Continents bitten off in pieces (core/Scale/Bites.cs) over a bad line: two players climb on two lands, a third comes when half is done. At every guest the same pieces are gone and the same ground stands as at the host.</summary>
public static class Lands
{
    public static void Run(Action<bool, string, string> ok, int secs = 80)
    {
        Console.WriteLine($"-- continents: host and guest climb from R 60 000 on two lands, 150 to 180 ms each way, 3 % lost, {secs} s, a third player comes in the middle"); World Make() { var w = new World(7); Populate.Town(w); w.Isles = new Isles(w, true); return w; }
        var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; World hw = Make(); var lands = hw.Isles!.All.Where(o => o.Bites != null).ToArray(); var food = hw.Food;
        var hs = new WorldSim(hw, true, (s, k) => { var o = lands[Math.Min(s, 2)]; return new Monster((Species)k, o.X + 0.3f * o.R0, o.Z, 60000, 1); }); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        /* whoever looks for the nearest piece that fits, on its own list of what is there */
        Command Graze(World w, Monster m, int seat) { var f = w.Food; float best = float.MaxValue, tx = 0, tz = 0; foreach (var o in w.Isles!.All) if (o.Bites != null) foreach (int e in o.Bites.Food) { if (!f.Alive[e] || f.Size[e] > 0.95f * m.MaxFood) continue; float x = f.X[e] - m.X, z = f.Z[e] - m.Z, d = MathF.Sqrt(x * x + z * z) + 1.5f * m.R * MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(x, z))); if (d < best) { best = d; tx = x; tz = z; } } float l = MathF.Sqrt(tx * tx + tz * tz) + 1; return new Command { MoveX = tx / l, MoveZ = tz / l, Run = true }; }
        var things = new Dictionary<int, ulong>(); ulong Sum(World w) { ulong h = 14695981039346656037; foreach (var o in w.Isles!.All) if (o.Bites != null) foreach (int e in o.Bites.Food) h = (h ^ (w.Food.Alive[e] ? 1u : 0u)) * 1099511628211; return h; }
        /* the word that a piece is gone counts when it arrives, a moment before the picture gets there: the guest must have a land the host had between then and now */
        bool Had(WorldSim s) { ulong h = Sum(s.World); for (int t = s.TownTick; t <= H.Tick; t++) if (things.TryGetValue(t, out ulong v) && v == h) return true; return false; }
        var S = new List<WorldSim>(); var G = new List<GuestSession>(); int compared = 0, wrong = 0, goneThen = 0, joined = -1, caught = -1; double leap = 0; (float x, float z, float r)? was = null; var way = new Command[4];
        for (int i = 0; i < secs * 60 + 240; i++)
        {
            bool quiet = i >= secs * 60; if (S.Count == 0 && i == 0 || S.Count == 1 && i == secs * 30) { var s = new WorldSim(Make(), false); S.Add(s); G.Add(new GuestSession(L.Guest(), s, S.Count, (ulong)S.Count + 3)); if (S.Count == 2) { joined = i; goneThen = lands.Sum(o => o.Bites!.Food.Count - o.Bites.Left); } }
            L.Now += 1 / 60.0; if (i % 15 == 0 && hw.Monsters.Count > 0) way[0] = Graze(hw, hw.Monsters[0], 0); H.Input = quiet ? default : WorldSim.Pack(way[0]); H.Step(); hw.Events.Clear(); hw.Breaking.Blows.Clear(); hw.Breaking.Landed.Clear(); things[H.Tick] = Sum(hw);
            for (int k = 0; k < S.Count; k++)
            {
                GuestSession g = G[k]; WorldSim s = S[k]; bool plays = g.State == GuestState.Playing && s.World.Monsters.Count > g.Actor; if (plays && i % 15 == 0) way[k + 1] = Graze(s.World, s.World.Monsters[g.Actor], k + 1); g.Input = quiet || !plays ? default : WorldSim.Pack(way[k + 1]); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; s.Show(g); s.World.Events.Clear(); s.World.Breaking.Blows.Clear(); s.World.Breaking.Landed.Clear();
                if (k == 1 && caught < 0 && Had(s)) caught = i;
                if (k == 0 && i > 300 && i % 10 == 0) { compared++; if (!Had(s)) wrong++; }
                if (k == 0 && i > 300 && s.World.Monsters.Count > g.Actor) { var m = s.World.Monsters[g.Actor]; if (was is { } p) leap = Math.Max(leap, Math.Sqrt((m.X - p.x) * (m.X - p.x) + (m.Z - p.z) * (m.Z - p.z)) / m.R); was = (m.X, m.Z, m.R); }
            }
        }
        int gone = lands.Sum(o => o.Bites!.Food.Count - o.Bites.Left), touched = lands.Count(o => o.Bites!.Left < o.Bites.Food.Count); ok(gone > 150 && touched >= 2 && goneThen > 30, "the lands are bitten", $"{gone} pieces of {touched} lands gone, {goneThen} of them before the third came; R {string.Join(" ", hw.Monsters.Select(m => $"{m.R:0}"))}");
        for (int k = 0; k < S.Count; k++)
        {
            var w = S[k].World; var mine = w.Isles!.All.Where(o => o.Bites != null).ToArray(); int other = 0, uneven = 0, left = 0; for (int e = 0; e < food.Count; e++) if (Bites.Is(food.Kind[e]) && food.Alive[e] != w.Food.Alive[e]) other++; var r = new Rng(4); for (int o = 0; o < lands.Length; o++) { if (lands[o].Bites!.Left != mine[o].Bites!.Left || hw.Isles.There(lands[o].Food) != w.Isles.There(mine[o].Food)) left++; for (int n = 0; n < 60; n++) { float x = lands[o].X + r.Range(-1.3f, 1.3f) * lands[o].R0, z = lands[o].Z + r.Range(-1.3f, 1.3f) * lands[o].R0; if (hw.Island.HeightAt(x, z) != w.Island.HeightAt(x, z)) uneven++; } }
            ok(other == 0 && uneven == 0 && left == 0 && G[k].State == GuestState.Playing, k == 0 ? "the guest has the same pieces gone and stands on the same ground" : "so has the one who came late", $"{other} pieces, {uneven} of {60 * lands.Length} heights, {left} lands differ{(k == 1 ? $"; the same list {(caught - joined) / 60.0:0.0} s after it knocked" : "")}");
        }
        ok(wrong == 0 && compared > 200, "and at every moment of the climb, a land the host had a moment ago", $"{wrong} of {compared} comparisons differ"); ok(leap < 0.12, "the own body goes over the land without leaps", $"at most {leap:0.000} R in a picture, corrections {G[0].Corrections / (double)secs:0.0}/s"); ok(H.LargestPacket <= NetConst.MaxPacket, "packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / 1000 / secs / 2} kbit/s to each guest, {H.Log.Count} changes");
    }
    /// <summary>Somebody leaves the Earth. Who was there and who comes later see the ball that is left behind as the host does: its lands, and the bites in them.</summary>
    public static void Left(Action<bool, string, string> ok, int secs = 25)
    {
        Console.WriteLine("-- the Earth is left behind: 150 to 180 ms each way, 3 % lost, one guest from the start, one 10 s after"); World Make() { var w = new World(7); Populate.Town(w); w.Isles = new Isles(w, true); return w; }
        var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; World hw = Make(); var lands = hw.Isles!.All.Where(o => o.Bites != null).ToArray(); var hs = new WorldSim(hw, true, (s, k) => { var o = lands[Math.Min(s, 2)]; return new Monster((Species)k, o.X + 0.3f * o.R0, o.Z, 90000, 1); }); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        var S = new List<WorldSim>(); var G = new List<GuestSession>(); int left = -1, swallowed = 0, bites = 0; bool grown = false;
        for (int i = 0; i < (secs + 20) * 60; i++)
        {
            if (i == 0 || S.Count == 1 && left >= 0 && i == left + 600) { var s = new WorldSim(Make(), false); S.Add(s); G.Add(new GuestSession(L.Guest(), s, S.Count, (ulong)S.Count + 3)); }
            if (i == secs * 60) { var m = hw.Monsters[0]; m.R = m.PrevR = m.PeakR = 1.5e6f; m.Mass = Growth.MassOf(m.R); grown = true; bites = lands.Sum(o => o.Bites!.Food.Count - o.Bites.Left); }
            L.Now += 1 / 60.0; float a = i * 0.004f; H.Input = grown ? default : WorldSim.Pack(new Command { MoveX = MathF.Cos(a), MoveZ = MathF.Sin(a), Run = true }); H.Step(); hw.Events.Clear(); hw.Breaking.Blows.Clear(); hw.Breaking.Landed.Clear(); if (left < 0 && hw.Isles.Skies!.Out) left = i;
            for (int k = 0; k < S.Count; k++) { GuestSession g = G[k]; WorldSim s = S[k]; g.Input = grown || g.State != GuestState.Playing ? default : WorldSim.Pack(new Command { MoveX = MathF.Sin(a), MoveZ = MathF.Cos(a), Run = true }); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; s.Show(g); if (grown && i > secs * 60 + 5) foreach (var e in s.World.Events) if (e.Kind == EventKind.Eat && e.Actor >= 0 && e.Target >= 0 && (Bites.Is(s.World.Food.Kind[e.Target]) || s.World.Food.Kind[e.Target] == (byte)Isles.IsleKind) && left >= 0 && i > left + 60) swallowed++; s.World.Events.Clear(); s.World.Breaking.Blows.Clear(); s.World.Breaking.Landed.Clear(); }
        }
        int stand = lands.Count(o => hw.Isles.There(o.Food)); ok(left > 0 && bites > 30 && stand > 20 && lands.All(o => !hw.Food.Alive[o.Food]), "the host has left the Earth, with bites in its lands", $"{bites} bites, {stand} of {lands.Length} lands seen from outside");
        for (int k = 0; k < S.Count; k++)
        {
            var w = S[k].World; var mine = w.Isles!.All.Where(o => o.Bites != null).ToArray(); int other = 0, whole = 0, pits = 0; for (int o = 0; o < lands.Length; o++) { if (hw.Isles.There(lands[o].Food) != w.Isles.There(mine[o].Food)) whole++; if (!w.Isles.There(mine[o].Food)) continue; for (int e = 0; e < lands[o].Bites!.Food.Count; e++) { bool b = mine[o].Bites!.There(e); if (lands[o].Bites!.There(e) != b) other++; if (!b) pits++; } }
            ok(G[k].State == GuestState.Playing && w.Isles.Skies!.Out && other == 0 && whole == 0 && pits > 0, k == 0 ? "the guest who was there sees the same Earth from outside" : "so does the one who joins afterwards", $"{whole} of {lands.Length} lands and {other} pieces differ, {pits} pits");
        }
        ok(swallowed == 0, "to nobody do the lands seem eaten at that moment", $"{swallowed} meals"); ok(H.LargestPacket <= NetConst.MaxPacket, "packets", $"largest {H.LargestPacket} bytes, {H.Log.Count} changes");
    }
}
