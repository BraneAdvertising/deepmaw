using System; using System.Collections.Generic; using System.Linq; using System.Text;
using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play;

/// <summary>
/// How long each doubling of R takes in Free Play as it is shipped, beside the web (docs/WEB_MEASURES.md, "Growing"): pace [seeds] [skill|human] [from R] [to R]. A doubling in which a rival was swallowed is counted apart.
/// blind: longest time with nothing in sight that fits into the jaws and is worth a bite (0.15 to 1.25 R, no further than 60 R, large enough to be seen), and no house that can be bitten.
/// </summary>
static class Pace
{
    /// <summary>Seconds the web needs from one R to the next (its middle runs), spread evenly over the doublings between.</summary>
    static readonly (float a, float b, float s)[] Web = { (0.3f, 0.6f, 53), (0.6f, 1, 36), (1, 2, 49), (2, 4, 57), (4, 8, 54), (8, 20, 90), (20, 50, 82), (50, 110, 114), (110, 300, 109), (300, 1000, 117), (1000, 1e4f, 174), (1e4f, 1e5f, 148), (1e5f, 1.3e6f, 178) };
    public static float WebSeconds(float a, float b) { float s = 0; foreach (var w in Web) { float lo = Math.Max(a, w.a), hi = Math.Min(b, w.b); if (hi > lo) s += w.s * (float)(Math.Log(hi / lo) / Math.Log(w.b / w.a)); } return s; }
    public sealed class Leg { /* seconds a rival within 14 sizes spent on each wish; flesh lost, as a share of the body at the start of the doubling; the player's own doings */ public readonly float[] Wishes = new float[8], Doing = new float[8]; public float Lost, End, After, Hunted, Early /* as Clinch, while the player is below R 50 */, Clinch; /* longest time one rival stays on the player, breaks under 6 s included */ /* seconds: a rival near is after the player; the player runs at one that is not */ public int Falls; public float Seconds, Blind, Hungry, Full, Near; public bool Rival, Fell, Stuck; /* a rival eaten, close by for a good part of the time, or a fall: then it is not food it waits for */ public bool Contest => Rival || Fell || Near > 0.15f * Seconds; }
        static bool InSight(World w, Monster h, int[] near)
    {
        var f = w.Food; float far = 60 * h.R; int n = f.Near(h.X, h.Z, far, near, 0.15f * h.R); bool space = w.Isles.Skies.Out;
        for (int k = 0; k < n; k++) { int i = near[k]; float s = f.Size[i]; if (s < 0.15f * h.R || f.Want(i) > h.MaxFood || !space && (f.Kind[i] == (byte)Skies.OrbFood || f.Kind[i] == (byte)Skies.EarthFood) || f.Sunken(i, h.R)) continue; float dx = f.X[i] - h.X, dz = f.Z[i] - h.Z; if (s > 0.004f * (MathF.Sqrt(dx * dx + dz * dz) + 3 * h.R)) return true; }
        if (h.R >= Breaking.BiteR && h.R < 60) for (int i = 0; i < w.Town.Buildings.Count; i++) { var b = w.Town.Buildings[i]; if (b.H <= 0.3f * h.R || i >= w.Town.Here && b.Down > 0) continue; float dx = b.X - h.X, dz = b.Z - h.Z; if (dx * dx + dz * dz < 900 * h.R * h.R && !(w.Breaking.Houses.TryGetValue(i, out var o) && o.Count == 0)) return true; }
        return false;
    }
    /// <summary>For the trace (PACE=seed): the nearest three mouthfuls that count, and what stands of the town.</summary>
    public static string Census(uint seed)
    {
        var s = Setup.Free(seed, 2, Level.Normal); var w = new World(new MatchSetup { Seed = seed, Rules = s }); Populate.Town(w); w.Isles = new Isles(w, s.Far); var f = w.Food; var b = new StringBuilder($"seed {seed}: kind, number, middle size, middle share of a full mouthful of its size, all together as mass of a body of R\n");
        foreach (var k in Enumerable.Range(0, f.Count).Where(i => f.Size[i] < 60).GroupBy(i => f.Kind[i]).OrderBy(k => k.Key)) { var z = k.OrderBy(i => f.Size[i]).ToArray(); int m = z[z.Length / 2]; b.Append($"   {k.Key} {(FoodKind)k.Key}: {z.Length}, {f.Size[m]:F2} m, {f.Mass[m] / Growth.MassOf(f.Size[m]):F3}, R {Growth.RadiusOf(z.Sum(i => f.Mass[i])):F1}\n"); }
        foreach (var (lo, hi) in new[] { (6f, 15f), (10f, 25f), (16f, 38f), (24f, 60f), (40f, 100f), (60f, 150f), (90f, 220f) }) { var v = Enumerable.Range(0, f.Count).Where(i => f.Kind[i] is 17 or 19 or 20 or 18 && f.Size[i] >= lo && f.Size[i] <= hi).Select(i => MathF.Sqrt(f.X[i] * f.X[i] + f.Z[i] * f.Z[i])).OrderBy(x => x).ToArray(); b.Append($"   islands, ships and blocks for R {hi / 1.25f:F0} ({lo}-{hi} m): nearest at {string.Join(" ", v.Take(5).Select(x => $"{x:F0}"))} m, within 3 km {v.Count(x => x < 3000)}, 6 km {v.Count(x => x < 6000)}\n"); }
        return b.ToString();
    }
    static string Around(World w, Monster h)
    {
        var f = w.Food; var l = new List<(float d, float s, int k)>(); for (int i = 0; i < f.Count; i++) if (f.Alive[i] && !f.Hidden[i] && f.Want(i) <= h.MaxFood && f.Size[i] > 0.15f * h.R && f.Kind[i] != (byte)Skies.OrbFood) l.Add((MathF.Sqrt((f.X[i] - h.X) * (f.X[i] - h.X) + (f.Z[i] - h.Z) * (f.Z[i] - h.Z)) / h.R, f.Size[i] / h.R, f.Kind[i])); l.Sort();
        int up = 0; float rooms = 0; for (int i = 0; i < w.Town.Here; i++) { var b = w.Town.Buildings[i]; if (b.H <= 0 || b.Down > 0) continue; up++; rooms += w.Breaking.Houses.TryGetValue(i, out var o) ? o.Count : b.W * b.D * b.H / (House.Room * House.Room * House.Room); }
        return $"food {string.Join(" ", l.Take(3).Select(q => $"{q.k}:{q.s:F2}R@{q.d:F0}R"))} houses {up} worth {rooms * Breaking.RoomMass * Breaking.Feeds / h.Mass:F2} of the body";
    }
    public static Leg[] Run(uint seed, float skill, float from, float to, int legs, float minutes = 30, Level level = Level.Normal)
    {
        var s = Setup.Free(seed, 2, level); var w = new World(new MatchSetup { Seed = seed, Rules = s }); Populate.Town(w); w.Isles = new Isles(w, s.Far); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var h = g.Hero; h.Frenzy = new Frenzy(); var p = skill < 0 ? null : new Pilot(g, skill, seed); var human = skill < 0 ? new HumanPilot(g, seed) { Sign = new Lead() } : null;
        var o = new Leg[legs]; int k = -1, had = 0, kills = 0, falls = 0; bool lit = false; float signX = 0, signZ = 0, cameX = 0, cameZ = 0, came = 0, grown = 0; var on = new float[4]; var off = new float[] { -99, -99, -99, -99 }; float t0 = 0, last = 0, seen = 0, mass = h.Mass, base_ = h.Mass; var near = new int[16384]; Leg l = new();
        while (g.Ending == Ending.None && w.Time < 60 * minutes && k < legs)
        {
            p?.Step(w); human?.Step(w); w.Step(); w.Events.Clear(); if (h.Eaten != had) { had = h.Eaten; last = w.Time; } l.Hungry = MathF.Max(l.Hungry, w.Time - last); if (h.Stomach > 0.02f * h.Mass) l.Full += World.Dt;
            for (int q = 0; q < g.Minds.Count; q++) { var m = g.Minds[q]; if (m.M.Alive && m.Prey == 0 && (m.M.X - h.X) * (m.M.X - h.X) + (m.M.Z - h.Z) * (m.M.Z - h.Z) < 196 * h.R * h.R) { if (w.Time - off[q] > 6) on[q] = w.Time; off[q] = w.Time; l.Clinch = MathF.Max(l.Clinch, w.Time - on[q]); if (h.R < 50) l.Early = MathF.Max(l.Early, w.Time - on[q]); } }
            if (human?.Sign is { } sg)   /* the sign goes out within 8 sizes of the place: does the player eat there, or turn round and swim away? */
            {
                float ex = signX - h.X, ez = signZ - h.Z, d2 = ex * ex + ez * ez; if (!sg.On && lit && h.R >= 60 && d2 < 64 * h.R * h.R) { came = w.Time; grown = h.Mass + h.Stomach; cameX = signX; cameZ = signZ; System.Threading.Interlocked.Increment(ref Came); } lit = sg.On; if (lit) { signX = sg.X; signZ = sg.Z; }
                if (came > 0) { float cx = cameX - h.X, cz = cameZ - h.Z; if (h.Mass + h.Stomach > 1.08f * grown) came = 0; else if (cx * cx + cz * cz > 100 * h.R * h.R || w.Time > came + 20) { came = 0; System.Threading.Interlocked.Increment(ref Turned); } }
            }
            if (h.Mass < mass) l.Lost += (mass - h.Mass) / base_; mass = h.Mass; if (human != null) l.Doing[(int)human.Now] += World.Dt; foreach (var q in g.Minds) if (q.M.Alive && (q.M.X - h.X) * (q.M.X - h.X) + (q.M.Z - h.Z) * (q.M.Z - h.Z) < 196 * h.R * h.R) { l.Wishes[(int)q.Wish] += World.Dt; if (q.Prey == 0) l.After += World.Dt; else { float dx = q.M.X - h.X, dz = q.M.Z - h.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if ((h.In.MoveX * dx + h.In.MoveZ * dz) / d > 0.85f) l.Hunted += World.Dt; } }
            if (w.Tick % 30 == 0) { if (InSight(w, h, near)) seen = w.Time; l.Blind = MathF.Max(l.Blind, w.Time - seen); foreach (var q in g.Minds) if (q.M.Alive && (q.M.X - h.X) * (q.M.X - h.X) + (q.M.Z - h.Z) * (q.M.Z - h.Z) < 200 * h.R * h.R) { l.Near += 0.5f; break; } }
            if (g.Kills[0] != kills) { kills = g.Kills[0]; l.Rival = true; } if (g.Falls[0] != falls) { falls = g.Falls[0]; l.Fell = true; l.Falls++; }
            if (Environment.GetEnvironmentVariable("PACE") is { } only && only == seed.ToString() && w.Tick % 180 == 0) { int e = p?.Meal.Target ?? -1; Console.Error.WriteLine($"{seed} {w.Time:F0} s R {h.R:F1} at {h.X:F0},{h.Z:F0},{h.Y:F0} v {h.SpeedNow / h.R:F2} of {h.Speed / h.R:F2} full {h.Stomach / h.Mass:F2} eaten {had} hp {g.Brawl.Health(0):F2} {human?.Now} target {(e >= 0 ? $"{w.Food.Kind[e]} {w.Food.Size[e] / h.R:F2} R, {MathF.Sqrt((w.Food.X[e] - h.X) * (w.Food.X[e] - h.X) + (w.Food.Z[e] - h.Z) * (w.Food.Z[e] - h.Z)) / h.R:F0} R off" : "none")} house {p?.Meal.AtHouse} blind {w.Time - seen:F0} go {h.In.MoveX:F1},{h.In.MoveZ:F1} prize {(g.Happenings?.Prize is { } z ? $"{(z.X - h.X) / h.R:F1},{(z.Z - h.Z) / h.R:F1} fits {z.Fits(h)}" : "no")} {Around(w, h)}{(human != null ? $" sign {human.Sign.On} {human.Sign.What} {(human.Sign.X - h.X) / h.R:F0},{(human.Sign.Z - h.Z) / h.R:F0} R" : "")} | {string.Join(" ", g.Minds.Select(q => q.M.Alive ? $"{q.Wish} {q.M.R / h.R:F2} at {(q.M.X - h.X) / h.R:F1},{(q.M.Z - h.Z) / h.R:F1}" : "-"))}"); }
            while (k < legs && h.R >= Math.Min(to, from * MathF.Pow(2, k + 1))) { if (k >= 0) { l.Seconds = w.Time - t0; o[k] = l; } k++; l = new(); base_ = h.Mass; t0 = last = seen = w.Time; if (k < legs && k >= 0 && from * MathF.Pow(2, k) >= to) { k = legs; } }
        }
        if (k < legs && Environment.GetEnvironmentVariable("PACE") != null) Console.Error.WriteLine($"seed {seed}: {g.Ending} at {w.Time / 60:F1} min, R {h.R:F0}, alive {h.Alive}, blind {l.Blind:F0}, near {l.Near:F0} of {w.Time - t0:F0} s, rivals {string.Join(" ", g.Minds.Select(q => q.M.Alive ? $"{q.Wish} {q.M.R / h.R:F2}" : "-"))}");
        if (k >= 0 && k < legs && g.Ending == Ending.Lost) { l.Seconds = w.Time - t0; int by = g.By[0] - 1; l.End = by > 0 ? w.Monsters[by].R / h.R : 1; }
        dead = g.Ending == Ending.Lost && k >= 0 && k < legs ? (k, l) : (-1, null);
        if (k < legs && g.Ending == Ending.None) { l.Seconds = w.Time - t0; l.Stuck = true; o[Math.Max(k, 0)] = l; }   // alive, and got nowhere
        return o;
    }
    public static string Table(int n, float skill, float from, float to, out int slow, out int blind)
    {
        int legs = 0; while (from * MathF.Pow(2, legs) < to) legs++; var all = new Leg[n][]; System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i => all[i] = Run((uint)i + 1, skill, from, to, legs));
        slow = blind = 0; var b = new StringBuilder($"{(skill < 0 ? "newcomer" : $"player {skill}")}, Free Play, Normal, {n} seeds; seconds per doubling\n| from R to R | web | middle | longest | runs | with a rival eaten: runs, middle | longest without a meal, middle | nothing in sight: longest, runs over 15 s | digesting | a rival near |\n|---|---|---|---|---|---|---|---|---|---|\n");
        static float Mid(IEnumerable<float> v) { var x = v.OrderBy(q => q).ToArray(); return x.Length == 0 ? 0 : x[x.Length / 2]; }
        for (int k = 0; k < legs; k++)
        {
            float a = from * MathF.Pow(2, k), c = MathF.Min(to, 2 * a), web = WebSeconds(a, c); var v = all.Select(q => q[k]).Where(q => q != null).ToList(); var own = v.Where(q => !q.Rival).ToList(); var riv = v.Where(q => q.Rival).ToList(); if (v.Count == 0) continue; float mid = Mid(own.Select(q => q.Seconds)); bool late = mid > 1.5f * web, dark = v.Count(q => q.Blind > 15) > 0; if (late) slow++; if (dark) blind++;
            b.Append($"| {a:G4} to {c:G4} | {web:F0} | {(late ? $"**{mid:F0}**" : $"{mid:F0}")} | {(own.Count > 0 ? own.Max(q => q.Seconds) : 0):F0} | {own.Count} | {riv.Count}, {Mid(riv.Select(q => q.Seconds)):F0} | {Mid(v.Select(q => q.Hungry)):F0} | {v.Max(q => q.Blind):F0}, {v.Count(q => q.Blind > 15)} | {100 * v.Sum(q => q.Full) / v.Sum(q => q.Seconds):F0} % | {100 * v.Sum(q => q.Near) / v.Sum(q => q.Seconds):F0} % |\n");
        }
        { var c = all.SelectMany(q => q.Select((l, k) => (l, k))).Where(x => x.l is { Contest: true }).Select(x => x.l.Seconds / WebSeconds(from * MathF.Pow(2, x.k), MathF.Min(to, from * MathF.Pow(2, x.k + 1)))).ToArray(); var whole = all.Where(q => q[legs - 1] != null).Select(q => q.Sum(l => l?.Seconds ?? 0) / 60).OrderBy(v => v).ToArray(); if (c.Length > 0 && whole.Length > 0) b.Append($"with a rival near, eaten or a fall: {c.Length} doublings, {c.Count(v => v > 2)} over twice the web, {c.Count(v => v > 4)} over four times, longest {c.Max():F1} times, mean {c.Average():F2}; whole way: {whole.Length} of {n} runs, mean {whole.Average():F1} min, middle {whole[whole.Length / 2]:F1}, longest {whole[^1]:F1}; rivals eaten {all.Sum(q => q.Count(l => l is { Rival: true }))}\n"); }
        b.Append("single runs over 1.5 times the web, or over 15 s with nothing in sight:"); for (int k = 0; k < legs; k++) for (int i = 0; i < n; i++) if (all[i][k] is { } q) { float a = from * MathF.Pow(2, k), web = WebSeconds(a, MathF.Min(to, 2 * a)); if (q.Seconds > 1.5f * web || q.Blind > 15) b.Append($"\n   seed {i + 1} from R {a:G4}: {q.Seconds:F0} s ({q.Seconds / web:F1} times), without a meal {q.Hungry:F0} s, blind {q.Blind:F0} s, digesting {100 * q.Full / q.Seconds:F0} %, a rival near {100 * q.Near / q.Seconds:F0} %{(q.Rival ? ", rival eaten" : "")}{(q.Fell ? ", fell" : "")}"); }
        return b.Append($"\ndoublings slower than 1.5 times the web: {slow}; with nothing in sight for over 15 s in some run: {blind}").ToString();
    }
    /// <summary>The rule tests: growth does not stand still up to R 50,000.</summary>
    public static void Checks(Action<string, bool, string> check)
    {
        const int legs = 16; static float Mid(IEnumerable<float> v) { var x = v.OrderBy(q => q).ToArray(); return x.Length == 0 ? 0 : x[x.Length / 2]; }
        foreach (float skill in Environment.GetEnvironmentVariable("QUICK") != null ? Array.Empty<float>() : new[] { 0.6f, -1 })
        {
            const int n = 12; /* a fight now and then takes minutes: six matches are too few for a middle */ int of = skill < 0 ? 48 : n; /* the share of slow runs with a rival needs more matches than the rest */ var many = new Leg[of][]; System.Threading.Tasks.Parallel.For(0, of, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => many[i] = Run((uint)i + 1, skill, 1, 50000, legs)); var all = many[..n]; float worst = 0, single = 0, blind = 0; string at = "", one = ""; int alone = 0, late = 0; int stuck = all.Sum(q => q.Count(l => l is { Stuck: true })), lost = 0;
            for (int k = 0; k < legs; k++)
            {
                float a = MathF.Pow(2, k), web = WebSeconds(a, MathF.Min(50000, 2 * a)); var v = all.Select(q => q[k]).Where(q => q != null).ToList(); if (k == legs - 1) lost = n - v.Count - stuck; float mid = Mid(v.Select(q => q.Seconds)) / web; if (mid > worst) { worst = mid; at = $"R {a}"; } foreach (var q in v) if (!q.Contest) blind = MathF.Max(blind, q.Blind);
                if (a >= 32 && a < 4096) foreach (var o in many) if (o[k] is { Contest: false } q) { alone++; if (q.Seconds > 1.5f * web) late++; if (q.Seconds / web > single) { single = q.Seconds / web; one = $"R {a}"; } }
            }
            string who = skill < 0 ? "a newcomer" : "a good player"; check($"{who} doubles in at most 1.5 times the web's time, R 1 to 50,000, and always has a meal in sight", worst < 1.5f && blind <= 15 && stuck == 0 && lost <= n / 4, $"slowest middle {worst:F2} at {at}, longest without {blind:F0} s, stuck for good {stuck}, swallowed by a rival {lost} of {n}");
            /* the runs with a rival in them, which the two checks above leave out (up to 5.6 times the web, and a rival that never let go) */
            float clinch = many.Max(q => q.Max(l => l?.Early ?? 0)); int runs = 0, slow = 0; for (int k = 0; k < legs; k++) foreach (var q in many) if (q[k] is { Contest: true } l) { runs++; if (l.Seconds > 2 * WebSeconds(MathF.Pow(2, k), MathF.Min(50000, MathF.Pow(2, k + 1)))) slow++; }
            check($"{who}, runs with a rival: it lets go in the end, and few doublings take twice the web's time", clinch <= 45 && (skill > 0 /* the good one runs after rivals itself. No limit; over 48 matches 25 of 303 such doublings (7b150be5), 33 of 301 (d1f3f584), 21 of 269 (join9 00aadca7). The 12 matches here say little */ || slow <= 0.08f * runs /* 48 matches give about 368 such doublings, of which 6 to 6.6 % are slow (22 to 25 measured on four states). Binomial, 29 allowed: at a true 6.3 % it passes 91 times of 100; a rise by half (9.5 %) fails 83 of 100, a doubling 99.7. Tighter would fail by chance, wider would miss the rise */), $"below R 50 one rival on the player for at most {clinch:F0} s without a break, {slow} of {runs} doublings with a rival over twice the web's time");
            check($"{who} is not stuck in any single run between the town and the lands (R 32 to 8,000), rivals aside", single < (skill < 0 ? 2.2f : 1.75f) && late <= 0.03f * alone + 1 /* the worst of 12 matches was 1.80 or less than 1.75 by chance; over 48 matches the state before the shorter fights and the one after are alike (2774de89 and 266e550b: 16 and 14 slow doublings from R 32 on, rivals included) */, $"slowest {single:F2} times the web at {one}, {late} of {alone} doublings over 1.5 times");
        }
        {
            float far = 0; int none = 0, runs = 0; for (uint seed = 1; seed <= 8; seed++) { var w = new World(seed); w.Isles = new Isles(w, true); foreach (float r in new[] { 26f, 32, 40, 50 }) { var m = new Monster(Species.Deepmaw, 0, 0, r); var l = new Lead(); runs++; if (!l.Outward(w, m)) { none++; continue; } far = MathF.Max(far, MathF.Sqrt(l.X * l.X + l.Z * l.Z) / r); } }
            check("a small island that fits lies near the first coast for every size, and the sign never points past 90 R", none == 0 && far < Lead.FarOut + 0.1f, $"farthest {far:F0} R, none in {none} of {runs}");
            var x = new World(6); x.Isles = new Isles(x, true); var h = new Monster(Species.Deepmaw, 0, 0, 30); var sign = new Lead(); sign.Outward(x, h); int first = Fit(x, sign); int near = -1; foreach (var q in x.Isles.Islets) if (q.Food != first && x.Food.Size[q.Food] > 0.4f * h.R && x.Food.Size[q.Food] < 0.9f * h.MaxFood && (near < 0 || q.X * q.X + q.Z * q.Z > x.Food.X[near] * x.Food.X[near] + x.Food.Z[near] * x.Food.Z[near]) && q.X * q.X + q.Z * q.Z < 9e6f) near = q.Food;
            h.X = h.PrevX = x.Food.X[near] + 3 * h.R; h.Z = h.PrevZ = x.Food.Z[near]; for (int i = 0; i < 240; i++) x.Step(); sign.Outward(x, h); check("the sign moves to an island that lies right here, instead of staying on the far one", near >= 0 && Fit(x, sign) == near, $"was {first}, is {Fit(x, sign)}, near {near}");
        }
        {
            var w = new World(4); Populate.Town(w); var m = w.Add(new Monster(Species.Deepmaw, -300, 0, 50)); var way = new Deepmaw.Core.Ai.Steer(); float most = 0; for (int i = 0; i < 60 * 12; i++) { m.In.MoveX = 1; m.In.MoveZ = 0; m.In.Run = true; way.Bend(w, m); most = MathF.Max(most, MathF.Abs(m.In.MoveZ)); w.Step(); w.Events.Clear(); }
            check("a giant that knows its way goes through the town, not round every house", m.X > 200, $"{m.X + 300:F0} m in 12 s, turned aside {most:F1}");
        }
        {
            var (share, far, n) = Signs(false); check("at sea a sign stands over a meal, not between two", share == 0 && n > 200, $"{100 * share:F0} % of {n} beside it, at most {far:F1} R");
            var w = new World(5); w.Isles = new Isles(w, true); var m = w.Add(new Monster(Species.Deepmaw, 60000, 0, 2100)); m.GrowthMul = 0; var l = new Lead(); float lit = 0, gap = 0, off = 0; int eaten = 0; for (int i = 0; i < 60 * 240 && eaten < 3; i++)
            {
                l.Step(w, m); if (l.On) { if (off > 0) gap = MathF.Max(gap, off); off = 0; lit += World.Dt; float d = MathF.Atan2(l.X - m.X, l.Z - m.Z); m.In.MoveX = MathF.Sin(d); m.In.MoveZ = MathF.Cos(d); m.In.Run = true; } else { if (lit > 0) { eaten++; float near = 1e9f; foreach (var e in w.Events) if (e.Kind == EventKind.Eat && e.Actor == m.Id) near = 0; if (near > 0) for (int q = 0; q < w.Food.Count; q++) if (!w.Food.Alive[q] && w.Food.Size[q] > 0.15f * m.R) near = MathF.Min(near, MathF.Sqrt((w.Food.X[q] - m.X) * (w.Food.X[q] - m.X) + (w.Food.Z[q] - m.Z) * (w.Food.Z[q] - m.Z)) / m.R); gap = MathF.Max(gap, near); lit = 0; } m.In = default; }
                w.Events.Clear(); w.Step();
            }
            check("the sign stays lit until its island is eaten", eaten == 3 && gap < 2.5f, $"{eaten} signs followed, went out at most {gap:F1} R from what was eaten");
        }
        {   // js/kinds.js: mass = 0.5 x size^3 x 0.28 (tree, small tree; pine and palm 0.25)
            var w = new World(4); Populate.Town(w); var f = w.Food; float lo = 9, hi = 0; int k = 0; for (int i = 0; i < f.Count; i++) if (f.Kind[i] == (byte)FoodKind.Tree && f.Fit(i) > 2) { float t = f.Fit(i), v = f.Mass[i] / (0.14f * t * t * t); lo = MathF.Min(lo, v); hi = MathF.Max(hi, v); k++; }
            check("a grown tree feeds as much as the web's of the same size", k > 500 && lo > 0.8f && hi < 1.25f, $"{k} trees, {lo:F2} to {hi:F2} times");
        }
        {   // the middle of a far town: a few blocks broken, the ones round them whole
            int stuck = 0, tried = 0; string at = ""; var w = new World(10); Populate.Town(w); w.Isles = new Isles(w, true); var t = w.Town; var m = w.Add(new Monster(Species.Deepmaw, 0, 0, 71));
            for (int k = 0; k < t.FarBlocks.Length && tried < 12; k += 7)
            {
                var b = t.FarBlocks[k]; if (b.State != Town.FarState.Whole || b.Food < 0 || b.Count == 0) continue; float D(int q) => MathF.Max(MathF.Abs(t.FarBlocks[q].X - b.X), MathF.Abs(t.FarBlocks[q].Z - b.Z)) / m.R; bool ring = false; for (int q = 0; q < t.FarBlocks.Length; q++) ring |= D(q) is > 1.3f and < 2.2f && t.FarBlocks[q].State == Town.FarState.Whole && t.FarBlocks[q].Food >= 0 && w.Food.Alive[t.FarBlocks[q].Food]; if (!ring) continue;
                for (int q = 0; q < t.FarBlocks.Length; q++) if (D(q) < 1.3f) for (int i = t.FarBlocks[q].First; i < t.FarBlocks[q].First + t.FarBlocks[q].Count; i++) if (!t.Opened.ContainsKey(i)) ((IHouses)t).Open(i); m.X = m.PrevX = 0; m.Z = m.PrevZ = 0; m.In = default; w.Step(); tried++;
                m.X = m.PrevX = b.X; m.Z = m.PrevZ = b.Z; m.Y = m.PrevY = w.Island.HeightAt(b.X, b.Z); m.Vx = m.Vz = 0; for (int i = 0; i < 480; i++) { m.In.MoveX = 1; m.In.Run = true; w.Step(); w.Events.Clear(); } if (m.X - b.X < 2 * m.R) { stuck++; at = $"{b.X:F0},{b.Z:F0}"; }
            }
            check("a giant walks out of a far town whose block is broken, with whole ones beside it", tried > 5 && stuck == 0, $"stuck in {stuck} of {tried} {at}");
        }
    }
    /// <summary>How often the sign had led to a place, and how often the player left it without a meal.</summary>
    public static int Came, Turned;
    /// <summary>Where a sign of Find stands, is there a meal? How far (in R) from the sign the nearest mouthful of 0.15 R and more lies, for sizes at sea.</summary>
    public static (float share, float far, int n) Signs(bool print)
    {
        int miss = 0, n = 0; float far = 0; for (uint seed = 1; seed <= 6; seed++)
        {
            var w = new World(seed); w.Isles = new Isles(w, true); foreach (float r in new[] { 150f, 400, 1000, 2100, 3000, 6000, 12000, 25000 }) for (int k = 0; k < 6; k++)
                {
                    float a = 1.05f * k + seed, reach = r < 1200 ? 20000 : 300000; var m = new Monster(Species.Deepmaw, reach * MathF.Cos(a), reach * MathF.Sin(a), r); var l = new Lead(); if (!l.Find(w, m, out float x, out float z)) continue; float best = 1e9f; var f = w.Food;
                    for (int i = 0; i < f.Count; i++) if (f.Alive[i] && f.Want(i) < 0.97f * m.MaxFood && f.Size[i] > 0.15f * r && f.Kind[i] != (byte)Skies.OrbFood && f.Kind[i] != (byte)Skies.EarthFood) best = MathF.Min(best, MathF.Sqrt((f.X[i] - x) * (f.X[i] - x) + (f.Z[i] - z) * (f.Z[i] - z)) / r); n++; if (best > 1) miss++; far = MathF.Max(far, best);
                }
        }
        if (print) Console.WriteLine($"{miss} of {n} signs stand more than 1 R beside the nearest meal, at most {far:F1} R"); return (miss / (float)n, far, n);
    }
    [ThreadStatic] static (int k, Leg l) dead;
    /// <summary>What a rival costs: rivals [climbs] [skill|human] [level] : doublings from R 1 to 50,000 that take more than twice the web's time with a rival in them, what the rival and the player did, and by whom the player was swallowed.</summary>
    public static string Rivals(int n, float skill, Level level)
    {
        const int legs = 16; var all = new Leg[n][]; var died = new (int k, Leg l)[n]; System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { all[i] = Run((uint)i + 1, skill, 1, 50000, legs, 30, level); died[i] = dead; });
        var b = new StringBuilder(); int slow = 0, runs = 0; for (int k = 0; k < legs; k++) for (int i = 0; i < n; i++) if (all[i][k] is { } q) { runs++; float a = MathF.Pow(2, k), t = q.Seconds / WebSeconds(a, MathF.Min(50000, 2 * a)); if (t < 2 || !q.Contest) continue; slow++; b.Append($"\n   seed {i + 1} R {a}: {q.Seconds:F0} s, {t:F1} times{(q.Stuck ? " STUCK" : "")}; {Tell(q)}"); }
        for (int i = 0; i < n; i++) if (died[i].l is { } q) b.Append($"\n   seed {i + 1} SWALLOWED at R {MathF.Pow(2, died[i].k)} by one {q.End:F2} times its size after {q.Seconds:F0} s; {Tell(q)}");
        b.Append($"\n   below R 50: longest {all.Max(q => q.Max(l => l?.Early ?? 0)):F0} s"); var c = all.SelectMany(q => q.Where(l => l != null).Select(l => l.Clinch)).Where(x => x > 5).OrderByDescending(x => x).ToList(); b.Append($"\n   one rival on the player without a break of 6 s: longest {c.FirstOrDefault():F0} s, over 45 s in {c.Count(x => x > 45)} doublings, over 60 s in {c.Count(x => x > 60)}, over 90 s in {c.Count(x => x > 90)}, of {runs}");
        b.Append($"\n   the sign led to a place {Came} times from R 60 on, {Turned} times the player left without a meal ({100f * Turned / Math.Max(1, Came):F0} %)");
        {   /* only climbs that got to R 50,000: what the rivals cost in all, in minutes a climb */
            var done = all.Where(q => q.All(l => l is { Stuck: false })).ToList(); float M(Func<Leg, int, float> v) => done.Sum(q => q.Select((l, k) => v(l, k)).Sum()) / 60 / Math.Max(1, done.Count); float Web(int k) => WebSeconds(MathF.Pow(2, k), MathF.Min(50000, MathF.Pow(2, k + 1))); var whole = done.Select(q => q.Sum(l => l.Seconds) / 60).OrderBy(x => x).ToArray();
            b.Append($"\n   whole climb, {done.Count} that got there: mean {M((l, k) => l.Seconds):F2} min (web {M((l, k) => Web(k)):F2}), middle {(whole.Length > 0 ? whole[whole.Length / 2] : 0):F2}, slowest {whole.LastOrDefault():F1}; doublings with a rival {all.Sum(q => q.Count(l => l is { Contest: true }))}, in them {M((l, k) => l.Contest ? l.Seconds : 0):F2} min, web {M((l, k) => l.Contest ? Web(k) : 0):F2}; without {M((l, k) => l.Contest ? 0 : l.Seconds):F2} min, web {M((l, k) => l.Contest ? 0 : Web(k)):F2}; rival after the player {M((l, k) => l.After):F2} min, player after one that is not {M((l, k) => l.Hunted):F2}; flesh lost {60 * M((l, k) => l.Lost):F2} bodies, falls {60 * M((l, k) => l.Falls):F2}, rivals eaten in {60 * M((l, k) => l.Rival ? 1 : 0):F2} doublings");
        }
        return $"{(skill < 0 ? "newcomer" : $"player {skill}")}, {level}, {n} climbs: {slow} of {runs} doublings with a rival over twice the web's time, longest {all.SelectMany((q, i) => q.Select((l, k) => l is { Contest: true } ? l.Seconds / WebSeconds(MathF.Pow(2, k), MathF.Min(50000, MathF.Pow(2, k + 1))) : 0)).Max():F1} times; swallowed {died.Count(x => x.l != null)}; in the slow ones a rival was after the player {all.SelectMany((q, i) => q.Select((l, k) => (l, k))).Where(x => x.l is { Contest: true } && x.l.Seconds > 2 * WebSeconds(MathF.Pow(2, x.k), MathF.Min(50000, MathF.Pow(2, x.k + 1)))).Sum(x => x.l.After):F0} s, the player after one that was not {all.SelectMany((q, i) => q.Select((l, k) => (l, k))).Where(x => x.l is { Contest: true } && x.l.Seconds > 2 * WebSeconds(MathF.Pow(2, x.k), MathF.Min(50000, MathF.Pow(2, x.k + 1)))).Sum(x => x.l.Hunted):F0} s of {all.SelectMany((q, i) => q.Select((l, k) => (l, k))).Where(x => x.l is { Contest: true } && x.l.Seconds > 2 * WebSeconds(MathF.Pow(2, x.k), MathF.Min(50000, MathF.Pow(2, x.k + 1)))).Sum(x => x.l.Seconds):F0} s{b}";
        static string Tell(Leg q) => $"rival near: {string.Join(" ", Enum.GetValues<Wish>().Where(x => q.Wishes[(int)x] > 2).Select(x => $"{x} {q.Wishes[(int)x]:F0}"))}; player: {string.Join(" ", Enum.GetValues<HumanPilot.Doing>().Where(x => q.Doing[(int)x] > 3).Select(x => $"{x} {q.Doing[(int)x]:F0}"))}; a rival after the player {q.After:F0} s, the player after one that is not {q.Hunted:F0} s; lost {q.Lost:F2} of its flesh, falls {q.Falls}{(q.Rival ? ", ate one" : "")}";
    }
    static int Fit(World w, Lead l) { foreach (var q in w.Isles.Islets) if (q.X == l.X && q.Z == l.Z) return q.Food; return -1; }
}
