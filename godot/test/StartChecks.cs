using System; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The first two and a half minutes of who knows nothing, Free Play as the menu makes it (more of it: test/play -- first 20).</summary>
static class StartChecks
{
    static (float grow, float power, float hunger, float blind) Play(uint seed, bool sign)
    {
        var set = new Choices(ModeKind.Free).Make(seed); var w = new World(set); Populate.Town(w); w.Isles ??= new Isles(w, set.Rules.Far); var g = w.Match = new Match(w, set.Rules, new Brawl(), w.Town); var P = g.Hero; var b = new HumanPilot(g, seed) { Lost = true, Sign = sign ? new Lead() : null }; float grow = 999, power = 999, hunger = 0, fed = 0, blind = 0, saw = 0, r0 = P.R; int ate = 0; var look = new int[256];
        while (w.Time < 150 && P.Alive)
        {
            b.Step(w); w.Step(); float t = w.Time; foreach (var e in w.Events) if (e.Kind == EventKind.Unlock && e.Actor == P.Id) power = MathF.Min(power, t); w.Events.Clear(); if (P.R > 1.1f * r0) grow = MathF.Min(grow, t); if (P.Eaten > ate) { hunger = MathF.Max(hunger, t - fed); fed = t; ate = P.Eaten; }
            if (w.Tick % 30 != 0) continue; int m = w.Food.Near(P.X, P.Z, 20 + 12 * P.R, look, 0.12f * P.R); bool food = false; for (int k = 0; k < m && !food; k++) food = w.Food.Alive[look[k]] && !w.Food.Hidden[look[k]] && !w.Food.Sunken(look[k], P.R) && w.Food.Want(look[k]) <= P.MaxFood; if (food) saw = t; else blind = MathF.Max(blind, t - saw);
        }
        return (grow, power, MathF.Max(hunger, w.Time - fed), blind);
    }
    public static void Run()
    {
        var a = new (float grow, float power, float hunger, float blind)[8]; Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => a[i] = Play((uint)i + 1, true)); string Say(Func<(float grow, float power, float hunger, float blind), float> f) => string.Join(' ', a.Select(q => $"{f(q):0}"));
        Check("start: a newcomer feels himself grow within 30 s", a.Count(q => q.grow < 30) >= 7, Say(q => q.grow)); Check("start: his first power within two minutes", a.All(q => q.power < 120), Say(q => q.power)); Check("start: never more than 25 s without food in sight or a meal", a.All(q => q.blind < 25 && q.hunger < 25), $"{Say(q => q.blind)}; without a meal {Say(q => q.hunger)}");
        var w = new World(new Choices(ModeKind.Free).Make(5)); Populate.Town(w); int high = 0, all = 0; for (int i = 0; i < w.Life.All.Count; i++) if (w.Life.All[i] is { High: 1, Kind: SeaLife.Kind.Shoal }) { all++; if (w.Life.Place(i, 30).Y > -4.4f /* as deep as the jaws of a swimmer of R 1.1 reach */) high++; } Check("start: shoals close under the surface off the shore", all > 40 && high == all, $"{high} of {all}");
        var s = new World(5); Populate.Town(s); Check("start: only where a match from the menu begins", s.Life.All.All(q => q.High < 1), "");
    }
}
