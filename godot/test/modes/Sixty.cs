using System; using System.IO; using System.Linq; using Making; using Nature = Making.Nature;

/// <summary>What the words make of a list of requests (one a line, a tab before what is expected): things, places, errands, notes.</summary>
static class Sixty
{
    public static void List(string file)
    {
        Words.Fill(); foreach (string l in File.ReadLines(file)) { string q = l.Split('\t')[0]; if (q.Length == 0) continue; var p = Party.Of(q, 7); Console.WriteLine($"# {q}\n    {string.Join(" + ", p.Members.GroupBy(m => m.Said).Select(g => $"{g.Count()}x {g.Key.Recipe} [{g.First().Thing.Size.X:F1} {g.First().Thing.Size.Y:F1} {g.First().Thing.Size.Z:F1} m, {g.First().Thing.Weight:F0} kg, {Nature.Of(g.First().Thing).Manner} {Nature.Of(g.First().Thing).Can}{(g.Key.Wish.Mood is { } o ? " " + o : "")}]"))}{(p.Errands.Count > 0 ? "\n    " + string.Join("; ", p.Errands.Where(e => e.Who == 0 || p.Members[e.Who].Said != p.Members[e.Who - 1].Said).Select(e => $"{p.Members[e.Who].Said.Recipe} {e.Deed.Verb} {e.Deed.About} {e.Deed.Object} {(e.Whom >= 0 ? "-> " + p.Members[e.Whom].Said.Recipe : "")} {e.Deed.When} {(e.Brings != null ? "brings " + e.Brings.Recipe : "")}")) : "")}{(p.Note?.Length > 0 ? "\n    NOTE " + p.Note : "")}"); }
    }
}
