using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Loads monsters' models in the background while the player is in the menus: they are half of what a match waits for. What was fetched stays in memory until Drop, so the match finds it at once.</summary>
public static class Ahead
{
    static readonly Dictionary<string, Resource> have = new(); static readonly HashSet<string> asked = new();
    /// <summary>Never more than two on their way. A load gives parts of its work to the engine's own threads and waits for them; with a load on every one of those threads nobody was left to do it, and the title stood still for good (seen twice in the package of 4dddd942).</summary>
    const int Most = 2; static readonly LinkedList<string> line = new(); static readonly List<string> flying = new();
    static void Next() { while (flying.Count < Most && line.Count > 0) { string f = line.First.Value; line.RemoveFirst(); if (have.ContainsKey(f)) { asked.Remove(f); continue; } if (ResourceLoader.LoadThreadedRequest(f) == Error.Ok) flying.Add(f); else asked.Remove(f); } }
    static IEnumerable<string> Files(Species s, int from = 0) { for (int i = from; i < 4; i++) { string f = KaijuModel.File(s, i); if (ResourceLoader.Exists(f)) yield return f; } }
    /// <param name="from">the smallest form that is needed; 3 = only the full grown one</param>
    public static void Want(Species s, int from = 0) { foreach (var f in Files(s, from)) { if (have.ContainsKey(f) || flying.Contains(f) || broken.Contains(f)) continue; if (!asked.Add(f)) line.Remove(f); line.AddFirst(f); } Next(); }   // what the player has chosen comes before all else
    /// <summary>What every match needs whoever plays: pictures of the town, the sky, the sea and the effects, plants, army, the common fish, the recordings; and .NET's own work (Beforehand, Rehearsal). Begun behind the title.</summary>
    public static void Common()
    {
        if (begun) return; begun = true; SeaTiles.Begin(); SeaSpectrum.Begin(); Rehearsal.Start(); Beforehand.Start(); Sounds.SoundBank.Begin();
        foreach (string d in new[] { "town", "sky", "fx", "sea", "plants", "army" }) foreach (string n in DirAccess.GetFilesAt("res://assets/" + d)) { string f = "res://assets/" + d + "/" + n.Replace(".import", "").Replace(".remap", ""); if (n.EndsWith(".import") && ResourceLoader.Exists(f) && all.Add(f) && asked.Add(f)) line.AddLast(f); }
        foreach (string k in SeaModels.SeaCast.Kinds) { string f = $"res://assets/sea_life/{k}.glb"; if (asked.Add(f)) line.AddLast(f); } Next();
    }
    /// <summary>One file for somebody in the middle of a match (the animals of the sea): true when it is there. All background loading goes through this one line, so that never more than two loads hold threads of the engine.</summary>
    public static bool Fetch(string f, out Resource r) { if (have.TryGetValue(f, out r)) return true; if (broken.Contains(f)) return false; if (!flying.Contains(f) && line.First?.Value != f) { asked.Add(f); line.Remove(f); line.AddFirst(f); } Look(); return have.TryGetValue(f, out r); }
    /// <summary>The same, but waits for it. Nobody else may call LoadThreadedGet: what this line has fetched is gone for him, and he would get nothing.</summary>
    public static Resource Now(string f) { if (have.TryGetValue(f, out var r)) return r; if (flying.Remove(f)) r = ResourceLoader.LoadThreadedGet(f); else { line.Remove(f); r = GD.Load(f); } asked.Remove(f); if (r != null) have[f] = r; else broken.Add(f); return r; }
    static readonly HashSet<string> broken = new();   // could not be read: not asked for again in every picture
    static bool begun; static readonly HashSet<string> all = new();
    /// <summary>Is anything still on its way?</summary>
    public static bool Busy => asked.Count > 0;
    /// <summary>To be called once a picture: takes over what is ready.</summary>
    public static void Look()
    {
        if (flying.Count == 0) { Next(); return; } string done = null; foreach (var f in flying) { var s = Held.LoadStatus(f); if (s == ResourceLoader.ThreadLoadStatus.InProgress) continue; if (s == ResourceLoader.ThreadLoadStatus.Loaded) have[f] = ResourceLoader.LoadThreadedGet(f); else broken.Add(f); done = f; break; } if (done != null) { flying.Remove(done); asked.Remove(done); Next(); }
    }
    /// <summary>A copy of a scene. A file that nobody holds is loaded and kept for a while, because the same one is asked for again at once (its bones, then a body for each monster). Let go of in between, its meshes were loaded again
    /// while the collector already had their C# side: "Handle is not initialized", hundreds of times in one start of a guest (tools/port/hammer_net.sh).</summary>
    public static T Copy<T>(string f) where T : Node
    {
        if (have.TryGetValue(f, out var h) || brief.TryGetValue(f, out h)) return ((PackedScene)h).Instantiate<T>(); var p = GD.Load<PackedScene>(f); brief[f] = p; last = Time.GetTicksMsec(); if (!waits) LetGo(); return p.Instantiate<T>();
    }
    static readonly Dictionary<string, Resource> brief = new(); static ulong last; static bool waits; const ulong Brief = 20000;
    /// <summary>What was kept for a while goes when nothing new was asked for 20 s, on the main thread.</summary>
    static async void LetGo()
    {
        waits = true; try { while (Time.GetTicksMsec() - last < Brief) { if (Engine.GetMainLoop() is not SceneTree t) return; await t.ToSignal(t.CreateTimer(2, true, false, true), SceneTreeTimer.SignalName.Timeout); } } finally { waits = false; }
        foreach (var (f, r) in brief) if (!have.TryGetValue(f, out var h) || !ReferenceEquals(h, r)) r.Dispose(); /* fetched meanwhile as well: the engine gives the same object to both */ brief.Clear();
    }
    public static bool Ready(Species s, int from = 0) { foreach (var f in Files(s, from)) if (!have.ContainsKey(f)) return false; return true; }
    /// <summary>Forgets everybody but these: a big form is over 200 MB on the graphics card.</summary>
    public static void Keep(params Species[] who) { var stay = new HashSet<string>(); foreach (var s in who) foreach (var f in Files(s)) stay.Add(f); foreach (var f in new List<string>(have.Keys)) if (!stay.Contains(f) && f.Contains("/kaiju/") && have.Remove(f, out var r)) { brief.Remove(f, out var b); if (b != null && !ReferenceEquals(b, r)) b.Dispose(); r.Dispose(); }   /* here and now: left to the collector, its thread let go of the model while the next match loaded it again ("Handle is not initialized") */ }
}
