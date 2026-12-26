#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Concentus;
using Concentus.Enums;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Voice and text (core/Net/VoiceNet.cs): who hears whom, how late and with how many gaps, floods, what the codec costs.</summary>
public static class Voices
{
    /// <summary>made speech: a buzzing voice whose pitch and vowels move, with pauses</summary>
    static short[] Speech(double seconds) { var s = new short[(int)(48000 * seconds)]; double ph = 0; for (int i = 0; i < s.Length; i++) { double t = i / 48000.0, f = 120 + 30 * Math.Sin(2.1 * t); ph += f / 48000; double v = 0; for (int h = 1; h < 24; h++) { double hz = h * f, a = Math.Exp(-Math.Pow((hz - 500 - 250 * Math.Sin(5 * t)) / 200, 2)) + 0.5 * Math.Exp(-Math.Pow((hz - 1500 - 500 * Math.Sin(3 * t)) / 300, 2)) + 0.03; v += a * Math.Sin(2 * Math.PI * h * ph); } s[i] = (short)(4500 * v * (Math.Sin(7 * t) > -0.7 ? 1 : 0)); } return s; }
    public static void Run(Action<bool, string, string> ok)
    {
        Codec(ok); foreach (var (delay, jitter, loss, most) in new[] { (0.015, 0.005, 0.0, 200.0), (0.075, 0.03, 0.03, 330.0) }) Way(ok, delay, jitter, loss, most, loss == 0);
    }
    static void Codec(Action<bool, string, string> ok)
    {
        var e = OpusCodecFactory.CreateEncoder(48000, 1, OpusApplication.OPUS_APPLICATION_VOIP); e.Bitrate = 24000; e.UseInbandFEC = true; e.PacketLossPercent = 5; e.Complexity = 4; var d = OpusCodecFactory.CreateDecoder(48000, 1); var pcm = Speech(20); var o = new byte[Talk.Largest]; var back = new short[960]; double te = 0, td = 0, worst = 0; long bytes = 0; int n = pcm.Length / 960, big = 0; double ein = 0, eout = 0;
        for (int i = 0; i < n; i++) { long t = Stopwatch.GetTimestamp(); int k = e.Encode(pcm.AsSpan(i * 960, 960), 960, o, o.Length); double a = Stopwatch.GetElapsedTime(t).TotalMilliseconds; t = Stopwatch.GetTimestamp(); d.Decode(o.AsSpan(0, k), back, 960, false); double b = Stopwatch.GetElapsedTime(t).TotalMilliseconds; if (i > 100) { te += a; td += b; worst = Math.Max(worst, a + b); } bytes += k; big = Math.Max(big, k); foreach (short v in pcm.AsSpan(i * 960, 960)) ein += (double)v * v; foreach (short v in back) eout += (double)v * v; }
        ok(big <= Talk.Largest && eout > 0.4 * ein && eout < 2 * ein, "the codec: a piece fits, and as much comes out as went in", $"{bytes * 8 / 20.0 / 1000:0.0} kbit/s, largest piece {big} bytes; {te / (n - 101):0.00} ms to code and {td / (n - 101):0.00} ms to read a piece of 20 ms, slowest {worst:0.0} ms");
    }
    static void Way(Action<bool, string, string> ok, double delay, double jitter, double loss, double most, bool deaf = false)
    {
        const int n = 4; Console.WriteLine($"-- voices of four, one plays the monster; {delay * 1000:0} to {(delay + jitter) * 1000:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = jitter, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = n, Rivals = 1, Length = 300, Seed = 7, Deaf = deaf }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, n, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana");
        var S = new WorldSim[n]; var G = new GuestSession?[n]; for (int i = 1; i < n; i++) { S[i] = new WorldSim(got.Build(), false, null, got); G[i] = new GuestSession(L.Guest(), S[i], WorldSim.MakerCard, (ulong)i + 5); } var card = new bool[n]; int Seat(int s) => s == 0 ? 0 : G[s]!.Seat; int start = -1; string bad = "";
        /* by speaker and listener (seats): how it was heard in the last scene, delays, gaps */ var how = new Dictionary<(int, int), Hearing>(); var sent = new Dictionary<(int, ushort), double>(); var boxes = new Dictionary<(int, int), Pieces>(); var seq = new ushort[n]; var late = new List<double>(); int gaps = 0, played = 0; var shut = new HashSet<(int, int)>(); int monster = -1; var lines = new List<(int to, Line l)>(); int most4 = 0;
          Person P(int seat) => hs.Foot!.People[seat]; void Put(Person p, float x, float z) { p.X = x; p.Z = z; p.Y = hw.Island.HeightAt(x, z); p.Vx = p.Vz = 0; }
        int[] seats = Array.Empty<int>(); void Expect(string name, Func<int, int, Hearing> want) { foreach (int a in seats) foreach (int b in seats) if (a != b) { var is_ = how.GetValueOrDefault((a, b)); if (is_ != want(a, b)) bad += $" {name}: {a}>{b} {is_} not {want(a, b)};"; } }
        for (int i = 0; i < 60 * 62; i++)
        {
            L.Now += 1 / 60.0; for (int s = 1; s < n; s++) if (G[s]!.State == GuestState.Playing && !card[s]) { card[s] = true; G[s]!.Card(s == 3 ? 9 : WorldSim.MakerCard, "P" + s); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == n && i > 420) { seats = Enumerable.Range(0, n).Select(Seat).ToArray(); monster = Seat(3); Expect("lobby", (_, _) => Hearing.Plain); hs.Start(); } if (hs.Stage == PartyPhase.Play && start < 0) start = i; int t = start < 0 ? -1 : i - start;
            if (t >= 0)
            {
                var m = hs.Foot!.Hunters[0].M; int x = Seat(1), y = Seat(2); float bx = P(0).X, bz = P(0).Z; foreach (var p in hs.Foot.People) p.Safe = 9; int part = t / 300; if (t == 0) Put(P(0), 0, -66);
                Put(P(x), P(0).X + (part switch { 0 => 6, 1 => 45, 2 => 25, 3 => 12, _ => 6 }), P(0).Z); if (part < 5) Put(P(y), P(0).X, P(0).Z + 5); m.X = m.PrevX = P(0).X + (part is 0 or 5 ? 20 : 400); m.Z = m.PrevZ = P(0).Z; m.In = default;
                if (part == 5 && t % 300 == 1) { P(y).Alive = false; } if (t % 300 == 299) switch (part)
                    {
                        case 0: Expect("near", (a, b) => deaf && (a == monster || b == monster) ? Hearing.None : Hearing.Near); break; case 1: Expect("far", (a, b) => a == monster || b == monster ? Hearing.None : a == x || b == x ? Hearing.Radio : Hearing.Near); break; /* 25 m: still the radio, it was on */ case 2: Expect("coming back, 25 m", (a, b) => a == monster || b == monster ? Hearing.None : a == x || b == x ? Hearing.Radio : Hearing.Near); break;
                        case 3: Expect("near again, 12 m", (a, b) => a == monster || b == monster ? Hearing.None : Hearing.Near); break; case 5: Expect("one is out", (a, b) => a == y || deaf && a != y && b != y && (a == monster || b == monster) ? Hearing.None : Hearing.Near); break;
                    }
                if (t % 300 is 0 or 60 or 200) how.Clear(); if (t == 5 * 300 + 60) { if (!shut.Contains((y, 0))) bad += " no voice out of the belly;"; }
                if (t == 700) { G[1]!.Say(false, "Hello\u202e all\n"); G[3]!.Say(true, "only monsters"); H.Say(true, "makers"); } if (t == 900) for (int k = 0; k < 30; k++) G[2]!.Say(false, "spam " + k);
            }
            for (int s = 0; s < n; s++)
            {
                if (s > 0 && G[s]!.State != GuestState.Playing) { G[s]!.Update(1 / 60.0); continue; } int me = Seat(s); if (i % 6 is 0 or 1 or 2 or 3 or 4) { int pieces = 1; if (t is >= 900 and < 960 && s == 2) pieces = 20; /* a flood */ for (int k = 0; k < pieces; k++) { var d = new byte[60]; d[0] = (byte)me; seq[s]++; sent[(me, seq[s])] = L.Now; if (s == 0) H.Speak(d); else G[s]!.Speak(d); } }
                if (s == 0) { H.Step(); hw.Events.Clear(); } else { G[s]!.Update(1 / 60.0); S[s].Show(G[s]!); S[s].World.Events.Clear(); } var heard = s == 0 ? H.Heard : G[s]!.Heard; var read = s == 0 ? H.Read : G[s]!.Read; while (read.TryDequeue(out Line l)) lines.Add((me, l)); int now = 0;
                while (heard.TryDequeue(out Spoken q)) { how[(q.From, me)] = q.Ear.How; if (q.Ear.How == Hearing.Belly) shut.Add((q.From, me)); if (!boxes.TryGetValue((q.From, me), out var box)) boxes[(q.From, me)] = box = new(); box.Put(q); now++; } most4 = Math.Max(most4, now);
                if (i % 6 != 5) foreach (var (key, box) in boxes) if (key.Item2 == me && box.Take(out Spoken? q)) { if (q is { } p) { if (t is > 60 and < 850) { played++; late.Add((L.Now - sent[(p.From, p.Seq)]) * 1000 + 20 /* a piece is sent when it is full */); } } else if (t is > 60 and < 850) gaps++; }
            }
        }
        late.Sort(); ok(bad == "", "who hears whom: lobby, near, radio far away, back without flipping, the monster near by, one who is swallowed", bad); ok(late.Count > (deaf ? 3000 : 4000) && late[late.Count / 2] < most && gaps < played * (2 * loss + 0.02) /* from guest to guest it goes over two lines */, "it comes in time, with few gaps", late.Count == 0 ? "nothing" : $"from the mouth to the ear {late[late.Count / 2]:0} ms, 19 of 20 within {late[late.Count * 19 / 20]:0} ms (without the sound card); {100.0 * gaps / Math.Max(1, played):0.0} % gaps in {played} pieces");
        var all = lines.Where(l => l.l.Text.StartsWith("Hello")).ToList(); int spam = lines.Count(l => l.to == 0 && l.l.Text.StartsWith("spam")); ok(all.Count == n && all.All(l => l.l.Text == "Hello all") && lines.Count(l => l.l.Text == "only monsters") == 1 && lines.Where(l => l.l.Text == "makers").Select(l => l.to).ToHashSet().SetEquals(new[] { 0, Seat(1), Seat(2) }), "text goes to all or to the own side, cleaned", $"{all.Count} read it"); ok(spam is > 0 and <= Talk.Lines && H.Faults == 0, "thirty lines at once: only a few come through", $"{spam}"); ok(most4 < 60 && G.Skip(1).All(g => g!.State == GuestState.Playing && g.Misread == 0), "a flood of speech is cut off, the match goes on", $"at most {most4} pieces for one at once; voice of the host {H.VoiceOut * 8 / L.Now / 1000:0} kbit/s with pieces of 60 bytes");
    }
}
