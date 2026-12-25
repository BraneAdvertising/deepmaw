using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>The living things among the cards (Make/Cards/animals.txt): read once, built by Outline, moved by Mover.</summary>
public static class Animals
{
    static readonly object gate = new(); static string[] names;
    /// <summary>Reads the cards and enters them among the recipes of things.</summary>
    public static void Fill() { lock (gate) { if (names != null) return; foreach (var (plan, _) in Outline.Plans) Cards.Builder(plan, (c, b) => Outline.Make(c, b)); Cards.LoadOwn("animals"); var l = new List<string>(); foreach (var c in Cards.All) if (Lives(c)) l.Add(c.Name); names = l.ToArray(); } }
    static bool Lives(Card c) { foreach (var (plan, _) in Outline.Plans) if (c.Builder == plan) return true; return false; }
    public static bool Knows(string name) => Array.IndexOf(Names, name) >= 0;
    public static string[] Names { get { Fill(); return names; } }
    /// <summary>size: how many times as large as in nature; the gait slows down by itself.</summary>
    public static Beast Make(string name, uint seed, float age = 0.2f, float size = 1, Wish wish = null) { Fill(); var b = new Bench(name, seed, age, 0.5f) { Wish = wish }; var o = Outline.Make(Cards.Find(name), b, size); if (wish != null) { wish.Grant(b, true); o.Stretch((wish.Stretch ?? new V(1, 1, 1)) * wish.Size); } b.Thing.Finish(); return o; }
}
