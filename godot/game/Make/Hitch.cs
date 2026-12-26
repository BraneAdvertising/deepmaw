using System.Diagnostics;
using Godot;

namespace Deepmaw;

/// <summary>What the picture had to wait for because of things somebody made: milliseconds of the main thread, added up picture by picture. With --say the run prints them at its end (HITCH). Costs two readings of a clock when nothing is made.</summary>
public static class Hitch
{
    static ulong picture; static double now; public static double Worst { get; private set; } public static double Sum { get; private set; } public static int Pictures, Over; static string worst = "", last = ""; /// <summary>From the letter to the first and to the finished picture of it, milliseconds: the longest and the sum.</summary>
    public static double First, Full, FirstSum, FullSum; public static int Firsts, Fulls, Stopped;
    public ref struct Clock(string what) { readonly long from = Stopwatch.GetTimestamp(); readonly string what = what; public readonly void Dispose() => Add(Stopwatch.GetElapsedTime(from).TotalMilliseconds, what); }
    public static Clock Of(string what) => new(what);
    static void Add(double ms, string what)
    {
        ulong p = Engine.GetProcessFrames(); if (p != picture) { picture = p; now = 0; last = ""; Pictures++; } double was = now; now += ms; last += $" {what} {ms:F1}"; Sum += ms; if (ms > 3 && Main.Arg("say") != null) GD.Print(System.FormattableString.Invariant($"HITCHES {what} {ms:F1} ms")); if (was <= 8 && now > 8) Over++; if (now > Worst) { Worst = now; worst = last; }
    }
    public static void Seen(long asked, bool full) { double ms = Stopwatch.GetElapsedTime(asked).TotalMilliseconds; if (full) { Fulls++; FullSum += ms; Full = System.Math.Max(Full, ms); } else { Firsts++; FirstSum += ms; First = System.Math.Max(First, ms); } }
    public static string Told() => System.FormattableString.Invariant($"HITCH worst picture {Worst:F1} ms ({worst.Trim()}), {Over} of {Pictures} pictures with work over 8 ms, {Sum / System.Math.Max(1, Pictures):F1} ms on average; first look {FirstSum / System.Math.Max(1, Firsts):F0} ms, at most {First:F0} ({Firsts}); finished {FullSum / System.Math.Max(1, Fulls):F0} ms, at most {Full:F0} ({Fulls}); {Stopped} jobs stopped");
}
