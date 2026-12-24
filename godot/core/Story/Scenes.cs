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
    public static Scene Opening(Progress.Chapter c, Voice v, string since, string tip)
    {
        var shots = new List<Shot>(); var o = Of(c.Id);
        if (o.Length > 0)
        {
            int n = 0; for (int i = 0; i < o.Length; i++)
            {
                var r = new Row(v, 0.3f); if (i == 0) { r.Do(CueKind.Fade, 1); r.Do(CueKind.Fade, 0, 0.8f); r.Card(c.Title, $"CHAPTER {c.N}", 2.8f, 0.2f); } for (int k = 0; k < o[i].Lines && n < StoryTexts.Of(c.Id).Opening.Length; k++) r.Say(StoryTexts.Of(c.Id).Opening[n++]);
                shots.Add(new(MathF.Max(o[i].Least, r.T), o[i].From, o[i].To, r.Done) { Slow = 0.6f });
            }
        }
        var card = new Row(v, 0.4f); card.Do(CueKind.Rise).Do(CueKind.Fade, 0, 0.3f); if (o.Length == 0 && c.N > 1) card.Card(c.Title, $"CHAPTER {c.N}", 2.6f, 2.2f); if (since.Length > 0) card.Say(since, 0.25f); card.Say(tip, 0.1f);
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
    /// <summary>The chapter is won: the hero from the front, then from behind, walking off to where the next chapter begins.</summary>
    public static Scene Closing(string line, string second, Voice v)
    {
        var a = new Row(v, 0.5f).Do(CueKind.Roar, 0, 0, 0.6f).Say(line); var b = new Row(v, 0.3f); if (second != null) b.Say(second); b.T = MathF.Max(b.T, 2.4f); b.Do(CueKind.Fade, 1, 0.9f, 0.9f);
        return new("closing", new Shot[] { new(MathF.Max(3.6f, a.T), Hero(0.5f, 7.5f, 1, 1.5f, 42), Hero(0.15f, 6, 0.8f, 1.6f, 40), a.Done) { Slow = 0.6f }, new(b.T, Hero(MathF.PI - 0.35f, 7, 2.4f, 1.2f, 46), Hero(MathF.PI - 0.1f, 13, 5.5f, 1.2f, 46), b.Done) { Slow = 0.8f } });
    }
}
