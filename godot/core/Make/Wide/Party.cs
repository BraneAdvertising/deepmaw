using System;
using System.Collections.Generic;

namespace Making;

/// <summary>One thing of a phrase and where it stands: metres from the spot that was pointed at, +Z away from the maker; Turn about the upright axis (0: it looks along +X like every recipe).</summary>
public readonly record struct Member(Phrase Said, Thing Thing, V At, float Turn);
/// <summary>Who does it, and to whom: numbers in Members. Whom -1: nobody of this party (Deed.About says who: the maker, a monster, the ground). Brings: the thing that comes out, is thrown or brought; make it with Brings.Make(seed) each time.</summary>
public readonly record struct Errand(int Who, Deed Deed, int Whom, Phrase Brings);

/// <summary>Everything that one phrase asks for, in one call: "two dogs chasing a cat" gives three things, their places, and who does what to whom.</summary>
public sealed record Party(IReadOnlyList<Member> Members, IReadOnlyList<Errand> Errands, string Note, string Plain)
{
    public static Party Of(string text, uint seed) => Of(Words.Understand(text), seed);
    /// <summary>Makes all of it, some milliseconds for each thing: beside the picture, please. Empty when nothing was asked for; Note then says so.</summary>
    public static Party Of(Phrase first, uint seed)
    {
        var all = new List<Member>(); var acts = new List<Errand>(); if (first.Recipe == null) return new(all, acts, first.Note, ""); float x = 0; var starts = new List<(int From, int Count, Phrase Said)>();
        for (var p = first; p != null; p = p.Wish.Company)
        {   /* one kind after another from left to right, a hand's breadth and a fifth of their width between them; the first ones stand on the spot itself */
            starts.Add((all.Count, p.Count, p)); for (int i = 0; i < p.Count; i++) { var t = p.Make(seed + (uint)all.Count); float r = 0.5f * MathF.Max(t.Size.X, t.Size.Z), gap = 0.1f + 0.4f * r; if (all.Count > 0) x += r + gap; all.Add(new(p, t, new V(x, 0, 0), 0)); x += r + gap; }
        }
        float mid = 0; for (int i = 0; i < first.Count; i++) mid += all[i].At.X / first.Count; for (int i = 0; i < all.Count; i++) all[i] = all[i] with { At = all[i].At - new V(mid, 0, 0) };
        for (int k = 0; k < starts.Count; k++) foreach (var d in starts[k].Said.Wish.Deeds ?? Array.Empty<Deed>()) for (int i = 0; i < starts[k].Count; i++)
        {
            int whom = -1; if (d.About == About.Kind) for (int j = 0; j < starts.Count && whom < 0; j++) if (j != k && starts[j].Said.Recipe == (d.Whom ?? d.Object)) whom = starts[j].From + i % starts[j].Count; Phrase brings = null; if (d.Object != null && (d.Whom != null || whom < 0 && d.About != About.Kind) && d.Verb is Verb.Drop or Verb.Give or Verb.Throw or Verb.Carry or Verb.Pour or Verb.Blow or Verb.Feed or Verb.Build or Verb.Become) { var b = Words.Understand(d.Of ?? d.Object); if (b.Recipe != null && (d.Of != null || Recipes.Knows(d.Object))) brings = b with { Count = 1 }; } acts.Add(new(starts[k].From + i, d, whom, brings));
        }
        return new(all, acts, first.Note, first.Plain);
    }
}
