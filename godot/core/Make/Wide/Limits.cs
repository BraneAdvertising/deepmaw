using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Making;

/// <summary>HOW MUCH ONE MAY ASK FOR. The only place in core where numbers of a request are read (digits, words, a dozen, a million, endless) and the only table of what is allowed: how many, how large, how many parts, how many seats. Nothing is refused: one gets the most that is allowed, and one short line says so. The other lanes (modes, online) take their numbers from here.</summary>
public static class Limits
{
    // ---- the table
    /// <summary>Things of one phrase, small ones; the larger or costlier, the fewer (Most).</summary>
    public const int Things = 12;
    /// <summary>Different kinds in one phrase ("a dog and a cat and a ...").</summary>
    public const int Kinds = 6;
    /// <summary>Legs, wings, windows, candles that are parts; heads and arms have less, as many as can be drawn (Wish.Shows).</summary>
    public const int Parts = 12;
    /// <summary>Seats that are added to a thing; one that has more by its own shape keeps them.</summary>
    public const int Seats = 8, SeatsNarrow = 4;
    /// <summary>What one phrase may cost: 1 is a thing of up to 1.2 metres and 8000 triangles.</summary>
    public const float Phrase = 12, Metre = 1.2f, Triangles = 8000;
    /// <summary>The longest side of anything in metres, and so many times its own size.</summary>
    public const float Longest = 120, Largest = 12, Smallest = 0.05f;
    /// <summary>What stands in the world at the same time, in the same cost: of one player, and of all together (Purse).</summary>
    public const float Player = 40, Match = 120;

    // ---- what a kind measures: Sizes.txt, written by "MakeTest sizes"
    internal readonly record struct Kind(float Metres, int Triangles, int Seats, bool Narrow);
    static readonly Dictionary<string, Kind> kinds = new(StringComparer.Ordinal);
    internal static void Read(string name, string rest) { var w = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries); kinds[name] = new(float.Parse(w[0], CultureInfo.InvariantCulture), int.Parse(w[1]), int.Parse(w[2]), w[3] == "narrow"); }
    public static bool Known(string recipe, out float metres) { bool yes = Of(recipe, out var k); metres = k.Metres; return yes; }
    internal static bool Of(string recipe, out Kind k) => kinds.TryGetValue(recipe ?? "", out k);
    /// <summary>What one of it costs. Size: how many times as large as it usually is.</summary>
    public static float Cost(string recipe, float size = 1) => Of(recipe, out var k) ? MathF.Max(1, MathF.Max(k.Metres * size / Metre, k.Triangles / Triangles)) : MathF.Max(1, size);
    /// <summary>The same for a thing that is made already; one alone never more than a whole phrase.</summary>
    public static float Cost(Thing t) => Math.Clamp(MathF.Max(MathF.Max(t.Size.X, t.Size.Z), t.Size.Y) / Metre, 1, Phrase);
    /// <summary>So many of it at most in one phrase: twelve cups, three elephants, two buses. Left: what the phrase may still spend.</summary>
    public static int Most(string recipe, float size = 1, float left = Phrase) { float c = Cost(recipe, size); return Math.Clamp((int)(left / c + 0.01f), left < Phrase || c * Metre > 40 ? 1 : 2, Things); }
    /// <summary>So many can sit on it at most.</summary>
    public static int MostSeats(string recipe, int asked) => asked <= Seats && Of(recipe, out var k) && !k.Narrow && k.Metres > 3 ? Math.Max(asked, MostSeats(recipe)) : MostSeats(recipe);
    /// <summary>As above, for whoever does not say how many. A car has four; a seven-seater is a car somebody asked for by a number that exists, a hundred seats are not (give asked).</summary>
    public static int MostSeats(string recipe) => Of(recipe, out var k) ? k.Seats >= 3 ? k.Seats : k.Narrow ? SeatsNarrow : Seats : SeatsNarrow;

    // ---- reading
    const int endless = 999_999_999;
    /// <summary>What was asked for beside the count, which stays in the text as digits: Metres 0 and Times 0: nothing said; Seats 0: nothing said.</summary>
    internal struct Ask { public string Way; public float Foot; public float Metres, Times; public int Seats; public string Said; public readonly bool Any => Metres > 0 || Times > 0 || Seats > 0; }
    static readonly Dictionary<string, double> ones = new(StringComparer.Ordinal) { ["zero"] = 0, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["eleven"] = 11, ["twelve"] = 12, ["thirteen"] = 13, ["fourteen"] = 14, ["fifteen"] = 15, ["sixteen"] = 16, ["seventeen"] = 17, ["eighteen"] = 18, ["nineteen"] = 19, ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["fourty"] = 40, ["fifty"] = 50, ["sixty"] = 60, ["seventy"] = 70, ["eighty"] = 80, ["ninety"] = 90 };
    static readonly Dictionary<string, double> tens = new(StringComparer.Ordinal) { ["dozen"] = 12, ["hundred"] = 100, ["thousand"] = 1e3, ["million"] = 1e6, ["billion"] = 1e9, ["trillion"] = 1e12, ["zillion"] = 1e12, ["gazillion"] = 1e12, ["bazillion"] = 1e12, ["dozens"] = 40, ["hundreds"] = 400, ["thousands"] = 4e3, ["millions"] = 4e6, ["billions"] = 4e9, ["trillions"] = 4e12, ["zillions"] = 4e12, ["gazillions"] = 4e12, ["googol"] = 1e12 };
    static readonly HashSet<string> never = new(StringComparer.Ordinal) { "endless", "infinite", "unlimited", "countless", "innumerable", "never-ending", "neverending", "limitless", "uncountable" };
    static readonly Dictionary<string, float> units = new(StringComparer.Ordinal) { ["m"] = 1, ["metre"] = 1, ["metres"] = 1, ["meter"] = 1, ["meters"] = 1, ["km"] = 1000, ["kilometre"] = 1000, ["kilometres"] = 1000, ["kilometer"] = 1000, ["kilometers"] = 1000, ["mile"] = 1609, ["miles"] = 1609, ["foot"] = 0.305f, ["feet"] = 0.305f, ["ft"] = 0.305f, ["cm"] = 0.01f, ["centimetre"] = 0.01f, ["centimetres"] = 0.01f, ["centimeter"] = 0.01f, ["centimeters"] = 0.01f, ["mm"] = 0.001f, ["inch"] = 0.0254f, ["inches"] = 0.0254f, ["yard"] = 0.914f, ["yards"] = 0.914f, ["storey"] = 3, ["storeys"] = 3, ["story"] = 3, ["stories"] = 3, ["floors"] = 3 };
    /// <summary>Behind these a number says when, how often or which, and is no quantity of ours.</summary>
    static readonly HashSet<string> others = new(StringComparer.Ordinal) { "second", "seconds", "minute", "minutes", "hour", "hours", "day", "days", "week", "weeks", "month", "months", "year", "years", "times", "o'clock", "oclock", "am", "pm", "percent", "degrees", "pounds", "euros", "dollars", "pence", "mph", "kph" };
    static readonly HashSet<string> people = new(StringComparer.Ordinal) { "people", "persons", "person", "passengers", "riders", "kids", "children", "friends", "men", "women", "of", "us", "seats" };
    static readonly HashSet<string> larger = new(StringComparer.Ordinal) { "bigger", "larger", "taller", "longer", "higher", "wider", "as", "the" };
    /// <summary>"As big as the moon": larger than anything may be, whatever our own moon measures.</summary>
    static readonly System.Text.RegularExpressions.Regex vast = Rx.Of(@"(?: (?:but|and))?(?: (?:that|which|who|it))?(?: is|'s)? (?:as (?:big|large|tall|high|long|wide|huge) as|(?:bigger|larger|taller|higher|longer) than|the size of) (?:the |a |an |our )?(?:whole |entire )?(moon|sun|earth|world|universe|planet|galaxy|mountain|sky|ocean|sea|country|continent|solar system|city|town)(?= |$)", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    static bool Digit(string q) => q.Length > 0 && (char.IsAsciiDigit(q[0]) || q.Length > 1 && q[0] is '.' or '-' && char.IsAsciiDigit(q[^1]));
    /// <summary>The number that begins here, over as many words as it has.</summary>
    static bool Number(string[] w, int i, out double value, out int took, out string glued)
    {
        value = 0; took = 0; glued = null; int k = i; double all = 0, now = 0; bool any = false, big = false; if (w[k] is "minus" or "a" or "half" or "several" or "many" or "couple" or "few") { int t = k + 1; if (w[k] == "half" && t < w.Length && w[t] is "a") t++; if (w[k] is "a" && t < w.Length && w[t] is "couple" or "few" or "half") t++; if (t < w.Length && w[t] == "of" ) t++; if (t >= w.Length || !tens.ContainsKey(w[t]) && !(w[k] == "minus" && (Digit(w[t]) || ones.ContainsKey(w[t])))) return false; if (w[k] == "half") { value = 6; took = t - k + 1; return tens[w[t]] == 12; } k = t; }
        for (; k < w.Length; k++)
        {
            string q = w[k]; if (q == "and" && any && k + 1 < w.Length && big && (ones.ContainsKey(w[k + 1]) || Digit(w[k + 1]) || tens.ContainsKey(w[k + 1]))) continue; if (q == "a" && any && k + 1 < w.Length && tens.ContainsKey(w[k + 1])) continue;
            int cut = q.IndexOf('-'); if (cut > 0 && ones.TryGetValue(q[..cut], out double t0) && t0 >= 20 && ones.TryGetValue(q[(cut + 1)..], out double t1)) { now += t0 + t1; any = true; big = false; continue; }
            if (ones.TryGetValue(q, out double one)) { if (any && !big && !(now >= 20 && one < 10 && now % 10 == 0)) break; now += one; any = true; big = false; continue; }
            if (tens.TryGetValue(q, out double ten)) { if (now == 0 && all > 0 && ten >= 1e3) { all *= ten; any = big = true; continue; } now = Math.Max(1, now) * ten; if (ten >= 1e3) { all += now; now = 0; } any = big = true; continue; }
            if (Digit(q) && (!any || big)) { int e = q.Length; while (e > 0 && !char.IsAsciiDigit(q[e - 1])) e--; string tail = q[e..], head = q[..e].Replace(",", "").TrimStart('-'); int letters = 0; while (letters < head.Length && (char.IsAsciiDigit(head[letters]) || head[letters] == '.' || head[letters] is 'e' or 'E' && letters + 1 < head.Length && char.IsAsciiDigit(head[letters + 1]))) letters++; if (letters < head.Length || !double.TryParse(head, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) break; if (tail == "k") { d *= 1e3; tail = ""; } if (tail is not ("" or "x" or "%" or "th" or "st" or "nd" or "rd") && !units.ContainsKey(tail)) break; now += d; any = true; big = false; if (tail != "") { glued = tail; k++; break; } continue; }
            break;
        }
        while (k > i && w[k - 1] is "and" or "a" && k > i) k--; value = (all + now) * (w[i] is "several" or "many" or "few" ? 4 : w[i] is "couple" ? 2 : 1); took = k - i; return any;
    }
    /// <summary>Every number of the request in one form. What says how many stays where it is, as digits; metres, "ten times bigger" and "for forty people" are taken out.</summary>
    internal static string Read(string text, out Ask ask)
    {
        text = Rx.Replace(text, @"(\w)[- ]seater\b", "$1 seater"); if (text.EndsWith(" seater")) text += " car";
        ask = default; if ((text.Contains(" than ") || text.Contains(" as ") || text.Contains(" size of ")) && vast.Match(text) is { Success: true } v) { ask.Metres = 1e7f; ask.Said = "the " + v.Groups[1].Value; ask.Way = v.Value.Contains("tall") || v.Value.Contains("high") ? "tall" : v.Value.Contains("wide") ? "wide" : v.Value.Contains("long") ? "long" : "large"; text = text[..v.Index] + text[(v.Index + v.Length)..]; }
        bool look = false; foreach (char c in text) look |= char.IsAsciiDigit(c); var w = text.Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < w.Length && !look; i++) look = ones.ContainsKey(w[i]) || tens.ContainsKey(w[i]) || never.Contains(w[i]) || w[i] == "ton" || w[i].Contains('-') && w[i].Length > 9; if (!look) return text;
        var o = new List<string>(); int count = -1; for (int i = 0; i < w.Length; i++)
        {
            if (never.Contains(w[i]) && i + 1 < w.Length) { bool many = w[i + 1].EndsWith('s') && !w[i + 1].EndsWith("ss") || i + 2 < w.Length && w[i + 2].EndsWith('s') && Words.Adjective(w[i + 1]); if (w[i + 1] is "supply" or "number" or "amount" or "amounts" or "numbers" or "row" or "line") { i++; if (i + 1 < w.Length && w[i + 1] == "of") i++; many = true; } if (o.Count > 0 && many && o[^1] is "a" or "an" or "the") o.RemoveAt(o.Count - 1); if (many) count = o.Count; o.Add(many ? endless.ToString() : "long"); continue; }
            if (w[i] is "a" or "tons" or "ton" && i + 2 < w.Length && (w[i] == "a" ? w[i + 1] == "ton" && w[i + 2] == "of" : w[i + 1] == "of")) { if (w[i] == "a" && w[i + 1] == "ton" || w[i] != "a") { i += w[i] == "a" ? 2 : 1; count = o.Count; o.Add(endless.ToString()); continue; } }
            if (!Number(w, i, out double n, out int took, out string glued)) { if (w[i] != "each" || count < 0) o.Add(w[i]); continue; }
            int at = i + took; string next = glued ?? (at < w.Length ? w[at] : ""); int past = glued == null ? at + 1 : at; bool minus = w[i] == "minus" || w[i][0] == '-'; if (glued is "th" or "st" or "nd" or "rd" or "%" || others.Contains(next) && !(next == "times" && past < w.Length && larger.Contains(w[past])) || next.StartsWith("year")) { for (int k = i; k < at; k++) o.Add(w[k]); i = at - 1; continue; }
            if (next == "x" || next == "times") { if (past < w.Length && w[past] is "as" or "the" && past < w.Length) { int e = past + 1; if (e < w.Length && w[past] == "the") { e++; } else if (e < w.Length) { e++; if (e < w.Length && w[e] == "as") e++; } while (e < w.Length && w[e] is not ("that" or "who" or "which" or "and" or "with")) e++; past = e; } else if (past < w.Length && larger.Contains(w[past])) { past++; if (past < w.Length && w[past] == "than") { past++; while (past < w.Length && w[past] is not ("that" or "who" or "which" or "and" or "with")) past++; } } ask.Times = (float)Math.Clamp(n, 0.01, 1e6); ask.Said = Brief(n) + " times"; while (o.Count > 0 && o[^1] is "is" or "that" or "about") o.RemoveAt(o.Count - 1); i = past - 1; continue; }
            bool part = next == "feet" && o.Count > 0 && o[^1] is "with" or "has" or "have" && !(past < w.Length && w[past] is "tall" or "long" or "high" or "wide"); if (units.TryGetValue(next, out float unit) && !part) { ask.Metres = (float)Math.Clamp(n * unit, 0.001, 1e7); ask.Foot = next is "foot" or "feet" or "ft" or "inch" or "inches" or "yard" or "yards" or "mile" or "miles" ? 0.305f : 0; if (past < w.Length && w[past] is "tall" or "long" or "high" or "wide" or "big" or "deep" or "large") ask.Way = w[past++]; ask.Said = Brief(n) + " " + next; while (o.Count > 0 && o[^1] is "is" or "that" or "about" or "over") o.RemoveAt(o.Count - 1); i = past - 1; continue; } foreach (string q in new[] { next }) if (q.IndexOf('-') is > 0 and var h && units.TryGetValue(q[..h], out unit)) { ask.Metres = (float)Math.Clamp(n * unit, 0.001, 1e7); ask.Said = Brief(n) + " " + q[..h]; i = past - 1; next = null; break; } if (next == null) continue;
            bool goes = o.Count > 0 && o[^1] == "for" && (at >= w.Length || people.Contains(next) || next is "that" or "and" or "with"), seat = next is "seats" or "seater" or "seat" or "seaters" || next is "-" or "passenger"; if (goes || seat) { int had = (int)Math.Clamp(n, 1, endless); ask.Seats = had; ask.Said = Brief(n); if (goes) o.RemoveAt(o.Count - 1); else if (o.Count > 0 && o[^1] is "with" or "has") o.RemoveAt(o.Count - 1); while (at < w.Length && (people.Contains(w[at]) || w[at] is "seater" or "seat")) at++; if (o.Count > 0 && o[^1] is "that" or "is") o.RemoveAt(o.Count - 1); i = at - 1; continue; }
            int whole = (int)Math.Clamp(Math.Round(n), 1, endless); if (next == "more" && count >= 0) { while (o.Count > 0 && o[^1] is "and" or "then" or "plus" or "another" or "," or "a") o.RemoveAt(o.Count - 1); if (int.TryParse(o[count], out int before) || ones.TryGetValue(o[count], out double bw) && (before = (int)bw) > 0) o[count] = Math.Min(endless, (long)before + whole).ToString(); i = at; continue; }
            if (at < w.Length && w[at] == "of" && w[at - 1].EndsWith('s')) at++; while (o.Count > 0 && o[^1] is "a" or "an" && whole > 1) o.RemoveAt(o.Count - 1); count = o.Count; if (took == 1 && whole <= 12 && !Digit(w[i]) && !minus) o.Add(whole == 0 ? "one" : w[i] == "zero" ? "one" : w[i]); else o.Add(whole.ToString()); i = at - 1;
        }
        if (o.Count == 0) return text; string s = string.Join(' ', o); return text.StartsWith(' ') ? " " + s + " " : s;
    }
    static readonly string[] small = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
    internal static string Parted(string part, int asked) => Line($"It keeps its own {part}", Brief(asked)); internal static string Parted(Feature got, int asked) => Line(Brief(got.Count) + got.ToString()[got.Count.ToString().Length..], Brief(asked));
    static string Brief(double n) => n >= endless ? "so many" : n is >= 0 and <= 12 && n == Math.Floor(n) ? small[(int)n] : n switch { 100 => "a hundred", 1000 => "a thousand", 1e6 => "a million", _ => n.ToString("0.##", CultureInfo.InvariantCulture) };
    static readonly Dictionary<string, string> odd = new(StringComparer.Ordinal) { ["mouse"] = "mice", ["goose"] = "geese", ["person"] = "people", ["man"] = "men", ["woman"] = "women", ["child"] = "children", ["wolf"] = "wolves", ["knife"] = "knives", ["shelf"] = "shelves", ["leaf"] = "leaves", ["loaf"] = "loaves", ["tooth"] = "teeth", ["foot"] = "feet", ["ox"] = "oxen" };
    internal static string Plural(string q) { if (q.IndexOf(" of ", StringComparison.Ordinal) is > 0 and var of) return Plural(q[..of]) + q[of..]; int cut = q.LastIndexOf(' ') + 1; string last = q[cut..]; if (odd.TryGetValue(last, out string many)) return q[..cut] + many; if (last is "sheep" or "fish" or "deer" || last.EndsWith('s') && last is not ("bus" or "octopus" or "cactus" or "compass" or "walrus")) return q; if (last.EndsWith('s') || last.EndsWith('x') || last.EndsWith("ch") || last.EndsWith("sh")) return q + "es"; return last.Length > 1 && last[^1] == 'y' && !"aeiou".Contains(last[^2]) ? q[..^1] + "ies" : q + "s"; }
    static string Up(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ---- holding to it
    /// <summary>The line for the player: "2 buses. A hundred would not fit."</summary>
    static string Line(string got, string asked) => $"{Up(got)}. {(asked == "so many" ? "More" : Up(asked))} would not fit.";
    internal static string Fit(string recipe, float size, ref int count, int asked) { int most = Most(recipe, size); if (count <= most && asked <= count) return ""; count = Math.Min(count, most); return asked > count ? Line($"{Brief(count)} {(count == 1 ? recipe : Plural(recipe))}", Brief(asked)) : ""; }
    /// <summary>Size and seats that were asked for, and the budget of the whole phrase over everything that is in it, on it and beside it: nobody gets round it by asking for ten buses with ten horses each.</summary>
    internal static Phrase Hold(Phrase f, in Ask ask)
    {
        if (f.Recipe == null) return f; string note = f.Note, line = null; void Say(string s) { if (s == "") return; line ??= s; if (!note.Contains(s)) note = (note + " " + s).Trim(); } var w = f.Wish; bool known = Of(f.Recipe, out var k); float own = known ? k.Metres : 1;
        if (ask.Metres > 0) { float most = MathF.Min(Longest, own * Largest), want = Math.Clamp(ask.Metres, own * Smallest, most); w = w with { Size = want / own, Stretch = null }; if (ask.Metres > most * 1.01f) { float shown = ask.Foot > 0 ? want / ask.Foot : want; Say(Line($"{shown.ToString(shown < 10 ? "0.#" : "0", CultureInfo.InvariantCulture)} {(ask.Foot > 0 ? "feet" : "metres")} {ask.Way ?? "long"}", ask.Said)); } }
        if (ask.Times > 0) { float want = Math.Clamp(ask.Times, Smallest, Largest); w = w with { Size = want }; if (ask.Times > want * 1.01f) Say(Line($"It is {want:0} times as large", ask.Said)); }
        if (known && w.Size > 1 && own * w.Size > Longest) w = w with { Size = MathF.Max(1, Longest / own) };
        if (ask.Seats > 0) { if (known && k.Seats > 0) { int most = MostSeats(f.Recipe, ask.Seats), n = Math.Min(ask.Seats, most); w = w with { Seats = n }; if (n < ask.Seats) Say(Line($"{Words.A(f.Recipe)} for {Brief(n)}", ask.Said)); } else if (ask.Seats > 1 && !w.Wings) Say($"Nobody sits on {Words.A(f.Recipe)}, so it is one for all."); }
        int count = f.Count; Say(Fit(f.Recipe, w.Size, ref count, count)); float left = MathF.Max(0, Phrase - count * Cost(f.Recipe, w.Size));
        Phrase Some(Phrase p, bool inside) { if (p?.Recipe == null) return p; float cost = inside ? MathF.Max(0.5f, Of(p.Recipe, out var q) ? q.Triangles / Triangles : 1) : Cost(p.Recipe, p.Wish.Size), room = MathF.Max(left, 0) / count; int n = Math.Min(p.Count, Math.Clamp((int)(room / cost + 0.01f), left > 0 && inside ? 3 : 1, Things)); if (n < p.Count && p.Count <= 3) n = inside || count == 1 || count <= 3 && cost < 2.5f ? p.Count : n; int asked = Math.Max(p.Asked, n < p.Count ? p.Count : 0); if (asked > n && (asked > 3 || p.Asked > 0)) Say(Line($"{Brief(n)} {(n == 1 ? p.Recipe : Plural(p.Recipe))}{(count > 1 ? " each" : "")}", Brief(asked))); else if (p.Limit != null) Say(p.Limit); left -= count * n * cost; return n == p.Count ? p : p with { Count = n }; }
        w = w with { Full = Some(w.Full, true), With = Some(w.With, false), On = Some(w.On, false) };
        if (w.Deeds != null) { List<Deed> other = null; for (int i = 0; i < w.Deeds.Count; i++) if (w.Deeds[i].Of is { Length: > 2 } of && char.IsAsciiDigit(of[0]) && of.IndexOf(' ') is > 1 and var gap && int.TryParse(of[..gap], out int lot) && lot > Things) { other ??= new List<Deed>(w.Deeds); other[i] = other[i] with { Of = of[(gap + 1)..] }; Say(Line($"{of[(gap + 1)..]} one after another", Brief(lot) + " at once")); } if (other != null) w = w with { Deeds = other }; }
        if (w.Company != null) { var l = new List<Phrase>(); for (var p = w.Company; p != null; p = p.Wish.Company) l.Add(p with { Wish = p.Wish with { Company = null } }); if (l.Count > Kinds - 1) { Say(Line($"{Kinds} kinds at a time", $"{l.Count + 1}")); l.RemoveRange(Kinds - 1, l.Count - Kinds + 1); } Phrase chain = null; int times = count; count = 1; for (int i = 0; i < l.Count; i++) l[i] = Some(l[i], false); count = times; for (int i = l.Count - 1; i >= 0; i--) chain = l[i] with { Wish = l[i].Wish with { Company = chain } }; w = w with { Company = chain }; }
        return ReferenceEquals(w, f.Wish) && count == f.Count && note == f.Note ? f : f with { Wish = w, Count = count, Note = note, Limit = line };
    }
}

/// <summary>What stands in the world because somebody asked for it, and what has to go when it gets too much: the thing that nobody has used for longest. One for the match; the same on every PC when the same is told to it in the same order.</summary>
public sealed class Purse
{
    struct Entry { public int Owner; public long Id; public float Cost; public double Used; } readonly List<Entry> all = new(); public float Spent(int owner = -1) { float s = 0; foreach (var e in all) if (owner < 0 || e.Owner == owner) s += e.Cost; return s; } public int Count => all.Count;
    /// <summary>A thing came into the world. Gone: the numbers of those that have to go for it, never the new one itself.</summary>
    public void Add(int owner, long id, float cost, double now, List<long> gone) { all.Add(new() { Owner = owner, Id = id, Cost = cost, Used = now }); while (Spent(owner) > Limits.Player && Drop(owner, id, gone)) { } while (Spent() > Limits.Match && Drop(-1, id, gone)) { } }
    bool Drop(int owner, long but, List<long> gone) { int k = -1; for (int i = 0; i < all.Count; i++) if (all[i].Id != but && (owner < 0 || all[i].Owner == owner) && (k < 0 || all[i].Used < all[k].Used || all[i].Used == all[k].Used && all[i].Id < all[k].Id)) k = i; if (k < 0) return false; gone.Add(all[k].Id); all.RemoveAt(k); return true; }
    /// <summary>Somebody held, rode or hit it, or it did something to a monster.</summary>
    public void Use(long id, double now) { for (int i = 0; i < all.Count; i++) if (all[i].Id == id) { var e = all[i]; e.Used = now; all[i] = e; return; } }
    /// <summary>It broke or was eaten.</summary>
    public void Remove(long id) { for (int i = 0; i < all.Count; i++) if (all[i].Id == id) { all.RemoveAt(i); return; } }
}
