// What a whole match costs the processor with everything running (rules, monsters, crowd, views): the test player plays it, picture by picture, 1/60 s each.   bash tools/port/match.sh
//   --mode=free|duel|four|feast  --r=8  --seed=7  --play=120 (seconds of the match)
// Time and garbage of every part (Lap), the share of pictures over 4 and 8 ms, and what the longest pictures did. Without a window the engine's own work for the card is NOT in it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

public partial class MatchDemo : Node3D
{
    /* a duel with two more rivals: four in one fight from the first second */
    static Core.Modes.Setup Four(uint seed) { var s = Core.Modes.Setup.Duel(seed); foreach (var k in new[] { Species.Ferrox, Species.Skritch }) s.Rivals.Add(new Core.Modes.RivalSetup { Species = k, Level = Core.Modes.Level.Normal, Powers = 1 }); return s; }
    Main main; bool done; Action begin;   /* --ahead: as after some time in the menus (Ui/Ahead.cs) */
    public override void _Ready()
    {
        uint seed = (uint)Main.ArgF("seed", 7); if (Main.Arg("mode") == "maker") { var q = Core.Modes.Setup.Making(seed, (int)Main.ArgF("monsters", 1)); q.StartR = Main.ArgF("r", q.StartR); q.Length = 1e6f; AddChild(foot = new SurvivalGame { Setup = new MatchSetup { Seed = seed, StartR = q.StartR, Rules = q, Hour = 17.5f } }); return; }
        var rules = Main.Arg("mode", "free") switch { "duel" => Core.Modes.Setup.Duel(seed), "feast" => Core.Modes.Setup.Feast(seed), "four" => Four(seed), _ => Core.Modes.Setup.Free(seed, 3) }; rules.StartR = Main.ArgF("r", 0.4f);
        if (Main.Arg("ahead") != null) { Ui.Ahead.Common(); foreach (var s in System.Enum.GetValues<Species>()) Ui.Ahead.Want(s); }
        begin = () => AddChild(main = new Main { Name = "Main", Setup = new MatchSetup { Seed = seed, Hour = 16, StartR = rules.StartR, Rules = rules } });
    }
    public override void _Process(double delta)
    {
        if (foot != null) { if (done || foot.Loading || foot.World.Time < 0.05f || Rehearsal.Start().IsAlive || Beforehand.Start().IsAlive) return; done = true; /* as after the title */ foot.SetProcess(false); try { Make(); } catch (Exception e) { GD.Print("FAIL " + e); } QuitGuard.Now(GetTree()); return; }
        if (main == null) { Ui.Ahead.Look(); if (Ui.Ahead.Busy || Main.Arg("ahead") != null && (Rehearsal.Start().IsAlive || Beforehand.Start().IsAlive)) return; GD.Print($"BEGIN {Godot.Time.GetTicksMsec()} ms after the start"); begin(); return; }
        if (done || main.World.Time < 0.05f) return; done = true; main.SetProcess(false); try { Play(); } catch (Exception e) { GD.Print("FAIL " + e); } QuitGuard.Now(GetTree());
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]   // or the compiler swaps this loop in the middle of the match, 20 ms that look like the game's
    void Play()
    {
        const float dt = 1 / 60f; int n = (int)(60 * Main.ArgF("play", 120)), i = 0; var ms = new double[n]; var before = new Dictionary<string, double>(); var worst = new List<(double Ms, string What)>(); double floor = 0; long bytes = 0; var pauses = new List<string>(); var w = main.World; float r0 = main.Player.R;
        /* the rules system by system: a long picture then names the one that took it */ var timed = new List<Timed>(); for (int k = 0; k < w.Systems.Count; k++) { var z = new Timed(w.Systems[k]); w.Systems[k] = z; timed.Add(z); }
        Lap.On = true; Lap.Handles = Main.Arg("handles") != null; Lap.Who = Main.Arg("handles") == "names"; Lap.Parts.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        for (; i < n && w.Match.Ending == Core.Modes.Ending.None; i++)
        {
            Lap.Picture(i); foreach (var (k, p) in Lap.Parts) before[k] = p.Ms; int c = GC.CollectionCount(0), c2 = GC.CollectionCount(2);
            long b = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp(); foreach (var z in timed) z.Ms = 0; if (Main.Arg("spin") != null) { main.Eye.Yaw += 0.03f; main.Eye.Pitch = 0.35f + 0.3f * MathF.Sin(i * 0.011f); } main._Process(dt); Breath.Step(); double q = ms[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds; bytes += GC.GetAllocatedBytesForCurrentThread() - b;
            if (GC.CollectionCount(0) > c) { var g = GC.GetGCMemoryInfo(GCKind.Any); pauses.Add(FormattableString.Invariant($"{w.Time:F0} s gen {g.Generation} {g.PauseDurations[0].TotalMilliseconds:F1} ms, kept {g.PromotedBytes / 1024} KB, finalizers {g.FinalizationPendingCount}, pinned {g.PinnedObjectsCount}")); }
            if (q <= floor) continue;
            string top = string.Join(", ", Lap.Parts.Select(p => (p.Key, d: p.Value.Ms - before.GetValueOrDefault(p.Key))).OrderByDescending(x => x.d).Take(3).Select(x => FormattableString.Invariant($"{x.Key} {x.d:F2}")));
            var most = timed.OrderByDescending(z => z.Ms).First(); top += FormattableString.Invariant($" (of the rules {most.S.GetType().Name} {most.Ms:F2}, all systems {timed.Sum(z => z.Ms):F2})");
            worst.Add((q, FormattableString.Invariant($"at {w.Time:F1} s, R {main.Player.R:F1}: {top}{(GC.CollectionCount(2) > c2 ? ", LARGE COLLECTION" : GC.CollectionCount(0) > c ? ", collection" : "")}"))); if (worst.Count > 12) { worst.Sort((x, y) => y.Ms.CompareTo(x.Ms)); worst.RemoveAt(12); floor = worst[11].Ms; }
        }
        if (Herd.Check) GD.Print($"MATCH left out {Herd.Left}, of these would have been drawn or thrown a shadow {Herd.Lost}; boats {BoatsView.Left}, {BoatsView.Lost}"); Lap.On = false; foreach (var (k, v) in Lap.Waiting.OrderByDescending(q => q.Value)) if (v > 0) GD.Print(FormattableString.Invariant($"MATCH handles {60.0 * v / Lap.Counted,7:F0} a second  {k}")); foreach (var (k, v) in Lap.Which.OrderByDescending(q => q.Value).Take(40)) GD.Print(FormattableString.Invariant($"MATCH which {(double)v / Lap.Counted,7:F2} a picture  {k}")); var o = ms.Take(i).OrderBy(x => x).ToArray(); double sec = i / 60.0;
        GD.Print(FormattableString.Invariant($"MATCH {Main.Arg("mode", "free")} R {r0:F1} to {main.Player.R:F1}, {sec:F0} s, {w.Match.Ending}: a picture middle {o[i / 2]:F2} ms, 99 % {o[i * 99 / 100]:F2}, longest {o[^1]:F1}; over 4 ms {o.Count(x => x > 4)}, over 8 ms {o.Count(x => x > 8)} of {i}; garbage {bytes / 1024.0 / sec:F0} KB/s, collections {GC.CollectionCount(0) - g0} / {GC.CollectionCount(1) - g1} / {GC.CollectionCount(2) - g2}"));
        foreach (var (k, p) in Lap.Parts.OrderByDescending(x => x.Value.Ms)) GD.Print(FormattableString.Invariant($"  {p.Ms / i,7:F3} ms  longest {p.Worst,6:F2}  {p.Bytes / 1024.0 / sec,8:F1} KB/s  {k}"));
        foreach (var t in pauses.Take(40)) GD.Print("  collection at " + t);
        foreach (var (q, what) in worst.OrderByDescending(x => x.Ms)) GD.Print(FormattableString.Invariant($"  long {q:F2} ms {what}"));
    }
    /* --mode=maker --things=40: the street with that many made things standing, falling, walking and burning round the person, made anew as they go; how long a picture takes by the number of them */
    SurvivalGame foot; static readonly string[] words = { "anvil", "dog", "piano", "tree", "camp fire", "horse", "ladder with wings", "car", "cow", "wall", "lion", "table", "dragon that breathes fire", "chair", "lamp", "bear", "crate", "ball", "statue", "barrel" };
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    void Make()
    {
        const float dt = 1 / 60f; int n = (int)(60 * Main.ArgF("play", 60)), most = (int)Main.ArgF("things", 40), next = 0, refused = 0; var g = foot.Maker; var ms = new double[n]; var made = new double[n]; var worst = new List<(double, string)>(); var before = new Dictionary<string, double>(); long bytes = 0, sum = 0; Lap.On = true; Lap.Parts.Clear(); GC.Collect(); int c0 = GC.CollectionCount(0), c2 = GC.CollectionCount(2);
        for (int i = 0; i < n; i++)
        {
            var p = g.Game.Person; p.Safe = 9; g.Charge = Core.Modes.Maker.Full; string word = ""; long t = Stopwatch.GetTimestamp(); if (i % 12 == 0 && g.All.Count < most) { float a = next * 2.4f, far = 6 + next * 7 % 17; word = words[next++ % words.Length]; if (g.Make(p, word, p.X + MathF.Sin(a) * far, p.Y + 0.2f, p.Z + MathF.Cos(a) * far, a, out _) != Core.Modes.Refused.None) refused++; } made[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            foreach (var (k, q) in Lap.Parts) before[k] = q.Ms; Lap.Picture(i); int c = GC.CollectionCount(0); long b = GC.GetAllocatedBytesForCurrentThread(); Lap.Start(); t = Stopwatch.GetTimestamp(); foot._Process(dt); Breath.Step(); ms[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds; bytes += GC.GetAllocatedBytesForCurrentThread() - b; sum += g.All.Count; worst.Add((ms[i], FormattableString.Invariant($"at {i / 60f:F1} s, {g.All.Count} things {word}: {(ms[i] < 5 ? "" : string.Join(", ", Lap.Parts.Select(x => (x.Key, d: x.Value.Ms - before.GetValueOrDefault(x.Key))).OrderByDescending(x => x.d).Take(3).Select(x => FormattableString.Invariant($"{x.Key} {x.d:F1}"))))}{(GC.CollectionCount(0) > c ? ", collection" : "")}")));
        }
        Lap.On = false; var o = ms.OrderBy(x => x).ToArray(); double sec = n / 60.0; GD.Print(FormattableString.Invariant($"MATCH maker R {g.Game.Hunters[0].M.R:F1} to {g.Game.Hunters[0].M.R:F1}, {sec:F0} s, None: {(double)sum / n:F0} things on the average, {refused} refused; a picture middle {o[n / 2]:F2} ms, 99 % {o[n * 99 / 100]:F2}, longest {o[^1]:F1}; over 4 ms {o.Count(x => x > 4)}, over 8 ms {o.Count(x => x > 8)} of {n}; garbage {bytes / 1024.0 / sec:F0} KB/s, collections {GC.CollectionCount(0) - c0} / 0 / {GC.CollectionCount(2) - c2}; making one: longest {made.Max():F1} ms"));
        foreach (var (k, q) in Lap.Parts.OrderByDescending(x => x.Value.Ms)) GD.Print(FormattableString.Invariant($"  {q.Ms / n,7:F3} ms  longest {q.Worst,6:F2}  {q.Bytes / 1024.0 / sec,8:F1} KB/s  {k}")); foreach (var (q, what) in worst.OrderByDescending(x => x.Item1).Take(12)) GD.Print(FormattableString.Invariant($"  long {q:F2} ms {what}"));
    }
    sealed class Timed : ISystem { public readonly ISystem S; public double Ms; public Timed(ISystem s) { S = s; } public void Step(World w, float dt) { long a = Stopwatch.GetTimestamp(); S.Step(w, dt); Ms += Stopwatch.GetElapsedTime(a).TotalMilliseconds; } }
}
