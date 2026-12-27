using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Making;

namespace Deepmaw.Core.Modes;
using Thing = Making.Thing;

/// <summary>One thing of a request. At: metres from the spot that was pointed at, +Z away from the maker. In: the number of the seat it is inside of or on top of, or -1; At is then in the numbers of that thing. Behind: whom it walks after, or -1.</summary>
public readonly record struct Seat(Phrase Said, Thing Thing, V At, float Turn, int In = -1, int Behind = -1, /* the number of its place there (Nature.Places), or -1: At counts */ int Place = -1);

/// <summary>EVERYTHING ONE REQUEST ASKS FOR: how many, in which order, what is inside of what, what ties whom. The words of each single thing are read by core/Make (Words, Party); here only what stands between things: "a row of", "a bus full of", "a rope between", "leading". What is too large for a street comes as large as it fits.</summary>
public sealed class Plan
{
    public Phrase First; public readonly List<Seat> Seats = new(); public string Note = ""; public Thing Thing => Seats.Count > 0 ? Seats[0].Thing : null; /// <summary>The first two seats are tied to each other by this; the thing is one metre long.</summary>
    public Thing Rope; /// <summary>It starts so many metres up in the air.</summary>
    public float High; /// <summary>It is to come down over the monster, large enough for it.</summary>
    public bool Over; public const int Most = Making.Limits.Things; /* what the phrase has cost so far */ float spent; readonly uint seed; public uint Seed => seed; Plan(uint s) => seed = s;

    float room = Maker.Largest; enum Order { Crowd, Row, Pile, Ring }
    static readonly Dictionary<string, (Order How, int Count)> groups = new(StringComparer.Ordinal)
    {
        ["row"] = (Order.Row, 6), ["line"] = (Order.Row, 6), ["queue"] = (Order.Row, 6), ["column"] = (Order.Row, 6), ["convoy"] = (Order.Row, 4), ["parade"] = (Order.Row, 6), ["string"] = (Order.Row, 6), ["fence"] = (Order.Row, 7), ["tower"] = (Order.Pile, 5), ["pile"] = (Order.Pile, 6), ["stack"] = (Order.Pile, 5), ["heap"] = (Order.Pile, 6), ["mountain"] = (Order.Pile, 9), ["circle"] = (Order.Ring, 7), ["ring"] = (Order.Ring, 7),
        ["band"] = (Order.Crowd, 5), ["gang"] = (Order.Crowd, 5), ["colony"] = (Order.Crowd, 8), ["army"] = (Order.Crowd, 9), ["fleet"] = (Order.Crowd, 5), ["flock"] = (Order.Crowd, 7), ["herd"] = (Order.Crowd, 6), ["pack"] = (Order.Crowd, 5), ["swarm"] = (Order.Crowd, 10), ["crowd"] = (Order.Crowd, 9), ["horde"] = (Order.Crowd, 9), ["group"] = (Order.Crowd, 5), ["bunch"] = (Order.Crowd, 5), ["family"] = (Order.Crowd, 4), ["team"] = (Order.Crowd, 5), ["squad"] = (Order.Crowd, 5), ["choir"] = (Order.Crowd, 6), ["orchestra"] = (Order.Crowd, 7), ["cloud"] = (Order.Crowd, 10), ["dozen"] = (Order.Crowd, 10), ["dozens"] = (Order.Crowd, 10), ["hundreds"] = (Order.Crowd, 10), ["thousands"] = (Order.Crowd, 10), ["lots"] = (Order.Crowd, 8), ["loads"] = (Order.Crowd, 8), ["tons"] = (Order.Crowd, 8),
    };
    /* never Compiled: the compiled form of "between" ran for ever on "the big red car" and filled the memory (.NET 10) */ static readonly RegexOptions quick = RegexOptions.CultureInvariant; static readonly Regex
        between = Rx.Of(@"^(?:an? |the )?((?:[\w-]+ ){0,2}?)(rope|chain|string|cable|wire|line|cord|tripwire)s? (?:(?:tied|stretched|strung|hung|hanging|tight|pulled tight) )?between (.+)$", quick), over = Rx.Of(@"^(.+?) (?:(?:that )?(?:falls|drops|falling|dropping|dropped|landing) )?(?:over|onto|on top of|around|on) (?:the |that |this )?(?:monster|beast|kaiju)(?:'s head)?$", quick),
        full = Rx.Of(@"^(.+?) (?:which is |that is )?(?:packed |filled |stuffed |loaded |crammed )?(?:full of|filled with|stuffed with|packed with|loaded with) (.+)$", quick), inside = Rx.Of(@"^(.+?) (?:locked |trapped |sitting |sleeping |stuck |caught |hiding |swimming )?(?:in|inside|inside of) (an?|the|its|their|his|her) (.+)$", quick), with = Rx.Of(@"^(.+?) with (.+?) (inside|in it|inside it|on top|on it|on its back|on top of it)$", quick),
        group = Rx.Of(@"^(?:an? |the |some |two |three )?((?:[\w-]+ )*?)(\w+) of ((?:[\w'-]+ ?)+.*)$", quick), suffix = Rx.Of(@"^(.+) (swarm|flock|herd|pack|band|gang|army|fleet|parade)$", quick), lined = Rx.Of(@" (?:driving |walking |marching |standing |flying |parked )?in (?:a|one|single) (?:single |straight |long |neat )?(line|row|circle|ring|file)$", quick), leads = Rx.Of(@"^(.+?) (?:leading|followed by|with|and) (?:her |his |its |their |a line of |a row of |some |the )*((?:[\w-]+ )*[\w-]+s|ducklings|chicks|puppies|kittens|children)$", quick), tail = Rx.Of(@" (?:down|along|across|through|on|in|over|up) the (?:street|road|pavement|sidewalk|city|town)$", quick);

    static readonly string[] counts = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" }; const string number = @"(\d+|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve)"; static int Number(string s) => int.TryParse(s, out int n) ? n : Math.Max(0, Array.IndexOf(counts, s));
    static readonly Regex forN = Rx.Of(@" for " + number + @"(?: people| persons| riders| of us| friends)?$", quick), seatsN = Rx.Of(@" with (?:a |only )?" + number + @"[ -](?:seats?|places|saddles)$", quick), seaterN = Rx.Of(@"\b" + number + @"[ -]?seater\b ?", quick), tandem = Rx.Of(@"\btandem\b ?(?:bike|bicycle)?", quick), nobody = Rx.Of(@"\b(?:driverless|self[- ]driving|autonomous|riderless|pilotless|unmanned)\b ?", quick), helm = Rx.Of(@"^(.+?) (?:with (.+?) (?:at the (?:wheel|helm|reins|controls)|driving(?: it)?|steering(?: it)?|as (?:the )?(?:driver|captain|pilot))|(?:driven|steered|ridden|flown|piloted) by (.+))$", quick);
    int seats; bool alone; string driver;
    /// <summary>What the words say about places: "for three", "with one seat", "driverless", "with a clown at the wheel". The rest is the thing itself.</summary>
    string Places(string q)
    {
        if (nobody.IsMatch(q)) { alone = true; q = nobody.Replace(q, ""); } if (helm.Match(q) is { Success: true } h) { driver = h.Groups[2].Success ? h.Groups[2].Value : h.Groups[3].Value; q = h.Groups[1].Value; } if (tandem.IsMatch(q)) { seats = 2; q = tandem.Replace(q, "bicycle"); }
        if (seaterN.Match(q) is { Success: true } s) { seats = Number(s.Groups[1].Value); q = s.Index + s.Length >= q.Length ? q[..s.Index] + "car" : seaterN.Replace(q, ""); } foreach (var r in new[] { seatsN, forN }) if (r.Match(q) is { Success: true } m) { seats = Number(m.Groups[1].Value); q = q[..m.Index]; } return q.Trim();
    }
    void Fit(Thing t) { if (seats > 0) { int room = Making.Nature.Of(t).Places.FindAll(static h => h.How is Grasp.Sit or Grasp.Enter).Count, most = Math.Max(room, Math.Min(seats, First?.Recipe is { } kind ? Making.Limits.MostSeats(kind) : t.Size.X < 1.1f ? Making.Limits.SeatsNarrow : Making.Limits.Seats)); if (seats > most) Note = $"{most} is all it can carry."; t.Seats = Math.Min(seats, most); } t.Driverless = alone; }
    /// <summary>They take their places on the first thing: the helm only if they were told to.</summary>
    void Aboard(Phrase b, int n, bool drives) { var t = Seats[0].Thing; var l = Making.Nature.Of(t).Places; for (int i = 0; i < l.Count && n > 0 && Seats.Count < Most + 2; i++) { if (l[i].How is Grasp.Take or Grasp.Hang && Seats.Count > 1 || l[i].How == Grasp.Take || l[i].Post == Post.Helm != drives || Seats.Exists(s => s.Place == i)) continue; var s = Make(ref b, MathF.Max(0.6f, 0.6f * t.Size.Length)); Seats.Add(new(b, s, l[i].At, 0, 0, -1, i)); n--; } }

    /// <summary>What the words become. No clock has a say in it (Rx): the same words, the same thing, on every computer.</summary>
    public static Plan Of(string text, uint seed, float beast = 2.2f) => Whole(Rx.Short(text), seed, beast);
    static Plan Whole(string text, uint seed, float beast)
    {
        var p = new Plan(seed); string raw = Making.Words.Joins(" " + Rx.Replace(text.Trim().ToLowerInvariant(), @"\s+", " ").TrimEnd('.', '!', '?') + " ").Trim(), q = p.Places(raw); if (q != raw || raw.Length != text.Trim().Length) text = q; p.Read(text, q, beast); if (p.Thing == null) return p; p.Fit(p.Thing); if (p.seats > 1 && p.Thing.Alive == null && Making.Nature.Of(p.Thing).Places.FindAll(static h => h.How is Grasp.Sit).Count is var had && p.First.Wish is { Stretch: null } w && p.seats > 2 && p.Thing.Size.X < 1.1f && p.Thing.Size.Z > 1) { /* a bike for three is longer than others */ var f = p.First with { Wish = w with { Stretch = new V(1, 1, 1 + 0.3f * (p.seats - 1)) } }; var t = p.Make(ref f); p.Fit(t); p.First = f; p.Seats[0] = p.Seats[0] with { Said = f, Thing = t }; }
        if (p.driver != null && Knows(p.driver, out var d)) p.Aboard(d with { Count = 1 }, 1, true); return p;
    }
    void Read(string text, string q, float beast)
    {
        var p = this; q = Rx.Replace(text.Trim().ToLowerInvariant(), @"\s+", " ").TrimEnd('.', '!', '?'); if (q.Length > 160) q = q[..160]; if (Making.Yourself.Asks(q) != null) { p.First = Maker.Meant(q); p.Note = p.First.Note; return; } /* nobody is changed by words */ string worn = Making.Yourself.Wings(q); if (worn != q) text = q = worn; if (!p.Tied(q) && !p.Above(q, beast) && !p.Bound(q) && !p.Hangs(q) && !p.Led(q) && !(lined.IsMatch(q) && p.Many(q)) && !p.Holds(q) && !p.Posed(q) && !p.Many(q)) p.Plain(Maker.Meant(text)); if (p.Note == "" && p.First?.Note is { } n) p.Note = n;
    }
    public static Plan Of(Phrase f, uint seed) { var p = new Plan(seed); p.Plain(f); p.Note = f.Note ?? ""; return p; }

    // ---------------------------------------------------------------- a thing as large as the street allows
    /* what stands beside it goes along ("a ship with a crane": the crane kept its 45 metres, and the ship was shrunk again and again down to nothing) */ static Phrase Sized(Phrase f, float k) => f with { Wish = (f.Wish ?? new Making.Wish()) with { Size = Math.Clamp((f.Wish?.Size ?? 1) * k, 0.002f, 1000), With = f.Wish?.With is { } w ? Sized(w, k) : null } };
    /// <summary>What is said without a size is large enough to be seen across a street: a pizza as wide as an arm is long, a brick a little larger than life. "Tiny" and "small" stay as they are.</summary>
    const float Seen = 0.75f, Sits = 2.1f; static float Larger(Phrase f, Thing t) { float l = t.Size.Length; /* a box, a tub, a basket with wheels is one to sit in, if nobody asked for a size */ if (l < Sits && t.Alive == null && f.Wish is { Wheels: true, Size: > 0.99f } && (t.Use & Use.Rolls) != 0 && (t.Use & Use.Holds) != 0) return Sits / MathF.Max(0.2f, l); if (l >= Seen || (f.Wish?.Size ?? 1) < 0.99f || l < 1e-3f) return 1; return MathF.Min(MathF.Min(3, Seen / l), MathF.Cbrt(MathF.Max(1, 4 / MathF.Max(0.01f, t.Weight)))); }
    Thing Make(ref Phrase f, float most = Maker.Largest) { var t = f.Make(seed + (uint)Seats.Count); if (Larger(f, t) is > 1.05f and var more) { f = Sized(f, more); t = f.Make(seed + (uint)Seats.Count); } for (int i = 0; i < 3 && t.Size.Length > most; i++) { f = Sized(f, 0.96f * most / t.Size.Length); t = f.Make(seed + (uint)Seats.Count); if (Seats.Count == 0) Shrunk = true; } return t; } /// <summary>It came smaller than it was meant: there is no room for more.</summary>
    public bool Shrunk;
    static bool Knows(string q, out Phrase f) { f = Maker.Meant(q); return f.Recipe != null; }
    /// <summary>It lives or goes about like one that does: an animal, a person, a robot.</summary>
    public static bool Somebody(Thing t) => t.Alive != null || Making.Nature.Of(t) is { Manner: Manner.Wills } n && (n.Can & Can.Walk) != 0;
    /// <summary>For certain, and nothing left over that was not understood.</summary>
    static bool Clear(Phrase f) => f.Recipe != null && f.Sure;

    // ---------------------------------------------------------------- how they stand
    void Plain(Phrase f)
    {
        First = f; if (f.Recipe == null) return; float right = 0; int from = 0; for (var p = f; p != null && Seats.Count < Most; p = p.Wish?.Company)
        {
            int n = Math.Min(p.Count, Most - Seats.Count); from = Seats.Count; Stand(p, n, Order.Crowd); if (from == 0) { foreach (var s in Seats) right = MathF.Max(right, s.At.X + 0.5f * s.Thing.Size.X); continue; }
            /* the next kind: whoever is chased or gone to stands ahead, everybody else at the side */ bool ahead = false; foreach (var d in f.Wish.Deeds ?? (IReadOnlyList<Making.Deed>)Array.Empty<Making.Deed>()) ahead |= d.About == About.Kind && (d.Whom ?? d.Object) == p.Recipe; float wide = 0, left = 0; for (int i = from; i < Seats.Count; i++) { left = MathF.Min(left, Seats[i].At.X - 0.5f * Seats[i].Thing.Size.X); wide = MathF.Max(wide, Seats[i].At.X + 0.5f * Seats[i].Thing.Size.X); }
            V off = ahead ? new V(1.2f, 0, 0.5f * Seats[0].Thing.Size.Z + 1.6f + 0.5f * Seats[from].Thing.Size.Z) : new V(right + 0.4f - left, 0, 0); for (int i = from; i < Seats.Count; i++) Seats[i] = Seats[i] with { At = Seats[i].At + off }; if (!ahead) right += 0.4f + wide - left;
        }
    }
    void Stand(Phrase p, int n, Order how)
    {
        int first = Seats.Count; if (p.Recipe != null) { float size = p.Wish?.Size ?? 1; n = Math.Max(1, Math.Min(n, Making.Limits.Most(p.Recipe, size, MathF.Max(0, Making.Limits.Phrase - spent)))); spent += n * Making.Limits.Cost(p.Recipe, size); } float y = 0, z = 0, x = 0; for (int i = 0; i < n; i++)
        {
            var t = Make(ref p, n > 1 ? Maker.Largest / MathF.Sqrt(MathF.Min(n, 4)) : room); if (first == 0 && i == 0) First = p with { Wish = (p.Wish ?? new Making.Wish()) }; float w = t.Size.X, l = t.Size.Z, r = 0.5f * MathF.Max(w, l) + (n > 1 ? 0.22f : 0.12f); V at; float turn = 0;
            switch (how)
            {
                case Order.Row: at = new V(x + 0.5f * w, 0, 0); x += w + 0.1f + 0.15f * w; break;
                case Order.Pile: { at = new V(0.06f * MathF.Sin(2.4f * i) * w, y, 0.06f * MathF.Cos(2.4f * i) * l); y += t.Size.Y + 0.015f; turn = 0.15f * MathF.Sin(1.7f * i); break; }
                case Order.Ring: { float a = MathF.Tau * i / n, big = MathF.Max(1.2f, 1.1f * n * r / MathF.PI); at = new V(big * MathF.Sin(a), 0, big * MathF.Cos(a)); turn = a + MathF.PI; break; }
                default: { float a = 2.39996f * i, big = i == 0 ? 0 : 1.75f * r * MathF.Sqrt(i); at = new V(big * MathF.Cos(a), t.Alive?.Way == Making.Life.Way.Fly ? 0.5f + 0.35f * (i % 4) : 0, big * MathF.Sin(a)); break; }
            }
            Seats.Add(new(p, t, at, turn)); z += l;
        }
        if (how == Order.Row) for (int i = first; i < Seats.Count; i++) Seats[i] = Seats[i] with { At = Seats[i].At - new V(0.5f * x, 0, 0) };
    }

    // ---------------------------------------------------------------- many
    bool Many(string q)
    {
        string end = null; if (lined.Match(q) is { Success: true } l) { end = l.Groups[1].Value is "circle" or "ring" ? "circle" : "row"; q = q[..l.Index]; } if (Whole(q) && end == null) return false; string word = end, adj = ""; if (group.Match(q) is { Success: true } g && groups.ContainsKey(g.Groups[2].Value)) { word = end ?? g.Groups[2].Value; adj = g.Groups[1].Value; q = g.Groups[3].Value; } else if (suffix.Match(q) is { Success: true } s && !s.Groups[1].Value.EndsWith("ing")) { word = s.Groups[2].Value; q = s.Groups[1].Value; } else if (end == null) return false;
        if (q.StartsWith("a ")) q = q[2..]; if (!groups.TryGetValue(word, out var how)) return false; if (!Knows(q, out var f)) return false; int n = f.Count > 1 && Rx.IsMatch(q, @"^(two|three|four|five|six|seven|eight|nine|ten|\d+) ") ? f.Count : how.Count; if (adj.Contains("small") || adj.Contains("little")) n = Math.Max(3, n / 2); if (adj.Contains("huge") || adj.Contains("large") || adj.Contains("big") || adj.Contains("whole")) n += 3;
        Stand(f, Math.Min(Most, n), how.How); First = First with { Count = Seats.Count }; return true;
    }
    /// <summary>It is one thing by that name: a pair of glasses, a chest of drawers, a glass of water.</summary>
    static bool Whole(string q) => q.Contains(" of ") && Maker.Meant(q) is { Recipe: { } r, Sure: true, Count: 1, Note: "" } && (r.Contains(" of ") || !groups.ContainsKey(group.Match(q).Groups[2].Value));
    static readonly Regex hangs = Rx.Of(@"^(.+?) (?:(?:that is |which is )?(?:drifting|floating|falling|coming|gliding|sailing|hanging|dangling|jumping)(?: slowly| gently)?(?: down)? )?(?:on|under|with|from|by) (?:an? |its |his |her )?((?:[\w-]+ )*?(?:parachute|umbrella|paraglider|balloons?|kite))$");
    /// <summary>Somebody under a parachute: it carries them down, from high up.</summary>
    bool Hangs(string q)
    {
        if (hangs.Match(q) is not { Success: true } m || q.EndsWith("umbrella") && !Regex.IsMatch(q, "drift|float|fall|glid|sail|dangl|jump|coming down") || !Knows(m.Groups[1].Value, out var b) || !Knows(m.Groups[2].Value, out var a)) return false; a = a with { Count = 1 }; b = b with { Count = 1 }; var t = Make(ref a); if ((Making.Nature.Of(t).Can & (Can.Glide | Can.Fly)) == 0) return false; var small = b.Make(seed + 1); float need = 0.9f * small.Size.X / t.Size.X; if (need > 1) { a = Sized(a, need); t = Make(ref a); } if (t.Size.X < 0.8f * small.Size.X) return false; First = a; Seats.Add(new(a, t, V.Zero, 0)); var s = Make(ref b, 4); V mid = (t.Low + t.High) * 0.5f; Seats.Add(new(b, s, new V(mid.X, t.Low.Y - 0.75f * s.Size.Y, mid.Z), 0, 0)); High = 7; return true;
    }
    bool Led(string q)
    {
        string line = lined.Match(q) is { Success: true } l ? q[..l.Index] : q; if (leads.Match(line) is not { Success: true } m) return false; bool said = q.Contains("leading") || q.Contains("followed by"); if (!said) return false; string who = m.Groups[1].Value, whom = m.Groups[2].Value; if (!Knows(who.Replace("mother ", "").Replace("mama ", "").Replace("father ", ""), out var a)) return false;
        if (whom is "ducklings" or "chicks" or "puppies" or "kittens" or "babies" or "young" or "cubs" or "lambs" || !Knows(whom, out var b)) b = Sized(a, 0.45f); int n = b.Count > 1 && Rx.IsMatch(whom, @"^(two|three|four|five|six|seven|eight|nine|ten|\d+) ") ? b.Count : 5; a = a with { Count = 1 }; Stand(a, 1, Order.Row); float z = -0.5f * Seats[0].Thing.Size.Z; for (int i = 0; i < n; i++) { var t = Make(ref b, 3); z -= 0.5f * t.Size.Z + 0.15f; Seats.Add(new(b, t, new V(0, 0, z), 0, -1, i)); z -= 0.5f * t.Size.Z; } return true;
    }

    // ---------------------------------------------------------------- one in the other
    /// <summary>How much room there is in it: metres to the sides, up and along, and where its floor is. None: it is no container.</summary>
    static bool Room(Thing t, out V half, out V floor)
    {
        half = floor = default; bool ride = (t.Use & (Use.Ride | Use.Holds)) != 0 || t.Socket(Side.Inside).Is; if (!ride) foreach (var p in t.Parts) ride |= (p.Jobs & Job.Holds) != 0; if (!ride) return false; V mid = (t.Low + t.High) * 0.5f; half = new(0.4f * t.Size.X, 0.42f * t.Size.Y, 0.42f * t.Size.Z); float low = t.Low.Y + 0.1f * t.Size.Y; var s = t.Socket(Side.Inside); if (s.Is) low = Math.Clamp(s.At.Y, t.Low.Y, mid.Y); floor = new(mid.X, low, mid.Z); return true;
    }
    bool Holds(string q)
    {
        string box, who, how; if (with.Match(q) is { Success: true } w) { box = w.Groups[1].Value; who = w.Groups[2].Value; how = w.Groups[3].Value.StartsWith("in") ? "in" : "on"; } else if (full.Match(q) is { Success: true } f) { box = f.Groups[1].Value; who = f.Groups[2].Value; how = "full"; } else if (inside.Match(q) is { Success: true } i && !tail.IsMatch(q)) { who = i.Groups[1].Value; box = i.Groups[3].Value; how = "in"; } else return false;
        if (!Knows(box, out var a) || !Knows(who, out var b) || a.Recipe == b.Recipe || !a.Sure || !b.Sure) return false; /* "in the air" is no box */ var small = b with { Count = 1 }; var t = small.Make(seed + 1); if (how == "on") { if (Whole2(who + " on " + box, out var one)) { Plain(one); return true; } } else if (!Somebody(t) && Maker.Meant(q) is { Recipe: { } r, Note: "" } && r == a.Recipe) return false; /* things in things are part of the picture already (Wide): only what lives is somebody of its own */
        a = a with { Count = 1 }; var big = Make(ref a); First = a; Fit(big); if (Somebody(t) && how != "on" || how == "on") { var l = Making.Nature.Of(big).Places; int room = l.FindAll(static h => h.How is Grasp.Sit or Grasp.Enter or Grasp.Stand && h.Post == Post.Along).Count; if (room > 0 && t.Size.Length < 1.2f * big.Size.Length && (big.Use & Use.Ride) != 0) { Seats.Add(new(a, big, V.Zero, 0)); Aboard(b with { Count = 1 }, how == "full" ? Math.Min(room, Most - 1) : b.Count, false); return true; } }
        V half, floor; if (how == "on") { half = new(0.4f * big.Size.X, 9, 0.4f * big.Size.Z); floor = new((big.Low.X + big.High.X) * 0.5f, Top(big), (big.Low.Z + big.High.Z) * 0.5f); } else if (!Room(big, out half, out floor)) { if (!Somebody(t)) return false; half = big.Size * 0.4f; floor = new((big.Low.X + big.High.X) * 0.5f, big.Low.Y + 0.15f * big.Size.Y, (big.Low.Z + big.High.Z) * 0.5f); }
        float need = MathF.Max(MathF.Max(0.5f * t.Size.X / half.X, 0.5f * t.Size.Z / half.Z), how == "on" ? 0 : 0.3f * t.Size.Y / half.Y); if (need > 1) { float k = MathF.Min(need, how == "full" ? 1.3f : 4); a = Sized(a, k); big = Make(ref a); First = a; half *= k; floor *= k; if (how == "on") floor = floor with { Y = Top(big) }; if (need > k || big.Size.Length > Maker.Largest * 0.95f) { b = Sized(b, 0.95f * k / need); t = (b with { Count = 1 }).Make(seed + 1); } }
        Seats.Add(new(a, big, V.Zero, 0)); float sx = t.Size.X * 1.08f, sz = t.Size.Z * 1.08f; int cx = Math.Max(1, (int)(2 * half.X / sx)), cz = Math.Max(1, (int)(2 * half.Z / sz)), n = how == "full" ? Math.Min(Most - 1, Math.Max(2, cx * cz)) : Math.Min(b.Count, Math.Min(Most - 1, how == "on" ? 9 : Math.Max(1, cx * cz * 2))); if (cx * cz > n) { /* spread over the whole length */ cx = Math.Min(cx, Math.Max(1, (int)MathF.Round(MathF.Sqrt(n * half.X / half.Z)))); cz = Math.Min(cz, (n + cx - 1) / cx); } b = b with { Count = 1 };
        for (int k = 0; k < n; k++) { var s = Make(ref b); int i = k % (cx * cz), up = k / (cx * cz), gx = i % cx, gz = i / cx; V at = floor + new V((gx - 0.5f * (cx - 1)) * 2 * half.X / cx, up * t.Size.Y * 0.8f, (gz - 0.5f * (cz - 1)) * 2 * half.Z / cz); Seats.Add(new(b, s, at, Somebody(s) ? 0 : 0.7f * k, 0)); } return true;
        static bool Whole2(string s, out Phrase f) { f = Maker.Meant(s); return f.Recipe != null && f.Sure && f.Note == "" && f.Wish?.Rider != null; }
    }

    // ---------------------------------------------------------------- tied, and over the monster
    bool Tied(string q)
    {
        if (between.Match(q) is not { Success: true } m) return false; string ends = m.Groups[3].Value; Phrase a, b; if (ends.Split(" and ") is { Length: 2 } two) { if (!Knows(two[0], out a) || !Knows(two[1], out b)) return false; } else { if (!Knows(ends is "them" or "things" ? "two trees" : ends, out a)) return false; b = a; } a = a with { Count = 1 }; b = b with { Count = 1 }; if (a.Recipe == null || b.Recipe == null) return false;
        var s = Make(ref a, 6); Seats.Add(new(a, s, V.Zero, 0)); var t = Make(ref b, 6); Seats.Add(new(b, t, V.Zero, 0)); float gap = 0.5f * (s.Size.X + t.Size.X) + 3.4f; Seats[0] = Seats[0] with { At = new V(-0.5f * gap, 0, 0) }; Seats[1] = Seats[1] with { At = new V(0.5f * gap, 0, 0) }; First = a; Rope = Line(m.Groups[2].Value, seed); return true;
    }
    static readonly Regex together = Rx.Of(@"^(.+?) (?:tied|chained|roped|bound|hitched|linked) (?:together|to each other)(?: (?:with|by) (?:an? )?(?:[\w-]+ )*?(rope|chain|string|cable|wire|cord)s?)?$", quick), tiedTo = new(@"^(.+?) (?:tied|chained|roped|hitched|tethered|hanging|dangling|leashed) (?:to|from|by|on) (?:an? |the )?(.+?)(?: (?:with|by) (?:an? )?(?:[\w-]+ )*?(rope|chain|string|cable|wire|cord))?$");
    /// <summary>"Two canoes tied together with rope", "a goat chained to a piano".</summary>
    bool Bound(string q)
    {
        Phrase a, b; string line = Kind(q); if (together.Match(q) is { Success: true } m) { if (m.Groups[2].Success) line = m.Groups[2].Value; if (m.Groups[1].Value.Split(" and ") is { Length: 2 } two) { if (!Knows(two[0], out a) || !Knows(two[1], out b)) return false; } else { if (!Knows(m.Groups[1].Value, out a)) return false; b = a; } } else if (tiedTo.Match(q) is { Success: true } t) { if (t.Groups[3].Success) line = t.Groups[3].Value; if (!Knows(t.Groups[1].Value, out a) || !Knows(t.Groups[2].Value, out b)) return false; } else return false;
        if (!a.Sure || !b.Sure) return false; a = a with { Count = 1 }; b = b with { Count = 1 }; var s = Make(ref a, 7); Seats.Add(new(a, s, V.Zero, 0)); var u = Make(ref b, 7); Seats.Add(new(b, u, V.Zero, 0)); float gap = 0.5f * (s.Size.X + u.Size.X) + 1.6f; Seats[0] = Seats[0] with { At = new V(-0.5f * gap, 0, 0) }; Seats[1] = Seats[1] with { At = new V(0.5f * gap, 0, 0) }; First = a; Rope = Line(line, seed); return true;
    }
    static readonly Regex posed = Rx.Of(@"^(.+?) (?:(?:that is |which is )?(?:perched|sitting|seated|standing|balanced|balancing|lying|resting|nesting|leaning|coiled|wrapped|curled|hiding|sheltering|waiting|parked|placed|stuck|sleeping)(?: up)? )?(on top of|on|in|under|underneath|beneath|below|against|next to|beside|around|behind) (?:an? |the |its |their )?(.+)$");
    /// <summary>One thing on, under or beside another, when the words library made no single thing of it.</summary>
    bool Posed(string q)
    {
        if (posed.Match(q) is not { Success: true } m || tail.IsMatch(q) || /* "a box on wheels" has wheels, it does not stand on one */ m.Groups[2].Value == "on" && (m.Groups[3].Value is "wheels" or "four wheels" or "castors" or "rollers") || Maker.Meant(q) is { Recipe: not null, Sure: true, Note: "" } whole && (whole.Wish?.Rider != null || whole.Wish?.Gear is { Count: > 0 } || whole.Wish?.Deeds is { Count: > 0 })) return false; if (!Knows(m.Groups[1].Value, out var b) || !Knows(m.Groups[3].Value, out var a) || !a.Sure || !b.Sure || a.Recipe == b.Recipe) return false; int n = Math.Min(b.Count, 6); a = a with { Count = 1 }; b = b with { Count = 1 }; string how = m.Groups[2].Value;
        var t = b.Make(seed + 1); if (how.StartsWith("un") || how.StartsWith("be") && how != "beside" && how != "behind") { /* it shelters below: large enough for that */ var roof = Make(ref a); float need = 1.15f * MathF.Max(MathF.Max(t.Size.X, t.Size.Z) / MathF.Min(roof.Size.X, roof.Size.Z), 1.3f * t.Size.Y / roof.Size.Y); if (need > 1) { a = Sized(a, MathF.Min(need, 4)); roof = Make(ref a); } First = a; Seats.Add(new(a, roof, V.Zero, 0)); V under = new((roof.Low.X + roof.High.X) * 0.5f + 0.18f * roof.Size.X, roof.Low.Y, (roof.Low.Z + roof.High.Z) * 0.5f); for (int i = 0; i < n; i++) { var s = Make(ref b); Seats.Add(new(b, s, under + new V((i - 0.5f * (n - 1)) * 1.05f * s.Size.X, 0, 0), 0, 0)); } return true; }
        if (how is "against" or "next to" or "beside" or "around" or "behind") { First = b; var s = Make(ref b); Seats.Add(new(b, s, V.Zero, 0)); var o = Make(ref a); Seats.Add(new(a, o, new V(0.5f * (s.Size.X + o.Size.X) + 0.08f, 0, 0), 0)); return true; }
        var big = Make(ref a); if (t.Size.X > 1.5f * big.Size.X && t.Size.Z > 1.5f * big.Size.Z) { a = Sized(a, MathF.Min(3, 0.7f * t.Size.X / big.Size.X)); big = Make(ref a); } First = a; Seats.Add(new(a, big, V.Zero, 0)); float y = Top(big); V c = (big.Low + big.High) * 0.5f; for (int i = 0; i < n; i++) { var s = Make(ref b); Seats.Add(new(b, s, new V(c.X + (i - 0.5f * (n - 1)) * 1.1f * s.Size.X, y, c.Z), 0, 0)); } return true;
    }
    /// <summary>The upper side of what stands in the middle of it.</summary>
    static float Top(Thing g) { float y = g.Low.Y; V m = (g.Low + g.High) * 0.5f; foreach (var (pose, h, _) in g.Solid()) if (MathF.Abs(pose.At.X - m.X) < MathF.Max(h.X, 0.15f * g.Size.X) + 0.02f && MathF.Abs(pose.At.Z - m.Z) < MathF.Max(h.Z, 0.15f * g.Size.Z) + 0.02f) y = MathF.Max(y, pose.At.Y + MathF.Abs(pose.Right.Y) * h.X + MathF.Abs(pose.Up.Y) * h.Y + MathF.Abs(pose.Ahead.Y) * h.Z); return y; }
    /// <summary>What ties them, from the words: a chain when a chain is said ("on a chain", "with an iron chain", "chained to"), a cable, a wire; else a rope, for handcuffs too.</summary>
    public static string Kind(string words) { foreach (string w in (words ?? "").ToLowerInvariant().Split(' ', '-', ',')) if (w is "chain" or "chains" or "chained") return "chain"; else if (w is "cable" or "cables") return "cable"; else if (w is "wire" or "wires") return "wire"; return "rope"; }
    /// <summary>A metre of rope or chain along Z, for whoever is tied.</summary>
    public static Thing Line(string kind, uint seed) { bool metal = kind is "chain" or "cable" or "wire" or "tripwire"; var b = new Bench(kind, seed, 0.2f, 0.5f); float r = kind == "chain" ? 0.05f : metal ? 0.02f : 0.035f; for (int i = 0; i < 3; i++) { var w = new V[13]; for (int k = 0; k < 13; k++) { float a = MathF.Tau * (k / 6f + i / 3f); w[k] = new V(0.6f * r * MathF.Cos(a), 0.6f * r * MathF.Sin(a), k / 12f - 0.5f); } b.Pipe("strand", metal ? "steel" : "rope", w, 0.62f * r, sides: 6); } b.Thing.Finish(); return b.Thing; }
    bool Above(string q, float beast)
    {
        if (over.Match(q) is not { Success: true } m || !Knows(m.Groups[1].Value, out var f) || f.Wish?.Deeds is { Count: > 0 }) return false; f = f with { Count = 1 }; var t = f.Make(seed); if (Hollow(t)) { float need = MathF.Max(1.7f * beast / MathF.Min(t.Size.X, t.Size.Z), 0.75f * Growth.ModelHeight * beast / t.Size.Y); if (need > 1) f = Sized(f, need); room = 14; /* it has to go over it */ } Plain(f); Over = true; return true;
    }
    /// <summary>Something that can be put over somebody: it holds others, and one sees through or into it.</summary>
    public static bool Hollow(Thing t) { if (t.Alive != null || t.Size.Y < 0.12f) return false; foreach (var p in t.Parts) if (p.Name.Contains("bars") || p.Name.Contains("bar") && t.Name.Contains("cage")) return true; return t.Name.Contains("cage") || (t.Use & Use.Rolls) == 0 && (t.Use & Use.Holds) != 0 && t.Weight < 260 * t.Size.X * t.Size.Y * t.Size.Z; }
}
