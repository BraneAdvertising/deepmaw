#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>What seldom happens in the other tests is made to happen here: the siren, a tank and a flying machine destroyed, and hunters that come for a swimmer. Each guest must hear and see it at the step at which it happened, in the same place.</summary>
public static class Forces
{
    sealed class Doing : ISystem { public Action Do = () => { }; public void Step(World w, float dt) => Do(); }
    static readonly EventKind[] Kinds = { EventKind.Siren, EventKind.Wreck, EventKind.Fin, EventKind.Lunge, EventKind.Maul, EventKind.Beaten, EventKind.Boom };
    public static void Run(Action<bool, string, string> ok)
    {
        Console.WriteLine("-- the siren, wrecks and hunters of the sea on guests: one player in the town, two far out at sea, 150 to 180 ms each way, 3 % lost, 120 s"); World Make() { var w = new World(7); Populate.Town(w); return w; }
        var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; World hw = Make(); float far = 0; for (float a = hw.Island.R0; a < 3000 && far == 0; a += 20) if (Island.Sea - hw.Island.HeightAt(a, 0) > 40) far = a;
        var hs = new WorldSim(hw, true, (s, k) => s == 0 ? new Monster((Species)k, hw.Island.CoastAt(1.2f) * 0.36f, 230, 5, 0) { GrowthMul = 0 } : new Monster((Species)k, far + 60, s * 150, 5, 0) { GrowthMul = 0 }); var H = new HostSession(L.Host, hs, 3, 0, new byte[] { 1 }); hs.SeenBy = H.SeenBy;
        var S = new[] { new WorldSim(Make(), false), new WorldSim(Make(), false) }; var G = S.Select((s, i) => new GuestSession(L.Guest(), s, i + 1, (ulong)i + 9)).ToArray(); var told = new List<(EventKind k, int tick, float x, float z, int who, int whom)>(); var heard = new[] { new List<(EventKind k, double view, float x, float z, int who, int whom)>(), new() };
        var hunters = new Dictionary<int, (bool on, Beast kind, Chase mood, float x, float y, float z, float health)[]>(); int looks = 0, other = 0, moods = 0; double off = 0, most = 0; bool tank = false, plane = false; int falls = 0; MethodInfo kill = typeof(Army).GetMethod("Kill", BindingFlags.Instance | BindingFlags.NonPublic)!;
        hs.Army!.March = true; var men = new Dictionary<int, (bool on, float x, float z, bool down)[]>(); int manLooks = 0, manOther = 0, manMost = 0, rifles = 0, lying = 0; double manOff = 0, manWorst = 0; int now = 0, bite = -1, biteTick = 0, hostHeld = 0; var held = new int[2]; var ghost = new int[2]; hw.Systems.Add(new Doing { Do = () =>   /* inside a step, as when a ray hits */
        {
            if (now is > 1000 and < 1060) { /* the ray into the nearest car */ Crowd c = hw.Crowd; Monster m = hw.Monsters[0]; int near = Enumerable.Range(0, c.Cars).Where(q => c.Wreck[q] == 0 && hw.Food.Alive[c.CarFood[q]]).MinBy(q => MathF.Abs(c.Cx[q] - m.X) + MathF.Abs(c.Cz[q] - m.Z)); ref Beam b = ref hs.Brawl[0].Beam; b.Lit = true; b.Hit = -1; b.Width = 1; b.X = m.X; b.Y = m.Y + 1.7f * m.R; b.Z = m.Z; b.ToX = c.Cx[near]; b.ToY = c.Cy[near] + 0.7f; b.ToZ = c.Cz[near]; hw.Fights = hs.Brawl; /* a match tells the world this, here there is none */ typeof(Crowd).GetMethod("Scorched", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(c, new object[] { hw, World.Dt }); hw.Fights = null; b.Lit = false; }
            int i = now; Vehicle[] U = hs.Army!.Units; if (i > 1500 && !tank) { int k = Array.FindIndex(U, v => v.Live && v.Kind == Unit.Tank); if (k >= 0) { kill.Invoke(hs.Army, new object[] { k, U[k], hw.Monsters[0] }); tank = true; } } if (i > 1800 && !plane) { int k = Array.FindIndex(U, v => v.Live && v.Flies && v.Y > 8); if (k >= 0) { kill.Invoke(hs.Army, new object[] { k, U[k], hw.Monsters[0] }); plane = true; } }
            if (i > 2400 && bite < 0 && i % 60 == 0) { int k = Array.FindIndex(U, v => v.Live && v.Flies && v.Falling < 0); if (k >= 0) { Monster m = hw.Monsters[0]; m.R = MathF.Max(m.R, 8); Vehicle v = U[k]; v.X = v.PrevX = m.X + MathF.Sin(m.Yaw) * m.R; v.Z = v.PrevZ = m.Z + MathF.Cos(m.Yaw) * m.R; v.Y = v.PrevY = m.Y + m.R; hs.Brawl[0].BitAt = hw.Time; bite = k; biteTick = H.Tick; } }
        } });
        for (int i = 0; i < 120 * 60; i++)
        {
            now = i; L.Now += 1 / 60.0; if (i == 600) { Monster m = hw.Monsters[0]; m.R = 8; m.Mass = Growth.MassOf(8); } Command Swim(Monster m, int seat) { float x = far + 60 - m.X, z = seat * 150 + 40 * MathF.Sin(i / 300f) - m.Z, d = MathF.Sqrt(x * x + z * z) + 1; return new Command { MoveX = x / d, MoveZ = z / d }; }
            H.Input = default; H.Step(); foreach (var e in hw.Events) if (Array.IndexOf(Kinds, e.Kind) >= 0 && i > 300) told.Add((e.Kind, H.Tick, e.X, e.Z, e.Actor, e.Target)); hw.Events.Clear(); hw.Breaking.Blows.Clear(); hw.Breaking.Landed.Clear(); men[H.Tick] = hs.Army!.Soldiers.Select(q => (q.Live, q.X, q.Z, q.Down >= 0)).ToArray(); manMost = Math.Max(manMost, hs.Army!.Soldiers.Count(q => q.Live)); hunters[H.Tick] = hs.Hunters!.All.Select(h => (h.Live, h.Kind, h.Mood, h.X, h.Y, h.Z, h.Health)).ToArray();
            if (bite >= 0 && hostHeld == 0 && hw.Monsters[0].Ate.Food == Army.EatenFlyer(bite)) hostHeld = H.Tick;
            for (int k = 0; k < 2; k++)
            {
                GuestSession g = G[k]; WorldSim s = S[k]; if (hostHeld > 0 && g.ViewTick > hostHeld && g.ViewTick < hostHeld + 60 && s.World.Monsters.Count > 0) { if (s.World.Monsters[0].Ate.Food == Army.EatenFlyer(bite)) { if (held[k] == 0) held[k] = (int)g.ViewTick; if (s.Army!.Units[bite].Live) ghost[k]++; } } g.Input = g.State != GuestState.Playing || s.World.Monsters.Count <= g.Actor ? default : WorldSim.Pack(Swim(s.World.Monsters[g.Actor], k + 1)); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; s.Show(g); foreach (var e in s.World.Events) if (Array.IndexOf(Kinds, e.Kind) >= 0 && g.ViewTick > 300) heard[k].Add((e.Kind, g.ViewTick, e.X, e.Z, e.Actor, e.Target)); foreach (var e in s.World.Events) if (e.Kind == EventKind.Rifle) rifles++; s.World.Events.Clear(); if (i > 900 && men.TryGetValue((int)Math.Floor(g.ViewTick), out var B)) for (int q = 0; q < B.Length; q++) { Soldier h = s.Army!.Soldiers[q]; if (!B[q].on && !h.Live) continue; manLooks++; if (B[q].on != h.Live) { manOther++; continue; } if (h.Down >= 0) lying++; double d = Math.Sqrt(Math.Pow(B[q].x - h.X, 2) + Math.Pow(B[q].z - h.Z, 2)); manOff += d; manWorst = Math.Max(manWorst, d); } foreach (Vehicle v in s.Army!.Units) if (v.Live && v.Falling >= 0) falls++;
                if (i > 600 && hunters.TryGetValue((int)Math.Floor(g.ViewTick), out var A)) for (int q = 0; q < A.Length; q++) { Hunter h = s.Hunters!.All[q]; if (!A[q].on && !h.Live) continue; looks++; if (A[q].on != h.Live) { other++; continue; } if (A[q].mood != h.Mood || A[q].kind != h.Kind) moods++; double d = Math.Sqrt(Math.Pow(A[q].x - h.X, 2) + Math.Pow(A[q].y - h.Y, 2) + Math.Pow(A[q].z - h.Z, 2)); off += d; most = Math.Max(most, d); }
            }
        }
        ok(hostHeld > 0 && held.All(h => h >= hostHeld && h < hostHeld + 5) && ghost.All(q => q == 0), "a helicopter bitten out of the air is in the jaws on every guest too", $"held at step {hostHeld}, seen at {held[0]} and {held[1]}; pictures in which it still flew besides {ghost[0]} and {ghost[1]}");
        for (int k = 0; k < 2; k++)
        {
            int missing = 0, wrong = 0, late = 0; double end = G[k].ViewTick - 1; var mine = heard[k].ToList(); foreach (var t in told) { if (t.tick > end) continue; int j = mine.FindIndex(q => q.k == t.k && q.who == t.who && q.whom == t.whom && Math.Abs(q.view - t.tick) < 60); if (j < 0) { missing++; Console.WriteLine($"   missing: {t} of {string.Join(" ", heard[k].Where(q => q.k == t.k))}"); continue; } if (Math.Abs(mine[j].x - t.x) + Math.Abs(mine[j].z - t.z) > 0.01) wrong++; if (mine[j].view - t.tick > 3) late++; mine.RemoveAt(j); }
            ok(missing == 0 && wrong == 0 && late == 0 && mine.Count == 0, $"guest {k + 1} hears of all of it at its step and in its place", $"{missing} missing, {wrong} elsewhere, {late} late, {mine.Count} too many");
        }
        ok(manMost >= 12 && manLooks > 5000 && manOther < manLooks / 50 && manOff / Math.Max(1, manLooks) < 0.6, "soldiers walk where the host has them", $"up to {manMost}, {manLooks} looks, {manOff / Math.Max(1, manLooks):0.00} m off on average, at most {manWorst:0.0}, {100.0 * manOther / Math.Max(1, manLooks):0.0} % there on one side only, lying in {lying} looks"); ok(rifles > 50 && hs.Army!.Rifles > 25, "  and fire", $"{hs.Army!.Rifles} bursts on the host, {rifles} seen on both guests together"); ok(H.LargestPacket <= NetConst.MaxPacket, "  packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / 2 / 120 / 1000} kbit/s to each guest");
        string all = string.Join(", ", Kinds.Select(q => $"{q} {told.Count(t => t.k == q)}")); ok(Kinds.Take(5).Append(EventKind.Boom).All(q => told.Any(t => t.k == q)) && tank && plane, "all of it did happen", all); ok(falls > 10, "  a machine that was hit is seen falling", $"{falls} pictures");
        ok(looks > 1000 && other < looks / 50 && off / Math.Max(1, looks - other) < 0.6, "the hunters swim where the host had them at that step", $"{looks} looks, {off / Math.Max(1, looks - other):0.00} m off on average, at most {most:0.0}, {100.0 * other / Math.Max(1, looks):0.0} % there on one side only, {100.0 * moods / Math.Max(1, looks):0.0} % in another mood");
    }
}
