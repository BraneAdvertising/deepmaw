using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using Deepmaw.Core.Progress; using Deepmaw.Core.Story; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Every button of the page "Cheats" in every mode and in three chapters: no error, what it promises, and nothing earned.</summary>
static class CheatChecks
{
    static World Town(Setup s, bool isles) { var w = new World(new MatchSetup { Rules = s }); Populate.Town(w); if (isles) w.Isles = new Isles(w, s.Far); return w; }
    static void Go(World w, float secs) { for (int i = 0; i < secs * 60; i++) { w.Step(); w.Events.Clear(); } }
    static string[] All => Cheats.Sizes.Select(q => q.Id).Concat(Cheats.You.Concat(Cheats.Body).Concat(Cheats.Happen).Select(q => q.Id)).Append("who").ToArray();
    static bool Sound(Monster m) => float.IsFinite(m.X + m.Y + m.Z + m.R + m.Mass + m.Yaw) && m.R > 0;
    public static void Run()
    {
        foreach (var kind in new[] { ModeKind.Free, ModeKind.Duel, ModeKind.Feast })
        {
            string bad = "", did = ""; foreach (var id in All.Where(q => q[0] != 's' || q.Length > 2))
            {
                var s = kind switch { ModeKind.Duel => Setup.Duel(5), ModeKind.Feast => Setup.Feast(5), _ => Setup.Free(5, 2) }; s.StartR = 2; var w = Town(s, true); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var c = new Cheats(w, g.Hero, g); Go(w, 1);
                try { string say = c.Do(id); if (say.Length < 3) bad += id + " says nothing "; if (w.Cheated) did += id + " "; Go(w, 2); if (!g.World.Monsters.All(Sound)) bad += id + " broke numbers "; } catch (Exception e) { bad += $"{id}: {e.Message} "; } Cheats.God = false;
            }
            Check($"cheats: every button in {kind}", bad == "", bad == "" ? "did: " + did : bad);
        }
        {
            var s = Setup.Free(5, 2); var w = Town(s, true); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var c = new Cheats(w, g.Hero, g); Go(w, 1); string bad = "", at = "";
            foreach (var (id, text, h) in Cheats.Sizes) { c.Do(id); float want = h > 0 ? h : 0, got = Growth.ModelHeight * g.Hero.R; if (want > 0 && MathF.Abs(got / want - 1) > 0.01f) bad += $"{text}: {got} "; Go(w, 5); got = Growth.ModelHeight * g.Hero.R; if (!Sound(g.Hero) || !g.Hero.Alive || want > 0 && (got < 0.9f * want || got > 1.6f * want)) bad += $"{text} after 5 s: {got}, alive {g.Hero.Alive} "; at += $"{text} {got:G3} m, "; }
            Check("cheats: a jump to each size, up and into space", bad == "" && w.Isles.Skies.Out, bad == "" ? at : bad); Check("cheats: from space no size leads back", c.Do("s0").StartsWith("You have left"), "refused");
        }
        {
            var s = Setup.Duel(5); s.Truce = 0; var w = Town(s, false); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var c = new Cheats(w, g.Hero, g); c.Do("god"); var me = g.Hero; var it = g.Minds[0].M; it.R = it.PrevR = 3 * me.R; it.Mass = Growth.MassOf(it.R); it.X = me.X + 4 * me.R; it.Z = me.Z; float low = 1; for (int i = 0; i < 1800; i++) { if (i % 60 == 0) { it.X = me.X + 4 * me.R; it.Z = me.Z; } w.Step(); w.Events.Clear(); low = MathF.Min(low, me.Health); }
            Check("cheats: in God mode half a minute beside a rival three times as big costs nothing", me.Alive && low >= 0.999f && g.Falls[me.Id] == 0, $"health {low}, falls {g.Falls[me.Id]}"); var w2 = Town(s, false); var g2 = w2.Match = new Match(w2, s, new Brawl(), w2.Town); new Cheats(w2, g2.Hero, g2).Keep(); Check("cheats: God mode is there after a restart, and that match does not count either", g2.Hero.God && w2.Cheated, "kept"); Cheats.God = false;
        }
        {
            var s = Setup.Duel(5); var w = Town(s, false); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var c = new Cheats(w, g.Hero, g); c.Do("alone"); Go(w, 5); Check("cheats: without rivals the duel goes on", g.Ending == Ending.None && g.Minds.All(q => !q.M.Alive), $"{g.Ending}"); g.Setup.Length = 1; Go(w, 2); var p = new Profile(); var won = Rewards.Of(p, g); Check("cheats: a match with a cheat earns nothing", g.Ending != Ending.None && won.Count == 0 && p.Of(ModeKind.Duel).Played == 0, $"{g.Ending}");
            foreach (bool sneak in new[] { true, false }) { s = Setup.Duel(5); w = Town(s, false); g = w.Match = new Match(w, s, new Brawl(), w.Town); Go(w, 1); c = new Cheats(w, g.Hero, g); c.Do(sneak ? "ambush" : "revenge"); var m = g.Minds[0]; float D() => MathF.Sqrt((m.M.X - g.Hero.X) * (m.M.X - g.Hero.X) + (m.M.Z - g.Hero.Z) * (m.M.Z - g.Hero.Z)); float d0 = D(), d1 = d0; for (int i = 0; i < 30; i++) { Go(w, 1); d1 = MathF.Min(d1, D()); } Check($"cheats: a rival comes ({(sneak ? "ambush" : "revenge")})", d1 < 0.6f * d0, $"{d0:0} m, then {d1:0} m, {m.Wish}"); }
        }
        {
            var s = Setup.Survival(5); var w = Town(s, false); var g = new Survival(w, s, w.Town); g.Settle(w.Town, 5); w.Systems.Add(g); var c = new Cheats(w, null, null, null, g); string bad = ""; foreach (var id in All) try { c.Do(id); Go(w, 0.5f); } catch (Exception e) { bad += $"{id}: {e.Message} "; }
            Cheats.God = false; Check("cheats: every button in Survival", bad == "" && w.Cheated && g.Searches > 0, bad + $"{g.Searches} searches");
        }
        foreach (var name in new[] { "spawn", "beach", "titans", "world", "solar" })
        {
            string bad = "", did = ""; foreach (var id in All)
            {
                var w = new World(new MatchSetup { Seed = 7 }); Populate.Town(w, false, false); var p = new Profile { SeenIntro = true }; var run = new StoryRun(w, StoryMap.Find(name), p, new Voice(), null, false); if (!w.Systems.Contains(run)) w.Systems.Add(run); var c = new Cheats(w, run.Hero, null, run); for (int i = 0; i < 1200 && !run.Playing; i++) { run.Frame(World.Dt); w.Step(); w.Events.Clear(); }
                try { string say = c.Do(id); if (w.Cheated) did += id + " "; for (int i = 0; i < 120; i++) { run.Frame(World.Dt); w.Step(); w.Events.Clear(); } if (!Sound(run.Hero)) bad += id + " broke numbers "; if (id == "win" && (run.Act == Core.Story.Act.Play || p.Done.Count > 0 || p.Check != null)) bad += $"win: {run.Act}, {p.Done.Count} done "; } catch (Exception e) { bad += $"{id}: {e.Message} "; } Cheats.God = false;
            }
            Check($"cheats: every button in chapter {name}", bad == "", bad == "" ? "did: " + did : bad);
        }
    }
}
