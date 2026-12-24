using System;
using System.Collections.Generic;
using System.Diagnostics;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Hours of play by the test player, one line of numbers for every minute: does memory grow, do pictures get slower? tools/port/soak.sh runs it in the packed game: --fixed-fps 60 lets the engine's own loop run as fast as it can.
/// Free Play from 1.1 radii until it ends or 12 minutes are over, then the next, each beginning in a later stage; after the last from the beginning. --soak=60 (minutes of play) --sizes=1.1,20,120 --each=720 (seconds a match) --slow=40 (ms, a picture that gets a line of its own) --census=40: at that second of each match, which engine objects wait to be let go --again: every round over the sizes plays the same matches again, and after each match, with everything collected, a SOAK level line says what is still held</summary>
public partial class Soak : Node
{
    Main main; double left, age, minute; int match, pictures, eights; long last; int gc; readonly float slow = Main.ArgF("slow", 40); readonly List<float> ms = new(4000); float[] sizes; float reached; (float Ms, string At) worst; int g0, g2; long shown;
    public override void _Ready()
    {
        ProcessPriority = -100; left = 60 * Main.ArgF("soak", 60); sizes = Array.ConvertAll((Main.Arg("sizes") ?? "1.1,12,60,250,900,2500").Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)); Next();
        GD.Print("SOAK min | match from R | R, stage | picture ms: middle, 99 %, longest (when) | over 8 ms | whole program MB, .NET MB, engine MB (0 in the packed game) | nodes, orphans, objects, resources | collections small/large");
    }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Heap { public nuint Arena, Ordblks, Smblks, Hblks, Hblkhd, Usmblks, Fsmblks, Used, Free, Keep; }
    [System.Runtime.InteropServices.DllImport("libc")] static extern Heap mallinfo2();
    double longest; long waited; int seen = -1;
    /// <summary>What stays when a match is over and everything is collected; mallinfo2 is the C library's own account (Linux): what the engine really holds, and what was given back to the library but not to the system.</summary>
    void Level()
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); double M(Performance.Monitor m) => Performance.GetMonitor(m); var i = GC.GetGCMemoryInfo(GCKind.Any); string c = "-"; if (OperatingSystem.IsLinux()) try { var h = mallinfo2(); c = FormattableString.Invariant($"{(h.Used + h.Hblkhd) / 1048576.0:F1} in use, {h.Free / 1048576.0:F1} free"); } catch (Exception) { }
        GD.Print(FormattableString.Invariant($"SOAK level round {(match - 1) / sizes.Length + 1} from {sizes[(match - 1) % sizes.Length]} | whole {System.Environment.WorkingSet / 1048576} MB | .NET {i.HeapSizeBytes / 1048576.0:F1} held, {i.TotalCommittedBytes / 1048576.0:F0} taken | C library {c} | card {M(Performance.Monitor.RenderVideoMemUsed) / 1048576:F1} | nodes {M(Performance.Monitor.ObjectNodeCount):F0}, orphans {M(Performance.Monitor.ObjectOrphanNodeCount):F0}, objects {M(Performance.Monitor.ObjectCount):F0}, resources {M(Performance.Monitor.ObjectResourceCount):F0} | collections: longest {longest:F0} ms, most finalizers waiting {waited}")); longest = 0; waited = 0;
    }
    void Next()
    {
        bool same = Main.Arg("again") != null; if (main != null && same) Level(); int turn = same ? match % sizes.Length : match;
        if (main != null) { RemoveChild(main); main.QueueFree(); main = null; } var r = Core.Modes.Setup.Free((uint)(100 + turn), 3); r.StartR = sizes[match % sizes.Length]; match++; age = 0; last = 0; AddChild(main = new Main { Name = "Main", Setup = new MatchSetup { Seed = (uint)(101 + turn), Hour = 6 + (turn + 1) * 5 % 18, StartR = r.StartR, Rules = r } });
    }
    public override void _Process(double dt)
    {
        long now = Stopwatch.GetTimestamp(); if (main.Loading) { last = 0; return; } float q = last == 0 ? 0 : (float)Stopwatch.GetElapsedTime(last, now).TotalMilliseconds; last = now;
        if (q > 0) { ms.Add(q); { int k = GC.CollectionCount(0); if (k != seen) { seen = k; var i = GC.GetGCMemoryInfo(GCKind.Any); longest = Math.Max(longest, i.PauseDurations[0].TotalMilliseconds); waited = Math.Max(waited, i.FinalizationPendingCount); } } if (q > 8) eights++; int gn = GC.CollectionCount(0); if (q > worst.Ms) worst = (q, $"{age:F0} s{(gn != gc ? ", collection" : "")}"); if (q > slow) GD.Print(FormattableString.Invariant($"SOAK slow: {q:F0} ms at {age:F1} s, collections {gn - gc}, programs {Look.Compiled()}, {Tell()}")); gc = gn; } reached = MathF.Max(reached, main.Player.R); age += dt; left -= dt; minute += dt;
        if (Main.ArgF("census", -1) is > 0 and var at && age - dt < at && age >= at) { GD.Print($"SOAK census at {age:F0} s: {Lap.Census()}"); last = 0; }
        if (minute >= 60) { minute = 0; Line(); last = 0; }
        if (left <= 0) { GD.Print($"SOAK done, {match} matches, largest R {reached:F0}"); SetProcess(false); GetTree().Quit(); return; }
        if (main.World.Match.Ending != Core.Modes.Ending.None || age > Main.ArgF("each", 720)) { GD.Print($"SOAK match {match} ends after {age:F0} s: {main.World.Match.Ending}, R {main.Player.R:F1}"); Next(); }
    }
    static string Tell() { var i = GC.GetGCMemoryInfo(GCKind.Any); return FormattableString.Invariant($"generation {i.Generation}, pause {i.PauseDurations[0].TotalMilliseconds:F0}, kept {i.PromotedBytes / 1048576} MB, finalizers waiting {i.FinalizationPendingCount}, pinned {i.PinnedObjectsCount}, heap {i.HeapSizeBytes / 1048576} MB"); }
    void Line()
    {
        ms.Sort(); int n = ms.Count; if (n == 0) return; double M(Performance.Monitor m) => Performance.GetMonitor(m); int a = GC.CollectionCount(0), c = GC.CollectionCount(2); var s = Ladder.Stages[Ladder.StageOf(main.Player.R)];
        GD.Print(FormattableString.Invariant($"SOAK {++shown,3} | {match} from {sizes[(match - 1) % sizes.Length]} | {main.Player.R:F1}, {s.Name} | {ms[n / 2]:F2}, {ms[n * 99 / 100]:F2}, {worst.Ms:F1} ({worst.At}) | {eights} of {n} | {System.Environment.WorkingSet / 1048576}, {GC.GetTotalMemory(false) / 1048576}, {OS.GetStaticMemoryUsage() / 1048576} | {M(Performance.Monitor.ObjectNodeCount):F0}, {M(Performance.Monitor.ObjectOrphanNodeCount):F0}, {M(Performance.Monitor.ObjectCount):F0}, {M(Performance.Monitor.ObjectResourceCount):F0} | {a - g0}/{c - g2}"));
        g0 = a; g2 = c; ms.Clear(); eights = 0; worst = default;
    }
}
