using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Making;

/// <summary>What words say about who is in charge and what it does by itself; several add up, the later one wins where they contradict.</summary>
public sealed record Conduct(Rein Rein = Rein.None, Can Does = Can.None, bool Free = false, bool Soars = false, bool Bursts = false, string Act = null, string Mood = null, string Part = null)
{
    public Conduct And(Conduct o) { Rein r = Rein; if ((o.Rein & Rein.Tame) != 0) r &= ~Rein.Wild; if ((o.Rein & Rein.Wild) != 0) r &= ~Rein.Tame; return new(r | o.Rein, Does | o.Does, (Free || o.Free) && (o.Rein & Rein.Tame) == 0, Soars || o.Soars, Bursts || o.Bursts, o.Act ?? Act, o.Mood ?? Mood, o.Part ?? Part); }
    /// <summary>"Not tame": the other way round.</summary>
    public Conduct Not() => (Rein & Rein.Tame) != 0 ? new(Rein.Wild) : (Rein & Rein.Wild) != 0 || Free ? new(Rein.Tame) : new();
    public static Conduct Of(string s)
    {
        var c = new Conduct(); var w = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < w.Length; i++) c = w[i] switch { "tame" => c with { Rein = c.Rein | Rein.Tame }, "wild" => c with { Rein = c.Rein | Rein.Wild }, "seat" => c with { Rein = c.Rein | Rein.Seat }, "steer" => c with { Rein = c.Rein | Rein.Steer }, "leash" => c with { Rein = c.Rein | Rein.Leash }, "switch" => c with { Rein = c.Rein | Rein.Switch }, "free" => c with { Free = true }, "soar" => c with { Soars = true, Does = c.Does | Can.Fly }, "burst" => c with { Bursts = true }, "act" => c with { Act = w[++i] }, "mood" => c with { Mood = w[++i] },
            _ => w[i][0] == '+' ? c with { Part = w[i][1..] } : c with { Does = c.Does | Enum.Parse<Can>(w[i], true) } }; return c;
    }
}

public sealed partial record Wish
{
    public Conduct Conduct { get; init; } /// <summary>What the words told it to do (Told.cs).</summary>
    public IReadOnlyList<Deed> Deeds { get; init; }
    /// <summary>Hands the words over to the thing: who holds it, and what it does by itself.</summary>
    /// <param name="was">what sort of thing it was before anything was added</param>
    void Behave(Bench b, Kind was)
    {
        var t = b.Thing; bool lives = t.Alive != null || was == Kind.Living; var c = Conduct ?? new(); Rein r = Rein.None; Can does = c.Does; bool wheels = t.Parts.Exists(static p => p.Joint.Kind == Hold.Wheel && !p.Name.Contains("propeller") || p.Name is "tyre"), wild = (c.Rein & Rein.Wild) != 0;
        if (Words.ByNature.TryGetValue(t.Name, out var own)) { does |= own.Does & (On == null ? (Can)255 : Can.Glide | Can.Blow); if (On == null && !c.Free) r |= own.Rein; if (On == null && Mood == null && t.Mood == null) t.Mood = own.Mood; }
        if (Gear != null) foreach (var g in Gear) { r |= g.What switch { "saddle" or "seat" => lives ? Rein.Seat | Rein.Tame : Rein.Seat, /* nobody saddles what is wild */ "reins" or "steering wheel" or "controls" or "remote" => Rein.Steer, "harness" => lives ? Rein.Tame : Rein.None, "leash" => lives ? Rein.Leash | Rein.Tame : Rein.Leash, "switch" => Rein.Switch, "engine" or "rocket engine" => lives ? Rein.None : Rein.Steer, _ => Rein.None }; if (!lives && g.What is "engine" or "rocket engine" && was != Kind.Vehicle) does |= Can.Roll; }
        if (Rider != null && Crew.Contains(Rider.Recipe)) r |= Rein.Tame; if (Pull is { Recipe: not null }) { r |= Rein.Steer; does |= Can.Walk; if (Recipes.Bare(Pull.Recipe, 1, 0.2f, 0.5f, new Wish()).Alive is { } a) t.Speed = Math.Clamp(Life.Gait.Hurry(a) / 7 - 1, -0.8f, 0.8f); else if (Recipes.Make(Pull.Recipe, 1).Size.Length < 0.3f) t.Speed = -0.8f; }
        if (wild) r &= ~Rein.Tame; else if (c.Free) r &= ~(Rein.Tame | Rein.Steer); r |= c.Rein;
        if (was == Kind.Vehicle && !c.Free && !wild && (Wings || (c.Does & Can.Fly) != 0)) r |= Rein.Steer;   /* a car with wings is a car: it waits for who drives it */ if (was == Kind.Building) does &= ~Can.Hop; if (t.Name is "rug" or "broom" && !c.Free && !wild && (does & Can.Fly) != 0) r |= Rein.Steer; /* a carpet that flies is there to be ridden (docs/expect, twice) */
        if (c.Free && !lives) does |= t.Flies || t.Name is "broom" or "rug" ? Can.Fly : wheels ? Can.Roll : was == Kind.Vehicle ? Can.Swim : Legs ? Can.Walk : Can.Hop; if (Legs) does |= Can.Walk; if (On is { Recipe: not null } && !lives && KindOf(Recipes.Bare(On.Recipe, 1, 0.2f, 0.5f)) == Kind.Living) does |= Can.Walk; if (On is { Recipe: not null } && lives && wheels) { does = Can.Roll; t.Mood = Mood; }
        if (Deeds != null)
        {   /* what a deed says about who is in charge, until the doings of the world read the deeds themselves */
            t.Deeds = new(Deeds); foreach (var d in Deeds) { if (d.When != When.Always) continue; if (d.Verb is Verb.Follow or Verb.Guard or Verb.Lead or Verb.Heal or Verb.Feed or Verb.Carry && !wild) r |= Rein.Tame; else if (d.Verb == Verb.Flee && d.About == About.Maker) c = c with { Mood = c.Mood ?? "shy" }; else if (d.Verb is Verb.Chase or Verb.Hit or Verb.Eat && d.About is About.Maker or About.Other) t.Mood = "angry"; else if (d.Verb == Verb.Sleep) c = c with { Mood = c.Mood ?? "sleeping" }; else if (d.Verb == Verb.Go && !lives) does |= d.About == About.Sky ? Can.Fly : wheels ? Can.Roll : was == Kind.Vehicle ? Can.Swim : Legs ? Can.Walk : Can.Hop; else if (d.Verb == Verb.Burst) c = c with { Bursts = true }; }
        }
        if (lives && (Full != null || With != null) && t.Mood == null && On == null) { does |= Can.Walk; t.Mood = "lively"; } if (Broken && t.Alive == null || Form == "inflated") { t.Alive = null; does = Can.None; t.Mood = null; } /* broken, or a rubber animal: it goes nowhere */ if (c.Act == "dancing") does &= ~(Can.Walk | Can.Hop);
        t.Rein |= r; t.Does |= does; t.Flies |= (does & Can.Fly) != 0; if (c.Mood is { } m) t.Mood = m; else if (c.Act != null && !lives && Mood == null && !Angry && t.Mood == "friendly") t.Mood = null; /* what sings has a face, but no plans */ t.Bursts |= c.Bursts; t.Acts = c.Act ?? t.Acts; if (c.Act is not (null or "dancing")) t.Parts[Largest(t.Parts)].Noise = MathF.Max(t.Parts[Largest(t.Parts)].Noise, c.Act == "screaming" ? 1 : 0.6f);
    }
    /// <summary>People and what is like them: whoever sits there drives, and does so for the maker.</summary>
    internal static readonly HashSet<string> Crew = new() { "person", "man", "woman", "child", "clown", "captain", "pirate", "wizard", "king", "queen", "knight", "astronaut", "robot", "driver" };

    /// <summary>What one sees of a doing: notes, a fuse, an open mouth. Wings, wheels and legs are added by the words themselves.</summary>
    void Doing(Bench b, Body body)
    {
        var c = Conduct; if (c == null) return; var parts = b.Thing.Parts; float L = body.Long;
        if (c.Act is "singing" or "talking" or "laughing" or "screaming" or "crying") { if (Mood == null && !Angry && Eyed(parts).Count == 0) Face(b, body, c.Act == "crying" ? "sad" : c.Act == "screaming" ? "afraid" : "friendly"); }
        if (c.Act is "singing" or "dancing") Notes(b, body, c.Act == "singing" ? 5 : 3); if (c.Act == "talking") Bubble(b, body); if (c.Bursts) Fuse(b, body);
    }
    void Notes(Bench b, Body body, int n)
    {
        float r = 0.045f * body.Long; for (int i = 0; i < n; i++) { float a = 0.5f + i * 1.25f; V at = P(body.Mid.X + (0.55f * body.Size.X + 2.6f * r) * Cos(a), body.High.Y - 0.16f * body.Size.Y + r * (1.2f * i), body.Mid.Z + (0.4f * body.Size.Z + 2 * r) * Sin(a)); uint c = i % 2 == 0 ? 0x201c28u : 0x7a2fd0u; var pose = Pose.To(at, 0, 0, -0.15f); bool two = i % 2 == 0; b.Put("note", "plastic", new Turned(Wide.Ball(0.8f * r, 10, 0.75f), 12, false, 1), pose, c); b.Put("note stem", "plastic", new Box(P(0.22f * r, 3.4f * r, 0.22f * r), 0), pose.Then(Pose.To(P(0.7f * r, 2.3f * r, 0))), c); if (two) { b.Put("note", "plastic", new Turned(Wide.Ball(0.8f * r, 10, 0.75f), 12, false, 1), pose.Then(Pose.To(P(2.6f * r, 0.3f * r, 0))), c); b.Put("note stem", "plastic", new Box(P(0.22f * r, 3.4f * r, 0.22f * r), 0), pose.Then(Pose.To(P(3.3f * r, 2.6f * r, 0))), c); b.Put("note beam", "plastic", new Box(P(2.8f * r, 0.6f * r, 0.24f * r), 0.05f * r), pose.Then(Pose.To(P(2 * r, 3.9f * r, 0), 0, 0, 0.11f)), c); } else b.Put("note tail", "plastic", new Box(P(1.2f * r, 0.5f * r, 0.22f * r), 0.05f * r), pose.Then(Pose.To(P(1.2f * r, 3.6f * r, 0), 0, 0, -0.6f)), c); }
    }
    void Bubble(Bench b, Body body) { float r = 0.16f * body.Long; V at = P(body.High.X + 0.9f * r, body.High.Y + 0.35f * r, body.Mid.Z + 0.2f * body.Size.Z); var o = new List<(float, float)>(); for (int i = 0; i < 24; i++) { float a = i * Tau / 24; o.Add((1.25f * r * Cos(a), 0.8f * r * Sin(a))); if (i == 14) o.Add((-1.35f * r, -1.25f * r)); } var p = b.Put("speech", "paper", new Slab(o, 0.12f * r, 0.03f * r), Pose.To(at), 0xfcfbf6); b.On(p); for (int i = -1; i <= 1; i++) b.Put("speech dot", "paint", new Turned(new[] { (0.13f * r, 0f), (0.13f * r, 0.05f * r), (0f, 0.05f * r) }, 14), Pose.To(at + P(0.42f * r * i, 0, 0.055f * r), 0, Pi / 2), 0x26282c); }
    /// <summary>A fuse that burns, and streamers that already look out: one sees that it is a joke and no bomb.</summary>
    void Fuse(Bench b, Body body)
    {
        V q = Places.Top(body, 0.04f, 0); float r = 0.022f * body.Long, h = 0.2f * body.Long; var line = Pipe.Curve(5, q - P(0, 2 * r, 0), q + P(0.1f * h, 0.45f * h, 0), q + P(0.5f * h, 0.8f * h, 0.1f * h), q + P(0.75f * h, 0.62f * h, 0.15f * h)); var f = b.Put("fuse", "rope", new Pipe(line, r, 8), Pose.Origin, 0xe8dcc0); b.On(f); V end = line[^1]; var star = b.Put("fuse spark", "light", new Slab(Wide.Star(8, 3.4f * r, 1.5f * r), r, 0.2f * r), Pose.To(end), 0xffd040); star.Glow = 1; b.Put("fuse spark", "light", new Turned(Wide.Ball(1.4f * r), 12), Pose.To(end - P(0, 1.4f * r, 0)), 0xffffff).Glow = 1;
        uint[] all = { 0xe02a20, 0xf4c414, 0x2a70d8, 0x28a848, 0xe858a0 }; b.On(b.Thing.Parts[0]); for (int i = 0; i < 10; i++) { float a = i * Tau / 10 + 0.2f, w = 0.035f * body.Long; V m = q + P(Cos(a) * 1.6f * w, 0, Sin(a) * 1.6f * w), e = q + P(Cos(a) * (3.2f + i % 3) * w, (1.6f + 0.5f * (i % 2)) * w, Sin(a) * (3.2f + i % 3) * w); b.Put("streamer", "paper", new Pipe(Pipe.Curve(4, q, m + P(0, 1.8f * w, 0), e, e + P(Cos(a) * 0.8f * w, -1.1f * w, Sin(a) * 0.8f * w)), 0.16f * w, 6, flat: 0.3f), Pose.Origin, all[i % 5]); }
    }
}

/// <summary>What stands behind the thing: "that does what i say", "with saddle and reins", "pulled by two hens".</summary>
static class Behind
{
    static readonly (Regex Said, string Word)[] clauses = Make(
        (@"(with|and has) an? (mind|will|life) of its own", "as-free"), (@"with (nobody|no one|no-one|no driver|no captain|no pilot|nobody at all)( at the (wheel|helm)| inside| in it| on board| aboard| on it| driving| steering)?", "as-free"), (@"without (a |any )?(driver|pilot|captain|rider|brakes|steering)", "as-free"), (@"(that|which|who) (moves|drives|goes|flies|works|steers|runs|walks) (itself|by itself|on its own|alone)( away| around| about| off)?", "self-driving"), (@"(by itself|on its own|out of control)", "as-free"),
        (@"(that|which|who) (listens to|obeys|minds|follows|likes|trusts) (nobody|no one|no-one|none)", "as-wild"), (@"(that|which|who) ((does|do) not|doesn't|don't|won't|never) (listen|obey|do|stop|care)[a-z ]*", "as-wild"), (@"(that|which|who) ignores ([a-z]+)", "as-free"), (@"(that|which|who) (hates|attacks|chases|hunts|eats|bites|wants to eat|wants to kill) (me|everyone|everybody|people|everything|all)", "as-wild angry"),
        (@"(that|which|who) (does|do) (what|whatever|everything|anything|exactly what|as)( that)? i (say|want|tell|ask|order|command)[a-z ]*", "as-tame"), (@"(that|which|who) (obeys|listens to|serves|understands|works for)( me| my [a-z]+| us)?", "as-tame"), (@"under my (command|control|orders)", "as-tame"), (@"(that|which|who) comes (when|if) i (whistle|call|shout|clap)[a-z ]*", "as-tame"),
        (@"(that |which |who )?(i|we) can (ride|sit)( on| in)?( by| it| myself)*", "as-tame saddled"), (@"(that |which |who )?(i|we) can (drive|steer|fly|control|use|operate|command|pilot|sail)( it| myself| on my own)*", "as-tame steerable"), (@"(that|which|who) (carries|takes|brings|flies|drives|gives|lets) me( a ride| ride( it)?)?( anywhere| everywhere| around| home| places| across the city| to [a-z]+| where(ver)? i want( to go)?| over the city| up)?", "as-tame saddled"), (@"with controls?( for me| inside)?", "steerable"), (@"(for me )?to ride( on)?", "as-tame saddled"),
        (@"(that|which|who) (loves|likes|helps|trusts|knows|respects|stays with|belongs to) (me|us)( a lot| very much)?", "as-tame"), (@"(that |which |who )?(nobody|no one|no-one) can (stop|ride|tame|control|catch|tie down|hold)", "as-wild"), (@"(that|which|who) is my (bodyguard|friend|pet|guard|best friend|servant|slave|helper)", "as-tame"), (@"(by|at) my side", "as-tame"),
        (@"with everything( on it)?", ""), (@"(one|two|three|four|five|six|2|3|4|5|6)[ -]legged", ""), (@"remote controlled", "remote-controlled"), (@"remote control(?! )", "remote-controlled"), (@"radio controlled", "remote-controlled"), (@"self driving", "self-driving"), (@"well behaved", "well-behaved"), (@"well trained", "well-trained"), (@"out of control", "out-of-control"));
    static (Regex, string)[] Make(params (string, string)[] l) { var o = new (Regex, string)[l.Length]; for (int i = 0; i < l.Length; i++) o[i] = (new Regex(" " + l[i].Item1 + "(?= )", RegexOptions.CultureInvariant), l[i].Item2); return o; }
    /// <summary>Clauses become adjectives before the thing; "steerable" and "saddled" become what one steers and sits by.</summary>
    internal static string Clauses(string text) { if (text.Length > 400) return text; foreach (var (said, word) in clauses) { var m = said.Match(text); if (m.Success) text = " " + word + text.Remove(m.Index, m.Length); } return text; }

    static readonly Dictionary<string, string> gear = new()
    {
        ["saddle"] = "saddle", ["seat"] = "seat", ["chair on top"] = "seat", ["reins"] = "reins", ["rein"] = "reins", ["bridle"] = "reins", ["leash"] = "leash", ["lead"] = "leash", ["chain"] = "leash", ["collar"] = "leash", ["harness"] = "harness", ["steering wheel"] = "steering wheel", ["wheel to steer"] = "steering wheel", ["joystick"] = "steering wheel", ["controls"] = "controls", ["control"] = "controls", ["handlebars"] = "steering wheel", ["handlebar"] = "steering wheel", ["handle"] = "handle", ["grip"] = "handle", ["switch"] = "switch", ["button"] = "switch", ["on off switch"] = "switch", ["lever"] = "switch", ["propeller"] = "propeller", ["helicopter blade"] = "propeller", ["rotor blade"] = "propeller", ["blade"] = "propeller", ["rotor"] = "propeller", ["propellor"] = "propeller", ["balloon"] = "balloon", ["sail"] = "sail", ["rope"] = "rope", ["rope ladder"] = "rope ladder", ["door"] = "door", ["engine"] = "engine", ["motor"] = "engine",
        ["rocket engine"] = "rocket engine", ["rocket"] = "rocket engine", ["jet engine"] = "rocket engine", ["booster"] = "rocket engine", ["jet"] = "rocket engine", ["headlight"] = "lamp", ["light"] = "lamp", ["lamp"] = "lamp", ["flag"] = "flag", ["basket"] = "basket", ["bell"] = "bell", ["sunglasses"] = "sunglasses", ["glasses"] = "sunglasses", ["shades"] = "sunglasses", ["remote control"] = "remote", ["remote"] = "remote",
        ["wheel"] = "=wheeled", ["leg"] = "=legged", ["feet"] = "=legged", ["foot"] = "=legged", ["wing"] = "=winged", ["spike"] = "=spiky", ["thorn"] = "=spiky", ["hat"] = "=hatted", ["top hat"] = "=hatted", ["stripe"] = "=striped", ["spot"] = "=spotted", ["face"] = "=friendly", ["smile"] = "=friendly", ["spring"] = "=bouncy"
    };
    static readonly HashSet<string> crew = new() { "driver", "rider", "captain", "pilot", "passenger", "crew", "king", "queen", "clown", "pirate", "knight", "man", "woman", "person", "child", "kid", "astronaut", "wizard", "monkey", "jockey" };
    static readonly Regex top = new(@" (on (its|the|his|her) (back|top|head|roof|deck|shoulders)|on top|on deck|on board|at the (wheel|helm)|inside)(?= |$)"), joint = new(@" (and|,|plus|with|also) ");
    static readonly string[] before = { " with ", " wearing ", " having ", " has ", " on a leash", " on the leash", " on a chain", " on a lead", " on a rope" };

    static readonly Regex within = new(@"^ ((?:[a-z]+ ){0,3}[a-z]+) in (?:an? |the |its |his |her )?((?:[a-z]+ ){0,2}(?:bowl|tank|box|cage|jar|bottle|bathtub|basket|barrel|bucket|suitcase|pot|cup|teacup|wheelbarrow|cart|trolley|boat|bag|aquarium|birdcage)) $"), propped = new(@" (held up|held together|supported|protected|covered|surrounded) (by|with) [a-z]+ $"), lifted = new(@" (carried|lifted|lifted up|held up|pulled up|held|hanging|suspended|floating|flying) (by|from|under|on) (?=([a-z0-9]+ ){0,3}balloons? )"), drawn = new(@" (carried|pulled along|moved|driven) by "), hitched = new(@" (hitched|harnessed|hooked|attached|tied|strapped|chained|roped) (up )?(to|behind|onto) (a |an |the |two |three |four |six |some )?([a-z ]+?)(?= (that|with|and|on|in) | $)"), beside = new(@" (leaning|leaned|lying|parked|standing|sitting|waiting|propped) (on|against|by|beside|near|next to|in front of|behind|under) "), steers = new(@"^ (.+?) (steering|driving|riding|piloting|rowing|sailing|operating|on the back of) (an? |the |its |his |her |my )?(.+) $"), inside = new(@" in (a|an|the|its|his|her) (?=[a-z ]*?(hat|sunglasses|glasses|harness|saddle|collar) )"),
        group = new(@"^ (?:an? |the |my |some |huge |big |large |giant |whole |entire )*(herd|flock|pack|group|bunch|school|army|crowd|family|team|gang|lots?|loads?|pile|heap|stack|swarm|horde|parade|squad|pair) of "), piece = new(@" (wheel|piece|slice|chunk|block|bit|lump|sheet|kind|type|sort|set) of "), vessel = new(@" (box|bag|tank|bowl|bucket|basket|barrel|jar|bottle|crate|suitcase|chest|plate|pot|truck|cart|bathtub|tub|pool|sack|boat|pocket|shelf|cage|wheelbarrow) of "), tail = new(@" (away|around|about|aboard|please|thanks|right now|now) $");
    /// <summary>Other ways of saying "with", "pulled by", "full of", "on top": passives, who sits at the wheel, groups, vessels.</summary>
    /// <param name="thing">the recipe that a word names for certain, or null</param>
    internal static string Turned(string text, Func<string, string> thing)
    {
        text = text.Replace(" now and then ", " sometimes "); if (lifted.IsMatch(text)) text = " floating" + lifted.Replace(text, " with "); var into = within.Match(text); if (into.Success && thing(into.Groups[1].Value) != null && thing(into.Groups[2].Value) != null) text = " " + into.Groups[2].Value + " full of " + into.Groups[1].Value + " "; text = drawn.Replace(text, " pulled by "); text = propped.Replace(text, " "); var h = hitched.Match(text); if (h.Success && thing(h.Groups[5].Value) is { } y) text = text[..h.Index] + (Life.Animals.Knows(y) || Words.ByNature.TryGetValue(y, out var n) && (n.Does & Can.Walk) != 0 || Recipes.Make(y, 1).Use.HasFlag(Use.Ride) ? " pulled by " : h.Groups[1].Value == "chained" ? " on a leash next to " : " with a rope next to ") + h.Groups[4].Value + h.Groups[5].Value + text[(h.Index + h.Length)..]; text = beside.Replace(text, " next to "); text = inside.Replace(text, " with ");
        var s = steers.Match(text); if (s.Success && !s.Groups[1].Value.Contains(" that ") && !s.Groups[1].Value.Contains(" with ") && thing(s.Groups[1].Value) != null && thing(s.Groups[4].Value) != null) text = " as-free " + s.Groups[4].Value + " with " + s.Groups[1].Value.Trim() + " on top ";
        var g = group.Match(text); if (g.Success) text = " several " + text[(g.Index + g.Length)..]; else { text = piece.Replace(text, " "); var v = vessel.Match(text); if (v.Success) text = text[..v.Index] + " " + (v.Groups[1].Value switch { "tank" => "aquarium", "tub" => "bathtub", "pocket" => "backpack", var q => q }) + " full of " + text[(v.Index + v.Length)..]; } text = tail.Replace(text, " "); return text;
    }

    /// <summary>Takes out of the text what is fastened to the thing. What it does not know stays where it is.</summary>
    internal static string Fitted(string text, List<Fitting> to, List<string> words, Func<string, Phrase> read, Func<string, uint?> colour, ref Phrase rider, ref Phrase pull)
    {
        int at = text.IndexOf(" pulled by ", StringComparison.Ordinal), skip = 11; foreach (string s in new[] { " drawn by ", " towed by ", " dragged by " }) if (at < 0) { at = text.IndexOf(s, StringComparison.Ordinal); skip = s.Length; }
        if (at > 0) { var f = read(text[(at + skip)..]); if (f.Recipe != null && f.Sure) { pull = f; text = text[..at] + " "; } }
        foreach (string s in new[] { " on a leash ", " on the leash ", " on its leash ", " on a chain ", " on a lead ", " on a string " }) if (text.Contains(s)) { text = text.Replace(s, " "); to.Add(new("leash", null, 1, 1)); }
        at = -1; foreach (string s in new[] { " with ", " wearing ", " having " }) { int i = text.IndexOf(s, StringComparison.Ordinal); if (i > 0 && (at < 0 || i < at)) { at = i; skip = s.Length; } } if (at < 0) return text;
        string left = text[..at], keep = ""; foreach (string raw in joint.Split(" " + text[(at + skip)..].Replace(",", " , ").Replace(" and ", " and  and ").Trim() + " ")) { string piece = raw.Trim(); if (piece is "" or "and" or "with" or "," or "plus" or "also") continue; if (!Piece(piece, ref rider)) keep += (keep == "" ? " with " : " and ") + piece; } return left + keep + " ";

        bool Piece(string p, ref Phrase who)
        {
            string s = " " + p + " "; var m = top.Match(s); bool above = m.Success; if (above) s = s.Remove(m.Index, m.Length); var w = new List<string>(s.Split(' ', StringSplitOptions.RemoveEmptyEntries)); if (w.Count == 0) return false; int n = 1; float size = 1; uint? c = null; string what = null; int used = 0;
            for (int len = Math.Min(3, w.Count); len > 0 && what == null; len--) { string q = string.Join(' ', w.GetRange(w.Count - len, len)), one = q.EndsWith('s') ? q[..^1] : q; if (gear.TryGetValue(q, out what) || gear.TryGetValue(one, out what)) { used = len; if (q != one && one != "glasse" && what is not ("reins" or "sunglasses" or "steering wheel")) n = what == "balloon" ? 5 : 2; } }
            if (what == null || above && what[0] != '=' && what is "balloon") { string last = w[^1]; string core = last.EndsWith('s') && !last.EndsWith("ss") ? last[..^1] : last; if (!above && !crew.Contains(core)) return false; var f = read(crew.Contains(core) && !Recipes.Knows(core) ? string.Join(' ', w.GetRange(0, w.Count - 1)) + " person" : string.Join(' ', w)); if (f.Recipe == null || !f.Sure && !crew.Contains(core)) return false; who = f; return true; }
            for (int i = 0; i < w.Count - used; i++) { string q = w[i]; if (q is "a" or "an" or "the" or "its" or "own" or "some" or "real" or "nice" or "good") continue; if (Words.Number(q) is { } k) n = k; else if (q is "big" or "large" or "huge" or "giant" or "enormous") size *= q is "big" or "large" ? 1.5f : 2.2f; else if (q is "small" or "little" or "tiny") size *= 0.6f; else if (colour(q) is { } cc) c = cc; else if (q is "golden" or "gold") c = 0xd8a020; else if (q is "wooden") c = 0x8a5a30; else if (!Words.Plainly(q)) return false; }
            if (what[0] == '=') words.Add(what[1..]); else if (!to.Exists(g => g.What == what)) to.Add(new(what, c, n, size)); return true;
        }
    }
}
