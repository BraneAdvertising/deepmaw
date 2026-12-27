using System;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using static Deepmaw.Tests.T;

namespace Deepmaw.Tests;

static class FreePlayChecks
{
    static Match Start(Setup rules)
    {
        rules.Truce = 0;
        rules.Army = rules.Hunters = false;
        var w = new World(new MatchSetup { Seed = rules.Seed, Rules = rules });
        Scatter.Fill(w);
        if (rules.Far) w.Isles = new Isles(w, true);
        return w.Match = new Match(w, rules, new Brawl(), new BlockTown(w.Island));
    }

    static void Step(World w)
    {
        w.Step();
        w.Events.Clear();
    }

    // Put the rival within reach. The real grapple and swallow decide the outcome.
    static void Swallow(Match g, Monster eater, Monster prey)
    {
        for (int i = 0; i < 600 && prey.Alive; i++)
        {
            prey.X = prey.PrevX = eater.X + MathF.Sin(eater.Yaw) * eater.R;
            prey.Z = prey.PrevZ = eater.Z + MathF.Cos(eater.Yaw) * eater.R;
            prey.Y = prey.PrevY = eater.Y;
            Step(g.World);
        }
    }

    static bool AllRivals(Match g) => Stars.Of(g).Single(s => s.Goal == Goal.SwallowAll).Done;

    static void Bounty(bool player)
    {
        var rules = Setup.Free(9, 3);
        rules.StartR = 5;
        rules.Rivals[0].Size = rules.Rivals[2].Size = 0.5f;
        rules.Rivals[1].Size = 0.2f; // The smallest rival gets the bounty.
        rules.Rivals[2].Species = Species.Abyssal;
        foreach (var r in rules.Rivals) r.Growth = 0;
        var g = Start(rules);
        var events = g.Happenings;
        Swallow(g, g.Hero, g.Minds[0].M);
        for (int i = 0; i < 45 * 60 && events.Bounty < 0; i++) Step(g.World);
        var target = g.Minds[1].M;
        bool offered = g.Taken == 1 && events.Bounty == target.Id;
        var eater = player ? g.Hero : g.Minds[2].M;
        Swallow(g, eater, target);
        int paid = g.Notices.Count(n => n.What == News.BountyPaid && n.Who == target.Id);
        Check($"Bounty when {eater.Species} swallows the marked rival after the player's first kill",
            offered && !target.Alive && events.Bounty == -1 && paid == (player ? 1 : 0) && events.Won == paid,
            $"offered {offered}, paid {paid}, events won {events.Won}");

        Swallow(g, g.Hero, g.Minds[2].M);
        Check($"Last rival notice and medal agree after {eater.Species} claims the target",
            g.Minds.All(q => !q.M.Alive) && AllRivals(g) == player &&
            g.Notices.Single(n => n.What == News.Alone).Who == (player ? g.Hero.Id : -1),
            $"player swallowed {g.Taken} of 3, medal {AllRivals(g)}");
    }

    public static void Run()
    {
        var rules = Setup.Free(5, 2);
        rules.Hero = Species.Abyssal;
        rules.StartR = 20;
        rules.Events = false;
        foreach (var r in rules.Rivals) r.Size = 0.5f;
        var g = Start(rules);
        foreach (var q in g.Minds) Swallow(g, g.Hero, q.M);
        Check("Free Play continues after Abyssal swallows the last rival",
            g.Taken == 2 && g.Ending == Ending.None && g.Notices.Count(n => n.What == News.Alone) == 1,
            $"swallowed {g.Taken}, ending {g.Ending}");

        // Wait beyond the old two-minute return, even if a returning rival is eaten again.
        float start = g.Elapsed;
        for (int i = 0; i < 150 * 60; i++) Step(g.World);
        int back = g.Notices.Count(n => n.What == News.Arrives);
        Check("Swallowed rivals stay gone while the player keeps growing",
            back == 0 && g.Minds.All(q => !q.M.Alive) && g.Taken == 2 && g.Hero.R > rules.StartR &&
            g.Ending == Ending.None && g.Elapsed - start > 149,
            $"after {g.Elapsed - start:F1} s, {back} returns, R {g.Hero.R:F2}, ending {g.Ending}");

        var city = Setup.Free(7, 1);
        city.Far = false;
        city.StartR = 5;
        city.Rivals[0].Species = Species.Abyssal;
        city.Rivals[0].Size = 0.5f;
        var shortGame = Start(city);
        Swallow(shortGame, shortGame.Hero, shortGame.Minds[0].M);
        Check("City Free Play still ends when the last rival is swallowed",
            shortGame.Taken == 1 && shortGame.Ending == Ending.Won,
            $"swallowed {shortGame.Taken}, ending {shortGame.Ending}");
        Check("Swallow every rival requires at least one opponent",
            AllRivals(g) && AllRivals(shortGame) && !AllRivals(Start(Setup.Free(7, 0))), "");
        Bounty(false);
        Bounty(true);
    }
}
