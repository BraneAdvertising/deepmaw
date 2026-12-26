using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Progress;

public enum Gain { Medal, BestStars, BestScore, FastestWin, Tallest, Species, Chapter }
/// <summary>One new thing on the end screen. Goal goes with Medal, Species with Species, Chapter with Chapter, Value with the others (stars, points, seconds, metres). The interface has the words.</summary>
public readonly record struct Reward(Gain Gain, double Value = 0, Goal Goal = default, Species Species = default, string Chapter = null);

/// <summary>What a finished match adds to the profile, and what of it is news. Call once per match; nothing here touches a file.</summary>
public static class Rewards
{
    public static List<Reward> Of(Profile p, Match g)
    {
        var won = new List<Reward>(); if (g.Ending == Ending.None || g.World.Cheated) return won; int me = g.Hero.Id; bool win = g.Ending == Ending.Won; var stars = Stars.Of(g);
        Count(p, g.Setup.Kind, win, stars, g.Hero.Frenzy?.Score ?? 0, win ? g.Elapsed : 0, Growth.ModelHeight * g.Hero.PeakR, won);
        /* a win on Hard counts as one too: the match itself shows the next goal in that place */
        if (win && g.Setup.Kind == ModeKind.Duel && g.Setup.Rivals.Exists(r => r.Level >= Level.Hard)) Medal(p.Of(ModeKind.Duel), Goal.WinOnHard, won);
        foreach (var n in g.Notices) if (n.What == News.Swallowed) { var ms = g.World.Monsters; if (n.Who == me) { var s = ms[n.Whom].Species; p.Beat[(int)s]++; Open(p, s, won); } else if (n.Whom == me) p.LostTo[(int)ms[n.Who].Species]++; }
        return won;
    }
    public static List<Reward> Of(Profile p, Survival g) { var won = new List<Reward>(); if (g.Ending != Ending.None && !g.World.Cheated) Count(p, ModeKind.Survival, g.Ending == Ending.Won, Stars.Of(g), 0, 0, 0, won); return won; }
    /// <summary>A night with the maker, alone: its own stars and its own best time, nothing of it counts for Survival.</summary>
    public static List<Reward> Of(Profile p, Maker k) { var won = new List<Reward>(); if (k.Game.Ending == Ending.None || k.World.Cheated) return won; bool win = Stars.Beaten(k); Count(p.Maker, win, Stars.Of(k), 0, win ? k.Game.Elapsed : 0, 0, won); return won; }

    /// <summary>A chapter is won: the next one opens, and the hero enters it as it is now.</summary>
    public static List<Reward> Finish(Profile p, string chapter, Life life)
    {
        var won = new List<Reward>(); var c = StoryMap.Find(chapter); if (c == null) return won; bool first = p.Done.Add(c.Id); p.SeenIntro = true; if (p.Check?.Chapter == c.Id) p.Check = null; if (StoryMap.After(c) is { } next) { if (life != null) p.Enter[next.Id] = life; if (first) won.Add(new(Gain.Chapter, Chapter: next.Id)); }
        foreach (var s in c.Opens) Open(p, s, won); return won;
    }
    /// <summary>Chapters and what was carried through them are forgotten; medals, records and monsters stay.</summary>
    public static void NewStory(Profile p) { p.Done.Clear(); p.Enter.Clear(); p.Check = null; p.SeenIntro = false; }

    static void Count(Profile p, ModeKind k, bool win, Star[] stars, double score, double time, double tall, List<Reward> won) => Count(p.Of(k), win, stars, score, time, tall, won);
    static void Count(ModeRecord r, bool win, Star[] stars, double score, double time, double tall, List<Reward> won)
    {
        bool first = r.Played == 0; r.Played++; if (win) r.Won++; int n = 0; foreach (var s in stars) if (s.Done) { n++; Medal(r, s.Goal, won); }
        /* the first match of a mode is a record in everything: that is no news */
        if (n > r.Stars) { r.Stars = n; won.Add(new(Gain.BestStars, n)); } if (score > r.Score) { r.Score = score; if (!first) won.Add(new(Gain.BestScore, score)); }
        if (time > 0 && (r.Fastest <= 0 || time < r.Fastest)) { bool had = r.Fastest > 0; r.Fastest = time; if (had) won.Add(new(Gain.FastestWin, time)); } if (tall > r.Tallest) { r.Tallest = tall; if (!first) won.Add(new(Gain.Tallest, tall)); }
    }
    static void Medal(ModeRecord r, Goal g, List<Reward> won) { if (r.Medals.Add(g)) won.Add(new(Gain.Medal, Goal: g)); }
    static void Open(Profile p, Species s, List<Reward> won) { if (p.Species.Add(s)) won.Add(new(Gain.Species, Species: s)); }
}
