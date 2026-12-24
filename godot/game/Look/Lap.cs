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
