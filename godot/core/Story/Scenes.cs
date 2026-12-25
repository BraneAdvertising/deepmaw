using System; using System.Collections.Generic; using System.Numerics;
namespace Deepmaw.Core.Story;

/// <summary>The scenes of the first chapters as lists of camera moves. Times follow the recorded lines: a caption stays as long as its line takes to say (web: prologue, card and complete in js/story.js, js/story_open.js, js/story_beats.js).</summary>
public static class Scenes
{
    /// <summary>Puts cues one after another: a line moves the time on by its own length.</summary>
    sealed class Row
    {
        readonly Voice v; readonly List<Cue> on = new(); public float T; public Row(Voice v, float t) { this.v = v; T = t; }
        public Row Say(string s, float gap = 0.42f) { float d = v.Length(s); on.Add(new(T, CueKind.Say, s, null, d + 0.25f)); T += d + gap; return this; }
        public Row Do(CueKind k, float value = 0, float dur = 0, float hold = 0, string text = null, string sub = null) { on.Add(new(T, k, text, sub, dur, value)); T += hold; return this; }
        public Row Card(string title, string sub, float dur, float hold) => Do(CueKind.Card, 0, dur, hold, title, sub);
        public Cue[] Done => on.ToArray();
    }
    static Cam Hero(float angle, float dist, float up, float look, float fov) => new(Stand.Hero, new(angle, up, dist), new(0, look, 0), fov);
    static Cam Shore(float ax, float az, float ah, float lx, float lz, float lh, float fov) => new(Stand.Shore, new(ax, ah, az), new(lx, lh, lz), fov);
    static Cam Reel(float ax, float az, float ah, float lx, float lz, float lh, float fov) => new(Stand.Reel, new(ax, ah, az), new(lx, lh, lz), fov);

    /// <summary>OPERATION DEEPWATER: an atomic test far out at sea, in black and white, half a minute; then four miles down, where something drinks the light; then the shallows, where it comes up.</summary>
    public static Scene Newsreel(Voice v)
    {
        var a = new Row(v, 0).Do(CueKind.Film, 1).Do(CueKind.Stage, 1).Do(CueKind.Fade, 1).Do(CueKind.Fade, 0, 1.2f, 0.4f).Card("OPERATION DEEPWATER", "a test of the new device", 2.6f, 0.3f).Say("1954 · SOMEWHERE IN THE PACIFIC");
        var b = new Row(v, 0.1f).Say("Our boys prepare a very large firework."); var c = new Row(v, 0.1f).Say("All ships report they are a safe distance away.");
        var d = new Row(v, 0.1f); foreach (var n in new[] { "Three.", "Two.", "One." }) { d.Do(CueKind.Beep).Do(CueKind.Say, 0, 0.7f, 0.85f, n); }
        var e = new Row(v, 0).Do(CueKind.Blast, 0, 0, 2).Say("Is the water supposed to glow like that?"); var f = new Row(v, 0.1f).Say("The test was a success, they said."); var g = new Row(v, 0).Do(CueKind.Fade, 1, 0.6f);
        var h = new Row(v, 0).Do(CueKind.Film, 0).Do(CueKind.Stage, 0).Do(CueKind.Sink, 0, 0, 0.2f).Do(CueKind.Fade, 0.25f, 1.4f, 0.3f).Say("Nobody looked down.").Say("Four miles below, something drank the light.").Do(CueKind.Fade, 1, 0.6f);
        var i = new Row(v, 0).Do(CueKind.Rise).Do(CueKind.Fade, 0, 1, 0.4f).Do(CueKind.Ring, 3, 0, 1.2f).Card("DEEPMAW", "spawn of the trench", 2.4f, 2.2f);
        return new("newsreel", new Shot[]
        {
            new(a.T + 0.1f, Reel(-14, 390, 8, 4, 0, 27, 40), Reel(4, 330, 9, 4, 0, 29, 38), a.Done),
            new(b.T, Reel(30, 52, 5, 0, 0, 24, 52), Reel(13, 27, 45, 0, 0, 52, 44), b.Done),
            new(c.T, Reel(132, 334, 9, 34, 190, 14, 44), Reel(116, 328, 10, 14, 160, 16, 42), c.Done) { Linear = true },
            new(d.T, Reel(8, 330, 13, 0, 0, 30, 34), Reel(6, 312, 13, 0, 0, 31, 25), d.Done) { Linear = true },
            new(MathF.Max(5, e.T), Reel(10, 400, 12, 0, 0, 45, 42), Reel(26, 470, 22, 0, 0, 100, 58), e.Done) { Shake = 0.012f },
            new(f.T + 0.2f, Reel(170, 430, 16, 10, 0, 125, 60), Reel(130, 470, 30, 10, 0, 140, 57), f.Done) { Shake = 0.004f },
            new(0.7f, Reel(130, 470, 30, 10, 0, 140, 57), Reel(130, 470, 30, 10, 0, 140, 57), g.Done),
            new(h.T + 0.65f, Hero(0.75f, 15, 5, 1.4f, 40), Hero(0.35f, 5.5f, 1.7f, 1.5f, 38), h.Done),
            new(i.T + 0.3f, Hero(1.75f, 10.5f, 2.6f, 1.1f, 42), Hero(1.3f, 7, 1.9f, 1.25f, 42), i.Done),
        }) { SkipTo = 8 };
    }

    /// <summary>The place first, two or three shots with the narrator's opening lines spread over them; then the hero's own card: what happened since, how this chapter is played.</summary>
    public static Scene Opening(Progress.Chapter c, Voice v, string since, string tip, string more = null)
    {
        var shots = new List<Shot>(); var o = Of(c.Id);
        if (o.Length > 0)
        {
            int n = 0; for (int i = 0; i < o.Length; i++)
            {
                var r = new Row(v, 0.3f); if (i == 0) { r.Do(CueKind.Fade, 1); r.Do(CueKind.Fade, 0, 0.8f); r.Card(c.Title, $"CHAPTER {c.N}", 2.8f, 0.2f); } if (c.Id is ("titans" or "world") && i > 0) { r.Do(CueKind.Roar, 1 + i, 0, 0.3f); r.Card(i == 1 ? "GORMAUL" : "SKRITCH", c.Id == "world" ? i == 1 ? "It followed you up" : "One of you stays here" : i == 1 ? "Born in the zoo" : "Born in the sewers", 2.2f, 0.9f); } for (int k = 0; k < o[i].Lines && n < StoryTexts.Of(c.Id).Opening.Length; k++) r.Say(StoryTexts.Of(c.Id).Opening[n++]);
                shots.Add(new(MathF.Max(o[i].Least, r.T), o[i].From, o[i].To, r.Done) { Slow = 0.6f });
            }
        }
        var card = new Row(v, 0.4f); card.Do(CueKind.Rise).Do(CueKind.Fade, 0, 0.3f); if (o.Length == 0 && c.N > 1) card.Card(c.Title, $"CHAPTER {c.N}", 2.6f, 2.2f); if (since.Length > 0) card.Say(since, 0.25f); if (more != null) card.Say(more, 0.25f); card.Say(tip, 0.1f);
        bool small = c.N == 1;   /* a hatchling is filmed along the beach: looking out to sea the lens would stand below the crests */
        shots.Add(new(card.T, small ? Hero(1.3f, 8.4f, 2.2f, 1.2f, 44) : Hero(0.9f, 8.4f, 2.1f, 1.25f, 44), small ? Hero(1.05f, 6.8f, 1.9f, 1.25f, 44) : Hero(0.4f, 6.6f, 1.7f, 1.3f, 44), card.Done) { Slow = 0.6f }); return new("opening", shots.ToArray()) { SkipTo = shots.Count - 1 };
    }
    readonly record struct View(Cam From, Cam To, int Lines, float Least = 0);
    static View[] Of(string chapter) => chapter switch
    {
        /* a holiday beach at sunset, seen from the dunes, along the sand, and then from the water */
        "beach" => new View[] { new(Shore(104, -78, 19, -60, 6, 0, 46), Shore(76, -70, 12, -60, 6, 0, 42), 1, 4), new(Shore(-34, -38, 1.9f, 70, 24, 1, 42), Shore(-26, -36, 1.7f, 70, 14, 1, 40), 1), new(Shore(26, 30, 0.7f, 4, -40, 3, 44), Shore(14, 16, 0.5f, 0, -40, 3, 40), 1) },
        /* a street downtown at night, then low over the asphalt, at the height of what is coming */
        "wanted" => new View[] { new(new(Stand.Avenue, new(0, 13, 4), new(0, 8, 150), 48), new(Stand.Avenue, new(0, 8, 22), new(0, 7, 150), 46), 2), new(new(Stand.Street, new(2.5f, 0.7f, 6), new(-2, 5, 90), 52), new(Stand.Street, new(2.5f, 0.8f, 16), new(-2, 5, 90), 50), 1) },
        /* the hospital from the crossing before it, then along its front to the ambulance bay */
        "mercy" => new View[] { new(new(Stand.Site, new(-50, 13, 37), new(4, 9, 0), 48), new(Stand.Site, new(-40, 9, 35), new(4, 9, 0), 45), 2, 5), new(new(Stand.Site, new(44, 3.2f, 33), new(20, 5, 9), 46), new(Stand.Site, new(39, 2.6f, 31), new(18, 5, 9), 43), 1), new(new(Stand.Site, new(7.2f, 2.5f, 13.6f), new(-4, 1.5f, 5.5f), 58), new(Stand.Site, new(5.4f, 2.2f, 13.2f), new(-4, 1.4f, 5.5f), 54), 0, 3.4f) },
        /* the sandbags from inside the line, then over the shoulders of those who stand behind them */
        "cordon" => new View[] { new(new(Stand.Site, new(5, 6, 34), new(0, 1.6f, 0), 46), new(Stand.Site, new(3, 3.2f, 24), new(0, 1.8f, 0), 42), 2), new(new(Stand.Site, new(-6.5f, 4.6f, -14), new(3, 0.5f, 50), 50), new(Stand.Site, new(-3.5f, 3.6f, -12), new(2, 0.5f, 50), 46), 1), new(new(Stand.Site, new(6.4f, 1.7f, 4.5f), new(-3.5f, 1.4f, -3), 46), new(Stand.Site, new(5.2f, 1.7f, 4), new(-3.5f, 1.4f, -3), 42), 1) },
        /* the whole base over its gate, along the runway to the hangars, and the one building nobody talks about */
        /* the storm coast from out at sea, the machine at the water, and the one that can swim */
        "deep" => new View[] { new(Shore(-230, 150, 26, 60, -300, 34, 50), Shore(-180, 110, 17, 60, -300, 36, 46), 1, 4.2f), new(new(Stand.Rival, new(0.7f, 2.1f, 6), new(0, 1.0f, 0), 44), new(Stand.Rival, new(0.35f, 1.7f, 4.6f), new(0, 1.25f, 0), 42), 2), new(new(Stand.Versus, new(MathF.PI - 0.55f, 1.5f, 5), new(0, 1.2f, 1), 42), new(Stand.Versus, new(MathF.PI - 0.4f, 1.3f, 4.4f), new(0, 1.2f, 1), 38), 1, 3) },
        /* over the hero to the machine that comes up out of the harbour, the machine, and the hero */
        "fission" => new View[] { new(new(Stand.Versus, new(MathF.PI - 0.86f, 2.3f, 6.6f), new(0, 1.2f, 0.7f), 50), new(Stand.Versus, new(MathF.PI - 0.74f, 1.9f, 5.8f), new(0, 1.3f, 0.75f), 47), 1, 5), new(new(Stand.Rival, new(0.42f, 0.7f, 7.2f), new(0, 1, 0), 44), new(Stand.Rival, new(0.22f, 0.9f, 5.8f), new(0, 1.35f, 0), 44), 1, 6), new(Hero(0.75f, 7.6f, 1.4f, 1.2f, 44), Hero(0.5f, 6.2f, 1.1f, 1.3f, 42), 2) },
        /* the city built up again from high over the sea, then each of the newborns from the front */
        "titans" => new View[] { new(Shore(330, 190, 60, -60, -330, 40, 48), Shore(250, 150, 24, -60, -330, 50, 45), 2, 4.4f), new(new(Stand.Rival, new(0.55f, 1.6f, 8.6f), new(0, 0.95f, 0), 44), new(Stand.Rival, new(0.22f, 1.3f, 7.4f), new(0, 1.1f, 0), 43), 1, 3.6f), new(new(Stand.Rival, new(-0.55f, 1.6f, 8.6f), new(0, 0.95f, 0), 44), new(Stand.Rival, new(-0.22f, 1.3f, 7.4f), new(0, 1.1f, 0), 43), 1, 3.6f) },
        /* islands to the horizon over the hero's shoulder, the swimmer among them, and who swims along */
        "isles" => new View[] { new(Hero(MathF.PI - 0.5f, 26, 11, 1.5f, 50), Hero(MathF.PI - 0.28f, 17, 6, 2, 46), 2, 4.4f), new(Hero(0.6f, 19, 1.6f, 1, 42), Hero(0.35f, 12, 1.2f, 1.2f, 40), 1, 3.4f), new(new(Stand.Versus, new(MathF.PI - 0.5f, 2.2f, 6), new(0, 1, 1), 46), new(Stand.Versus, new(MathF.PI - 0.35f, 1.8f, 5), new(0, 1, 1), 40), 1, 3.4f) },
        /* the Earth below, and each of the other two */
        "world" => new View[] { new(Hero(MathF.PI - 0.5f, 17, 5, 0.6f, 48), Hero(MathF.PI - 0.35f, 12, 3.2f, 0.8f, 44), 2, 4.4f), new(new(Stand.Rival, new(0.5f, 1.6f, 8.6f), new(0, 0.9f, 0), 44), new(Stand.Rival, new(0.2f, 1.3f, 7.4f), new(0, 1.1f, 0), 43), 1, 3.4f), new(new(Stand.Rival, new(-0.5f, 1.6f, 8.6f), new(0, 0.7f, 0), 44), new(Stand.Rival, new(-0.2f, 1.3f, 7.4f), new(0, 0.8f, 0), 43), 1, 3.4f) },
        /* the way to the Sun over the hero's shoulder, and who came along */
        "solar" => new View[] { new(Hero(MathF.PI - 0.5f, 24, 11, 0.6f, 52), Hero(MathF.PI - 0.32f, 15, 6, 0.9f, 46), 2, 5), new(new(Stand.Rival, new(0.5f, 1.4f, 8), new(0, 0.9f, 0), 44), new(Stand.Rival, new(0.2f, 1.2f, 6.6f), new(0, 1, 0), 42), 1, 4) },
        "horizon" => new View[] { new(Hero(MathF.PI - 0.6f, 30, 16, 0.4f, 54), Hero(MathF.PI - 0.35f, 18, 8, 0.8f, 48), 2, 5), new(new(Stand.Versus, new(MathF.PI - 0.5f, 1.8f, 6), new(0, 1, 1), 46), new(Stand.Versus, new(MathF.PI - 0.35f, 1.5f, 5), new(0, 1, 1), 40), 2, 5) },
        "fort" => new View[] { new(new(Stand.Site, new(118, 82, 212), new(-18, 0, 20), 46), new(Stand.Site, new(96, 62, 196), new(-18, 0, 20), 44), 2), new(new(Stand.Site, new(34, 5, 122), new(0, 34, 0), 50), new(Stand.Site, new(24, 5, 102), new(0, 36, 0), 48), 1), new(new(Stand.Site, new(9, 2.6f, 150), new(-30, 2.4f, 96), 46), new(Stand.Site, new(3, 2.6f, 148), new(-30, 2.4f, 96), 44), 1) },
        _ => Array.Empty<View>(),   // chapter 1 has none: the newsreel is its opening
    };

    /// <summary>The first one to notice: a gull, and this is what it sees.</summary>
    public static Scene Gull(Voice v) { var r = new Row(v, 0.2f).Say("A gull circles overhead, doing arithmetic."); return new("gull", new Shot[] { new(MathF.Max(4, r.T), Hero(2.6f, 9, 30, 0, 30), Hero(1.5f, 7, 21, 0, 24), r.Done) { Slow = 0.6f } }); }
    /// <summary>Somebody on the beach looks twice, and the beach empties.</summary>
    public static Scene Lifeguard(Voice v)
    {
        var r = new Row(v, 0.15f).Say("Please do not feed the... what is that?"); var q = new Row(v, 0.3f).Do(CueKind.Roar, 0, 0, 0.4f).Do(CueKind.Scare, 14);
        return new("lifeguard", new Shot[] { new(MathF.Max(3.4f, r.T), new(Stand.Witness, new(2.2f, 2.1f, -5), new(0, 0.9f, 0.5f), 44), new(Stand.Witness, new(1.8f, 1.8f, -3.4f), new(0, 0.8f, 0.65f), 38), r.Done) { Slow = 0.6f }, new(2.6f, Hero(0.5f, 8, 1.2f, 1.5f, 44), Hero(0.3f, 7, 1, 1.6f, 43), q.Done) { Slow = 0.7f } });
    }
    /// <summary>Hangar 9 opens (web: reveal in js/fort.js): six lines, one to a shot.</summary>
    public static Scene Reveal(Voice v)
    {
        Row One(string s, float at, float gap = 0.3f) => new Row(v, at).Say(s, gap); static Cam S(float x, float y, float z, float lx, float ly, float lz, float fov) => new(Stand.Site, new(x, y, z), new(lx, ly, lz), fov); static Cam P(Stand w, float a, float up, float d, float look, float to, float fov) => new(w, new(a, up, d), new(0, look, to), fov);
        var a = new Row(v, 0).Do(CueKind.Fade, 1).Do(CueKind.Place, 0, 0, 0.02f).Do(CueKind.Fade, 0, 1, 0.5f).Say("Fort Calder had one building left."); var bq = new Row(v, 0.2f).Do(CueKind.Open, 0, 0, 0.4f).Say("Hangar 9 was never on the map."); var c = One("PROJECT FERROX · PROTOTYPE · NOT FOR PUBLIC DISPLAY", 0.3f); c.T = MathF.Max(c.T, 5.2f);
        var d = new Row(v, 0.15f).Do(CueKind.Roar, 1, 0, 1.2f).Say("It had one working eye. It only needed one."); var e = One("For the first time, the creature looked up.", 0.4f); var f = One("The army had built a bigger monster. In a shed.", 0.3f).Do(CueKind.Loose).Card("RETREAT TO THE SEA", "It is bigger than you", 2.8f, 2.6f);
        return new("reveal", new Shot[] { new(MathF.Max(3, a.T), S(-52, 20, 150, 0, 34, 0, 48), S(-42, 22, 132, 0, 36, 0, 46), a.Done), new(MathF.Max(4.8f, bq.T), S(-24, 11, 108, 0, 30, 0, 52), S(-14, 9, 88, 0, 33, 0, 54), bq.Done), new(c.T, S(54, 5, 100, 0, 34, 8, 56), S(48, 5, 90, 0, 36, 40, 58), c.Done) { Linear = true }, new(MathF.Max(3.8f, d.T), P(Stand.Rival, 0.4f, 2.2f, 3.4f, 1.8f, 0, 46), P(Stand.Rival, 0.25f, 2, 2.8f, 1.85f, 0, 43), d.Done) { Shake = 0.004f }, new(MathF.Max(3.4f, e.T), P(Stand.Rival, 1.3f, 2.6f, 2.8f, 0.8f, 1, 48), P(Stand.Rival, 1.45f, 2.4f, 2.6f, 0.9f, 1, 42), e.Done), new(f.T + 0.4f, P(Stand.Versus, 2.2f, 1.7f, 4.4f, 1.2f, 1, 50), P(Stand.Versus, 2, 2, 5.2f, 1.3f, 1, 52), f.Done) { Slow = 0.8f } }) { SkipTo = 5 };
    }
    /// <summary>Chapter 6 ends in the water: the hero wades out, the machine waits on the shore.</summary>
    public static Scene AtSea(Voice v)
    {
        static Cam P(Stand w, float a, float up, float d, float look, float to, float fov) => new(w, new(a, up, d), new(0, look, to), fov); var a = new Row(v, 0.4f).Say("Our creature made a sensible decision.").Say("The sea had made it. The sea would hide it."); var b = new Row(v, 0.4f).Do(CueKind.Roar, 1).Say("Above, the machine waited. Machines are patient."); var c = new Row(v, 0.4f).Say("So are trenches.", 0.9f); c.T = MathF.Max(c.T, 3); c.Do(CueKind.Fade, 1, 0.9f, 1);
        return new("closing", new Shot[] { new(a.T, Hero(MathF.PI - 0.5f, 6, 2.2f, 1, 48), Hero(MathF.PI - 0.15f, 8, 3.4f, 0.8f, 50), a.Done) { Slow = 0.8f }, new(b.T, P(Stand.Versus, 0.7f, 2, 5, 1.3f, 1, 42), P(Stand.Versus, 0.5f, 1.8f, 4.4f, 1.4f, 1, 38), b.Done) { Slow = 0.8f }, new(c.T, P(Stand.Rival, 0.35f, 1.5f, 3.8f, 1.5f, 0, 46), P(Stand.Rival, 0.2f, 1.2f, 4.6f, 1.4f, 0, 44), c.Done) { Slow = 0.6f } });
    }
    /// <summary>Chapter 8 ends with the reactor's cloud over the city; an ape in the park and a rat under a street grow into the next two (web: outro in js/story_fission.js). Core/Story/Reactor.cs lets them grow by the clock of the shots.</summary>
    public static Scene Fallout(Voice v)
    {
        static Cam S(float x, float y, float z, float lx, float ly, float lz, float fov) => new(Stand.Site, new(x, y, z), new(lx, ly, lz), fov); static Cam R(float a, float up, float d, float look, float fov) => new(Stand.Rival, new(a, up, d), new(0, look, 0), fov);
        var a = new Row(v, 0.5f).Say("The machine was down. The creature took a breath.").Say("A long one.").Say("Its reactor had the last word.").Say("The cloud drifted inland, as clouds do."); var b = new Row(v, 0.3f).Do(CueKind.Roar, 2, 0, 3.8f).Do(CueKind.Roar, 2, 0, 5.4f).Card("GORMAUL", "Born in the fallout", 2.2f, 5.2f).Say("At the city zoo, an ape looked up."); var c = new Row(v, 0.3f).Do(CueKind.Roar, 3, 0, 3.9f).Do(CueKind.Roar, 3, 0, 5.4f).Card("SKRITCH", "Born in the fallout", 2.2f, 5.2f).Say("Under the streets, a rat had a drink.");
        var d = new Row(v, 0.4f).Do(CueKind.Roar, 0, 0, 1.4f).Say("One monster had been a problem.").Say("Three was an ecosystem.").Say("The army's report ran to one word. It was not printed."); d.T += 0.6f; d.Do(CueKind.Fade, 1, 0.9f, d.T - 0.9f);
        return new("fallout", new Shot[] { new(MathF.Max(7, a.T), S(-110, 120, -400, 0, 110, 260, 60), S(-150, 160, -470, 0, 130, 260, 62), a.Done) { Slow = 0.8f }, new(MathF.Max(7.6f, b.T), R(0.55f, 1.5f, 6, 0.9f, 46), R(0.3f, 0.9f, 5.4f, 1.45f, 48), b.Done), new(MathF.Max(7.6f, c.T), R(0.4f, 1.3f, 7, 0.7f, 46), R(0.1f, 0.9f, 5.8f, 1.2f, 50), c.Done), new(d.T, Hero(MathF.PI - 0.32f, 6, 3.2f, 1.1f, 54), Hero(MathF.PI - 0.4f, 7.4f, 4, 1.1f, 56), d.Done) { Slow = 0.7f } }) { SkipTo = 3 };
    }
    /// <summary>Chapter 11 ends with the last push off the Earth, and the last recorded words there are: out there is no sound.</summary>
    public static Scene StepOff(Voice v)
    {
        static Cam R(float a, float up, float d, float look, float fov) => new(Stand.Rival, new(a, up, d), new(0, look, 0), fov); var a = new Row(v, 0.5f).Do(CueKind.Roar, 0, 0, 0.6f).Say("Two giants remain. The Earth is too small for either."); var b = new Row(v, 0.3f).Say("There was nothing left on the plate.").Say("The other one had the same idea.");
        var c = new Row(v, 0.3f).Say("It pushed off. The Earth wobbled and kept the dent.").Say("Behind them, the Earth: used, slightly."); var d = new Row(v, 0.4f).Say("From here on there is no sound. Read carefully.", 0.8f); d.Do(CueKind.Fade, 1, 0.9f, 1);
        return new("closing", new Shot[] { new(MathF.Max(3.6f, a.T), Hero(0.5f, 7.5f, 1, 1.3f, 42), Hero(0.15f, 6, 0.8f, 1.4f, 40), a.Done) { Slow = 0.6f }, new(b.T, R(0.45f, 1.4f, 7.5f, 0.9f, 44), R(0.2f, 1.1f, 6.2f, 1, 42), b.Done) { Slow = 0.6f }, new(c.T, Hero(MathF.PI - 0.5f, 9, 3, 1, 46), Hero(MathF.PI - 0.2f, 20, 9, 0.6f, 50), c.Done) { Slow = 0.6f }, new(d.T, Hero(MathF.PI - 0.2f, 20, 9, 0.6f, 50), Hero(MathF.PI, 34, 16, 0.4f, 52), d.Done) { Slow = 0.6f } });
    }
    /// <summary>After the end of everything: black, and one line.</summary>
    public static Scene Nothing(Voice v) { var r = new Row(v, 0).Do(CueKind.Fade, 1).Do(CueKind.Fade, 1, 0, 1.6f).Say("It ate everything. Then there was only it.", 1.6f); return new("nothing", new Shot[] { new(r.T, Hero(0, 6, 1, 1, 42), Hero(0, 6, 1, 1, 42), r.Done) }); }
    /// <summary>The chapter is won: the hero from the front, then from behind, walking off to where the next chapter begins.</summary>
    /// <summary>The end nobody wanted, five seconds, filmed by game/Story/StoryGame.cs after the rules have said Lost: the hero on the ground and the place that beat it, or whoever swallowed it. The words are the chapter's Fail line, which is being spoken already.</summary>
    public static Scene Defeat(string id, bool rival, float words)
    {
        View[] v = id switch
        {
            /* the beach from above: the sea takes back a small thing */
            "spawn" or "beach" => new View[] { new(Hero(0.6f, 6.5f, 1.4f, 0.9f, 44), Hero(0.4f, 5.6f, 1.1f, 0.8f, 42), 0), new(Hero(0.9f, 8, 7, 0.3f, 46), Hero(1.3f, 14, 24, 0.2f, 50), 0) },
            /* a street: from the ground, then as the helicopters see it */
            "wanted" => new View[] { new(Hero(0.5f, 6.4f, 0.9f, 0.9f, 46), Hero(0.3f, 5.6f, 0.7f, 0.8f, 44), 0), new(Hero(1.4f, 4, 9, 0.2f, 50), Hero(1.5f, 3, 17, 0.2f, 52), 0) },
            "mercy" => new View[] { new(Hero(0.4f, 6, 0.9f, 0.9f, 48), Hero(0.2f, 5.2f, 0.7f, 0.8f, 46), 0), new(Hero(2.6f, 5, 3, 0.5f, 52), Hero(2.9f, 6, 4.5f, 0.4f, 54), 0) },
            "cordon" => new View[] { new(Hero(0.5f, 6.6f, 1, 0.9f, 46), Hero(0.3f, 5.8f, 0.8f, 0.8f, 44), 0), new(Hero(0.9f, 11, 5, 0.6f, 44), Hero(1.3f, 17, 9, 0.6f, 46), 0) },
            _ => rival ? new View[] { new(new(Stand.Versus, new(MathF.PI - 0.7f, 1.6f, 5.5f), new(0, 1.1f, 0.6f), 50), new(Stand.Versus, new(MathF.PI - 0.55f, 1.4f, 4.8f), new(0, 1.2f, 0.7f), 46), 0), new(new(Stand.Rival, new(0.45f, 0.5f, 5.2f), new(0, 1.3f, 0), 46), new(Stand.Rival, new(0.25f, 0.4f, 4.4f), new(0, 1.5f, 0), 44), 0) }
                : new View[] { new(Hero(0.5f, 6.8f, 1, 0.9f, 46), Hero(0.3f, 6, 0.8f, 0.8f, 44), 0), new(Hero(1, 11, 7, 0.4f, 46), Hero(1.4f, 18, 14, 0.3f, 50), 0) },
        };
        float all = Math.Clamp(words + 0.9f, 4.6f, 7); return new("defeat", new Shot[] { new(0.42f * all, v[0].From, v[0].To, rival ? new Cue[] { new(0.5f, CueKind.Roar, null, null, 0, 1) } : Array.Empty<Cue>()) { Slow = 0.5f }, new(0.58f * all, v[1].From, v[1].To, new Cue[] { new(0.58f * all - 0.8f, CueKind.Fade, null, null, 0.8f, 0.6f) }) { Slow = 0.7f } });
    }
    public static Scene Closing(string line, string second, Voice v)
    {
        var a = new Row(v, 0.5f).Do(CueKind.Roar, 0, 0, 0.6f).Say(line); var b = new Row(v, 0.3f); if (second != null) b.Say(second); b.T = MathF.Max(b.T, 2.4f); b.Do(CueKind.Fade, 1, 0.9f, 0.9f);
        return new("closing", new Shot[] { new(MathF.Max(3.6f, a.T), Hero(0.5f, 7.5f, 1, 1.5f, 42), Hero(0.15f, 6, 0.8f, 1.6f, 40), a.Done) { Slow = 0.6f }, new(b.T, Hero(MathF.PI - 0.35f, 7, 2.4f, 1.2f, 46), Hero(MathF.PI - 0.1f, 13, 5.5f, 1.2f, 46), b.Done) { Slow = 0.8f } });
    }
}
