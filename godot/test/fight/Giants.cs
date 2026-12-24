using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>Fights at every size, on land and in the open sea: does weight, reach and push still fit? `-- giants` prints the table.</summary>
static class Giants
{
    static Monster New(Species s, float x, float z, float r, float yaw, bool player) { var m = new Monster(s, x, z, 0.8f * r, yaw) { IsPlayer = player, R = r, PrevR = r, PeakR = r, Mass = Growth.MassOf(r), Form = Growth.Form(r) }; foreach (var p in new[] { Power.Ray, Power.Sweep, Power.Dash, Power.Stomp }) m.Powers.SetLevel(p, 1); return m; }
    /// <summary>A plain for them alone, or the open sea far from any beach.</summary>
    public static (World w, Brawl b) Place(uint seed, Species a, Species c, float ra, float rb, float gap, bool sea, bool minds)
    {
        var w = new World(seed); var b = new Brawl(); float x = sea ? w.Island.R0 + 9000 : 0; var A = w.Add(New(a, x, 0, ra, 0, !minds)); var B = w.Add(New(c, x, gap * ra, rb, MathF.PI, !minds)); var s = Skill.Of(Level.Normal); b.Enter(A, s, minds); b.Enter(B, s, minds); if (minds) { b.Fight(0, 1); b.Fight(1, 0); } w.Systems.Add(b); return (w, b);
    }
    public static float Gap(World w) { var a = w.Monsters[0]; var o = w.Monsters[1]; return MathF.Sqrt((a.X - o.X) * (a.X - o.X) + (a.Z - o.Z) * (a.Z - o.Z)); }
    /// <summary>One attack by hand: how long it takes, how far the other one is pushed in its own radii, how long that takes, health lost.</summary>
    public static (float time, float push, float hurt, float fast) One(string what, float r, float q, bool sea)
    {
        var (w, b) = Place(3, Species.Deepmaw, Species.Gormaul, r, r * q, what == "dash" ? 2.4f + 0.9f * q : 1.2f + 0.8f * q, sea, false); for (int i = 0; i < 90; i++) { w.Step(); w.Events.Clear(); }
        var a = b[0]; var v = b[1]; float x = v.M.X, z = v.M.Z, t = 0, fast = 0; ref var c = ref a.M.In; if (what == "bite") c.Bite = true; if (what == "sweep") c.Sweep = true; if (what == "dash") { c.Dash = true; c.MoveZ = 1; } if (what == "stomp") c.Stomp = true;
        for (int i = 0; i < 480; i++) { w.Step(); if (what == "dash" && i == 0) a.M.In = default; w.Events.Clear(); bool busy = a.Attack != Attack.None || a.SweepT >= 0 || a.DashT > 0 || a.Stomping; if (busy) t = (i + 1) * World.Dt; float vx = (v.M.X - v.M.PrevX) / World.Dt, vz = (v.M.Z - v.M.PrevZ) / World.Dt; fast = MathF.Max(fast, MathF.Sqrt(vx * vx + vz * vz)); }
        return (t, MathF.Sqrt((v.M.X - x) * (v.M.X - x) + (v.M.Z - z) * (v.M.Z - z)) / v.M.R, 1 - v.Health, fast / v.M.R);
    }
    public static (float len, float undecided, float near, float hits, float falls, float rays, float leaps, bool sane, float quiet) Duels(float r, bool sea, int n)
    {
        var all = new (float len, bool none, float near, int hits, int falls, int rays, int leaps, bool sane, float quiet)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var (w, b) = Place((uint)i + 1, (Species)(i % 4), (Species)((i / 4 + i + 1) % 4), r, r, 7, sea, true); bool over = false, sane = true; float near = 0, since = 0, quiet = 0; int rays = 0, leaps = 0;
            while (w.Time < 360 && !over)
            {
                w.Step(); foreach (var e in w.Events) { if (e.Kind == EventKind.Ray) rays++; if (e.Kind == EventKind.Dash) leaps++; if (e.Kind is EventKind.Hurt or EventKind.Tear) { quiet = MathF.Max(quiet, w.Time - since); since = w.Time; } } w.Events.Clear(); if (Gap(w) < 4 * r) near += World.Dt;
                for (int k = 0; k < 2; k++) { sane &= float.IsFinite(b[k].M.X + b[k].M.Z + b[k].M.Y + b[k].M.R + b[k].Health); if (b[k].Falls >= 3) over = true; }
            }
            all[i] = (w.Time, !over, near / w.Time, b.Hits[0] + b.Hits[1], b[0].Falls + b[1].Falls, rays, leaps, sane, quiet);
        });
        float M(Func<(float len, bool none, float near, int hits, int falls, int rays, int leaps, bool sane, float quiet), float> f) { var l = all.Select(f).OrderBy(x => x).ToList(); return l[l.Count / 2]; }
        return (M(x => x.len), all.Count(x => x.none) / (float)n, M(x => x.near), M(x => x.hits), M(x => x.falls), M(x => x.rays / x.len * 60), M(x => x.leaps / x.len * 60), all.All(x => x.sane), M(x => x.quiet));
    }
    /// <summary>The army against one that stands on the first island: health after two minutes, hits, and whether anything drives once the island has been swallowed.</summary>
    public static (float health, int hits, int ground, int groundAfter, int air) Troops(float r)
    {
        var w = new World(2); var b = new Brawl(); w.Systems.Add(b); var isles = w.Isles = new Isles(w, true); var a = new Army(w, b, null); w.Systems.Add(a); var m = w.Add(New(Species.Deepmaw, 0, 0, r, 0, true)); b.Enter(m, Skill.Of(Level.Normal), false); int hits = 0;
        for (int i = 0; i < 60 * 120; i++) { w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Impact && e.Target == m.Id) hits++; w.Events.Clear(); } int Ground() => a.Units.Count(u => u.Live && u.Kind is Unit.Patrol or Unit.Tank or Unit.Launcher && u.Live) + a.Soldiers.Count(x => x.Live); int g = Ground(); float h = b[0].Health;
        w.Food.Alive[isles.Home] = false; for (int i = 0; i < 60 * 30; i++) { w.Step(); w.Events.Clear(); } return (h, hits, g, Ground(), a.Units.Count(u => u.Live && u.Kind is Unit.Gunship or Unit.Jet && u.Live));
    }
    public static void Run(Action<string, bool, string> Check)
    {
        var s = One("sweep", 8, 1, false); var g = One("sweep", 80, 1, false); Check("giants: knocked as far in their own lengths, but at half the speed", MathF.Abs(g.push - s.push) < 0.3f * s.push && g.fast < 0.65f * s.fast, $"R 8 {s.push:F1} R at {s.fast:F1} R/s, R 80 {g.push:F1} R at {g.fast:F1} R/s");
        {
            /* docs/REVIEW_DEC24.md, A: "missed" was the number 1e9, and from R 8e7 on a ray is longer than that */
            var (w, b) = Place(3, Species.Deepmaw, Species.Gormaul, 3e8f, 3e8f, -4, true, false); var P = w.Monsters[0]; var o = w.Monsters[1]; bool hit = false; for (int i = 0; i < 180; i++) { P.In = default; P.In.Breath = i > 5; P.In.AimYaw = 0; P.Yaw = 0; w.Step(); w.Events.Clear(); hit |= b[0].Beam.Lit && b[0].Beam.Hit == 1; } Check("giants: a ray of R 3e8 does not hit who stands behind it", !hit && b[0].RayTime > 0, $"health behind {b[1].Health:F2}, fired {b[0].RayTime:F1} s");
        }
        var sea = Duels(8, true, 24); var big = Duels(150, true, 24); Check("sea: two that swim fight each other, neither turns home in the middle of it", sea.near > 0.7f && sea.undecided < 0.25f && big.near > 0.65f && big.sane && sea.sane, $"R 8 near each other {sea.near:P0}, undecided {sea.undecided:P0}; R 150 {big.near:P0}, {big.undecided:P0}");
        var t = Troops(60); Check("army: hardly scratches R 60, and nothing drives on an island that has been swallowed", t.health > 0.8f && t.ground > 0 && t.groundAfter == 0, $"health {t.health:F2} after {t.hits} hits; {t.ground} on the ground, {t.groundAfter} after it was swallowed, {t.air} in the air");
    }
    public static void Print(int n)
    {
        foreach (float r in new[] { 60f, 120, 300 }) Console.WriteLine($"army against R {r}: {Troops(r)}");
        foreach (bool sea in new[] { false, true }) foreach (float r in new[] { 8f, 20, 60, 300 })
        {
            var d = Duels(r, sea, n); Console.WriteLine($"{(sea ? "sea " : "land")} R {r,3}: three falls in {d.len:F0} s, undecided {d.undecided:P0}, near {d.near:P0}, hits {d.hits}, rays {d.rays:F1} and leaps {d.leaps:F1} a minute, longest quiet {d.quiet:F0} s, sane {d.sane}, walks {Growth.Speed(r) / r:F2} R/s");
            foreach (float q in new[] { 1f, 0.5f, 2 }) Console.WriteLine($"      against {q} times: " + string.Join("   ", new[] { "bite", "sweep", "dash", "stomp" }.Select(k => { var o = One(k, r, q, sea); return $"{k} {o.time:F1} s, push {o.push:F1} R at {o.fast:F1} R/s, hurt {o.hurt:F2}"; })));
        }
    }
}
static class GiantTrace
{
    public static void Run(float r, uint seed)
    {
        var (w, b) = Giants.Place(seed, Species.Deepmaw, Species.Gormaul, r, r, 7, true, true); float said = 0; for (int i = 0; i < 60 * 300; i++) { w.Step(); foreach (var e in w.Events) if (e.Kind is not (EventKind.Step or EventKind.Splash)) Console.Write($"{e.Kind} "); w.Events.Clear(); if (w.Time - said > 3) { said = w.Time; Console.WriteLine(); Console.Write($"{w.Time,4:F0} gap {Giants.Gap(w) / r:F1} "); for (int k = 0; k < 2; k++) { var m = b[k].M; Console.Write($"| {b.Say(k)} y {m.Y / r:F1} depth {m.Depth / r:F1} sunk {m.Sunk / r:F1} v {m.SpeedNow / r:F2} air {m.Air} x {m.X:F0} z {m.Z:F0} hp {b[k].Health:F2} "); } } } Console.WriteLine();
    }
}
