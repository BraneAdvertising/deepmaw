namespace Deepmaw.Core.Modes;

/// <summary>The day that passes in the long matches (Free Play, Feast). It is not even: whoever chooses "Sunset" (17:30) keeps golden light for seven minutes; noon and night go by faster.
/// It depends on the time of the match alone, so a pause stops it and a picture of a given second is always the same.</summary>
public static class DayClock
{
    /* from this hour on an hour takes so many seconds */
    static readonly (float From, float Pace)[] Day = { (0, 40), (5.2f, 160), (5.95f, 300), (6.7f, 75), (17.3f, 800), (18.05f, 160), (18.8f, 40) };
    public static bool Passes(ModeKind kind) => kind is ModeKind.Free or ModeKind.Feast;
    static float End(int i) => i + 1 < Day.Length ? Day[i + 1].From : 24;
    /// <summary>The clock time, 0 to 24, so many seconds after a match that began at the hour start.</summary>
    public static float At(float start, float seconds)
    {
        float h = (start % 24 + 24) % 24; int i = Day.Length - 1; while (Day[i].From > h) i--;
        for (float left = seconds; ; ) { float s = (End(i) - h) * Day[i].Pace; if (left < s) return h + left / Day[i].Pace; left -= s; i = (i + 1) % Day.Length; h = Day[i].From; }
    }
}
