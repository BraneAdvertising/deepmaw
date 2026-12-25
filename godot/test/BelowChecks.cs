using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The sign of what comes out of the water (core/Play/Below.cs).</summary>
static class BelowChecks
{
    static (World w, Match g, Monster me, Monster it) Sea(float r)
    {
        var s = Setup.Free(5, 1); s.StartR = r; s.Truce = 0; s.Army = s.Events = false; var w = new World(new MatchSetup { Rules = s }); Populate.Town(w); w.Isles = new Isles(w, true); var g = w.Match = new Match(w, s, new Brawl(), w.Town); Put(w, g.Hero, r < 20 ? 900 : 5000); Put(w, g.Minds[0].M, (r < 20 ? 900 : 5000) + 60 * r); return (w, g, g.Hero, g.Minds[0].M);
    }
    static void Put(World w, Monster m, float d) { m.X = m.PrevX = w.Island.CoastAt(0) + d; m.Z = m.PrevZ = 0; m.Y = m.PrevY = -1.25f * m.R; m.In = default; }
    /// <summary>The deepest water within 60 km along sixteen ways.</summary>
    static (float x, float z, float deep) Deepest(World w) { float bx = 0, bz = 0, b = 0; for (int k = 0; k < 16; k++) for (float d = 1000; d < 60000; d += 250) { float x = MathF.Cos(k * Num.Tau / 16) * d, z = MathF.Sin(k * Num.Tau / 16) * d, h = -w.Island.HeightAt(x, z); if (h > b) (bx, bz, b) = (x, z, h); } return (bx, bz, b); }
    static int Mauls(World w, Monster me) { int n = w.Events.Count(e => e.Kind == EventKind.Maul && e.Target == me.Id); w.Events.Clear(); return n; }
    public static void Run()
    {
        foreach (var (r, kind) in new[] { (0.25f, Beast.BullShark), (2f, Beast.Megatooth), (40, Beast.ColossalSquid), (55, Beast.ColossalSquid) }) /* the sea is 600 m deep at most: larger ones than R 57 no beast of it hunts, only rivals */
        {
            var (w, g, me, it) = Sea(r); float deep = 0; if (r > 50) { var q = Deepest(w); deep = q.deep; me.X = me.PrevX = q.x; me.Z = me.PrevZ = q.z; } var b = new Below(); for (int i = 0; i < 60; i++) { w.Step(); w.Events.Clear(); b.Look(w, me, g.Hunters, 0); } bool calm = !b.On; g.Hunters.Meet(kind, me); float on = -1, soon = -1, bit = -1; int m = 0, told = 0; float near0 = 0, most = 0; for (int i = 0; i < 60 * 40 && bit < 0; i++) { w.Step(); m += Mauls(w, me); b.Look(w, me, g.Hunters, m); if (b.On && on < 0) { on = i / 60f; near0 = b.Near; } if (b.Soon && soon < 0) soon = i / 60f; most = MathF.Max(most, b.Near); if (b.Bites > told) { told = b.Bites; bit = i / 60f; } }
            bool past = true; if (bit >= 0) { for (int i = 0; i < 20; i++) { w.Step(); m += Mauls(w, me); b.Look(w, me, g.Hunters, m); } past = !b.On; }
            Check($"below: a {kind} comes for the hero of R {r}: told at once, before the bite and at the bite", calm && on is >= 0 and < 0.2f && soon > on && (bit < 0 || bit > soon + 0.5f) && most > near0 && b.Hunts == 1 && past, $"told after {on:0.00} s, about to bite {soon:0.0}, bitten {bit:0.0}, near {near0:0.00} to {most:0.00}, hunts {b.Hunts}, fin {b.Fin}{(deep > 0 ? $", water {deep:0} m deep" : "")}");
        }
        {
            var (w, g, me, it) = Sea(2); Put(w, it, 900 + 12); var b = new Below(); g.Hunters.Meet(Beast.Megatooth, it); int seen = 0, after = 0; for (int i = 0; i < 60 * 12; i++) { if (g.Minds[0].Prey == me.Id) after++; w.Step(); w.Events.Clear(); b.Look(w, me, g.Hunters, 0); if (b.On && !(g.Minds[0].Prey == me.Id)) seen++; } Check("below: a hunt on somebody else close by is not told", seen == 0 && g.Hunters.All.Any(h => h.Target == it.Id), $"{seen} pictures, {after} in which the rival itself was after the hero");
        }
        foreach (float r in new[] { 2f, 200 })
        {
            var (w, g, me, it) = Sea(r); var b = new Below(); it.X = it.PrevX = me.X + 15 * r; it.Z = it.PrevZ = me.Z; w.Step(); w.Events.Clear(); it.Sunk = 1.5f * r; it.Y = it.PrevY = -3 * r; g.Minds[0].After(me, false); b.Look(w, me, g.Hunters, 0); bool rival = b.On && !b.Fin; it.Sunk = 0; b.Look(w, me, g.Hunters, 0); bool open = b.On; it.Sunk = 1.5f * r; me.Depth = 0; b.Look(w, me, g.Hunters, 0); Check($"below: at R {r} a rival under water that is after the hero is told; one at the surface, or a hero on land, is not", rival && !open && !b.On, $"{rival} {open} {b.On}");
        }
        {   /* on a guest's PC there are no minds: the way it swims has to do */
            var w = new World(5); w.Fights = new Brawl(); var me = w.Add(new Monster(Species.Deepmaw, 1500, 0, 2) { IsPlayer = true, Depth = 60 }); var it = w.Add(new Monster(Species.Skritch, 1548, 0, 2) { Sunk = 3 }); w.Fights.Enter(me, Skill.EasyOne, false); w.Fights.Enter(it, Skill.EasyOne, false); var b = new Below(); float v = Growth.Speed(2), here = -1, past = -1; for (int i = 0; i < 120; i++) { w.At(i); me.Depth = 60; it.Vx = -v; it.X -= v / 60; b.Look(w, me, null, 0); if (b.On && here < 0) here = i / 60f; } var c = new Below(); it.X = 1540; it.Z = -20; for (int i = 120; i < 240; i++) { w.At(i); it.Vx = 0; it.Vz = v; it.Z += v / 60; c.Look(w, me, null, 0); if (c.On && past < 0) past = i / 60f; }
            Check("below: on a guest's PC one that swims straight here is told, one that swims past is not", here is > 0 and < 1 && past < 0, $"after {here:0.00} s; past {past}");
        }
    }
}
