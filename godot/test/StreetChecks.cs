using System; using System.Collections.Generic; using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>The rules of the street (street lane): lights, crossings, the things on the pavement.</summary>
public static class StreetChecks
{
    sealed class Once(float x, float z, float size) : ISystem { bool done; public void Step(World w, float dt) { if (done || w.Tick < 600) return; done = true; w.Emit(EventKind.Quake, x, 4, z, size, 0); } }
    public static void Run()
    {
        {
            var w = new World(7); Populate.Town(w); w.Add(new Monster(Species.Deepmaw, 0, 3000, 0.3f, 0)); var c = w.Crowd; int sit = 0; foreach (bool b in c.Sits) if (b) sit++; w.Systems.Insert(0, new Once(13, 90, 18)); int most = 0, flew = 0; float high = 0; long a = 0; for (int i = 0; i < 60 * 40; i++) { if (i == 700) a = GC.GetAllocatedBytesForCurrentThread(); w.Step(); w.Events.Clear(); int n = 0; for (int k = 0; k < c.Cars; k++) if (c.Wreck[k] == 1) { n++; high = MathF.Max(high, c.Lift[k]); } most = Math.Max(most, n); n = 0; foreach (float y in c.Air) if (y > 0) n++; flew = Math.Max(flew, n); } a = GC.GetAllocatedBytesForCurrentThread() - a;
            int lie = 0, still = 0, wall = 0, bad = 0; for (int k = 0; k < c.Cars; k++) { if (c.Wreck[k] == 2) { lie++; int bc = Town.ColAt(c.Cx[k]), br = Town.RowAt(c.Cz[k]); if (w.Town.At(bc, br) == 1) { float ex = c.Cx[k] - Town.ColX(bc), ez = c.Cz[k] - Town.RowZ(br); if (ex > 3.3f && ex < Town.BlockW - 3.3f && ez > 3.3f && ez < Town.BlockD - 3.3f) wall++; } } if (c.Wreck[k] == 1) still++; if (!float.IsFinite(c.Cx[k] + c.Roll[k])) bad++; }
            T.Check("a landing throws cars and people, and they come to rest", most > 3 && flew > 5 && lie >= 3 && still == 0 && wall == 0 && bad == 0 && high > 0.5f && high < 25 && a < 6000, $"{most} cars and {flew} people in the air, up to {high:F1} m; 30 s later {lie} cars lie there, {wall} inside houses; {sit} people sat on benches before; {a} bytes");
        }
        {
            var w = new World(7); Populate.Town(w); var v = new World(7); Populate.Town(v); int n = w.Poles.All.Count, same = 0; for (int i = 0; i < n; i++) if (w.Poles.All[i] == v.Poles.All[i] && w.Food.Kind[w.Poles.All[i].Food] == (byte)FoodKind.Lamp) same++;
            var p = w.Poles.All[n / 2]; var m = w.Add(new Monster(Species.Deepmaw, p.X, p.Z + 5, 3.4f, 0)); for (int i = 0; i < 240 && w.Food.Alive[p.Food]; i++) { m.In.MoveX = MathF.Sign(p.X - m.X) * MathF.Min(1, MathF.Abs(p.X - m.X)); m.In.MoveZ = MathF.Sign(p.Z - m.Z); w.Step(); w.Events.Clear(); }
            var s = v.Add(new Monster(Species.Deepmaw, p.X, p.Z + 3, 1.2f, 0)); for (int i = 0; i < 240; i++) { s.In.MoveZ = MathF.Sign(p.Z - s.Z); v.Step(); v.Events.Clear(); }
            T.Check("street lamps are food for the Heat Ray", n > 100 && same == n && !w.Food.Alive[p.Food] && m.Powers.Have(Power.Ray) > 0 && v.Food.Alive[p.Food], $"{n} lamps, {same} the same in two worlds; R 3.4 ate {m.Powers.Have(Power.Ray)}, R 1.2 leaves them");
        }
        {
            World Make() { var q = new World(7); Populate.Town(q); q.Add(new Monster(Species.Deepmaw, 0, 3000, 0.3f, 0)); return q; }
            var w = Make(); var v = Make(); var c = w.Crowd; int went = 0, came = 0, start = 0, found = 0, now = 0, same = 0, wall = 0; var was = new byte[c.People]; Array.Copy(c.Inside, was, was.Length); foreach (byte b in was) if (b == 2) start++; var near = new int[4096];
            for (int i = 0; i < 60 * 120; i++) { w.Step(); w.Events.Clear(); v.Step(); v.Events.Clear(); if (i % 6 == 0) for (int p = 0; p < c.People; p++) { byte b = c.Inside[p]; if (b == 2 && was[p] != 2) went++; if (b != 2 && was[p] == 2) came++; was[p] = b; } }
            for (int p = 0; p < c.People; p++) { if (c.Inside[p] == v.Crowd.Inside[p] && c.X[p] == v.Crowd.X[p]) same++; if (c.Inside[p] == 0 && w.Food.Alive[c.PersonFood[p]] && w.Town.Solid(c.X[p], c.Y[p] + 1, c.Z[p])) wall++; if (c.Inside[p] != 2) continue; now++; int n = w.Food.Near(c.X[p], c.Z[p], 0.5f, near); for (int k = 0; k < n; k++) if (near[k] == c.PersonFood[p]) found++; }
            T.Check("people go through the doors of the town and come out again", c.Doors.Count > 200 && start > 100 && went > 100 && came > 100 && now > 80 && now < 900 && found == 0 && wall < 12, $"{c.Doors.Count} doors; inside {start} at first, {now} after two minutes; {went} went in, {came} came out; {found} of those inside can be found, {wall} stand in a wall"); T.Check("doors: the same in two worlds", same == c.People, $"{same} of {c.People}");
            int home = -1, most = 0; var count = new System.Collections.Generic.Dictionary<int, int>(); for (int p = 0; p < c.People; p++) if (c.Inside[p] == 2) { int h = c.Doors[c.GoesTo[p]].House; count[h] = count.GetValueOrDefault(h) + 1; if (count[h] > most) { most = count[h]; home = h; } } var hb = w.Town.Buildings[home]; w.Breaking.Strike(BlowKind.Blow, hb.X, hb.Y + 6, hb.Z, hb.X, hb.Y + 6, hb.Z, 5, 0); for (int i = 0; i < 60; i++) { w.Step(); w.Events.Clear(); } int left = 0; for (int p = 0; p < c.People; p++) if (c.Inside[p] == 2 && c.Doors[c.GoesTo[p]].House == home) left++; T.Check("whoever is inside runs out when the house is hit", most > 1 && left == 0, $"{most} were in the house, {left} a second later");
        }
        {
            var w = new World(7); Populate.Town(w); var v = new World(7); Populate.Town(v); var c = w.Crowd; float shore = w.Island.CoastAt(MathF.PI / 2); foreach (var q in new[] { w, v }) q.Add(new Monster(Species.Deepmaw, 0, shore + 400, 0.31f, 0)); int guests = c.FirstDocker - c.FirstGuest, wet = 0, far = 0, on = 0, same = 0; for (int i = 0; i < 3600; i++) { w.Step(); w.Events.Clear(); v.Step(); v.Events.Clear(); }
            for (int i = c.FirstGuest; i < c.FirstDocker; i++) { float l = w.Island.Inland(c.X[i], c.Z[i]); if (l < 0) wet++; if (l is < -30 or > 40) far++; if (c.X[i] == v.Crowd.X[i] && c.Z[i] == v.Crowd.Z[i]) same++; } T.Check("the beach: guests lie, stroll and swim, and stay there", guests == Crowd.Guests && wet > 15 && wet < guests / 2 && far == 0 && same == guests, $"{guests} guests, {wet} in the water after a minute, {far} lost, {same} the same in two worlds");
            w = new World(7); Populate.Town(w); c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, 0, shore - 8, 4, 0)); for (int i = 0; i < 1200; i++) { w.Step(); w.Events.Clear(); } int near = 0, ran = 0; for (int i = c.FirstGuest; i < c.FirstDocker; i++) { float hx = c.HomeX[i - c.FirstGuest], hz = c.HomeZ[i - c.FirstGuest], d = MathF.Sqrt(hx * hx + (hz - m.Z) * (hz - m.Z)); if (d > 22 || !w.Food.Alive[c.PersonFood[i]]) continue; near++; if ((c.X[i] - m.X) * (c.X[i] - m.X) + (c.Z[i] - m.Z) * (c.Z[i] - m.Z) > 24 * 24) ran++; } for (int b = 0; b < c.Bx.Length; b++) if (c.Bv[b] > 2) on++;
            T.Check("a monster empties the beach round it, and boats put to sea", near > 4 && ran >= near * 0.8f && on > 4, $"of {near} guests near it {ran} ran, {on} of {c.Bx.Length} boats under way"); var night = new World(new MatchSetup { Seed = 7, Hour = 22 }); Populate.Town(night); T.Check("nobody lies on the beach at night", night.Crowd.FirstDocker == night.Crowd.FirstGuest && night.Crowd.People < 3010, $"{night.Crowd.People - 3000} people beyond those of the town (dockers)");
        }
        {
            var w = new World(7); Populate.Town(w); var c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, 0, 60, 5, 0)); int fell = 0, listen = 0, before = 0, after = 0; var lay = new bool[c.People]; foreach (byte b in c.Inside) if (b == 2) before++; for (int i = 0; i < 60 * 40; i++) { m.In.MoveZ = i / 600 % 2 == 0 ? 1 : -1; w.Step(); w.Events.Clear(); if (i % 6 != 0) continue; for (int p = 0; p < c.FirstGuest; p++) { bool l = c.Doing[p] == Deed.Fall; if (l && !lay[p]) fell++; lay[p] = l; float dx = c.X[p] - m.X, dz = c.Z[p] - m.Z, d = dx * dx + dz * dz; if (i == 1200 && c.Doing[p] == Deed.Stare && d > 100 * 100 && d < 210 * 210) listen++; } } foreach (byte b in c.Inside) if (b == 2) after++;
            T.Check("panic: some help the fallen up, streets away people stop and listen", fell > 20 && c.Helped > 3 && c.Helped < fell && listen > 20, $"{fell} fell, {c.Helped} were helped up; {listen} listen 100 to 210 m away; {before} people indoors at first, {after} after 40 s");
        }
        {
            int without = 0, bad = 0, lorries = 0, ran = 0, near = 0, far = 0; string which = ""; for (uint q = 1; q <= 8; q++)
            {
                var w = new World(q); Populate.Town(w); var c = w.Crowd; int n = c.People - c.FirstDocker; if (n == 0) { without++; which += " " + q; continue; } lorries += c.Lx.Length; w.Add(new Monster(Species.Deepmaw, 0, 3000, 0.31f, 0)); for (int i = 0; i < 1800; i++) { w.Step(); w.Events.Clear(); }
                for (int i = c.FirstDocker; i < c.People; i++) { if (w.Town.Solid(c.X[i], c.Y[i] + 1, c.Z[i]) || w.Island.Inland(c.X[i], c.Z[i]) < 1) bad++; int k = i - c.FirstGuest; float hx = c.X[i] - c.HomeX[k], hz = c.Z[i] - c.HomeZ[k]; if (hx * hx + hz * hz > 100) far++; } for (int k = 0; k < c.Lx.Length; k++) if (w.Town.Solid(c.Lx[k], w.Island.HeightAt(c.Lx[k], c.Lz[k]) + 1, c.Lz[k])) bad++; if (q > 3) continue;
                w = new World(q); Populate.Town(w); c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, c.X[c.FirstDocker], c.Z[c.FirstDocker], 4, 0)); for (int i = 0; i < 720; i++) { w.Step(); w.Events.Clear(); } for (int i = c.FirstDocker; i < c.People; i++) if (w.Food.Alive[c.PersonFood[i]]) { near++; float hx = c.X[i] - m.X, hz = c.Z[i] - m.Z; if (hx * hx + hz * hz > 28 * 28) ran++; }
            }
            T.Check("dockers work behind the quays and run like the rest", without <= 2 && bad == 0 && far == 0 && lorries > 4 && ran > near * 0.7f, $"8 towns: {without} without a quay{which}; {bad} in a wall or the water, {far} strayed; {lorries} lorries; {ran} of {near} ran from a monster among them");
        }
        {
            int cars = 0, bad = 0, least = 999; for (uint q = 1; q <= 6; q++) { var w = new World(q); Populate.Town(w); int here = 0; foreach (var i in w.Furniture.All) if (i.What == Thing.Covered) { here++; float a = MathF.Sin(i.Yaw), b = MathF.Cos(i.Yaw); for (float d = -2.1f; d <= 2.1f; d += 0.7f) if (w.Town.Solid(i.X + a * d, i.Y + 0.5f, i.Z + b * d) || w.Town.OutRoad(i.X + a * d, i.Z + b * d)) { bad++; break; } } cars += here; least = Math.Min(least, here); }
            T.Check("covered cars stand in the gardens, not in walls or on roads", least >= 5 && bad == 0, $"6 towns: {cars}, at least {least} in each, {bad} badly placed");
        }
        {   // the owner's third point: eating while small. A player who aims up to 35 degrees off eats at least as often as in the web version (tools/test/clumsy.js, nine runs: 14, 32, 42 a minute at R 0.3, 0.6 and 1)
            float[] size = { 0.3f, 0.6f, 1 }, web = { 14, 32, 42 }; var meals = new int[12]; System.Threading.Tasks.Parallel.For(0, 12, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                float r = size[i % 3]; var w = new World((uint)(i / 3) + 1); Populate.Town(w); var g = new Rng((uint)i + 5); float th = MathF.PI / 2 - 0.4f + g.Range(-0.1f, 0.1f), d = w.Island.CoastAt(th) - 10 - r; var m = w.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r, g.Range(0, 6.28f))); var b = new Core.Play.ClumsyPilot(m, (uint)(i / 3) + 1); float mass = m.Mass;
                for (int t = 0; t < 1800; t++) { m.Mass = mass; m.R = r; m.Stomach = 0; b.Step(w); w.Step(); w.Events.Clear(); } meals[i] = m.Eaten;
            });
            float A(int k) { int n = 0; for (int i = k; i < 12; i += 3) n += meals[i]; return n / 2f; } T.Check("a clumsy player eats at least as often as in the web version", A(0) >= web[0] && A(1) >= web[1] && A(2) >= web[2], $"meals a minute at R 0.3, 0.6, 1: {A(0):F0}, {A(1):F0}, {A(2):F0}; web 14, 32, 42");
            var v = new World(7); Populate.Town(v); var c = v.Crowd; int p0 = 0; while (c.Inside[p0] != 0 || c.Stands[p0] || MathF.Abs(c.X[p0]) > 200) p0++; var h = v.Add(new Monster(Species.Deepmaw, c.X[p0] + 12, c.Z[p0], 3.2f, 0)); float fast = 0; for (int t = 0; t < 900; t++) { h.In.MoveX = c.X[p0] - h.X; h.In.MoveZ = c.Z[p0] - h.Z; v.Step(); v.Events.Clear(); if (!v.Food.Alive[c.PersonFood[p0]]) break; for (int i = 0; i < c.FirstGuest; i++) if (c.Fear[i] > 0.5f && c.Air[i] <= 0) fast = MathF.Max(fast, MathF.Sqrt(c.Vx[i] * c.Vx[i] + c.Vz[i] * c.Vz[i])); }
            T.Check("nobody outruns a small one that walks", !v.Food.Alive[c.PersonFood[p0]] && fast > 1 && fast < 0.95f * Growth.Speed(3.2f), $"caught {!v.Food.Alive[c.PersonFood[p0]]}; the fastest ran {fast:F1} m/s, it walks {Growth.Speed(3.2f):F1}");
        }
        {   // traffic: after three minutes it still flows (once all 500 stood, for ever), nobody drives through the others; the same in a town where houses have fallen on the roads
            string said = ""; bool ok = true; foreach (bool ruin in new[] { false, true })
            {
                var w = new World(7); Populate.Town(w); var c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, ruin ? 60 : 3000, ruin ? 60 : 3000, ruin ? 14 : 0.3f, 0)); int t = 0; for (; ruin && t < 60 * 40; t++) { m.In.MoveX = MathF.Sin(t / 300f); m.In.MoveZ = MathF.Cos(t / 170f); w.Step(); w.Events.Clear(); }
                void Go(int s) { for (int i = 0; i < 60 * s; i++) { m.X = m.Z = 3000; m.In = default; w.Step(); w.Events.Clear(); } } Go(120); var x = (float[])c.Cx.Clone(); var z = (float[])c.Cz.Clone(); Go(60); int all = 0, stuck = 0, pairs = 0; for (int i = 0; i < c.Cars; i++) if (w.Food.Alive[c.CarFood[i]] && c.Wreck[i] == 0) { all++; if (MathF.Abs(c.Cx[i] - x[i]) + MathF.Abs(c.Cz[i] - z[i]) < 5) stuck++; for (int j = 0; j < i; j++) if (w.Food.Alive[c.CarFood[j]] && c.Wreck[j] == 0 && MathF.Abs(c.Cx[i] - c.Cx[j]) + MathF.Abs(c.Cz[i] - c.Cz[j]) < 2) pairs++; }
                ok &= stuck < 0.12f * all && pairs < 8; said += $"{(ruin ? "after a rampage" : "quiet town")}: {stuck} of {all} stood for the whole third minute, {pairs} pairs in one another; ";
            }
            T.Check("the traffic still flows after three minutes", ok, said);
        }
        {   // drivers: before a monster on the boulevard they turn round or leave the car; nobody stays off the road, and the cars left are fetched when it has gone
            var w = new World(7); Populate.Town(w); var c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, 0, 60, 4, 0)); for (int i = 0; i < 60 * 40; i++) { m.In.MoveZ = i / 600 % 2 == 0 ? 1 : -1; w.Step(); w.Events.Clear(); } int left = 0, moving = 0; for (int i = 0; i < c.Cars; i++) if (c.Left[i]) { left++; if (c.Cv[i] > 0.1f && c.Wreck[i] == 0) moving++; }
            int turned = c.TurnedRound, gone = c.Abandoned; m.X = 3000; m.Z = 3000; m.In = default; for (int i = 0; i < 60 * 40; i++) { m.X = 3000; m.Z = 3000; w.Step(); w.Events.Clear(); } int still = 0; for (int i = 0; i < c.Cars; i++) if (c.Left[i] && w.Food.Alive[c.CarFood[i]] && c.Wreck[i] == 0) still++;
            T.Check("drivers turn round before a monster or leave the car", turned > 10 && gone > 5 && left > 0 && moving <= 3 && still == 0, $"{turned} turned round, {gone} were left; {left} stand at the end, {moving} still rolling; {still} left 40 s after it has gone");
        }
        {   // Free Play starts away from the boulevard: something small to eat within 20 steps (30 radii) of where the player comes ashore, and on the way inland
            int spots = 0, empty = 0, least = 999, hares = 0, walls = 0; var near = new int[8192]; for (uint q = 1; q <= 8; q++)
            {
                var s = Core.Modes.Setup.Free(q, 3); var w = new World(new MatchSetup { Seed = q, StartR = 0.4f, Rules = s }); Populate.Town(w); s.StartR = 0.4f; var g = new Core.Modes.Match(w, s, new Core.Combat.Brawl(), w.Town); var P = g.Hero; float d = MathF.Sqrt(P.X * P.X + P.Z * P.Z); var F = w.Food; for (int e = 0; e < F.Count; e++) if (F.Kind[e] == (byte)FoodKind.Animal && F.Form[e] == Scurry.Hare) { hares++; if (w.Town.Solid(F.X[e], F.Y[e] + 0.3f, F.Z[e])) walls++; }
                for (int k = 0; k < 8; k++) { float x = P.X * (d - 10 * k) / d, z = P.Z * (d - 10 * k) / d; int n = F.Near(x, z, 12, near), small = 0; for (int i = 0; i < n; i++) if (F.Size[near[i]] <= P.MaxFood && F.Size[near[i]] > 0.12f * P.R) small++; spots++; if (small == 0) empty++; if (k == 0) least = Math.Min(least, small); }
            }
            T.Check("the first minute of Free Play: something small to eat close by", least > 0 && empty <= spots / 10 && hares > 1500 && walls == 0, $"8 towns: at least {least} where the player comes ashore; {empty} of {spots} places on the way inland without any; {hares} hares, {walls} in a wall");
        }
        { int both = 0, go = 0; for (int x = -4; x <= 4; x++) for (int z = -9; z <= 9; z++) for (float s = 0; s < 44; s += 0.25f) { float cx = x == 0 ? 0 : MathF.CopySign(118 + (Math.Abs(x) - 1) * 104, x); bool a = Crowd.Light(s, cx, z * 72, true) == 0, b = Crowd.Light(s, cx, z * 72, false) == 0; if (a && b) both++; if (a) go++; } T.Check("the lights never let both ways go", both == 0 && go > 1000, $"{both} moments with green for both"); }
        {
            var w = new World(7); Populate.Town(w); w.Add(new Monster(Species.Deepmaw, 0, 3000, 0.3f, 0)); var c = w.Crowd; int over = 0, waited = 0, hit = 0, seen = 0, calm = 0, inside = 0; var was = new bool[c.People]; for (int i = 0; i < 60 * 120; i++)
            {
                w.Step(); w.Events.Clear(); if (i % 30 != 0) continue; for (int p = 0; p < c.People; p++)
                {
                    if (i % 600 == 0 && i > 600 && !c.Sits[p]) { calm++; foreach (var f in w.Furniture.All) if (f.What is Thing.Table or Thing.Bench or Thing.Bin or Thing.Planter) { float fx = c.X[p] - f.X, gz = c.Z[p] - f.Z; if (fx * fx + gz * gz < (f.What == Thing.Table ? 0.7f : 0.16f)) { inside++; break; } } }
                    bool q = c.Waits(p); if (q) waited++; if (was[p] && !q) over++; was[p] = q; if (w.Town.At(Town.ColAt(c.X[p]), Town.RowAt(c.Z[p])) == 0) continue; float fz = c.Z[p] - 72 * MathF.Floor(c.Z[p] / 72); if (fz is > 9 and < 63 && (MathF.Abs(c.X[p]) - 22) % 104 < 87) continue; seen++;
                    for (int k = 0; k < c.Cars; k++) { float dx = c.X[p] - c.Cx[k], dz = c.Z[p] - c.Cz[k]; if (dx * dx + dz * dz > 36) continue; float s = MathF.Sin(c.Cyaw[k]), n = MathF.Cos(c.Cyaw[k]), along = MathF.Abs(dx * s + dz * n), side = MathF.Abs(dx * n - dz * s); if (along < 2 && side < 0.8f && c.Cv[k] > 1) hit++; }
                }
            }
            T.Check("people wait at the crossing and walk over", over > 150 && waited > over && hit <= seen / 100, $"{over} went over in two minutes, {hit} of {seen} looks at people on a road found one inside a moving car"); T.Check("people walk round tables, benches, bins and tubs", inside <= calm / 500, $"{inside} of {calm} looks found one standing in them");
        }
        { var w = new World(7); Populate.Town(w); var m = w.Add(new Monster(Species.Deepmaw, 15, 40, 6, 0)); int all = 0, left = 0, food = w.Food.Count; for (int i = 0; i < 600; i++) { m.In.MoveZ = 1; w.Step(); w.Events.Clear(); } for (int i = 0; i < w.Furniture.All.Count; i++) { all++; if (w.Furniture.Alive[i]) left++; } var s = new World(7); Populate.Town(s); var small = s.Add(new Monster(Species.Deepmaw, 15, 40, 0.35f, 0)); for (int i = 0; i < 600; i++) { small.In.MoveZ = 1; s.Step(); s.Events.Clear(); } int stand = 0; foreach (bool b in s.Furniture.Alive) if (b) stand++; T.Check("what stands on the pavement goes flat under a large one only", left < all - 5 && stand == all && all > 500, $"{all} things, {all - left} flat behind R 6, {all - stand} behind R 0.35"); }
        {   // a body of R 1.5 and one of R 5 along a pavement and through garden fences: what they touch goes, nothing before; it comes to rest on the ground, and one word tells a guest the same
            var w = new World(7); Populate.Town(w); var f = w.Furniture; var gate = f.Runs[f.RunOf[200]]; bool good = true; int hit = 0; float far = 0, off = 0; foreach (var (x, z, yaw, r) in new[] { (15f, 9f, 0f, 1.5f), (15, 9, 0, 5), (gate.X - 8, gate.Z - 8, 0.8f, 1.5f), (gate.X - 20, gate.Z - 20, 0.8f, 5) })
            {
                var m = w.Add(new Monster(Species.Deepmaw, x, z, r, yaw)); m.Y = w.Island.HeightAt(x, z); var was = (bool[])f.Alive.Clone(); for (int t = 0; t < 60 * 8; t++)
                {
                    m.In.MoveX = MathF.Sin(yaw); m.In.MoveZ = MathF.Cos(yaw); w.Step(); w.Events.Clear(); for (int i = 0; i < was.Length; i++) if (was[i] && !f.Alive[i]) { was[i] = false; hit++; var q = f.All[i]; float d = 1e9f; foreach (var l in w.Bodies.Of(m)) { var a = l.B - l.A; float u = Math.Clamp(((q.X - l.A.X) * a.X + (q.Z - l.A.Z) * a.Z) / (a.X * a.X + a.Z * a.Z + 1e-6f), 0, 1), dx = q.X - l.A.X - a.X * u, dz = q.Z - l.A.Z - a.Z * u; d = MathF.Min(d, MathF.Sqrt(dx * dx + dz * dz) - l.R); } far = MathF.Max(far, d - Furniture.Wide(q.What) - (q.What >= Thing.Fence ? 1 : 0)); }
                }
                m.Alive = false;
            }
            var v = new World(7); Populate.Town(v); v.Furniture.Follows = true; for (int i = 0; i < f.All.Count; i++) if (!f.Alive[i]) { v.Furniture.Hear(v, i, f.Word(i), f.Fates[i].At); for (float s = 0; s <= 5; s += 0.1f) { var a = f.Lie(i, f.Fates[i].At + s); var b = v.Furniture.Lie(i, f.Fates[i].At + s); good &= float.IsFinite(a.X + a.Y + a.Z + a.Over + a.High) && a.Y > w.Island.HeightAt(a.X, a.Z) - 0.01f; off = MathF.Max(off, MathF.Abs(a.X - b.X) + MathF.Abs(a.Z - b.Z) + MathF.Abs(a.Over - b.Over)); } }
            bool same = true; for (int i = 0; i < f.All.Count; i++) same &= f.Alive[i] == v.Furniture.Alive[i]; int panels = 0; for (int i = f.Panels; i < f.All.Count; i++) if (!f.Alive[i]) panels++; bool air = false; for (int i = 0; i < w.Crowd.People; i++) if (w.Crowd.Sits[i]) { float d = 1e9f; for (int k = 0; k < f.Panels; k++) if (f.Alive[k] && f.All[k].What is Thing.Bench or Thing.Table) d = MathF.Min(d, MathF.Abs(f.All[k].X - w.Crowd.X[i]) + MathF.Abs(f.All[k].Z - w.Crowd.Z[i])); air |= d > 2; }
            T.Check("things of the street and fences break where a body touches them, and lie the same on a guest", hit > 12 && panels > 3 && far < 0.35f && good && same && off < 0.6f && !air, $"{hit} went, {panels} panels of fences, farthest from the body {far:F2} m, a guest has them {off:F2} off, someone sits on air: {air}");
        }
        {   // cars: a foot presses the roof in where it stands, jaws tear a hole on their side; no whole car is touched from afar
            var w = new World(7); Populate.Town(w); var c = w.Crowd; var m = w.Add(new Monster(Species.Deepmaw, 3, -60, 2.5f, 0)); int pressed = 0, torn = 0, early = 0; float side = 9; for (int t = 0; t < 60 * 20; t++)
            {
                var p = (float[])c.Press.Clone(); var h = (float[])c.Torn.Clone(); m.In.MoveZ = 1; m.In.MoveX = 0.25f * MathF.Sin(t * 0.02f); m.In.Bite = t % 50 == 0; w.Step(); w.Events.Clear(); for (int i = 0; i < c.Cars; i++)
                {
                    if (c.Press[i] > p[i]) { pressed++; float d = 1e9f; foreach (var l in w.Bodies.Of(m)) d = MathF.Min(d, MathF.Min(MathF.Sqrt((l.A.X - c.Cx[i]) * (l.A.X - c.Cx[i]) + (l.A.Z - c.Cz[i]) * (l.A.Z - c.Cz[i])), MathF.Sqrt((l.B.X - c.Cx[i]) * (l.B.X - c.Cx[i]) + (l.B.Z - c.Cz[i]) * (l.B.Z - c.Cz[i]))) - l.R); if (d > Crowd.Half(c.CarKind[i]) + 0.6f) early++; }
                    if (h[i] == 0 && c.Torn[i] > 0) { torn++; float s0 = MathF.Sin(c.Cyaw[i]), c0 = MathF.Cos(c.Cyaw[i]), hx = c.Cx[i] + c.HurtX[i] * c0 + c.HurtZ[i] * s0, hz = c.Cz[i] - c.HurtX[i] * s0 + c.HurtZ[i] * c0, jx = m.X + 0.9f * m.R * MathF.Sin(m.Yaw), jz = m.Z + 0.9f * m.R * MathF.Cos(m.Yaw), was = MathF.Sqrt((c.Cx[i] - jx) * (c.Cx[i] - jx) + (c.Cz[i] - jz) * (c.Cz[i] - jz)), now = MathF.Sqrt((hx - jx) * (hx - jx) + (hz - jz) * (hz - jz)); side = MathF.Min(side, was + 0.3f - now); }
                }
            }
            T.Check("cars are crushed under a foot and torn on the side of the jaws", pressed > 4 && torn > 0 && early == 0 && side > 0, $"{pressed} pressed, {torn} bitten, {early} from too far away; the hole is nearer to the jaws than the middle by at least {side - 0.3f:F2} m");
        }
    }
}
