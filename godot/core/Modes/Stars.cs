namespace Deepmaw.Core.Modes;

/// <summary>What the end screen names: three things to do in this mode, done or not (web: js/medals.js). The interface has the words.</summary>
public enum Goal { SwallowRival, NeverDown, WinOnHard, InFiveMinutes, HalfTheIsland, FiveEvents, AllOfIt, LastOrLargest, SwallowAll, Outlast, Helicopter, OneChaseAtMost, QuarterOfTheIsland, /* with the maker, each only when it is caught or driven off */ Quickly, FewThings, ManyWays }
public readonly record struct Star(Goal Goal, bool Done);
public static class Stars
{
    public static Star[] Of(Match g)
    {
        /* every one of them, and there has to be one: the same rival twice is one, and without rivals there is nothing to win */ static bool All(Match m) { var had = new System.Collections.Generic.HashSet<int>(); foreach (var n in m.Notices) if (n.What == News.Swallowed && n.Who == m.Hero.Id) had.Add(n.Whom); return m.Setup.Rivals.Count > 0 && had.Count >= m.Setup.Rivals.Count; }
        bool won = g.Ending == Ending.Won, hard = false; foreach (var r in g.Setup.Rivals) hard |= r.Level >= Level.Hard; int kills = g.Kills[g.Hero.Id], falls = g.Falls[g.Hero.Id], events = g.Happenings?.Won ?? 0;
        return g.Setup.Kind switch
        {
            ModeKind.Duel => new Star[] { new(Goal.SwallowRival, won && kills > 0), new(Goal.NeverDown, won && falls == 0), hard ? new(Goal.InFiveMinutes, won && g.Elapsed < 300) : new(Goal.WinOnHard, false) },
            ModeKind.Feast => new Star[] { new(Goal.QuarterOfTheIsland, g.Devoured >= 0.25f), new(Goal.FiveEvents, events >= 5), new(Goal.HalfTheIsland, g.Devoured >= 0.5f) /* houses count now, and they are 85 % of it: in ten minutes a newcomer eats 4 to 42 %, a good player 54 */ },
            _ => new Star[] { new(Goal.LastOrLargest, won), new(Goal.SwallowAll, All(g)), new(Goal.NeverDown, won && falls == 0) },
        };
    }
    /// <summary>A night with the maker: seconds, things and ways that are enough. Three marks that pull in different directions, so that no single best trick has them all (measured with the test players, docs/AI_LOG.md).</summary>
    public const float MakerFast = 150; public const int MakerFew = 10, MakerWays = 5;
    /// <summary>How many different things have happened to the monsters: burnt, tripped, bitten ... What only made it look is not one.</summary>
    public static int Ways(Maker k) { int bits = 0; foreach (var d in k.Deeds) if (d.Power >= 0.15f && d.What is not (Effect.Draw or Effect.Watch)) bits |= 1 << (int)d.What; return System.Numerics.BitOperations.PopCount((uint)bits); }
    /// <summary>Caught or driven off, all of them; the helicopter alone is no win over it.</summary>
    public static bool Beaten(Maker k) => k.Game.Ending == Ending.Won && !k.Game.Escaped && k.Moods.TrueForAll(static q => q.Trapped || q.Off || !q.Hunter.M.Alive);
    public static Star[] Of(Maker k) { bool won = Beaten(k); return new Star[] { new(Goal.Quickly, won && k.Game.Elapsed <= MakerFast), new(Goal.FewThings, won && k.Count <= MakerFew), new(Goal.ManyWays, won && Ways(k) >= MakerWays) }; }
    public static Star[] Of(Survival g) => new Star[] { new(Goal.Outlast, g.Rescue >= 0), new(Goal.Helicopter, g.Escaped), new(Goal.OneChaseAtMost, g.Rescue >= 0 && g.Chases <= 1) };
}
