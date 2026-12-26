using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Making;

/// <summary>Every pattern that a player's words meet comes from here: built once, never in the compiled form (one of those ran for ever in .NET 10 and filled the memory), and with a time limit. A phrase that runs into it counts as not understood (Words.Understand).</summary>
public static class Rx
{
    public static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(50);
    /// <summary>So many letters of a request are read at most, before any pattern sees it.</summary>
    public const int Letters = 240;
    static readonly ConcurrentDictionary<(string, RegexOptions), Regex> made = new();
    public static Regex Of(string pattern, RegexOptions how = RegexOptions.CultureInvariant) => made.GetOrAdd((pattern, how & ~RegexOptions.Compiled), static k => new Regex(k.Item1, k.Item2 | RegexOptions.CultureInvariant, Limit));
    public static bool IsMatch(string s, string pattern) => Of(pattern).IsMatch(s); public static Match Match(string s, string pattern) => Of(pattern).Match(s); public static MatchCollection Matches(string s, string pattern) => Of(pattern).Matches(s); public static string[] Split(string s, string pattern) => Of(pattern).Split(s);
    public static string Replace(string s, string pattern, string by) => Of(pattern).Replace(s, by); public static string Replace(string s, string pattern, MatchEvaluator by) => Of(pattern).Replace(s, by);
    /// <summary>What is too long ends at a word.</summary>
    public static string Short(string text) { if (text == null || text.Length <= Letters) return text ?? ""; int cut = text.LastIndexOf(' ', Letters); return text[..(cut > 20 ? cut : Letters)]; }
}
