using System;
using System.Collections.Generic;
using System.Linq;

namespace Making;

/// <summary>What was understood of a phrase like "a tiny old red wooden boat".</summary>
/// <param name="Recipe">the thing to make; null: nothing was said</param> <param name="Count">"two apples"</param> <param name="Sure">the thing itself was known by name; otherwise it is the nearest one</param> <param name="Note">what to tell the player when something was not understood, or empty</param>
public sealed record Phrase(string Recipe, Wish Wish, float Age, float Style, int Count, bool Sure, string Note)
{
    public Thing Make(uint seed) => Recipes.Make(Recipe, seed, Age, Style, Wish);
}

/// <summary>From words to things, without a service and without a language model: names, other names, plurals, compounds; adjectives for size, shape, material, colour, age and light; for words nobody has made a recipe for, the nearest kin (Kin.txt, drawn from WordNet: a wombat is a mammal like a bear), and against slips of the finger the word that looks most like it.</summary>
public static class Words
{
    static readonly Dictionary<string, string> names = new(); static readonly Dictionary<string, string> kin = new(); static readonly HashSet<string> weapons = new(), roughly = new(); static readonly List<string>[] byFirst = new List<string>[27]; static readonly object gate = new(); static bool ready;
    /// <summary>Loads recipes and words. Do it while loading: some 20 ms.</summary>
    public static void Fill()
    {
        lock (gate)
        {
            if (ready) return; Street.Fill(); Wide.Fill(); Life.Animals.Fill(); /* the animals that can walk, in place of the rough ones */ Plant.AddRecipes(); foreach (string line in Read("Names.txt")) { var (name, rest) = Cut(line, ':'); names[name] = name; foreach (string part in rest.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var (word, phrase) = Cut(part, '>'); if (word[0] == '~') { word = word[1..]; roughly.Add(word); } /* another thing, only the nearest there is: that is said */ names[word] = phrase == "" ? name : phrase; } }
            foreach (var c in Cards.All) { names[c.Name] = c.Name; foreach (string part in c.Text("words").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var (word, phrase) = Cut(part, '>'); names[word] = phrase == "" ? c.Name : phrase; } } foreach (string line in Read("Meanings.txt")) { var (said, dials) = Cut(line, ':'); var v = new float[Dials.Names.Length]; foreach (string q in dials.Split(',', StringSplitOptions.TrimEntries)) { var (dial, value) = Cut(q, ' '); v[Array.IndexOf(Dials.Names, dial)] = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture); } foreach (string w in said.Split(',', StringSplitOptions.TrimEntries)) meanings[w] = Dials.Of(v); } foreach (string line in Read("VerbKin.txt")) { var (row, rest) = Cut(line, ':'); foreach (string w in rest.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) Told.Kin(row, w); } foreach (string line in Read("Conduct.txt")) { var (said, sets) = Cut(line, ':'); if (said[0] == '@') { foreach (string w in said[1..].Split(',', StringSplitOptions.TrimEntries)) byNature[w] = Conduct.Of(sets); continue; } var c = Conduct.Of(sets); foreach (string w in said.Split(',', StringSplitOptions.TrimEntries)) conducts[w] = c; } foreach (string line in Read("Adjectives.txt")) { var (kept, rest) = Cut(line, ':'); foreach (string q in rest.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { string word = q.TrimStart('~'); if (kept == "-") notYet.Add(word); else { near[word] = kept; if (q[0] == '~') other.Add(word); } } } foreach (string n in Recipes.Names) names.TryAdd(n, n); foreach (string line in Read("Kin.txt")) { var (name, rest) = Cut(line, ':'); foreach (string w in rest.Split(',', StringSplitOptions.RemoveEmptyEntries)) { if (name == "weapon") weapons.Add(w); else if (!names.ContainsKey(w)) kin.TryAdd(w, name); } }
            for (int i = 0; i < 27; i++) byFirst[i] = new(); foreach (string n in names.Keys) byFirst[Slot(n)].Add(n); foreach (var l in byFirst) l.Sort(StringComparer.Ordinal); ready = true;
        }
    }
    static int Slot(string s) => s.Length > 0 && s[0] is >= 'a' and <= 'z' ? s[0] - 'a' : 26;
    static (string, string) Cut(string s, char c) { int i = s.IndexOf(c); return i < 0 ? (s.Trim(), "") : (s[..i].Trim(), s[(i + 1)..].Trim()); }
    static IEnumerable<string> Read(string file) { using var s = typeof(Words).Assembly.GetManifestResourceStream("Making." + file); if (s == null) yield break; using var r = new System.IO.StreamReader(s); while (r.ReadLine() is { } l) if (l.Length > 0 && l[0] != '#') yield return l; }
    /// <summary>All names that begin so, for a list under the field in which one types.</summary>
    public static IEnumerable<string> Begin(string s) { Fill(); s = s.Trim().ToLowerInvariant(); return s == "" ? Array.Empty<string>() : byFirst[Slot(s)].Where(q => q.StartsWith(s, StringComparison.Ordinal)); }
    public static int Known { get { Fill(); return names.Count; } } public static int Kin { get { Fill(); return kin.Count; } }

    // ---- adjectives
    static readonly Dictionary<string, float> sizes = new() { ["tiny"] = 0.25f, ["small"] = 0.6f, ["big"] = 1.8f, ["huge"] = 4, ["giant"] = 8 };
    static readonly Dictionary<string, V> shapes = new() { ["long"] = new(1, 1, 2.5f), ["tall"] = new(1, 2.2f, 1), ["wide"] = new(2.2f, 1, 1), ["flat"] = new(1.25f, 0.25f, 1.25f), ["fat"] = new(2, 1, 1.6f), ["thin"] = new(0.4f, 1, 0.5f) };
    static readonly Dictionary<string, string> stuffs = new() { ["wooden"] = "wood", ["stone"] = "stone", ["metal"] = "steel", ["golden"] = "gold", ["glass"] = "glass", ["ice"] = "ice", ["rubber"] = "rubber", ["paper"] = "paper", ["woollen"] = "wool", ["marble"] = "marble", ["clay"] = "clay", ["crystal"] = "crystal", ["diamond"] = "diamond", ["sand"] = "sand", ["chocolate"] = "chocolate", ["cheese"] = "cheese" };
    static readonly Dictionary<string, uint> colours = new() { ["red"] = 0xb8201c, ["scarlet"] = 0xc8201c, ["crimson"] = 0x9a1428, ["ruby"] = 0xa01030, ["orange"] = 0xe07018, ["yellow"] = 0xe8c01c, ["green"] = 0x2f7f3a, ["olive"] = 0x6a6a2c, ["lime"] = 0x8ac82c, ["mint"] = 0x9ad8b8, ["turquoise"] = 0x2aa8a0, ["teal"] = 0x1f7a7a, ["cyan"] = 0x2ab0c8, ["blue"] = 0x1f55a8, ["navy"] = 0x1a2a55, ["violet"] = 0x6a3fa0, ["purple"] = 0x6a2f8a, ["lilac"] = 0xb098d0, ["magenta"] = 0xc02a8a, ["pink"] = 0xe88aa8, ["rosy"] = 0xe88aa8, ["brown"] = 0x6b4428, ["beige"] = 0xd8c4a0, ["cream"] = 0xf0e4c8, ["tan"] = 0xc09a68, ["black"] = 0x1c1c1f, ["white"] = 0xf0eee8, ["grey"] = 0x85888b, ["gray"] = 0x85888b, ["maroon"] = 0x5f1a22, ["blond"] = 0xd8b868 };
    static readonly Dictionary<string, (float Age, float Rust)> ages = new() { ["old"] = (0.75f, 0.3f), ["rusty"] = (0.8f, 1) };
    static readonly Dictionary<string, float> glows = new() { ["glowing"] = 1 };
    /// <summary>Adjectives.txt: a word that leads to a kept one; those that are something else, so that it is said; those that cannot be done yet.</summary>
    static readonly Dictionary<string, string> near = new(); static readonly HashSet<string> other = new(), notYet = new();
    /// <summary>Meanings.txt: words that set dials.</summary>
    static readonly Dictionary<string, Dials> meanings = new(); public static IReadOnlyDictionary<string, Dials> Meanings { get { Fill(); return meanings; } }
    /// <summary>How much of the next word; "not" turns it round.</summary>
    static readonly Dictionary<string, float> degrees = new() { ["super"] = 1.6f, ["ultra"] = 1.8f, ["mega"] = 1.7f, ["hyper"] = 1.7f, ["extra"] = 1.4f, ["very"] = 1.5f, ["really"] = 1.4f, ["extremely"] = 1.7f, ["incredibly"] = 1.7f, ["insanely"] = 1.8f, ["terribly"] = 1.6f, ["awfully"] = 1.5f, ["absolutely"] = 1.6f, ["totally"] = 1.6f, ["most"] = 1.7f, ["so"] = 1.3f, ["too"] = 1.5f, ["quite"] = 1, ["rather"] = 0.8f, ["fairly"] = 0.7f, ["somewhat"] = 0.5f, ["slightly"] = 0.4f, ["mildly"] = 0.4f, ["hardly"] = 0.2f, ["barely"] = 0.2f, ["not"] = -0.7f };
    /// <summary>Conduct.txt: who is in charge, and what it does by itself.</summary>
    static readonly Dictionary<string, Conduct> conducts = new(); static readonly Dictionary<string, Conduct> byNature = new(); public static IReadOnlyDictionary<string, Conduct> Conducts { get { Fill(); return conducts; } } internal static IReadOnlyDictionary<string, Conduct> ByNature => byNature;
    internal static int? Number(string q) => numbers.TryGetValue(q, out int n) || int.TryParse(q, out n) ? Math.Clamp(n, 1, 12) : null; /// <summary>A word that one may leave out before a part: "a nice strong saddle".</summary>
    internal static bool Plainly(string q) => empty.Contains(q) || q is "strong" or "sturdy" or "nice" or "good" or "old" or "leather" or "metal" or "long" or "short" or "hidden" or "secret" or "fancy" or "proper" or "working" or "comfy" or "comfortable" or "spinning" or "powerful" or "loud";
    static string Kept(string q) => near.GetValueOrDefault(q, q);
    static readonly Dictionary<string, string> patterns = new() { ["striped"] = "stripes", ["spotted"] = "spots" };
    /// <summary>Words that give a living thing something more: wings, wheels, a temper.</summary>
    static readonly HashSet<string> extras = new() { "flying", "wheeled", "angry", "broken", "legged", "spiky", "hatted", "burning", "frozen", "wet", "electric", "sticky", "slippery" };
    static readonly HashSet<string> forms = new() { "melted", "inflated" };
    static readonly HashSet<string> moods = new() { "friendly", "sleeping" };
    /// <summary>What is said behind the thing and means an adjective.</summary>
    static readonly (string, string)[] sayings = { (" not very ", " hardly "), (" not at all ", " not "), (" a little bit ", " slightly "), (" a bit ", " slightly "), (" kind of ", " somewhat "), (" sort of ", " somewhat "),  (" on wheels ", "wheeled "), (" with wheels ", "wheeled "), (" with wings ", "winged "), (" with stripes ", "striped "), (" with spots ", "spotted "), (" with dots ", "spotted "), (" on legs ", "legged "), (" with legs ", "legged "), (" with feet ", "legged "), (" with spikes ", "spiky "), (" with thorns ", "spiky "), (" on fire ", "burning "), (" in flames ", "burning "), (" with a hat ", "hatted "), (" with a top hat ", "hatted "), (" wearing a hat ", "hatted "), (" with hat ", "hatted "), (" with an angry face ", "angry "), (" with a face ", "friendly "), (" with a happy face ", "friendly ") };
    /// <summary>"A cat on a piano", "a bathtub full of frogs", "a robot with a balloon": what follows is a phrase of its own. Names that hold such a word themselves stay whole.</summary>
    static string Related(ref string text, ref Phrase on, ref Phrase full, ref Phrase with)
    {
        for (int round = 0; round < 3; round++)
        {
            string said = null, kind = null; int at = -1, stop = -1; foreach (var (word, k) in relations) { int i = text.LastIndexOf(word, StringComparison.Ordinal); if (i > 0 && i + word.Length > stop) { at = i; stop = i + word.Length; said = word; kind = k; } } if (at < 0) return null; string right = text[(at + said.Length - 1)..].Trim(), left = text[..at].Trim(), whole = string.Join(' ', Split(text)); if (right == "" || left == "" || names.ContainsKey(whole) || names.ContainsKey(string.Join(' ', Split(whole).SkipWhile(empty.Contains)))) return null;
            var f = Understand(right); if (f.Recipe == null || !f.Sure) { if (f.Recipe == null || !Understand(left).Sure) return null; text = " " + left + " "; return right; } if (kind == "on") on = f; else if (kind == "full") full = f; else with = f; text = " " + left + " ";
        } return null;
    }
    static readonly (string, string)[] relations = { (" on top of ", "on"), (" on ", "on"), (" riding ", "on"), (" sitting on ", "on"), (" standing on ", "on"), (" full of ", "full"), (" filled with ", "full"), (" carrying ", "full"), (" covered with ", "full"), (" loaded with ", "full"), (" with ", "with"), (" beside ", "with"), (" next to ", "with") };
    static readonly Dictionary<string, int> numbers = new() { ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["dozen"] = 12, ["couple"] = 2, ["pair"] = 2, ["some"] = 3, ["few"] = 3, ["several"] = 4, ["many"] = 8 };
    static readonly HashSet<string> empty = new() { "a", "an", "the", "of", "my", "your", "our", "his", "her", "their", "and", "please", "with", "sitting", "standing", "lying", "made", "from", "out", "me", "give", "make", "i", "want", "need", "that", "is", "in", "coloured", "colored", "real", "just", "like", "single", "new", "brand-new", "clean", "shiny", "fresh", "modern", "own", "zoo", "normal", "ordinary", "regular", "typical", "random", "cool", "awesome", "favourite", "favorite", "bottomless", "actual", "whole", "certain" };
    static readonly HashSet<string> bright = new() { "dark", "light", "pale", "deep" };

    /// <summary>For a game that only asks yes or no: is there a thing for it; its recipe; what was understood, to be shown. Make it with Understand(text).Make(seed), then the adjectives count too.</summary>
    public static bool Read(string text, out string recipe, out string understood) { var f = Understand(text); recipe = f.Recipe; understood = f.Recipe == null ? f.Note : f.Note != "" ? f.Note : (f.Count > 1 ? f.Count + " x " : "") + f.Recipe; return f.Recipe != null; }
    /// <summary>Offers while one types: names that begin with the last words, the shortest first; if there are none, the one that looks most like it.</summary>
    public static List<string> Near(string typed, int most = 8)
    {
        Fill(); var w = Split(typed ?? ""); var o = new List<string>(); if (w.Count == 0) return o; for (int from = 0; from < w.Count && o.Count < most; from++) { string s = string.Join(' ', w.Skip(from)), head = string.Join(' ', w.Take(from)); foreach (string n in Begin(s).OrderBy(n => n.Length).ThenBy(n => n, StringComparer.Ordinal)) { string all = from == 0 ? n : head + " " + n; if (o.Count < most && !o.Contains(all)) o.Add(all); } }
        if (o.Count == 0 && w[^1].Length > 3 && Slip(w[^1], null, out string alike, out _)) o.Add(alike); return o;
    }
    /// <summary>"As big as a house", "the size of a car", "house-sized": the words that say so are taken out, and what is left is made so large that its longest way through is that of the other thing.</summary>
    static string AsBig(List<string> w)
    {
        for (int i = 0; i < w.Count; i++) if (w[i].EndsWith("-sized") && w[i].Length > 6) { string q = w[i][..^6]; w.RemoveAt(i); return Named(q); }
        for (int i = 0; i < w.Count; i++)
        {
            int from = w[i] == "as" && i + 2 < w.Count && w[i + 2] == "as" ? i + 3 : i + 2 < w.Count && w[i] == "size" && w[i + 1] == "of" ? i + 2 : -1; if (from < 0) continue; int start = i > 0 && w[i] == "size" && w[i - 1] == "the" ? i - 1 : i; string q = Named(string.Join(' ', w.Skip(from))); w.RemoveRange(start, w.Count - start); return q;
        }
        return null; static string Named(string s) { var f = Understand(s); return f.Recipe != null && f.Sure ? f.Recipe : null; }
    }
    static readonly Dictionary<string, float> length = new(); static float Long(string recipe) { lock (gate) { if (!length.TryGetValue(recipe, out float l)) length[recipe] = l = MathF.Max(0.01f, Recipes.Make(recipe, 1).Size.Length); return l; } }

    /// <summary>Understands a phrase. Never fails: whatever is typed gives a thing, and the note says what was guessed.</summary>
    public static Phrase Understand(string text)
    {
        Fill(); text = " " + (text ?? "").Trim().ToLowerInvariant() + " "; foreach (var (said, adj) in sayings) if (text.Contains(said)) text = adj[0] == ' ' ? text.Replace(said, adj) : " " + adj + text.Replace(said, " "); Phrase on = null, full = null, with = null; if (!names.ContainsKey(string.Join(' ', Split(text)))) text = Behind.Turned(text, Known1); text = Behind.Clauses(text); var gear = new List<Fitting>(); var fitted = new List<string>(); Phrase rider = null, pull = null; if (!names.ContainsKey(string.Join(' ', Split(text)))) text = Behind.Fitted(text, gear, fitted, Understand, static q => colours.TryGetValue(q, out uint c) ? c : null, ref rider, ref pull); var deeds = new List<Deed>(); var told = new List<string>(); if (!names.ContainsKey(string.Join(' ', Split(text)))) text = Told.Deeds(text, static q => conducts.ContainsKey(q), deeds, told, Known1, Ends); foreach (string q in fitted) text = " " + q + text; foreach (string q in told) text = " " + q + text; string missing = Related(ref text, ref on, ref full, ref with); var w = Split(text); string like = w.Count > 2 || w.Count == 2 && w[0].EndsWith("-sized") ? AsBig(w) : null; string note = ""; if (w.Count == 0) return new(null, null, 0, 0, 0, false, "Say what you would like."); int from = 0; string found = null; bool plural = false, sure = true, slip = false;
        /* the thing is the last of the words that is a name, the longest one that fits: "red fire engine", "house of bricks" */
        string first = null; int cut = -1; for (int i = 1; i < w.Count; i++) if (w[i] is "of" or "with" or "in" or "made" or "that" or "from" or "for") { cut = i; break; } int end = cut > 0 ? cut : w.Count; if (Longest(w, w.Count, out int all, out plural) is { } whole && all == 0 || w.Count <= 4 && Longest(w, w.Count, out all, out plural) != null && cut > all) { found = Longest(w, w.Count, out from, out plural); end = w.Count; } else { found = Longest(w, end, out from, out plural); first = found; }
        var rest = new List<string>(); if (found != null) { rest.AddRange(w.Take(from)); rest.AddRange(w.Skip(end)); }
        else
        {
            string last = w[end - 1]; string one = Single(last); string two = end > 1 ? w[end - 2] + " " + one : null; if (weapons.Contains(one) || two != null && weapons.Contains(two)) { found = "flower"; note = $"No weapons are made here. Have a flower instead."; }
            else if (two != null && kin.TryGetValue(two, out var k)) { found = k; end--; note = Kinship(two, k); } else if (kin.TryGetValue(one, out k)) { found = k; note = Kinship(one, k); }
            else if (Slip(one, end > 1 ? w[end - 2] : null, out string alike, out bool both)) { found = alike; if (both) end--; note = $"I took \"{(both ? two : last)}\" for {A(alike)}."; slip = one.Length >= 8 && alike[0] == one[0] && Math.Abs(alike.Length - one.Length) <= 1; /* a long word with one slip in it is no riddle */ }
            else if (Tail(one) is { } t) { found = t; note = $"I do not know \"{last}\". The nearest I have is {A(t)}."; }
            else if (stuffs.ContainsKey(Kept(last)) || colours.ContainsKey(last)) { found = "ball"; end = w.Count + 1; note = $"\"{last}\" alone is no thing: here is a ball of it."; } else { found = "box"; note = $"I do not know \"{last}\". Here is a box: perhaps it is inside."; }
            plural = one != last; sure = slip; rest.AddRange(w.Take(Math.Max(0, end - 1))); if (end <= w.Count) rest.AddRange(w.Skip(cut > 0 ? cut : end)); if (sure == false && w.Count > 2) for (int i = rest.Count - 1; i >= 0; i--) if (!Adjective(rest[i])) rest.RemoveAt(i);
        }
        /* another name may bring adjectives of its own: puppy > small dog */
        string name = names.GetValueOrDefault(found, found); if (!Recipes.Knows(name)) { var inner = Split(name); string core = Longest(inner, inner.Count, out int f2, out _); rest.InsertRange(0, inner.Take(f2)); name = names.GetValueOrDefault(core, core); if (!Recipes.Knows(name)) name = "box"; }
        if (roughly.Contains(found) && found != name && note == "") note = Kinship(found, name); bool worn = false; float size = 1, age = 0.12f, rust = 0, glow = 0, style = 0.5f; V way = new(1, 1, 1); string stuff = null, pattern = null, form = null, mood = null; bool lives = Life.Animals.Knows(name), along = false; float much = 1, strong = 1; Dials means = null; Conduct conduct = null; bool known = false, again = false; var has = new HashSet<string>(); uint? colour = null; int count = 1; bool counted = false; var cannot = new List<string>(); string instead = ""; var lost = new List<string>(); float shade = 0; for (int i = 0; i < rest.Count; i++)
        {
            string q = rest[i]; if (q is "saddled" or "steerable") { if (q == "steerable") { if (!gear.Exists(static g => g.What is "steering wheel" or "reins" or "remote")) gear.Add(new(Wish.Drawn(name) ? "reins" : "controls", null, 1, 1)); } else if (!gear.Exists(static g => g.What is "seat" or "saddle") && Wish.Drawn(name)) { gear.Add(new("saddle", null, 1, 1)); if (!gear.Exists(static g => g.What == "reins")) gear.Add(new("reins", null, 1, 1)); } else conduct = (conduct ?? new()).And(new(Rein.Steer)); known = true; continue; } if (conducts.TryGetValue(q, out var cd)) { if (cd.Part != null && !gear.Exists(g => g.What == cd.Part)) gear.Add(new(cd.Part, null, 1, 1)); conduct = (conduct ?? new()).And(much < 0 ? cd.Not() : cd); known = true; if (Told.Word(q, Known1, out var dd) && !deeds.Exists(d => d.Verb == dd.Verb)) deeds.Add(dd); if (cd.Act != null && !meanings.ContainsKey(q) || q.StartsWith("as-")) { much = 1; continue; } } else known = false; if (degrees.TryGetValue(q, out float deg) && i + 1 < rest.Count && (degrees.ContainsKey(rest[i + 1]) || Adjective(rest[i + 1]) && !empty.Contains(rest[i + 1]))) { much *= deg; continue; } if (empty.Contains(q)) continue; if (bright.Contains(q)) { shade = q is "dark" or "deep" ? -1 : 1; continue; } string typed = q; q = Kept(q); string adj = q.EndsWith("ish") && colours.ContainsKey(q[..^3]) ? q[..^3] : q;
            if (sizes.TryGetValue(q, out float s)) size *= MathF.Pow(s, much); else if (shapes.TryGetValue(q, out V v)) { way = way * new V(MathF.Pow(v.X, much), MathF.Pow(v.Y, much), MathF.Pow(v.Z, much)); along |= q == "long"; } else if (colours.TryGetValue(adj, out uint c)) colour = c; else if (stuffs.TryGetValue(adj, out string m)) stuff = m; else if (much < 0 && (ages.ContainsKey(q) || glows.ContainsKey(q) || patterns.ContainsKey(q) || extras.Contains(q) || forms.Contains(q))) { /* "not wet": it is not */ } else if (ages.TryGetValue(q, out var a)) { age = MathF.Max(age, a.Age); rust = MathF.Max(rust, a.Rust); worn |= q == "old"; } else if (glows.TryGetValue(q, out float g)) glow = Math.Clamp(g * much, 0.2f, 1); else if (patterns.TryGetValue(q, out string pt)) pattern = pt; else if (extras.Contains(q)) { has.Add(q); strong = Math.Clamp(much, 0.4f, 1.8f); if (q == "broken") age = MathF.Max(age, 0.5f); } else if (forms.Contains(q)) form = q; else if (moods.Contains(q)) { if (much < 0) means = (means ?? new()).And(new(Mood: q == "friendly" ? 0.8f : 0), much); else mood = q; } else if (meanings.TryGetValue(q, out var dial)) means = (means ?? new()).And(dial, much);
            else if (notYet.Contains(q)) { cannot.Add(typed); continue; } else if (numbers.TryGetValue(q, out int n) || int.TryParse(q, out n)) { count = Math.Clamp(n, 1, 12); counted = true; } else if (Material(q) is { } mm) stuff = mm; else if (names.TryGetValue(Single(q), out string noun) && stuffs.TryGetValue(Kept(noun), out mm)) stuff = mm; else { if (Told.Word(typed, Known1, out var deed)) { deeds.Add(much != 1 && much > 0 ? deed with { Much = much, Moves = deed.Moves.By(MathF.Sqrt(much), much) } : deed); known = true; } if (!known && !again && Slipped(typed) is { } meant) { instead += $" I took \"{typed}\" for {meant}."; rest[i] = meant; again = true; i--; continue; } again = false; if (!known) lost.Add(typed); much = 1; continue; }
            much = 1; if (other.Contains(typed)) instead += $" For \"{typed}\" I took {q}."; else if (!near.ContainsKey(typed) && typed.EndsWith('s') && other.Contains(typed[..^1])) instead += $" For \"{typed}\" I took {Kept(typed[..^1])}.";
        }
        if (stuff == Same(name)) stuff = null; if (shade != 0 && colour is { } k0) colour = shade < 0 ? Wish.Shade(k0, 0.5f) : Wish.Mix(k0, 0xffffff, 0.45f); if (plural && !counted) count = 3; if (missing != null) lost.Add(missing); if (lost.Count > 0) note += (note == "" ? "" : " ") + $"I do not know what \"{string.Join(" ", lost)}\" means here."; if (cannot.Count > 0) note += (note == "" ? "" : " ") + $"I cannot do {string.Join(" or ", cannot)} yet."; if (instead != "") note = (note + instead).Trim(); if (means != null) { size *= Wish.Grown(means, lives); if (lives && means.Danger > 0.25f && means.Mood < -0.3f && means.Courage > -0.35f) has.Add("angry"); if (means.Age > 0.4f) age = MathF.Max(age, 0.7f); if (means.Weight > 0.45f) way = way * new V(1.25f, 0.92f, 1.12f); if (means.Strength > 0.5f && lives) way = way * new V(1.25f, 1.05f, 1); if (means.Strength < -0.4f) way = way * new V(0.75f, 1, 0.85f); } size = Math.Clamp(size, 0.05f, 12); if (like != null) size = Math.Clamp(size * Long(like) / Long(name), 0.02f, 400);
        return new(name, new Wish(size, way == new V(1, 1, 1) ? null : way, stuff, colour, glow, rust, pattern, has.Contains("flying"), has.Contains("wheeled"), has.Contains("angry")) { Form = form, Mood = mood, Broken = has.Contains("broken"), Legs = has.Contains("legged"), Spikes = has.Contains("spiky"), Hat = has.Contains("hatted"), Burning = has.Contains("burning"), Frozen = has.Contains("frozen"), Wet = has.Contains("wet"), Electric = has.Contains("electric"), Sticky = has.Contains("sticky"), Slippery = has.Contains("slippery"), Dials = means, Much = strong, Along = along, Old = worn, On = on, Full = full, With = with, Gear = gear.Count > 0 ? gear : null, Rider = rider, Pull = pull, Conduct = conduct, Deeds = deeds.Count > 0 ? deeds : null }, age, style, count, sure && lost.Count + cannot.Count == 0, note);
    }
    /// <summary>An adjective with a slip of the finger in it: "transparant".</summary>
    static string Slipped(string q)
    {
        if (q.Length < 5) return null; int most = q.Length >= 8 ? 2 : 1, best = most + 1; string who = null; foreach (var all in new IEnumerable<string>[] { colours.Keys, sizes.Keys, near.Keys, conducts.Keys, meanings.Keys, extras }) foreach (string w in all) { if (Math.Abs(w.Length - q.Length) >= best || w[0] != q[0] || w.StartsWith("as-")) continue; int d = Apart(q, w); if (d < best || d == best && string.CompareOrdinal(w, who) < 0) { best = d; who = w; } } return who;
        static int Apart(string a, string b) { var p = new int[b.Length + 1]; for (int j = 0; j <= b.Length; j++) p[j] = j; for (int i = 1; i <= a.Length; i++) { int d = p[0]; p[0] = i; for (int j = 1; j <= b.Length; j++) { int t = p[j]; p[j] = Math.Min(Math.Min(p[j] + 1, p[j - 1] + 1), d + (a[i - 1] == b[j - 1] ? 0 : 1)); d = t; } } return p[b.Length]; }
    }
    /// <summary>The recipe that a word names for certain, or null.</summary>
    static string Known1(string q) { var w = Split(q); w.RemoveAll(static x => x is "a" or "an" or "the" or "my" or "some" or "other"); if (w.Count == 0) return null; string s = Longest(w, w.Count, out int from, out _); if (s == null) return kin.TryGetValue(Single(w[^1]), out var k) ? k : null; string name = names.GetValueOrDefault(s, s); return Recipes.Knows(name) ? name : null; }
    /// <summary>Do these words end in the name of a thing? "A big dog" chasing ...</summary>
    static bool Ends(string q) { var w = Split(q); return w.Count > 0 && (Longest(w, w.Count, out _, out _) != null || kin.ContainsKey(Single(w[^1]))); }
    /// <summary>A treasure of gold is asked for by "gold bar": the word is part of the name, not a wish.</summary>
    static string Same(string recipe) => recipe is "gold bar" ? "gold" : null;
    static string Material(string q) => q.EndsWith('s') && stuffs.TryGetValue(Kept(q[..^1]), out var a) ? a : null;
    static bool Adjective(string q) => empty.Contains(q) || bright.Contains(q) || near.ContainsKey(q) || notYet.Contains(q) || sizes.ContainsKey(q) || shapes.ContainsKey(q) || stuffs.ContainsKey(q) || colours.ContainsKey(q) || ages.ContainsKey(q) || glows.ContainsKey(q) || patterns.ContainsKey(q) || meanings.ContainsKey(q) || conducts.ContainsKey(q) || q is "saddled" or "steerable" || degrees.ContainsKey(q) || extras.Contains(q) || forms.Contains(q) || moods.Contains(q) || numbers.ContainsKey(q) || int.TryParse(q, out _);
    static string Kinship(string word, string k) => $"I have no {word}. The nearest I have is {A(k)}.";
    static string A(string s) => s.EndsWith('s') && !s.EndsWith("ss") && s is not ("bus" or "octopus" or "cactus" or "compass" or "school bus") ? s : (s[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + s;
    static List<string> Split(string t) { var o = new List<string>(); foreach (string q in t.ToLowerInvariant().Replace('’', '\'').Split(new[] { ' ', ',', '.', '!', '?', '\t', '\n', '"', ';', ':' }, StringSplitOptions.RemoveEmptyEntries)) o.Add(q); return o; }
    /// <summary>The longest name that ends before this word, and where it begins.</summary>
    static string Longest(List<string> w, int end, out int from, out bool plural)
    {
        for (int n = Math.Min(5, end); n > 0; n--) { from = end - n; string s = string.Join(' ', w.Skip(from).Take(n)); plural = false; if (names.ContainsKey(s)) { plural = n == 1 && s.EndsWith('s') && names.GetValueOrDefault(Single(s)) == names[s] && Single(s) != s; return s; } string one = (n > 1 ? string.Join(' ', w.Skip(from).Take(n - 1)) + " " : "") + Single(w[end - 1]); if (one != s && names.ContainsKey(one)) { plural = true; return one; } if (n > 1) { s = string.Concat(w.Skip(from).Take(n)); if (names.ContainsKey(s)) return s; } }
        from = 0; plural = false; return null;
    }
    static readonly Dictionary<string, string> odd = new() { ["mice"] = "mouse", ["geese"] = "goose", ["sheep"] = "sheep", ["fish"] = "fish", ["fishes"] = "fish", ["men"] = "man", ["women"] = "woman", ["children"] = "child", ["people"] = "person", ["oxen"] = "ox", ["teeth"] = "tooth", ["feet"] = "foot", ["wolves"] = "wolf", ["knives"] = "knife", ["loaves"] = "loaf", ["leaves"] = "leaf", ["shelves"] = "shelf", ["calves"] = "calf", ["cacti"] = "cactus", ["octopi"] = "octopus", ["dice"] = "dice", ["scissors"] = "scissors", ["glasses"] = "glasses", ["bus"] = "bus", ["halves"] = "half", ["scarves"] = "scarf", ["gas"] = "gas" };
    /// <summary>One of many: boats, boxes, cherries.</summary>
    public static string Single(string s)
    {
        if (odd.TryGetValue(s, out var o)) return o; if (names.ContainsKey(s) && !s.EndsWith('s') || s.Length < 4 || !s.EndsWith('s') || s.EndsWith("ss") || s.EndsWith("us")) return s; if (s.EndsWith("ies") && s.Length > 4 && names.ContainsKey(s[..^3] + "y")) return s[..^3] + "y"; string a = s[..^1]; if (Has(a)) return a; if (s.EndsWith("es") && Has(s[..^2])) return s[..^2]; return s.EndsWith("ies") ? s[..^3] + "y" : a;
    }
    static bool Has(string s) => names.ContainsKey(s) || kin.ContainsKey(s);
    /// <summary>A long word that ends in a known one: rocketship, birdhouse.</summary>
    static string Tail(string s) { for (int i = 2; i < s.Length - 2; i++) if (names.ContainsKey(s[i..])) return s[i..]; return null; }
    /// <summary>The name that looks most like it: one slip in four letters, two in eight.</summary>
    static bool Slip(string s, string before, out string alike, out bool both)
    {
        alike = null; both = false; int best = 99; foreach (var (t, two) in new[] { (before != null ? before + " " + s : null, true), (s, false) }) { if (t == null || t.Length < 3) continue; int may = t.Length < 4 ? 0 : t.Length < 7 ? 1 : t.Length < 11 ? 2 : 3; foreach (var l in byFirst) foreach (string n in l) { if (Math.Abs(n.Length - t.Length) > may || n.Length < 3) continue; int d = Slips(t, n, may) * 4 - (n[0] == t[0] ? 1 : 0) + (names[n] == n ? 0 : 1); if (d <= may * 4 + 1 && d < best) { best = d; alike = n; both = two; } } if (alike != null && two) break; } return alike != null;
    }
    /// <summary>How many letters must be changed, added, left out or exchanged with their neighbour (Damerau, 1964).</summary>
    static int Slips(string a, string b, int most)
    {
        Span<int> p2 = stackalloc int[b.Length + 1], p = stackalloc int[b.Length + 1], c = stackalloc int[b.Length + 1]; for (int j = 0; j <= b.Length; j++) p[j] = j; for (int i = 1; i <= a.Length; i++) { c[0] = i; int least = i; for (int j = 1; j <= b.Length; j++) { int x = Math.Min(Math.Min(p[j] + 1, c[j - 1] + 1), p[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) x = Math.Min(x, p2[j - 2] + 1); c[j] = x; least = Math.Min(least, x); } if (least > most) return 99; p.CopyTo(p2); c.CopyTo(p); } return p[b.Length];
    }
}
