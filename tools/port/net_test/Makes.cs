#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>The maker for two to four: the phrase and the seed travel, each PC makes the thing itself.</summary>
public static class Makes
{
    public static readonly string[] Phrases = { "piano", "ladder with wings", "domesticated winged ladder with saddle and reins", "camp fire", "glue", "battery", "angry lion", "breakdancing dog", "red car", "tiny pink elephant", "sofa with wings", "dragon that breathes fire", "piano that chases the monster", "wall", "anvil", "banana skin", "snowman that freezes the monster", "wooden house with a chimney", "octopus with a hat", "giant rubber duck", "umbrella", "net", "sleeping bear", "statue that scares the monster", "bicycle", "chair on a table", "zebra striped boat", "robot that throws balls", "three legged stool", "glowing jellyfish", "vending machine", "hippo that pushes the monster" };
    /// <summary>a print of all that matters in a thing: parts, places, stuff, weight</summary>
    public static ulong Print(Making.Thing t)
    {
        ulong h = 14695981039346656037; void F(float v) => h = (h ^ (uint)BitConverter.SingleToInt32Bits(v)) * 1099511628211; void V(Making.V v) { F(v.X); F(v.Y); F(v.Z); } V(t.Size); V(t.Balance); F(t.Weight); F(t.Danger); F(t.Speed); h = (h ^ (ulong)t.Use) * 1099511628211; h = (h ^ (ulong)(t.Deeds?.Count ?? 0)) * 1099511628211;
        foreach (var p in t.Parts) { V(p.Pose.At); V(p.Pose.Right); V(p.Pose.Up); V(p.Half); V(p.Middle); F(p.Weight); h = (h ^ p.Colour) * 1099511628211; h = (h ^ (ulong)p.Jobs) * 1099511628211; h = (h ^ (uint)p.Parent) * 1099511628211; } return h;
    }
    /// <summary>A cage over the monster: the guest has as many blows against its bars as the host, and it breaks there too.</summary>
    public static void Cage(Action<bool, string, string> ok)
    {
        Console.WriteLine("-- a cage for two; 150 to 180 ms each way, 3 % lost"); var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; var set = new PartySetup { Kind = PartyKind.Make, Players = 2, Rivals = 1, Length = 100, Seed = 7 }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana"); var gs = new WorldSim(got.Build(), false, null, got); var g = new GuestSession(L.Guest(), gs, 1, 6); bool carded = false, broke = false; Maker.Made? cage = null; int there = 0, late = 0; float since = 0;
        for (int i = 0; i < 90 * 60; i++)
        {
            L.Now += 1 / 60.0; if (g.State == GuestState.Playing && !carded) { carded = true; g.Card(WorldSim.MakerCard, "Bea"); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == 2 && i > 150) hs.Start(); H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State == GuestState.Playing) { gs.Show(g); gs.World.Events.Clear(); } if (hs.Stage != PartyPhase.Play || hs.Craft == null) continue; foreach (var q in hs.Foot!.People) q.Safe = 9; since += 1 / 60f;
            if (cage == null && since > 6) { var p = hs.Foot.People[0]; var m = hs.Foot.Hunters[0].M; m.X = m.PrevX = p.X + 14; m.Z = m.PrevZ = p.Z; m.Y = m.PrevY = hw.Island.HeightAt(m.X, m.Z); hs.Foot.Elapsed = Math.Max(hs.Foot.Elapsed, 40); hs.Craft.Make(p, "a cage over the monster", m.X, m.Y, m.Z, 0, out cage); }
            if (cage == null || gs.Craft == null) continue; foreach (var m in gs.Craft.All) if (m.Body.Id == cage.Body.Id) { there = Math.Max(there, m.Bends.Count); if (!cage.Body.Gone) late = Math.Max(late, cage.Bends.Count - m.Bends.Count); } if (cage.Body.Gone && (since += 0) > 0 && gs.Craft.All.TrueForAll(m => m.Body.Id != cage.Body.Id)) { broke = true; break; }
        }
        ok(cage != null && cage.Bends.Count >= 3 && there >= cage.Bends.Count - 1 && broke, "the guest sees the bars bow as often as the host, and the cage break", $"{cage?.Bends.Count} blows, {there} there, at most {late} behind");
    }
    /// <summary>roles by seat, seat 0 is the host: m a maker, b a player's monster; monsters: how many there are, those nobody plays are the computer's</summary>
    public static void Run(Action<bool, string, string> ok, string roles, int monsters, uint seed, double delay = 0.15, double loss = 0.03, float length = 100)
    {
        int n = roles.Length; Console.WriteLine($"-- the maker for {n} ({roles}), {monsters} monsters, seed {seed}; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = n, Rivals = monsters, Length = length, Seed = seed }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, n, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(roles[0] == 'm' ? WorldSim.MakerCard : 8, "Ana");
        var S = new WorldSim[n]; var G = new GuestSession?[n]; S[0] = hs; for (int i = 1; i < n; i++) { S[i] = new WorldSim(got.Build(), false, null, got); G[i] = new GuestSession(L.Guest(), S[i], i, (ulong)i + 5); }
        var pilots = new MakerPilot?[n]; var laid = new Dictionary<int, Dictionary<int, (Making.V at, Making.V up, bool held)>>(); var prints = new Dictionary<int, ulong>(); var people = new Dictionary<int, (float x, float y, float z, bool on)[]>(); int looks = 0, far = 0, other = 0, seen = 0, missing = 0, extra = 0, pl = 0, rode = 0; double off = 0, most = 0, tip = 0, poff = 0, pmost = 0; double cost = 0; var ran = new Dictionary<int, (float x, float z, float way)>(); bool[] carded = new bool[n];
        for (int i = 0; i < (length + 110) * 60; i++)
        {
            L.Now += 1 / 60.0; for (int s = 1; s < n; s++) if (G[s]!.State == GuestState.Playing && !carded[s]) { carded[s] = true; G[s]!.Card(roles[s] == 'm' ? WorldSim.MakerCard : 8 + s, "P" + s); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == n && i > 150) hs.Start();
            for (int s = 0; s < n; s++)
            {
                WorldSim w = S[s]; PlayerInput q = default; int me = s == 0 ? H.ActorOf(0) : G[s]!.Actor; if (w.Stage == PartyPhase.Play && me >= 0)
                {
                    if (w.Is(me)) { var p = w.Foot!.People[me - WorldSim.OnFoot]; if (p.Here || p.Down) { var pilot = pilots[s] ??= new MakerPilot(w.Craft!, new[] { Way.Flyer, Way.Thrower, Way.Teller, Way.Flyer }[(s + (int)seed) % 4], 0.8f, seed + (uint)s, null, p); pilot.Step(World.Dt); q = WorldSim.PackMaker(p); if (p.WantUse) q.Buttons |= WorldSim.Sweep; p.WantUse = p.WantFlare = p.WantJump = p.WantThrow = p.WantDive = false; } }
                    else if (me < w.World.Monsters.Count) { Monster m = w.World.Monsters[me]; Person? prey = null; float d = 1e9f; foreach (var p in w.Foot!.People) if (p.Here && MathF.Abs(p.X - m.X) + MathF.Abs(p.Z - m.Z) is var e && e < d) { d = e; prey = p; } if (prey != null) { float l = MathF.Sqrt((prey.X - m.X) * (prey.X - m.X) + (prey.Z - m.Z) * (prey.Z - m.Z)) + 0.01f; var c = new Command { MoveX = (prey.X - m.X) / l, MoveZ = (prey.Z - m.Z) / l, Run = true, Bite = d < 4 + m.R && i % 24 < 6 && w.Foot.Elapsed > length * 0.7f /* it plays with them first, or there is little to compare */ }; q = WorldSim.Pack(c); } }
                }
                if (s == 0) { H.Input = q; var t0 = System.Diagnostics.Stopwatch.GetTimestamp(); H.Step(); cost = Math.Max(cost, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds); var now = laid[H.Tick] = new(); foreach (var m in hs.Craft!.All) { now[m.Body.Id] = (m.Body.At, m.Body.Turn.Up, m.Body.Held); if (!m.Body.Piece) prints.TryAdd(m.Body.Id, Print(m.Body.Thing)); } people[H.Tick] = hs.Foot!.People.Select(p => (p.X, p.Y, p.Z, hs.Craft.Doings.Find(p.No) != null)).ToArray(); rode = Math.Max(rode, hs.Craft.Doings.Riders.Count); hw.Events.Clear(); if (hs.Stage == PartyPhase.Play) foreach (var h in hs.Foot!.Hunters) if (h.Played) { float d = ran.TryGetValue(h.M.Id, out var was) ? MathF.Sqrt((h.M.X - was.x) * (h.M.X - was.x) + (h.M.Z - was.z) * (h.M.Z - was.z)) : 0; ran[h.M.Id] = (h.M.X, h.M.Z, was.way + d); } continue; }
                GuestSession g = G[s]!; g.Input = q; g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; w.Show(g); w.World.Events.Clear(); if (w.Stage != PartyPhase.Play || !laid.TryGetValue((int)Math.Floor(g.ViewTick), out var then) || !laid.TryGetValue((int)Math.Floor(g.ViewTick) + 1, out var next)) continue; float part = (float)(g.ViewTick - Math.Floor(g.ViewTick)); var here = new HashSet<int>();
                foreach (var m in w.Craft!.All) { var b = m.Body; here.Add(b.Id); if (!b.Piece && prints.TryGetValue(b.Id, out ulong h)) { seen++; if (h != Print(b.Thing)) other++; } if (!then.TryGetValue(b.Id, out var a)) { extra++; continue; } if (a.held || b.Held || b.Age < 0.3f) continue; var to = next.TryGetValue(b.Id, out var c) ? c.at : a.at; var at = a.at + (to - a.at) * part; double d = (at - b.At).Length; looks++; off += d; if (d > 1) far++; most = Math.Max(most, d); tip = Math.Max(tip, d < 1 && b.Rests ? Math.Acos(Math.Clamp(Making.V.Dot(a.up, b.Turn.Up), -1, 1)) * 57.3 : 0); } foreach (int id in then.Keys) if (!here.Contains(id) && next.ContainsKey(id)) missing++;
                if (people.TryGetValue((int)Math.Floor(g.ViewTick), out var P) && people.TryGetValue((int)Math.Floor(g.ViewTick) + 1, out var P1)) for (int k = 0; k < n; k++) if (k != g.Seat && w.Foot!.People[k] is { Gone: false, Alive: true } p) { double x = P[k].x + (P1[k].x - P[k].x) * part - p.X, y = P[k].y + (P1[k].y - P[k].y) * part - p.Y, z = P[k].z + (P1[k].z - P[k].z) * part - p.Z, d = Math.Sqrt(x * x + y * y + z * z); if (Math.Abs(P1[k].x - P[k].x) + Math.Abs(P1[k].z - P[k].z) > 3) continue; pl++; poff += d; pmost = Math.Max(pmost, d); }
            }
            if (Enumerable.Range(0, n).All(s => S[s].Stage == PartyPhase.Over)) break;
        }
        string T(WorldSim s) => s.End + ": " + string.Join(", ", s.Standings.Select(q => $"{q.Place}. {(q.Actor >= WorldSim.OnFoot ? "maker " + (q.Actor - WorldSim.OnFoot) : "monster " + q.Actor)}{(q.Alive ? "" : " out")}")); ok(S.All(s => s.Stage == PartyPhase.Over && T(s) == T(hs)) && hs.Standings.Count == n, "the same end and the same table for all", T(hs) + (S.All(s => T(s) == T(hs)) ? "" : " / " + string.Join(" / ", S.Skip(1).Select(T))));
        var by = hs.Craft!.Used.Values.Sum(); ok(Enumerable.Range(1, n - 1).All(s => S[s].Craft!.Count == hs.Craft.Count) && by > 3, "the same things made on every PC", $"{hs.Craft.Count} on the host, {string.Join(" ", S.Skip(1).Select(s => s.Craft!.Count))} on the guests; {hs.Craft.Used.Count} different words"); ok(other == 0 && seen > 100, "each PC has built the same things out of the words", $"{seen} looks, {other} differ, {prints.Count} things"); ok(looks > 500 && off / looks < 0.1 && far < looks / 50, "they are where the host has them at that step", $"{looks} looks, {off / Math.Max(1, looks):0.000} m off on average, at most {most:0.0}, {100.0 * far / Math.Max(1, looks):0.00} % by more than 1 m; lying ones turned by at most {tip:0} degrees"); ok(missing + extra < (looks + 1) / 100 + 60, "nothing is there on one side only", $"{missing} missing, {extra} too many, in {looks} looks");
        if (roles.Contains('b')) ok(ran.Values.All(q => q.way > 60) && ran.Count == roles.Count(c => c == 'b'), "every monster a player has goes where its keys say", string.Join(", ", ran.Select(q => $"monster {q.Key}: {q.Value.way:0} m, {hs.Foot!.Hunters.Find(h => h.M.Id == q.Key)!.Ate} swallowed")));
        if (roles.Count(c => c == 'm') > 1) ok(pl > 300 && poff / pl < 0.15, "the others on foot are where the host has them", $"{poff / Math.Max(1, pl):0.000} m off on average, at most {pmost:0.0}; up to {rode} on or with a thing at once"); ok(G.Skip(1).All(g => g!.Misread == 0), "every snapshot is read to its very end", string.Join(" ", G.Skip(1).Select(g => g!.Misread))); ok(H.LargestPacket <= NetConst.MaxPacket, "  packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / L.Now / 1000 / Math.Max(1, n - 1):0} kbit/s to each; slowest step of the host {cost:0} ms; own corrections {string.Join(" ", G.Skip(1).Select(g => $"{g!.Corrections} max {g.LargestCorrection:0.0}"))}");
    }
    public static void Same()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); Making.Words.Fill(); Console.WriteLine($"-- words read in {w.ElapsedMilliseconds} ms (stderr)"); double most = 0; foreach (string s in Phrases) { w.Restart(); var f = Maker.Meant(s); var t = f.Recipe == null ? null : f.Make(77); double ms = w.Elapsed.TotalMilliseconds; most = Math.Max(most, ms); Console.WriteLine($"PRINT {s}: {(t == null ? "not understood" : $"{Print(t):x} {t.Parts.Count} parts")}"); Console.Error.WriteLine($"{ms:0.0} ms {s}"); }
    }
}
