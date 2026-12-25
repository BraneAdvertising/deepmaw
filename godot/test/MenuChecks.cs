using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>What the page at the end says was eaten (Powers.Menu).</summary>
static class MenuChecks
{
    public static void Run()
    {
        var s = Setup.Feast(3); s.StartR = 6; var w = new World(3); Populate.Town(w); var g = new Match(w, s, new Brawl()); var p = new Pilot(g, 0.6f, 3); while (g.Elapsed < 90 && g.Ending == Ending.None) { p.Step(w); w.Step(); w.Events.Clear(); }
        var m = g.Hero.Powers.Menu; int all = m.Sum() - m[(int)Powers.Meal.Storeys]; Check("menu: what was eaten is told by kind, never more than was eaten", all > 0.95f * g.Hero.Eaten && all <= g.Hero.Eaten && m[(int)Powers.Meal.Islands] == 0 && m[(int)Powers.Meal.Worlds] == 0, $"{g.Hero.Eaten} eaten: " + string.Join(", ", Enum.GetNames<Powers.Meal>().Select((n, i) => $"{m[i]} {n}")));
    }
}
