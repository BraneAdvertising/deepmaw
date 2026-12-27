using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What an adjective lays about a thing. One bit each, so that a thing can have several.</summary>
[Flags] public enum Airy : uint { None = 0, Venom = 1, Cold = 1 << 1, Heat = 1 << 2, Spark = 1 << 3, Glue = 1 << 4, Oil = 1 << 5, Magnet = 1 << 6, Blast = 1 << 7, Ghost = 1 << 8, Anger = 1 << 9, Fear = 1 << 10, Weight = 1 << 11, Float = 1 << 12, Bounce = 1 << 13, Dust = 1 << 14, Riches = 1 << 15, Noise = 1 << 16, Hush = 1 << 17, Sleep = 1 << 18, Love = 1 << 19, Tears = 1 << 20, Magic = 1 << 21, Stink = 1 << 22, Haste = 1 << 23, Drag = 1 << 24, Might = 1 << 25, Frail = 1 << 26, Wet = 1 << 27, Dread = 1 << 28, Luck = 1 << 29, Laugh = 1 << 30, Hunger = 1u << 31 }

/// <summary>ONE RULE for adjectives (docs/FEEDBACK37.md, 25): what a thing is, one sees round it (game/Make/FxAirs.cs), and it goes over to whoever comes near it: a slow thing slows, a scary one scares, a venomous one poisons, a rich one tempts, a stinking one keeps off. What it does stands here in one table; core/Things/AuraOn.cs lets it work on a monster. Never by the name of the thing.</summary>
public static class Aura
{
    static readonly Dictionary<string, Airy> words = new(StringComparer.Ordinal); static readonly Dictionary<Airy, string> first = new();
    internal static void Read(string line) { int k = line.IndexOf(':'); var air = Enum.Parse<Airy>(line[..k].Trim(), true); foreach (string w in line[(k + 1)..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) { words[w] = words.GetValueOrDefault(w) | air; first.TryAdd(air, w); } }
    public static IReadOnlyDictionary<string, Airy> Words => words;
    /// <summary>What a word means, as it was typed or as the word that is kept for it.</summary>
    public static bool Of(string typed, string kept, out Airy air) => words.TryGetValue(typed, out air) || words.TryGetValue(kept, out air);
    /// <summary>For the words that only set dials: the family of each strong dial.</summary>
    public static Airy Of(Dials d)
    {
        if (d == null) return Airy.None; Airy a = Airy.None; if (d.Danger > 0.35f) a |= Airy.Dread; if (d.Courage < -0.35f) a |= Airy.Fear; if (d.Courage > 0.45f || d.Strength > 0.5f) a |= Airy.Might; if (d.Speed > 0.35f) a |= Airy.Haste; if (d.Speed < -0.35f) a |= Airy.Drag; if (d.Strength < -0.4f) a |= Airy.Frail; if (d.Weight > 0.45f) a |= Airy.Weight; if (d.Weight < -0.4f) a |= Airy.Float; if (d.Mood > 0.35f || d.Danger < -0.4f) a |= Airy.Love;
        if (d.Mood < -0.35f && d.Danger < 0.3f) a |= Airy.Tears; if (d.Age > 0.4f) a |= Airy.Dust; if (d.Age < -0.3f || d.Size < -0.3f) a |= Airy.Love; if (d.Size > 0.4f) a |= Airy.Weight; if (d.Shine > 0.35f) a |= Airy.Riches; if (d.Shine < -0.35f) a |= Airy.Stink; if (d.Magic > 0.35f) a |= Airy.Magic; if (d.Noise > 0.45f) a |= Airy.Noise; if (d.Noise < -0.45f) a |= Airy.Hush; return a;
    }
    /// <summary>What it does to one who comes near. Reach: metres beside it; Slow: 1 is not at all; Seconds: how long that holds; Gaze: seconds it stands and looks; Push: away from it (below 0: to it), metres a second; Drain: of its nerve, a second, as long as Seconds; Cost: of its nerve, at once.</summary>
    public readonly record struct Gift(string Says, float Reach, float Cost, float Slow = 1, float Seconds = 0, float Gaze = 0, float Push = 0, float Drain = 0, bool Forgets = false, bool Trips = false);
    public static Gift Gives(Airy a) => a switch
    {
        Airy.Venom => new("turns green, slows down and weakens", 2.6f, 0.10f, 0.55f, 10, Drain: 0.022f), Airy.Cold => new("is chilled to the bone and slows down", 4, 0.06f, 0.5f, 6), Airy.Heat => new("burns itself and backs off", 1.6f, 0.10f, Push: 3), Airy.Magnet => new("feels its fillings tremble", 2, 0.04f, 0.75f, 3), Airy.Blast => new("is blown off its feet", 2.4f, 0.24f, Push: 7, Trips: true),
        Airy.Ghost => new("shivers with fear", 5, 0.12f, Push: 2.5f), Airy.Anger => new("gets an earful", 2, 0.06f, Push: 2), Airy.Fear => new("grows nervous too", 3, 0.06f, 0.8f, 3), Airy.Weight => new("gets heavy legs", 1.6f, 0.05f, 0.6f, 5), Airy.Float => new("grows light and is easily pushed", 1.6f, 0.05f, Push: 5), Airy.Bounce => new("is thrown back", 2, 0.08f, Push: 8),
        Airy.Dust => new("has to sneeze", 2, 0.05f, 0.7f, 2), Airy.Riches => new("cannot take its eyes off it", 9, 0.02f, Gaze: 3), Airy.Noise => new("holds its ears", 5, 0.07f, Push: 2), Airy.Hush => new("forgets whom it was after", 5, 0.02f, Forgets: true), Airy.Sleep => new("grows drowsy", 4, 0.04f, 0.4f, 6), Airy.Love => new("finds it lovely and stops", 7, 0.02f, Gaze: 2.5f),
        Airy.Tears => new("feels sorry for it and stops", 5, 0.03f, 0.7f, 3, Gaze: 2), Airy.Magic => new("is spellbound", 4, 0.06f, 0.6f, 4, Gaze: 1.5f), Airy.Stink => new("will not go near it", 4.5f, 0.06f, Push: 3.5f), Airy.Haste => new("is knocked aside", 1.6f, 0.06f, Push: 6), Airy.Drag => new("goes slower and slower", 4.5f, 0.03f, 0.5f, 5), Airy.Might => new("is shoved back", 1.6f, 0.08f, Push: 5.5f),
        Airy.Frail => new("feels weak itself", 1.6f, 0.05f, 0.75f, 4, Drain: 0.01f), Airy.Wet => new("is wet through and shakes itself", 3, 0.05f, 0.75f, 3), Airy.Dread => new("is afraid of it", 5, 0.09f, Push: 2.5f), Airy.Luck => new("trips over its own feet", 3, 0.08f, Trips: true), Airy.Laugh => new("has to laugh and stops", 5, 0.04f, Gaze: 2.5f), Airy.Hunger => new("is hungry now and comes for it", 9, 0.01f, Push: -1.5f),
        /* current, glue and oil have rules of their own (Maker.Meet) */ Airy.Spark => new("gets a shock", 1, 0), Airy.Glue => new("sticks to it", 0.5f, 0), Airy.Oil => new("slips on it", 0.5f, 0), _ => default
    };
    /// <summary>All the qualities of a thing, one after the other.</summary>
    public static IEnumerable<Airy> Each(Airy all) { for (int i = 0; i < 32; i++) if (((uint)all >> i & 1) != 0) yield return (Airy)(1u << i); }
    /// <summary>For the maker: "Venomous: whatever comes near turns green, slows down and weakens."</summary>
    public static string Tells(Airy all) { foreach (var a in Each(all)) if (Gives(a) is { Says: { } s } && first.TryGetValue(a, out string w)) return $"{char.ToUpperInvariant(w[0])}{w[1..]}: a monster near it {s}."; return ""; }
    /// <summary>What that adds to the price.</summary>
    public static float Price(Thing t) { float p = 0; foreach (var a in Each(t.Airs)) { var g = Gives(a); p += 14 * g.Cost + 40 * g.Drain + 0.6f * g.Gaze + (g.Trips ? 1.5f : 0); } return MathF.Min(p, 8); }
}
