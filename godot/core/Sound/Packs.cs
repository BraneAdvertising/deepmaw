namespace Deepmaw.Core.Sound;

/// <summary>Which packs of assets/sound are read, and in which order. The owner chose the music and the effects of the web version by hand: they come first. What was made or found for the port fills the gaps.</summary>
public static class Packs
{
    /// <summary>The first pack that has a name gives the first choice.</summary>
    public static readonly string[] Sounds = { "owner", "cues", "voices", "steps", "extra", "town", "flesh", "loops", "life", "deep", "ends", "more", "space", "beds", "web", "street", "stuffs", "calls", "deeds", "around", "hunted", "acts" };
    /// <summary>As delivered: the web version's five tracks. fresh (the option "New music"): the pieces written for the port.</summary>
    public static string[] Music(bool fresh) => fresh ? new[] { "music", "pieces" } : new[] { "music_old" };
    /// <summary>What plays when, as in the web version (js/audio.js): survival, space from stage 4 on, big from R 4.6 on (Mood.BigTrack), else small.</summary>
    public static string Track(bool survival, int stage, bool big) => survival ? "mus_survival" : stage >= 4 ? "mus_space" : big ? "mus_big" : "mus_small";
}
