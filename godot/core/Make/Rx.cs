using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Making;

/// <summary>Every pattern that a player's words meet comes from here: built once, never in the compiled form (one of those ran for ever in .NET 10 and filled the memory), and WITHOUT a time limit: a clock must never decide what a phrase becomes, or a slow or busy computer makes another thing of it than a fast one, and two friends see different things. What bounds the work instead is the same everywhere: no more than so many letters are read (Letters), and no pattern here may take long on any row of so many letters (LimitChecks tries them all: no star over a star whose parts can be cut in two ways).</summary>
public static class Rx
{
    /// <summary>So many letters of a request are read at most, before any pattern sees it.</summary>
    public const int Letters = 240;
    static readonly ConcurrentDictionary<(string, RegexOptions), Regex> made = new();
    public static Regex Of(string pattern, RegexOptions how = RegexOptions.CultureInvariant) => made.GetOrAdd((pattern, how & ~RegexOptions.Compiled), static k => new Regex(k.Item1, k.Item2 | RegexOptions.CultureInvariant, Regex.InfiniteMatchTimeout));
    public static bool IsMatch(string s, string pattern) => Of(pattern).IsMatch(s); public static Match Match(string s, string pattern) => Of(pattern).Match(s); public static MatchCollection Matches(string s, string pattern) => Of(pattern).Matches(s); public static string[] Split(string s, string pattern) => Of(pattern).Split(s);
    public static string Replace(string s, string pattern, string by) => Of(pattern).Replace(s, by); public static string Replace(string s, string pattern, MatchEvaluator by) => Of(pattern).Replace(s, by);
    /// <summary>Every pattern built so far, in a fixed order: for the checks.</summary>
    public static Regex[] All() { var l = new System.Collections.Generic.List<((string, RegexOptions) K, Regex R)>(); foreach (var q in made) l.Add((q.Key, q.Value)); l.Sort(static (a, b) => string.CompareOrdinal(a.K.Item1, b.K.Item1) is var c && c != 0 ? c : a.K.Item2.CompareTo(b.K.Item2)); return l.ConvertAll(static q => q.R).ToArray(); }
    /// <summary>What is too long ends at a word.</summary>
    public static string Short(string text) { if (text == null || text.Length <= Letters) return text ?? ""; int cut = text.LastIndexOf(' ', Letters); return text[..(cut > 20 ? cut : Letters)]; }
}
