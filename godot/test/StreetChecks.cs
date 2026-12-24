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
            var p = w.Poles.All[n / 2]; var m = w.Add(new Monster(Species.Deepmaw, p.X, p.Z + 5, 2.8f, 0)); for (int i = 0; i < 240 && w.Food.Alive[p.Food]; i++) { m.In.MoveX = MathF.Sign(p.X - m.X) * MathF.Min(1, MathF.Abs(p.X - m.X)); m.In.MoveZ = MathF.Sign(p.Z - m.Z); w.Step(); w.Events.Clear(); }
            var s = v.Add(new Monster(Species.Deepmaw, p.X, p.Z + 3, 1.5f, 0)); for (int i = 0; i < 240; i++) { s.In.MoveZ = MathF.Sign(p.Z - s.Z); v.Step(); v.Events.Clear(); }
            T.Check("street lamps are food for the Heat Ray", n > 100 && same == n && !w.Food.Alive[p.Food] && m.Powers.Have(Power.Ray) > 0 && v.Food.Alive[p.Food], $"{n} lamps, {same} the same in two worlds; R 2.8 ate {m.Powers.Have(Power.Ray)}, R 1.5 leaves them");
        }
        {
            World Make() { var q = new World(7); Populate.Town(q); q.Add(new Monster(Species.Deepmaw, 0, 3000, 0.3f, 0)); return q; }
            var w = Make(); var v = Make(); var c = w.Crowd; int went = 0, came = 0, start = 0, found = 0, now = 0, same = 0, wall = 0; var was = new byte[c.People]; Array.Copy(c.Inside, was, was.Length); foreach (byte b in was) if (b == 2) start++; var near = new int[4096];
            for (int i = 0; i < 60 * 120; i++) { w.Step(); w.Events.Clear(); v.Step(); v.Events.Clear(); if (i % 6 == 0) for (int p = 0; p < c.People; p++) { byte b = c.Inside[p]; if (b == 2 && was[p] != 2) went++; if (b != 2 && was[p] == 2) came++; was[p] = b; } }
            for (int p = 0; p < c.People; p++) { if (c.Inside[p] == v.Crowd.Inside[p] && c.X[p] == v.Crowd.X[p]) same++; if (c.Inside[p] == 0 && w.Food.Alive[c.PersonFood[p]] && w.Town.Solid(c.X[p], c.Y[p] + 1, c.Z[p])) wall++; if (c.Inside[p] != 2) continue; now++; int n = w.Food.Near(c.X[p], c.Z[p], 0.5f, near); for (int k = 0; k < n; k++) if (near[k] == c.PersonFood[p]) found++; }
            T.Check("people go through the doors of the town and come out again", c.Doors.Count > 200 && start > 100 && went > 100 && came > 100 && now > 80 && now < 900 && found == 0 && wall < 12, $"{c.Doors.Count} doors; inside {start} at first, {now} after two minutes; {went} went in, {came} came out; {found} of those inside can be found, {wall} stand in a wall"); T.Check("doors: the same in two worlds", same == c.People, $"{same} of {c.People}");
            int home = -1, most = 0; var count = new System.Collections.Generic.Dictionary<int, int>(); for (int p = 0; p < c.People; p++) if (c.Inside[p] == 2) { int h = c.Doors[c.GoesTo[p]].House; count[h] = count.GetValueOrDefault(h) + 1; if (count[h] > most) { most = count[h]; home = h; } } var hb = w.Town.Buildings[home]; w.Breaking.Strike(BlowKind.Blow, hb.X, hb.Y + 6, hb.Z, hb.X, hb.Y + 6, hb.Z, 5, 0); for (int i = 0; i < 60; i++) { w.Step(); w.Events.Clear(); } int left = 0; for (int p = 0; p < c.People; p++) if (c.Inside[p] == 2 && c.Doors[c.GoesTo[p]].House == home) left++; T.Check("whoever is inside runs out when the house is hit", most > 1 && left == 0, $"{most} were in the house, {left} a second later");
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
    }
}
