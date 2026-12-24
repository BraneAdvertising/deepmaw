using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Deepmaw;

/// <summary>.NET translates a method when it is first called: the first splash, the first scream, the first blast cost 3 to 6 ms each in the middle of a match. This goes through all of the game's own methods on another thread while the
/// first match loads, without running any. The rules are played instead (core/Sim/Rehearsal.cs), which also covers what depends on the values. Off with --notranslate.</summary>
public static class Beforehand
{
    static Thread running; static int begun; public static int Methods { get; private set; } public static double Seconds { get; private set; }
    public static Thread Start()
    {
        if (Interlocked.Exchange(ref begun, 1) != 0) return running;
        var t = new Thread(All) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "translate" }; running = t; t.Start(); return t;
    }
    /// <summary>An error on a thread of its own would end the program.</summary>
    static void All() { try { Every(); } catch (Exception e) { Godot.GD.PrintErr($"The translation beforehand stopped: {e.Message}"); } }
    static void Every()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); const BindingFlags every = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var a in new[] { typeof(Beforehand).Assembly, typeof(Core.World).Assembly }) foreach (var t in a.GetTypes())
            {
                if (t.ContainsGenericParameters || (t.DeclaringType ?? t).Name.EndsWith("Demo")) continue;
                foreach (var m in t.GetMethods(every)) One(m); foreach (var c in t.GetConstructors(every)) if (!c.IsStatic) One(c);
            }
        Seconds = w.Elapsed.TotalSeconds;
    }
    static void One(MethodBase m) { if (m.IsAbstract || m.ContainsGenericParameters) return; try { RuntimeHelpers.PrepareMethod(m.MethodHandle); Methods++; } catch (Exception) { /* it will be translated when it is called */ } }
}
