using System;
using System.Collections.Generic;

namespace Making;

/// <summary>A small grammar of English wishes. It only cuts: here is the thing with what belongs to it, there are the clauses, each with whom it speaks of and its condition behind it. What a clause means is Told's business. Noun phrases, verbs that agree with their noun, "and" between two of a kind: no list of sentences.</summary>
static class Grammar
{
    internal sealed record Clause(/* null: the thing itself */ string Subject, string Said);
    /// <param name="Beside">what stands by, near, under it: things of their own</param>
    internal sealed record Cut(string Main, List<Clause> Clauses, List<string> Beside, bool Aloft);
    [Flags] enum Is { None = 0, Noun = 1, Verb = 2, Adjective = 4, Adverb = 8, Det = 16, Number = 32, Pronoun = 64, Prep = 128, Joint = 256, Rel = 512, Sub = 1024, Aux = 2048, Particle = 4096, Whole = 8192 /* everyone, people as a pronoun */ }
    static readonly Dictionary<string, Is> speech = new(StringComparer.Ordinal); static readonly Dictionary<string, Is> closed = new(StringComparer.Ordinal);
    internal static void Add(string kinds, string word) { Is k = 0; foreach (char c in kinds) k |= c switch { 'n' => Is.Noun, 'v' => Is.Verb, 'a' => Is.Adjective, _ => Is.Adverb }; speech[word] = k; if (kinds[0] == 'v') verbs.Add(word); }
    static readonly HashSet<string> verbs = new(StringComparer.Ordinal);
    static Grammar()
    {
        void C(Is k, string s) { foreach (string w in s.Split(' ')) closed[w] = closed.GetValueOrDefault(w) | k; }
        C(Is.Det, "a an the my your his her its their our some any every each all both no another this these those other whatever whichever"); C(Is.Number, "one two three four five six seven eight nine ten eleven twelve twenty hundred thousand dozen couple few several many lots loads"); C(Is.Pronoun, "it them him her me you i we us he she they itself himself herself themselves myself something anything everything nothing"); C(Is.Pronoun | Is.Whole, "everyone everybody anyone anybody someone somebody nobody people");
        C(Is.Prep, "wearing on in at to from with by of for into onto over under behind beside near between through across against around round above below inside outside past along towards toward after before without like as off up down next during about among beyond except instead than"); C(Is.Particle, "up down out off away back around over along together apart in on by about round open shut"); C(Is.Joint, "and or but then , plus also"); C(Is.Rel, "that who which where whose"); C(Is.Sub, "when whenever wherever if while until unless because once so whilst till"); C(Is.Aux, "is are was were be been being am has have had do does did can could will would should must may might to doesn't don't won't can't isn't aren't cannot never not");
        C(Is.Adverb, "very really so too also always never just only again quite super even still almost ever twice sometimes slowly fast here there home everywhere forever then first already instead else once later soon today tonight now yet");
    }
    readonly record struct Word(string W, Is K, /* verb in the third person, -ing, past */ bool Third, bool Ing, bool Past, bool Plural);
    static Word Lex(string w)
    {
        if (closed.TryGetValue(w, out var c)) return new(w, c, false, w is "being", false, w is "people" or "they" or "we" or "these" or "those"); if (int.TryParse(w, out _)) return new(w, Is.Number, false, false, false, true); if (w.Length > 0 && w[0] == '~' || w.EndsWith("'s")) return new(w, Is.Adjective, false, false, false, false); Is k = 0; bool third = false, ing = false, past = false, plural = false;
        if (speech.TryGetValue(w, out var s)) k |= s; if (Words.Adjective(w) && !Words.Colour(w) || Words.Colour(w)) k |= Is.Adjective; string one = Words.Single(w); if (Words.Name(w) || Words.Name(one) || Words.Akin(one)) { k |= Is.Noun; } if (w.EndsWith('s') && !w.EndsWith("ss") && one != w) { plural = true; if (speech.TryGetValue(one, out var o)) k |= o & Is.Noun; }
        if (w.EndsWith('s') && !w.EndsWith("ss")) { foreach (string b in Told.Roots(w)) if (Told.Known(b) || verbs.Contains(b) || speech.TryGetValue(b, out var bv) && (bv & Is.Verb) != 0) { third = true; k |= Is.Verb; break; } }
        if (w.EndsWith("ing") && w.Length > 4) { foreach (string b in Told.Roots(w)) if (Told.Known(b) || speech.TryGetValue(b, out var bv) && (bv & Is.Verb) != 0) { ing = true; k |= Is.Verb; break; } }
        if (w.EndsWith("ed") && w.Length > 3) { past = true; k |= Is.Verb | Is.Adjective; } if (!third && !ing && !past && Told.Known(w)) k |= Is.Verb; if (w.EndsWith("ly") && w.Length > 4 && (k & Is.Adjective) == 0) k |= Is.Adverb; if (k == 0) k = Is.Noun; return new(w, k, third, ing, past, plural || w is "children" or "men" or "women" or "sheep" or "fish" or "mice" or "geese");
    }
    /// <summary>Is this word here a verb that goes with what stands before it? "The cat sits on", "birds sit", but "cat toys".</summary>
    static bool Verbal(List<Word> t, int i, bool plural, bool hard)
    {
        var w = t[i]; if ((w.K & Is.Verb) == 0 || (w.K & (Is.Det | Is.Pronoun | Is.Joint)) != 0) return false; bool agrees = plural ? !w.Third && !w.Ing && !w.Past : w.Third; if (!agrees) return false; bool noun = (w.K & Is.Noun) != 0; if (!noun) return true; if (i + 1 >= t.Count) return hard || verbs.Contains(w.W) || Told.Roots(w.W).Exists(verbs.Contains);
        var n = t[i + 1]; if (Words.Name(w.W + " " + n.W)) return false; bool opens = (n.K & (Is.Det | Is.Pronoun | Is.Number | Is.Particle | Is.Sub | Is.Adverb)) != 0 || (n.K & Is.Prep) != 0 && n.W is not ("of" or "with"); if (opens) return true; if ((n.K & Is.Joint) != 0) return hard || Told.Roots(w.W).Exists(verbs.Contains); return hard && (n.K & (Is.Noun | Is.Adjective)) != 0;
    }
    /// <summary>A noun phrase from i on; gives where it ends, or i when there is none. "A big friendly giant tortoise", "a cup of tea", "his old boots".</summary>
    static int Phrase(List<Word> t, int i, out bool plural, bool subject = false)
    {
        plural = false; int from = i, last = -1; if (i < t.Count && (t[i].K & Is.Pronoun) != 0) { plural = t[i].W is "they" or "we" or "i" or "you" or "people" or "them"; return i + 1; } bool det = false; bool many = false; while (i < t.Count && (t[i].K & (Is.Det | Is.Number)) != 0) { det = true; many |= (t[i].K & Is.Number) != 0 && t[i].W != "one" || t[i].W is "some" or "many" or "all" or "these" or "those" or "both"; i++; if (i < t.Count && t[i].W == "of" && many) i++; }
        for (; i < t.Count;)
        {
            int n = Math.Min(4, t.Count - i); string whole = null; for (; n > 1; n--) { string q = t[i].W; for (int k = 1; k < n; k++) q += " " + t[i + k].W; if (Words.Name(q) || Words.Name(Words.Single(q))) { whole = q; break; } int cut = q.LastIndexOf(' '); string p = q[..(cut + 1)] + Words.Single(q[(cut + 1)..]); if (p != q && Words.Name(p)) { whole = q; break; } } if (whole != null && !(last >= 0 && t[i].Ing && Words.Goes(t[last].W)) && !(last >= 0 && Verbal(t, i, t[last].Plural || many, false))) { last = i + n - 1; i += n; continue; }
            var w = t[i]; bool next = i + 1 < t.Count && (t[i + 1].K & (Is.Noun | Is.Adjective)) != 0 && (t[i + 1].K & (Is.Prep | Is.Det | Is.Joint | Is.Sub | Is.Rel | Is.Aux | Is.Pronoun)) == 0; if ((w.K & (Is.Prep | Is.Joint | Is.Sub | Is.Rel | Is.Pronoun | Is.Aux | Is.Det)) != 0) { if (w.W is "and" or "," && last < 0 && i > from && i + 1 < t.Count && (t[i + 1].K & Is.Adjective) != 0 && (t[i - 1].K & Is.Adjective) != 0) { i++; continue; } if ((w.K & Is.Adverb) != 0 && next && last < 0) { i++; continue; } break; }
            if (last >= 0 && Verbal(t, i, t[last].Plural || many, false)) break; if (last >= 0 && (w.Ing || w.Past) && !Words.Name(w.W)) break; if ((w.K & Is.Adverb) != 0 && (w.K & Is.Noun) == 0) { if (!next) break; i++; continue; } if ((w.Ing || w.Past) && !next && !Words.Name(w.W)) break;
            if ((w.K & Is.Noun) != 0 || det && last < 0 && !next && w.Third) { if (last >= 0 && !Words.Name(w.W) && !Words.Name(Words.Single(w.W)) && !Words.Akin(Words.Single(w.W)) && (w.K & Is.Adjective) != 0) break; last = i; i++; continue; } if ((w.K & Is.Adjective) != 0) { if (last >= 0) break; i++; continue; } if (last < 0 && next && det) { i++; continue; } break;
        }
        if (last < 0) return i > from && (det || i > from) && (t[i - 1].K & (Is.Adjective | Is.Number)) != 0 && !subject ? i : from; plural = (t[last].Plural || many) && t[from].W is not ("a" or "an" or "one" or "every" or "each" or "this"); i = last + 1; if (i + 1 < t.Count && t[i].W == "of") { int j = Phrase(t, i + 1, out _); if (j > i + 1) i = j; } return i;
    }
    static bool Subject(List<Word> t, int i, out int verb, out bool plural) { verb = Phrase(t, i, out plural, true); if (verb <= i) return false; if (verb + 1 < t.Count && t[verb].W is "with" or "in" or "on" or "of" && Phrase(t, verb + 1, out _) is var past && past > verb + 1 && past < t.Count && ((t[past].K & Is.Aux) != 0 || Verbal(t, past, plural, false))) verb = past; int v = verb; while (v < t.Count && (t[v].K & Is.Adverb) != 0 && (t[v].K & Is.Aux) == 0 && t[v].W is not "so") v++; if (v >= t.Count) return false; if ((t[v].K & Is.Aux) != 0 && t[v].W != "to") { verb = v; return true; } if (Verbal(t, v, plural, (t[i].K & Is.Pronoun) != 0) || (t[i].K & Is.Pronoun) != 0 && (t[v].K & Is.Verb) != 0) { verb = v; return true; } return false; }
    static readonly HashSet<string> same = new() { "it", "he", "she", "they" };

    /// <summary>One clause from its verb on: where it ends. Joints inside a list of objects do not end it.</summary>
    static int End(List<Word> t, int i, bool plural, List<(int From, int To)> cues)
    {
        while (i < t.Count && (t[i].K & (Is.Aux | Is.Adverb)) != 0) i++; if (i < t.Count) i++; int first = i - 1; bool heavy = false; while (i < t.Count)
        {
            var w = t[i]; if ((w.K & Is.Sub) != 0 && w.W is not ("so" or "because") || w.W is "every" or "each" && i + 1 < t.Count && t[i + 1].W == "time" || w.W == "as" && i + 2 < t.Count && t[i + 1].W is "soon" or "long" && t[i + 2].W == "as" || w.W is "after" or "before" && Subject(t, i + 1, out _, out _))
            {   /* a condition: its own subject and verb, up to the next joint, or to the pronoun with which the sentence goes on */
                int from = i; i += w.W is "every" or "each" ? 2 : w.W == "as" ? 3 : 1; if (Subject(t, i, out int v, out bool p)) { i = v; while (i < t.Count && (t[i].K & (Is.Aux | Is.Adverb)) != 0) i++; i = Math.Min(t.Count, i + 1); while (i < t.Count && (t[i].K & Is.Joint) == 0 && (t[i].K & Is.Sub) == 0) { if (Subject(t, i, out _, out _) && i > v + 0) break; int j = Phrase(t, i, out _); i = j > i ? j : i + 1; } } else while (i < t.Count && (t[i].K & Is.Joint) == 0 && !(same.Contains(t[i].W) && Subject(t, i, out _, out _))) i++;
                cues.Add((from, i)); heavy = true; if (i < t.Count && (same.Contains(t[i].W) || (t[i].K & Is.Joint) == 0) && Subject(t, i, out _, out _)) return i; continue;
            }
            if ((w.K & Is.Rel) != 0) { i = End(t, i + 1, false, new()); continue; }   /* about the object: it stays with it */
            if ((w.K & Is.Joint) != 0) { int k = i; while (k < t.Count && (t[k].K & (Is.Joint)) != 0 || k < t.Count && t[k].K == Is.Adverb && k > i) k++; if (k >= t.Count) return i; if ((t[k].K & Is.Sub) != 0) return i; if (Starts(t, k, plural)) return i; if (Subject(t, k, out _, out _)) return i; int j = Phrase(t, k, out _); if (heavy) return i; i = j > k ? j : k + 1; continue; }
            if (i > first + 1 && (w.K & Is.Verb) != 0 && w.Third && !plural && (w.K & Is.Noun) == 0 && (t[i - 1].K & Is.Det) == 0 && ((t[i - 1].K & Is.Prep) == 0 || t[i - 1].W is "past" or "by" or "up" or "down" or "around" or "along" or "off" or "round")) return i; if (w.Ing && (t[i - 1].K & (Is.Noun)) != 0 && !Words.Name(w.W) && (t[i - 1].K & Is.Verb) == 0) return i;   /* "comes past picks up", "marches down the street playing" */
            { int j = Phrase(t, i, out _); if (j > i) { if ((t[j - 1].K & Is.Noun) != 0 && j < t.Count && Verbal(t, j, plural, false) && (t[j].K & Is.Noun) == 0) return j; i = j; } else i++; }
        }
        return i;
    }
    /// <summary>Does another verb of the same thing begin here?</summary>
    static bool Starts(List<Word> t, int i, bool plural)
    {
        while (i < t.Count && (t[i].K & Is.Adverb) != 0 && (t[i].K & Is.Verb) == 0) i++; if (i >= t.Count) return false; var w = t[i]; if ((w.K & Is.Aux) != 0 && w.W != "to") return true; if ((w.K & Is.Verb) == 0 || (w.K & (Is.Det | Is.Pronoun | Is.Prep)) != 0) return false; if (w.Ing) return !Words.Name(w.W); bool fits = plural ? !w.Third : w.Third || !w.Plural && !w.Past && (w.K & Is.Noun) == 0; return fits && Verbal(t, i, plural || !w.Third, true);
    }

    /// <summary>Several actors in one wish: "a dog chasing a cat and a mouse riding a horse", "two cats playing cards while a dog watches", "a baker throws bread to a duck and the duck dances". Each with what it does, to be read by itself; null: only one. What the later ones say of an earlier one ("the duck") is put together again by who it is (Words.Join).</summary>
    internal static List<string> Actors(string text)
    {
        var w = text.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (w.Length < 6 || w.Length > 60) return null; var t = new List<Word>(w.Length); foreach (string q in w) t.Add(Lex(q)); string Say(int a, int b) { string s = ""; for (int i = a; i < b; i++) s += (s == "" ? "" : " ") + t[i].W; return s; }
        int first = Phrase(t, 0, out bool plural, true); if (first == 0 || first >= t.Count - 2 || !Words.Ends(Say(0, first)) || (t[0].K & Is.Pronoun) != 0) return null; string head = t[first - 1].W; bool Acts(int i, bool many) => i < t.Count && (t[i].Ing && !Words.Name(t[i].W) && Told.Known(t[i].W) || (t[i].K & (Is.Prep | Is.Det | Is.Pronoun | Is.Joint | Is.Sub | Is.Rel)) == 0 && Told.Known(t[i].W) && (many ? !t[i].Third && !t[i].Ing && (t[i].K & Is.Verb) != 0 : t[i].Third && t[i].W.EndsWith('s')));
        bool Sits(int i) => i < t.Count && t[i].W is "on" or "wearing"; List<string> parts = null; int from = 0; string pre = ""; bool acts = Acts(first, plural) || (t[first].K & Is.Rel) != 0, sits = Sits(first);
        void Cut(int to, int next, string lead) { parts ??= new(); string q = pre + Say(from, to); if (parts.Count > 0) q = back.Replace(" " + q + " ", " on the " + head + " ").Trim(); parts.Add(q); from = next; pre = lead; }
        for (int i = first + 1; i < t.Count - 1; i++)
        {
            bool rel = (t[i].K & Is.Rel) != 0 && t[i].W is "that" or "who" or "which"; if (rel)
            {   /* about the one spoken of last: "a gorilla who catches them" */
                int k = i - 1; while (k > from && (t[k - 1].K & Is.Det) == 0 && (t[k - 1].K & (Is.Prep | Is.Joint | Is.Rel)) == 0 && !t[k - 1].Ing && !(t[k - 1].Third && Told.Known(t[k - 1].W))) k--; if (k > from && (t[k - 1].K & Is.Det) != 0) k--; if (k <= from + 1 || (t[k].K & Is.Det) == 0 || t[k - 1].W is "with" or "of" or "like" or "as" or "than" or "in" || k == from || Phrase(t, k, out bool many) != i || !Words.Ends(Say(k, i)) || !Acts(i + 1, many)) continue; if (parts == null && !acts || !Words.Goes(Words.Single(t[i - 1].W)) && Words.Goes(Words.Single(head)) && (t[k - 1].K & Is.Joint) == 0) continue; /* a tortoise carrying a tray that walks: the tortoise walks */ Cut((t[k - 1].K & Is.Joint) != 0 ? k - 1 : i, i, Say(k, i) + " "); continue;
            }
            bool joint = t[i].W is "and" or "while" or "whilst" or "but"; if (!joint) continue; int n = i + 1; int e = Phrase(t, n, out bool several); if (e <= n || !Words.Ends(Say(n, e)) || (t[n].K & Is.Pronoun) != 0 || same.Contains(t[n].W) || t[n].W is "i" or "you" or "we" or "everyone" or "everybody" or "people" or "someone" || (t[n].K & (Is.Det | Is.Whole)) == 0 && !several && t[n].W is not ("his" or "her" or "its")) continue;
            bool verb = Acts(e, several); if (!(verb && (acts || t[i].W != "and") || sits && Sits(e))) continue; Cut(t[i - 1].W == "," ? i - 1 : i, n, ""); if (verb && !t[e].Ing) { pre = Say(n, e) + " that "; from = e; } i = e;
        }
        if (parts == null) return null; Cut(t.Count, t.Count, ""); return parts.Count > Limits.Kinds ? null : parts;
    }
    static readonly System.Text.RegularExpressions.Regex back = Rx.Of(" on (?:its|his|her|their) (?:back|head|shoulders?|belly|nose|tail) ", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Null: no thing at the head, or nothing that this grammar can cut.</summary>
    internal static Cut Read(string text)
    {
        var w = text.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (w.Length < 3 || w.Length > 70) return null; var t = new List<Word>(w.Length); foreach (string q in w) t.Add(Lex(q)); string Say(int a, int b) { string s = ""; for (int i = a; i < b; i++) s += (s == "" ? "" : " ") + t[i].W; return s; }
        string lead = null, front = ""; while (t.Count > 0 && t[0].W[0] == '~') { front += t[0].W + " "; t.RemoveAt(0); } if (t.Count > 2 && (t[0].K & Is.Sub) != 0) { var c0 = new List<(int From, int To)>(); t.Insert(0, new("goes", Is.Verb, true, false, false, false)); End(t, 0, false, c0); t.RemoveAt(0); if (c0.Count == 0) return null; int stop = c0[0].To - 1; lead = Say(0, stop); while (stop < t.Count && (t[stop].K & Is.Joint) != 0) stop++; t.RemoveRange(0, stop); if (t.Count < 2) return null; }
        int at = Phrase(t, 0, out bool plural, true); if (at == 0 || !Words.Ends(Say(0, at)) || (t[0].K & Is.Pronoun) != 0) return null; string main = front + Say(0, at); var clauses = new List<Clause>(); var beside = new List<string>(); bool aloft = false; string part = null; bool parts = false; int guard = 0; string pending = lead; bool withs = false;
        while (at < t.Count && guard++ < 60)
        {
            var c = t[at]; string who = null; int verb = at; bool many = plural;
            if ((c.K & Is.Rel) != 0) { verb = at + 1; if (verb >= t.Count) break; if (part != null && parts && !plural && !t[verb].Third && (t[verb].K & Is.Aux) == 0 && (t[verb].K & Is.Verb) != 0 && t[at].W is "that" or "which" && t[at - 1].Plural) { who = "~" + part; many = true; } else if (!((t[verb].K & (Is.Verb | Is.Aux | Is.Adverb)) != 0 || t[verb].Third)) { if (Subject(t, verb, out int v0, out many)) { who = Say(verb, v0); if (same.Contains(who)) { who = null; many = plural; } verb = v0; } } }
            else if ((c.K & Is.Joint) != 0) { int k = at; while (k < t.Count && (t[k].K & Is.Joint) != 0) k++; if (k >= t.Count) break; if ((t[k].K & Is.Rel) != 0) { at = k; continue; } if ((clauses.Count > 0 || !withs) && Starts(t, k, plural) && !(clauses.Count == 0 && (t[k].K & Is.Noun) != 0 && Phrase(t, k, out _) > k + 1)) verb = k; else if (Subject(t, k, out int v, out many)) { who = same.Contains(t[k].W) ? null : Say(k, v); if (who == null) many = plural; verb = v; } else if ((t[k].K & Is.Sub) != 0) { at = k; continue; } else { int j = Phrase(t, k, out _); if (j <= k) j = k + 1; string more = Say(at, j); while (j < t.Count && (t[j].K & Is.Prep) != 0 && clauses.Count == 0 && !withs) { int e = Phrase(t, j + 1, out _); if (e <= j + 1) break; more += " " + Say(j, e); j = e; } if (clauses.Count == 0) main += " " + more; else clauses[^1] = clauses[^1] with { Said = clauses[^1].Said + " " + more }; at = j; continue; } }
            else if ((c.K & Is.Sub) != 0) { var cues = new List<(int, int)>(); int from = at; int e = End(t, at > 0 ? at - 1 : 0, plural, cues); if (cues.Count == 0) { at++; continue; } string cue = Say(cues[0].Item1, cues[0].Item2); at = cues[0].Item2; if (from > 0 && (t[from - 1].K & Is.Joint) != 0 && at < t.Count && (Subject(t, at, out _, out _) || Starts(t, at, plural) || (t[at].K & Is.Joint) != 0 && at + 1 < t.Count && Subject(t, at + 1, out _, out _))) { pending = cue; while (at < t.Count && (t[at].K & Is.Joint) != 0) at++; continue; } if (clauses.Count > 0) clauses[^1] = clauses[^1] with { Said = clauses[^1].Said + " " + cue }; else pending = cue; continue; }
            else if (at + 2 < t.Count && t[at + 1].W == "to" && (t[at + 2].K & Is.Verb) != 0 && c.W is "trained" or "taught" or "programmed" or "made" or "designed" or "built" or "able" or "ready" or "orders" or "told" or "supposed" or "meant") { if (c.W is "trained" or "taught" or "programmed" or "orders" or "told" && at < t.Count) front = "as-tame " + front; verb = at + 2; }
            else if (c.Past && at + 1 < t.Count && (t[at + 1].K & Is.Prep) != 0 && clauses.Count == 0) { int e = Phrase(t, at + 2, out _); if (e <= at + 2) e = Math.Min(t.Count, at + 2); main += " " + Say(at, e); at = e; continue; }   /* "pulled by two swans", "tied to a post" */
            else if (same.Contains(c.W) && Subject(t, at, out int vs, out _)) verb = vs;
            else if (c.Ing && !Words.Name(c.W) || (c.K & Is.Aux) != 0 && c.W != "to" || c.W == "to" && at + 1 < t.Count && (t[at + 1].K & Is.Verb) != 0 || Verbal(t, at, plural, clauses.Count > 0)) verb = c.W == "to" ? at + 1 : at;
            else if ((c.K & Is.Whole) != 0 || clauses.Count > 0 && Subject(t, at, out _, out _)) { if (!Subject(t, at, out int v, out many)) { at++; continue; } who = Say(at, v); verb = v; }
            else
            {   /* what belongs to the thing: "with a hat", "on a bike", "by a pond" */
                int j = at + 1; if (c.W is "with" or "wearing") withs = true; if (c.W == "as" && at + 3 < t.Count && t[at + 2].W == "as") { int e = Phrase(t, at + 3, out _); if (e > at + 3) { main += " " + Say(at, e); at = e; continue; } } if ((c.K & Is.Prep) != 0) { int e = Phrase(t, j, out _); if (e > j) j = e; } else { int e = Phrase(t, at, out _); if (e > at) j = e; } if (clauses.Count == 0) { string noun = Say(at + 1, j); if (c.W is "by" or "near" or "beside" or "behind" or "under" or "between" or "around" or "against" or "round" && Words.Ends(noun) || c.W is "at" or "in" or "inside" && Words.Ends(noun) && !Told.scenery.Contains(t[j - 1].W)) beside.Add(noun); else if (c.W == "for" && j > at + 1) { } else if (c.W is "in" or "over" or "above" && j > at + 1 && t[j - 1].W is "sky" or "air" or "clouds" or "space") aloft = true; else if ((c.K & Is.Prep) != 0 && c.W is not ("with" or "wearing" or "of" or "on" or "as" or "like" or "from") && Told.scenery.Contains(t[j - 1].W)) { } else { if (c.W is "with" or "wearing") { part = t[j - 1].W; parts = t[j - 1].Plural; } main += " " + Say(at, j); } } else clauses[^1] = clauses[^1] with { Said = clauses[^1].Said + " " + Say(at, j) }; at = j; continue;
            }
            var signs = new List<(int From, int To)>(); int end = Math.Max(verb + 1, End(t, verb, many, signs)); string said = "", when = ""; for (int i = verb; i < end; i++) { bool inside = false; foreach (var (a, b) in signs) inside |= i >= a && i < b; if (inside) when += " " + t[i].W; else said += (said == "" ? "" : " ") + t[i].W; } if (pending != null) { when += " " + pending; pending = null; } while (said.EndsWith(" ,") || said.EndsWith(" and")) said = said[..said.LastIndexOf(' ')]; clauses.Add(new(who, said + when)); at = end;
        }
        if (pending != null && clauses.Count > 0) clauses[^1] = clauses[^1] with { Said = clauses[^1].Said + " " + pending }; return new((front.StartsWith("as-tame") ? "as-tame " : "") + main.Replace(" under orders", ""), clauses, beside, aloft);
    }
}
