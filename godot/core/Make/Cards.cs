using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Making;

/// <summary>A word as a few lines of text (docs/THINGS.md, "cards, not functions"). What it does not say comes from the card it is like.</summary>
public sealed class Card
{
    public readonly string Name, Topic; public readonly int Line; internal readonly Dictionary<string, string> Own = new(); internal readonly List<string> Order = new(); internal Card Like; internal string LikeName; Dictionary<string, string> all; string[] keys;
    internal Card(string name, string topic, int line) { Name = name; Topic = topic; Line = line; }
    /// <summary>The card it starts from, or null.</summary>
    public Card From => Like;
    /// <summary>Lines written for this word alone.</summary>
    public int Lines { get; internal set; }
    void Settle()
    {
        if (all != null) return; var o = new Dictionary<string, string>(); var k = new List<string>(); if (Like != null) { Like.Settle(); foreach (string q in Like.keys) { if (q is "words" or "like" || Own.TryGetValue(q, out var n) && n == "none") continue; k.Add(q); o[q] = Like.all[q]; } }
        foreach (string q in Order) { string v = Own[q]; int part = q.IndexOf('/'); if (part > 0)
            {   /* "ear/r: .03" changes one field of a line that was handed down, "ear/r: *2" doubles its numbers */
                string line = q[..part], field = q[(part + 1)..]; if (!o.TryGetValue(line, out var old)) { Cards.Faults.Add($"{Topic} {Line}: {Name} changes {q}, but there is no {line}"); continue; } if (v.StartsWith('*')) { float by = Number(v[1..]); v = string.Join(' ', Array.ConvertAll(new Fields(old).Numbers(field), x => (x * by).ToString("R", CultureInfo.InvariantCulture))); } o[line] = old + " | " + field + " " + v; continue;
            }
            if (v == "none") { o.Remove(q); k.Remove(q); continue; } if (v.StartsWith('*')) { float times = Number(v[1..]); v = ((o.TryGetValue(q, out var before) ? Number(before) : 1) * times).ToString("R", CultureInfo.InvariantCulture); } if (!o.ContainsKey(q)) k.Add(q); o[q] = v; }
        keys = k.ToArray(); all = o;
    }
    /// <summary>Every key it knows, its own and those handed down, in the order in which they were first written.</summary>
    public IReadOnlyList<string> Keys { get { Settle(); return keys; } }
    public bool Has(string key) { Settle(); return all.ContainsKey(key); }
    public string Text(string key, string or = "") { Settle(); return all.TryGetValue(key, out var v) ? v : or; }
    public float Number(string key, float or) { Settle(); return all.TryGetValue(key, out var v) ? Number(v) : or; }
    public static float Number(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
    /// <summary>The fields of a line: "chain | cuts 3 6 | slices 1 2 3" gives chain, cuts and slices with what follows each.</summary>
    public Fields Fields(string key) => new(Text(key));
    /// <summary>The first card of the line it comes from, by its own "built by" or that of a card above it.</summary>
    public string Builder => Text("built by", null);
}

/// <summary>One line of a card, parted at the strokes. The first word of each field is its name.</summary>
public readonly struct Fields
{
    readonly Dictionary<string, string> f; public readonly string First;
    public Fields(string line) { f = new(); First = null; foreach (string part in line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) { int i = part.IndexOf(' '); string n = i < 0 ? part : part[..i]; First ??= n; f[n] = i < 0 ? "" : part[(i + 1)..].Trim(); } }
    public bool Has(string n) => f.ContainsKey(n); public string Text(string n, string or = "") => f.TryGetValue(n, out var v) ? v : or;
    public Fields With(string n, string v) { var o = new Fields(""); foreach (var (k, q) in f) o.f[k] = q; o.f[n] = v; return new(First, o.f); }
    Fields(string first, Dictionary<string, string> all) { First = first; f = all; }
    public float Number(string n, float or) => f.TryGetValue(n, out var v) && v != "" ? Card.Number(v) : or;
    public float[] Numbers(string n) { if (!f.TryGetValue(n, out var v)) return Array.Empty<float>(); var p = v.Split((char[])null, StringSplitOptions.RemoveEmptyEntries); var o = new float[p.Length]; for (int i = 0; i < o.Length; i++) o[i] = Card.Number(p[i]); return o; }
    public string[] List(string n) => Text(n).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public uint Colour(string n, uint or) => f.TryGetValue(n, out var v) ? uint.Parse(v, NumberStyles.HexNumber, CultureInfo.InvariantCulture) : or;
}

/// <summary>All cards. One text file for each topic; every card whose builder is known becomes a recipe.</summary>
public static class Cards
{
    static readonly SortedDictionary<string, Card> all = new(StringComparer.Ordinal); static readonly Dictionary<string, Action<Card, Bench>> builders = new(); public static IEnumerable<Card> All => all.Values;
    /// <summary>What was wrong while reading, with file and line; empty when all is well.</summary>
    public static readonly List<string> Faults = new();
    public static Card Find(string name) => all.TryGetValue(name, out var c) ? c : null;
    public static void Builder(string name, Action<Card, Bench> make) => builders[name] = make;
    /// <summary>Reads a file that is part of the library: "animals" is Make/Cards/animals.txt.</summary>
    public static void LoadOwn(string topic) { using var s = typeof(Cards).Assembly.GetManifestResourceStream("Making." + topic + ".txt"); if (s == null) { Faults.Add(topic + ": no such file"); return; } using var r = new StreamReader(s); Load(r.ReadToEnd(), topic); }
    /// <summary>A name at the start of a line opens a card. Lines further in say "key: value"; a value goes on over lines that begin with a number or a stroke. # begins a remark.</summary>
    public static void Load(string text, string topic)
    {
        var fresh = new List<Card>(); Card c = null; string key = null; int n = 0; foreach (string raw in text.Split('\n'))
        {
            n++; int cut = raw.IndexOf('#'); string line = (cut < 0 ? raw : raw[..cut]).TrimEnd(); string t = line.Trim(); if (t == "") continue; if (!char.IsWhiteSpace(line[0])) { c = new Card(t, topic, n); if (!all.TryAdd(t, c)) { Faults.Add($"{topic} {n}: {t} is there twice"); all[t] = c; } fresh.Add(c); key = null; continue; }
            if (c == null) { Faults.Add($"{topic} {n}: a line before the first card"); continue; } c.Lines++; if (key != null && (t[0] is '|' or '-' or '.' || char.IsDigit(t[0]))) { c.Own[key] += " " + t; continue; }
            int i = t.IndexOf(':'); if (i < 0) { Faults.Add($"{topic} {n}: neither key nor number: {t}"); continue; } key = t[..i].Trim(); string v = t[(i + 1)..].Trim(); if (key == "like") { c.LikeName = v; continue; } if (!c.Own.TryAdd(key, v)) Faults.Add($"{topic} {n}: {key} is there twice in {c.Name}"); else c.Order.Add(key);
        }
        foreach (var f in fresh) if (f.LikeName != null && (f.Like = Find(f.LikeName)) == null) Faults.Add($"{topic} {f.Line}: {f.Name} is like {f.LikeName}, which nobody knows"); foreach (var f in fresh) { int deep = 0; for (var q = f; q != null; q = q.Like) if (++deep > 32) { Faults.Add($"{topic} {f.Line}: {f.Name} goes round in a ring"); f.Like = null; break; } }
        foreach (var f in fresh) if (f.Builder is { } b) { if (builders.TryGetValue(b, out var make)) { var card = f; Recipes.Add(f.Name, bench => make(card, bench)); } else Faults.Add($"{topic} {f.Line}: {f.Name}: no builder {b}"); }
    }
}
