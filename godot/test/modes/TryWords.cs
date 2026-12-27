using System; using System.Diagnostics; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Modes; using Making; using Setup = Deepmaw.Core.Modes.Setup;

/// <summary>One typed thing in a real match without pictures: how long it takes to read, to make, and every step with it.</summary>
static class TryWords
{
    /// <summary>All that is read while it is typed, letter by letter, by many seeds: the slowest.</summary>
    public static void Letters(string q, int seeds)
    {
        double most = 0; string where = ""; for (int s = 1; s <= seeds; s++) for (int n = 1; n <= q.Length; n++) { var c = Stopwatch.StartNew(); var plan = Plan.Of(q[..n], (uint)(s * 7919)); double a = c.Elapsed.TotalMilliseconds; string of = q[..n]; var f = plan.First ?? Maker.Meant(of); Typed.Offers(of, f); Typed.Parts(of, f); Typed.Meant(of, f); double b = c.Elapsed.TotalMilliseconds; int tri = 0; if (plan.Thing is { } th) { tri = th.Draw(0).Index.Count / 3; Making.Packed.Bare(th, 0); } double ms = c.Elapsed.TotalMilliseconds; if (s == 1) Console.WriteLine($"  {of,-26} plan {a,5:F0}, offers {b - a,5:F0}, drawn {ms - b,5:F0} ms, {tri} triangles, {plan.Thing?.Parts.Count} parts, {plan.Seats.Count} things"); if (ms > most) { most = ms; where = $"\"{of}\" seed {s}, read {a:F0}"; } if (ms > 300) Console.WriteLine($"  {of} {s}: {ms:F0} ms"); }
        Console.WriteLine($"{q}: letter by letter, {seeds} seeds, slowest {most:F0} ms at {where}");
    }
    /// <summary>The night as it is played: how large the monster is minute by minute, when it first hunts, for somebody who stays about where they are.</summary>
    public static void Pace(int seeds)
    {
        for (uint seed = 1; seed <= seeds; seed++)
        {
            var s = Setup.Making(seed, 1, (Species)(seed % 4)).Young(); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var p = g.Game.Person; var m = g.Moods[0].Hunter.M; float hunt = -1, near = 1e9f; string sizes = ""; int made = 0; string[] words = { "table", "sofa", "car", "tree" }; float called = 0;
            for (int i = 0; i < 60 * 480 && g.Game.Ending == Ending.None; i++) { p.Safe = 9; w.Step(); w.Events.Clear(); var h = g.Moods[0].Hunter; if (h.State is Hunt.Chase or Hunt.Stare && hunt < 0) hunt = i / 60f; if (h.State == Hunt.Lured) called += 1 / 60f; if (i % 1200 == 600 && g.Make(p, words[made % 4], p.X + 4 * MathF.Sin(i), p.Y, p.Z + 4 * MathF.Cos(i), 0, out _) == Refused.None) made++; if (i % 3600 == 3599 || i == 0) sizes += $"{7.5f * m.R:F0} "; near = MathF.Min(near, MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z))); }
            Console.WriteLine($"town {seed}, {m.Species}: feet at the start and after each minute {sizes}; first hunt {hunt:F0} s; {made} things made, on its way to one {called:F0} s; {g.Game.Chases} chases, {g.Game.Ending}");
        }
        { var s = Setup.Making(3).Young(); s.Peace = true; var w = new World(new MatchSetup { Seed = 3, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 3); var p = g.Game.Person; int made = 0; for (int i = 0; i < 60 * 600; i++) { w.Step(); w.Events.Clear(); if (i % 60 == 0 && g.Make(p, "chair", p.X + 6 * MathF.Sin(i), p.Y, p.Z + 6 * MathF.Cos(i), 0, out _) == Refused.None) made++; } var m = g.Moods[0].Hunter.M; Console.WriteLine($"no monsters: {made} of 600 made in ten minutes, {g.All.Count} stand, {g.Game.Ending}, {g.Game.Chases} chases, monster at {m.X:F0} {m.Z:F0}, alive {p.Alive}"); }
    }
    /// <summary>Somebody stands behind a car of the street and looks over it: where do a table, a monkey and a fire engine come to stand?</summary>
    public static void Place()
    {
        for (uint seed = 5; seed <= 8; seed++)
        {
            var s = Setup.Making(seed).Young(); s.Peace = true; var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); var p = g.Game.Person; for (int i = 0; i < 30; i++) { w.Step(); w.Events.Clear(); }
            var kinds = new System.Collections.Generic.Dictionary<string, int>(); for (int i = 0; i < w.Food.Count; i++) { string k = ((Deepmaw.Core.FoodKind)w.Food.Kind[i]).ToString(); kinds[k] = (kinds.TryGetValue(k, out int old) ? old : 0) + 1; } Console.WriteLine($"town {seed}: " + string.Join(", ", kinds.Select(k => k.Key + " " + k.Value)) + $"; person {p.X:F0} {p.Z:F0}");
            foreach (string q in new[] { "table", "monkey", "fire engine" }) { var t = Plan.Of(q, 1).Thing; int n = 0, same = 0, hidden = 0; float far = 0, turn = 0; for (int i = 0; i < w.Food.Count; i++) if ((Deepmaw.Core.FoodKind)w.Food.Kind[i] == Deepmaw.Core.FoodKind.Car && w.Food.Alive[i]) { float a = w.Food.Yaw[i], cx = w.Food.X[i], cz = w.Food.Z[i]; p.X = cx - 3.4f * MathF.Sin(a); p.Z = cz - 3.4f * MathF.Cos(a); if (g.Solid(p.X, 1, p.Z)) continue; p.Y = w.Island.HeightAt(p.X, p.Z); p.Yaw = a; float most = MathF.Max(6, 4 + 0.9f * t.Size.Length); V want = new(p.X + most * MathF.Sin(a), p.Y, p.Z + most * MathF.Cos(a)), got = g.Room(p, want, t, a); n++; float dx = got.X - p.X, dz = got.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz); far += d; if ((got - want).Length < 0.1f) same++; float k = Math.Clamp(((cx - p.X) * dx + (cz - p.Z) * dz) / (d * d), 0, 1), ox = p.X + k * dx - cx, oz = p.Z + k * dz - cz; if (ox * ox + oz * oz < 1.6f * 1.6f) hidden++; turn += MathF.Abs(MathF.IEEERemainder(MathF.Atan2(dx, dz) - a, MathF.Tau)); } Console.WriteLine($"  {q}: behind {n} cars, left where it was meant {same}, hidden by the car {hidden}, {far / Math.Max(1, n):F1} m away, {turn / Math.Max(1, n) * 57.3f:F0} degrees to the side"); }
        }
    }
    /// <summary>Made, got into and driven for 40 s, by several towns; the slowest step.</summary>
    static readonly bool DOOR = Environment.GetEnvironmentVariable("MIDDLE") != "1";
    public static void Drive(string q, uint seed)
    {
        var s = Setup.Making(seed); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, seed); g.Game.Elapsed = 40; var p = g.Game.Person; for (int i = 0; i < 60; i++) { w.Step(); w.Events.Clear(); }
        Refused r = Refused.Place; Maker.Made m = null; for (int a = 0; a < 16 && r == Refused.Place; a++) r = g.Make(p, q, p.X + 7 * MathF.Sin(a * 0.4f), p.Y, p.Z + 7 * MathF.Cos(a * 0.4f), 0, out m); if (m == null) { Console.WriteLine($"{q} {seed}: {r}"); return; } var n = g.Doings.Of(m.Body).Nature; double most = 0, all = 0; float up = 0, far = 0; V from = m.Body.At; int rode = 0, at = 0; bool told = false; var c = Stopwatch.StartNew();
        for (int i = 0; i < 60 * 40; i++) { p.Safe = 9; { var h = g.Moods[0].Hunter.M; h.X = h.PrevX = 900; h.Z = h.PrevZ = 900; } if (i % 200 > 150) p.WantDive = true; p.Yaw = i / 400f; var b = m.Body; if (g.Doings.Riding(p.No) == null && !b.Gone && i % 30 == 0) { { var h = n.Helm >= 0 ? n.Places[n.Helm].At : V.Zero; V q1 = b.Stand.Place(DOOR ? new V((h.X >= 0 ? 1 : -1) * (b.Half.X + 0.6f), h.Y, h.Z) : new V(b.Half.X + 0.6f, 0, 0)); p.X = q1.X; p.Z = q1.Z; } p.Y = MathF.Max(p.Y, w.Island.HeightAt(p.X, p.Z)); p.WantUse = true; } if (g.Doings.Riding(p.No) != null) { rode++; p.MoveX = MathF.Sin(i / 300f); p.MoveZ = MathF.Cos(i / 300f); p.WantSprint = true; } c.Restart(); w.Step(); double ms = c.Elapsed.TotalMilliseconds; w.Events.Clear(); all += ms; if (ms > most) { most = ms; at = i; } if (b.Gone && !told) { told = true; var h = g.Moods[0].Hunter.M; Console.WriteLine($"  gone after {i / 60f:F1} s, monster {new V(h.X - b.At.X, h.Y - b.At.Y, h.Z - b.At.Z).Length:F1} m off, R {h.R:F1}, {g.Moods[0].Hunter.State}, pieces {g.All.Count(o => o.Body.Piece)}"); } up = MathF.Max(up, b.At.Y); far = MathF.Max(far, (b.At - from).Length); if (!float.IsFinite(b.At.X + b.At.Y + b.At.Z)) { Console.WriteLine($"  NOT A NUMBER at {i}"); break; } if (all > 25000) { Console.WriteLine($"  gives up at step {i}"); break; } }
        Console.WriteLine($"{q}, town {seed}: can {n.Can}, manner {n.Manner}, rein {n.Rein}, lift {n.Lift:F0} of {m.Body.Weight:F0} kg; rode {rode / 60f:F0} s, {far:F0} m far, {up:F0} m high, slowest {most:F0} ms at {at / 60f:F1} s, all {all / 1000:F1} s; deeds {(m.Body.Thing.Deeds == null ? "none" : string.Join("; ", m.Body.Thing.Deeds.Select(d => d.When + " " + d.Verb + " " + d.Object)))}; burning {m.Burn}, gone {m.Body.Gone}");
    }
    public static void Run(string q)
    {
        var s = Setup.Making(5); var w = new World(new MatchSetup { Seed = 5, StartR = s.StartR, Rules = s }); Populate.Town(w); var g = new Maker(w, s); g.Game.Settle(w.Town, 5); g.Game.Elapsed = 40; var p = g.Game.Person; for (int i = 0; i < 120; i++) { w.Step(); w.Events.Clear(); }
        var c = Stopwatch.StartNew(); var plan = Plan.Of(q, g.SeedOf(p)); double read = c.Elapsed.TotalMilliseconds; c.Restart(); var r = g.Make(p, q, p.X + 3, p.Y, p.Z + 3, 0, out var m, plan); double made = c.Elapsed.TotalMilliseconds; double most = 0, all = 0; int at = 0, things = 0;
        for (int i = 0; i < 60 * 40; i++) { if (i == 60 && p.Here) p.WantUse = true; p.Safe = 9; c.Restart(); w.Step(); double ms = c.Elapsed.TotalMilliseconds; w.Events.Clear(); all += ms; if (ms > most) { most = ms; at = i; } things = Math.Max(things, g.Things.All.Count); if (all > 60000) { Console.WriteLine($"  gives up at step {i}"); break; } }
        Console.WriteLine($"{q}: {r}, {string.Join(" + ", g.All.Where(o => !o.Body.Piece).Select(o => o.Body.Thing.Name).Take(6))}, parts {m?.Body.Thing.Parts.Count}, read {read:F0} ms, made {made:F0} ms, slowest step {most:F1} ms at {at / 60f:F1} s, {all / 2400:F2} ms on average, at most {things} things; {plan.Note}");
    }
}
