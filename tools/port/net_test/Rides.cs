#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;
using Making;

namespace Deepmaw.NetTest;

/// <summary>Four on one thing: who gets which place, a driver without delay, a helm that goes free (core/Net/Helm.cs).</summary>
public static class Rides
{
    public static void Run(Action<bool, string, string> ok, string words, double delay = 0.15, double loss = 0.03, uint seed = 7, bool full = false)
    {
        const int n = 4; Console.WriteLine($"-- four on \"{words}\"{(full ? ", balls and chairs all round" : "")}; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = n, Rivals = 1, Length = 300, Seed = seed }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, n, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana");
        var S = new WorldSim[n]; var G = new GuestSession?[n]; S[0] = hs; for (int i = 1; i < n; i++) { S[i] = new WorldSim(got.Build(), false, null, got); G[i] = new GuestSession(L.Guest(), S[i], WorldSim.MakerCard, (ulong)i + 5); }
        int start = -1, bodyId = -1, helm = -1, dropped = -1, freeAt = -1, took = -1, gaveTo = -1, pressed = -1; var card = new bool[n]; var last = new Dictionary<int, V>[n]; var speed = new Dictionary<int, V>[n]; for (int i = 0; i < n; i++) { last[i] = new(); speed[i] = new(); } int shakes = 0, frames = 0, apart = 0, checks = 0; float jerk = 0, slide = 0, far0 = 0, far = 0, hang = 0; bool two = false; string places = ""; float dx = 0, dz = 0; V began = default; int leftSeat = -1; Rider? rr = null;
        for (int i = 0; i < 60 * 75; i++)
        {
            L.Now += 1 / 60.0; for (int s = 1; s < n; s++) if (G[s]!.State == GuestState.Playing && !card[s]) { card[s] = true; G[s]!.Card(WorldSim.MakerCard, "P" + s); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == n && i > 150) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) start = i; int t = start < 0 ? -1 : i - start;
            var k = hs.Craft!; if (t >= 0) foreach (var q in k.Moods) { q.Hunter.M.X = 900; q.Hunter.M.Z = 900; q.Hunter.State = Hunt.Feed; } /* the monster is far away: this is about the ride */
            if (t == 30) { var p = hs.Foot!.People[0]; k.Charges(p, 100); (dx, dz) = Open(k, p); var r = k.Make(p, words, p.X + 3.5f * dx, p.Y, p.Z + 3.5f * dz, MathF.Atan2(dx, dz), out var m); if (r != Refused.None) { ok(false, "it was made", r.ToString()); return; } bodyId = m.Body.Id; began = m.Body.At; }
            if (Environment.GetEnvironmentVariable("WHERE") == "1" && t >= 0 && t % 40 == 0 && true) Console.WriteLine($"  {t} [{string.Join(" ", k.Doings.Riders.Select(r => r.Who + ":" + r.Place + (r.Steers ? "*" : "")))}] left {leftSeat}: thing {k.Things.Find(bodyId)?.At} up {k.Things.Find(bodyId)?.Turn.Up.Y:0.0}; " + string.Join(" ", hs.Foot!.People.Select(p => $"{p.No}({p.X:0.0} {p.Y:0.0} {p.Z:0.0}{(p.Here ? "" : " away")}{(k.Offer(p, out var ob, out var oh, out var ow) ? " " + ow + ob.Id : "")})")));
            var car = bodyId < 0 ? null : k.Things.Find(bodyId); var doing = k.Doings; Rider? at(int s) => doing.Riding(s);
            if (full && t == 1660 && car != null) { var p = hs.Foot!.People[0]; for (int a = 0; a < 8; a++) { k.Charges(p, 100); k.Make(p, a % 2 == 0 ? "ball" : "chair", car.At.X + 7 * MathF.Sin(a * 0.785f), p.Y, car.At.Z + 7 * MathF.Cos(a * 0.785f), a, out _); } }
            if (t == 100 && car != null) for (int s = 0; s < n; s++) { var p = hs.Foot!.People[s]; V seat = car.Stand.Place(k.Doings.Of(car).Nature.Places[0].At), side = car.Turn.Right * ((s & 1) == 0 ? 1.1f : -1.1f) + car.Turn.Ahead * (s < 2 ? 0.2f : -0.5f); p.X = seat.X + side.X; p.Z = seat.Z + side.Z; p.Y = hs.Foot.World.Island.HeightAt(p.X, p.Z); p.Vx = p.Vz = 0; }
            for (int s = 0; s < n; s++)
            {
                int me = s == 0 ? 0 : G[s]!.Seat; /* seats go by arrival */ if (dropped >= 0 && me == leftSeat) continue; me = Math.Max(0, me); PlayerInput q = default; float yaw = MathF.Atan2(dx, dz); if (t >= 0)
                {   /* all press in the same step, and again until they sit */ var mineOn = s == 0 ? at(0) : S[s].Craft!.Doings.Riding(me); if (t >= 160 && t < 600 && mineOn == null && (t + 1) % 40 < 4) { q.Buttons |= WorldSim.Sweep; if (pressed < 0) pressed = t; }
                    var steer = s == 0 ? at(0) is { Steers: true } : S[s].Craft!.Doings.Riding(me) is { Steers: true }; if (t > 600 && steer) { V u = car!.Turn.Ahead; float w = MathF.Atan2(u.X, u.Z) + 0.9f; /* round in a circle: there is room for that */ if (t < 1500) { q.MoveX = (sbyte)(127 * MathF.Sin(w)); q.MoveZ = (sbyte)(127 * MathF.Cos(w)); } if (t is >= 1600 and < 1604) q.Buttons |= WorldSim.Atomic; if (t > 1700) { q.MoveX = (sbyte)(127 * MathF.Sin(w)); q.MoveZ = (sbyte)(127 * MathF.Cos(w)); } if (t % 600 < 200) q.Buttons |= WorldSim.Run; } if (dropped >= 0 && t > dropped + 300 && !steer && mineOn != null && hs.Craft!.Doings.Riders.Where(r => r.Who != leftSeat && r.Who >= 0).Min(r => r.Who) == me && t % 40 < 4) q.Buttons |= WorldSim.Sweep; /* takes the wheel */ q.AimYaw = (ushort)(int)((yaw + s) * 65536 / Num.Tau);
                }
                if (s == 0) { H.Input = q; H.Step(); hw.Events.Clear(); continue; } G[s]!.Input = q; G[s]!.Update(1 / 60.0); if (G[s]!.State != GuestState.Playing) continue; S[s].Show(G[s]!); S[s].World.Events.Clear();
                var c = S[s].Craft!; if (bodyId >= 0 && c.Things.Find(bodyId) is { Gone: false } b && t > 620)
                {
                    for (int o = 0; o < n; o++) if (c.Doings.Riding(o) is { } r && r.On == b) { var p = S[s].Foot!.People[o]; slide = MathF.Max(slide, MathF.Max(MathF.Abs(p.X - r.At.X), MathF.Abs(p.Z - r.At.Z))); checks++; }
                    V v = (last[s].TryGetValue(0, out V was) ? b.At - was : V.Zero) * 60; last[s][0] = b.At; if (speed[s].TryGetValue(0, out V sp) && t > 640) { float j = (v - sp).Length; frames++; jerk = MathF.Max(jerk, j); if (j > 3) shakes++; } speed[s][0] = v;
                    if (S[s].Steering == bodyId && t is > 640 and < 1500) { /* how soon the driver's keys are seen */ apart++; }
                }
            }
            car = bodyId < 0 ? null : k.Things.Find(bodyId); if (car == null) { if (t > 100) { ok(false, "it is still there", $"gone after {t / 60f:0.0} s"); return; } continue; }
            var on = doing.Riders.Where(r => r.On == car && r.Who is >= 0 and < 4 && r.Hold.How != Grasp.Take).ToList(); two |= on.GroupBy(r => r.Place).Any(g => g.Count() > 1);
            if (t == 600) { helm = doing.Helm(car)?.Who ?? -1; places = string.Join(" ", on.OrderBy(r => r.Who).Select(r => $"{r.Who}:{r.Place}{(r.Steers ? "*" : "")}")); far0 = on.Count; began = car.At; } if (t > 600) far = MathF.Max(far, (car.At - began).Length);
            if (t == 1650) { gaveTo = doing.Helm(car)?.Who ?? -1; } if (t == 1950) { rr = doing.Helm(car); if (rr == null) break; leftSeat = rr.Who; if (leftSeat == 0) { doing.HandOver(0, on.First(r => r.Who != 0).Who); leftSeat = doing.Helm(car)!.Who; } } if (t == 2050) { dropped = t; } if (dropped >= 0 && freeAt < 0 && doing.Helm(car) == null) freeAt = t; if (dropped >= 0 && t > dropped + 300 && took < 0 && doing.Helm(car) is { } nh && nh.Who != leftSeat) took = nh.Who;
            if (dropped >= 0) foreach (var p in hs.Foot!.People) if (at(p.No) == null && !p.Air && p.Y > k.Floor(p.X, p.Y + 0.3f, p.Z) + 1.5f) hang++;
        }
        ok(helm >= 0 && far0 >= 2 && !two, "pressed in the same step: one at the helm, the others along, nobody on another's place", $"{far0} of 4 on it, seat:place {places}"); ok(far > 8, "it was driven", $"{far:0} m"); ok(gaveTo >= 0 && gaveTo != helm, "the helm was handed over", $"{helm} to {gaveTo}");
        ok(slide < 0.01f && checks > 500, "whoever is along is where the thing is shown", $"at most {slide:0.000} m beside its place in {checks} looks"); ok(frames > 1000 && shakes < frames / 100, "it runs evenly on every screen", $"{shakes} of {frames} pictures with a change of speed of more than 3 m/s, at most {jerk:0.0}");
        int hw1 = G.Skip(1).Sum(g => 0) + S.Skip(1).Sum(s => s.HelmWords), bad = S.Skip(1).Sum(s => s.HelmWrong); ok(hw1 > 100, "the driver's own PC works out where it is", $"{hw1} words of the host, {bad} set it right by more than 5 cm, at most {S.Skip(1).Max(s => s.HelmFar):0.00} m"); ok(freeAt > 0 && took >= 0 && hang == 0, "the driver's line is gone: the helm goes free, somebody takes it, nobody hangs in the air", freeAt < 0 ? "never free" : $"free after {(freeAt - dropped) / 60f:0.0} s, taken by {took}, {hang} in the air"); ok(G.Skip(1).All(g => g!.Misread == 0), "every snapshot is read to its very end", string.Join(" ", G.Skip(1).Select(g => g!.Misread)));
    }
    /// <summary>the way with the most room before it; the one it goes already if that is free</summary>
    static (float, float) Open(Maker k, Person p, int but = -1, float gx = 0, float gz = 0)
    {
        float Room(float s, float c) { float d = 1; bool Free(float x, float z) => !k.Town!.Solid(x, p.Y + 1, z) && k.World.Island.HeightAt(x, z) is var h && h > 0.6f && MathF.Abs(h - k.World.Island.HeightAt(p.X, p.Z)) < 3; while (d < 60 && Free(p.X + s * d + 1.6f * c, p.Z + c * d - 1.6f * s) && Free(p.X + s * d - 1.6f * c, p.Z + c * d + 1.6f * s)) d += 1; return d; }
        if (but >= 0 && Room(gx, gz) > 22) return (gx, gz); float best = -1, bx = 0, bz = 1; for (int a = 0; a < 24; a++) { float s = MathF.Sin(a * MathF.Tau / 24), c = MathF.Cos(a * MathF.Tau / 24), d = Room(s, c) + 8 * (s * gx + c * gz); if (d > best) { best = d; bx = s; bz = c; } } return (bx, bz);
    }
}
/// <summary>Requests of more than one thing: who sits in what, what is tied, over the net.</summary>
public static class Plans
{
    static readonly string[] Asked = { "bus with a clown at the wheel", "car full of cats", "a rope between two trees", "a row of ducks", "mother duck leading ducklings", "tower of cakes", "cage over the monster", "penguin on a turtle", "dog that throws balls", "camp fire", "snowman", "machine that copies itself" };
    public static void Run(Action<bool, string, string> ok, double delay = 0.15, double loss = 0.03)
    {
        Console.WriteLine($"-- {Asked.Length} requests of several things; {delay * 1000:0} to {delay * 1000 + 30:0} ms, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = 2, Rivals = 1, Length = 300, Seed = 7 }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana"); var gs = new WorldSim(got.Build(), false, null, got); var g = new GuestSession(L.Guest(), gs, WorldSim.MakerCard, 5);
        int start = -1, looks = 0, other = 0, far = 0, seats = 0, wrongOn = 0, ties = 0, wrongTie = 0, made = 0; double off = 0; bool card = false; string no = ""; var pose = new Dictionary<int, Dictionary<int, (V at, int on, float size, ulong print)>>(); var tied = new Dictionary<int, int>(); int riders = 0, wrongRider = 0; var who = new Dictionary<int, int>();
        for (int i = 0; i < 60 * 100; i++)
        {
            L.Now += 1 / 60.0; if (g.State == GuestState.Playing && !card) { card = true; g.Card(WorldSim.MakerCard, "Bo"); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == 2 && i > 150) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) start = i; int t = start < 0 ? -1 : i - start; var k = hs.Craft!; if (t >= 0) foreach (var q in k.Moods) { q.Hunter.M.X = 900; q.Hunter.M.Z = 900; q.Hunter.State = Hunt.Feed; }
            if (t >= 30 && (t - 30) % 420 == 0 && (t - 30) / 420 < Asked.Length) { foreach (var b in k.Things.All) b.Gone = true; var p = hs.Foot!.People[0]; k.Charges(p, 100); string s = Asked[(t - 30) / 420]; Refused r = Refused.Place; for (int a = 0; a < 16 && r == Refused.Place; a++) r = k.Make(p, s, p.X + 5 * MathF.Sin(a * 0.4f), p.Y, p.Z + 5 * MathF.Cos(a * 0.4f), 0, out _); if (r != Refused.None) no += $" {s}: {r}"; else made++; }
            H.Step(); hw.Events.Clear(); var now = pose[H.Tick] = new(); foreach (var m in k.All) now[m.Body.Id] = (m.Body.At, m.Body.On?.Id ?? -1, m.Body.Size, m.Body.Piece ? 0 : Makes.Print(m.Body.Thing)); tied[H.Tick] = k.Ties.Count(q => !q.Gone); who[H.Tick] = k.Doings.Riders.Count(r => r.Who < 0);
            g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; gs.Show(g); gs.World.Events.Clear(); if (gs.Stage != PartyPhase.Play || !pose.TryGetValue((int)Math.Floor(g.ViewTick), out var then)) continue; pose.Remove((int)g.ViewTick - 60);
            foreach (var m in gs.Craft!.All) { var b = m.Body; if (!then.TryGetValue(b.Id, out var a) || b.Age < 0.3f) continue; looks++; double d = (a.at - b.At).Length; off += d; if (d > 1) far++; if (!b.Piece && a.print != 0 && a.print != Makes.Print(b.Thing)) { other++; if (other < 4) Console.WriteLine($"   differs: {m.Word} ({m.Text}) nth {m.Nth}"); } if (a.on >= 0) seats++; if (a.on != (b.On?.Id ?? -1)) wrongOn++; }
            int v = (int)Math.Floor(g.ViewTick); if (tied.TryGetValue(v, out int c)) { ties += c; if (c != gs.Craft.Ties.Count) wrongTie++; } if (who.TryGetValue(v, out int w)) { riders += w; if (w != gs.Craft.Doings.Riders.Count(r => r.Who < 0)) wrongRider++; }
        }
        ok(made >= Asked.Length - 1, "they were made", $"{made} of {Asked.Length}{no}"); ok(other == 0 && looks > 1000, "the same things on both PCs", $"{looks} looks, {other} differ"); ok(off / looks < 0.1 && far < looks / 50, "they are where the host has them", $"{off / looks:0.000} m off on average, {far} by more than 1 m"); ok(seats > 100 && wrongOn < looks / 100, "what sits in or on another does so on both", $"{seats} looks at one that sits, {wrongOn} otherwise"); ok(ties > 50 && wrongTie < 30, "what is tied is tied on both", $"{ties} steps with a rope, {wrongTie} otherwise"); ok(riders > 100 && wrongRider < 60, "made things that have a place have it on both", $"{riders}, {wrongRider} otherwise"); ok(g.Misread == 0, "every snapshot is read to its very end", $"{g.Misread}, largest packet {H.LargestPacket}");
    }
}
