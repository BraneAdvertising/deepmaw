#nullable enable
using System;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;
using Making;

namespace Deepmaw.NetTest;

/// <summary>A guest puts wings on, walks, flies, lands and takes them off (core/Modes/Maker/Hands.cs): the same on both screens, without delay for the one who flies; and words about the player bring a guest nothing either.</summary>
public static class Wears
{
    public static void Run(Action<bool, string, string> ok, string words = "wings on a backpack", double delay = 0.08, double loss = 0.03)
    {
        Console.WriteLine($"-- a guest wears \"{words}\"; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = 2, Rivals = 1, Length = 300, Seed = 7 }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana"); var gs = new WorldSim(got.Build(), false, null, got); var g = new GuestSession(L.Guest(), gs, WorldSim.MakerCard, 5);
        int start = -1, id = -1, seat = 1, seen = 0, off = 0, frames = 0, jumps = 0, hostFly = -1, guestFly = -1, hostDown = -1, guestDown = -1, me = 0; bool card = false, worn = false, wornSeen = false, taken = false, takenSeen = false; float high = 0, highSeen = 0, gap = 0, most = 0; V was = default, sp = default; bool hurt = false;
        for (int i = 0; i < 60 * 45; i++)
        {
            L.Now += 1 / 60.0; if (g.State == GuestState.Playing && !card) { card = true; g.Card(WorldSim.MakerCard, "Bo"); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == 2 && i > 150) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) start = i; int t = start < 0 ? -1 : i - start; var k = hs.Craft!; if (t >= 0) foreach (var q in k.Moods) { q.Hunter.M.X = 900; q.Hunter.M.Z = 900; q.Hunter.State = Hunt.Feed; }
            if (t < 0) { H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State == GuestState.Playing) { gs.Show(g); gs.World.Events.Clear(); } continue; }
            seat = Math.Max(1, g.Seat); var p = hs.Foot!.People[seat]; if (t == 30) { k.Charges(p, 100); Refused r = Refused.Place; Maker.Made? m = null; for (int a = 0; a < 16 && r == Refused.Place; a++) r = k.Make(p, words, p.X + 1.6f * MathF.Sin(a * 0.4f), p.Y, p.Z + 1.6f * MathF.Cos(a * 0.4f), 0, out m); if (r != Refused.None || m == null) { ok(false, "it was made", r.ToString()); return; } id = m.Body.Id; }
            if (id >= 0 && k.OnBack(p) == null && !worn && t % 40 == 0 && k.Things.Find(id) is { } lies) { p.X = lies.At.X + 0.6f; p.Z = lies.At.Z; p.Y = hw.Island.HeightAt(p.X, p.Z); }
            PlayerInput q1 = default; bool mine = gs.Craft?.OnBack(gs.Foot!.People[seat]) != null, up = gs.Craft?.Doings.Riding(seat) != null; if (t is > 100 and < 400 && !mine && t % 40 < 4) q1.Buttons |= WorldSim.Sweep; if (t is >= 400 and < 480) q1.MoveX = 127; if (t is >= 480 and < 484) q1.Buttons |= WorldSim.Jump; if (t is >= 480 and < 700) { q1.Buttons |= WorldSim.Run; q1.MoveX = 127; } if (t is >= 700 and < 1300 && up) q1.Buttons |= WorldSim.Down; if (t is >= 1400 and < 1404) q1.Buttons |= WorldSim.Sweep;
            g.Input = q1; H.Input = default; H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; gs.Show(g); gs.World.Events.Clear(); var c = gs.Craft!; var pg = gs.Foot!.People[seat]; if (id < 0) continue; var body = k.Things.Find(id); if (body == null) { ok(false, "it is still there", $"gone after {t / 60f:0.0} s"); return; }
            if (t == 390) { worn = k.OnBack(p) == body; wornSeen = c.OnBack(pg)?.Id == id; } bool fly = k.Doings.Riding(seat) != null; if (fly && hostFly < 0) hostFly = t; if (up && guestFly < 0) guestFly = t; if (hostFly > 0 && !fly && hostDown < 0) hostDown = t; if (guestFly > 0 && !up && guestDown < 0 && t > guestFly + 5) guestDown = t; float land = MathF.Max(0, hw.Island.HeightAt(p.X, p.Z)); high = MathF.Max(high, p.Y - land); highSeen = MathF.Max(highSeen, pg.Y - MathF.Max(0, hw.Island.HeightAt(pg.X, pg.Z))); hurt |= p.Winded > 0;
            if (t > 400 && t < 1400 && c.OnBack(pg) is { } b) { seen++; V at = b.Stand.Place(c.Doings.Of(b).Nature.Feet * b.Size); float d = MathF.Max(MathF.Abs(at.X - pg.X), MathF.Abs(at.Z - pg.Z)); if (d > 0.3f) off++; gap = MathF.Max(gap, d); } V now = new(pg.X, pg.Y, pg.Z), v = (now - was) * 60; if (t > 420 && t < 1400) { frames++; float j = (v - sp).Length; if (j > 6) jumps++; most = MathF.Max(most, j); } was = now; sp = v; if (t == 1500) { taken = k.OnBack(p) == null && !body.Held; takenSeen = c.OnBack(pg) == null; me = 1; break; }
        }
        ok(worn && wornSeen, "the guest has it on the back, on both screens", $"host {worn}, guest {wornSeen}"); ok(high > 5 && highSeen > 5 && MathF.Abs(high - highSeen) < 2, "it flies on both screens", $"{high:0.0} m and {highSeen:0.0} m high, in the air after {(guestFly - 480) / 60f:0.00} s on its own screen"); ok(hostDown > 0 && guestDown > 0 && !hurt, "it lands on its feet and has it on still", $"down after {(hostDown - hostFly) / 60f:0.0} s and {(guestDown - guestFly) / 60f:0.0} s"); ok(seen > 700 && off < seen / 100, "the wings stay on the back", $"{off} of {seen} pictures more than 0.3 m off, at most {gap:0.00} m"); ok(jumps < frames / 50, "it runs evenly for the one who flies", $"{jumps} of {frames} pictures with a jerk of more than 6 m/s, at most {most:0.0}"); ok(me == 1 && taken && takenSeen, "taken off on both", $"{taken}, {takenSeen}"); ok(g.Misread == 0, "every snapshot is read to its very end", $"{g.Misread}");
    }
}
