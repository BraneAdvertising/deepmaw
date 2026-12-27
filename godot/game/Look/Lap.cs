using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Deepmaw;

/// <summary>A lap timer for the work of one picture: Lap.Start() where it begins, Lap.Mark("reef") after each part. It measures time and garbage of the part since the last mark. Costs one comparison while it is off.</summary>
public static class Lap
{
    public sealed class Part { public double Ms, Worst; public long Bytes; public int N; }
    public static readonly Dictionary<string, Part> Parts = new(); public static bool On; static long t, bytes;
    /// <summary>--handles: in every 20th picture a collection before and after each part counts what it left for the finalizers: names, value wrappers and nodes of the engine that nobody let go of. Times mean nothing then.</summary>
    public static readonly Dictionary<string, long> Waiting = new(); public static bool Handles; public static int Counted; static bool now; static long own;
    static long Dead() { GC.Collect(); long n = GC.GetGCMemoryInfo(GCKind.Any).FinalizationPendingCount; GC.WaitForPendingFinalizers(); return n; }
    /// <summary>--handles=names: which ones, from the engine library's own list of everything that waits to be let go (its class DisposablesTracker, read by reflection).</summary>
    public static readonly Dictionary<string, int> Which = new(); public static bool Who; static HashSet<object> before = new(); static System.Collections.IDictionary[] lists;
    static void Look(string part)
    {
        lists ??= Array.ConvertAll(new[] { "OtherInstances", "GodotObjectInstances", "_otherInstances", "_godotObjectInstances" }, n => typeof(Godot.Node).Assembly.GetType("Godot.DisposablesTracker")?.GetProperty(n, (System.Reflection.BindingFlags)60)?.GetValue(null) as System.Collections.IDictionary ?? typeof(Godot.Node).Assembly.GetType("Godot.DisposablesTracker")?.GetField(n, (System.Reflection.BindingFlags)60)?.GetValue(null) as System.Collections.IDictionary);
        var all = new HashSet<object>(); foreach (var l in lists) if (l != null) foreach (var k in l.Keys)
        {
            all.Add(k); if (part == null || before.Contains(k)) continue; var a = new object[1]; k.GetType().GetMethod("TryGetTarget").Invoke(k, a); string n = part + ": " + (a[0] == null ? "gone" : a[0].GetType().Name + (a[0] is Godot.StringName or Godot.NodePath ? " " + a[0] : "")); Which[n] = Which.GetValueOrDefault(n) + 1;
        }
        before = all;
    }
    /// <summary>What the engine library holds or waits to let go now, by type; it collects, and tells what went and what stayed.</summary>
    public static string Census()
    {
        Look(null); var by = new Dictionary<string, (int All, int Left)>(); var all = before; void Count(bool left) { foreach (var k in all) { var a = new object[1]; k.GetType().GetMethod("TryGetTarget").Invoke(k, a); if (a[0] == null) continue; string n = a[0] is Godot.StringName q ? "\"" + q + "\"" : a[0].GetType().Name; var c = by.GetValueOrDefault(n); by[n] = left ? (c.All, c.Left + 1) : (c.All + 1, c.Left); } }
        Count(false); GC.Collect(); long w = GC.GetGCMemoryInfo(GCKind.Any).FinalizationPendingCount; GC.WaitForPendingFinalizers(); Count(true); var l = new List<string>(by.Keys); l.Sort((x, y) => (by[y].All - by[y].Left).CompareTo(by[x].All - by[x].Left));
        return $"{w} waited; " + string.Join(", ", l.GetRange(0, Math.Min(14, l.Count)).ConvertAll(n => $"{n} {by[n].All - by[n].Left} gone {by[n].Left} left"));
    }
    /// <summary>Once a picture, before its first part.</summary>
    public static void Picture(int i) { now = Handles && i % 20 == 0; if (now) { Counted++; Dead(); own = Dead(); own = Math.Min(own, Dead()); if (Who) Look(null); }   /* the counting itself leaves a few */ }
    public static void Start() { if (!On) return; bytes = GC.GetAllocatedBytesForCurrentThread(); t = Stopwatch.GetTimestamp(); }
    public static void Mark(string name)
    {
        Watch.Step = name; if (!On) return; if (now && Who) Look(name); if (now) Waiting[name] = Waiting.GetValueOrDefault(name) + Math.Max(0, Dead() - own); double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; long b = GC.GetAllocatedBytesForCurrentThread() - bytes; if (!Parts.TryGetValue(name, out var p)) Parts[name] = p = new Part();
        p.Ms += ms; p.Bytes += b; p.N++; if (ms > p.Worst) p.Worst = ms; Start();
    }
    static double from = -1; static long ram, card;
    /// <summary>What loading costs, part by part: time, main memory and memory of the card since the last call, printed as LOAD lines. Only with --load; null begins.</summary>
    public static void Load(string part)
    {
        if (Main.Arg("load") == null) return; double now = Godot.Time.GetTicksUsec() / 1000.0; long r = Environment.WorkingSet, c = OnCard();
        if (part != null) Godot.GD.Print(FormattableString.Invariant($"LOAD {now - from,7:F0} ms  {(r - ram) / 1048576.0,7:F0} MB  card {(c - card) / 1048576.0,6:F0} MB  {part}")); else Godot.GD.Print(FormattableString.Invariant($"LOAD {now,7:F0} ms  {r / 1048576.0,7:F0} MB  card {c / 1048576.0,6:F0} MB  all in all; largest {System.Diagnostics.Process.GetCurrentProcess().PeakWorkingSet64 / 1048576} MB, pictures on the card {Godot.RenderingServer.GetRenderingInfo(Godot.RenderingServer.RenderingInfo.TextureMemUsed) / 1048576:F0}, buffers {Godot.RenderingServer.GetRenderingInfo(Godot.RenderingServer.RenderingInfo.BufferMemUsed) / 1048576:F0}, .NET {GC.GetTotalMemory(false) / 1048576}"));
        from = Godot.Time.GetTicksUsec() / 1000.0; ram = Environment.WorkingSet; card = c;
    }
    static long OnCard() { var d = Godot.RenderingServer.GetRenderingDevice(); if (d == null) return 0; Godot.RenderingServer.ForceSync(); return (long)d.GetMemoryUsage(Godot.RenderingDevice.MemoryType.Total); }
}
