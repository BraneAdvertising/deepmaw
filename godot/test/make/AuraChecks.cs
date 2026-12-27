using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Making;

/// <summary>One word of each quality before a chair, in the street, two metres beside a monster that is going for its maker: what comes over the monster in eight seconds, beside a plain chair (core/Things/AuraOn.cs). "MakeTest aura" prints the table.</summary>
static class AuraChecks
{
    public static (string Word, float Nerve, float Went, float Gaze, bool Caught, string Line, int Deeds, float After)[] Table()
    {
        Words.Fill(); var words = Enum.GetValues<Airy>().Where(static a => a != 0).Select(static a => Aura.Words.First(w => (w.Value & a) != 0 && Words.Understand(w.Key + " chair") is { Recipe: "wooden chair", Note: "" }).Key).Append("plain-looking").ToArray(); var o = new (string, float, float, float, bool, string, int, float)[words.Length];
        Parallel.For(0, words.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { o[i] = One(i == words.Length - 1 ? "chair" : words[i] + " chair"); }); return o;
    }
    static (string, float, float, float, bool, string, int, float) One(string q)
    {
        var s = Setup.Making(5); var w = new World(new MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 5); g.Game.Elapsed = 5; var p = g.Game.Person; var mood = g.Moods[0]; var m = mood.Hunter.M; p.Z -= 4.5f; m.X = m.PrevX = p.X + 9; m.Z = m.PrevZ = p.Z; m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); g.Make(p, q, p.X + 5, p.Y, p.Z, MathF.PI / 2, out var made); if (made == null) return (q, 0, 0, 0, false, "not made", 0, 0);
        float gaze = 0, least = 1, first = -1; string line = ""; bool caught = false; float x0 = p.X, z0 = p.Z; for (int t = 0; t < 60 * 8; t++) { p.X = x0; p.Z = z0; p.Safe = 9; w.Step(); w.Events.Clear(); gaze = MathF.Max(gaze, mood.Gaze); least = MathF.Min(least, mood.Nerve); for (int k = 0; k < 32; k++) caught |= g.Caught_(m.Id, (Airy)(1u << k)); if (g.Line.Contains(": the monster ")) { if (first < 0) first = w.Time; line = g.Line; } } return (q, 1 - least, MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)), gaze, caught, line, g.Deeds.Count, first);
    }
    public static void Run(Action<string, bool, string> check) { var t = Table(); string off = ""; foreach (var r in t[..^1]) if (r.Line == "" && r.Nerve < t[^1].Nerve + 0.04f && !r.Word.StartsWith("sticky") /* held fast: a rule of its own */) off += " " + r.Word; check("a quality goes over to the monster that comes near", off == "", off); check("a venomous thing makes it sick, slow and weak", t[0].Caught && t[0].Nerve > t[^1].Nerve + 0.1f, $"nerve down by {t[0].Nerve:F2}, by {t[^1].Nerve:F2} beside a plain chair"); check("and a plain chair does not", t[^1].Line == "" && !t[^1].Caught, t[^1].Line); }
}
