using System;
using System.Collections.Generic;
using System.Globalization;

namespace Making;

/// <summary>What a thing can be told to do by the words that name it (docs/VERBS.md). Few, and each works on every thing; what differs from "dance" to "breakdance" are numbers (Moves), not a new entry here.</summary>
public enum Verb : byte
{
    None,
    /* moves in its place or along its way: only Moves */ Move,
    /* goes somewhere, seen from the one it is about */ Go, Follow, Flee, Chase, Circle, Lead, Guard, Climb, Leap, Dive,
    /* gives something off: Object says what (fire, water, bubbles, music, eggs, light) */ Give, Pour, Blow, Shine, Sound, Drop,
    /* does something to another */ Hit, Push, Pull, Carry, Throw, Hold, Eat, Feed, Heal, Scare, Lure, Hide, Clean, Paint, Open, Build,
    /* passes a state on: Object says which (ice, fire, glue, current, sleep) */ Touch,
    /* becomes different itself */ Grow, Shrink, Split, Copy, Vanish, Burst, Break, Become, Sleep, Wake,
}

/// <summary>Who or what a deed is about. Kind: the nearest thing of the kind that Object names.</summary>
public enum About : byte { Nobody, Maker, Foe, Other, Kind, Itself, Ground, Sky, Water }

/// <summary>When it does it.</summary>
public enum When : byte { Always, Touched, Near, Hurt, Night, Day, Wet, Told, Once, Now_and_then, /* somebody looks at it */ Seen, /* nobody does, or nobody is there */ Unseen, /* a thing of the kind Deed.Cue is near */ Meets, /* when what it did before is over */ After }

/// <summary>How a body moves in time, for any body: every number works on roles (Job, Role), never on a certain animal. A dance is one row of these; so is a shiver, a waddle or a bow.</summary>
/// <param name="Beat">movements a second</param> <param name="Bob">up and down, in heights of the body</param> <param name="Sway">from side to side, radians</param> <param name="Nod">fore and aft, radians</param>
/// <param name="Turn">turns about the upright axis a second</param> <param name="Tip">how far it falls over backwards for good: 0 upright, 0.4 leaning far back, 0.75 on its back, 1 on its head; with Hop above a half it turns over in the air instead and lands on its feet</param> <param name="Step">how high feet lift, one after another, in lengths of the leg</param>
/// <param name="Reach">how far limbs that do not stand swing out, 0 to 1</param> <param name="Hop">leaves the ground, in heights of the body</param> <param name="Go">wanders about while it does so, in lengths of the body a second</param> <param name="Squash">stiff things bend, soft ones flatten, 0 to 1</param>
/// <param name="Phrase">which score it follows over several beats (Verbs.Scores), 0: always the same. Sway below 0: only the hips go, the head keeps its place. Bob below 0: up on its toes, that much of the height. Step below 0: the feet are thrown out in front and tap</param>
/// <param name="Snap">0 flowing, 1 in jerks with a stop on each beat</param> <param name="Rear">stands up on its hind legs, 0 to 1</param> <param name="Off">0: both sides together, 1: left and right against each other</param>
public readonly record struct Moves(float Beat = 1, float Bob = 0, float Sway = 0, float Nod = 0, float Turn = 0, float Tip = 0, float Step = 0, float Reach = 0, float Hop = 0, float Go = 0, float Squash = 0, float Snap = 0, float Rear = 0, float Off = 1, byte Phrase = 0)
{
    public const int Count = 14; public static readonly string[] Names = { "beat", "bob", "sway", "nod", "turn", "tip", "step", "reach", "hop", "go", "squash", "snap", "rear", "off" };
    public float this[int i] => i switch { 0 => Beat, 1 => Bob, 2 => Sway, 3 => Nod, 4 => Turn, 5 => Tip, 6 => Step, 7 => Reach, 8 => Hop, 9 => Go, 10 => Squash, 11 => Snap, 12 => Rear, _ => Off };
    public static Moves Of(float[] v) => new(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13]);
    /// <summary>One way of moving on the way to another: "a sad breakdance" is a breakdance some way towards sad.</summary>
    public Moves Toward(Moves o, float t) { var v = new float[Count]; for (int i = 0; i < Count; i++) v[i] = this[i] + (o[i] - this[i]) * t; return Of(v) with { Phrase = Phrase }; }
    /// <summary>Faster, larger: what "wildly", "slowly", "a little" do.</summary>
    public Moves By(float fast, float large) => this with { Beat = Beat * fast, Bob = Bob * large, Sway = Sway * large, Nod = Nod * large, Turn = Turn * fast, Step = Step * large, Reach = MathF.Min(1, Reach * large), Hop = Hop * large, Go = Go * fast, Squash = MathF.Min(1, Squash * large) };
}

/// <summary>A dance is more than one loop: parts of some beats each, one after another; what a part does not name stays as it is in the row. After eight beats or more it goes the other way round.</summary>
public sealed class Score
{
    public readonly List<(float Beats, float[] V)> Parts = new(); public float Length; public Moves Row;
    /// <summary>What is wanted at this beat of it. m: the row as it came, perhaps faster or larger than it stands in the file.</summary>
    public Moves At(in Moves m, float beat)
    {
        if (Length <= 0) return m; float rounds = MathF.Ceiling(8 / Length - 1e-3f), whole = Length * rounds, b = beat - 2 * whole * MathF.Floor(beat / (2 * whole)); bool other = b >= whole; if (other) b -= whole; b -= Length * MathF.Floor(b / Length); int k = 0; while (k < Parts.Count - 1 && b >= Parts[k].Beats) b -= Parts[k++].Beats; var v = Parts[k].V; float side = other ? -1 : 1;
        return new(Of(v, 0, m), Of(v, 1, m), Of(v, 2, m), Of(v, 3, m), Of(v, 4, m) * side, Of(v, 5, m), Of(v, 6, m), MathF.Min(1, Of(v, 7, m)), Of(v, 8, m), Of(v, 9, m), MathF.Min(1, Of(v, 10, m)), Of(v, 11, m), Of(v, 12, m), Of(v, 13, m));
    }
    float Of(float[] v, int i, in Moves m) { float was = Row[i]; if (float.IsNaN(v[i])) return m[i]; return was != 0 && i < 11 && i != 5 ? v[i] * m[i] / was : v[i]; }
}

/// <summary>One thing it does. "A dog that breakdances slowly when I come near": Move, Moves of breakdance, slower, About Maker, When Near.</summary>
public sealed record Deed(Verb Verb, About About = About.Nobody, string Object = null, When When = When.Always, Moves Moves = default, float Much = 1)
{
    /// <summary>The word of Verbs.txt it came from ("breakdance"): which way of moving, which voice.</summary>
    public string Word { get; init; } /// <summary>The object with its adjectives, as it was said ("tiny golden egg"): Words.Understand(Of).Make(seed) is what comes out. Null: Object alone.</summary>
    public string Of { get; init; } /// <summary>When Object is what comes out and it is done to something else: "waters the flowers" (Object water, Whom flower), "turns frogs into cakes" (Object cake, Whom frog). A recipe; the nearest of that kind.</summary>
    public string Whom { get; init; } /// <summary>Where, by a thing that is there: "jumps on roofs", "hides behind doors", "knocks it off the table". Prep is the little word, At a recipe, the nearest of that kind.</summary>
    public string At { get; init; } public string Prep { get; init; } /// <summary>With When.Meets: the recipe whose nearness is the sign ("when a dog barks": dog).</summary>
    public string Cue { get; init; } /// <summary>It stops when this happens ("until i sit on it"); Always: nothing stops it.</summary>
    public When Until { get; init; } /// <summary>So many times: "bows twice". 0: not said.</summary>
    public int Times { get; init; } /// <summary>In the manner of this recipe: "walks like a crab", "sings like a duck". Moves are bent that way already; for a voice the sound may take that of Like.</summary>
    public string Like { get; init; } /// <summary>The part that does it, if it is not the whole: "a spinning light". Null: all of it.</summary>
    public string Part { get; init; }
}

/// <summary>Reads Verbs.txt: words and what they mean as deeds. A new word is a line; a new way to move is a line of numbers; only a new KIND of deed is code.</summary>
public static class Verbs
{
    static readonly Dictionary<string, Deed> words = new(StringComparer.Ordinal); public static IReadOnlyDictionary<string, Deed> All { get { Fill(); return words; } } public static readonly List<string> Faults = new(); static readonly object gate = new(); static volatile bool full;
    static void Fill()
    {
        if (full) return; lock (gate)
        {
            if (full) return; using var s = typeof(Verbs).Assembly.GetManifestResourceStream("Making.Verbs.txt"); if (s == null) { Faults.Add("Verbs.txt is not in the assembly"); full = true; return; } using var r = new System.IO.StreamReader(s); int n = 0;
            for (string line; (line = r.ReadLine()) != null;)
            {
                n++; int cut = line.IndexOf('#'); if (cut >= 0) line = line[..cut]; if (line.Trim() == "") continue; string[] parts = line.Split('|'); line = parts[0]; int c = line.IndexOf(':'); if (c < 0) { Faults.Add($"{n}: no colon"); continue; }
                Deed d = null; Verb verb = Verb.None; About about = About.Nobody; When when = When.Always; string of = null; float[] v = null;
                foreach (string w in line[(c + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    int e = w.IndexOf('='); if (e < 0) { if (words.TryGetValue(w, out d)) { verb = d.Verb; about = d.About; when = d.When; of = d.Object; v = new float[Moves.Count]; for (int i = 0; i < v.Length; i++) v[i] = d.Moves[i]; } else if (Enum.TryParse(w, true, out Verb a)) verb = a; else if (Enum.TryParse(w, true, out About b)) about = b; else if (Enum.TryParse(w, true, out When t)) when = t; else Faults.Add($"{n}: {w}"); continue; }
                    string key = w[..e], val = w[(e + 1)..]; if (key == "of") { of = val.Replace('_', ' '); continue; } int k = Array.IndexOf(Moves.Names, key); if (k < 0 || !float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) { Faults.Add($"{n}: {w}"); continue; } if (v == null) { v = new float[Moves.Count]; v[0] = 1; v[13] = 1; } v[k] = x;
                }
                if (verb == Verb.None) { if (v == null) { Faults.Add($"{n}: no deed"); continue; } verb = Verb.Move; } d = new Deed(verb, about, of, when, v == null ? default : Moves.Of(v)); if (parts.Length > 1 && v != null) d = d with { Moves = d.Moves with { Phrase = Read(parts, d.Moves, n) } }; foreach (string name in line[..c].Split(',')) words[name.Trim()] = d with { Word = name.Trim() };
            }
            full = true;
        }
    }
    public static readonly List<Score> Scores = new() { null };
    static byte Read(string[] parts, in Moves row, int n)
    {
        var s = new Score { Row = row }; for (int i = 1; i < parts.Length; i++)
        {
            var w = parts[i].Split(' ', StringSplitOptions.RemoveEmptyEntries); var v = new float[Moves.Count]; Array.Fill(v, float.NaN); if (w.Length == 0 || !float.TryParse(w[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float beats) || beats <= 0) { Faults.Add($"{n}: part {i} has no beats"); continue; }
            for (int k = 1; k < w.Length; k++) { int e = w[k].IndexOf('='), j = e < 0 ? -1 : Array.IndexOf(Moves.Names, w[k][..e]); if (j < 0 || !float.TryParse(w[k][(e + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out v[j])) Faults.Add($"{n}: {w[k]}"); } s.Parts.Add((beats, v)); s.Length += beats;
        }
        if (Scores.Count > 250) { Faults.Add($"{n}: too many scores"); return 0; } Scores.Add(s); return (byte)(Scores.Count - 1);
    }
    /// <summary>The ways of moving that stand before a thing ("a breakdancing dog", "dancing and headbanging robots"), and the words without them. Only for the time until the grammar of docs/VERBS.md fills Thing.Deeds itself.</summary>
    public static string Before(string words, List<Deed> deeds)
    {
        var w = words.Split(' ', StringSplitOptions.RemoveEmptyEntries); var rest = new List<string>(); for (int i = 0; i < w.Length; i++) { Deed d; if (i + 2 < w.Length && Moving(w[i] + " " + w[i + 1], out d)) { deeds.Add(d); i++; } else if (i + 1 < w.Length && w[i].EndsWith("ing", StringComparison.Ordinal) && Moving(w[i], out d)) deeds.Add(d); else rest.Add(w[i]); } if (deeds.Count > 0) rest.Remove("and"); return string.Join(' ', rest); static bool Moving(string s, out Deed d) => Find(s, out d) && d.Verb == Verb.Move;
    }
    /// <summary>A verb in any of its forms: dances, danced, dancing, dancer.</summary>
    public static bool Find(string word, out Deed deed)
    {
        Fill(); if (words.TryGetValue(word, out deed)) return true; foreach (string end in new[] { "ing", "es", "ed", "er", "s" }) if (word.Length > end.Length + 2 && word.EndsWith(end, StringComparison.Ordinal)) { string b = word[..^end.Length]; if (words.TryGetValue(b, out deed) || words.TryGetValue(b + "e", out deed) || b[^1] == b[^2] && words.TryGetValue(b[..^1], out deed) || b[^1] == 'i' && words.TryGetValue(b[..^1] + "y", out deed)) return true; } return false;
    }
}
