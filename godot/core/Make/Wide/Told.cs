using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Making;

/// <summary>From a sentence to deeds (docs/VERBS.md): "a dog that breakdances slowly when i come near and sings". Thing, deed, about whom, when, how: each is found by itself, so nobody needs to have thought of the whole.</summary>
static class Told
{
    static readonly Dictionary<string, string> kin = new(StringComparer.Ordinal); internal static void Kin(string row, string word) => kin.TryAdd(word, row);
    static readonly (Regex Said, When When, About Who)[] whens =
    {
        (R(@"(when|whenever|if|as soon as|once) (i|we|you) (touch|push|hit|poke|pat|pet|stroke|squeeze|kick|press|hug|step on|sit on|tap)( it| him| her| them)?( on [a-z ]+)?|(when|if|whenever) (touched|pushed|hit|poked|petted|squeezed|kicked|pressed|stepped on|tapped)|on touch"), When.Touched, About.Nobody),
        (R(@"(when|whenever|if|as soon as) (i|we|you) (say|tell|ask|clap|whistle|call|shout|snap|order|want|wave)[a-z ]*?|on command|when told|at my command"), When.Told, About.Maker),
        (R(@"(when|whenever|if|as soon as) (i|we|you)( am| are| get| come| go| walk| are standing)?( near| nearby| close| closer| past| by| approach| around| next to| up)+( to)?( it| him| her)?"), When.Near, About.Maker),
        (R(@"(when|whenever|if|as soon as) (the |a |any )?(monsters?|giants?|enemy|enemies|kaiju|beasts?|bad guys?) (come|comes|get|gets|is|are|appear|appears|approach|approaches|show up|shows up)( near| close| around| closer| by| here)*( to me| to it)?"), When.Near, About.Foe),
        (R(@"(when|whenever|if|as soon as) (somebody|someone|anyone|anybody|people|you) (come|comes|get|gets|walk|walks|is|are|approach|approaches|pass|passes)( near| close| past| by| closer)*( it)?"), When.Near, About.Other),
        (R(@"(when|whenever|if) (it is |it's |it gets |it was )?(hurt|damaged|attacked|broken|angry|scared)"), When.Hurt, About.Nobody),
        (R(@"(only )?(at|by|during the|in the) (night|dark|night time|nighttime)|when (it is |it's |it gets )?(dark|night)|after dark"), When.Night, About.Nobody),
        (R(@"(only )?(by|during the|in the) (day|daytime|sun|sunshine)|when (it is |it's |the )?(sunny|day|light|sun shines)"), When.Day, About.Nobody),
        (R(@"when (it is |it's |it gets )?(wet|in water|in the water|raining|it rains)|when it rains|in the rain|under ?water|in the water"), When.Wet, About.Nobody),
        (R(@"(every )?now and then|sometimes|from time to time|once in a while|every (now and again|few seconds|minute|hour|so often)|occasionally|randomly|at random"), When.Now_and_then, About.Nobody),
        (R(@"just once|only once|one time"), When.Once, About.Nobody), (R(@"all the time|always|non ?stop|forever|constantly|all day( long)?|without stopping|day and night|again and again|over and over( again)?"), When.Always, About.Nobody),
    };
    static Regex R(string s) => new(" (" + s + ")(?= )", RegexOptions.CultureInvariant);
    /// <summary>How: so many times as fast, as large, and a mood that goes with it.</summary>
    static readonly Dictionary<string, (float Fast, float Large)> hows = new()
    {
        ["slowly"] = (0.5f, 1), ["slow"] = (0.5f, 1), ["lazily"] = (0.5f, 0.7f), ["calmly"] = (0.6f, 0.7f), ["gracefully"] = (0.7f, 1.1f), ["elegantly"] = (0.7f, 1), ["fast"] = (1.6f, 1), ["quickly"] = (1.6f, 1), ["rapidly"] = (1.8f, 1), ["wildly"] = (1.6f, 1.6f), ["madly"] = (1.7f, 1.6f), ["crazily"] = (1.7f, 1.6f), ["crazy"] = (1.7f, 1.6f), ["frantically"] = (2, 1.3f), ["furiously"] = (1.8f, 1.4f), ["energetically"] = (1.4f, 1.3f), ["gently"] = (0.7f, 0.6f), ["softly"] = (0.8f, 0.6f), ["quietly"] = (0.9f, 0.5f), ["silently"] = (0.9f, 0.4f), ["loudly"] = (1.1f, 1.6f), ["loud"] = (1.1f, 1.6f), ["badly"] = (1.3f, 0.7f), ["terribly"] = (1.4f, 0.8f), ["awkwardly"] = (0.8f, 0.7f), ["clumsily"] = (0.8f, 1.2f), ["beautifully"] = (0.9f, 1.1f), ["perfectly"] = (1, 1.1f), ["happily"] = (1.3f, 1.2f), ["joyfully"] = (1.3f, 1.3f), ["sadly"] = (0.6f, 0.6f), ["nervously"] = (1.8f, 0.5f), ["angrily"] = (1.5f, 1.4f), ["high"] = (1, 1.6f), ["higher"] = (1, 1.8f), ["a lot"] = (1.3f, 1.3f), ["a little"] = (0.8f, 0.5f), ["hard"] = (1.2f, 1.5f)
    };
    static readonly HashSet<string> helps = new() { "can", "could", "will", "would", "should", "must", "likes", "loves", "wants", "tries", "keeps", "starts", "begins", "to", "always", "also", "just", "only", "really", "is", "are", "does", "do", "be", "able", "constantly", "likes", "enjoys", "on", "knows", "how", "it", "then", "they", "he", "she", "never", "able", "trying", "busy", "s", "goes", "gets", "has", "learned", "learnt", "trained", "able" };
    static readonly HashSet<string> tails = new() { "around", "about", "away", "off", "up", "down", "out", "at", "to", "from", "after", "with", "for", "on", "in", "over", "into", "of", "the", "a", "an", "its", "his", "her", "my", "their", "some", "all", "through", "along", "behind", "past", "own", "very", "so", "really", "everywhere", "here", "there", "back", "by", "itself", "himself", "herself", "against", "near", "towards", "toward", "next", "like", "every", "each", "any" };

    /// <summary>The verb at the head of these words, in any of its forms, by the table or by its kin; how many words it took.</summary>
    static bool Verb(List<string> w, int at, out Deed deed, out int took, out string by)
    {
        by = null; for (int n = Math.Min(3, w.Count - at); n > 0; n--) { string rest = n > 1 ? " " + string.Join(' ', w.GetRange(at + 1, n - 1)) : ""; foreach (string stem in Stems(w[at])) { if (Verbs.All.TryGetValue(stem + rest, out deed)) { took = n; return true; } if (kin.TryGetValue(stem + rest, out by) && Verbs.All.TryGetValue(by, out deed)) { took = n; return true; } } } if (at + 2 < w.Count) foreach (string stem in Stems(w[at])) if (Verbs.All.TryGetValue(stem + " " + w[at + 2], out deed)) { took = 3; return true; } /* lays golden eggs */ deed = null; took = 0; return false;
    }
    static IEnumerable<string> Stems(string w)
    {
        yield return w; if (odd.TryGetValue(w, out string o)) yield return o; foreach (string end in new[] { "ing", "es", "ed", "er", "s", "d" }) if (w.Length > end.Length + 2 && w.EndsWith(end, StringComparison.Ordinal)) { string b = w[..^end.Length]; yield return b; yield return b + "e"; if (b[^1] == b[^2]) yield return b[..^1]; if (b[^1] == 'i') yield return b[..^1] + "y"; }
    }
    static readonly Dictionary<string, string> odd = new() { ["ran"] = "run", ["flew"] = "fly", ["sang"] = "sing", ["swam"] = "swim", ["ate"] = "eat", ["threw"] = "throw", ["lying"] = "lie", ["dying"] = "die" };
    /// <summary>"Dancing", "breakdancing", "mouse-chasing": one word before the thing. Only forms in -ing, or a word of the table itself.</summary>
    internal static bool Word(string q, Func<string, string> thing, out Deed deed) { deed = null; int cut = q.LastIndexOf('-'); string head = cut > 0 ? q[..cut] : null, tail = cut > 0 ? q[(cut + 1)..] : q; if (!tail.EndsWith("ing", StringComparison.Ordinal)) return false; if (!Verb(new List<string> { tail }, 0, out deed, out _, out _)) return false; if (head != null) { if (head is "fire" or "ice" or "water" or "bubble") deed = deed with { Object = head == "bubble" ? "bubbles" : head }; else if (head is "monster" or "giant") deed = deed with { About = About.Foe }; else if (thing(head) is { } t) deed = deed with { About = About.Kind, Object = t }; } return true; }

    /// <summary>Takes out of the text what stands behind the thing and tells it to do something. What it cannot read stays, so that it is said.</summary>
    /// <param name="thing">the recipe of a name, or null</param> <param name="known">is there a name that ends here: "a dog" chasing ...</param>
    internal static string Deeds(string text, Func<string, bool> doing, List<Deed> to, List<string> words, Func<string, string> thing, Func<string, bool> known)
    {
        bool Does(string q) => doing(q); if (text.Length > 300) return text; int from = -1, start = 0; foreach (string s in new[] { " that ", " which ", " who ", " trained to ", " made to ", " programmed to ", " under orders to ", " taught to ", " able to ", " designed to ", " built to ", " always ", " whose job is to ", " and it " }) { int i = text.IndexOf(s, StringComparison.Ordinal); if (i > 0 && (from < 0 || i < from)) { from = i; start = i + s.Length; if (s.EndsWith(" to ") && s is not " able to ") words.Add("as-tame"); } }
        if (from < 0) foreach (Match m in Regex.Matches(text, @" and (?=([a-z]+s) )")) if (Verb(new List<string> { m.Groups[1].Value }, 0, out _, out _, out _) && !known(m.Groups[1].Value)) { from = m.Index; start = m.Index + m.Length; break; }
        /* "a dog chasing a cat", "a chair on fire running around": the first -ing behind a name */
        var w = new List<string>(text.Split(' ', StringSplitOptions.RemoveEmptyEntries)); int pos = 0; string left = ""; for (int i = 0; i < w.Count; i++) { if (i > 0 && w[i].Length > 4 && (w[i].EndsWith("ing", StringComparison.Ordinal)) && (from < 0 || pos < from) && known(left) && !known(left + " " + w[i]) && !(i + 1 < w.Count && known(w[i] + " " + w[i + 1]) && thing(w[i] + " " + w[i + 1]) != null) && Verb(w, i, out _, out _, out _)) { from = pos; start = pos + 1; break; } left = left == "" ? w[i] : left + " " + w[i]; pos += w[i].Length + 1; }
        if (from < 0) { /* only a when or a how behind an adjective: "a dancing dog at night" */ return text; }
        string main = text[..from] + " ", said = " " + text[start..].Trim() + " "; var keep = new List<string>(); int had = to.Count; When? all = null; foreach (string raw in Regex.Split(said, @" (?:and then|and also|and that|and who|and which|and it|and|then|but|,|while) ")) { string piece = " " + raw.Trim() + " "; if (piece == "  ") continue; if (!Piece(piece, to, words, thing, Does, ref all)) keep.Add(raw.Trim()); }
        if (all is { } late) for (int i = had; i < to.Count - 1; i++) if (to[i].When == When.Always) to[i] = to[i] with { When = late };
        if (to.Count == had && words.Count == 0 && keep.Count > 0) return text; return main + (keep.Count > 0 ? "that " + string.Join(" and ", keep) + " " : "");
    }
    static bool Piece(string s, List<Deed> to, List<string> words, Func<string, string> thing, Func<string, bool> doing, ref When? all)
    {
        When? when = null; About near = About.Nobody; int until = s.IndexOf(" until ", StringComparison.Ordinal); if (until > 0) s = s[..until] + " "; foreach (var (said, t, who) in whens) { var m = said.Match(s); if (!m.Success) continue; when = t; near = who; s = s.Remove(m.Index, m.Length); break; }
        float fast = 1, large = 1; foreach (string two in new[] { "a lot", "a little" }) if (s.Contains(" " + two + " ")) { var h = hows[two]; fast *= h.Fast; large *= h.Large; s = s.Replace(" " + two + " ", " "); } var w = new List<string>(s.Split(' ', StringSplitOptions.RemoveEmptyEntries)); for (int i = w.Count - 1; i >= 0; i--) if (hows.TryGetValue(w[i], out var h)) { fast *= h.Fast; large *= h.Large; w.RemoveAt(i); }
        if (w.Count == 0) { if (when != null && to.Count > 0) { to[^1] = to[^1] with { When = when.Value }; return true; } return false; }
        bool not = false, isa = false; int at = 0; while (at < w.Count - 1 && (helps.Contains(w[at]) || w[at] is "not" or "doesn't" or "don't" or "won't" or "can't" or "cannot")) { not |= w[at] is "not" or "never" or "doesn't" or "don't" or "won't" or "can't" or "cannot"; isa |= w[at] is "is" or "are"; at++; }
        if (!Verb(w, at, out var deed, out int took, out _)) { if (isa && w.Count - at <= 2) { words.Add(string.Join(" ", w.GetRange(at, w.Count - at))); return true; } return false; }
        if (not) { /* what does not do a thing does nothing we could show */ return true; }
        About about = deed.About; string what = deed.Object; var rest = w.GetRange(at + took, w.Count - at - took); bool self = rest.Contains("itself"), after = rest.Exists(static q => q is "after" or "behind" or "with" or "to" or "towards" or "toward" or "beside"), away = rest.Contains("away"), sky = deed.About == About.Sky; if (rest.Contains("tail") || rest.Contains("itself")) about = About.Itself; rest.RemoveAll(static q => q is "itself" or "himself" or "herself"); if (rest.Exists(static q => q is "me" or "i" or "us") || rest.Count > 0 && rest[^1] == "you") about = About.Maker; else if (rest.Exists(static q => q is "monster" or "monsters" or "giant" or "giants" or "enemy" or "enemies" or "kaiju" or "beast" or "beasts")) about = About.Foe; else if (rest.Exists(static q => q is "everyone" or "everybody" or "anyone" or "anybody" or "people" or "someone" or "strangers" or "everything" or "anything" or "things" or "others")) about = About.Other; else if (rest.Contains("ground") || rest.Contains("floor") || rest.Contains("street")) about = About.Ground; else if (rest.Contains("sky") || rest.Contains("air")) about = About.Sky; else if (rest.Contains("water") && deed.Object == null || rest.Contains("sea")) about = About.Water;
        else { while (rest.Count > 0 && tails.Contains(rest[0])) rest.RemoveAt(0); while (rest.Count > 0 && tails.Contains(rest[^1])) rest.RemoveAt(rest.Count - 1); if (rest.Count > 0) { string q = string.Join(' ', rest); if (what == null || deed.Verb is Making.Verb.Drop or Making.Verb.Give or Making.Verb.Eat or Making.Verb.Pour or Making.Verb.Blow) { if (q is "fire" or "flames" or "ice" or "smoke" or "bubbles" or "money" or "light" or "confetti" or "honey") what = q == "flames" ? "fire" : q; else if (thing(q) is { } name) { what = name; if (deed.Verb is not (Making.Verb.Drop or Making.Verb.Give or Making.Verb.Pour or Making.Verb.Blow or Making.Verb.Build or Making.Verb.Become or Making.Verb.Move)) about = About.Kind; } } } }
        if (deed.Verb == Making.Verb.Go && about == About.Maker) deed = deed with { Verb = away ? Making.Verb.Flee : after ? Making.Verb.Follow : Making.Verb.Go }; if (when is null or When.Always) { if (sky) words.Add("floating"); else foreach (string stem in Stems(w[at])) { string t = null; foreach (string f in new[] { stem + "ing", stem + stem[^1] + "ing", stem.EndsWith('e') ? stem[..^1] + "ing" : stem }) if (doing(f)) t = f; if (t != null) { words.Add(t); break; } } }
        if (self && deed.Verb == Making.Verb.Go) words.Add("as-free"); if (near != About.Nobody && about == About.Nobody) about = near; if (when != null) all = when; to.Add(deed with { About = about, Object = what, When = when ?? deed.When, Moves = fast != 1 || large != 1 ? deed.Moves.By(fast, large) : deed.Moves, Much = deed.Much * large }); return true;
    }
}
