#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Survival for two over a bad line, both played by the test runner of core/Modes/Survival.cs, which on the guest sees only what its own PC shows.</summary>
public static class OnFoot
{
    public static void Run(Action<bool, string, string> ok, uint seed, float length, bool knock, double delay = 0.15)
    {
        Console.WriteLine($"-- survival for two, seed {seed}, {length} s{(knock ? ", one is knocked down and helped up" : "")}; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, 3 % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = 0.03 }; var set = new PartySetup { Kind = PartyKind.Survive, Players = 2, Rivals = 2, Length = length, Truce = 20, Seed = seed }.Fit(); var again = PartySetup.Read(set.Write())!;
        World hw = set.Build(), gw = again.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; var gs = new WorldSim(gw, false, null, again); var g = new GuestSession(L.Guest(), gs, 0, 5); Survival A = hs.Foot!, B = gs.Foot!; ok(A.Spots.Count > 100 && A.Spots.Count == B.Spots.Count && A.Spots.SequenceEqual(B.Spots), "the same cars and lids on both PCs", A.Spots.Count.ToString());
        Runner? ra = null, rb = null; Person own = new(); var truth = new Dictionary<int, (float x, float z, bool down, Hunt[] mood, float[] mx)>(); double off = 0, worst = 0, hoff = 0; int looks = 0, moods = 0, hl = 0, downs = 0, seenDown = 0, helpT = 0; bool done = false; int start = -1, gstart = -1;
        for (int i = 0; i < (length + 90) * 60; i++)
        {
            L.Now += 1 / 60.0; PlayerInput me = default, you = default; if (hs.Stage == PartyPhase.Lobby && hs.Seated == 2 && i > 120) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) start = H.Tick; if (gs.Stage == PartyPhase.Play && gstart < 0) gstart = (int)Math.Floor(g.ViewTick);
            if (hs.Stage == PartyPhase.Play) { ra ??= new Runner(A, 0.8f, seed); ra.Step(World.Dt); me = WorldSim.Pack(A.Person); if (knock && !done && A.Elapsed > 12 && A.People[1].Under <= 0) { done = true; Person p = A.People[1]; Monster m = A.Hunters[0].M; m.X = p.X; m.Z = p.Z; m.R = 1.6f; m.Mass = Growth.MassOf(m.R); p.Safe = 0; m.Vx = 2; m.SpeedNow = 2; A.Hunters[0].BlindTill = A.Elapsed + 20; } }
            if (gs.Stage == PartyPhase.Play && B.People.Count > 1) { rb ??= new Runner(B, 0.8f, seed + 9, B.People[1]); rb.Step(World.Dt); you = WorldSim.Pack(B.People[1]); if (knock && done && A.People[1].Down) you = default; }
            H.Input = me; H.Step(); hw.Events.Clear(); if (A.People.Count > 1) truth[H.Tick] = (A.People[0].X, A.People[0].Z, A.People[1].Down, A.Hunters.Select(h => h.State).ToArray(), A.Hunters.Select(h => h.M.X).ToArray()); if (A.People.Count > 1 && A.People[1].Down) { downs++; if (A.People[1].Help > 0) helpT++; }
            g.Input = you; g.Update(1 / 60.0); if (g.State == GuestState.Playing) { gs.Show(g); gw.Events.Clear(); if (B.People.Count > 1 && B.People[1].Down) seenDown++; if (gs.Stage == PartyPhase.Play && truth.TryGetValue((int)Math.Floor(g.ViewTick), out var t)) { looks++; double d = Math.Sqrt(Math.Pow(t.x - B.People[0].X, 2) + Math.Pow(t.z - B.People[0].Z, 2)); if (d > 3 && truth.TryGetValue((int)Math.Floor(g.ViewTick) + 1, out var n1) && truth.TryGetValue((int)Math.Floor(g.ViewTick) - 1, out var n0) && Math.Abs(n1.x - n0.x) + Math.Abs(n1.z - n0.z) > 3) d = 0; /* through a manhole in this very step */ if (d > 3) for (int back = 0; back < 10; back++) { /* or while two or three packets were lost: the guest cannot know yet, and has to stand exactly where the friend went down */ int at = (int)Math.Floor(g.ViewTick) - back; if (!truth.TryGetValue(at, out var p1) || !truth.TryGetValue(at - 1, out var p0) || Math.Abs(p1.x - p0.x) + Math.Abs(p1.z - p0.z) <= 3) continue; if (Math.Abs(p0.x - B.People[0].X) + Math.Abs(p0.z - B.People[0].Z) < 0.2) d = 0; break; } off += d; worst = Math.Max(worst, d); for (int h = 0; h < t.mood.Length; h++) { hl++; hoff += Math.Abs(t.mx[h] - B.Hunters[h].M.X); if (B.Hunters[h].State != t.mood[h]) moods++; } } }
            if (hs.Stage == PartyPhase.Over && gs.Stage == PartyPhase.Over) break;
        }
        ok(start > 0 && start == gstart, "both begin at the same step", $"{start} and {gstart}"); string T(WorldSim s) => s.End + ": " + string.Join(", ", s.Standings.Select(q => $"{q.Place}. player {q.Actor - WorldSim.OnFoot} {(q.PeakR > 0 ? "rescued" : q.Alive ? "alive" : "dead")} {q.Devoured:0.0} s, down {q.Falls}, helped {q.Kills}")); ok(hs.Stage == PartyPhase.Over && T(hs) == T(gs) && hs.Standings.Count == 2, "the same end and the same table", T(hs) + (T(gs) == T(hs) ? "" : " / " + T(gs)));
        ok(looks > 600 && off / Math.Max(1, looks) < 0.1 && worst < (A.Lids > 0 ? 200 : 3), "the friend walks where the host has them", $"{off / Math.Max(1, looks):0.000} m off on average, at most {worst:0.00}{(A.Lids > 0 ? $", {A.Lids} times through a manhole" : "")}"); ok(moods < hl / 200 && hoff / Math.Max(1, hl) < 0.2, "the monsters too, and they hunt the same", $"{hoff / Math.Max(1, hl):0.000} m, {moods} of {hl} looks in another mood; {A.Chases} chases, {A.Searches} searches, {A.Alarms} alarms, {A.FlaresThrown} flares, {A.Lids} lids; on the guest {B.Chases}, {B.Searches}, {B.Alarms}, {B.FlaresThrown}, {B.Lids}");
        ok(A.Spots.SequenceEqual(B.Spots) && A.Alarms == B.Alarms && A.FlaresThrown == B.FlaresThrown && A.Chases == B.Chases, "  the same cars have rung, the same numbers", ""); ok(g.Corrections < 60 && g.LargestCorrection < (A.Lids > 0 ? 200 : 6), "  its own legs answer at once", $"{g.Corrections} corrections, largest {g.LargestCorrection:0.00} m"); if (knock) ok(downs > 60 && seenDown > 60 && A.Person.Helped >= 1 && A.People[1].Falls >= 1, "knocked down, seen on both, helped up", $"down for {downs / 60.0:0.0} s on the host, {seenDown / 60.0:0.0} s in the guest's picture, {helpT / 60.0:0.0} s of help"); ok(g.Misread == 0, "  every snapshot is read to its very end", $"{g.Misread} not"); ok(H.LargestPacket <= NetConst.MaxPacket, "  packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / L.Now / 1000:0} kbit/s");
    }
}
