using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Net;
using Deepmaw.NetTest;

if (args.Length > 0 && args[0] == "proxy") return Proxy.Run(args);
int bad = 0; void Ok(bool c, string t, string v = "") { if (!c) bad++; Console.WriteLine((c ? "PASS " : "FAIL ") + t + (v == "" ? "" : "  " + v)); }

if (args.Length > 0 && args[0] == "rough") return Rough.Evenings(args.Length > 1 ? int.Parse(args[1]) : 1, args.Length > 2 ? int.Parse(args[2]) : 10, args.Length > 3 ? int.Parse(args[3]) : 1);
if (args.Length > 0 && args[0] == "phrases") return Rough.Phrases(args.Length > 1 ? int.Parse(args[1]) : 1, args.Length > 2 ? int.Parse(args[2]) : 20000);
if (args.Length > 0 && args[0] == "opus") return Rough.Opus(args.Length > 1 ? int.Parse(args[1]) : 400000);
if (args.Length > 0 && args[0] == "pushes") { Pushes.All((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "fights") { Fight(); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "leaping") { /* own body in a fight, over many lines: leaping [how many] [R] */ int n = args.Length > 1 ? int.Parse(args[1]) : 30; float r = args.Length > 2 ? float.Parse(args[2]) : 14; for (int k = 1; k <= n; k++) { BadLine.Seed = k; Fights.Run((c, t, v) => { if (t.Contains("leaps")) Ok(c, t + ", line " + k, v); }, r, 0.15, 0.03, 0.03); } return bad; }
if (args.Length > 0 && args[0] == "giants") { for (int k = 1; k <= 12; k++) { BadLine.Seed = k * 7; Giants(); } return bad; }
if (args.Length > 0 && args[0] == "dives") { Scuffle(); Dives(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "forces") { Forces.Run((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "leaps") { Leaps(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "later") { /* a chapter into which the friend comes after 40 s, over what is lost when: later world 9 1,2,3 */ foreach (string k in (args.Length > 3 ? args[3] : "1,2,3,4,5,6").Split(',')) { BadLine.Seed = int.Parse(k); Console.WriteLine($"line {k}"); Tales.Run((c, t, v) => Ok(c, t, v), args[1], uint.Parse(args[2]), false, 0.03, 40); } return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "worlds") { /* chapter 11 for two over many seeds */ uint k0 = args.Length > 1 ? uint.Parse(args[1]) : 1; for (uint k = k0; k < k0 + 10; k++) { Console.WriteLine($"seed {k}"); Tales.Run((c, t, v) => Ok(c, t, v), "world", k, false); } return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "later") { /* a chapter into which the friend comes after 40 s, over what is lost when: later world 9 1,2,3 */ foreach (string k in (args.Length > 3 ? args[3] : "1,2,3,4,5,6").Split(',')) { BadLine.Seed = int.Parse(k); Console.WriteLine($"line {k}"); Tales.Run((c, t, v) => Ok(c, t, v), args[1], uint.Parse(args[2]), false, 0.03, 40); } return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "tale") { Tale(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "cards") { Cards.Run((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "lands") { Lands.Run((c, t, v) => Ok(c, t, v)); Lands.Left((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "lines") { for (int k = 1; k <= 16; k++) { BadLine.Seed = k; Match($"line {k}, 120 to 180 ms each way, 10 % lost", 0.12, 0.06, 0.1); } return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "fuzz") { Fuzz.Run((c, t, v) => Ok(c, t, v), args.Length > 1 ? double.Parse(args[1]) : 60, args.Length > 2 ? args[2] : null); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "badline") { Parties.Long((c, t, v) => Ok(c, t, v)); Tales.Loss = 0.05; Tales.Hole = 5; foreach (var c in args.Length > 1 ? args[1..] : Deepmaw.Core.Progress.StoryMap.Chapters.Select(q => q.Id).ToArray()) Tales.Run((a, t, v) => Ok(a, t, v), c, 7, false); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "shoal") { Shoal(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "mercy") { Mercy(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "friends") { Tales.Friends((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "cordon") { Ring(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "fort") { Base(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "deep") { Under(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "gulped") { Tales.Gulped((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "beyond") { Beyond(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "isles") { Seas(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "titans") { Three(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "fission") { Core(); return bad == 0 ? 0 : 1; }
/* one chapter with a seed of one's choice: story wanted 9 */ if (args.Length > 2 && args[0] == "story") { Tales.Run((c, t, v) => Ok(c, t, v), args[1], uint.Parse(args[2]), args.Contains("film"), args.Length > 3 && args[3] != "film" ? 0.03 : 0.15, args.Length > 3 && args[3] != "film" ? float.Parse(args[3]) : 0); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "make") { Make(args.Length > 1 ? args[1] : "", args.Length > 2 ? uint.Parse(args[2]) : 0); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "plans") { Plans.Run((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "voices") { Voices.Run((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "hunts") { { Hunts.Run((c, t, v) => Ok(c, t, v)); Hunts.Run((c, t, v) => Ok(c, t, v), offer: true); } return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "sizes") { Sizes.Run((c, t, v) => Ok(c, t, v)); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "wears") { Wear(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "rides") { Ride(args.Length > 1 ? args[1] : ""); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "prints") { Makes.Same(); return 0; }
if (args.Length > 0 && args[0] == "clock") { Clock(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "ready") { Stalls(); Ready(); Seats(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "wanted") { Wanted(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "foot") { Foot(); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "parties") { Parties.Run((c, t, v) => Ok(c, t, v)); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "longhouses") { LongTown(); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "behind") { var l = new List<string>(); foreach (string s in args.Length > 1 ? args[1].Split(',') : new[] { "5", "6", "7", "8", "9", "10" }) { BadLine.Seed = int.Parse(s); Houses.Run((_, _, _) => { }, 16, 0.15, 0.03, 0.03, 40); var b = Houses.Behind; Console.WriteLine($"BEHIND seed {s}: {b.Share:0.00} %, longest {b.Stretch / 60.0:0.00} s, {b.Long} of more than 1/4 s, {b.Bits} kbit/s"); } return 0; }
if (args.Length > 0 && args[0] == "houses") { Town(); Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1; }
Bits(); Snapshots();
if (args.Length > 0 && args[0] == "trees") { Trees(); return bad; }
if (args.Length == 0 || args[0] != "real") foreach (var (name, d, j, l) in new[] { ("good line", 0.005, 0.002, 0.0), ("60 to 90 ms each way, 2 % lost", 0.06, 0.03, 0.02), ("120 to 180 ms each way, 10 % lost", 0.12, 0.06, 0.10) }) Match(name, d, j, l);
foreach (var (r, d, j, l) in new[] { (0.4f, 0.005, 0.002, 0.0), (0.4f, 0.06, 0.03, 0.03), (12f, 0.06, 0.03, 0.03), (40f, 0.1, 0.05, 0.05) }) Real(r, d, j, l);
Trees(); Scuffle(); Dives(); Leaps(); Stalls(); Ready(); Clock(); Slow(); Giants(); Seats(); Fair(); Rubbish(); Memory(); Fight(); Pushes.All((c, t, v) => Ok(c, t, v)); Town(); Lands.Run((c, t, v) => Ok(c, t, v)); Lands.Left((c, t, v) => Ok(c, t, v)); Forces.Run((c, t, v) => Ok(c, t, v)); Foot(); Make(""); Ride(""); Sizes.Run((c, t, v) => Ok(c, t, v)); Plans.Run((c, t, v) => Ok(c, t, v)); Voices.Run((c, t, v) => Ok(c, t, v)); { Hunts.Run((c, t, v) => Ok(c, t, v)); Hunts.Run((c, t, v) => Ok(c, t, v), offer: true); } Tale(); Wanted(); Mercy(); Ring(); Base(); Under(); Core(); Three(); Seas(); Beyond(); Cards.Run((c, t, v) => Ok(c, t, v)); Parties.Run((c, t, v) => Ok(c, t, v));
Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1;

void Ring() { Tales.Friends((c, t, v) => Ok(c, t, v)); Tales.Run((c, t, v) => Ok(c, t, v), "cordon", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "cordon", 12, false, 0.03, 30); }
void Base() { Tales.Run((c, t, v) => Ok(c, t, v), "fort", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "fort", 8, false, 0.03, 40); }
/* the host's clock and the guests' after an hour */ void Clock() { var w = new World(7); var s = new WorldSim(w, true); var none = new PlayerInput[4]; float most = 0; for (int t = 1; t <= 60 * 3600; t++) { s.Step(t, none); w.Events.Clear(); most = MathF.Max(most, MathF.Abs(w.Time - t * World.Dt)); } Ok(most < 0.002f, "an hour later the host's clock is still the guests'", $"at most {most * 1000:0.00} ms apart"); }
void Make(string only, uint own = 0) { if (only is "" or "cage") Makes.Cage((c, t, v) => Ok(c, t, v)); foreach (var (roles, k, seed) in new[] { ("mm", 1, 7u), ("mb", 1, 9u), ("bm", 2, 11u), ("mmbm", 2, 6u) /* seed 5: all are caught before anybody has seen it coming */ }) if (only.Length == 0 || only == roles) Makes.Run((c, t, v) => Ok(c, t, v), roles, k, own > 0 ? own : seed, length: 260 /* the monster comes ashore small: 75 s pass before anybody is hunted, and the test's makers build when it is near */); }
void Wear() { Wears.Run((c, t, v) => Ok(c, t, v)); Wears.Run((c, t, v) => Ok(c, t, v), "jetpack", 0.02, 0); }
void Ride(string only) { if (only.Length == 0) Wear(); foreach (string w in new[] { "car for four", "tame horse with saddle and reins for four", "flying carpet for four" }) if (only.Length == 0 || w.StartsWith(only)) Rides.Run((c, t, v) => Ok(c, t, v), w); if (only is "" or "crates") Rides.Run((c, t, v) => Ok(c, t, v), "car for four", full: true); }
void Shoal() { foreach (uint s in new uint[] { 7, 9 }) Tales.Shoal((c, t, v) => Ok(c, t, v), s); }
void Under() { Shoal(); Tales.Run((c, t, v) => Ok(c, t, v), "deep", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "deep", 9, false, 0.03, 40); }
void Seas() { Tales.Run((c, t, v) => Ok(c, t, v), "isles", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "isles", 9, false, 0.03, 40); }
void Beyond() { foreach (var c in new[] { "world", "solar", "horizon" }) { Tales.Run((a, t, v) => Ok(a, t, v), c, 7, false); Tales.Run((a, t, v) => Ok(a, t, v), c, 9, false, 0.03, 40); } }
void Three() { Tales.Gulped((c, t, v) => Ok(c, t, v)); Tales.Run((c, t, v) => Ok(c, t, v), "titans", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "titans", 9, false, 0.03, 40); }
void Core() { Tales.Run((c, t, v) => Ok(c, t, v), "fission", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "fission", 9, false, 0.03, 40); }
void Mercy() { Tales.Walls((c, t, v) => Ok(c, t, v)); Tales.Run((c, t, v) => Ok(c, t, v), "mercy", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "mercy", 12, false, 0.03, 30); }
void Wanted() { Tales.Taken((c, t, v) => Ok(c, t, v)); Tales.Run((c, t, v) => Ok(c, t, v), "wanted", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "wanted", 12, false, 0.03, 30); }
void Tale() { Tales.Run((c, t, v) => Ok(c, t, v), "spawn", 7, true); Tales.Run((c, t, v) => Ok(c, t, v), "beach", 7, false); Tales.Run((c, t, v) => Ok(c, t, v), "spawn", 11, false, 0.03, 20); }
void Foot() { OnFoot.Run((c, t, v) => Ok(c, t, v), 3, 60, true); OnFoot.Run((c, t, v) => Ok(c, t, v), 5, 100, false); OnFoot.Run((c, t, v) => Ok(c, t, v), 11, 100, false, 0.03); }
void LongTown() { foreach (var (R, delay, loss) in new[] { (4.5f, 0.05, 0.01), (9f, 0.15, 0.03), (16f, 0.15, 0.08), (25f, 0.25, 0.03) }) Houses.Run((c, t, v) => Ok(c, t, v), R, delay, 0.2 * delay, loss, 300); }
/* how far the town lags is chance in a single match (what is lost when): the mean of all of them and, what one sees, the longest stretch */
void Town() { var lag = new List<(double Share, int Stretch, int Long, long Bits)>(); void Lag() => lag.Add(Houses.Behind); int seed = BadLine.Seed; Houses.Run((c, t, v) => Ok(c, t, v), 6, 0.005, 0.002, 0); Lag(); Houses.Run((c, t, v) => Ok(c, t, v), 9, 0.15, 0.03, 0.03); Lag(); Houses.Run((c, t, v) => Ok(c, t, v), 16, 0.15, 0.03, 0.03, 40); Lag(); foreach (int s in new[] { 7, 10 }) { BadLine.Seed = s; Houses.Run((_, _, _) => { }, 16, 0.15, 0.03, 0.03, 40); Lag(); } BadLine.Seed = seed; Houses.Run((c, t, v) => Ok(c, t, v), 9, 0.15, 0.03, 0.03, 44, true); Lag(); var bad3 = lag.Skip(1).ToArray(); /* the first one has a good line */ Ok(bad3.Average(b => b.Share) < 2, "the houses keep up with the picture", $"behind in {bad3.Average(b => b.Share):0.00} % of the pictures, {bad3.Length} matches: {string.Join(" ", bad3.Select(b => $"{b.Share:0.00}"))}"); Ok(lag.Max(b => b.Stretch) <= 15, "and never stand still so long that one sees it", $"at most {lag.Max(b => b.Stretch) / 60.0:0.00} s at a stretch"); }
void Fight() { foreach (var (r, d, j, l) in new[] { (3f, 0.005, 0.002, 0.0), (3f, 0.15, 0.03, 0.03), (14f, 0.15, 0.03, 0.03), (5f, 0.15, 0.03, 0.03) }) Fights.Run((c, t, v) => Ok(c, t, v), r, d, j, l, r == 5); }

void Bits()
{
    var r = new Random(1); var b = new byte[4000]; var v = new List<(int, int)>(); var w = new BitWriter(b);
    for (int i = 0; i < 1000; i++) { int k = r.Next(1, 33); uint u = (uint)r.NextInt64(1L << k); w.U(u, k); v.Add((unchecked((int)u), k)); int z = r.Next(3) == 0 ? r.Next(int.MinValue, int.MaxValue) : r.Next(-50, 50); w.Var(z); v.Add((z, 0)); if (w.Bits > 31000) break; }
    var q = new BitReader(b.AsSpan(0, w.Bytes)); bool ok = true; foreach (var (x, k) in v) ok &= k == 0 ? q.Var() == x : unchecked((int)q.U(k)) == x; Ok(ok && !q.Bad && !w.Overflow, "bits come out as they went in", v.Count + " values"); q.U(32); q.U(32); Ok(q.Bad, "  reading past the end is noticed");
}

void Snapshots()
{
    { double worst = 0; bool order = true, small = true; int was = int.MinValue + 1; for (int i = -4000; i <= 4000; i++) { float v = MathF.Sign(i) * MathF.Pow(10, Math.Abs(i) / 200f - 3); int c = NetConst.Pack(v, NetConst.Unit); order &= c >= was; was = c; if (v != 0) { float back = NetConst.At(c); if (MathF.Abs(v) > 100) worst = Math.Max(worst, Math.Abs(back / (double)v - 1)); else small &= Math.Abs(back - v) <= 0.0005f; } } Ok(order && small && worst < 2e-5, "a place from a millimetre to the end of the cosmos fits a whole number", $"off by at most {worst * 1e6:0.0} millionths beyond 100 m"); }
    var r = new Random(2); var a = new Frame { Tick = 100, Present = uint.MaxValue }; var held = new Frame(); var got = new Frame(); var buf = new byte[NetConst.MaxPacket]; Frame? hb = null, gb = null; bool same = true, all = false; int big = 0, cuts = 0, first = 0;
    for (int step = 0; step < 400; step++)
    {
        a.Tick += 3; for (int i = 0; i < 32; i++) { if (r.Next(200) == 0) a.Present ^= 1u << i; for (int f = 0; f < ActorState.Fields; f++) if (r.Next(step < 200 ? 2 : 30) == 0) a.A[i][f] += r.Next(-90000, 90000); }
        var w = new BitWriter(buf); Snapshot.Write(ref w, a, hb, held = new Frame(), first, NetConst.MaxPacket * 8, out int cut); first = Math.Max(0, cut); if (cut >= 0) cuts++; big = Math.Max(big, w.Bytes);
        var q = new BitReader(buf.AsSpan(0, w.Bytes)); got = new Frame(); same &= Snapshot.Read(ref q, gb, got, a.Tick) && !w.Overflow && got.Present == held.Present; for (int i = 0; i < 32; i++) if ((held.Present >> i & 1) != 0) for (int f = 0; f < ActorState.Fields; f++) same &= got.A[i][f] == held.A[i][f]; if (r.Next(4) != 0) { hb = held; gb = got; } if (step == 199) all = cuts > 0;
    }
    Ok(same, "32 monsters changing wildly: the host knows exactly what the guest holds, also when not all fits", $"largest {big} bytes, cut {cuts} times"); Ok(all && big <= NetConst.MaxPacket, "  no packet over " + NetConst.MaxPacket);
}

void Match(string name, double delay, double jit, double loss)
{
    Console.WriteLine($"-- four players, three rivals, {name}"); var L = new BadLine { Delay = delay, Jitter = jit, Loss = loss }; var hs = new ToySim(7, 3); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 7, 3 }); hs.SeenBy = H.SeenBy;
    var ends = new List<BadLine.End>(); var G = new List<GuestSession>(); var S = new List<ToySim>(); for (int i = 0; i < 3; i++) { var e = L.Guest(); ends.Add(e); var s = new ToySim(7, 0); S.Add(s); G.Add(new GuestSession(e, s, i + 1, (ulong)(i + 10))); }
    var rnd = new Random(3); double dt = 1 / 144.0, acc = 0; int minute = 0; var truth = new Dictionary<int, float[]>(); double ownErr = 0, otherErr = 0, worstJump = 0; int n = 0; var lastX = new Dictionary<(int, int), (float, float)>(); long b0h = 0; var b0 = new long[3]; double t0 = 0; int lostKey = 0; double[] owns = new double[0]; var list = new List<double>(); var others = new List<double>();
    while (L.Now < 40)
    {
        L.Now += dt; acc += dt * NetConst.Rate; PlayerInput Rand(PlayerInput p) { if (rnd.Next(60) == 0) { p.MoveX = (sbyte)rnd.Next(-127, 128); p.MoveZ = (sbyte)rnd.Next(-127, 128); p.AimYaw = (ushort)rnd.Next(65536); p.Buttons = (ushort)rnd.Next(4); } return p; }
        H.Input = Rand(H.Input); while (acc >= 1) { acc--; H.Step(); var f = new float[hs.ActorCount * 2]; for (int i = 0; i < hs.ActorCount; i++) { f[2 * i] = hs.Actor(i).X / NetConst.Unit; f[2 * i + 1] = hs.Actor(i).Z / NetConst.Unit; } truth[H.Tick] = f; }
        for (int g = 0; g < 3; g++)
        {
            G[g].Input = Rand(G[g].Input); G[g].Update(dt); if (L.Now < 5 || G[g].State != GuestState.Playing) continue; if (t0 == 0 && g == 0) { t0 = L.Now; b0h = H.BytesOut; for (int i = 0; i < 3; i++) b0[i] = ends[i].BytesIn; lostKey = H.InputTrouble(1).missing; }
            for (int k = 0; k < hs.ActorCount; k++) { float x, z; if (k == G[g].Actor) G[g].Own(out x, out _, out z); else if (!G[g].Seen(k, out _, out x, out _, out z)) continue; if (lastX.TryGetValue((g, k), out var o)) worstJump = Math.Max(worstJump, Math.Sqrt((x - o.Item1) * (x - o.Item1) + (z - o.Item2) * (z - o.Item2)) / dt); lastX[(g, k)] = (x, z);
                if (k != G[g].Actor && truth.TryGetValue((int)G[g].ViewTick, out var f) && f.Length > 2 * k) others.Add(Math.Sqrt((x - f[2 * k]) * (x - f[2 * k]) + (z - f[2 * k + 1]) * (z - f[2 * k + 1]))); }
        }
        minute++;
    }
    _ = ownErr; _ = otherErr; _ = n; _ = owns; double sec = L.Now - t0; others.Sort(); double P(double q) => others[(int)(others.Count * q)];
    Ok(G.All(g => g.State == GuestState.Playing), "all are in and stay in"); int corr = G.Sum(g => g.Corrections); /* one line in eight with 10 % lost has a burst of a third of a second without any input: the host lets go of the body then, that is two metres (net_test lines: 16 lines) */ Ok(G.Max(g => g.LargestCorrection) < (loss > 0.05 ? 2.5 : 1.0) && corr < 0.3 * 3 * 40, "the own body answers at once and is hardly ever set right", $"{corr / 3.0 / 40:0.00} corrections a second each, largest {G.Max(g => g.LargestCorrection):0.00} m");
    var tr = Enumerable.Range(1, 3).Select(s => H.InputTrouble(s)).ToArray(); double miss = tr.Sum(x => x.missing) / 3.0 / (40 * 60); Ok(miss < 0.03, "the host has the guests' inputs at their turn", $"{100 * (1 - miss):0.0} %"); Ok(P(0.5) < 0.12 && P(0.99) < 1.0, "the others are shown where they really were", $"middle {P(0.5):0.000} m, 99 of 100 below {P(0.99):0.00} m, {G[0].ViewLag * 1000 / 60} ms ago"); Ok(worstJump * dt < 0.6, "  without leaps (monsters of R 2)", $"at most {worstJump * dt:0.00} m from one picture to the next at 144 a second; running is 0.10");
    double up = G.Average(g => g.BytesOut) / 40, down = Enumerable.Range(0, 3).Average(i => (ends[i].BytesIn - b0[i]) / sec); Ok(down < 9000 && up < 5000 && H.LargestPacket <= NetConst.MaxPacket, "bytes a second", $"to each guest {down:0} (with all headers), from each {up:0}, host sends {(H.BytesOut - b0h) / sec:0}, largest packet {H.LargestPacket}");
    // stop the world's changes by waiting out the line; then all worlds are alike
    long hash = 0; int want; for (int i = 0; i < 400; i++) { L.Now += dt; foreach (var g in G) g.Update(dt); } want = S[0].Eaten.Count(x => x); hash = (long)hs.WorldHash(); Ok(S.All(s => (long)s.WorldHash() == hash) && want > 100, "the same houses stand and the same food is gone on all four", $"{want} eaten, {hs.Floors.Count(f => f < 12)} houses hurt"); _ = truth; _ = minute; _ = lostKey;
}

/* a wood in front of the beach: one guest walks through it and fells it, the other guest and a late one see the same */
void Trees()
{
    Console.WriteLine("-- through a wood, R 2, 60 to 90 ms each way, 3 % lost"); World Make() { var w = new World(7); var at = WorldSim.Shore(w, 1, 0, 2); for (int i = 0; i < 90; i++) { float d = 8 + i, o = i % 5 - 2, x = at.X + MathF.Sin(at.Yaw) * d + MathF.Cos(at.Yaw) * o, z = at.Z + MathF.Cos(at.Yaw) * d - MathF.Sin(at.Yaw) * o; w.Food.Add(FoodKind.Tree, x, w.Island.HeightAt(x, z), z, i, i % 9 == 8 ? 3.9f : 2, 0.01f); } return w; }
    var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var hs = new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 2)); var H = new HostSession(L.Host, hs, 4, 0, BitConverter.GetBytes(7)); var G = new List<GuestSession>(); var S = new List<WorldSim>(); double dt = 1 / 120.0, acc = 0; int told = 0;
    for (; L.Now < 24;)
    {
        if (G.Count == 0 || G.Count == 1 && L.Now > 1 || G.Count == 2 && L.Now > 14) { var s = new WorldSim(Make(), false); S.Add(s); G.Add(new GuestSession(L.Guest(), s, G.Count, (ulong)G.Count + 5)); }
        L.Now += dt; acc += dt * 60; while (acc >= 1) { acc--; H.Step(); hw.Events.Clear(); }
        for (int g = 0; g < G.Count; g++) { var c = new Command(); if (g == 0 && L.Now is > 2 and < 20) { var a = WorldSim.Shore(hw, 1, 0, 2); c.MoveX = MathF.Sin(a.Yaw); c.MoveZ = MathF.Cos(a.Yaw); } G[g].Input = WorldSim.Pack(c); G[g].Update(dt); if (G[g].State == GuestState.Playing) S[g].Show(G[g]); if (g == 1) told += S[g].World.Events.Count(e => e.Kind == EventKind.Fell); S[g].World.Events.Clear(); }
    }
    var f = hw.Food; int down = f.Felled.AsSpan(0, f.Count).Count(true), stand = Enumerable.Range(0, f.Count).Count(i => f.Size[i] > 3.5f && !f.Felled[i]); Ok(down > 10 && stand == 10 && told == down && S.All(s => s.World.Food.Felled.AsSpan(0, f.Count).SequenceEqual(f.Felled.AsSpan(0, f.Count)) && Enumerable.Range(0, f.Count).All(i => !f.Felled[i] || Math.Abs(Num.AngDiff(s.World.Food.FallYaw[i], f.FallYaw[i])) < 0.001f)), "the same trees lie the same way, also for who comes later; the thick ones stand", $"{down} felled, {stand} thick ones stand");
    Ok(G[0].LargestCorrection < 0.6, "the own body, guessed between trunks", $"{G[0].Corrections / 18.0:0.00} corrections a second, largest {G[0].LargestCorrection:0.00} m");
}

void Real(float r, double delay, double jit, double loss)
{
    Console.WriteLine($"-- the real rules, three players of R {r}, {1000 * delay:0} to {1000 * (delay + jit):0} ms each way, {100 * loss:0} % lost"); World Make() { var w = new World(7); Scatter.Fill(w); return w; }
    var L = new BadLine { Delay = delay, Jitter = jit, Loss = loss }; var hw = Make(); var hs = new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, r)); var H = new HostSession(L.Host, hs, 4, 0, BitConverter.GetBytes(7)); var G = new List<GuestSession>(); var S = new List<WorldSim>(); var e = new List<BadLine.End>();
    for (int i = 0; i < 2; i++) { var s = new WorldSim(Make(), false); S.Add(s); e.Add(L.Guest()); G.Add(new GuestSession(e[i], s, i + 1, (ulong)i + 5)); }
    var rnd = new Random(11); var cmd = new Command[3]; double dt = 1 / 120.0, acc = 0, worst = 0; var last = new float[2, 3]; var clock = new System.Diagnostics.Stopwatch(); int pics = 0;
    for (; L.Now < 40;)
    {
        L.Now += dt; acc += dt * 60; bool quiet = L.Now > 36; for (int p = 0; p < 3; p++) { if (rnd.Next(150) == 0) { double a = rnd.NextDouble() * Math.Tau; cmd[p].MoveX = (float)Math.Cos(a); cmd[p].MoveZ = (float)Math.Sin(a); cmd[p].Run = rnd.Next(2) == 0; Monster me = hw.Monsters[Math.Min(p, hw.Monsters.Count - 1)]; if (rnd.Next(3) > 0) { double b = Math.Atan2(-me.X, -me.Z); cmd[p].MoveX = (float)Math.Sin(b); cmd[p].MoveZ = (float)Math.Cos(b); } } cmd[p].Jump = rnd.Next(400) == 0; if (quiet) cmd[p] = default; }
        H.Input = WorldSim.Pack(cmd[0]); while (acc >= 1) { acc--; H.Step(); hw.Events.Clear(); }
        for (int g = 0; g < 2; g++) { G[g].Input = WorldSim.Pack(cmd[g + 1]); clock.Start(); G[g].Update(dt); if (G[g].State == GuestState.Playing) S[g].Show(G[g]); clock.Stop(); pics++; S[g].World.Events.Clear(); if (L.Now < 3) continue; for (int k = 0; k < 3; k++) { Monster m = S[g].World.Monsters[k]; if (L.Now > 3.1) worst = Math.Max(worst, Math.Abs(m.X - last[g, k]) / m.R); last[g, k] = m.X; } }
    }
    int gone = hw.Food.Alive.AsSpan(0, hw.Food.Count).Count(false); Ok(G.All(g => g.State == GuestState.Playing), "all play"); Ok(gone > 0 && S.All(s => s.WorldHash() == hs.WorldHash()), "the same things are eaten everywhere", $"{gone} of {hw.Food.Count}, own meals shown at once {S.Sum(s => s.MealsRight)}, given back {S.Sum(s => s.MealsWrong)}"); { var f = hw.Food; int down = f.Felled.AsSpan(0, f.Count).Count(true); Ok(S.All(s => s.World.Food.Felled.AsSpan(0, f.Count).SequenceEqual(f.Felled.AsSpan(0, f.Count)) && Enumerable.Range(0, f.Count).All(i => !f.Felled[i] || Math.Abs(Num.AngDiff(s.World.Food.FallYaw[i], f.FallYaw[i])) < 0.001f)), "the same trees lie, the same way", down + " felled"); }
    double place = 0, size = 0; for (int g = 0; g < 2; g++) for (int k = 0; k < 3; k++) { Monster a = hw.Monsters[k], b = S[g].World.Monsters[k]; place = Math.Max(place, Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z)) / a.R); size = Math.Max(size, Math.Abs(a.R / b.R - 1)); }
    Ok(place < 0.05 && size < 0.01, "standing still, everybody stands at the same place, as big", $"{place:0.000} body radii apart, R {string.Join(" ", hw.Monsters.Select(m => m.R.ToString("0.00")))}");
    Ok(G.Max(g => g.LargestCorrection) < 0.6 * hw.Monsters.Max(m => m.R) + 0.3, "the own body, guessed with the real walk", $"{G.Sum(g => g.Corrections) / 2.0 / 37:0.00} corrections a second, largest {G.Max(g => g.LargestCorrection):0.00} m"); Ok(worst < 0.5, "no leaps", $"at most {worst:0.00} body radii from one picture to the next"); Ok(H.LargestPacket <= 1200, "bytes a second to a guest, from a guest", $"{e.Average(x => x.BytesIn) / 40:0}, {G.Average(g => g.BytesOut) / 40:0}; a guest's session costs {clock.Elapsed.TotalMilliseconds / pics:0.000} ms a picture");
}

void Scuffle()
{
    Console.WriteLine("-- two that push against each other for 30 s, R 3, 60 to 90 ms each way, 3 % lost"); World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var hs = new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 3)); var H = new HostSession(L.Host, hs, 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var g = new GuestSession(L.Guest(), gs, 1, 3); int touch = 0, steps = 0; double sum = 0;
    for (int i = 0; i < 33 * 60; i++) { L.Now += 1 / 60.0; Command To(Monster a, Monster b, float side) { float x = b.X - a.X + side * MathF.Sin(i / 90f) * 6, z = b.Z - a.Z + side * MathF.Cos(i / 70f) * 6, d = MathF.Sqrt(x * x + z * z) + 0.01f; return new Command { MoveX = x / d, MoveZ = z / d, Run = side > 0 }; }
        if (hw.Monsters.Count > 1) { Monster a = hw.Monsters[0], b = hw.Monsters[1]; H.Input = WorldSim.Pack(To(a, b, 1)); g.Input = WorldSim.Pack(To(b, a, -1)); if (i > 180) { steps++; if (Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)) < 0.63 * (a.R + b.R)) touch++; } } H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State == GuestState.Playing) { gs.Show(g); if (i > 180) sum = Math.Max(sum, g.LargestCorrection); } gs.World.Events.Clear(); }
    Ok(touch > steps / 10, "they do touch", $"{100 * touch / steps} % of the time"); Ok(g.LargestCorrection < 1.5, "the guess holds in a scuffle", $"{g.Corrections / 33.0:0.0} corrections a second, largest {g.LargestCorrection:0.00} m, body of 3 m, together {g.CorrectionSum:0.0} m"); _ = sum;
}

void Leaps()
{
    Console.WriteLine("-- a guest that leaps (the Dash) again and again, on land, 60 s, R 3, 60 to 90 ms each way, 3 % lost"); World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var H = new HostSession(L.Host, new WorldSim(hw, true, (s, k) => { var m = WorldSim.Shore(hw, s, k, 3); if (s == 1) { m.X *= 0.6f; m.Z *= 0.6f; } m.Powers.SetLevel(Power.Dash, 2); return m; }), 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var g = new GuestSession(L.Guest(), gs, 0, 3); int leaps = 0, c0 = 0; float way = 0, most = 0; double sum0 = 0;
    for (int i = 0; i < 63 * 60; i++) { L.Now += 1 / 60.0; int t = i % 480; float a = i / 300f; g.Input = WorldSim.Pack(new Command { MoveX = MathF.Sin(a), MoveZ = MathF.Cos(a), Dash = t is > 200 and < 206 }); H.Step(); foreach (var e in hw.Events) if (e.Kind == EventKind.Dash) leaps++; hw.Events.Clear(); g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; gs.Show(g); gs.World.Events.Clear(); if (i == 120) { c0 = g.Corrections; sum0 = g.CorrectionSum; } if (hw.Monsters.Count > 1) { Monster m = hw.Monsters[1]; way = MathF.Sqrt(m.KnockX * m.KnockX + m.KnockZ * m.KnockZ); most = Math.Max(most, way); } }
    Ok(leaps >= 6, "it leaps", $"{leaps} times, {most:0} m/s"); Ok(g.CorrectionSum - sum0 < 0.5 * leaps, "  its guess holds in the leap", $"{g.Corrections - c0} corrections in 61 s, {(g.CorrectionSum - sum0) / Math.Max(1, leaps):0.00} m a leap");
}

void Dives()
{
    Console.WriteLine("-- a guest swims out, dives, comes up and leaps, 60 s, R 3, 60 to 90 ms each way, 3 % lost"); World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var H = new HostSession(L.Host, new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 3)), 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var g = new GuestSession(L.Guest(), gs, 1, 3); int under = 0, seen = 0, leaps = 0, n = 0, c0 = 0; float deep = 0; bool air = false;
    for (int i = 0; i < 63 * 60; i++)
    {
        L.Now += 1 / 60.0; int t = i % 600; bool sea = false; if (hw.Monsters.Count > 1) { Monster m = hw.Monsters[1]; float d = MathF.Sqrt(m.X * m.X + m.Z * m.Z) + 0.01f; sea = m.Depth > 5 * m.R; float a = sea ? i / 200f : MathF.Atan2(m.X, m.Z); g.Input = WorldSim.Pack(new Command { MoveX = MathF.Sin(a), MoveZ = MathF.Cos(a), Run = true, Down = sea && t < 300, Jump = sea && t >= 300 && t < 480 }); }
        H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State == GuestState.Playing) { gs.Show(g); if (i == 300) c0 = g.Corrections; if (gs.World.Monsters.Count > 1) { Monster m = hw.Monsters[1], q = gs.World.Monsters[1]; n++; if (m.Sunk > 0) under++; if (m.Hidden && q.Hidden) seen++; deep = Math.Max(deep, m.Sunk); if (m.Air && !air) leaps++; air = m.Air; } } gs.World.Events.Clear();
    }
    Ok(under > 600 && leaps > 0, "it dives and leaps", $"{under / 60.0:0} s under water, {deep:0.0} m deep, {leaps} times in the air"); Ok(seen > 300, "  the guest's own PC knows that it is under water", $"both say hidden for {seen / 60.0:0} s"); Ok(g.Corrections - c0 < 60, "  its guess holds under water", $"{(g.Corrections - c0) / 58.0:0.0} corrections a second");
}

void Stalls()
{
    Console.WriteLine("-- a guest whose PC stands still: while it builds the island, and in the middle of the match"); foreach (double stop in new[] { 0.5, 1.5, 3, 8, 25 })
    {
        World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var H = new HostSession(L.Host, new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 3)), 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); double still = 0; var g = new GuestSession(L.Guest(), gs, 1, 3); g.Welcomed = () => still = stop;
        void Run(double s) { for (double end = L.Now + s; L.Now < end;) { L.Now += 1 / 60.0; H.Step(); hw.Events.Clear(); if (still > 0) { still -= 1 / 60.0; continue; } g.Input = WorldSim.Pack(new Command { MoveX = MathF.Sin((float)L.Now), MoveZ = MathF.Cos((float)L.Now) }); g.Update(1 / 60.0); if (g.State == GuestState.Playing) gs.Show(g); gs.World.Events.Clear(); } }
        Run(stop + 3); int m0 = H.InputTrouble(1).missing; Run(5); int a = H.InputTrouble(1).missing - m0; still = Math.Min(stop, 8); Run(still + 3); m0 = H.InputTrouble(1).missing; Run(5); int b = H.InputTrouble(1).missing - m0; int lag = g.ViewLag;
        Ok(g.State == GuestState.Playing && a < 20 && b < 20 && lag > 5, $"stood still for {stop} s: three seconds later its inputs are in time again", $"{g.State}, in {H.IsIn(1)}, missing {a} and {b} of 300, sees the others {lag * 1000 / 60} ms ago");
    }
}

/* the first start on a weak PC: pictures of four seconds each while they are made ready, then nothing for forty; the host waits. Awake, fifteen seconds of silence are too many */
void Ready()
{
    Console.WriteLine("-- a guest that makes its pictures ready for a long time"); World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var H = new HostSession(L.Host, new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 3)), 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var g = new GuestSession(L.Guest(), gs, 1, 3) { Busy = true }; bool stayed = true;
    void Go(double secs, double pic) { double next = L.Now; for (double end = L.Now + secs; L.Now < end;) { L.Now += 1 / 60.0; H.Step(); hw.Events.Clear(); if (L.Now >= next) { next += pic; g.Update(pic); if (g.State == GuestState.Playing) gs.Show(g); gs.World.Events.Clear(); } if (L.Now > 3) stayed &= H.IsIn(1); } }
    Go(2, 1 / 60.0); Go(40, 4); Go(40, 40); Ok(stayed && g.State == GuestState.Playing, "the host waits for it"); g.Busy = false; Go(3, 1 / 60.0); Go(12, 12); bool still = H.IsIn(1); Go(3, 1 / 60.0); Go(17, 17); Ok(still && !H.IsIn(1), "once it is awake, twelve seconds are borne, seventeen of silence are a cut line");
}
void Slow()
{
    Console.WriteLine("-- PCs that draw very slowly, 90 s"); foreach (var (hostPic, guestPic) in new[] { (1 / 60.0, 0.2), (1 / 60.0, 1.0), (1 / 60.0, 3.0), (0.12, 1 / 60.0), (0.2, 1 / 60.0), (0.4, 1 / 60.0), (1.0, 1 / 60.0), (3.0, 1 / 60.0), (1.0, 1.5) })
    {
        World Make() { var w = new World(7); Scatter.Fill(w); return w; } var L = new BadLine { Delay = 0.03, Jitter = 0.01, Loss = 0.01 }; var hw = Make(); var H = new HostSession(L.Host, new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, 3)), 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var g = new GuestSession(L.Guest(), gs, 1, 3); var clock = new Clock(); double nh = 0, ng = 0; bool stayed = true; int moved = 0; float x0 = 0;
        while (L.Now < 90) { L.Now += 1 / 240.0; if (L.Now >= nh) { nh += hostPic; for (int n = clock.Advance(hostPic, 5); n > 0; n--) H.Step(); hw.Events.Clear(); if (hw.Monsters.Count > 1 && hw.Monsters[1].X != x0) { moved++; x0 = hw.Monsters[1].X; } } if (L.Now >= ng) { ng += guestPic; g.Input = WorldSim.Pack(new Command { MoveX = MathF.Sin((float)L.Now), MoveZ = MathF.Cos((float)L.Now) }); g.Update(guestPic); if (g.State == GuestState.Playing) gs.Show(g); gs.World.Events.Clear(); } if (L.Now > 12 && (g.State != GuestState.Playing || !H.IsIn(1))) stayed = false; }
        Ok(stayed && moved > 5, $"a picture takes the host {hostPic:0.00} s, the guest {guestPic:0.00} s: the guest stays in and can move", $"{g.State}, host's clock {H.Tick / 60.0:0} s of 90, inputs missing {100 * H.InputTrouble(1).missing / Math.Max(1, H.Tick)} %");
    }
}

void Giants()
{
    Console.WriteLine("-- the wide sea: two giants of R 600, one swallows the first island; 60 to 90 ms each way, 3 % lost"); World Make() { var w = new World(7); Scatter.Fill(w); w.Isles = new Isles(w, true); return w; } var L = new BadLine { Delay = 0.06, Jitter = 0.03, Loss = 0.03 }; var hw = Make(); var hs = new WorldSim(hw, true, (s, k) => new Monster(Species.Deepmaw, 1500 + s * 4000, 1200, 600)); var H = new HostSession(L.Host, hs, 2, 0, new byte[] { 1 }); var gs = new WorldSim(Make(), false); var ge = L.Guest(); var g = new GuestSession(ge, gs, 0, 3);
    Ok(WorldSim.ListOf(hw) == WorldSim.ListOf(gs.World), "both made the same list", hw.Food.Count + " things"); int most = 0, ev0 = 0, burst = 0; double took = -1, at = -1; long b0 = 0; int miss0 = 0;
    for (int i = 0; i < 60 * 60; i++) { L.Now += 1 / 60.0; Monster a = hw.Monsters[0]; H.Input = i > 300 && i < 3000 ? WorldSim.Pack(new Command { MoveX = hw.Isles.HomeThere ? -a.X / 2000 : 0.7f, MoveZ = hw.Isles.HomeThere ? -a.Z / 2000 : 0.7f }) : default; bool there = hw.Isles.HomeThere; long out0 = H.BytesOut; H.Step(); most = (int)Math.Max(most, H.BytesOut - out0); hw.Events.Clear(); if (there && !hw.Isles.HomeThere) { at = L.Now; ev0 = g.EventsTaken; b0 = H.BytesOut; miss0 = H.InputTrouble(1).missing; } g.Input = i > 300 && i < 3000 ? WorldSim.Pack(new Command { MoveX = MathF.Sin(i / 200f), MoveZ = MathF.Cos(i / 200f), Run = true }) : default; g.Update(1 / 60.0); if (g.State == GuestState.Playing) gs.Show(g); gs.World.Events.Clear(); if (at > 0 && took < 0 && gs.WorldHash() == hs.WorldHash()) { took = L.Now - at; burst = (int)(H.BytesOut - b0); } }
    Ok(at > 0 && took >= 0 && took < 2, "the island goes with everything on it, on both PCs", $"{H.Log.Count} changes, alike after {took:0.0} s, {burst} bytes in that time, at most {most} in one step"); Ok(H.InputTrouble(1).missing - miss0 < 20, "  and the guest plays on through it", $"inputs missing since: {H.InputTrouble(1).missing - miss0}"); double ship = 0; for (int s = 0; s < hw.Isles.Ships.Length; s++) { int f = hw.Isles.Ships[s].Food; if (!hw.Food.Alive[f]) continue; ship = Math.Max(ship, Math.Sqrt(Math.Pow(hw.Food.X[f] - gs.World.Food.X[f], 2) + Math.Pow(hw.Food.Z[f] - gs.World.Food.Z[f], 2))); }
    Ok(ship < 6, "ships sail at the same places", $"at most {ship:0.0} m apart"); Ok(g.LargestShare < 0.6, "the own body (it eats the ground under its feet, and hears of that a round trip later)", $"{g.Corrections / 60.0:0.0} corrections a second, largest {g.LargestCorrection:0.0} m, never more than {g.LargestShare:0.00} of the body's radius (600 m at first, over 1000 at the end)"); double far = 0; for (int k = 0; k < 2; k++) far = Math.Max(far, Math.Abs(hw.Monsters[k].X - gs.World.Monsters[k].X)); Ok(far < 5, "at rest both stand at the same places", $"{far:0.0} m"); Ok(gs.WorldHash() == hs.WorldHash(), "the same things are left");
}

void Seats()
{
    Console.WriteLine("-- coming and going"); var L = new BadLine { Delay = 0.03, Jitter = 0.01, Loss = 0.02 }; var hs = new ToySim(7, 1); var H = new HostSession(L.Host, hs, 3, 0, new byte[] { 1 }); GuestSession New(ulong t, out ToySim s, out BadLine.End e) { s = new ToySim(7, 0); e = L.Guest(); return new GuestSession(e, s, 1, t); } double acc = 0; void Run(double s, params GuestSession[] g) { for (double end = L.Now + s; L.Now < end;) { L.Now += 1 / 60.0; acc += 1; while (acc >= 1) { acc--; H.Step(); } foreach (var x in g) x.Update(1 / 60.0); } }
    var a = New(1, out var sa, out var ea); Run(20, a); var b = New(2, out var sb, out var eb); Run(2, a, b); var c = New(3, out _, out _); Run(1, a, b, c); Ok(a.State == GuestState.Playing && b.State == GuestState.Playing && a.Seat != b.Seat, "two guests, two seats"); Ok(c.State == GuestState.Refused && c.Why == Refusal.Full, "a third is told that it is full"); var old = New(4, out _, out _); old.Build = NetConst.Build + 1; Run(1, a, b, old); Ok(old.State == GuestState.Refused && old.Why == Refusal.Version, "another build of the game is told so"); Ok(sb.WorldHash() == sa.WorldHash() && b.EventsTaken > 100, "who comes later gets the world as it is by now", b.EventsTaken + " changes");
    int act = a.Actor; hs.Actor(act).Health = 555; ea.Vanish(); a.Update(0.01); Run(12, b); bool still = H.IsIn(a.Seat); Run(4, b); Ok(still && !H.IsIn(a.Seat), "a silent guest is given up after fifteen seconds; its body stays for the computer", hs.Actor(act).Seat.ToString()); var a2 = New(1, out var sa2, out _); Run(2, a2, b); Ok(a2.State == GuestState.Playing && a2.Actor == act && hs.Actor(act).Health == 555, "who returns gets the same body back"); Ok(sa2.WorldHash() == sb.WorldHash(), "  and the same world");
    L.Cut = true; Run(3, a2, b); Ok(a2.Silence > 2 && a2.State == GuestState.Playing, "line cut for three seconds: the guest knows", $"{a2.Silence:0.0} s"); L.Cut = false; Run(2, a2, b); a2.Own(out float x, out _, out float z); Ok(a2.Silence < 0.3 && Math.Abs(x - hs.Actor(act).X / 1024f) < 1.5 && Math.Abs(z - hs.Actor(act).Z / 1024f) < 1.5, "  and plays on when it is back"); b.Bye(); Run(1, a2); Ok(!H.IsIn(b.Seat), "a goodbye frees the seat at once"); H.Close(); Run(1, a2); Ok(a2.State == GuestState.Ended, "the host closes: the guest is told", a2.State.ToString());
}

void Fair()
{
    Console.WriteLine("-- who bites what it sees, bites"); foreach (bool look in new[] { false, true })
    {
        var L = new BadLine { Delay = 0.06, Jitter = 0.02, Loss = 0.02 }; var hs = new ToySim(7, 1); var H = new HostSession(L.Host, hs, 2, 0, new byte[] { 1 }); if (look) hs.SeenBy = H.SeenBy; var s = new ToySim(7, 0); var g = new GuestSession(L.Guest(), s, 1, 9); int saw = 0, cool = 0; hs.Actor(0).Size = 2 * 16384;
        for (int i = 0; i < 60 * 60; i++) { L.Now += 1 / 60.0; H.Step(); PlayerInput p = default; if (i > 200 && g.Seen(0, out _, out float x, out _, out float z)) { g.Own(out float ox, out _, out float oz); float dx = x - ox, dz = z - oz, d = MathF.Sqrt(dx * dx + dz * dz); if (d > 5.7f) { p.MoveX = (sbyte)(127 * dx / d); p.MoveZ = (sbyte)(127 * dz / d); } if (cool-- <= 0 && d > 5.2f && d < 5.95f) { p.Buttons = ToySim.Bite; saw++; cool = 20; } } g.Input = p; g.Update(1 / 60.0); }
        double q = hs.Bites == 0 ? 0 : (double)hs.Hits / hs.Bites; if (look) Ok(q > 0.9 && hs.Bites > 20, "with the look back, at the very edge of the reach", $"{hs.Hits} of {hs.Bites} hit"); else Console.WriteLine($"     without it {hs.Hits} of {hs.Bites}"); _ = saw;
    }
}

void Rubbish()
{
    var L = new BadLine(); var hs = new ToySim(7, 2); var H = new HostSession(L.Host, hs, 4, 0, new byte[] { 1 }); var e = L.Guest(); var gs = new ToySim(7, 0); var ge = L.Guest(); var g = new GuestSession(ge, gs, 1, 4); var r = new Random(4); string err = "";
    try { for (int i = 0; i < 20000; i++) { L.Now += 1 / 60.0; var b = new byte[r.Next(0, 300)]; r.NextBytes(b); if (b.Length > 0) b[0] = (byte)r.Next(0, 9); e.Send(0, b, false); if (r.Next(3) == 0) { r.NextBytes(b); if (b.Length > 0) b[0] = (byte)r.Next(4, 7); L.Host.Send(ge.Id_(), b, false); } H.Step(); g.Update(1 / 60.0); } } catch (Exception x) { err = x.GetType().Name + " " + x.Message + x.StackTrace?.Split('\n')[0]; }
    Ok(err == "", "20 000 packets of rubbish break neither side", err);
}

void Memory()
{
    var L = new BadLine(); var hs = new ToySim(7, 3); var H = new HostSession(new Silent(), hs, 4, 0, new byte[] { 1 }); for (int i = 0; i < 3000; i++) H.Step(); long m0 = GC.GetAllocatedBytesForCurrentThread(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 6000; i++) H.Step(); double us = w.Elapsed.TotalMicroseconds / 6000; Ok((GC.GetAllocatedBytesForCurrentThread() - m0) / 6000.0 < 20, "a step of the host's session allocates next to nothing", $"{(GC.GetAllocatedBytesForCurrentThread() - m0) / 6000.0:0.0} bytes, {us:0.0} microseconds"); _ = L;
}

sealed class Silent : ITransport { public void Send(int p, ReadOnlySpan<byte> d, bool r) { } public bool Poll(byte[] b, out int p, out int l, out NetSignal s) { p = l = 0; s = NetSignal.Data; return false; } public void Drop(int p) { } }
static class X { public static int Id_(this BadLine.End e) => e.Id; }
