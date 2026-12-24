using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw;

/// <summary>Every wait of the loading has an end: what is not there by then is left out or comes later, the log says what it was, and the match begins. A busy PC gives threads of low priority no time at all, and nobody may sit before a page that stays.</summary>
public static class Patience
{
    /// <summary>One look a picture until done says yes, at most so many seconds. False: it gave up.</summary>
    public static async Task<bool> Until(Node n, Func<bool> done, double most, string what)
    {
        var t = Stopwatch.StartNew(); while (!done()) { if (t.Elapsed.TotalSeconds > most) { GD.Print($"GAVE UP waiting for {what} after {t.Elapsed.TotalSeconds:F0} s; the game goes on without it"); return false; } await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); }
        if (t.Elapsed.TotalSeconds > 5) GD.Print($"WAITED {t.Elapsed.TotalSeconds:F0} s for {what}"); return true;
    }
}
