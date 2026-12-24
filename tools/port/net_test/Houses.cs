#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Four players walk through the real town and eat their way through houses. After every step the list of all rooms of all houses on every guest is compared with the host's at that step; the fourth comes when half is done.</summary>
public static class Houses
{
    public static void Run(Action<bool, string, string> ok, float R, double delay, double jit, double loss, int secs = 60, bool spoil = false)
    {
        Console.WriteLine($"-- houses: four players of R {R} in the town, {delay * 1000:0} to {(delay + jit) * 1000:0} ms each way, {loss * 100:0} % lost, {secs} s{(spoil ? ", one PC computes differently" : "")}"); World Make() { var w = new World(7); Populate.Town(w); return w; }
        var L = new BadLine { Delay = delay, Jitter = jit, Loss = loss }; World hw = Make(); var hs = new WorldSim(hw, true, (s, k) => { float a = 1.2f + s * 0.25f, d = hw.Island.CoastAt(a) - 90; return new Monster((Species)k, MathF.Cos(a) * d, MathF.Sin(a) * d, R, a + MathF.PI) { GrowthMul = 0 }; }); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        var S = new List<WorldSim>(); var G = new List<GuestSession>(); var sums = new Dictionary<int, ulong>(); var then = new[] { new List<(int at, float x, float z, float[] px, float[] pz, float[] cx, float[] cz)>(), new() }; int compared = 0, wrong = 0, firstWrong = -1, late = 0, pictures = 0; double leap = 0; var last = new Dictionary<int, (float, float)>(); int rooms = 0; double off = 0, offMost = 0; int people = 0, far = 0;
        Command Walk(Monster m, int seat) { float a = 0.9f * seat + (float)L.Now * 0.05f, x = 230 * MathF.Cos(a) - m.X, z = 230 * MathF.Sin(a) - m.Z, d = MathF.Sqrt(x * x + z * z) + 1; return new Command { MoveX = x / d, MoveZ = z / d, Run = true }; }
        for (int i = 0; i < secs * 60 + 180; i++)
        {
            bool quiet = i >= secs * 60; if (S.Count < 2 && i == S.Count * 30 || S.Count == 2 && i == secs * 30) { var s = new WorldSim(Make(), false); if (WorldSim.ListOf(s.World) != WorldSim.ListOf(hw)) ok(S.Count == 2, "the same town", ""); S.Add(s); G.Add(new GuestSession(L.Guest(), s, S.Count, (ulong)S.Count + 3)); s.Compared = t => { if (!sums.TryGetValue(t, out ulong h)) return; compared++; if (h != s.TownHash()) { wrong++; if (firstWrong < 0) firstWrong = t; } }; }
            L.Now += 1 / 60.0; H.Input = quiet ? default : WorldSim.Pack(Walk(hw.Monsters[0], 0)); H.Step(); hw.Events.Clear(); hw.Breaking.Blows.Clear(); hw.Breaking.Landed.Clear(); sums[H.Tick] = hs.TownHash(); rooms = hw.Breaking.Houses.Values.Sum(h => h.Whole - h.Count);
            for (int k = 0; k < S.Count; k++)
            {
                GuestSession g = G[k]; WorldSim s = S[k]; g.Input = quiet || g.State != GuestState.Playing || s.World.Monsters.Count <= g.Actor ? default : WorldSim.Pack(Walk(s.World.Monsters[g.Actor], k + 1)); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; s.Show(g); s.World.Events.Clear(); s.World.Breaking.Blows.Clear(); s.World.Breaking.Landed.Clear();
                if (i > 600 && k < 2 && i % 10 == 0) { Monster m = s.World.Monsters[g.Actor]; Crowd a = hw.Crowd, b = s.World.Crowd; if (g.Tick - H.Tick is >= 0 and < 64) then[k].Add((g.Tick, m.X, m.Z, b.X.ToArray(), b.Z.ToArray(), b.Cx.ToArray(), b.Cz.ToArray())); }
                foreach (var t in k < 2 ? then[k].Where(t => t.at == H.Tick).ToArray() : []) { Crowd a = hw.Crowd; for (int q = 0; q < a.People + a.Cars; q++) { bool car = q >= a.People; int j = car ? q - a.People : q; if (!hw.Food.Alive[car ? a.CarFood[j] : a.PersonFood[j]]) continue; float x = car ? a.Cx[j] : a.X[j], z = car ? a.Cz[j] : a.Z[j]; if (Math.Abs(x - t.x) > 8 * R || Math.Abs(z - t.z) > 8 * R) continue; double d = Math.Sqrt(Math.Pow(x - (car ? t.cx[j] : t.px[j]), 2) + Math.Pow(z - (car ? t.cz[j] : t.pz[j]), 2)); off += d; people++; if (d > 3) far++; offMost = Math.Max(offMost, d); } then[k].Remove(t); }
                if (spoil && k == 0 && i == 700) { House h = s.World.Breaking.Houses.Values.First(q => q.Count > 20); for (int c = 0, n = 0; n < 5; c++) if (h.Take(c)) n++; }
                if (i > 300 && k < 2) { pictures++; if (s.TownTick < (int)Math.Floor(g.ViewTick)) late++; Monster m = s.World.Monsters[g.Actor]; if (last.TryGetValue(k, out var p)) leap = Math.Max(leap, Math.Sqrt((m.X - p.Item1) * (m.X - p.Item1) + (m.Z - p.Item2) * (m.Z - p.Item2))); last[k] = (m.X, m.Z); }
            }
        }
        int hit = hw.Breaking.Houses.Count, down = hw.Town.Buildings.Count(b => b.Down > 0); ok(hit > 10 && rooms > 200, "houses break", $"{hit} houses hit, {down} gone, {rooms} rooms");
        ok(spoil ? wrong < compared / 4 : wrong == 0 && compared > 4000, spoil ? "  a PC that has lost other rooms is set right" : "the same rooms on every guest after every step", $"{compared} comparisons, {wrong} differ{(firstWrong >= 0 ? ", first at step " + firstWrong : "")}, houses set right {string.Join(" ", S.Select(s => s.HousesSetRight))}");
        ok(S.All(s => s.TownHash() == hs.TownHash() && s.World.Town.Buildings.Select(b => b.Down > 0).SequenceEqual(hw.Town.Buildings.Select(b => b.Down > 0))) && G.All(g => g.State == GuestState.Playing), "at the end the same town, also for who came in the middle", $"hash {hs.TownHash():x}");
        ok(S.All(s => s.World.Breaking.Mounds.Sum() == hw.Breaking.Mounds.Sum()) && hw.Breaking.Mounds.Changes > 0, "the same heaps of rubble under everybody's feet", $"{hw.Breaking.Mounds.Volume:0} m3 in {hw.Breaking.Mounds.Changes} heaps; the guests: {string.Join(" ", S.Select(s => $"{s.World.Breaking.Mounds.Volume:0} in {s.World.Breaking.Mounds.Changes}"))}");
        ok(late < pictures / 50, "the houses keep up with the picture", $"behind in {100.0 * late / Math.Max(1, pictures):0.0} % of the pictures"); ok(leap < 0.25 * R + 0.5, "the own body walks through what it eats without leaps", $"at most {leap:0.00} m a picture, corrections {string.Join(" ", G.Select(g => $"{g.Corrections / (double)secs:0.0}/s max {g.LargestCorrection:0.00}"))} m");
        { Crowd c = hw.Crowd; Food f = hw.Food; int e = c.PersonFood.Count(i => !f.Alive[i]), v = c.CarFood.Count(i => !f.Alive[i]); ok(e + v > 5 && S.All(s => s.WorldHash() == hs.WorldHash()), "the same people and cars are eaten", $"{e} people, {v} cars, shown at once {S.Sum(s => s.MealsRight)}, given back {S.Sum(s => s.MealsWrong)}, {f.Count - f.Alive.AsSpan(0, f.Count).Count(true)} things in all"); ok(people > 100 && off / people < 1 && far < people / 10, "people and cars near a player are where the host has them at that moment", $"{off / Math.Max(1, people):0.00} m off on average, at most {offMost:0.0}, {100.0 * far / Math.Max(1, people):0.0} % by more than 3 m ({people} looks within 8 R)"); }
        ok(H.LargestPacket <= NetConst.MaxPacket, "packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / 1000 / secs / 3} kbit/s to each guest, {H.Log.Count} changes");
    }
}
