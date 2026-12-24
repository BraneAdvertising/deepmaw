using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>--race (with --hammer): the main thread loads the same small files over and over and drops them, while the collector runs all the time on its own thread and lets go of them: only when C# holds the last reference do the two meet. Without the second repair of tools/port/keepalive the
/// engine's handles break. For tools/port/race.sh.</summary>
public static class Race
{
    static readonly List<string> files = new(); static long asked; static int pictures;
    public static void Step()
    {
        if (Main.Arg("race") == null) return; if (files.Count == 0) foreach (string f in ResourceLoader.ListDirectory("res://shaders/plain")) files.Add("res://shaders/plain/" + f);
        for (int k = 0; k < 40; k++) foreach (string f in files) { var m = GD.Load<Material>(f); asked++; if (k % 3 == 0) _ = m.NextPass; if (k % 5 == 0) { var c = new Godot.Collections.Array { m }; _ = c.Count; } }
        if (++pictures % 100 == 0) GD.Print($"RACE {pictures} pictures, {asked} loaded");
    }
}
