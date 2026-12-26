using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Sound;
using Deed = Making.Deed; using Thing = Making.Thing;

/// <summary>One sound of a deed. Cue: a recording of tools/port/sound/deeds.py or a voice of Calls; null: a light knock of this stuff (Stuffed). Speed: how fast it plays. Db: LUFS next to it, before size and distance.</summary>
public readonly record struct Note(string Cue, float Speed, float Db, Stuff Stuff = null, float Metres = 0);

/// <summary>What a thing sounds like while it does what words told it to (docs/VERBS.md): sings, plays, laughs, snores, ticks, beats its wings, steps, dances. Nothing is written for a word: a deed is one of a few ways to string single sounds together, and pitch and rhythm follow from the size of the thing and the Beat of its Moves.
/// The same thing, seed and deed sound the same on every PC. No engine in it; one step makes no new objects.</summary>
public sealed class Rhythm
{
    enum Way : byte { None, Song, Music, Laugh, Cry, Talk, Call, Bell, Tick, Horn, Snore, Hum, Whistle, Buzz, Hiss, Clap, Creak, Knock, Chew, Brush }
    /// <summary>Object of a deed, or the word it came from, to a way. What is missing calls.</summary>
    static readonly Dictionary<string, Way> ways = new(StringComparer.Ordinal)
    {
        ["song"] = Way.Song, ["music"] = Way.Music, ["laugh"] = Way.Laugh, ["cry"] = Way.Cry, ["talk"] = Way.Talk, ["call"] = Way.Call, ["bell"] = Way.Bell, ["hum"] = Way.Hum, ["whistle"] = Way.Whistle, ["tick"] = Way.Tick, ["click"] = Way.Tick, ["clack"] = Way.Tick, ["horn"] = Way.Horn, ["beep"] = Way.Horn, ["honk"] = Way.Horn, ["buzz"] = Way.Buzz, ["hiss"] = Way.Hiss, ["snarl"] = Way.Hiss,
        ["clap"] = Way.Clap, ["applaud"] = Way.Clap, ["cheer"] = Way.Clap, ["creak"] = Way.Creak, ["squeal"] = Way.Creak, ["clank"] = Way.Knock, ["clang"] = Way.Knock, ["rattle"] = Way.Knock, ["drum"] = Way.Knock, ["jingle"] = Way.Bell, ["chime"] = Way.Bell, ["ring"] = Way.Bell, ["toll"] = Way.Bell, ["snore"] = Way.Snore, ["moan"] = Way.Cry, ["groan"] = Way.Cry, ["whine"] = Way.Cry, ["sigh"] = Way.Cry, ["cough"] = Way.Laugh,
    };
    /// <summary>Whoever says it: "a chair that moos" has the voice of a cow.</summary>
    static readonly Dictionary<string, string> speaks = new(StringComparer.Ordinal) { ["moo"] = "cow", ["bark"] = "dog", ["meow"] = "cat", ["quack"] = "duck", ["bleat"] = "goat", ["neigh"] = "horse", ["whinny"] = "horse", ["oink"] = "pig", ["snort"] = "pig", ["grunt"] = "pig", ["croak"] = "frog", ["hoot"] = "owl", ["cluck"] = "hen", ["crow"] = "rooster", ["caw"] = "raven", ["squeak"] = "mouse", ["howl"] = "wolf", ["roar"] = "lion", ["growl"] = "bear", ["coo"] = "pigeon" };
    static readonly int[] major = { 0, 2, 4, 7, 9, 12, 14, 16 };

    readonly Way way; readonly string voice; readonly float natural, metres, slow, low; readonly Moves row; readonly Score score; readonly Stuff main, foot, rings; readonly bool dances, three; readonly int feet; readonly float flaps, gap; uint dice; float t, next, step, wing, played, body, pace; bool still, leaps; int at; readonly int[] tune = new int[8];
    /// <summary>Is there anything to hear at all?</summary>
    public bool Heard => way != Way.None || dances || feet > 0 || flaps > 0;
    public bool Dances => dances; /* a waltz */ public bool Three => three; /* what the body does just now, by its score */ public Moves Now { get; private set; }

    /// <summary>word: the one of Verbs.txt it came from, if it is known; name: what the thing is, for the voice of an animal.</summary>
    public Rhythm(Thing thing, Deed deed, uint seed = 1, string word = null, string name = null)
    {
        metres = MathF.Max(0.02f, MathF.Max(thing.Size.X, MathF.Max(thing.Size.Y, thing.Size.Z))); slow = Math.Clamp(MathF.Pow(metres, 0.3f), 0.45f, 3.2f); low = Math.Clamp(MathF.Pow(metres, -0.38f), 0.3f, 2.1f); dice = seed * 2654435761u + 77; var m = deed.Moves;
        Part best = null, under = null; float ground = 1e9f; bool winged = false; foreach (var p in thing.Parts) { if (best == null || p.Weight > best.Weight) best = p; float y = p.Pose.Place(p.Middle).Y; if (y < ground) { ground = y; under = p; } winged |= p.Name.Contains("wing", StringComparison.Ordinal); } main = best?.Stuff; /* a glass of water rings like glass */ foreach (var p in thing.Parts) if (p.Weight > 0.05f * thing.Weight && (rings == null || p.Stuff.Hard > rings.Hard)) rings = p.Stuff; rings ??= main; foot = under?.Stuff ?? main;
        bool flesh = main != null && main.Name is "fur" or "hide" or "scale" or "feather" or "plume" or "chitin" or "wool" or "hair"; var own = flesh ? Calls.Of(name ?? thing.Name) : null;
        if (deed.Verb == Verb.Sound)
        {
            if (word != null && speaks.TryGetValue(word, out var who)) own = Calls.Of(who); else if (!(word != null && ways.TryGetValue(word, out way)) && !(deed.Object != null && ways.TryGetValue(deed.Object, out way))) way = Way.Call; if (way == Way.None) way = Way.Call;
        }
        else if (deed.Verb == Verb.Sleep) way = Way.Snore; else if (deed.Verb == Verb.Eat) way = Way.Chew; else if (deed.Verb == Verb.Clean) way = Way.Brush; else if (deed.Verb == Verb.Build) way = Way.Knock;
        if (own is { } o) (voice, natural) = o; for (int i = 0; i < tune.Length; i++) tune[i] = i is 0 or 7 ? major[(int)(Next() * 2) * 3] : major[(int)(Next() * 6)];
        row = Now = m; if (deed.Verb == Verb.Move) { score = m.Phrase > 0 && m.Phrase < Verbs.Scores.Count ? Verbs.Scores[m.Phrase] : null; dances = score != null || m.Beat is >= 0.7f and < 6.5f && m.Off > 0 && m.Reach > 0 && (MathF.Abs(m.Bob) >= 0.02f || m.Turn > 0 || MathF.Abs(m.Sway) >= 0.25f); three = score != null && MathF.Abs(score.Length - 3) < 0.01f; }
        bool walks = MathF.Abs(m.Step) > 0.1f; if (score != null) foreach (var (_, v) in score.Parts) walks |= MathF.Abs(v[6]) > 0.1f; if (walks && deed.Verb is Verb.Move or Verb.Go) { feet = deed.Verb == Verb.Go ? 2 : 1; step = m.Beat / slow; }
        if (winged && (deed.Verb == Verb.Go && deed.About == About.Sky || deed.Verb == Verb.Move && m.Reach > 0.5f && !dances)) flaps = Math.Clamp(3.4f * MathF.Pow(metres, -0.75f), 0.6f, 14);
        gap = m.Beat > 0 && deed.Verb == Verb.Sound ? m.Beat : 0; next = 0.15f + 0.3f * Next();
    }
    float Next() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 16777216f; }
    static float Semi(float n) => MathF.Pow(2, n / 12);

    /// <summary>So many seconds go by, in which it does it (whoever moves the thing knows when: near, at night, when touched). to: what is to be heard now.</summary>
    public void Step(float dt, List<Note> to)
    {
        t += dt; int most = 6; if (way != Way.None) while (t >= next && most-- > 0) Say(to);
        if (feet == 1 || dances) Body(dt, to); if (feet == 2 && foot != null) { stride += dt * step * feet; if (stride >= 1) { stride -= MathF.Floor(stride); Foot(to, row.Step); } }
        if (flaps > 0) { wing += dt * flaps; if (wing >= 1) { wing -= MathF.Floor(wing); to.Add(new("deed.flap", 0.8f * low + 0.1f * Next(), flaps > 8 ? -42 : -35)); } }
    }
    float stride; int count;
    void Foot(List<Note> to, float high) => to.Add(new(null, 0.94f + 0.12f * Next(), -34 + 6 * MathF.Min(1, MathF.Abs(high)), foot, 0.22f * metres));
    /// <summary>The clock of the body (Making.Life.Dancer): its place in the score, and beats that go over into a new pace within a quarter of a second. Each beat is a step; the drum marks what the body does, is silent while it holds still, and leaps with it.</summary>
    void Body(float dt, List<Note> to)
    {
        var m = score == null ? row : score.At(row, played); played += row.Beat * dt; if (played >= 4096) played -= 4096; Now = m; if (pace <= 0) pace = m.Beat; if (m.Beat > 0) pace += (m.Beat - pace) * MathF.Min(1, 4 * dt); float was = body; body += pace * dt;
        if (m.Beat < 0.1f) { still = true; leaps = false; if (body >= 4096) body -= 4096; return; }
        float f = was - MathF.Floor(was), g = body - MathF.Floor(body); bool beat = MathF.Floor(body) > MathF.Floor(was); int every = pace > 6.2f ? 4 : pace > 3.1f ? 2 : 1;
        if (dances && m.Hop > 0.1f && f < 0.34f && g >= 0.34f && !beat) { leaps = true; to.Add(new("deed.rim", 0.8f, -39)); }   /* it leaves the ground (Dancer: a third of the beat it crouches) */
        if (dances && !beat && every == 1 && pace < 2.2f && !three && f < 0.5f && g >= 0.5f && m.Hop <= 0.1f) to.Add(new("deed.hat", 1.1f, -48));
        if (beat)
        {
            count++; if (MathF.Abs(m.Step) > 0.1f && foot != null) Foot(to, m.Step); if (dances && count % every == 0)
            {
                int i = count / every; bool strong = still || leaps; if (strong) to.Add(new("deed.kick", 0.85f, -32)); else if (three ? i % 3 == 1 : i % 2 == 1) to.Add(new("deed.kick", 1, -37)); else to.Add(new(three ? "deed.hat" : "deed.rim", 1, three ? -46 : -44)); still = leaps = false;
            }
        }
        if (body >= 4096) body -= 4096;
    }
    void Say(List<Note> to)
    {
        float r = Next(); int i = at++; switch (way)
        {
            case Way.Song or Way.Hum or Way.Whistle or Way.Music:
            {
                /* eight notes, the last one long, then a breath; the second line answers a little higher */ int n = i % 8; float unit = (way == Way.Music ? 0.24f : 0.36f) * MathF.Sqrt(slow), up = tune[n] + (i / 8 % 2 == 1 && n is > 2 and < 7 ? 2 : 0); if (up == 11) up = 12; float len = n == 7 ? 3 : n % 2 == 1 && (tune[n] & 1) == 0 ? 1 : 1.5f;
                if (way == Way.Music) { string tone = rings == null ? "wood" : Stuffed.Of(rings) switch { Matter.Glass => "glass", Matter.Metal => "metal", Matter.Stone => "stone", Matter.Soft or Matter.Paper or Matter.Water => "soft", _ => "wood" }; to.Add(new(Tone(tone), low * Semi(up), -28)); if (n is 0 or 4) to.Add(new(Tone(tone), low * Semi(tune[0] - 12), -33)); }
                else if (way == Way.Song && voice != null) { to.Add(new(voice, Calls.Speed(natural, metres) * Semi(up - 5), -27)); len = MathF.Max(len, 1.25f); } else to.Add(new(way == Way.Hum ? "deed.hum" : way == Way.Whistle ? "deed.whistle" : "deed.la", (way == Way.Whistle ? MathF.Sqrt(low) : low) * Semi(up), way == Way.Song ? -27 : -32)); next += unit * len; break;
            }
            case Way.Laugh: { int n = i % 7; to.Add(new("deed.ha", low * Semi(3 - 1.1f * n), -28 - 0.8f * n)); next += n == 6 ? 0.9f + 1.4f * r : 0.17f * MathF.Sqrt(slow); break; }
            case Way.Cry: to.Add(new("deed.sob", low * (0.92f + 0.16f * r), -29)); next += (1.1f + 0.5f * r) * MathF.Sqrt(slow); break;
            case Way.Talk: { int n = i % 11; to.Add(new("deed.syl", low * Semi((n == 0 ? 3 : n == 10 ? -3 : 0) + 3 * r), -30)); next += n == 10 || n > 3 && r < 0.12f ? 0.7f + r : (0.15f + 0.07f * r) * MathF.Sqrt(slow); break; }
            case Way.Call: if (voice != null) to.Add(new(voice, Calls.Speed(natural, metres), -25)); else to.Add(new("deed.shout", low * (0.95f + 0.1f * r), -26)); next += (1.9f + 2.2f * r) * MathF.Sqrt(slow); break;
            case Way.Bell: to.Add(new("deed.bell", low, -29)); next += (i % 2 == 0 ? 0.45f : 1.3f) * slow; break;
            case Way.Tick: to.Add(new("deed.tick", MathF.Sqrt(low), -42)); next += Math.Clamp(MathF.PI * MathF.Sqrt(0.5f * metres / 9.81f), 0.2f, 2); break;   // half a swing of a pendulum half as long as the clock
            case Way.Horn: to.Add(new("deed.beep", low, -29)); next += i % 3 == 2 ? 1.6f : 0.36f; break;
            case Way.Snore: { bool out_ = i % 2 == 1; to.Add(new(out_ ? "deed.snore.out" : "deed.snore.in", low, out_ ? -38 : -32)); next += (out_ ? 1.9f : 1.35f) * slow; break; }
            case Way.Buzz: to.Add(new("deed.buzz", MathF.Min(2, low * 1.1f), -34)); next += 1.6f / MathF.Min(2, low * 1.1f); break;
            case Way.Hiss: to.Add(new("deed.hiss", MathF.Sqrt(low), -31)); next += 1.8f + 2 * r; break;
            case Way.Clap: to.Add(new("deed.clap", MathF.Sqrt(low), -30)); next += 1 / MathF.Max(1.5f, gap * 1.6f); break;
            case Way.Creak: to.Add(new("deed.creak", low, -31)); next += 1.1f + 1.6f * r; break;
            case Way.Knock: to.Add(new(null, 0.95f + 0.1f * r, -27, main, 0.5f * metres)); next += i % 4 == 3 ? 0.6f : 0.28f * MathF.Sqrt(slow); break;
            case Way.Chew: to.Add(new("deed.chew", MathF.Sqrt(low), -32)); next += i % 6 == 5 ? 1.2f : 0.36f * MathF.Sqrt(slow); break;
            case Way.Brush: to.Add(new("deed.brush", MathF.Sqrt(low) * (i % 2 == 0 ? 1 : 0.9f), -36)); next += 0.42f; break;
            default: next += 1; break;
        }
    }
    static string Tone(string s) => s switch { "glass" => "deed.tone.glass", "metal" => "deed.tone.metal", "stone" => "deed.tone.stone", "soft" => "deed.tone.soft", _ => "deed.tone.wood" };
    /// <summary>Every recording it can ask for, for the tests.</summary>
    public static readonly string[] Cues = { "deed.la", "deed.hum", "deed.whistle", "deed.ha", "deed.sob", "deed.syl", "deed.shout", "deed.snore.in", "deed.snore.out", "deed.tick", "deed.bell", "deed.beep", "deed.tone.glass", "deed.tone.wood", "deed.tone.metal", "deed.tone.stone", "deed.tone.soft", "deed.flap", "deed.buzz", "deed.hiss", "deed.clap", "deed.creak", "deed.kick", "deed.hat", "deed.rim", "deed.chew", "deed.brush" };
}
