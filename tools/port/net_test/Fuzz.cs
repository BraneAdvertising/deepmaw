#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Damaged and hostile packets in every mode. First a real guest whose packets are cut, turned, repeated, sent in the wrong order or replaced by noise, and a stranger who never gets in, both against a host with a good guest: the good one must not notice.
/// Then the same done to what a host sends to a guest: the guest may see nonsense, but its program must live. An exception, a step that takes seconds, or memory that grows is a failure.</summary>
public static class Fuzz
{
    /// <summary>damages what goes through it</summary>
    sealed class Bad : ITransport
    {
        readonly ITransport _t; readonly Random _r; readonly List<(int, byte[], bool)> _old = new(); public double Share = 0.4; public long Sent, Hurt; public bool On = true;
        public Bad(ITransport t, int seed) { _t = t; _r = new Random(seed); }
        public void Send(int peer, ReadOnlySpan<byte> d, bool sure)
        {
            Sent++; if (!On) { _t.Send(peer, d, sure); return; } byte[] b = d.ToArray(); if (_old.Count < 200) _old.Add((peer, b.ToArray(), sure)); else if (_r.Next(8) == 0) _old[_r.Next(200)] = (peer, b.ToArray(), sure);
            if (_r.NextDouble() > Share) { _t.Send(peer, d, sure); return; } Hurt++;
            switch (_r.Next(8))
            {
                case 0: Array.Resize(ref b, _r.Next(b.Length + 1)); break;                                            // cut
                case 1: for (int i = 0; i <= _r.Next(6) && b.Length > 0; i++) b[_r.Next(b.Length)] ^= (byte)(1 << _r.Next(8)); break; // a few bits turned
                case 2: for (int i = 1; i < b.Length; i++) if (_r.Next(3) == 0) b[i] = (byte)_r.Next(256); break;      // the right kind, wrong content
                case 3: for (int i = 0; i < 6; i++) _t.Send(peer, b, sure); break;                                     // many times
                case 4: case 5: { var o = _old[_r.Next(_old.Count)]; _t.Send(peer, o.Item2, o.Item3); break; }         // an old one, out of order
                case 6: b = new byte[_r.Next(2) == 0 ? 4096 : _r.Next(1, 1400)]; _r.NextBytes(b); b[0] = (byte)_r.Next(0, Kinds); if (b[0] == 7 && _r.Next(20) != 0) b[0] = 4; break; // noise, up to the largest the program reads
                case 7: if (b.Length > 1) { Array.Fill(b, (byte)255, 1, b.Length - 1); } break;                        // all ones: the largest numbers everywhere
            }
            _t.Send(peer, b, sure);
        }
        public bool Poll(byte[] b, out int peer, out int len, out NetSignal sig) => _t.Poll(b, out peer, out len, out sig); public void Drop(int peer) => _t.Drop(peer);
    }
    const int Kinds = 15; /* one more than the last kind of message (NetTypes.cs, Msg) */
    sealed class Late : INetSim
    {
        public WorldSim? Real; ActorState none; public void Step(int t, ReadOnlySpan<PlayerInput> i) { } public int ActorCount => 0; public bool There(int i) => false; public ref ActorState Actor(int i) => ref none; public int Join(int s, int k) => 0; public void Leave(int s) { } public int TakeEvents(Span<WorldEvent> x) => 0; public void Apply(in WorldEvent e) => Real?.Apply(e); public void PredictOwn(ref ActorState s, in PlayerInput p, int t) => Real?.PredictOwn(ref s, p, t); public void Between(ref ActorState a, in ActorState q, double v) => Real?.Between(ref a, q, v); public ushort Presses => 0; public bool Urgent => false; public void Extra(int seat, ref BitWriter w, int bits) { } public void TakeExtra(ref BitReader r, int tick, int now) => Real?.TakeExtra(ref r, tick, now); public int Doubt() => Real?.Doubt() ?? -1; public void Doubted(int id) { } public void Card(int seat, int species, string name) { }
    }
    sealed class Player { public GuestSession G = null!; public WorldSim? Q; public ITransport T = null!; public ulong Token; }
    static readonly (string name, PartySetup set, bool only)[] Modes = {
        ("feast", new PartySetup { Kind = PartyKind.Feast, Players = 4 }, false), ("free play with rivals", new PartySetup { Kind = PartyKind.Free, Players = 4, Rivals = 2, StartR = 6 }, false), ("last one standing", new PartySetup { Kind = PartyKind.Last, Players = 4, Rivals = 2, StartR = 6 }, false), ("duel", new PartySetup { Kind = PartyKind.Duel, Players = 2, StartR = 6 }, true), ("survival", new PartySetup { Kind = PartyKind.Survive, Players = 4, Rivals = 2 }, false), ("hunted", new PartySetup { Kind = PartyKind.Survive, Players = 4, Rivals = 1, Hunted = true }, false), ("the maker", new PartySetup { Kind = PartyKind.Make, Players = 4, Rivals = 1 }, false) };
    static IEnumerable<(string, PartySetup, bool)> All() { foreach (var m in Modes) yield return m; foreach (var c in StoryMap.Chapters) yield return ("chapter " + c.N, new PartySetup { Kind = PartyKind.Story, Tale = StoryStart.Of(new Profile { SeenIntro = true }, c) }, true); }
    public static void Run(Action<bool, string, string> ok, double secs, string? only = null)
    {
        foreach (var (name, set, two) in All()) { if (only != null && !name.Contains(only)) continue; int usual = two ? 0 : One(ok, name, set, two, false, secs, true); One(ok, name, set, two, false, secs, false, usual); One(ok, name, set, two, true, secs); }
    }
    static readonly string[] Wanted = { "bus", "the big red car", "a dog tied to a tree", "ball", "a hundred ducks", "bomb", "helicopter", "a cow on a car", "wall", "cage over the monster" }; static byte[] Noise(Random r, int most) { var b = new byte[r.Next(1, most + 1)]; r.NextBytes(b); return b; }
    static int One(Action<bool, string, string> ok, string name, PartySetup set, bool two, bool hostBad, double secs, bool calm = false, int usual = 0)
    {
        var L = new BadLine { Delay = 0.05, Jitter = 0.03, Loss = 0.02 }; set.Seed = 7; set.Fit(); World w = set.Build(); var S = new WorldSim(w, true, null, set); var badHost = new Bad(L.Host, 11) { On = false }; var H = new HostSession(badHost, S, set.Players, 0, set.Write()); S.SeenBy = H.SeenBy; S.Waiting = H.Waiting; var r = new Random(3); string err = "", where = ""; double worst = 0; int worstAt = 0; long mem0 = 0, mem1 = 0; var all = new List<Player>(); var ears = new Pieces(); int good = two || hostBad ? 0 : 1; var evil = new List<Bad>(); BadLine.End? stranger = hostBad ? null : L.Guest(); long hurt = 0; double heard = 0; int corr0 = 0, again = 0;
        void Open(Player p, int species) { var late = new Late(); p.Q = null; p.G = new GuestSession(p.T, late, species, p.Token); p.G.Welcomed = () => { PartySetup? q = PartySetup.Read(p.G.Match); if (q == null) return; late.Real = p.Q = new WorldSim(set.Build(), false, null, set) { Own = p.G.Actor }; }; }
        for (int k = 0; k < (two || hostBad ? 1 : 2); k++) { ITransport t = L.Guest(); if (k == 0 && !hostBad) { var b = new Bad(t, 5) { On = false }; evil.Add(b); t = b; } var p = new Player { T = t, Token = (ulong)k + 9 }; all.Add(p); Open(p, k + 1); }
        var watch = new Stopwatch(); int steps = (int)((secs + 5) * 60);
        try
        {
            for (int i = 0; i < steps; i++)
            {
                L.Now += 1 / 60.0; if (i == 120) S.Start(); if (S.Story != null && i > 300 && i % 40 == 0 && i < 900) S.SkipScene(); if (i == 300) { foreach (var b in evil) b.On = !calm; badHost.On = hostBad; corr0 = all[Math.Min(good, all.Count - 1)].G.Corrections; } if (i == 600) { GC.Collect(); mem0 = GC.GetTotalMemory(true); }
                where = "host"; Command Walk(int s) => new() { MoveX = MathF.Sin(i / 200f + s), MoveZ = MathF.Cos(i / 170f + s), Run = true, Bite = i % 60 == s, Dash = i % 300 == 30 * s };
                if (stranger != null && !calm && i % 240 == 0 && i > 300) stranger = L.Guest(); if (stranger != null && !calm && i > 300 && i % 2 == 0) { var b = new byte[r.Next(0, 1200)]; r.NextBytes(b); if (b.Length > 0) b[0] = (byte)(r.Next(3) == 0 ? 1 : r.Next(0, Kinds)); if (b.Length > 3 && b[0] == 1 && r.Next(2) == 0) { b[1] = NetConst.Version; b[2] = 0; } stranger.Send(0, b, false); }
                if (i % 3 == 0 && i % 400 < 200) H.Speak(Noise(r, 160)); if (i % 150 == 0) H.Say(i % 300 == 0, "hello " + i); if (S.Craft is { } craft && S.Stage == PartyPhase.Play && i % 200 == 0) { var me = S.Foot!.People[0]; craft.Charges(me, 100); craft.Make(me, Wanted[i / 200 % Wanted.Length], me.X + 3, me.Y, me.Z + 3, 0, out _); } while (H.Heard.TryDequeue(out _)) { } while (H.Read.TryDequeue(out _)) { }
                watch.Restart(); H.Input = WorldSim.Pack(Walk(0)); H.Step(); double ms = watch.Elapsed.TotalMilliseconds; if (i > 300 && ms > worst) { worst = ms; worstAt = i; } w.Events.Clear(); w.Breaking?.Blows.Clear(); w.Breaking?.Landed.Clear(); if (S.Story is { } tale) { tale.Spoken.Clear(); tale.Cues.Clear(); }
                for (int k = 0; k < all.Count; k++)
                {
                    var p = all[k]; where = "guest " + k; if (hostBad && i > 300 && (p.G.State is not (GuestState.Playing or GuestState.Connecting) || p.G.Silence > 3)) { p.T = L.Guest(); again++; Open(p, 1); } if (k == 0 && !hostBad && !calm && i > 300 && (p.G.State is not (GuestState.Playing or GuestState.Connecting) || p.G.Silence > 3)) { evil[^1].On = false; var b = new Bad(L.Guest(), 100 + i) { On = true, Share = 0 }; evil.Add(b); p.T = b; again++; Open(p, 1); } if (k == 0 && !hostBad && !calm && p.G.State == GuestState.Playing) evil[^1].Share = 0.4; watch.Restart(); p.G.Input = p.G.State == GuestState.Playing ? WorldSim.Pack(Walk(k + 1)) : default; if (p.G.State == GuestState.Playing) { if (i % 3 == 0) p.G.Speak(Noise(r, 160)); if (i % 100 == 7) p.G.Say(i % 200 == 7, "yes " + i); if (S.Roles && i % 500 == 40 * (k + 1)) p.G.Card(i % 1000 < 500 ? WorldSim.MakerCard : 8 + k, "P" + k); if (p.Q?.Craft != null && i % 90 == 11) p.Q.Wishes.Enqueue((Wanted[(i / 90 + k) % Wanted.Length], 3 * MathF.Sin(i), 0, 3 * MathF.Cos(i), i)); while (p.G.Heard.TryDequeue(out Spoken q)) ears.Put(q); ears.Take(out _); while (p.G.Read.TryDequeue(out _)) { } } p.G.Update(1 / 60.0); if (p.G.State == GuestState.Playing && p.Q != null) p.Q.Show(p.G); ms = watch.Elapsed.TotalMilliseconds; if (i > 300 && hostBad && ms > worst) { worst = ms; worstAt = i; }
                    if (p.Q != null) { p.Q.World.Events.Clear(); p.Q.World.Breaking?.Blows.Clear(); p.Q.World.Breaking?.Landed.Clear(); if (p.Q.Story is { } t2) { t2.Spoken.Clear(); t2.Cues.Clear(); } } if (k == good && !hostBad && !two) heard = Math.Max(heard, p.G.Silence);
                }
            }
        }
        catch (Exception x) { err = where + ": " + x.GetType().Name + " " + x.Message + " " + string.Join(" < ", (x.StackTrace ?? "").Split('\n').Take(4).Select(s => s.Trim())); }
        if (calm) return err == "" ? all[good].G.Corrections - corr0 : 0; GC.Collect(); mem1 = GC.GetTotalMemory(true); hurt = hostBad ? badHost.Hurt : evil.Sum(b => b.Hurt); double mb = (mem1 - mem0) / 1e6;
        string more = $"{hurt} damaged of {(hostBad ? badHost.Sent : evil.Sum(b => b.Sent))}{(again > 0 ? $", thrown out and back {again} times" : "")}; slowest step {worst:0} ms (at {worstAt / 60.0:0.0} s), memory {mb:+0.00;-0.00} MB; caught {(hostBad ? all[0].G.Faults : H.Faults)}{(hostBad ? "" : " " + H.LastFault.Split('\n')[0])}";
        ok(err == "" && worst < 1500 && mb < 40 && (hostBad || H.Faults == 0), $"{name}: {(hostBad ? "a guest lives through a damaged host" : "the host lives through a damaged guest and a stranger")}", err != "" ? err : more);
        if (err == "" && !hostBad && !two) { var g = all[good]; bool same = g.Q != null && g.G.State == GuestState.Playing; ok(same && heard < 1.5 && g.G.Corrections - corr0 < 1.5 * usual + 20, "  the good guest does not notice", $"{g.G.State}, longest silence {heard:0.0} s, {g.G.Corrections - corr0} corrections, {usual} without any damage"); } return 0;
    }
}
