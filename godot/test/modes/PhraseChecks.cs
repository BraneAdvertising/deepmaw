using System; using System.Collections.Generic; using System.Threading; using Deepmaw.Core.Modes;

/// <summary>No words may stop the game: every phrase is read within ten seconds and without an exception. A friend's PC sends its words to the host, which reads them too.</summary>
static class PhraseChecks
{
    static readonly string[] known = { "the big red car", "the little yellow duck", "the old steam train", "the monster dec unclothe", "the monster calving % pubescens uniform under when two coin me is that unteach", "venenata two cleave noncommissioned itself upside down tied to tapeworm", "a dog tied to a tapeworm" };
    static readonly string[] bits = { "the", "a", "an", "two", "big", "red", "old", "car", "dog", "of", "with", "between", "rope", "tied to", "full of", "on", "in", "that", "and", "monster", "flying", "pile", "tapeworm", "wheels", "for three", "driven by", "a row of", "-", "'s", "%", "999999999999", "zebu", "unclothe", "leading", "falling", "over", "chased by", "trees", "it" };
    public static void Run(Action<string, bool, string> check)
    {
        foreach (var q in known) { string said = Try(q); check($"it can be read: \"{q}\"", said == null, said ?? ""); if (said == "HANGS") return; }
        var dice = new Random(5); string wrong = null; int n = 0; for (; n < 1500 && wrong == null; n++) { var l = new List<string>(); for (int i = dice.Next(1, 10); i > 0; i--) l.Add(bits[dice.Next(bits.Length)]); string q = string.Join(" ", l); if (Try(q) is { } bad) wrong = $"\"{q}\": {bad}"; } check("1500 rows of words can be read", wrong == null, wrong ?? "");
    }
    static string Try(string q)
    {
        string bad = "HANGS"; var t = new Thread(() => { try { Plan.Of(q, 5); bad = null; } catch (Exception e) { bad = e.GetType().Name + " " + e.Message; } }, 16 << 20) { IsBackground = true }; t.Start(); return t.Join(10000) ? bad : "HANGS";
    }
}
