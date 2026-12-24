using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Deepmaw;

/// <summary>A lap timer for the work of one picture: Lap.Start() where it begins, Lap.Mark("reef") after each part. It measures time and garbage of the part since the last mark. Costs one comparison while it is off.</summary>
public static class Lap
{
    public sealed class Part { public double Ms, Worst; public long Bytes; public int N; }
    public static readonly Dictionary<string, Part> Parts = new(); public static bool On; static long t, bytes;
    public static void Start() { if (!On) return; bytes = GC.GetAllocatedBytesForCurrentThread(); t = Stopwatch.GetTimestamp(); }
    public static void Mark(string name)
    {
        if (!On) return; double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; long b = GC.GetAllocatedBytesForCurrentThread() - bytes; if (!Parts.TryGetValue(name, out var p)) Parts[name] = p = new Part();
        p.Ms += ms; p.Bytes += b; p.N++; if (ms > p.Worst) p.Worst = ms; Start();
    }
}
