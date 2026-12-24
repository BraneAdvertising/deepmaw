using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>The engine writes everything printed, warnings and errors to user://logs/deepmaw.log and keeps the last five. This adds what is needed to read such a file: which build on which machine, and errors that would otherwise end the program silently. Nothing in it names the player.</summary>
public static class Log
{
    static bool begun;
    public static string Build => FileAccess.FileExists("res://build.txt") ? FileAccess.GetFileAsString("res://build.txt").Trim() : "not packed";
    public static IEnumerable<string> Machine()
    {
        yield return $"DEEPMAW {ProjectSettings.GetSetting("application/config/version")} ({Build})"; yield return $"{OS.GetDistributionName()} {OS.GetVersion()}, {OS.GetProcessorName().Trim()}, {OS.GetProcessorCount()} threads, {(long)OS.GetMemoryInfo()["physical"] / 1073741824.0:F0} GB";
        var w = DisplayServer.WindowGetSize(); yield return $"{RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetVideoAdapterApiVersion()}, {string.Join(' ', OS.GetVideoAdapterDriverInfo())}, window {w.X} x {w.Y}, screen {DisplayServer.ScreenGetRefreshRate():F0} Hz";
    }
    [System.Runtime.InteropServices.DllImport("libc")] static extern int malloc_trim(nuint keep);
    /// <summary>Collects everything and gives the memory back to the system: a new match throws away several hundred MB of pictures and meshes on their way to the card, and on Linux the C library kept 500 to 850 MB of that for itself, more with every match. Takes 0.1 to 0.3 s: only behind the loading picture.</summary>
    public static void GiveBack()
    {
        var t = System.Diagnostics.Stopwatch.StartNew(); long a = System.Environment.WorkingSet; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(2, GCCollectionMode.Aggressive, true, true); double ms = t.Elapsed.TotalMilliseconds; if (OperatingSystem.IsLinux()) try { malloc_trim(0); } catch (Exception) { /* another C library: it stays as it is */ }
        GD.Print($"GAVE BACK {(a - System.Environment.WorkingSet) / 1048576} MB in {ms:F0} + {t.Elapsed.TotalMilliseconds - ms:F0} ms");
    }
    static long built = -1; static int lateIn; static readonly RenderingServer.RenderingInfo[] kinds = { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw };
    /// <summary>--late: one line for every picture that had to wait for new drawing programs, in every mode; those of the loading come before "WARM".</summary>
    static readonly System.Reflection.MethodInfo waiting = typeof(GodotObject).Assembly.GetType("Godot.DeepmawGivesBack")?.GetMethod("get_Waiting"); static double told; static int most;
    /// <summary>--waiting: once a minute, how many dead objects wait to be given back to the engine (tools/port/keepalive, second repair; only in a packed game), now and at most.</summary>
    static void Waiting() { if (Main.Arg("waiting") == null) return; int n = (int?)waiting?.Invoke(null, null) ?? -1; most = Math.Max(most, n); double t = Time.GetTicksMsec() / 1000.0; if (t < told) return; told = t + 60; GD.Print($"WAITING {n} now, {most} at most in this minute, {GC.CollectionCount(0)} collections, {Memory()}"); most = 0; }
    public static void Late()
    {
        Waiting();
        if (Main.Arg("late") == null) return; long n = 0; string t = ""; foreach (var k in kinds) { long v = (long)RenderingServer.GetRenderingInfo(k); n += v; t += $" {k.ToString().Replace("PipelineCompilations", "")} {v}"; } if (built >= 0 && n > built) GD.Print($"LATE picture {Engine.GetProcessFrames()}: {n - built} programs, the {++lateIn}. time; all now:{t}"); built = n;
    }
    /// <summary>What the game holds, in MB: the engine's own, our rules and views (C#), what lies on the card (pictures, buffers), and the whole program as the system sees it.</summary>
    public static string Memory() => $"memory MB: engine {OS.GetStaticMemoryUsage() / 1048576}, C# {GC.GetTotalMemory(false) / 1048576}, card {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} (pictures {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed) / 1048576}, buffers {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed) / 1048576}), whole program {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576}, programs built {Look.Compiled()}";
    public static void Begin()
    {
        if (begun) return; begun = true; foreach (var s in Machine()) GD.Print(s);
        /* --hammer: the garbage collector runs without a pause, so that whatever is freed too early shows at once (tools/port/hammer.sh) */
        if (Main.Arg("hammer") != null) new System.Threading.Thread(() => { while (true) { GC.Collect(); GC.WaitForPendingFinalizers(); System.Threading.Thread.Sleep(1); } }) { IsBackground = true, Name = "hammer" }.Start();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => GD.PrintErr("END " + e.ExceptionObject); System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) => { GD.PrintErr("TASK " + e.Exception); e.SetObserved(); };
    }
}
