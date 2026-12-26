using System; using System.Collections.Generic; using Body = Making.Body; using System.IO; using System.Linq; using Making; using Nature = Making.Nature;

/// <summary>What the words make of a list of requests (one a line, a tab before what is expected): things, places, errands, notes.</summary>
static class Sixty
{
    public static void List(string file)
    {
        Words.Fill(); foreach (string l in File.ReadLines(file)) { string q = l.Split('\t')[0]; if (q.Length == 0) continue; var p = Party.Of(q, 7); Console.WriteLine($"# {q}\n    {string.Join(" + ", p.Members.GroupBy(m => m.Said).Select(g => $"{g.Count()}x {g.Key.Recipe} [{g.First().Thing.Size.X:F1} {g.First().Thing.Size.Y:F1} {g.First().Thing.Size.Z:F1} m, {g.First().Thing.Weight:F0} kg, {Nature.Of(g.First().Thing).Manner} {Nature.Of(g.First().Thing).Can}{(g.Key.Wish.Mood is { } o ? " " + o : "")}]"))}{(p.Errands.Count > 0 ? "\n    " + string.Join("; ", p.Errands.Where(e => e.Who == 0 || p.Members[e.Who].Said != p.Members[e.Who - 1].Said).Select(e => $"{p.Members[e.Who].Said.Recipe} {e.Deed.Verb} {e.Deed.About} {e.Deed.Object} {(e.Whom >= 0 ? "-> " + p.Members[e.Whom].Said.Recipe : "")} {e.Deed.When} {(e.Brings != null ? "brings " + e.Brings.Recipe : "")}")) : "")}{(p.Note?.Length > 0 ? "\n    NOTE " + p.Note : "")}"); }
    }
}
/// <summary>What comes of a request in twenty seconds of play, told in facts for somebody who marks it without knowing the game: what stood there, how large, where it went, what it did to whom.</summary>
static class Tale
{
    public static void Run(string file)
    {
        Words.Fill(); foreach (string l in File.ReadLines(file)) { string q = l.Split('\t')[0]; if (q.Length > 0) Console.WriteLine($"# {q}\n{Of(q)}"); }
    }
    static string Of(string q)
    {
        var s = Deepmaw.Core.Modes.Setup.Making(5); var w = new Deepmaw.Core.World(new Deepmaw.Core.MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Deepmaw.Core.Populate.Town(w); var g = new Deepmaw.Core.Modes.Maker(w, s); g.Game.Settle(w.Town, 5); g.Game.Elapsed = 30; var p = g.Game.Person; p.Z -= 4.5f; var m = g.Moods[0].Hunter.M;
        void Hold() { p.Safe = 9; p.MoveX = p.MoveZ = 0; } m.X = m.PrevX = p.X + 22; m.Z = m.PrevZ = p.Z; m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); m.Yaw = m.PrevYaw = -MathF.PI / 2; Hold(); var r = g.Make(p, q, p.X + 6, p.Y, p.Z, MathF.PI / 2, out _); string note = g.Understood?.Note ?? ""; if (r != Deepmaw.Core.Modes.Refused.None) return $"    NOTHING APPEARS ({r}). {note}\n";
        var seen = new System.Collections.Generic.List<Seen>(); var outs = new System.Collections.Generic.Dictionary<string, int>(); float closest = 99; for (int t = 0; t < 60 * 20; t++)
        {
            foreach (var o in g.All) if (!o.Body.Piece && !seen.Exists(k => k.M == o)) seen.Add(new Seen { M = o, From = o.Body.At, Was = o.Body.At, Born = t / 60f, First = Far(o.Body) }); Hold(); w.Step(); w.Events.Clear(); foreach (var o in g.Doings.Out) { string k = $"{o.By.Thing.Name}: {o.Deed.Verb} {o.Deed.Object}".Trim(); outs[k] = outs.GetValueOrDefault(k) + 1; }
            foreach (var k in seen) { if (k.Gone >= 0) continue; var b = k.M.Body; if (b.Gone) { k.Gone = t / 60f; k.Broke = b.Broke; continue; } k.Went += ((b.At - k.Was) with { Y = 0 }).Length; k.Was = b.At; k.High = MathF.Max(k.High, b.Foot - g.Floor(b.At.X, b.Foot + 0.3f, b.At.Z)); k.Near = MathF.Min(k.Near, Far(b)); }
        }
        float Far(Body b) => MathF.Max(0, (new V(m.X, m.Y, m.Z) with { Y = b.At.Y } - b.At).Length - 0.6f * m.R - b.Half.Z);
        string text = $"    Understood as: {g.Understood.Plain}{(note != "" ? $" | the game says: {note}" : "")}\n"; foreach (var k in seen.GroupBy(k => (k.M.Word, (int)k.Born))) { var f = k.First(); var t = f.M.Body.Thing; var n = g.Doings.Of(f.M.Body).Nature; text += $"    {(f.Born > 0.1f ? $"after {f.Born:F0} s " : "")}{k.Count()}x {t.Name} ({t.Size.Y:F1} m high, {MathF.Max(t.Size.X, t.Size.Z):F1} m long; {string.Join(", ", t.Parts.GroupBy(a => a.Stuff.Name).OrderByDescending(a => a.Sum(b => b.Weight)).Take(2).Select(a => a.Key))}{(t.Alive != null ? "; alive" : "")}): {(k.Average(a => a.Went) < 1 ? "stays where it is" : $"goes {k.Average(a => a.Went):F0} m")}{(k.Max(a => a.High) > 0.6f ? $", up to {k.Max(a => a.High):F1} m high" : "")}{(f.First > 6 && k.Min(a => a.Near) < 1.2f ? ", comes to the monster or it comes to it" : "")}{(f.Gone >= 0 ? f.Broke ? $", breaks after {f.Gone:F0} s" : $", gone after {f.Gone:F0} s" : "")}{(f.M.Burn > 0 ? ", burns" : "")}\n"; }
        var met = g.Meetings.GroupBy(q => (q.What, q.By.Thing.Name, q.To?.Thing.Name)).Select(q => $"{q.Key.What}: {q.Key.Item2} and {q.Key.Item3}").Take(5).ToList(); if (met.Count > 0) text += $"    between them: {string.Join("; ", met)}\n"; if (outs.Count > 0) text += $"    does: {string.Join("; ", outs.Select(o => $"{o.Key} x{o.Value}"))}\n"; if (g.Deeds.Count > 0) text += $"    the monster: {string.Join("; ", g.Deeds.Where(d => d.Power > 0.1f).GroupBy(d => (d.What, d.Word)).Select(d => $"{d.Key.What} by {d.Key.Word} x{d.Count()}"))}\n"; return text;
    }
    sealed class Seen { public Deepmaw.Core.Modes.Maker.Made M; public V From, Was; public float Born, Went, High, Near = 99, First, Gone = -1; public bool Broke; }
}
