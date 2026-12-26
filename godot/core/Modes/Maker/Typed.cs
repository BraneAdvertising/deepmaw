using System;
using System.Collections.Generic;
using System.Linq;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>What the line of the maker says back while something is typed: which words were not understood, what was understood in plain words, and how the phrase could go on. Plain rules, no picture: game/Modes/MakerPanel.cs asks, game/Ui/MakerHud.cs draws.</summary>
public static class Typed
{
    static string Bare(string s) => s.Trim('.', ',', ';', ':', '!', '?', '"', '\'').ToLowerInvariant();
    static readonly HashSet<string> small = new() { "a", "an", "the", "some", "and", "with", "of", "that" };
    /// <summary>The things the answer names as not understood, as typed: "laser eyes".</summary>
    public static List<string> Lost(Phrase f)
    {
        var o = new List<string>(); string n = f?.Note ?? ""; if (n.StartsWith("Nearest to ")) { int end = n.IndexOf(':'); if (end > 11) { string s = n[11..end]; o.Add(s.StartsWith("a ") ? s[2..] : s.StartsWith("an ") ? s[3..] : s); } }
        for (int i = n.IndexOf('"'), start = 0; i >= 0;) { int j = n.IndexOf('"', i + 1); if (j < 0) break; string before = n[start..i], after = n[(j + 1)..]; if (after.StartsWith("? Perhaps") || Without(n, i)) o.Add(n[(i + 1)..j].Replace(" ...", "")); start = j + 1; i = n.IndexOf('"', j + 1); }
        return o;
    }
    /// <summary>The quote at i belongs to "..., but not "x", "y"": back to those words there are only other quotes.</summary>
    static bool Without(string n, int i) { int at = n.LastIndexOf("but not ", i, StringComparison.Ordinal); if (at < 0) return false; bool inside = false; for (int k = at + 8; k < i; k++) if (n[k] == '"') inside = !inside; else if (!inside && n[k] is not (',' or ' ')) return false; return true; }
    /// <summary>The phrase word by word; false: this one was not understood.</summary>
    public static List<(string Word, bool Known)> Parts(string text, Phrase f)
    {
        var w = text.Split(' ', StringSplitOptions.RemoveEmptyEntries); var known = new bool[w.Length]; Array.Fill(known, true);
        foreach (string lost in Lost(f))
        {
            var q = lost.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Bare).ToArray(); if (q.Length == 0) continue; bool whole = false; for (int i = 0; i + q.Length <= w.Length && !whole; i++) { int k = 0; while (k < q.Length && Bare(w[i + k]) == q[k]) k++; if (whole = k == q.Length) for (k = 0; k < q.Length; k++) if (k > 0 || !small.Contains(q[k])) known[i + k] = false; }
            if (!whole) for (int i = 0; i < w.Length; i++) if (!small.Contains(Bare(w[i])) && q.Contains(Bare(w[i]))) known[i] = false;
        }
        return w.Select((s, i) => (s, known[i])).ToList();
    }
    /// <summary>What will stand there, in one plain sentence; "" when that is just what was typed.</summary>
    public static string Meant(string text, Phrase f)
    {
        if (f?.Recipe == null) return f?.Note ?? ""; if (f.Note.StartsWith("Nearest to ") || f.Note.StartsWith("No weapons") || f.Note.Contains("? Perhaps")) return f.Note;
        string plain = f.Plain, lost = string.Join(", ", Lost(f).Select(static q => $"\u201c{q}\u201d")); if (lost == "" && Core(plain) == Core(text)) return ""; return char.ToUpperInvariant(plain[0]) + plain[1..] + (lost == "" ? "" : $", without {lost}");
        static string Core(string s) => string.Join(' ', s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Bare).Where(static q => q is not ("a" or "an" or "the")));
    }
    static readonly string[] describes = { "angry", "big", "black", "blue", "broken", "burning", "electric", "flying", "friendly", "frozen", "giant", "glass", "glowing", "golden", "green", "huge", "inflated", "melted", "old", "pink", "purple", "red", "rusty", "sleeping", "slippery", "small", "spiky", "sticky", "striped", "tiny", "white", "winged", "wooden", "yellow" };
    static readonly string[] beasts = { "with wings", "with a hat", "that follows me", "that dances", "that I can ride", "as big as a house" }, things = { "with wings", "on wheels", "with legs", "that follows me", "made of ice", "as big as a house" };
    /// <summary>How it could go on, whole phrases, the likeliest first: the word that is being typed, then what can be said of a thing that stands already.</summary>
    public static List<string> Offers(string text, Phrase f, int most = 5)
    {
        string t = text.TrimStart(), all = t.TrimEnd(); var o = new List<string>(); if (all == "") return o; bool open = !t.EndsWith(' '); string last = Bare(all[(all.LastIndexOf(' ') + 1)..]), head = all[..(all.LastIndexOf(' ') + 1)];
        bool stands = f is { Recipe: not null, Sure: true } || f?.Recipe != null && Lost(f).Count > 0 && !Lost(f).Any(q => Bare(q).EndsWith(last)) && !f.Note.Contains("? Perhaps");
        if (open && last.Length > 0) { foreach (string n in Words.Near(all, 6)) if (!string.Equals(n, all, StringComparison.OrdinalIgnoreCase)) o.Add(n); if (last.Length > 1) foreach (string d in describes) if (d.StartsWith(last) && d != last) { o.Insert(Math.Min(o.Count, 1), head + d); break; } }
        if (!stands) return o.Take(most).ToList(); string longer = o.FirstOrDefault(); o.Clear(); if (longer != null && longer.StartsWith(all + " ")) { o.Add(longer); longer = null; } /* it is a thing already: how it could be, and at the end one longer word */
        if (all.Length > 60 || all.Contains(" that ") || all.Contains(" as big ")) { if (longer != null) o.Add(longer); return o; } var more = Making.Life.Animals.Knows(f.Recipe) ? beasts : things; int from = 0; foreach (char c in f.Recipe) from += c; bool has = all.Contains(" with "); for (int i = 0; i < more.Length && o.Count < (longer != null ? 2 : 3); i++) { string m = more[(from + i) % more.Length]; if (has && (m.StartsWith("with") || m.StartsWith("on ") || m.StartsWith("made")) || all.Contains("wing") && m.Contains("wing") || all.Contains("wheel") && m.Contains("wheel") || all.Contains(" on ") && m.StartsWith("on ")) continue; o.Add(all + " " + m); }
        if (longer != null) o.Add(longer); return o;
    }
    /// <summary>Only what is new in an offer: the word being typed and what comes after it.</summary>
    public static string Tail(string text, string offer)
    {
        string t = text.Trim(); if (t.Length > 0 && offer.Length > t.Length && offer.StartsWith(t + " ", StringComparison.OrdinalIgnoreCase)) return "\u2026 " + offer[(t.Length + 1)..]; int cut = t.LastIndexOf(' ') + 1; return cut > 0 && offer.Length > cut && offer.StartsWith(t[..cut], StringComparison.OrdinalIgnoreCase) ? offer[cut..] : offer;
    }
}

/// <summary>Letters for a gamepad: a small board, walked over with the stick or the cross.</summary>
public sealed class LetterBoard
{
    public static readonly string[][] Rows = { "q w e r t y u i o p".Split(' '), "a s d f g h j k l".Split(' '), "z x c v b n m".Split(' '), new[] { "Space", "Delete", "Make it", "Close" } };
    public int Row { get; private set; } = 1; public int Col { get; private set; } = 4;
    public string Key => Rows[Row][Col]; public void Home() { Row = 1; Col = 4; }
    /// <summary>One step; over the edge it comes in on the other side, and up and down keep to the place in the picture.</summary>
    public void Move(int x, int y) { if (x != 0) Col = (Col + x + Rows[Row].Length) % Rows[Row].Length; if (y == 0) return; float at = Mid(Row, Col); Row = (Row + y + Rows.Length) % Rows.Length; int best = 0; for (int i = 1; i < Rows[Row].Length; i++) if (MathF.Abs(Mid(Row, i) - at) < MathF.Abs(Mid(Row, best) - at) - 0.001f) best = i; Col = best; }
    /// <summary>The middle of a key, in key widths from the middle of the board.</summary>
    public static float Mid(int row, int col) => (col + 0.5f - Rows[row].Length / 2f) * Wide(row); public static float Wide(int row) => row == 3 ? 2.5f : 1;
}
