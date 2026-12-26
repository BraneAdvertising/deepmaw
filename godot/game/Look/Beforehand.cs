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
                foreach (var m in t.GetMethods(every)) One(m); foreach (var c in t.GetConstructors(every)) if (!c.IsStatic) One(c); foreach (var q in t.GetFields(every)) Shelf(q.FieldType);
            }
        Seconds = w.Elapsed.TotalSeconds;
    }
    /// <summary>What the lists and tables took of Methods and Seconds.</summary>
    public static int Shelved { get; private set; } public static double ShelfSeconds { get; private set; }
    static readonly System.Collections.Generic.HashSet<Type> shelves = new();
    /// <summary>A list or table of the game's own structs is code of its own, which belongs to no type of the game: List of Roller, Add. The first house that fell paid 2 ms for them.</summary>
    static void Shelf(Type t)
    {
        if (!t.IsGenericType || t.ContainsGenericParameters || t.IsValueType || t.Namespace != "System.Collections.Generic" || !Array.Exists(t.GetGenericArguments(), q => q.IsValueType && !q.IsPrimitive) || !shelves.Add(t)) return; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); int m0 = Methods;
        var of = t.GetGenericArguments(); var with = Array.ConvertAll(of, q => q.TypeHandle); const BindingFlags every = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        void All(Type u) { foreach (var m in u.GetMethods(every)) if (!m.IsAbstract && !m.IsGenericMethodDefinition && m.Name is "Add" or "AddWithResize" or "Grow" or "GetNewCapacity" or "set_Capacity" or "get_Item" or "set_Item" or "get_Count" or "RemoveAt" or "Remove" or "Clear" or "Insert" or "TryInsert" or "TryGetValue" or "FindValue" or "Contains" or "ContainsKey" or "GetBucket" or "Initialize" or "Resize" or "AddIfNotPresent" or "FindItemIndex" or "GetEnumerator" or "MoveNext" or "MoveNextRare" or "get_Current" or "Dispose" or "Enqueue" or "Dequeue" or "TryDequeue" or "Push" or "Pop") try { RuntimeHelpers.PrepareMethod(m.MethodHandle, with); Methods++; } catch (Exception) { /* as below */ } }
        All(t); if (t.GetNestedType("Enumerator", BindingFlags.Public) is { } e && e.GetGenericArguments().Length == of.Length) All(e.MakeGenericType(of)); ShelfSeconds += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalSeconds; Shelved += Methods - m0;
    }
    static void One(MethodBase m) { if (m.IsAbstract || m.ContainsGenericParameters) return; try { RuntimeHelpers.PrepareMethod(m.MethodHandle); Methods++; } catch (Exception) { /* it will be translated when it is called */ } }
}
