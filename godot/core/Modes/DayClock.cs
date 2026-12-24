namespace Deepmaw.Core.Modes;

/// <summary>The day that passes in the long matches (Free Play, Feast): an hour of daylight takes 75 seconds, an hour of the night 40. It depends on the time of the match alone, so a pause stops it and a picture of a given second is always the same.</summary>
public static class DayClock
{
    public const float DayHour = 75, NightHour = 40; const float Day = 12 * DayHour, Round = Day + 12 * NightHour;   // the day goes from 6 to 18
    public static bool Passes(ModeKind kind) => kind is ModeKind.Free or ModeKind.Feast;
    /// <summary>The clock time, 0 to 24, so many seconds after a match that began at the hour start.</summary>
    public static float At(float start, float seconds)
    {
        float h = ((start - 6) % 24 + 24) % 24, s = h < 12 ? h * DayHour : Day + (h - 12) * NightHour; s = (s + seconds) % Round;
        return ((s < Day ? s / DayHour : 12 + (s - Day) / NightHour) + 6) % 24;
    }
}
