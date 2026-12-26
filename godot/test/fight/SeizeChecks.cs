using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>Being swallowed is a fight as well: the grab before the swallow (Brawl.Seize).</summary>
static class SeizeChecks
{
    /// <summary>An eater of size q beside a prey of size 1 in a match without a truce. pull: seconds between two pulls, 0: it does not pull.</summary>
    static (Match g, World w, Brawl b, float eaten, bool seized, bool free) Meet(float q, float pull, uint seed = 3, bool preyIsHero = true, Level level = Level.Normal, float down = 0, float late = 0)
    {
        var s = Setup.Duel(seed, Species.Gormaul, level); s.Truce = 0; s.StartR = 3; s.Army = false; s.Events = false; var w = new World(seed); var b = new Brawl(); var g = new Match(w, s, b); var rival = g.Minds[0].M; var prey = preyIsHero ? g.Hero : rival; var eater = preyIsHero ? rival : g.Hero;
        eater.Mass = Growth.MassOf(3 * q); eater.R = eater.PrevR = eater.PeakR = 3 * q; w.Step(); w.Events.Clear(); if (down > 0) { b[prey.Id].Down = down; b[prey.Id].Falls = 1; b[prey.Id].Health = 0; } prey.X = 0; prey.Z = 0; eater.X = 0; eater.Z = -0.75f * (eater.R + prey.R); eater.Yaw = 0; bool seized = false, free = false; float at = 0, next = 0, t0 = w.Time;
        if (late > 0) next = 1e9f; for (int i = 0; i < 260 && prey.Alive && !free; i++) { if (pull > 0 && w.Time >= next) { prey.In.Bite = true; next = w.Time + pull; } if (!preyIsHero) eater.In = default; w.Step(); foreach (var e in w.Events) { if (e.Kind == EventKind.Seize) { seized = true; at = w.Time; if (late > 0) next = at + late; } if (e.Kind == EventKind.Free) free = true; } w.Events.Clear(); if (!seized) { eater.X = 0; eater.Z = -0.75f * (eater.R + prey.R); eater.Yaw = 0; prey.X = prey.Z = 0; } }
        return (g, w, b, prey.Alive ? -1 : w.Time - (at > 0 ? at : t0), seized, free);
    }
    static (bool hope, bool free) Hoping(float q, uint seed)
    {
        var s = Setup.Duel(seed, Species.Gormaul); s.Truce = 0; s.StartR = 3; s.Army = s.Events = false; var w = new World(seed); var b = new Brawl(); var g = new Match(w, s, b); var P = g.Hero; var o = g.Minds[0].M; o.Mass = Growth.MassOf(3 * q); o.R = o.PrevR = o.PeakR = 3 * q; w.Step(); w.Events.Clear(); bool hope = false; float next = 1e9f;
        for (int i = 0; i < 260 && P.Alive; i++) { if (next > 1e8f) { P.X = P.Z = o.X = 0; o.Z = -0.75f * (o.R + P.R); o.Yaw = 0; } P.In = default; if (w.Time >= next) { P.In.Bite = true; next += 0.1f; } w.Step(); foreach (var e in w.Events) { if (e.Kind == EventKind.Seize) { hope = b[P.Id].Hope(b[o.Id].Hold); next = w.Time + 0.35f; } if (e.Kind == EventKind.Free) return (hope, true); } w.Events.Clear(); } return (hope, false);
    }
    public static void Run(Action<string, bool, string> Check)
    {
        {
            /* one stands, the other walks into its back from the side, from behind and slantwise: how near does it get to the middle of the trunk? */
            float least = 9; string who = ""; foreach (Species x in Enum.GetValues<Species>()) foreach (float from in new[] { MathF.PI / 2, 2.3f, MathF.PI })
            {
                var w = new World(11); var o = w.Add(new Monster(x, 0, 0, 6)); float tx = 0, tz = -o.Behind; var m = w.Add(new Monster(Species.Ferrox, tx + MathF.Sin(from) * 30, tz + MathF.Cos(from) * 30, 6, from + MathF.PI));
                for (int i = 0; i < 300; i++) { o.Yaw = 0; tx = o.X; tz = o.Z - o.Behind; float dx = tx - m.X, dz = tz - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); m.In.MoveX = dx / d; m.In.MoveZ = dz / d; w.Step(); w.Events.Clear(); dx = o.X - m.X; dz = o.Z - o.Behind - m.Z; d = MathF.Sqrt(dx * dx + dz * dz) / 12; if (d < least) { least = d; who = $"{x} from {from:F1}"; } }
            }
            Check("bodies: nobody walks into another one's back", least > 0.5f, $"nearest {least:F2} of both radii ({who})");
        }
        { var r = Meet(1.5f, 0); Check("grab: a smaller one is held for nearly two seconds, then swallowed", r.seized && r.eaten is > 1.6f and < 2.1f, $"{r.eaten:F2} s"); }
        {
            /* as people tap: six times a second, 0.25 to 0.5 s after the jaws have closed (play lane, docs/PLAYTEST_PORT.md no. 1) */
            float Out(float q, float down = 0, float rate = 6) { int n = 0; for (uint i = 1; i <= 300; i++) if (Meet(q, 1 / rate, i, down: down, late: 0.25f + 0.25f * (i % 11) / 10).free) n++; return n / 300f; }
            float a = Out(1.3f), b = Out(1.5f), c = Out(2.1f), d = Out(1.3f, 6), slow = Out(1.3f, 0, 4); Check("grab: six taps a second get out one time in two, one in four from a bigger one, hardly ever from one twice as big", a is > 0.4f and < 0.65f && b is > 0.17f and < 0.35f && c < 0.05f, $"1.3 times {a:P0}, 1.5 times {b:P0}, 2.1 times {c:P0}; lying beaten {d:P0}; four taps a second {slow:P0}");
            Check("grab: one who lies beaten has a chance too, a smaller one", d > 0.08f && d < 0.8f * a, $"{d:P0}");
        }
        {
            /* the screen asks for taps only where eight a second can do it */
            int asked = 0, silent = 0, lied = 0; foreach (float q in new[] { 1.3f, 1.6f, 2, 2.6f, 3.2f, 4 }) for (uint i = 1; i <= 25; i++) { var v = Hoping(q, i); if (v.hope) { asked++; if (!v.free) lied++; } else silent++; }
            Check("grab: the screen asks for taps only where they help", asked > 25 && silent > 50 && lied <= asked / 12, $"asked {asked}, did not ask {silent}; asked and ten taps a second were not enough {lied}");
        }
        { var r = Meet(1.5f, 0.09f); Check("grab: who pulls hard enough gets away, hurt but alive", r.free && r.eaten < 0 && r.b.Health(0) is > 0.1f and < 1, $"health {r.b.Health(0):F2}"); for (int i = 0; i < 150; i++) { r.w.Step(); r.w.Events.Clear(); } Check("grab: and is not seized again at once", r.g.Hero.Alive, ""); }
        {
            var r = Meet(1.5f, 0.09f); float fast = 0; int frees = 0; for (int i = 0; i < 120; i++) { r.w.Step(); foreach (var e in r.w.Events) if (e.Kind == EventKind.Free) frees++; r.w.Events.Clear(); foreach (var m in r.w.Monsters) fast = MathF.Max(fast, MathF.Sqrt((m.X - m.PrevX) * (m.X - m.PrevX) + (m.Z - m.PrevZ) * (m.Z - m.PrevZ)) / World.Dt / m.R); }
            Check("grab: tearing free happens once, and throws nobody across the town", r.free && frees == 0 && fast < 15, $"got loose: {r.free}; told a second time {frees} times; thrown at {fast:F1} radii a second at most (limit 15)");
        }
        {
            /* finishers: each species its own, about three seconds, and whoever hits the eater saves the other one */
            string info = ""; bool good = true; foreach (Species x in Enum.GetValues<Species>())
            {
                (float t, bool alive, Finish way, int rooms) End(bool help)
                {
                    var su = Setup.Duel(5, Species.Gormaul); su.Hero = x; su.Truce = 0; su.StartR = 4; su.Army = su.Events = su.Hunters = false; var w = new World(5); var b = new Brawl(); var g = new Match(w, su, b); var e = g.Hero; var p = g.Minds[0].M; var third = help ? w.Add(new Monster(Species.Deepmaw, 0, 0, 4)) : null; if (help) b.Enter(third, Skill.Of(Level.Normal), false); w.Step(); w.Events.Clear();
                    g.Falls[p.Id] = 2; b[p.Id].Down = 6; b[p.Id].FallTime = 0.5f; e.X = e.Z = 0; e.Yaw = 0; p.X = 0; p.Z = 6; p.Yaw = MathF.PI; if (help) { third.X = -1.7f * e.R; third.Z = -e.Behind; third.Yaw = MathF.PI / 2; } float at = -1; Finish way = Finish.None;
                    for (int i = 0; i < 360 && p.Alive; i++) { e.In = default; if (help) { third.In = default; third.In.Bite = at > 0 && w.Time > at + 0.5f; } w.Step(); foreach (var q in w.Events) if (q.Kind == EventKind.Seize && at < 0) { at = w.Time; way = b[e.Id].Finish; } w.Events.Clear(); if (help && b[p.Id].Holder < 0 && at > 0 && w.Time > at + 0.2f) break; } return (w.Time - at, p.Alive, way, 0);
                }
                var r = End(false); var s = End(true); good &= !r.alive && r.t is > 2.8f and < 3.3f && r.way != Finish.None && s.alive && s.t < 2.6f; info += $"{x} {r.way} {r.t:F1} s, saved after {s.t:F1} s{(s.alive ? "" : " NOT")}; ";
            }
            Check("finishers: one of its own per species, three seconds, broken off by a blow", good, info);
        }
        { var r = Meet(4.5f, 0.08f); Check("grab: far too big: no chance", r.eaten > 0 && !r.free, ""); }
        { var r = Meet(9, 0.08f); Check("grab: a morsel goes down at once", r.eaten is >= 0 and < 0.2f && !r.seized, $"{r.eaten:F2} s"); }
        { int Away(Level l, float down) => Enumerable.Range(1, 300).Count(i => Meet(1.4f, 0, (uint)i, false, l, down).free); int e = Away(Level.Easy, 0), h = Away(Level.Brutal, 0), d = Away(Level.Brutal, 3); Check("grab: rivals get away now and then, the better ones more often, a beaten one never", e is > 2 and < 45 && h > e && h < 100 && d == 0, $"Easy {e / 3f:F0} %, Brutal {h / 3f:F0} %, beaten {d}"); }
    }
}
