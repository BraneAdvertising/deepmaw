// What the rules cost the processor, system by system, in whole matches played by the pilot: time of a step (middle, 99 %, longest, and what the longest ones did), garbage of every system, memory.
//   dotnet run -c Release --project godot/test/perf                    the standard set (about a minute), PASS / FAIL against the budget; rehearsed and translated first, as in the game (--cold: not)
//   ... -- --mode=free --r=8 --minutes=10 --seed=7 [--breaking] [--rehearse]   one match, all numbers; the program is cold, as after a start, unless it rehearses
// Times are those of the machine it runs on: compare old with new on the same machine. Garbage, counts and the ranking hold everywhere.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Combat;

string Arg(string n) { foreach (var a in args) if (a == "--" + n) return ""; else if (a.StartsWith("--" + n + "=")) return a[(n.Length + 3)..]; return null; }
float ArgF(string n, float d) => Arg(n) is { Length: > 0 } s ? float.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : d;

int bad = 0; void Check(string name, bool ok, string info) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  {info}"); if (!ok) bad++; }
if (Arg("rehearse") != null) Loading();
if (Arg("mode") != null || Arg("r") != null) { Play(Arg("mode") ?? "free", ArgF("r", 0.4f), ArgF("minutes", 10), (uint)ArgF("seed", 7), Arg("breaking") != null, true); return 0; }
if (Arg("cold") == null && Arg("rehearse") == null) Loading();   // as the game does before its first picture (Main.cs waits for it): without it the first step is .NET translating the rules, not the rules; --cold leaves it out
Play("free", 4, 0.2f, 1, false, false);
foreach (var (mode, r, min) in new[] { ("free", 0.4f, 4f), ("free", 8f, 4f), ("free", 40f, 4f), ("free", 17000f, 2f), ("duel", 5f, 3f), ("feast", 1f, 3f) })
{
    var q = Play(mode, r, min, 7, false, true); int most = r > 1000 ? 512 : 256;   // a giant flattens the whole first city in these two minutes: a thousand houses are opened as rooms, 36 KB each, once
    Check($"{mode} R {r}: a step has room in a frame", q.P99 < 4 && q.Mid < 2, $"middle {q.Mid:0.00} ms, 99 % {q.P99:0.00} ms (asked: 2 and 4)");
    Check($"{mode} R {r}: no step stalls the picture", q.Longest < 12, $"longest {q.Longest:0.0} ms (asked: 12)");
    Check($"{mode} R {r}: hardly any garbage", q.Garbage < most, $"{q.Garbage:0.0} KB per second of play (asked: {most}; what is kept does not count)");
}
Console.WriteLine(bad == 0 ? "PERF PASS" : $"PERF FAIL {bad}"); return bad == 0 ? 0 : 1;

// What the game does while it loads: plays a short match nobody sees and has every method of the rules translated (game/Look/Beforehand.cs, which is not part of the core).
static void Loading()
{
    var q = Stopwatch.StartNew(); const System.Reflection.BindingFlags every = System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic; int n = 0;
    foreach (var t in typeof(World).Assembly.GetTypes()) { if (t.ContainsGenericParameters) continue; foreach (var m in t.GetMethods(every)) One(m); foreach (var c in t.GetConstructors(every)) if (!c.IsStatic) One(c); }
    Rehearsal.Start().Join(); Console.WriteLine($"rehearsed, and {n} methods translated, in {q.ElapsedMilliseconds} ms");
    void One(System.Reflection.MethodBase m) { if (m.IsAbstract || m.ContainsGenericParameters) return; try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); n++; } catch (Exception) { /* it will be translated when it is called */ } }
}

[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]   // or the compiler swaps this very loop in the middle of a match and the 20 ms look like the game's
static Result Play(string mode, float r, float minutes, uint seed, bool breaking, bool print)
{
    var setup = mode switch { "duel" => Setup.Duel(seed), "feast" => Setup.Feast(seed), _ => Setup.Free(seed, 3) }; setup.StartR = r;
    var began = Stopwatch.StartNew(); var w = new World(new MatchSetup { Seed = seed, Hour = 16, StartR = r, Rules = setup }); Populate.Town(w); w.Isles = new Isles(w, setup.Far); w.Match = new Match(w, setup, new Brawl(), w.Town); w.Match.Hero.Frenzy = new Frenzy();
    if (breaking && w.Town is object t && t is IHouses h) w.Systems.Add(new Breaking(w, h)); var pilot = new Pilot(w.Match, 0.6f, seed); double built = began.Elapsed.TotalMilliseconds;
    var parts = new List<Timed>(); for (int i = 0; i < w.Systems.Count; i++) { var q = new Timed(w.Systems[i]); w.Systems[i] = q; parts.Add(q); }
    int steps = (int)(minutes * 3600), n = 0; var ms = new double[steps]; var worst = new List<(double Ms, string What)>(); GC.Collect(); GC.WaitForPendingFinalizers(); long live0 = GC.GetTotalMemory(true), a0 = GC.GetAllocatedBytesForCurrentThread(), pg = 0; double pt = 0; int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2); long inParts = 0; double floor = 0;
    for (; n < steps && w.Match.Ending == Ending.None; n++)
    {
        long b = GC.GetAllocatedBytesForCurrentThread(), s = Stopwatch.GetTimestamp(); var translated = System.Runtime.JitInfo.GetCompilationTime(true); pilot.Step(w); long s1 = Stopwatch.GetTimestamp(); pg += GC.GetAllocatedBytesForCurrentThread() - b; pt += (s1 - s) * 1000.0 / Stopwatch.Frequency; foreach (var q in parts) q.Last = 0;
        w.Step(); double d = ms[n] = (Stopwatch.GetTimestamp() - s) * 1000.0 / Stopwatch.Frequency;
        if (print && d > floor) { double own = d; string top = ""; foreach (var q in parts.OrderByDescending(q => q.Last).Take(2)) top += $" {q.Name} {q.Last:0.00}"; foreach (var q in parts) own -= q.Last; worst.Add((d, $"at {n / 60f:0.0} s, R {w.Match.Hero.R:0.0}:{top}, monsters and pilot {own:0.00}, events {w.Events.Count}, of it .NET translating {(System.Runtime.JitInfo.GetCompilationTime(true) - translated).TotalMilliseconds:0.00}")); if (worst.Count > 5) { worst.Sort((x, y) => y.Ms.CompareTo(x.Ms)); worst.RemoveAt(5); floor = worst[4].Ms; } }
        w.Events.Clear(); w.Match.Notices.Clear();
    }
    long all = GC.GetAllocatedBytesForCurrentThread() - a0; int c0 = GC.CollectionCount(0) - g0, c2 = GC.CollectionCount(2) - g2; long kept = Math.Clamp(GC.GetTotalMemory(true) - live0, 0, all); GC.KeepAlive(w); var o = ms.Take(n).OrderBy(x => x).ToArray(); double sec = n / 60.0; foreach (var q in parts) inParts += q.Bytes;
    var res = new Result(o[n / 2], o[(int)(n * 0.99)], o[^1], (all - kept) / 1024.0 / sec);
    if (!print) return res;
    Console.WriteLine($"\n== {mode} from R {r}, seed {seed}: {sec / 60:0.0} minutes, hero R {w.Match.Hero.R:0.0}, {w.Match.Ending}, {w.Food.Count} things, {w.Monsters.Count} monsters; world made in {built:0} ms");
    Console.WriteLine($"   step ms: middle {res.Mid:0.000}, 95 % {o[(int)(n * 0.95)]:0.000}, 99 % {res.P99:0.000}, longest {res.Longest:0.00}; over 4 ms: {o.Count(x => x > 4)}, over 8 ms: {o.Count(x => x > 8)}; thrown away {res.Garbage:0.0} KB/s, kept {kept / 1048576.0:0.0} MB (rooms of opened houses), collections {c0} (large {c2}), heap {GC.GetTotalMemory(false) / 1048576} MB");
    foreach (var q in parts.OrderByDescending(q => q.Sum)) Console.WriteLine($"   {q.Sum / n:0.0000} ms a step  longest {q.Most,6:0.00}  {q.Bytes / 1024.0 / sec,8:0.0} KB/s  {q.Name}");
    Console.WriteLine($"   {(ms.Take(n).Sum() - parts.Sum(q => q.Sum) - pt) / n:0.0000} ms a step                  {(all - inParts - pg) / 1024.0 / sec,8:0.0} KB/s  the monsters themselves (Monster.Step)\n   {pt / n:0.0000} ms a step                  {pg / 1024.0 / sec,8:0.0} KB/s  the pilot (only in tests)");
    foreach (var (m, what) in worst.OrderByDescending(x => x.Ms)) Console.WriteLine($"   long: {m:0.00} ms {what}"); return res;
}

record struct Result(double Mid, double P99, double Longest, double Garbage);

/// <summary>Stands in for a system in the world's list and measures it.</summary>
sealed class Timed(ISystem of) : ISystem
{
    public readonly string Name = of.GetType().Name; public double Sum, Most, Last; public long Bytes;
    public void Step(World w, float dt) { long b = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp(); of.Step(w, dt); Last = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; Bytes += GC.GetAllocatedBytesForCurrentThread() - b; Sum += Last; if (Last > Most) Most = Last; }
}
