using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What happens to a place, and is no thing one can pick up.</summary>
public enum SkyKind : byte { None, Rain, Snow, Hail, Fog, Thunder, Wind, Sand, Aurora, Sunrise, Sunset, Heat, Eclipse, Stars, Night, Day }

/// <summary>Weather and sky words are a class of their own: Phrase.Sky says which. Until the sky itself answers, Likes.txt gives a thing that brings it, a grey cloud that pours snow.</summary>
static class Skies
{
    static readonly Dictionary<string, SkyKind> words = new(StringComparer.Ordinal); static Skies()
    {
        void All(SkyKind k, string s) { foreach (string q in s.Split(' ')) words[q] = k; }
        All(SkyKind.Rain, "rain rainstorm downpour drizzle rainfall monsoon cloudburst rainy raining"); All(SkyKind.Snow, "snow snowstorm blizzard snowfall snowing snowy"); All(SkyKind.Hail, "hail hailstorm hailing"); All(SkyKind.Fog, "fog mist haze foggy misty"); All(SkyKind.Thunder, "storm thunderstorm thunder lightning stormy"); All(SkyKind.Wind, "wind gale windstorm breeze gust hurricane cyclone typhoon windy"); All(SkyKind.Sand, "sandstorm duststorm");
        All(SkyKind.Aurora, "aurora"); All(SkyKind.Sunrise, "sunrise dawn"); All(SkyKind.Sunset, "sunset dusk"); All(SkyKind.Heat, "heatwave sunshine sunny"); All(SkyKind.Eclipse, "eclipse"); All(SkyKind.Stars, "starry"); All(SkyKind.Night, "night nighttime midnight"); All(SkyKind.Day, "daytime daylight");
    }
    static readonly HashSet<string> beside = new(StringComparer.Ordinal) { "a", "an", "the", "big", "huge", "heavy", "strong", "light", "giant", "massive", "wild", "tiny", "little", "small", "thick", "bad", "scary", "beautiful", "lots", "of", "some", "make", "it", "let", "please", "solar", "day", "weather", "sky", "shower", "cloud", "clouds", "wave", "borealis", "loud", "really", "very", "today", "now", "and", "everywhere", "tropical", "summer", "winter", "outside", "with", "gust" };
    /// <summary>Only when the request is about nothing else: "a big snowstorm", "make it rain", not "a rain coat" or "a dog that hates thunder".</summary>
    internal static SkyKind Of(string text)
    {
        if (text.Contains("northern light") || text.Contains("southern light") || text.Contains("polar light")) return SkyKind.Aurora; if (text.Contains("shooting star") || text.Contains("falling star") || text.Contains("meteor shower")) return SkyKind.Stars; var found = SkyKind.None;
        foreach (string q in text.Split(new[] { ' ', '.', '!', ',', '?' }, StringSplitOptions.RemoveEmptyEntries)) if (words.TryGetValue(q, out var k)) { if (found == SkyKind.None || k == SkyKind.Thunder) found = k; } else if (!beside.Contains(q)) return SkyKind.None; return found;
    }
}
