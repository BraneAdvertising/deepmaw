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
