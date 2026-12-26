namespace Deepmaw.Core.Modes;

/// <summary>The day that passes in the long matches (Free Play, Feast). It is not even: whoever chooses "Sunset" (17:30) keeps golden light for seven minutes; noon and night go by faster.
/// It depends on the time of the match alone, so a pause stops it and a picture of a given second is always the same.</summary>
public static class DayClock
{
    /* from this hour on an hour takes so many seconds */
    static readonly (float From, float Pace)[] Day = { (0, 40), (5.2f, 160), (5.95f, 300), (6.7f, 75), (17.3f, 800), (18.05f, 160), (18.8f, 40) };
    public static bool Passes(ModeKind kind) => kind is ModeKind.Free or ModeKind.Feast;
    static float End(int i) => i + 1 < Day.Length ? Day[i + 1].From : 24;
    /// <summary>From R 200 to 14,000 one whole day passes with the growth of a giant, whatever the clock says: the way over the islands takes five minutes, and all of them lay in the same golden dusk.
    /// Hours to add for a hero of this size, 0 to 24, for a match whose own clock stands at the hour h. The dark hours take an eighth of the way: a fifth was too long to grope about in.</summary>
    public static float Grown(float h, float r)
    {
        const float dusk = 19, dawn = 5.4f, dark = 24 - dusk + dawn; float k = MathF.Log(r / 200) / MathF.Log(70); if (k <= 0) return 0; if (k >= 1) return 24;
        static float Way(float t) /* 0 at dusk; how much of the way lies before t hours after it */ => t < dark ? 0.12f * t / dark : 0.12f + 0.88f * (t - dark) / (24 - dark);
        static float Hours(float w) => w < 0.12f ? w / 0.12f * dark : dark + (w - 0.12f) / 0.88f * (24 - dark);
        float from = ((h - dusk) % 24 + 24) % 24, w = Way(from) + k; return w < 1 ? Hours(w) - from : 24 + Hours(w - 1) - from;
    }
    /// <summary>The clock time, 0 to 24, so many seconds after a match that began at the hour start.</summary>
    public static float At(float start, float seconds)
    {
        float h = (start % 24 + 24) % 24; int i = Day.Length - 1; while (Day[i].From > h) i--;
        for (float left = seconds; ; ) { float s = (End(i) - h) * Day[i].Pace; if (left < s) return h + left / Day[i].Pace; left -= s; i = (i + 1) % Day.Length; h = Day[i].From; }
    }
}
