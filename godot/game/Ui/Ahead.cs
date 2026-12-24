using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Loads monsters' models in the background while the player is in the menus: they are half of what a match waits for. What was fetched stays in memory until Drop, so the match finds it at once.</summary>
public static class Ahead
{
    static readonly Dictionary<string, Resource> have = new(); static readonly HashSet<string> asked = new();
    static IEnumerable<string> Files(Species s, int from = 0) { for (int i = from; i < 4; i++) { string f = $"res://assets/kaiju/{s.ToString().ToLowerInvariant()}_f{i}.glb"; if (ResourceLoader.Exists(f)) yield return f; } }
    /// <param name="from">the smallest form that is needed; 3 = only the full grown one</param>
    public static void Want(Species s, int from = 0) { foreach (var f in Files(s, from)) if (!have.ContainsKey(f) && asked.Add(f)) ResourceLoader.LoadThreadedRequest(f); }
    /// <summary>To be called once a picture: takes over what is ready.</summary>
    public static void Look()
    {
        if (asked.Count == 0) return; string done = null; foreach (var f in asked) { var s = ResourceLoader.LoadThreadedGetStatus(f); if (s == ResourceLoader.ThreadLoadStatus.Loaded) { have[f] = ResourceLoader.LoadThreadedGet(f); done = f; break; } if (s != ResourceLoader.ThreadLoadStatus.InProgress) { done = f; break; } } if (done != null) asked.Remove(done);
    }
    public static bool Ready(Species s, int from = 0) { foreach (var f in Files(s, from)) if (!have.ContainsKey(f)) return false; return true; }
    /// <summary>Forgets everybody but these: a big form is over 200 MB on the graphics card.</summary>
    public static void Keep(params Species[] who) { var stay = new HashSet<string>(); foreach (var s in who) foreach (var f in Files(s)) stay.Add(f); foreach (var f in new List<string>(have.Keys)) if (!stay.Contains(f)) have.Remove(f); }
}
