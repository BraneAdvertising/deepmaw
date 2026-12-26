#nullable enable
using System;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Hunted: one player is the monster (core/Modes/Prey.cs, core/Net/PreyNet.cs).</summary>
public static class Hunts
{
    public static void Run(Action<bool, string, string> ok, double delay = 0.15, double loss = 0.03, bool offer = false)
    {
        const int n = 3; Console.WriteLine($"-- hunted: three, one is the monster {(offer ? "by choice" : "by turn")}; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Survive, Hunted = true, Turn = offer ? 0 : 1, Bulk = offer ? 0 : 1, Players = n, Length = 200, Truce = 2, Seed = 7 }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, n, 0, set.Write()); hs.Waiting = H.Waiting;
        var S = new WorldSim[n]; var G = new GuestSession?[n]; S[0] = hs; for (int i = 1; i < n; i++) { S[i] = new WorldSim(got.Build(), false, null, got); G[i] = new GuestSession(L.Guest(), S[i], 0, (ulong)i + 5); } bool offered = false; int start = -1; string bad = "", rows = ""; float leak = 0, own = 0, dashMost = 0; int full = -1; float ox = 0, oz = 0, hx = 0, hz = 0, qx = 0, qz = 0; bool locked = false, second = false, away = true; int me(int s) => s == 0 ? 0 : G[s]!.Seat; WorldSim? beast = null, prey = null, third = null; int ate = -1, ghosts = 0, stepsH = 0, stepsG = 0; float farG = 0; float speed = 0, x0 = 0, z0 = 0;
        for (int i = 0; i < 60 * 45; i++)
        {
            L.Now += 1 / 60.0; if (offer && !offered && i > 120 && G.Skip(1).FirstOrDefault(g => g!.Seat == 1 && g.State == GuestState.Playing) is { } wants) { offered = true; wants.Card(8 + (int)Species.Gormaul, "Bo"); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == n && i > 200) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) { start = i; int b = Enumerable.Range(0, n).First(s => me(s) == 1); beast = S[b]; prey = S[0]; third = S[3 - b]; if (hs.Monsters != 1) bad += $" the monster is seat {hs.Monsters}, not 1;"; } int t = start < 0 ? -1 : i - start; var f = hs.Foot!; var m = f.Hunters[0].M; var p = f.People[0]; var o = f.People[2];
            if (t == 0) { Find(hw, p, out ox, out oz, out hx, out hz, out qx, out qz); }
            if (t >= 0) { foreach (var q in f.People) q.Safe = 9; void Put(Person q, float x, float z) { q.X = x; q.Z = z; q.Y = hw.Island.HeightAt(x, z); q.Vx = q.Vz = 0; } int part = t / 240; if (part < 7) { m.X = m.PrevX = ox; m.Z = m.PrevZ = oz; m.Y = m.PrevY = hw.Island.HeightAt(ox, oz); } if (part != 7) Put(o, ox - (part == 8 ? 260 : 60), oz); bool dash = part == 1 && t % 240 is >= 120 and < 135; bool cover = part == 2 || part == 1 && !dash; if (part != 7) Put(p, cover ? hx : qx, cover ? hz : qz); p.Under = part == 3 ? 2 : 0; p.Crouch = part == 4 ? 1 : 0;
                if (part == 6) { Put(p, ox + (qx - ox) / Dist(ox, oz, qx, qz) * 4, oz + (qz - oz) / Dist(ox, oz, qx, qz) * 4); Put(o, p.X + 1, p.Z + 1); } if (part == 7 && t % 240 == 0) { p.Safe = o.Safe = 0; } if (part >= 7) { p.Safe = 0; } if (t == 7 * 240 - 1) { x0 = m.X; z0 = m.Z; } }
            for (int s = 0; s < n; s++)
            {
                PlayerInput q = default; if (t >= 0 && S[s] == beast) { float yaw = MathF.Atan2(qx - ox, qz - oz) + (t / 240 == 5 ? MathF.PI : 0); q.AimYaw = (ushort)(int)((yaw < 0 ? yaw + Num.Tau : yaw) * 65536 / Num.Tau); if (t / 240 == 6 && t % 240 is >= 180 and < 186) q.Buttons |= WorldSim.Sweep; if (t / 240 is 7 or 8) { q.MoveX = (sbyte)(100 * MathF.Sin(yaw)); q.MoveZ = (sbyte)(100 * MathF.Cos(yaw)); if (t % 20 < 6) q.Buttons |= WorldSim.Bite; } }
                if (s == 0) { H.Input = q; H.Step(); if (t / 240 == 8) stepsH += hw.Events.Count(e => e.Kind == EventKind.Step && e.Actor == hs.Foot!.Hunters[0].M.Id); hw.Events.Clear(); } else { G[s]!.Input = q; G[s]!.Update(1 / 60.0); if (G[s]!.State != GuestState.Playing) continue; S[s].Show(G[s]!); if (t / 240 == 8 && t % 240 > 30 && S[s] == third) { stepsG += S[s].World.Events.Count(e => e.Kind == EventKind.Step && e.Actor == m.Id); var y = S[s].Foot!; farG = MathF.Max(farG, Dist(y.Hunters[0].M.X, y.Hunters[0].M.Z, y.People[2].X, y.People[2].Z)); } S[s].World.Events.Clear(); }
            }
            if (t > 60) foreach (WorldSim w in S) if (w.Foot!.People[1].Here) ghosts++; if (offer && t == 5 && m.Species != Species.Gormaul) bad += " another monster than chosen;"; if (t < 0) continue; int k = t / 240, u = t % 240; float glow = beast!.Glows[0]; leak = MathF.Max(leak, MathF.Max(prey!.Glows.Max(), third!.Glows.Max())); if (prey.Locks >= 0 || third.Locks >= 0) leak = 9; if (k < 5 && third.Spotted > 0 && k > 0) leak = 8;
            if (k == 0 && u > 130) { if (glow > 0 && full < 0) full = u; } if (u == 235 && k != 1 && k < 7) { bool want = k is 0 or 4 or 6; if (glow >= 1 != want || prey.Spotted >= 1 != want) bad += $" {Names[k]}: glow {glow:0.0}, the person knows {prey.Spotted:0.0};"; rows += $"{Names[k]} {glow:0.0}  "; } if (k == 1 && u > 60) dashMost = MathF.Max(dashMost, glow); if (k == 0 && u == 235) own = prey.Spotted;
            if (k == 6) { if (u == 175) locked = beast.Locks is 0 or 2; if (u == 175) ate = beast.Locks; if (u == 238) second = beast.Locks != ate && beast.Locks >= 0; } if (hs.Foot!.People.Any(q => !q.Alive) && speed == 0) speed = (t - 7 * 240) / 60f;
        }
        float r0 = PartySetup.Bulks[set.Bulk]; ok(MathF.Abs(set.Rules().StartR - r0) < 0.01f && got.Bulk == set.Bulk && Grown(set) is var gr && gr > r0 && gr < 2.05f * r0, "it begins as large as the host chose and grows to twice that at most", $"{r0} to {Grown(set):0.0} by eating all it can in a round");
        ok(bad == "", "seen in the open street and crouched, not behind a house, in a manhole or behind its back", rows + bad); ok(dashMost is > 0 and < 1, "a dash of a quarter of a second across a gap gives no full glow", $"at most {dashMost:0.00}"); ok(ghosts == 0, "who plays the monster no longer stands there as a person, on any PC", $"{ghosts} steps"); ok(stepsG > 0 && stepsG >= stepsH - 3 && farG > 200, "a friend far away hears and feels its steps", $"{stepsG} on the friend's PC, {stepsH} on the host, {farG:0} m off"); ok(leak == 0, "nobody but the monster's player is told of the glow", $"{leak}"); ok(locked && second, "the aim takes hold near by and goes to the next one", $"{ate}, then another"); ok(speed > 0 && away, "it can bite whom it holds", $"after {speed:0.0} s"); ok(G.Skip(1).All(g => g!.Misread == 0), "every snapshot is read to its very end", string.Join(" ", G.Skip(1).Select(g => g!.Misread)));
    }
    /// <summary>a monster that finds food without end, a whole round long</summary>
    static float Grown(PartySetup set) { World w = set.Build(); var s = new WorldSim(w, true, null, set); var f = s.Foot!; f.Waits = false; foreach (var p in f.People) { p.Gone = false; p.Safe = 1e6f; } var m = f.Hunters[0].M; f.Hunters[0].Played = true; for (int i = 0; i < 360 * 60 && f.Ending == Ending.None; i++) { m.Stomach += m.Mass * 0.02f; foreach (var p in f.People) p.Safe = 9; w.Step(); w.Events.Clear(); } return m.R; }
    static readonly string[] Names = { "street", "dash", "behind a house", "manhole", "crouched", "behind its back", "near" };
    static float Dist(float ax, float az, float bx, float bz) => MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
    /// <summary>a street place for the monster, one in plain sight 30 m off, one behind a house in the same direction</summary>
    static void Find(World w, Person p, out float ox, out float oz, out float hx, out float hz, out float qx, out float qz)
    {
        ox = p.X; oz = p.Z; hx = hz = qx = qz = 0; float y = w.Island.HeightAt(ox, oz); bool a = false, b = false; for (int k = 0; k < 72 && !(a && b); k++) { float s = MathF.Sin(k * Num.Tau / 72), c = MathF.Cos(k * Num.Tau / 72), x = ox + 30 * s, z = oz + 30 * c; if (!w.Town!.Solid(x, y + 1, z) && !w.Town.Blocks(ox, y + 1.5f, oz, x, y + 0.3f, z)) { if (!a) { a = true; qx = x; qz = z; } } }
        for (float d = 30; d < 90 && !b; d += 3) for (int k = -20; k <= 20 && !b; k++) { float yaw = MathF.Atan2(qx - ox, qz - oz) + k * 0.03f, x = ox + d * MathF.Sin(yaw), z = oz + d * MathF.Cos(yaw); if (!w.Town!.Solid(x, y + 1, z) && w.Town.Blocks(ox, y + 2.3f, oz, x, y + 1.6f, z) && w.Town.Blocks(ox, y + 2.3f, oz, x, y + 0.2f, z)) { b = true; hx = x; hz = z; } }
    }
}
