using System;
using System.Diagnostics;
using System.Threading;
using Godot;

namespace Deepmaw;

/// <summary>
/// Notices from beside the picture that the picture stands still, and writes down what the game was at: user://logs/freeze.txt (on Windows %APPDATA%\DEEPMAW-game\logs). A frozen game cannot tell anybody what froze it;
/// the owner's report of version 12 ("typing 'fire engine with rockets' completely froze up my game") could not be repeated on the test machine for want of this. One small string a part of a picture, one look a second.
/// </summary>
public partial class Watch : Node
{
    /// <summary>What the main thread does now; what was typed and made last; where the game is.</summary>
    public static volatile string Step = "", Typed = "", Where = "";
    const double Still = 5; static long beat = Stopwatch.GetTimestamp(); static volatile bool over; static string path; static int frames;
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = -1000; if (path != null) return; path = ProjectSettings.GlobalizePath("user://logs/freeze.txt"); new Thread(Look) { IsBackground = true, Name = "watch", Priority = ThreadPriority.AboveNormal }.Start();
    }
    public override void _Process(double delta) { Volatile.Write(ref beat, Stopwatch.GetTimestamp()); frames++; Step = "engine"; Slow(); }
    static long last, from; static int count, lines, gen2; static double most;
    /// <summary>Every five seconds one look at how long the pictures took: a line in the log when it was too long to play. Version 13 wrote only standstills of five seconds down, and the owner's log of a game that "lagged out" said nothing.</summary>
    static void Slow()
    {
        long now = Stopwatch.GetTimestamp(); if (last == 0 || EmptyGuard.Loading) { last = from = now; count = 0; most = 0; gen2 = GC.CollectionCount(2); return; }
        most = Math.Max(most, Stopwatch.GetElapsedTime(last, now).TotalMilliseconds); last = now; count++; double all = Stopwatch.GetElapsedTime(from, now).TotalMilliseconds; if (all < 5000) return;
        if ((all / count > 50 || most > 400) && lines++ < 200) { ulong I(RenderingServer.RenderingInfo i) => RenderingServer.GetRenderingInfo(i); GD.Print(FormattableString.Invariant($"SLOW {DateTime.Now:HH:mm:ss} pictures took {all / count:F0} ms, the longest {most:F0}; {(Where == "" ? "" : "in: " + Where + "; ")}typed last: '{Typed}'; engine {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:F0} ms, steps {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000:F0} ms, calls {I(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, triangles {I(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, card {I(RenderingServer.RenderingInfo.VideoMemUsed) >> 20} MB, depot {Depot.Used * 16 >> 10} KB of {Depot.Room * 16 >> 10}, C# {GC.GetTotalMemory(false) >> 20} MB, collections {GC.CollectionCount(2) - gen2}, work waiting {ThreadPool.PendingWorkItemCount}")); }
        from = now; count = 0; most = 0; gen2 = GC.CollectionCount(2);
    }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest || what == NotificationPredelete) over = true; }
    static void Look()
    {
        bool told = false; long since = 0; var me = Process.GetCurrentProcess(); TimeSpan cpu = default; while (!over)
        {
            Thread.Sleep(1000); double away = Stopwatch.GetElapsedTime(Volatile.Read(ref beat)).TotalSeconds; if (!told && away < Still) { me.Refresh(); cpu = me.TotalProcessorTime; since = Stopwatch.GetTimestamp(); continue; }
            try
            {
                if (!told) { told = true; me.Refresh(); double busy = (me.TotalProcessorTime - cpu).TotalSeconds / Math.Max(0.5, Stopwatch.GetElapsedTime(since).TotalSeconds); /* near 0: everything waits for something; 1 and more: something runs without end */
                    Write(FormattableString.Invariant($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  the picture stands still for {away:F0} s after {frames} pictures\n  at: {Step}\n  in: {Where}\n  typed last: {Typed}\n  processors busy: {busy:F1} of {System.Environment.ProcessorCount}, memory {me.WorkingSet64 >> 20} MB, of it C# {GC.GetTotalMemory(false) >> 20} MB, work waiting beside the picture {ThreadPool.PendingWorkItemCount} on {ThreadPool.ThreadCount} threads, collections {GC.CollectionCount(2)}\n")); }
                else if (away < 1.5) { told = false; Write(FormattableString.Invariant($"  it went on at {DateTime.Now:HH:mm:ss}\n")); }
            }
            catch (Exception) { /* a full disk is no reason to end the game */ }
        }
    }
    static void Write(string s) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); if (System.IO.File.Exists(path) && new System.IO.FileInfo(path).Length > 200_000) System.IO.File.Delete(path); System.IO.File.AppendAllText(path, s); }
}
