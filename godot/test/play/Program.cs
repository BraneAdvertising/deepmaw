// Matches played by Core.Play.HumanPilot (a person who does not know where the food lies), nothing drawn: where is it stuck, boring, unfair?
// dotnet run -c Release --project godot/test/play -- duel|feast|free|survival [matches=12] [trace: seed]
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play;
string mode = args.Length > 0 ? args[0] : "duel"; int n = args.Length > 1 ? int.Parse(args[1]) : 12; uint one = args.Length > 2 ? uint.Parse(args[2]) : 0; CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
float longest = float.Parse(Environment.GetEnvironmentVariable("LONGEST") ?? "1850"); // a wide Free Play has no clock
if (one > 0) { Console.WriteLine(Run(one, true).Line); return; }
if (mode == "good") { foreach (float k in new[] { 0.3f, 0.85f }) { var a = new Match[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var s = Setup.Feast((uint)i + 1); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var b = new Pilot(g, k, s.Seed); while (g.Ending == Ending.None) { b.Step(w); w.Step(); w.Events.Clear(); } a[i] = g; }); Console.WriteLine($"Feast in the real town, Modes.Pilot {k}: eaten " + string.Join(' ', a.Select(g => $"{100 * g.Devoured:F0}%")) + "  R " + string.Join(' ', a.Select(g => $"{g.Hero.PeakR:F0}"))); } return; }
if (mode == "climb") { Climb(n, one); return; }
if (mode == "weak") { Weak(n); return; }
if (mode == "survival") { Foot(n); return; }
if (mode == "claws") { var k = new int[8, 5]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var s = Setup.Feast((uint)i + 1); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); int lamps = 0, total = w.Food.Count; for (int j = 0; j < total; j++) if (w.Food.Kind[j] == (byte)FoodKind.Lamp) lamps++; var g = w.Match = new Match(w, s, new Brawl(), w.Town); var b = new HumanPilot(g, s.Seed); var at = new float[5]; while (g.Ending == Ending.None) { b.Step(w); w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Unlock && e.Actor == 0 && at[e.Target] == 0) at[e.Target] = w.Time; w.Events.Clear(); } lock (Console.Out) Console.WriteLine($"seed {i + 1}: lamps in the world {lamps} of {total} things; " + string.Join("  ", Enumerable.Range(0, 5).Select(q => $"{(Power)q} level {g.Hero.Powers.Level((Power)q)} meals {g.Hero.Powers.Have((Power)q)} first at {(at[q] > 0 ? $"{at[q]:F0} s" : "never")}"))); }); return; }
if (mode == "clumsy") { Clumsy(n); return; }
if (mode == "firstclumsy") { FirstClumsy(n); return; }
if (mode == "first") { First(n, one > 0); return; }
if (mode == "camera") { Eye(n); return; }
if (mode == "hunters") { Stuck(n); return; }
if (mode == "loose") { int away = 0, wild = 0; float far = 0; for (uint i = 1; i <= n; i++) { float d = Loose(1.5f, i); if (d < 0) continue; away++; far = MathF.Max(far, d); if (d > 60) wild++; } Console.WriteLine($"tore itself out of the jaws {away} of {n} times; two seconds later more than 60 m away: {wild}, farthest {far:F0} m"); return; }
if (mode == "grab") { foreach (float rate in new[] { 4f, 5, 6, 7, 8, 9, 11 }) Console.WriteLine($"{rate} taps a second: " + string.Join("   ", new[] { 1.3f, 1.5f, 1.8f, 2.2f }.Select(q => $"{q} x its size {100 * Enumerable.Range(1, n).Count(i => Grab(q, rate, (uint)i)) / n} %"))); return; }
if (mode == "runaway") { Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var x = Fast((uint)i + 1); if (x != null) lock (Console.Out) Console.WriteLine(x); }); return; }
var r = new Out[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => r[i] = Run((uint)i + 1, false)); foreach (var x in r) Console.WriteLine(x.Line);
float Med(Func<Out, float> f) { var a = r.Select(f).OrderBy(v => v).ToArray(); return a[a.Length / 2]; }
Console.WriteLine($"== {mode}: seized {r.Sum(x => x.Seized)}, tore free {r.Sum(x => x.Freed)}; won {r.Count(x => x.G.Ending == Ending.Won)}, lost {r.Count(x => x.G.Ending == Ending.Lost)}, time {r.Count(x => x.G.Ending == Ending.Time)} of {n}; length {Med(x => x.G.Elapsed):F0} s, first meal {Med(x => x.First):F0} s, longest hunger {Med(x => x.Gap):F0} s, wedged {Med(x => x.P.Wedged):F0} times, {Med(x => x.Wedge):F0} s, end R {Med(x => x.G.Hero.PeakR):F1}");

Out Run(uint seed, bool trace)
{
    var s = mode switch { "duel" => Setup.Duel(seed, (Species)(1 + seed % 3)), "duel-easy" => Setup.Duel(seed, (Species)(1 + seed % 3), Level.Easy), "duel-hard" => Setup.Duel(seed, (Species)(1 + seed % 3), Level.Hard), "duel-brutal" => Setup.Duel(seed, (Species)(1 + seed % 3), Level.Brutal), "free-hard" => Setup.Free(seed, 3, Level.Hard), "free-easy" => Setup.Free(seed, 3, Level.Easy), "feast" => Setup.Feast(seed), "free-alone" => Setup.Free(seed, 0), _ => Setup.Free(seed, 3) };
    var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, s.Far); /* as the game does */ var g = w.Match = new Match(w, s, new Brawl(), w.Town); g.Hero.Frenzy = new Frenzy(); var p = new HumanPilot(g, seed) { Sign = Environment.GetEnvironmentVariable("SIGN") == "1" ? new Lead() : null }; var P = g.Hero;
    var o = new Out { G = g, P = p, First = -1 }; float last = 0, said = -1; int ate = 0; var time = new float[7]; float at = 0; int falls = 0, seized = 0, freed = 0; float seizedAt = -9; int hurt = 0, unlock = 0; var sizes = new List<string>(); int heard = 0;
    while (g.Ending == Ending.None && w.Time < longest)
    {
        p.Step(w); time[(int)p.Now] += World.Dt; if (p.Now == HumanPilot.Doing.Unstick) o.Wedge += World.Dt; w.Step();
        foreach (var e in w.Events) { if (e.Kind == EventKind.Seize && e.Target == P.Id) { seized++; seizedAt = w.Time; } else if (e.Kind == EventKind.Free && e.Actor == P.Id && w.Time - seizedAt < 3.6f) freed++; else if (e.Kind == EventKind.Hurt && e.Actor == P.Id) hurt++; else if (e.Kind == EventKind.Down && e.Actor == P.Id) falls++; else if (e.Kind == EventKind.Unlock && e.Actor == P.Id) unlock++; }
        w.Events.Clear(); if (P.Eaten > ate) { if (o.First < 0) o.First = w.Time; if (w.Time - last > o.Gap) { o.Gap = w.Time - last; o.GapAt = w.Time; } last = w.Time; ate = P.Eaten; }
        if (w.Time - at > 60) { at = w.Time; sizes.Add($"{P.R:F1}"); }
        while (trace && heard < g.Notices.Count) { var q = g.Notices[heard++]; Console.WriteLine($"   {q.At,5:F0} NEWS {q.What} {q.Who} {q.Whom} {q.Value:F1}"); }
        if (trace && w.Time - said > 5) { said = w.Time; var near = g.Minds.Where(q => q.M.Alive).Select(q => $"{q.M.Species} R{q.M.R:F1} hp{g.Brawl.Health(q.M.Id):F2} d{MathF.Sqrt((q.M.X - P.X) * (q.M.X - P.X) + (q.M.Z - P.Z) * (q.M.Z - P.Z)):F0}{(q.Hidden ? " hidden" : "")}"); Console.WriteLine($"{w.Time,5:F0} {p.Now,-8} R{P.R:F2} hp{g.Brawl.Health(P.Id):F2} at {P.X:F0},{P.Z:F0} y{P.Y:F1} v{P.SpeedNow:F1} eaten {P.Eaten} | {string.Join(" ; ", near)}"); }
    }
    if (w.Time - last > o.Gap) { o.Gap = w.Time - last; o.GapAt = w.Time; }
    o.Seized = seized; o.Freed = freed; o.Line = $"{seed,3} {g.Ending,-5} {g.Elapsed,5:F0} s  R {P.R:F1} peak {P.PeakR:F1} [{string.Join(' ', sizes)}] eaten {P.Eaten} first {o.First:F0}s hunger {o.Gap:F0}s@{o.GapAt:F0} world {100 * g.Devoured:F0}% kills {g.Kills[P.Id]} | falls {g.Falls[P.Id]} seized {seized} free {freed} hurt {hurt} guard {p.Guards} step {p.Steps} unseen {p.Missed} taps {p.Taps} | wedged {p.Wedged} ({o.Wedge:F0}s) unlocks {unlock} | " + string.Join(' ', Enum.GetNames<HumanPilot.Doing>().Select((k, i) => $"{k} {100 * time[i] / w.Time:F0}")) + " | " + string.Join(' ', g.Minds.Select(q => $"{q.M.Species}{(q.M.Alive ? "" : "+")} {q.M.R:F1}"));
    return o;
}

// the first four minutes of who knows nothing (HumanPilot.Lost), Free Play as the menu makes it: first bite, first growth he feels (a tenth taller), first power, the longest time without a meal, without food in sight, without anything new
void First(int n, bool say)
{
    var a = new (float bite, float grow, float power, float hunger, float blind, float dull, float sea, float r, string what)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
    {
        uint seed = (uint)i + 1; var set = new Choices(ModeKind.Free).Make(seed); var s = set.Rules; var w = new World(set); Populate.Town(w); w.Isles ??= new Isles(w, s.Far); var g = w.Match = new Match(w, s, new Brawl(), w.Town); g.Hero.Frenzy = new Frenzy(); var P = g.Hero; var b = new HumanPilot(g, seed) { Lost = true, Sign = Environment.GetEnvironmentVariable("SIGN") == "0" ? null : new Lead() };
        float bite = -1, grow = -1, power = -1, hunger = 0, blind = 0, dull = 0, fed = 0, saw = 0, news = 0, sea = 0, r0 = P.R, step = P.R, hungerAt = 0, blindAt = 0; int ate = 0, heard = 0; var kinds = new HashSet<byte>(); string what = ""; var look = new int[256];
        while (w.Time < 240 && P.Alive && g.Ending == Ending.None)
        {
            b.Step(w); w.Step(); float t = w.Time; bool fresh = false; foreach (var e in w.Events) { if (e.Kind == EventKind.Eat && e.Actor == P.Id && e.Target >= 0 && e.Target < w.Food.Count) fresh |= kinds.Add(w.Food.Kind[e.Target]); if (e.Kind == EventKind.Unlock && e.Actor == P.Id) { fresh = true; if (power < 0) power = t; what += $" {(Power)e.Target}@{t:F0}"; } } w.Events.Clear();
            if (P.Eaten > ate) { if (bite < 0) bite = t; if (t - fed > hunger) { hunger = t - fed; hungerAt = t; } fed = t; ate = P.Eaten; } if (grow < 0 && P.R > 1.1f * r0) grow = t; if (P.R > 1.25f * step) { step = P.R; fresh = true; } while (heard < g.Notices.Count) { heard++; fresh = true; } if (fresh) { dull = MathF.Max(dull, t - news); news = t; }
            if (w.Tick % 15 == 0) { if (P.Depth > 1.2f * P.R) sea += 15 * World.Dt; bool food = false; int m = w.Food.Near(P.X, P.Z, 20 + 12 * P.R, look, 0.12f * P.R); for (int k = 0; k < m && !food; k++) { int f = look[k]; food = w.Food.Alive[f] && !w.Food.Hidden[f] && !w.Food.Sunken(f, P.R) && w.Food.Want(f) <= P.MaxFood; } if (food) saw = t; else if (t - saw > blind) { blind = t - saw; blindAt = t; } }
        }
        dull = MathF.Max(dull, w.Time - news); if (w.Time - fed > hunger) { hunger = w.Time - fed; hungerAt = w.Time; } a[i] = (bite, grow, power < 0 ? 999 : power, hunger, blind, dull, sea, P.R, $"hungry till {hungerAt:F0}, blind till {blindAt:F0}, cars {P.Powers.Have(Power.Dash)} lamps {P.Powers.Have(Power.Ray)} alive {P.Powers.Have(Power.Atomic)} rubble {P.Powers.Have(Power.Stomp)};{what}");
    });
    for (int i = 0; i < n; i++) { var q = a[i]; Console.WriteLine($"{i + 1,3} bite {q.bite,4:F1}  grown {q.grow,4:F0}  power {q.power,4:F0}  hunger {q.hunger,3:F0}  no food near {q.blind,3:F0}  nothing new {q.dull,3:F0}  at sea {q.sea,3:F0} s  R {q.r:F1} | {q.what}"); }
    string M(Func<(float bite, float grow, float power, float hunger, float blind, float dull, float sea, float r, string what), float> f) { var v = a.Select(f).OrderBy(x => x).ToArray(); return $"{v[v.Length / 2]:F1} (worst {v[^1]:F1})"; } Console.WriteLine($"== first bite {M(q => q.bite)}, grown {M(q => q.grow)}, power {M(q => q.power)}, hunger {M(q => q.hunger)}, no food near {M(q => q.blind)}, nothing new {M(q => q.dull)}; R after 240 s {M(q => q.r)}");
}

// the same for the clumsy player, whom the web version plays as well (tools/test/first.js): no rivals, he walks only, does not look at signs and never goes farther than 120 m
void FirstClumsy(int n)
{
    var a = new (float bite, float grow, float power, float hunger, float blind, float dull, float r)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
    {
        uint seed = (uint)i + 1; var c = new Choices(ModeKind.Free); c["rivals"] = 0; var set = c.Make(seed); var w = new World(set); Populate.Town(w); w.Isles ??= new Isles(w, set.Rules.Far); var g = w.Match = new Match(w, set.Rules, new Brawl(), w.Town); var P = g.Hero; var b = new ClumsyPilot(P, seed); float bite = -1, grow = -1, power = 999, hunger = 0, fed = 0, blind = 0, saw = 0, dull = 0, news = 0, r0 = P.R, step = P.R; int ate = 0; var kinds = new HashSet<byte>(); var look = new int[256];
        while (w.Time < 240) { b.Step(w); w.Step(); float t = w.Time; bool fresh = false; foreach (var e in w.Events) { if (e.Kind == EventKind.Eat && e.Actor == P.Id && e.Target >= 0 && e.Target < w.Food.Count) fresh |= kinds.Add(w.Food.Kind[e.Target]); if (e.Kind == EventKind.Unlock && e.Actor == P.Id) { fresh = true; power = MathF.Min(power, t); } } w.Events.Clear(); if (P.Eaten > ate) { if (bite < 0) bite = t; hunger = MathF.Max(hunger, t - fed); fed = t; ate = P.Eaten; } if (grow < 0 && P.R > 1.1f * r0) grow = t; if (P.R > 1.25f * step) { step = P.R; fresh = true; } if (fresh) { dull = MathF.Max(dull, t - news); news = t; }
            if (w.Tick % 15 == 0) { bool food = false; int m = w.Food.Near(P.X, P.Z, 20 + 12 * P.R, look, 0.12f * P.R); for (int k = 0; k < m && !food; k++) { int f = look[k]; food = w.Food.Alive[f] && !w.Food.Hidden[f] && !w.Food.Sunken(f, P.R) && w.Food.Want(f) <= P.MaxFood; } if (food) saw = t; else blind = MathF.Max(blind, t - saw); } }
        a[i] = (bite, grow, power, MathF.Max(hunger, w.Time - fed), blind, MathF.Max(dull, w.Time - news), P.R);
    });
    string M(Func<(float bite, float grow, float power, float hunger, float blind, float dull, float r), float> f) { var v = a.Select(f).OrderBy(x => x).ToArray(); return $"{v[v.Length / 2]:F1} (worst {v[^1]:F1})"; } Console.WriteLine($"== PORT clumsy: bite {M(q => q.bite)}, grow {M(q => q.grow)}, power {M(q => q.power)}, hunger {M(q => q.hunger)}, blind {M(q => q.blind)}, dull {M(q => q.dull)}, r {M(q => q.r)}");
}

// meals a minute of a clumsy player who only walks, its size held: compare with tools/test/clumsy.js (the web version)
void Clumsy(int n)
{
    foreach (string place in new[] { "beach", "town" }) foreach (float r in new[] { 0.3f, 0.6f, 1, 2, 3 })
    {
        var a = new (int All, int Life, int People, int Ran, string What)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var w = new World(new MatchSetup { Seed = (uint)i + 1, StartR = r, Rules = Setup.Free((uint)i + 1, 1) }); Populate.Town(w); var c = w.Crowd; var g = new Rng((uint)i + 5); float x, z; if (place == "town") { int p = 0, tries = 0; do p = g.Int(c.FirstGuest); while ((c.Inside[p] != 0 || MathF.Abs(c.X[p]) > 220 || MathF.Abs(c.Z[p]) > 220) && tries++ < 999); x = c.X[p] + 6; z = c.Z[p] + 6; } else { float th = MathF.PI / 2 - 0.4f + g.Range(-0.1f, 0.1f), d = w.Island.CoastAt(th) - 10 - r; x = MathF.Cos(th) * d; z = MathF.Sin(th) * d; }
            var m = w.Add(new Monster(Species.Deepmaw, x, z, r, g.Range(0, 6.28f))); var b = new ClumsyPilot(m, (uint)i + 1); int all = 0, life = 0, people = 0, ran = 0; var k = new Dictionary<string, int>(); float mass = m.Mass;
            for (int t = 0; t < 3600; t++) { m.Mass = mass; m.R = r; m.Stomach = 0; b.Step(w); if (b.Prey >= 0 && b.Prey >= c.PersonFood[0] && b.Prey < c.PersonFood[0] + c.People && c.Fear[b.Prey - c.PersonFood[0]] > 0.3f) ran++; w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Eat && e.Actor == m.Id) { all++; var f = (FoodKind)w.Food.Kind[e.Target]; if (f == FoodKind.Person) people++; if (f is FoodKind.Person or FoodKind.Animal or FoodKind.Fish || (int)f > 15) life++; k[f.ToString()] = k.GetValueOrDefault(f.ToString()) + 1; } w.Events.Clear(); }
            a[i] = (all, life, people, ran * 100 / 3600, string.Join(' ', k.OrderByDescending(q => q.Value).Take(3).Select(q => q.Key + q.Value)));
        });
        Console.WriteLine($"PORT {place} R {r}: meals a minute {string.Join(' ', a.Select(q => q.All))} (mean {a.Average(q => q.All):F0}); alive {a.Average(q => q.Life):F0}; people {string.Join(' ', a.Select(q => q.People))} (mean {a.Average(q => q.People):F1}); walks {Growth.Speed(r):F1} m/s; prey running {a.Average(q => q.Ran):F0} % | {a[0].What}");
    }
}

// a body that moves faster than 60 m/s for a tenth of a second: what is it doing?
string Fast(uint seed)
{
    var s = Setup.Duel(seed, (Species)(1 + seed % 3)); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var b = new Brawl(); var g = w.Match = new Match(w, s, b, w.Town); var p = new HumanPilot(g, seed); int run = 0; string was = "", now = "";
    while (g.Ending == Ending.None && w.Time < 480) { p.Step(w); w.Step(); w.Events.Clear(); var P = g.Hero; float v = MathF.Sqrt((P.X - P.PrevX) * (P.X - P.PrevX) + (P.Z - P.PrevZ) * (P.Z - P.PrevZ)) * 60; string S(int i) { var a = b[i]; return $"[{a.M.Species} lock {a.Lock} t {a.LockT:F2}/{a.LockEnd:F2} push {a.LockPush:F2} freeAt {a.FreeAt:F2} holder {a.Holder} att {a.Attack} {a.Phase} down {a.Down:F2} stun {a.Stun:F2} at {a.M.X:F1},{a.M.Z:F1} knock {a.M.KnockX:F1},{a.M.KnockZ:F1} v {a.M.Vx:F1},{a.M.Vz:F1} pulls {a.Pulls}]"; } was = now; now = S(0) + S(1); if (v > 60) { if (++run == 6) return $"seed {seed} t {w.Time:F1} {v:F0} m/s {now}"; } else run = 0; }
    return null;
}
// how often a person tears itself out of the jaws: it understands after 0.25 to 0.5 s, then taps with small irregularities; full health, standing
bool Grab(float q, float rate, uint seed)
{
    var r = new Random((int)seed); var s = Setup.Duel(seed); s.Truce = 0; s.StartR = 3; s.Army = false; s.Events = false; var w = new World(seed); var b = new Brawl(); var g = new Match(w, s, b); var P = g.Hero; var o = g.Minds[0].M; o.Mass = Growth.MassOf(3 * q); o.R = o.PrevR = o.PeakR = 3 * q; w.Step(); w.Events.Clear(); P.X = P.Z = o.X = 0; o.Z = -0.75f * (o.R + P.R); o.Yaw = 0; float next = -1;
    for (int i = 0; i < 150 && P.Alive; i++) { P.In = default; if (next > 0 && w.Time >= next) { P.In.Bite = true; next = w.Time + (0.8f + 0.4f * r.NextSingle()) / rate; } w.Step(); foreach (var e in w.Events) if (e.Kind == EventKind.Seize) next = w.Time + 0.25f + 0.25f * r.NextSingle(); else if (e.Kind == EventKind.Free) return true; w.Events.Clear(); } return false;
}
// where the hero (R 3) is two seconds after it got away, or -1
float Loose(float q, uint seed)
{
    var s = Setup.Duel(seed); s.Truce = 0; s.StartR = 3; s.Army = false; s.Events = false; var w = new World(seed); var b = new Brawl(); var g = new Match(w, s, b); var P = g.Hero; var o = g.Minds[0].M; o.Mass = Growth.MassOf(3 * q); o.R = o.PrevR = o.PeakR = 3 * q; w.Step(); w.Events.Clear(); P.X = P.Z = o.X = 0; o.Z = -0.75f * (o.R + P.R); o.Yaw = 0; float x = 0, z = 0; int since = -1;
    for (int i = 0; i < 400 && since < 120; i++) { P.In = default; if (since < 0 && i % 6 == 0) P.In.Bite = true; w.Step(); if (since < 0) foreach (var e in w.Events) if (e.Kind == EventKind.Free) { since = 0; x = P.X; z = P.Z; } w.Events.Clear(); if (since >= 0) since++; } return since < 0 ? -1 : MathF.Sqrt((P.X - x) * (P.X - x) + (P.Z - z) * (P.Z - z));
}
// Feast: how long the hero has hardly any health left, and what that costs it
void Weak(int n)
{
    Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var s = Setup.Feast((uint)i + 1); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var p = new HumanPilot(g, s.Seed); float low = 0, from = -1, lost = 0, was = 0; while (g.Ending == Ending.None) { p.Step(w); w.Step(); w.Events.Clear(); if (g.Brawl.Health(0) < 0.12f) { low += World.Dt; if (from < 0) from = w.Time; } if (g.Hero.Mass < was) lost += was - g.Hero.Mass; was = g.Hero.Mass; } lock (Console.Out) Console.WriteLine($"seed {i + 1}: under 12 % health for {low:F0} of 600 s, first at {from:F0} s; the army took {lost / g.Hero.Mass:F2} times its final weight; end R {g.Hero.R:F1}, peak {g.Hero.PeakR:F1}, falls {g.Falls[0]}"); });
}
// Survival by the test runner of core/Modes, with the default setup, in the real town; street and spots as game/Modes/SurvivalGame.cs lays them
void Foot(int n)
{
    foreach (float skill in new[] { 0f, 0.3f, 0.6f, 0.9f }) { var a = new Survival[n]; var still = new float[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var s = Setup.Survival((uint)i + 1); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Survival(w, s, w.Town); Street(w, g.Person); Spots(w, g, s.Seed); var b = new Runner(g, skill, s.Seed); while (g.Ending == Ending.None && w.Time < 700) { b.Step(World.Dt); w.Step(); w.Events.Clear(); bool calm = true; foreach (var h in g.Hunters) calm &= h.State == Hunt.Feed; if (calm) still[i] += World.Dt; } a[i] = g; }); var t = a.Select(g => g.Elapsed).OrderBy(v => v).ToArray();
        Console.WriteLine($"skill {skill}: outlasted {100 * a.Count(g => g.Rescue >= 0) / n} %, helicopter {100 * a.Count(g => g.Escaped) / n} %, length {t[n / 10]:F0} / {t[n / 2]:F0} / {t[9 * n / 10]:F0} s; chases {a.Average(g => g.Chases):F1}, searches {a.Average(g => g.Searches):F1}, nobody after it {100 * still.Sum() / a.Sum(g => g.Elapsed):F0} % of the time"); }
}
// copied from game/Modes/SurvivalGame.cs (Street, Fill)
void Street(World w, Person p)
{
    var town = w.Town; float x0 = p.X, z0 = p.Z, best = 1e9f; for (int k = -Town.HalfRows; k <= Town.HalfRows; k++) for (int c = 0; c < Town.Cols; c++) { if (town.At(c, k + Town.HalfRows) == 0 && town.At(c, k + Town.HalfRows - 1) == 0) continue; float q = k * Town.PitchZ + 5, x = Math.Clamp(x0, Town.ColX(c) + 6, Town.ColX(c) + Town.BlockW - 6), d = MathF.Sqrt((x - x0) * (x - x0) + (q - z0) * (q - z0)); if (d < best && !town.Solid(x, w.Island.HeightAt(x, q) + 1, q)) { best = d; p.X = x; p.Z = q; } } p.Y = w.Island.HeightAt(p.X, p.Z);
}
void Spots(World w, Survival g, uint seed)
{
    var town = w.Town; var r = new Rng(seed + 91); for (int row = 0; row < Town.Rows; row++) for (int c = 0; c < Town.Cols; c++) { if (town.At(c, row) == 0) continue; float x0 = Town.ColX(c), kerb = Town.RowZ(row) - 1.6f; for (int k = 0; k < 3; k++) if (r.Chance(0.7f)) g.Spots.Add(new Spot { Kind = r.Chance(0.12f) ? SpotKind.RescueCar : SpotKind.Car, X = x0 + 8 + 26 * k + r.Range(0, 18), Z = kerb }); if (r.Chance(0.7f)) g.Spots.Add(new Spot { Kind = SpotKind.Lid, X = x0 + r.Range(8, 80), Z = kerb - 6.4f }); }
}
// the arm of game/Camera/ChaseCamera.cs behind the body: how often a house shortens it to so little that the eye stands in the hero's own body
void Eye(int n)
{
    foreach (var kind in new[] { "feast", "free" }) { var cnt = new long[5, 3]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var s = kind == "feast" ? Setup.Feast((uint)i + 1) : Setup.Free((uint)i + 1, 3); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var P = g.Hero; var b = new HumanPilot(g, s.Seed); float room = 1; int k = 0;
            while (g.Ending == Ending.None && w.Time < 600) { b.Step(w); float yaw = P.In.AimYaw; w.Step(); w.Events.Clear(); if (++k % 6 != 0) continue; float arm = 4.8f * P.R + 5.5f * Growth.Small(P.R), sp = MathF.Sin(0.24f), cp = MathF.Cos(0.24f), free = 1; for (int j = 1; j <= 16; j++) { float a = arm * j / 16; if (w.Town.Solid(P.X - MathF.Sin(yaw) * cp * a, P.Y + 1.35f * P.R + sp * a, P.Z - MathF.Cos(yaw) * cp * a)) { free = MathF.Max(0.22f, (j - 1) / 16f); break; } } room = free < room ? free : Num.Damp(room, free, 1.6f, 0.1f); int z = P.R < 2 ? 0 : P.R < 5 ? 1 : P.R < 10 ? 2 : P.R < 20 ? 3 : 4; lock (cnt) { cnt[z, 0]++; if (room * arm < 1.6f * P.R) cnt[z, 1]++; if (room < 0.6f) cnt[z, 2]++; } } });
        Console.WriteLine($"{kind}: " + string.Join("   ", Enumerable.Range(0, 5).Select(z => $"R {new[] { "under 2", "2 to 5", "5 to 10", "10 to 20", "over 20" }[z]}: eye within 1.6 R of the chest {100f * cnt[z, 1] / Math.Max(1, cnt[z, 0]):F1} %, arm under 60 % {100f * cnt[z, 2] / Math.Max(1, cnt[z, 0]):F0} %"))); }
}
// Survival: hunters that push against something for ten seconds and more
void Stuck(int n)
{
    int matches = 0; float all = 0, stuck = 0; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => { var s = Setup.Survival((uint)i + 1); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Survival(w, s, w.Town); Street(w, g.Person); Spots(w, g, s.Seed); var b = new Runner(g, 0.6f, s.Seed); int k = g.Hunters.Count; var ax = new float[k]; var az = new float[k]; var since = new float[k]; var sum = new float[k]; var text = new string[k];
        while (g.Ending == Ending.None && w.Time < 400) { b.Step(World.Dt); w.Step(); w.Events.Clear(); for (int j = 0; j < k; j++) { var m = g.Hunters[j].M; float d = MathF.Sqrt((m.X - ax[j]) * (m.X - ax[j]) + (m.Z - az[j]) * (m.Z - az[j])); if (d > 1.5f * m.R + 1) { ax[j] = m.X; az[j] = m.Z; if (w.Time - since[j] > 10) { sum[j] += w.Time - since[j]; } since[j] = w.Time; } else if (w.Time - since[j] > 10 && text[j] == null) text[j] = $"{m.Species} R {m.R:F1} {g.Hunters[j].State} at {m.X:F0},{m.Z:F0} from {since[j]:F0} s, wants {MathF.Sqrt(m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ):F1}"; } }
        for (int j = 0; j < k; j++) if (w.Time - since[j] > 10) sum[j] += w.Time - since[j]; lock (Console.Out) { all += k * w.Time; stuck += sum.Sum(); if (sum.Any(v => v > 30)) matches++; Console.WriteLine($"seed {i + 1}: {g.Ending} {w.Time:F0} s; on one spot " + string.Join(" / ", Enumerable.Range(0, k).Select(j => $"{sum[j]:F0} s ({text[j]})"))); } });
    Console.WriteLine($"== hunters stand on one spot {100 * stuck / all:F0} % of their time; more than 30 s in {matches} of {n} matches");
}
// the way from R 20 to the end of the cosmos alone in the world: somebody who eats what lies within thirty body radii before the eyes and otherwise walks on at random, without and with the sign (Lead)
static void Climb(int n, uint _)
{
    float[] marks = { 60, 120, 600, 2571, 20000, 55000, 400000, 1.18e6f, 1e8f, 5e8f }; foreach (bool sign in new[] { false, true })
    {
        var at = new float[n][]; var end = new float[n]; var said = new List<string>(); Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
        {
            uint seed = (uint)i + 1; var w = new World(new MatchSetup { Seed = seed }); Populate.Town(w); w.Isles ??= new Isles(w, true); var m = w.Add(new Monster(Species.Deepmaw, 300, 0, 20) { IsPlayer = true }); var lead = new Lead(); var r = new Rng(seed * 7 + 1); var near = new int[2048]; int prey = -1, mark = 0; float turn = 0, look = 0, tries = 0; at[i] = new float[marks.Length]; string was = "";
            while (w.Time < 1500 && mark < marks.Length)
            {
                var f = w.Food; if (prey >= 0 && (!f.Alive[prey] || f.Size[prey] > m.MaxFood || (tries += World.Dt) > 10)) prey = -1; if (sign) { lead.Step(w, m); if (lead.On && lead.What != was) { was = lead.What; if (i == 0) said.Add($"R {m.R:0} {was}"); } }
                if (prey < 0 && (look -= World.Dt) <= 0)
                {
                    look = 0.4f; int c = f.Near(m.X, m.Z, 30 * m.R, near, 0.1f * m.R); float best = 0; for (int k = 0; k < c; k++) { int e = near[k]; float s = f.Size[e]; if (s > 0.97f * m.MaxFood) continue; float dx = f.X[e] - m.X, dz = f.Z[e] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) > 0.9f && d > 4 * m.R) continue; float v = s / (d + 2 * m.R); if (v > best) { best = v; prey = e; } } tries = 0;
                    if (prey < 0 && r.Chance(0.15f)) turn = m.Yaw + r.Range(-1.5f, 1.5f);
                }
                float yaw = sign && lead.On ? MathF.Atan2(lead.X - m.X, lead.Z - m.Z) : prey >= 0 ? MathF.Atan2(f.X[prey] - m.X, f.Z[prey] - m.Z) : turn; m.In = default; m.In.MoveX = MathF.Sin(yaw); m.In.MoveZ = MathF.Cos(yaw); m.In.Run = true; if (w.Isles?.Skies is { Out: true } && prey >= 0) { m.In.Up = f.Y[prey] > m.Y + 0.5f * m.R; m.In.Down = f.Y[prey] < m.Y - 0.5f * m.R; }
                w.Step(); w.Events.Clear(); while (mark < marks.Length && m.R >= marks[mark]) at[i][mark++] = w.Time;
            }
            end[i] = m.R;
        });
        Console.WriteLine($"== climb, {(sign ? "with" : "without")} the sign, {n} runs of 25 minutes; reached, middle time"); for (int k = 0; k < marks.Length; k++) { var t = at.Select(a => a[k]).Where(v => v > 0).OrderBy(v => v).ToArray(); Console.WriteLine($"   R {marks[k],10:0}: {t.Length,2} of {n}{(t.Length > 0 ? $"  {t[t.Length / 2]:0} s" : "")}"); } Console.WriteLine("   ends " + string.Join(' ', end.OrderBy(v => v).Select(v => $"{v:0}"))); if (said.Count > 0) Console.WriteLine("   first run: " + string.Join(", ", said));
    }
}

class Out { public Match G; public HumanPilot P; public string Line; public float First, Gap, GapAt, Wedge; public int Seized, Freed; }
