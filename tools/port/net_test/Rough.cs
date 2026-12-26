#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Concentus;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Rough evenings: friends who come late, lose the line, come back, start the game anew, go home, stand still, talk, type, change their role and ask for nonsense, in every online mode over bad lines, rematch after rematch.
/// net_test rough [first seed] [evenings] [step]; phrases [first] [count]; opus [count]. The first tells only faults.</summary>
public static class Rough
{
    static string Short(Exception x) => $"{x.GetType().Name} {x.Message} " + string.Join(" < ", (x.StackTrace ?? "").Split('\n').Take(5).Select(s => Regex.Replace(s.Trim(), @" in .*[/\\]", " ")));

    // ---------------------------------------------------------------- phrases
    static string[]? _words;
    /// <summary>every word the maker's own lists have</summary>
    static string[] Words()
    {
        if (_words != null) return _words; Making.Words.Fill(); var all = new HashSet<string>(StringComparer.Ordinal); foreach (var a in new[] { typeof(World).Assembly }) foreach (string n in a.GetManifestResourceNames()) if (n.EndsWith(".txt")) using (var s = new StreamReader(a.GetManifestResourceStream(n)!)) foreach (System.Text.RegularExpressions.Match m in Regex.Matches(s.ReadToEnd().ToLowerInvariant(), "[a-z][a-z'-]{1,16}")) all.Add(m.Value);
        return _words = all.Order(StringComparer.Ordinal).ToArray();
    }
    static readonly string[] Joints = { "with", "and", "on", "in", "under", "over", "that", "for", "of", "from", "tied to", "full of", "made of", "holding", "between", "behind", "as big as", "for four", "driven by", "without", "until", "when", "at night", "two", "3", "ten", "100", "999999999999", "a hundred", "a", "the", "very", "giant", "tiny", "upside down", "not", "no", "it", "them", "me", "the monster", "itself", ",", ".", "!", "?", "&", "%", "-", "'", "50%", "1.5", "1e9", "-3", "is", "are", "each", "every", "row of", "stack of", "circle of", "tower of" };
    static readonly string[] Odd = { "", " ", "'", "-", "....", ",,,,", "%%%", "a a a a a a a a a a a a a", "with with with with", "that that that", "of of of of", "ı İ ß ſ ﬁ", "汽车 と ラーメン", "дракон", "١٢٣", "𝔞𝔟𝔠", "e\u0301\u0301\u0301\u0301", "constructor", "null", "true", "nan", "infinity", "0", "-1", "0 dogs", "minus one dog" };
    public static string Phrase(Random r)
    {
        if (r.Next(12) == 0) return Odd[r.Next(Odd.Length)]; string[] w = Words(); var b = new List<string>(); int n = 1 + r.Next(r.Next(3) == 0 ? 16 : 6); for (int i = 0; i < n; i++) b.Add(r.Next(5) < 2 ? Joints[r.Next(Joints.Length)] : w[r.Next(w.Length)]); string s = string.Join(r.Next(20) == 0 ? "" : " ", b); if (r.Next(10) == 0) { var c = s.ToCharArray(); for (int i = 0; i < 1 + r.Next(4) && c.Length > 0; i++) c[r.Next(c.Length)] = (char)(r.Next(4) == 0 ? r.Next(32, 0x2fff) : r.Next(32, 127)); s = new string(c); } return s;
    }
    public static int Phrases(int first, int count, int threads = 4)
    {
        Words(); int faults = 0; long made = 0, slow = 0; var seen = new Dictionary<string, int>(); var busy = new (string text, long since)[threads]; bool done = false; var worst = new List<(double ms, string s)>(); long mem0 = GC.GetTotalMemory(true);
        var watch = Task.Run(async () => { while (!done) { await Task.Delay(500); for (int t = 0; t < threads; t++) if (busy[t].since != 0 && Stopwatch.GetElapsedTime(busy[t].since).TotalSeconds > 20) { Console.WriteLine($"HANG over 20 s: \"{busy[t].text}\""); Environment.Exit(3); } } });
        Parallel.For(0, threads, t =>
        {
            for (int i = first + t; i < first + count; i += threads)
            {
                var r = new Random(i); string s = WorldSim.CleanPhrase(Phrase(r)); if (s.Length == 0) continue; long at = Stopwatch.GetTimestamp(); busy[t] = (s, at);
                try
                {
                    var p = Plan.Of(s, (uint)i, r.Next(3) == 0 ? 0.3f : 2.2f + r.Next(12)); double ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds; if (p.Thing != null) System.Threading.Interlocked.Increment(ref made); if (ms > 250) System.Threading.Interlocked.Increment(ref slow); lock (worst) { worst.Add((ms, s)); if (worst.Count > 2000) { worst.Sort((a, b) => b.ms.CompareTo(a.ms)); worst.RemoveRange(20, worst.Count - 20); } }
                    foreach (var q in p.Seats) { var v = q.Thing.Size; if (!float.IsFinite(v.X + v.Y + v.Z + q.Thing.Weight) || q.Thing.Weight < 0) throw new Exception($"no number: size {v.X} {v.Y} {v.Z}, weight {q.Thing.Weight}"); if (q.Thing.Parts.Count > 3000) throw new Exception($"{q.Thing.Parts.Count} parts"); _ = Sense.Of(q.Thing); _ = Making.Nature.Of(q.Thing); }
                }
                catch (Exception x) { string e = Short(x); lock (seen) { string key = e.Length > 160 ? e[..160] : e; seen[key] = seen.GetValueOrDefault(key) + 1; if (seen[key] == 1) { faults++; Console.WriteLine($"FAULT phrase {i} \"{s}\": {e}"); } } }
                busy[t] = default;
            }
        });
        done = true; watch.Wait(); worst.Sort((a, b) => b.ms.CompareTo(a.ms)); Console.WriteLine($"PHRASES {count} from {first}: {made} understood, {faults} kinds of fault in {seen.Values.Sum()} phrases, {slow} over 250 ms, memory {(GC.GetTotalMemory(true) - mem0) / 1e6:+0;-0} MB; slowest {string.Join("; ", worst.Take(6).Select(q => $"{q.ms:F0} ms \"{q.s}\""))}"); return faults;
    }

    // ---------------------------------------------------------------- broken speech
    public static int Opus(int count)
    {
        var r = new Random(4); var e = OpusCodecFactory.CreateEncoder(48000, 1, Concentus.Enums.OpusApplication.OPUS_APPLICATION_VOIP); e.Bitrate = 24000; var good = new List<byte[]>(); var o = new byte[Talk.Largest]; for (int k = 0; k < 400; k++) { var p = new short[960]; for (int i = 0; i < 960; i++) p[i] = (short)(9000 * Math.Sin(i * 0.02 * (1 + k % 7)) + r.Next(-3000, 3000)); int n = e.Encode(p, 960, o, o.Length); good.Add(o.AsSpan(0, n).ToArray()); }
        var d = OpusCodecFactory.CreateDecoder(48000, 1); var pcm = new short[960]; var kinds = new Dictionary<string, int>(); double worst = 0; int said = 0; for (int i = 0; i < count; i++)
        {
            byte[] b; switch (r.Next(4)) { case 0: b = new byte[r.Next(1, Talk.Largest + 1)]; r.NextBytes(b); break; case 1: b = (byte[])good[r.Next(400)].Clone(); for (int k = 0; k < 1 + r.Next(12); k++) b[r.Next(b.Length)] ^= (byte)(1 << r.Next(8)); break; case 2: b = good[r.Next(400)]; b = b[..r.Next(1, b.Length)]; break; default: b = good[r.Next(400)]; break; }
            long at = Stopwatch.GetTimestamp(); try { d.Decode(r.Next(12) == 0 ? ReadOnlySpan<byte>.Empty : b, pcm, 960, false); said++; } catch (Exception x) { string key = x.GetType().Name + (x is OpusException ? "" : " " + Short(x)); kinds[key] = kinds.GetValueOrDefault(key) + 1; } worst = Math.Max(worst, Stopwatch.GetElapsedTime(at).TotalMilliseconds);
        }
        foreach (var (k, n) in kinds) Console.WriteLine($"{(k == "OpusException" ? "ok" : "FAULT")} {n} times {k}"); Console.WriteLine($"OPUS {count} pieces, {said} heard, slowest {worst:F1} ms"); return kinds.Keys.Count(k => k != "OpusException");
    }

    // ---------------------------------------------------------------- evenings
    sealed class Later : INetSim
    {
        public INetSim? Real; ActorState _none; public void Step(int t, ReadOnlySpan<PlayerInput> i) => Real?.Step(t, i); public int ActorCount => Real?.ActorCount ?? 0; public bool There(int i) => Real?.There(i) ?? false; public ref ActorState Actor(int i) { if (Real != null) return ref Real.Actor(i); return ref _none; }
        public int Join(int s, int k) => Real!.Join(s, k); public void Leave(int s) => Real?.Leave(s); public int TakeEvents(Span<WorldEvent> x) => Real?.TakeEvents(x) ?? 0; public void Apply(in WorldEvent e) => Real?.Apply(e); public void PredictOwn(ref ActorState s, in PlayerInput p, int t) => Real?.PredictOwn(ref s, p, t); public void Between(ref ActorState a, in ActorState q, double v) => Real?.Between(ref a, q, v); public ushort Presses => Real?.Presses ?? 0; public bool Urgent => Real?.Urgent ?? false; public void Extra(int seat, ref BitWriter w, int bits) => Real?.Extra(seat, ref w, bits); public void TakeExtra(ref BitReader r, int tick, int now) => Real?.TakeExtra(ref r, tick, now); public int Doubt() => Real?.Doubt() ?? -1; public void Doubted(int id) => Real?.Doubted(id); public void Card(int s, int k, string n) => Real?.Card(s, k, n); public void Wish(int s, string t, float x, float y, float z, float yaw) => Real?.Wish(s, t, x, y, z, yaw); public bool Wants(out (string text, float x, float y, float z, float yaw) w) { w = default; return Real?.Wants(out w) ?? false; } public int ActorAt(int s) => Real?.ActorAt(s) ?? -1; public bool Again => Real?.Again ?? false; public Ear Hears(int a, int b) => Real?.Hears(a, b) ?? default; public bool Mates(int a, int b) => Real?.Mates(a, b) ?? true; public void Silent(int s) => Real?.Silent(s);
    }
    /// <summary>One friend's PC.</summary>
    sealed class Pc
    {
        public int No; public ulong Token; public uint Home; public BadLine.End? Line; public GuestSession? G; public WorldSim? Q; public PartySetup? Set; public double Back = -1, Builds = -1, Stands = -1, Up, Lost = -1, Off = -1, Same; public Later Sim = new(); public Hands Hands; public readonly Pieces[] Ears = { new(), new(), new(), new() }; public int Kind; public bool Home_; /* gone home for the evening */ public string Was = "";
        public Pc(int no) { No = no; Hands = new Hands(no * 77 + 5); }
    }
    /// <summary>Somebody's hands: goes about, presses everything there is, now and then for longer.</summary>
    sealed class Hands
    {
        readonly Random r; int until; PlayerInput p; public Hands(int seed) => r = new Random(seed);
        public PlayerInput Next(int i) { if (i >= until) { until = i + r.Next(4, 90); p = default; double a = r.NextDouble() * 6.28; float go = r.Next(5) == 0 ? 0 : 1; p = WorldSim.Pack(new Command { MoveX = go * (float)Math.Sin(a), MoveZ = go * (float)Math.Cos(a), Run = r.Next(3) > 0, AimYaw = (float)(r.NextDouble() * 6.28), AimPitch = (float)(r.NextDouble() - 0.5) }); } PlayerInput q = p; if (r.Next(14) == 0) q.Buttons |= (ushort)(1 << r.Next(11)); if (r.Next(400) == 0) q.Buttons = (ushort)r.Next(2048); return q; }
    }
    public static int Evenings(int first, int count, int step)
    {
        int faults = 0, ids = 0, queued = 0, rides = 0; double hours = 0; var kinds = new SortedDictionary<string, (int matches, double s)>(); var ends = new SortedDictionary<string, int>(); int back = 0, late = 0, wishes = 0, spoke = 0, lines = 0; for (int e = first, n = 0; n < count; n++, e += step) One(e);
        foreach (var (k, v) in kinds) Console.WriteLine($"TOTAL {k}: {v.matches} matches, {v.s / 3600:F2} h"); Console.WriteLine($"ENDS {string.Join(", ", ends.Select(q => $"{q.Key} {q.Value}"))}"); Console.WriteLine($"DONE {count} evenings, {hours:F2} h, faults {faults}; back after a cut {back}, came late {late}, wishes {wishes}, pieces of speech heard {spoke}, lines read {lines}; people put on a thing {rides}, highest number of a thing {ids}, most events waiting at a guest {queued}"); return faults;

        void One(int seed)
        {
            var r = new Random(seed); var L = new BadLine { Delay = new[] { 0.005, 0.03, 0.08, 0.15 }[r.Next(4)], Jitter = r.NextDouble() * 0.05, Loss = new[] { 0, 0.01, 0.03, 0.08 }[r.Next(4)] }; string kind = "", what = "start"; int i = 0; WorldSim hs = null!; HostSession? H = null; PartySetup set = null!; World hw = null!; var pcs = new List<Pc>(); var own = new Hands(seed); int hostRole = -1; double play = 0; int round = 0; double overAt = -1, lobbyAt = 0, countAt = -1; bool noEnd = false; var told = new HashSet<string>();
            void Say(string key, string t) { if (!told.Add(key)) return; faults++; Console.WriteLine($"FAULT {seed} {kind} round {round} at {i / 60.0:F1} s: {t}"); Console.Out.Flush(); }
            /* friends together on one thing, and then what must not happen to them: it is broken under them, eaten, the driver swallowed, the helm handed over in the air, everybody off in the same step */
            int rideAt = -1, wreckAt = -1; Making.Body? ride = null;
            void Ride()
            {
                if (hs.Craft is not { } k || hs.Stage != PartyPhase.Play) { ride = null; rideAt = wreckAt = -1; return; } var on = hs.Foot!.People.Where(p => p.Here && !p.Down && p.Under <= 0).ToList(); if (on.Count == 0) return;
                if (rideAt < 0) rideAt = i + r.Next(200, 700); if (ride == null) { if (i < rideAt) return; var p = on[r.Next(on.Count)]; k.Charges(p, 100); if (k.Make(p, Shared[r.Next(Shared.Length)], p.X + 3, p.Y, p.Z + 3, 1, out var m) != Refused.None || m?.Body is not { Gone: false } b) { rideAt = i + 60; return; } ride = b; foreach (var q in on) if (r.Next(6) > 0) { int place = k.Doings.Free(b, b.At); if (place >= 0 && k.Doings.Board(q.No, 75, b, place) != null) rides++; } wreckAt = i + r.Next(30, 900); return; }
                if (i < wreckAt) { if (r.Next(150) == 0) foreach (var p in on) if (k.HandsOver(p)) break; return; }
                switch (r.Next(6))
                {
                    case 0: if (!ride.Gone) k.Things.Strike(ride, ride.At, 1e7f, new Making.V(0, 1e4f, 0)); break;                       /* broken */
                    case 1: ride.Gone = true; break;                                                                               /* eaten */
                    case 2: case 3: { var h = hs.Foot.Hunters[r.Next(hs.Foot.Hunters.Count)]; if (k.Doings.Riders.Find(q => q.On == ride && q.Who >= 0) is { } d) { Making.V at = d.At; h.M.X = at.X + 1.5f * h.M.R; h.M.Z = at.Z; h.M.Y = MathF.Max(h.M.Y, hw.Island.HeightAt(h.M.X, h.M.Z)); h.M.Yaw = -MathF.PI / 2; } break; }   /* the monster stands beside it */
                    case 4: foreach (var p in on) if (k.Doings.Riding(p.No)?.On == ride) k.Doings.Let(p.No); break;                /* all off, wherever they are */
                    default: ride.At += new Making.V(0, 25, 0); ride.Wake(); foreach (var p in on) k.HandsOver(p); break;                 /* high up in the air, and the helm goes round */
                }
                ride = null; rideAt = -1;
            }
            void Host_()
            {
                if (H == null) { PartyKind k = new[] { PartyKind.Duel, PartyKind.Feast, PartyKind.Free, PartyKind.Last, PartyKind.Survive, PartyKind.Survive, PartyKind.Survive, PartyKind.Make, PartyKind.Make, PartyKind.Make }[(seed & 0x7fffffff) % 10]; if (Environment.GetEnvironmentVariable("ONLY") is { } only) k = Enum.Parse<PartyKind>(only == "Hunted" ? "Survive" : only); set = new PartySetup { Kind = k, Players = 2 + r.Next(3), Rivals = r.Next(4), Length = 40 + r.Next(80), Truce = r.Next(3) * 4, Hunted = k == PartyKind.Survive && ((seed & 0x7fffffff) % 10 > 4 || Environment.GetEnvironmentVariable("ONLY") == "Hunted"), StartR = k is PartyKind.Survive or PartyKind.Make ? 0 : new[] { 1.1f, 4, 9 }[r.Next(3)], Deaf = r.Next(3) == 0, Hour = r.Next(24) }; }
                else if (set.Hunted) { int m = Math.Max(0, hs.Monsters); for (int k = 1; k <= hs.Roster.Length; k++) if (hs.Roster[(m + k) % hs.Roster.Length].In) { set.Turn = (m + k) % hs.Roster.Length; break; } }
                set.Seed = (uint)(seed * 31 + round); set.Fit(); kind = set.Hunted ? "Hunted" : set.Kind.ToString(); hw = set.Build(); hs = new WorldSim(hw, true, null, set); H?.Announce(); H = H == null ? new HostSession(L.Host, hs, set.Players, 0, set.Write()) : new HostSession(H, hs, set.Write()); hs.SeenBy = H.SeenBy; hs.Waiting = H.Waiting; hs.Loading = H.Loading; play = 0; overAt = countAt = -1; lobbyAt = i; noEnd = false; hostRole = -1;
            }
            void Knock(Pc p, bool anew) { p.Line?.Vanish(); p.Line = L.Guest(r.Next(4) == 0); if (anew) p.Token = (ulong)r.NextInt64(); var late_ = p.Sim = new Later(); p.Q = null; var g = p.G = new GuestSession(p.Line, late_, p.Kind & 3, p.Token) { Home = p.Home, Busy = true }; g.Card(p.Kind, $"Friend {p.No}"); g.Welcomed = () => { p.Set = PartySetup.Read(g.Match); p.Builds = r.NextDouble() * (r.Next(5) == 0 ? 9 : 2); p.Q = new WorldSim(p.Set!.Build(), false, null, p.Set) { Own = g.Actor }; late_.Real = p.Q; }; p.Lost = i; }
            try
            {
                Host_(); int rounds = 2 + r.Next(2); for (int k = 1; k < 4; k++) { var p = new Pc(k) { Token = (ulong)r.NextInt64(), Home = (uint)r.Next(1, int.MaxValue), Kind = r.Next(4) }; p.Back = k == 1 ? 0 : r.NextDouble() * (r.Next(2) == 0 ? 5 : 60); pcs.Add(p); }
                for (i = 0; round < rounds && i < 60 * 60 * 14; i++)
                {
                    double now = i / 60.0; L.Now += 1 / 60.0;
                    // ---- the host
                    what = "host"; H!.Closed = hs.Shut; PlayerInput hi = own.Next(i); if (hs.Stage is PartyPhase.Lobby or PartyPhase.Over && r.Next(3) > 0) hi.Buttons |= WorldSim.Yes; H.Input = hi; long at = Stopwatch.GetTimestamp(); H.Step(); double ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds; if (ms > 700) Say("slow host", $"a step of the host took {ms:F0} ms"); Clean(hw); if (H.Faults > 0) Say("host fault", $"the host threw somebody out: {H.LastFault.Split('\n')[0]} {string.Join(" < ", H.LastFault.Split('\n').Skip(1).Take(4).Select(s => Regex.Replace(s.Trim(), @" in .*[/\\]", " ")))}");
                    while (H.Heard.TryDequeue(out _)) spoke++; while (H.Read.TryDequeue(out _)) lines++; if (i % 1 == 0 && (i / 200 + seed) % 4 == 0) H.Speak(new byte[40 + r.Next(60)]); if (r.Next(1500) == 0) H.Say(r.Next(2) == 0, Phrase(r)); if (hs.Craft != null && hs.Stage == PartyPhase.Play && r.Next(260) == 0 && hs.Foot!.People[0] is { Here: true } me) { what = "host makes"; string t = WorldSim.CleanPhrase(Rides(r)); if (t.Length > 0) hs.Craft.Make(me, t, me.X + r.Next(-6, 7), me.Y, me.Z + r.Next(-6, 7), 0, out _); wishes++; what = "host"; }
                    if (hs.Stage == PartyPhase.Lobby) { if (hs.Roles && hostRole < 0 && r.Next(200) == 0) { hostRole = r.Next(3) == 0 ? 8 + r.Next(4) : 4; H.Card(hostRole, "Host"); } if (i - lobbyAt > 240 && i % 30 == 0 && hs.Seated >= 2) hs.Start(); if (i - lobbyAt > 60 * 150) { Say("lobby", $"no start for 150 s: seated {hs.Seated}, loading {hs.AnyLoading}, afoot {(hs.Roles ? hs.Afoot : -1)}"); break; } }
                    if (hs.Stage == PartyPhase.Countdown) { if (countAt < 0) countAt = i; if (i - countAt > 60 * 8) { Say("countdown", "the countdown does not end"); break; } }
                    if (hs.Stage == PartyPhase.Play) { play += 1 / 60.0; double most = set.Kind == PartyKind.Make ? 420 : Math.Max(set.Rules().Length, 60) + 200; if (play > most && !noEnd) { noEnd = true; Say("no end", $"still in play after {play:F0} s; {State(hs)}"); break; } }
                    if (hs.Stage == PartyPhase.Over) { if (overAt < 0) { overAt = i; ends[hs.End.ToString()] = ends.GetValueOrDefault(hs.End.ToString()) + 1; var a = kinds.GetValueOrDefault(kind); kinds[kind] = (a.matches + 1, a.s + play); } if (i - overAt > 60 * 6 && (hs.AllYes || i - overAt > 60 * 14)) { round++; if (round < rounds) { what = "rematch"; Host_(); } continue; } }
                    what = "ride"; Ride(); what = "host"; if (i % 60 == 0) { Sound(hs, hw, "host"); if (hs.Craft is { } cr) foreach (var b in cr.Things.All) ids = Math.Max(ids, b.Id); foreach (Pc p in pcs) if (p.Q is { } pq) queued = Math.Max(queued, pq.Queued); }
                    // ---- the friends
                    foreach (Pc p in pcs)
                    {
                        what = "friend " + p.No; if (p.Home_) continue; if (p.G == null) { if (now >= p.Back) { if (p.Was == "" && hs.Stage != PartyPhase.Lobby) late++; Knock(p, false); } continue; }
                        if (p.Stands > now) continue; /* its PC stands still */ GuestSession g = p.G; if (p.Builds > 0) { p.Builds -= 1 / 60.0; g.Busy = p.Builds > 0; } g.Input = p.Hands.Next(i); if (p.Q is { Stage: PartyPhase.Lobby or PartyPhase.Over } && r.Next(3) > 0) g.Input.Buttons |= WorldSim.Yes; at = Stopwatch.GetTimestamp(); g.Update(1 / 60.0); if (g.State == GuestState.Playing && p.Q != null && !g.Busy) { p.Q.Own = g.Actor; p.Q.Show(g); Clean(p.Q.World); } ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds; if (ms > 2500 && p.Builds <= 0) Say("slow guest", $"a picture of friend {p.No} took {ms:F0} ms"); if (g.Faults > 0) Say("guest fault", $"friend {p.No}: {g.LastFault.Split('\n')[0]} {string.Join(" < ", g.LastFault.Split('\n').Skip(1).Take(4).Select(s => Regex.Replace(s.Trim(), @" in .*[/\\]", " ")))}");
                        while (g.Heard.TryDequeue(out Spoken q)) { spoke++; p.Ears[q.From].Put(q); } if (i % 6 < 5) foreach (Pieces x in p.Ears) x.Take(out _); while (g.Read.TryDequeue(out _)) lines++;
                        if (g.State == GuestState.Playing) { if (p.Lost >= 0) { if (p.Was != "") back++; p.Was = "in"; p.Up = now; p.Lost = -1; } if ((i / 170 + p.No) % 5 == 0) g.Speak(new byte[r.Next(1, 161)]); if (r.Next(1200) == 0) g.Say(r.Next(2) == 0, Phrase(r)); if (p.Q?.Craft != null && r.Next(200) == 0 && g.Actor >= WorldSim.OnFoot) { Person o = p.Q.Foot!.People[g.Actor - WorldSim.OnFoot]; p.Q.Wishes.Enqueue((Rides(r), o.X + r.Next(-7, 8), o.Y, o.Z + r.Next(-7, 8), (float)r.NextDouble() * 6)); wishes++; } if (r.Next(900) == 0) { p.Kind = p.Q is { Roles: true } ? r.Next(3) == 0 ? 8 + r.Next(4) : 4 : r.Next(4); g.Card(p.Kind, r.Next(4) == 0 ? "" : $"Friend {p.No}"); } }
                        // what happens to it
                        if (g.State == GuestState.Again) Knock(p, false); else if (g.State is GuestState.Lost or GuestState.Ended or GuestState.Refused) { p.G = null; p.Line?.Vanish(); p.Back = now + (g.State == GuestState.Refused ? 6 : 0.5 + 2 * r.NextDouble()); p.Lost = i; continue; }
                        if (g.State == GuestState.Playing && r.Next(60 * 45) == 0) switch (r.Next(7))
                            {
                                case 0: case 1: p.Line!.Vanish(); p.G = null; p.Back = now + r.NextDouble() * (r.Next(3) == 0 ? 40 : 6); p.Lost = i; break;       /* the line breaks without a word */
                                case 2: g.Bye(); p.G = null; p.Back = now + 3 + 30 * r.NextDouble(); p.Lost = i; p.Token = (ulong)r.NextInt64(); break;                  /* goes and comes again */
                                case 3: p.Line!.Vanish(); p.G = null; p.Back = now + 2 + 12 * r.NextDouble(); p.Lost = i; p.Token = (ulong)r.NextInt64(); break;         /* the program ended and is started anew */
                                case 4: p.Stands = now + 0.5 + 13 * r.NextDouble(); break;                                                                              /* the PC stands still */
                                case 5: g.Bye(); p.Home_ = true; p.G = null; if (pcs.All(q => q.Home_)) { p.Home_ = false; p.Back = now + 5; } break;                      /* goes home */
                                default: p.Line!.Vanish(); p.G = null; p.Back = now + 0.1; p.Lost = i; break;
                            }
                        if (p.G == null || g.State != GuestState.Playing || p.Q == null || g.Busy) continue; if (i % 60 == 0) Sound(p.Q, p.Q.World, $"friend {p.No}"); if (now - p.Up < 12 || now - p.Stands < 12) { p.Same = now; continue; }
                        // does it see what the host sees?
                        string other = ""; if (p.Q.Stage != hs.Stage) other = $"stage {p.Q.Stage}, host {hs.Stage}"; else if (g.Actor != H.ActorOf(g.Seat)) other = $"it is {g.Actor}, the host says {H.ActorOf(g.Seat)}"; else { for (int k = 0; k < 4 && other == ""; k++) if (p.Q.Roster[k].In != hs.Roster[k].In || p.Q.Roster[k].In && p.Q.Roster[k].Actor != hs.Roster[k].Actor) other = $"seat {k}: in {p.Q.Roster[k].In} as {p.Q.Roster[k].Actor}, host {hs.Roster[k].In} as {hs.Roster[k].Actor}"; if (other == "" && hs.Craft is { } a && p.Q.Craft is { } b) { var x = a.All.Where(m => !m.Body.Gone).Select(m => m.Body.Id).ToHashSet(); var y = b.All.Where(m => !m.Body.Gone).Select(m => m.Body.Id).ToHashSet(); int miss = x.Count(q => !y.Contains(q)), more = y.Count(q => !x.Contains(q)); if (miss + more > 0) other = $"{miss} things of {x.Count} missing, {more} too many: {string.Join(", ", a.All.Where(m => !m.Body.Gone && !y.Contains(m.Body.Id)).Take(4).Select(m => $"{m.Body.Id} {m.Word}{(m.Body.Piece ? "'" : "")} of \"{m.Text}\""))}"; if (other == "") { string W(Maker k) => string.Join(" ", k.Doings.Riders.Where(d => d.Who >= 0 && d.Hold.How != Making.Grasp.Take && !d.On.Gone).OrderBy(d => d.Who).Select(d => $"{d.Who} on {d.On.Id}:{d.Place}")); if (W(a) != W(b)) other = $"riders [{W(b)}], host [{W(a)}]"; } } }
                        if (other == "") p.Same = now; else if (now - p.Same > 8) Say("differs " + other.Split(' ')[0], $"friend {p.No} has seen something else for 8 s: {other}");
                    }
                }
                if (H != null && GC.GetTotalMemory(false) > 6e9) Say("memory", $"{GC.GetTotalMemory(true) / 1e6:F0} MB");
            }
            catch (Exception x) { Say("error", $"{what}: {Short(x)}"); }
            hours += i / 216000.0;
            string State(WorldSim q) => $"people {(q.Foot == null ? "-" : string.Join(" ", q.Foot.People.Select(p => $"{(p.Gone ? "gone" : !p.Alive ? "dead" : p.Aboard ? "away" : p.Down ? "down" : "up")}")))}, rescue {q.Foot?.Rescue:F0}, monsters {string.Join(" ", hw.Monsters.Select(m => m.Alive ? "R" + m.R.ToString("F1") : "-"))}, roster {string.Join(" ", q.Roster.Select(p => $"{(p.In ? "in" : p.Waiting ? "waits" : "-")}{p.Actor}"))}";
            void Sound(WorldSim q, World w, string who)
            {
                bool space = w.Isles?.Skies is { Out: true }; foreach (Monster m in w.Monsters) if (m.Alive) { if (!float.IsFinite(m.X + m.Y + m.Z + m.R + m.Yaw)) Say("nan " + who[..4], $"{who}: {m.Species} is no number"); else if (!space && m.Y < w.Island.HeightAt(m.X, m.Z) - 0.7f * m.R - 0.5f && q == hs && q.Stage == PartyPhase.Play) Say("under", $"{who}: {m.Species} R {m.R:F1} is {(w.Island.HeightAt(m.X, m.Z) - m.Y) / m.R:F1} R under the ground"); } if (q.Foot != null) foreach (Person p in q.Foot.People) if (p.Here && !float.IsFinite(p.X + p.Y + p.Z)) Say("nan person " + who[..4], $"{who}: a person is no number"); else if (p.Here && p.Y < w.Island.HeightAt(p.X, p.Z) - 1 && p.Y < -1) Say("person under", $"{who}: a person at {p.X:F0},{p.Y:F1},{p.Z:F0}, ground {w.Island.HeightAt(p.X, p.Z):F1}; no {p.No}, under {p.Under:F1}, down {p.Down}, in the air {p.Air}, at the host {hs.Foot?.People[p.No].X:F1},{hs.Foot?.People[p.No].Y:F1},{hs.Foot?.People[p.No].Z:F1} under {hs.Foot?.People[p.No].Under:F1}, friend is {q.Own}");
                if (q.Craft is { } k && q == hs && q.Stage == PartyPhase.Play) foreach (var d in k.Doings.Riders) if (d.On.Gone) { if (!gone.Add((d.Who, d.On.Id))) Say("ride gone", $"rider {d.Who} sits on {d.On.Thing.Name}, which has been gone for a second"); } else gone.Remove((d.Who, d.On.Id));
            }
        }
    }
    static readonly HashSet<(int, int)> gone = new();
    static void Clean(World w) { w.Events.Clear(); w.Breaking?.Blows.Clear(); w.Breaking?.Landed.Clear(); }
    static readonly string[] Common = { "wings on a backpack", "jetpack", "backpack", "flying carpet for four", "car for four", "bus", "rowing boat for four", "horse with saddle", "bike for three", "helicopter", "dragon with saddle", "winged sofa for four", "anvil", "piano", "bomb that bursts", "glue", "oil", "camp fire", "two dogs tied to a car", "umbrella", "ladder with wings", "car driven by a dog", "trampoline", "fan", "cow that gives milk", "mirror that copies itself", "lion that chases the monster", "tower of chairs", "ten balls", "wall", "brick", "vase", "rope between two trees", "car that vanishes when touched", "flying car for four that bursts", "balloon with a basket for two", "train", "ship", "tank", "hippo that pushes the monster" };
    static readonly string[] Shared = { "bus", "car", "hot air balloon", "helicopter", "flying carpet", "horse with saddle", "elephant", "raft", "dragon", "convertible", "bicycle for four", "skateboard", "winged piano", "tank", "driverless taxi", "sofa with wheels", "bathtub with wheels", "bus with a clown at the wheel", "tame dinosaur", "boat" };
    static string Rides(Random r) => r.Next(3) == 0 ? Phrase(r) : Common[r.Next(Common.Length)];
}
