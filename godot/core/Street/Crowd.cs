using System;

namespace Deepmaw.Core;

/// <summary>The people and cars of the town. Each is an entry of World.Food, so whoever is big enough can eat them; this system moves them. People walk round their blocks and run from what is bigger than they are;
/// cars keep lane and distance, obey the lights, stop before a body in the road and turn where the street ends. Everyone moves in every step but thinks in every third, in turns.</summary>
/// <summary>What a person does, in the order of the movements in assets/street/people_moves.bin (tools/port/people.py).</summary>
public enum Deed : byte { Idle, Walk, Run, Panic, Stare, Film, Point, Cower, Fall, Fly, Sit, Talk, Drive, Crouch, Creep }

public sealed partial class Crowd : ISystem
{
    public const int Think = 3; const float Cell = 4, CarCell = 12; const int Gw = 512, Cw = 192;
    public readonly int People, Cars; readonly Town town; readonly Food food;
    /// <summary>The entry in World.Food of each.</summary>
    public readonly int[] PersonFood, CarFood;
    /// <summary>Phase: place in the step, in cycles.</summary>
    public readonly float[] X, Z, Y, Vx, Vz, Yaw, Phase, Fear; readonly float[] pace, off; internal readonly sbyte[] dir; internal readonly int[] block;
    /// <summary>0 saloon, 1 van, 2 bus, 3 hatchback, 4 offroader, 5 pickup, 6 taxi, 7 police car, 8 ambulance, 9 fire engine (game/Street/CarShapes.cs).</summary>
    public readonly byte[] CarKind; public readonly float[] Cx, Cz, Cy, Cyaw, Cv; internal readonly float[] s, lane, laneNow; internal readonly sbyte[] cd; internal readonly bool[] alongX;
    readonly int[] head = new int[Gw * Gw], next, chead = new int[Cw * Cw], cnext;

    public Crowd(World w, Town t, int people = 3000, int cars = 500, bool beach = false)
    {
        town = t; food = w.Food; now = w; var g = new Rng(w.Rng.Next() > 0.5f ? 91u : 17u); int blocks = 0; foreach (var b in t.Block) if (b != 0) blocks++; if (blocks == 0) people = cars = 0; int all = people, guests = beach && people > 0 && Fine(w) ? Guests : 0, dockers = beach && people > 0 ? FindQuays(w) : 0; people += guests + dockers; People = people; Cars = cars;
        PersonFood = new int[people]; X = new float[people]; Z = new float[people]; Y = new float[people]; Vx = new float[people]; Vz = new float[people]; Yaw = new float[people]; Phase = new float[people]; Fear = new float[people]; pace = new float[people]; off = new float[people]; dir = new sbyte[people]; block = new int[people]; next = new int[people]; Mind(people); Garage(cars, people); Inside = new byte[people]; GoesTo = new short[people]; calm = new bool[people];
        CarFood = new int[cars]; CarKind = new byte[cars]; Cx = new float[cars]; Cz = new float[cars]; Cy = new float[cars]; Left = new bool[cars]; hurry = new float[cars]; lonely = new float[cars]; jam = new float[cars]; turnWay = new sbyte[cars]; turnFrom = new sbyte[cars]; turnAt = new float[cars]; Turns = new byte[cars]; stand = new float[cars]; Cyaw = new float[cars]; Cv = new float[cars]; s = new float[cars]; lane = new float[cars]; laneNow = new float[cars]; cd = new sbyte[cars]; alongX = new bool[cars]; cnext = new int[cars]; wish = new float[cars];
        Array.Fill(head, -1); Array.Fill(chead, -1);   // the lists of neighbours are built in every third step: empty until then
        for (int i = 0; i < all; i++)
        {
            int b; do { b = g.Chance(0.3f) ? g.Int(Town.Rows) * Town.Cols + Town.HalfCols - g.Int(2) : g.Int(t.Block.Length); } while (t.Block[b] == 0);
            block[i] = b; dir[i] = (sbyte)(g.Chance(0.5f) ? 1 : -1); off[i] = g.Range(-1.1f, 1.3f); pace[i] = g.Range(1.05f, 1.75f); Phase[i] = g.Range(0, 1); Around(Town.ColX(b % Town.Cols), Town.RowZ(b / Town.Cols), 1.6f + off[i], g.Next() * 2 * (Town.BlockW + Town.BlockD), out X[i], out Z[i]); Y[i] = t.Island.HeightAt(X[i], Z[i]); Stand(i, x: ref X[i], z: ref Z[i]); Solid(i); PersonFood[i] = food.Add(FoodKind.Person, X[i], Y[i], Z[i], 0, 0.5f, 0.9f);
        }
        OpenBeach(w, all, guests, dockers);
        for (int i = 0; i < cars; i++)
        {
            float u = g.Next(); CarKind[i] = KindOf(u); int tries = 0; do Place(g, i); while (!Road(alongX[i], lane[i], s[i]) && tries++ < 400); laneNow[i] = lane[i]; Put(i); Cyaw[i] = alongX[i] ? cd[i] * MathF.PI / 2 : cd[i] > 0 ? 0 : MathF.PI; float size = Bulk(CarKind[i]); CarFood[i] = food.Add(CarKind[i] is 1 or 2 or 8 or 9 ? FoodKind.Truck : FoodKind.Car, Cx[i], Cy[i], Cz[i], Cyaw[i], size, 0.9f);
        }
    }
    void Place(Rng g, int i)
    {
        cd[i] = (sbyte)(g.Chance(0.5f) ? 1 : -1); float half = town.Island.R0 * 0.75f; s[i] = g.Range(-half, half); Cv[i] = g.Range(5, 9);
        if (g.Chance(0.3f)) { alongX[i] = false; lane[i] = -cd[i] * (g.Chance(0.5f) ? 3 : 7.2f); }
        else if (g.Chance(0.5f)) { alongX[i] = false; lane[i] = (g.Chance(0.5f) ? 1 : -1) * (Town.HalfBoulevard + Town.BlockW + Town.Street / 2 + g.Int(4) * Town.PitchX) - cd[i] * 2.6f; }
        else { alongX[i] = true; lane[i] = (g.Int(13) - 6) * Town.PitchZ + cd[i] * 2.6f; }
    }
    /// <summary>Is there paved street with houses beside it at this place of a lane?</summary>
    bool Road(bool ax, float l, float at)
    {
        float x = ax ? at : l, z = ax ? l : at; if (ax) { int c = Town.ColAt(x), r = Town.RowAt(MathF.Round(l / Town.PitchZ) * Town.PitchZ + 1); return town.At(c, r) != 0 && town.At(c, r - 1) != 0; }
        int q = Town.RowAt(z); if (MathF.Abs(l) < 20) return town.At(Town.HalfCols, q) != 0 && town.At(Town.HalfCols - 1, q) != 0; return town.At(Town.ColAt(l - 14), q) != 0 && town.At(Town.ColAt(l + 14), q) != 0;
    }
    void Put(int i) { if (alongX[i]) { Cx[i] = s[i]; Cz[i] = laneNow[i]; } else { Cx[i] = laneNow[i]; Cz[i] = s[i]; } Cy[i] = Ground(Cx[i], Cz[i]); }
    /// <summary>The street, or the rubble of a fallen house on it.</summary>
    float Ground(float x, float z) => town.Island.HeightAt(x, z) + Rubble(x, z); float Rubble(float x, float z) => town.World?.Breaking is { Mounds.Changes: > 0 } b ? b.Mounds.HeightAt(x, z) : 0;
    /// <summary>Online guest: these were set from outside.</summary>
    internal void Placed(int i, bool car) { if (car) { Put(i); food.Move(CarFood[i], Cx[i], Cy[i], Cz[i], Cyaw[i]); } else { Y[i] = i >= FirstGuest ? Stand(X[i], Z[i]) : Ground(X[i], Z[i]); food.Move(PersonFood[i], X[i], Y[i], Z[i], Yaw[i]); } }
    static void Around(float x0, float z0, float o, float t, out float x, out float z)
    {
        float w = Town.BlockW, d = Town.BlockD; if (t < w) { x = x0 + t; z = z0 + o; } else if (t < w + d) { x = x0 + w - o; z = z0 + t - w; } else if (t < 2 * w + d) { x = x0 + w - (t - w - d); z = z0 + d - o; } else { x = x0 + o; z = z0 + d - (t - 2 * w - d); }
    }
    static int Key(float x, float z, float cell, int n) => ((int)MathF.Floor(x / cell) & (n - 1)) + ((int)MathF.Floor(z / cell) & (n - 1)) * n;
    static int CarKey(float x, float z) { int a = (int)MathF.Floor(x / CarCell) % Cw, b = (int)MathF.Floor(z / CarCell) % Cw; if (a < 0) a += Cw; if (b < 0) b += Cw; return a + b * Cw; }

    public void Step(World w, float dt)
    {
        if (w.Isles is { HomeThere: false }) { Alarm = 0; return; }
        Alarm = MathF.Max(0, Alarm - dt); int turn = (int)(w.Tick % Think); if (turn == 0) { for (int j = 0; j < linked; j++) head[cells[j]] = -1; /* only those of last time: the whole table is a megabyte */ linked = 0; scared = false; for (int i = 0; i < People; i++) if (food.Alive[PersonFood[i]] && Inside[i] != 2) { scared |= Fear[i] > 0.55f; int k = Key(X[i], Z[i], Cell, Gw); next[i] = head[k]; head[k] = i; if (cells.Length <= linked) Array.Resize(ref cells, People + 64); cells[linked++] = k; } }
        if (turn == 0) { Array.Fill(chead, -1); for (int i = 0; i < Cars; i++) if (food.Alive[CarFood[i]]) { int k = CarKey(Cx[i], Cz[i]); cnext[i] = chead[k]; chead[k] = i; } }
        long third = w.Tick / Think; Blows(w, dt); for (int i = 0; i < People; i++)
        {
            int e = PersonFood[i]; if (!food.Alive[e]) continue; if (Inside[i] == 2) { if (i % Think == turn) Indoors(w, i); continue; } if (Air[i] > 0) { Sail(i, dt); continue; } if (food.Held[e] > w.Time) { Vx[i] = Vz[i] = 0; continue; } /* between the jaws */ bool now = Turn(i, turn, third); bool bather = i >= FirstGuest; if (now) { if (bather) Bathe(w, i, dt * Think * (calm[i] ? 2 : 1)); else Decide(w, i, dt * Think * (calm[i] ? 2 : 1)); } X[i] += Vx[i] * dt; Z[i] += Vz[i] * dt; if (Vx[i] == 0 && Vz[i] == 0) { if (!now) continue; } else Phase[i] += MathF.Sqrt(Vx[i] * Vx[i] + Vz[i] * Vz[i]) * dt * (Doing[i] is Deed.Run or Deed.Panic ? 1 / 2.5f : 1 / 1.25f /* metres in a whole cycle, as the feet go (people.bin, Walk) */); if (now) { if (!Sits[i] && Inside[i] == 0) { Beside(i); Solid(i); } Y[i] = bather ? Stand(X[i], Z[i]) : Ground(X[i], Z[i]) + Raised(block[i], X[i], Z[i]); food.Move(e, X[i], Y[i], Z[i], Yaw[i]); }
        }
        Sail(w, dt); Haul(w, dt); for (int i = 0; i < Cars; i++) if (Wreck[i] != 0) { if (food.Alive[CarFood[i]]) Tumble(w, i, dt); } else if (food.Alive[CarFood[i]]) { Drive(w, i, dt); food.Move(CarFood[i], Cx[i], Cy[i], Cz[i], Cyaw[i]); }
    }
    int[] cells = Array.Empty<int>(); int linked;
    bool scared; bool[] calm = Array.Empty<bool>();   // somebody is afraid; and who walks far from every monster: such a one thinks ten times a second instead of twenty (nobody can see the difference from there)
    /// <summary>Is it this one's turn to think?</summary>
    bool Turn(int i, int turn, long third) => i % Think == turn && (!calm[i] || (third + i & 1) == 0);
    void Decide(World w, int i, float dt)
    {
        float x = X[i], z = Z[i]; int c = block[i] % Town.Cols, r = block[i] / Town.Cols; float x0 = Town.ColX(c), z0 = Town.RowZ(r), x1 = x0 + Town.BlockW, z1 = z0 + Town.BlockD, m = 1.6f + off[i], v = pace[i], dx, dz;
        // whom to run from: the nearest monster that is no longer smaller than a dog
        float gx = 0, gz = 0, gd = 1e9f, gr = 0, clear = 1e9f; seen = 1e9f; foreach (var o in w.Monsters) { if (!o.Alive || o.R < 0.3f) continue; float ox = x - o.X, oz = z - o.Z, od = MathF.Sqrt(ox * ox + oz * oz) + 0.01f; clear = MathF.Min(clear, od - Math.Clamp(20 * o.R, 14, 220)); if (od < seen) { seen = od; seenR = o.R; seenX = ox / od; seenZ = oz / od; } if (od < Alarms(o.R) && od < gd) { gd = od; gr = o.R; gx = ox / od; gz = oz / od; } }
        Fear[i] = gd < 1e8f ? MathF.Min(1, Fear[i] + dt * 2.5f) : MathF.Max(0, Fear[i] - dt * 0.18f); float fear = Fear[i];
        calm[i] = clear > 90 && fear == 0 && over[i] == 0 && Inside[i] == 0;
        float dn = z - z0, ds = z1 - z, dw = x - x0, de = x1 - x, q = MathF.Min(MathF.Min(dn, ds), MathF.Min(dw, de)); int d = dir[i];
        if (!Sits[i] && !Stands[i] && over[i] == 0) m = q == dn ? Past(x, z, d, 0, 0, 1, q, m) : q == ds ? Past(x, z, -d, 0, 0, -1, q, m) : q == de ? Past(x, z, 0, d, -1, 0, q, m) : Past(x, z, 0, -d, 1, 0, q, m);   // round the furniture
        if (q == dn) { dx = d; dz = (m - dn) * 0.7f; } else if (q == ds) { dx = -d; dz = (ds - m) * 0.7f; } else if (q == de) { dz = d; dx = (de - m) * 0.7f; } else { dz = -d; dx = (m - dw) * 0.7f; }
        if (fear > 0.05f) { v = MathF.Min(v + fear * 4, Pace(i, gr)); if (gd < 1e8f) { dx = dx * (1 - fear * 0.8f) + gx * fear * 1.6f; dz = dz * (1 - fear * 0.8f) + gz * fear * 1.6f; } }
        // others beside it are given way to (1.2 m); as far as 4 m away their fear counts, but only while somebody is afraid at all
        float sx = 0, sz = 0, look = scared && clear < 60 ? Cell : 1.19f; /* fear is handed on over a few people, not across the town */ caught = 0; fallen = -1; int a0 = (int)MathF.Floor((x - look) / Cell), a1 = (int)MathF.Floor((x + look) / Cell), b0 = (int)MathF.Floor((z - look) / Cell), b1 = (int)MathF.Floor((z + look) / Cell);
        for (int a = a0; a <= a1; a++) for (int b = b0; b <= b1; b++) for (int j = head[(a & (Gw - 1)) + (b & (Gw - 1)) * Gw]; j >= 0; j = next[j]) { float ox = x - X[j], oz = z - Z[j], o = ox * ox + oz * oz; if (j == i) continue; if (Fear[j] > 0.55f && Fear[j] > caught) caught = Fear[j]; if (down[j] > 0.5f && o < 6) fallen = j; if (o > 1.4f || o < 1e-6f) continue; o = MathF.Sqrt(o); float p = (1.18f - o) / o; sx += ox * p; sz += oz * p; }
        if (Through(i, dt, gd, ref v)) return;
        if (Behave(w, i, dt, gd, gx, gz, ref v, ref dx, ref dz)) { Vx[i] = Vz[i] = 0; return; }
        dx += sx * 0.9f; dz += sz * 0.9f; Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(dx, dz)) * MathF.Min(1, dt * 7); Vx[i] = MathF.Sin(Yaw[i]) * v; Vz[i] = MathF.Cos(Yaw[i]) * v;
        if (town.Island.Inland(x + Vx[i] * 0.6f, z + Vz[i] * 0.6f) < 6) { float l = MathF.Sqrt(x * x + z * z) + 1; Yaw[i] = MathF.Atan2(-x / l, -z / l); Vx[i] = -x / l * v; Vz[i] = -z / l * v; }   // not into the sea
        if (over[i] == 0) if (x < x0 - 8 || x > x1 + 8 || z < z0 - 8 || z > z1 + 8) { int nc = Town.ColAt(x), nr = Town.RowAt(z); if (town.At(nc, nr) != 0) block[i] = nr * Town.Cols + nc; }
    }
    /// <summary>Houses are walls for people as well, on their block's side of the pavement (parks are open).</summary>
const float Clear = Town.Walk - 0.3f;   // half a body before the wall
    void Solid(int i)
    {
        int c = Town.ColAt(X[i]), r = Town.RowAt(Z[i]); if (town.At(c, r) != 1) return; float x0 = Town.ColX(c) + Clear, x1 = x0 + Town.BlockW - 2 * Clear, z0 = Town.RowZ(r) + Clear, z1 = z0 + Town.BlockD - 2 * Clear, a = X[i] - x0, b = x1 - X[i], e = Z[i] - z0, f = z1 - Z[i], m = MathF.Min(MathF.Min(a, b), MathF.Min(e, f)); if (m <= 0) return;
        if (m == a) X[i] = x0; else if (m == b) X[i] = x1; else if (m == e) Z[i] = z0; else Z[i] = z1;
    }
    static byte KindOf(float u) => (byte)(u < 0.28f ? 0 : u < 0.46f ? 3 : u < 0.6f ? 4 : u < 0.66f ? 5 : u < 0.74f ? 6 : u < 0.87f ? 1 : u < 0.895f ? 7 : u < 0.91f ? 8 : u < 0.92f ? 9 : u < 0.94f ? 1 : 2);
    static float Bulk(byte kind) => kind switch { 2 or 9 => 3.2f, 1 => 2, 8 => 2.2f, 4 or 5 => 1.75f, 3 => 1.5f, _ => 1.6f };
    /// <summary>Height and half the width of a kind of car, metres, for cameras.</summary>
    public static float Tall(byte kind) => kind switch { 2 or 9 => 2.95f, 1 or 8 => 2.25f, 4 or 5 => 1.8f, _ => 1.5f }; public static float Wide(byte kind) => kind is 2 or 9 ? 1.25f : 1;
    public static float Half(byte kind) => kind switch { 2 => 6.2f, 9 => 4.3f, 1 or 8 or 5 => 2.8f, 3 => 2.15f, _ => 2.45f };
    float[] wish = Array.Empty<float>();   // how fast each car wants to go
    void Drive(World w, int i, float dt)
    {
        if (Left[i]) { Leave(w, i, dt); return; } bool ax = alongX[i], flees = hurry[i] > 0; if (flees) hurry[i] -= dt; float at = s[i], d = cd[i], v = Cv[i], top = 7.5f + i % 7 * 0.75f + (flees ? 5 : 0), free = 40, half = Half(CarKind[i]); bool barred = false, held = false, buried = false;
        if (i % Think == (int)(w.Tick % Think)) {   // twenty times a second it looks about: who is ahead, the light, monsters, rubble, the end of the street
        stand[i] = stand[i] < 0 ? MathF.Min(0, stand[i] + Think * dt) : v < 0.3f ? stand[i] + Think * dt : 0; if (stand[i] > 5 + 3 * Dice(i, 92)) stand[i] = -5;   // whoever has stood for a while without a red light has the right of way over those across for five seconds: in a full crossing all waited for one another, for ever
        float other = 2 * (ax ? MathF.Round(lane[i] / Town.PitchZ) * Town.PitchZ : StreetX(lane[i])) - lane[i]; for (int k = 0; k < 2; k++) for (float a = 0; a <= 24; a += CarCell)
        {
            float ln0 = k == 0 ? lane[i] : other; if (k == 1 && (int)MathF.Floor(other / CarCell) == (int)MathF.Floor(lane[i] / CarCell)) break; for (int j = chead[CarKey(ax ? at + d * a : ln0, ax ? ln0 : at + d * a)]; j >= 0; j = cnext[j])
            {
                if (j == i) continue; float along = ((ax ? Cx[j] : Cz[j]) - at) * d; if (along < 0 || along == 0 && j > i) continue;
                // along the same street only who is in this lane or on its way into it counts: one that turned at the end stood nose to nose with those behind it, for ever. Of those across, whoever stands in the way; with the right of way not even they
                if (alongX[j] == ax ? cd[j] != cd[i] || MathF.Abs(lane[j] - lane[i]) > 1 : stand[i] < 0 || MathF.Abs((ax ? Cz[j] : Cx[j]) - laneNow[i]) > 1.9f) continue; free = MathF.Min(free, along - half - (alongX[j] == ax ? Half(CarKind[j]) : 1) - 1.6f);
            }
        }
        // the light at the next crossing: 72 m or 104 m apart, the boulevard in the middle
        float mid, wide = 8; if (ax) { float k = at * d, c0 = Town.HalfBoulevard + Town.BlockW + 8; if (k < 0 && k > -c0) { mid = 0; wide = Town.HalfBoulevard; } else mid = k < 0 ? -c0 - MathF.Floor((-k - c0) / Town.PitchX) * Town.PitchX : c0 + MathF.Ceiling(MathF.Max(0, k - c0) / Town.PitchX) * Town.PitchX; mid *= d; } else mid = MathF.Ceiling(at * d / Town.PitchZ) * Town.PitchZ * d;
        float line = (mid - at) * d - wide - half - 5; if (line > -1.2f && line < 26) Elsewhere(w, i, ax, at, d, mid, wide, half); bool turns = turnWay[i] != 0;
        if (!flees && line > -1.2f && line < 26 && Light(w.Time, ax ? mid : StreetX(lane[i]), ax ? MathF.Round(lane[i] / Town.PitchZ) * Town.PitchZ : mid, ax) is var show && (show == 2 || show == 1 && line > v * v / 12)) { free = MathF.Min(free, MathF.Max(0, line)); stand[i] = MathF.Min(0, stand[i]); } else if (!flees && !turns && line > -1.2f && line < 14 && Full(i, ax, at, d, lane[i], line + half, (mid - at) * d + wide + 2 * half + 2, 2)) { free = MathF.Min(free, MathF.Max(0, line)); stand[i] = MathF.Min(0, stand[i]); held = true; }   // nobody drives onto a crossing whose far side is full
        foreach (var m in w.Monsters) { if (!m.Alive || m.R < 0.3f) continue; float along = ((ax ? m.X : m.Z) - at) * d, side = MathF.Abs((ax ? m.Z : m.X) - laneNow[i]); if (along > -1 && along < 60 && side < 1.2f + m.R) free = MathF.Min(free, MathF.Max(0, along - half - 1.5f * m.R - 3)); if (m.R > 0.9f && Startle(i, m, along, side, d)) { if (Left[i]) return; d = cd[i]; } }
        if (town.World?.Breaking is { Mounds.Changes: > 0 }) if (Rubble(Cx[i], Cz[i]) > 0.5f) { float Out(float w0) { float a = 2; while (a < 40 && Rubble(ax ? at + w0 * a : Cx[i], ax ? Cz[i] : at + w0 * a) > 0.5f) a += 2; return a; } buried = true; barred = Out(-d) < Out(d); if (barred) free = 0; } /* it works its way out at a walk, the shorter way: never through the heap */ else for (float a = 1; a <= 19; a += 3) { float q = at + d * (half + a); if (Rubble(ax ? q : laneNow[i], ax ? laneNow[i] : q) > 0.5f) { free = MathF.Min(free, MathF.Max(0, a - 3)); barred = a < 7; break; } }   // a fallen house bars the road: whoever has stood before it for a while turns round as soon as there is a gap
        bool queued = v < 0.3f && free < 1; /* in a queue behind a barred street only the first knew that there is no way on: whoever has stood for longer than any red light turns round as well, the last one first */ if (!barred && !held && !queued) jam[i] = MathF.Max(0, jam[i] - Think * dt); else if ((jam[i] += Think * dt) > (barred ? 2 : held ? 24 : 45) + 3 * Dice(i, 91)) { jam[i] -= 1; if (Road(ax, lane[i], at - d * (half + 9)) && Gap(i, ax, at, d, half)) { lane[i] = back; cd[i] = (sbyte)-cd[i]; d = -d; hurry[i] = 3; jam[i] = 0; } }
        wish[i] = Math.Clamp(MathF.Sqrt(MathF.Max(0, 9 * free)), 0, buried ? 1.5f : top);
        if (!Road(ax, lane[i], at + d * (half + 7))) { wish[i] = MathF.Min(wish[i], 3); if (!Road(ax, lane[i], at + d * half)) { if (Gap(i, ax, at, d, half)) { lane[i] = back; cd[i] = (sbyte)-cd[i]; d = -d; } else wish[i] = 0; } }
        }
        if (turnWay[i] != 0 && Corner(i)) return;
        float go = wish[i]; v = go < v ? MathF.Max(go, v - 9 * dt) : MathF.Min(go, v + 2.6f * dt);
        Cv[i] = v; s[i] = at + d * v * dt; float ln = laneNow[i], slide = MathF.Max(v, 2.5f) * dt, dl = Math.Clamp(lane[i] - ln, -slide, slide); laneNow[i] = ln + dl; Put(i); float side2 = dl / MathF.Max(1e-5f, dt), yaw = dl == 0 ? ax ? d * MathF.PI / 2 : d > 0 ? 0 : MathF.PI : ax ? MathF.Atan2(d * v + (v < 0.1f ? d : 0), side2) : MathF.Atan2(side2, d * v + (v < 0.1f ? d : 0)); if (yaw != Cyaw[i]) Cyaw[i] += Num.AngDiff(Cyaw[i], yaw) * MathF.Min(1, dt * 4);
    }
    /// <summary>Whether somebody no faster than slow is in this lane, going this way, between two distances ahead.</summary>
    bool Full(int i, bool ax, float at, float d, float ln, float from, float to, float slow, int way = 1)
    {
        for (float a = from - CarCell; a <= to + CarCell; a += CarCell) for (int k = 0; k < 2; k++) for (int j = chead[CarKey(ax ? at + d * a : k == 0 ? ln : laneNow[i], ax ? k == 0 ? ln : laneNow[i] : at + d * a)]; j >= 0; j = cnext[j]) { if (j == i || alongX[j] != ax || cd[j] * d * way < 0 || Cv[j] > slow) continue; float along = ((ax ? Cx[j] : Cz[j]) - at) * d, h = Half(CarKind[j]); if (along + h > from && along - h < to && (MathF.Abs(lane[j] - ln) < 1 /* on its way into it */ || MathF.Abs((ax ? Cz[j] : Cx[j]) - ln) < 1.9f)) return true; } return false;
    }
    /// <summary>Whether there is room beside it, in the lane that goes back, to turn into.</summary>
    bool Gap(int i, bool ax, float at, float d, float half)
    {
        float c = ax ? MathF.Round(lane[i] / Town.PitchZ) * Town.PitchZ : StreetX(lane[i]); back = 2 * c - lane[i]; if (!Full(i, ax, at, d, back, -half - 5, half + 3, 99, -1)) return true; if (ax || MathF.Abs(lane[i]) > 20) return false;
        back = MathF.CopySign(10.2f - MathF.Abs(back), back); return !Full(i, ax, at, d, back, -half - 5, half + 3, 99, -1);   // the boulevard has two lanes each way (3 and 7.2 m from its middle)
    }
    float back;
    /// <summary>What the lights at the crossing with its middle at (cx, cz) show to those who drive along x (or along z): 0 go, 1 amber, 2 stop. Never go for both. game/Street/FurnitureView.cs shows the same.</summary>
    /// <summary>Where a crossing is in its round of 22 s: at 0 those along x may go, at 11 those along z.</summary>
    static float Clock(float time, float cx, float cz) { int h = (int)MathF.Round(cx / 8) * 7 + (int)MathF.Round(cz / 8) * 5; return (time + (h & 7) * 1.9f) % 22; }
    public static int Light(float time, float cx, float cz, bool alongX) { float p = (Clock(time, cx, cz) + (alongX ? 0 : 11)) % 22; return p < 8.5f ? 0 : p < 10.5f ? 1 : 2; }
    /// <summary>The middle of the street a lane along z belongs to.</summary>
    static float StreetX(float lane) => MathF.Abs(lane) < 20 ? 0 : MathF.CopySign(Town.HalfBoulevard + Town.BlockW + 8 + MathF.Round((MathF.Abs(lane) - 118) / Town.PitchX) * Town.PitchX, lane);
}
