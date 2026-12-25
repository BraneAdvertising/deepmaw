using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>A garden with its house (number in Town.Buildings): middle and size along x and z, and the way its front looks (Kind.Turned).</summary>
public readonly record struct Lot(float X, float Z, float W, float D, int House, int Turn);

/// <summary>The edge of the town: its streets go on with houses in gardens, some become country roads that end at farms, one goes down to a small harbour in the flat valley. All from the seed.
/// Roads are kept as a map of distances to their edge; the ground is painted from the same map (shaders/city/ground.gdshader).</summary>
public sealed class Suburb
{
    public const int S = 1024; public const float Far = 12, Street = 3.4f, Lane = 2.6f, Drive = 1.35f;
    /// <summary>Metres to the edge of the nearest road, below 0 on it; at most Far.</summary>
    public readonly float[] Road = new float[S * S]; public readonly List<Lot> Lots = new(); public readonly List<(float X, float Z, float W, float D)> Yards = new(); public int Farms, Harbour, Streets;
    readonly Town town; readonly Island isle; readonly Rng g; readonly float half; readonly List<(float x0, float z0, float x1, float z1)> taken = new();
    readonly record struct End(float X, float Z, int Dx, int Dz, float Length, float X1, float Z1);

    public Suburb(Town t, uint seed)
    {
        town = t; isle = t.Island; half = isle.Half; g = new Rng(seed ^ 0x5b3b); Array.Fill(Road, Far); var ends = new List<End>();
        for (int k = -Town.HalfRows; k <= Town.HalfRows; k++) foreach (int d in new[] { -1, 1 }) Leave(ends, true, 72 * k, d);
        for (int k = -1; k < Town.HalfCols; k++) foreach (int side in k < 0 ? new[] { 1 } : new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) Leave(ends, false, k < 0 ? 0 : side * (118 + 104 * k), d);
        Port(ends); Country(ends); foreach (var e in ends.ToArray()) if (e.Length > 60) foreach (int side in new[] { -1, 1 }) if (g.Chance(0.55f)) Branch(ends, e, MathF.Min(66, e.Length), side);
        bool petrol = false, tower = false;
        foreach (var e in ends)
        {
            if (e.Length < 34) continue; Streets++;
            if (!petrol && e.Length > 60 && g.Chance(0.5f)) petrol = House("petrol", e, 24, g.Chance(0.5f) ? 1 : -1, 26); if (!tower && e.Length > 90) tower = House("watertower", e, e.Length - 8, 1, 6);
            foreach (int side in new[] { -1, 1 }) for (float s = 13; s < e.Length;) { string n = Homes[g.Int(Homes.Length)]; var k = Kind.Of(Kind.Shape(n)); s += k.LotW / 2; if (!g.Chance(0.97f - 0.35f * s / e.Length) || !House(n, e, s, side, 0)) { s += 5 - k.LotW / 2; continue; } s += k.LotW / 2 + 1.2f; }
        }
        // some plots are refused because their street climbs; a second walk fills what the dice left free elsewhere, so a town keeps its hundred homes
        foreach (var e in ends) if (e.Length >= 34) foreach (int side in new[] { -1, 1 }) for (float s = 13; s < e.Length && Lots.Count < 135; s += 3) { string n = Homes[g.Int(Homes.Length)]; float half = Kind.Of(Kind.Shape(n)).LotW / 2; if (House(n, e, s + half, side, 0)) s += 2 * half - 1.8f; }
        // every plot was levelled for itself; the streets between them took what was left, up to a slope of 68 degrees. Now they are graded, with eleven metres to either side
        float m = 1.3f * isle.Cell; isle.Grade((x, z) => RoadAt(x, z) < 11 && !town.Paved(x, z) && isle.Inland(x, z) > 40 && !levels.Exists(q => x > q.x0 - m && x < q.x1 + m && z > q.z0 - m && z < q.z1 + m), 60);
    }
    static readonly string[] Homes = { "cottage", "bungalow", "villa", "double", "steep", "cottage", "bungalow" };

    // ---- roads
    /// <summary>Where a street of the town ends, it goes on as far as the land allows.</summary>
    void Leave(List<End> ends, bool alongX, float line, int d)
    {
        float at = float.NaN; for (float s = 900; s > 0; s -= 4) if (town.Paved(alongX ? d * s : line, alongX ? line : d * s)) { at = s; break; } if (float.IsNaN(at)) return; float want = g.Chance(0.45f) ? g.Range(24, 50) : g.Range(75, 165), l = 0, h = Y(at);
        for (float s = 12; s <= want; s += 12) { float y = Y(at + s); if (In(at + s) < 58 || MathF.Abs(y - h) > 2.8f) break; h = y; l = s; }
        float x0 = alongX ? d * at : line, z0 = alongX ? line : d * at; if (l < 12) return; float x1 = alongX ? d * (at + l) : line, z1 = alongX ? line : d * (at + l); Draw(x0, z0, x1, z1, Street); ends.Add(new(x0, z0, alongX ? d : 0, alongX ? 0 : d, l, x1, z1));
        float Y(float s) => isle.HeightAt(alongX ? d * s : line, alongX ? line : d * s); float In(float s) => isle.Inland(alongX ? d * s : line, alongX ? line : d * s);
    }
    /// <summary>A side street, as far as the land allows or until it meets the next one.</summary>
    void Branch(List<End> ends, in End e, float s, int side)
    {
        float x0 = e.X + e.Dx * s, z0 = e.Z + e.Dz * s, l = 0; int dx = e.Dx != 0 ? 0 : side, dz = e.Dx != 0 ? side : 0; float want = g.Range(50, 150); for (float q = 8; q <= want; q += 8) { float x = x0 + dx * q, z = z0 + dz * q; if (isle.Inland(x, z) < 58 || town.Paved(x, z) || Garden(x, z, 4) || MathF.Abs(isle.HeightAt(x, z) - isle.HeightAt(x - 8 * dx, z - 8 * dz)) > 1.7f) break; l = q; if (q > 10 && RoadAt(x, z) < 0) break; }
        if (l < 30) return; float x1 = x0 + dx * l, z1 = z0 + dz * l; Draw(x0, z0, x1, z1, Street); ends.Add(new(x0, z0, dx, dz, l, x1, z1));
    }
    void Draw(float ax, float az, float bx, float bz, float wide)
    {
        float c = 2 * half / S; int i0 = I(MathF.Min(ax, bx) - 14), i1 = I(MathF.Max(ax, bx) + 14), k0 = I(MathF.Min(az, bz) - 14), k1 = I(MathF.Max(az, bz) + 14); float dx = bx - ax, dz = bz - az, l = dx * dx + dz * dz;
        for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++) { float x = (i + 0.5f) * c - half - ax, z = (k + 0.5f) * c - half - az, t = l > 0 ? Math.Clamp((x * dx + z * dz) / l, 0, 1) : 0; x -= dx * t; z -= dz * t; float d = MathF.Sqrt(x * x + z * z) - wide; ref float r = ref Road[k * S + i]; if (d < r) r = d; }
        int I(float v) => Math.Clamp((int)((v + half) / c), 0, S - 1);
    }
    /// <summary>Metres to the edge of the nearest road outside of the town; below 0 on it.</summary>
    public float RoadAt(float x, float z)
    {
        float c = 2 * half / S, u = (x + half) / c - 0.5f, v = (z + half) / c - 0.5f; int i = (int)MathF.Floor(u), k = (int)MathF.Floor(v); if (i < 0 || k < 0 || i >= S - 1 || k >= S - 1) return Far; u -= i; v -= k; int o = k * S + i; return (Road[o] * (1 - u) + Road[o + 1] * u) * (1 - v) + (Road[o + S] * (1 - u) + Road[o + S + 1] * u) * v;
    }
    /// <summary>Lawn of a garden or yard of a farm.</summary>
    public bool Garden(float x, float z, float more = 0) { foreach (var y in Yards) if (MathF.Abs(x - y.X) < y.W / 2 + more && MathF.Abs(z - y.Z) < y.D / 2 + more) return true; return false; }
    public bool Taken(float x, float z) { if (RoadAt(x, z) < 1.5f || Garden(x, z, 1)) return true; foreach (var q in taken) if (x > q.x0 - 1 && x < q.x1 + 1 && z > q.z0 - 1 && z < q.z1 + 1) return true; return false; }
    /// <summary>A lane that wanders over the land from here, keeping off slopes, towns and the beach. Returns where it ends.</summary>
    (float x, float z, float head, int steps) Wander(float x, float z, float head, int most)
    {
        int n = 0; float bend = 0; for (; n < most; n++)
        {
            float best = 1e9f, to = head; bend = Num.Damp(bend, g.Range(-0.35f, 0.35f), 1.2f, 1); for (int q = -4; q <= 4; q++) { float a = head + q * 0.13f, nx = x + MathF.Cos(a) * 14, nz = z + MathF.Sin(a) * 14, y = isle.HeightAt(nx, nz), cost = MathF.Abs(y - isle.HeightAt(x, z)) * 1.2f + MathF.Abs(q * 0.13f - bend) * 1.5f; if (isle.Inland(nx, nz) < 62 || town.Paved(nx, nz) || Garden(nx, nz, 6)) cost += 100; if (MathF.Abs(y - isle.HeightAt(x, z)) > 3) cost += 20; if (cost < best) { best = cost; to = a; } }
            if (best > 19) break; float x1 = x + MathF.Cos(to) * 14, z1 = z + MathF.Sin(to) * 14; Draw(x, z, x1, z1, Lane); x = x1; z = z1; head = to;
        }
        return (x, z, head, n);
    }
    void Country(List<End> ends)
    {
        var far = new List<End>(ends); far.Sort((a, b) => b.Length.CompareTo(a.Length)); int made = 0; var near = new List<(float x, float z)>(); foreach (var e in far)
        {
            if (made == 7) break; if (isle.Inland(e.X1, e.Z1) < 85 || near.Exists(p => MathF.Abs(p.x - e.X1) + MathF.Abs(p.z - e.Z1) < 170)) continue; var (x, z, head, n) = Wander(e.X1, e.Z1, MathF.Atan2(e.Dz, e.Dx), g.Int(9) + 7); if (n < 4) continue; near.Add((e.X1, e.Z1)); made++; if (Farm(x, z, head)) Farms++;
        }
        // four farms at least: a free place, and a lane from the nearest road's end
        for (int t = 0; t < 400 && Farms < 4; t++)
        {
            float a = g.Range(0, Num.Tau), q = isle.CoastAt(a) - g.Range(85, 190), x = MathF.Cos(a) * q, z = MathF.Sin(a) * q; if (!Free(x, z, 50, 44, 11)) continue; End? to = null; float best = 230; foreach (var e in ends) { float d = MathF.Sqrt((e.X1 - x) * (e.X1 - x) + (e.Z1 - z) * (e.Z1 - z)); if (d < best && d > 60) { best = d; to = e; } } if (to is not { } from) continue;
            float head = MathF.Atan2(z - from.Z1, x - from.X1); bool clear = true; for (float s = 12; s < best - 30; s += 6) clear &= !town.Paved(from.X1 + MathF.Cos(head) * s, from.Z1 + MathF.Sin(head) * s); if (!clear) continue; float gx = x - MathF.Cos(head) * 24, gz = z - MathF.Sin(head) * 24, mx = (from.X1 + gx) / 2 - MathF.Sin(head) * best * 0.12f, mz = (from.Z1 + gz) / 2 + MathF.Cos(head) * best * 0.12f; if (!Farm(gx, gz, head)) continue; Farms++;
            float lx = from.X1, lz = from.Z1; for (int i = 1; i <= 10; i++) { float u = i / 10f, v = 1 - u, nx = v * v * from.X1 + 2 * u * v * mx + u * u * gx, nz = v * v * from.Z1 + 2 * u * v * mz + u * u * gz; Draw(lx, lz, nx, nz, Lane); lx = nx; lz = nz; }
        }
    }
    /// <summary>A farm at the end of its lane: house, barn and silo round a yard.</summary>
    bool Farm(float x, float z, float head)
    {
        for (int t = 0; t < 8; t++)
        {
            float a = head + (t + 1) / 2 * (t % 2 == 0 ? 0.5f : -0.5f), cx = x + MathF.Cos(a) * 24, cz = z + MathF.Sin(a) * 24; if (!Free(cx, cz, 50, 44, 9) || !Flat(cx, cz, 50, 44, 16)) continue; Draw(x, z, cx, cz, Lane); int turn = MathF.Abs(MathF.Cos(a)) > MathF.Abs(MathF.Sin(a)) ? MathF.Cos(a) > 0 ? 3 : 1 : MathF.Sin(a) > 0 ? 2 : 0;
            var (ox, oz) = Turn(turn, -13, -12); Put("farmhouse", cx + ox, cz + oz, turn); (ox, oz) = Turn(turn, 13, -8); Put("barn", cx + ox, cz + oz, turn); (ox, oz) = Turn(turn, 1, -17); Put("silo", cx + ox, cz + oz, turn); if (g.Chance(0.6f)) { (ox, oz) = Turn(turn, 1, -10.5f); Put("silo", cx + ox, cz + oz, turn); } taken.Add((cx - 25, cz - 22, cx + 25, cz + 22)); Yards.Add((cx, cz, 48, 42)); return true;
        }
        return false;
    }
    /// <summary>The harbour: quays into the water where the valley meets the sea, cranes on them, containers and warehouses behind, a road to the town.</summary>
    void Port(List<End> ends)
    {
        float th = isle.HarbourAngle, cx = MathF.Cos(th), cz = MathF.Sin(th); bool ax = MathF.Abs(cx) > MathF.Abs(cz); int o = (ax ? cx : cz) > 0 ? 1 : -1, turn = ax ? o > 0 ? 1 : 3 : o > 0 ? 0 : 2; float r = isle.CoastAt(th), mid = (ax ? cz : cx) * r, edge = 1e9f, last = 0; int n = 0; var line = new float[5];
        for (int i = 0; i < 5; i++) { float side = mid + (i - 2) * 30, s = 0; for (float q = 1.6f * r; q > 40; q -= 2) if (isle.Inland(ax ? o * q : side, ax ? side : o * q) > 0) { s = q; break; } line[i] = s; } Array.Sort(line); edge = line[2];   // the middle of five places: a straight quay along a coast that is not
        float px, pz; for (int i = -2; i <= 2; i++) { (px, pz) = At(edge + 9, mid + i * 30); if (isle.Inland(px, pz) is < -26 or > 22) continue; Put("quay", px, pz, turn, -5.0f); n++; last = i * 30; if (i is -1 or 1) { (px, pz) = At(edge + 14, mid + i * 30); Put("crane", px, pz, turn, 2.7f); } }
        if (n == 0) return; Harbour = n; for (int row = 0; row < 3; row++) for (int i = -2; i <= 2; i++) { (px, pz) = At(edge - 28 - row * 8, mid + i * 27); float w = ax ? 6 : 25, d = ax ? 25 : 6; if (g.Chance(0.75f) && Free(px, pz, w, d, 1.6f, 14)) { Put("boxes", px, pz, turn); taken.Add((px - w / 2, pz - d / 2, px + w / 2, pz + d / 2)); } }
        var (qx, qz) = At(edge - 52, mid); var (lx, lz) = At(edge - 52, mid - 70); var (mx, mz) = At(edge - 52, mid + 70); Draw(lx, lz, mx, mz, Street); (lx, lz) = At(edge - 4, mid); Draw(qx, qz, lx, lz, 5);
        (lx, lz) = At(edge - 31, mid - 60); (mx, mz) = At(edge - 31, mid + 60); Draw(lx, lz, mx, mz, 17);   // the yard of the containers
        End? to = null; float best = 1e9f; foreach (var e in ends) { float d = MathF.Sqrt((e.X1 - qx) * (e.X1 - qx) + (e.Z1 - qz) * (e.Z1 - qz)); if (d < best) { best = d; to = e; } } if (to is { } near) { (mx, mz) = At(edge - 96, mid + 26); Draw(qx, qz, qx, qz, Street); var (vx, vz) = At(edge - 52, mid + 26); Draw(vx, vz, mx, mz, Street); Draw(mx, mz, near.X1, near.Z1, Street); }
        for (int i = -1; i <= 1; i++) { (px, pz) = At(edge - 74, mid + i * 52); float w = ax ? 24 : 44, d = ax ? 44 : 24; if (Free(px, pz, w, d, 6, 30) && Flat(px, pz, w, d, 12)) { Put("warehouse", px, pz, turn); taken.Add((px - w / 2, pz - d / 2, px + w / 2, pz + d / 2)); } }
        (float, float) At(float outward, float side) => ax ? (o * outward, side) : (side, o * outward);
    }

    // ---- houses
    /// <summary>The high board fences of the gardens, as lines on the ground, with the house they belong to: what a low camera must not stand behind. The white ones in front are low.</summary>
    public IReadOnlyList<(float X0, float Z0, float X1, float Z1, int House)> Boards => boards ??= Fences(); List<(float, float, float, float, int)> boards; public const float BoardsHigh = 1.8f;
    List<(float, float, float, float, int)> Fences()
    {
        var l = new List<(float, float, float, float, int)>();
        foreach (var q in Lots) { bool any = false; if (Kind.Of(town.Buildings[q.House].Shape) is { } k) any = k.Fences.Count > 0; if (!any) continue; bool across = (q.Turn & 1) == 1; float x = (across ? q.D : q.W) / 2, f = (across ? q.W : q.D) / 2, b = -f; f -= 8; void Run(float u0, float v0, float u1, float v1) { var (a0, c0) = Turn(q.Turn, u0, v0); var (a1, c1) = Turn(q.Turn, u1, v1); l.Add((q.X + a0, q.Z + c0, q.X + a1, q.Z + c1, q.House)); } Run(-x, b, x, b); Run(-x, b, -x, f); Run(x, b, x, f); }
        return l;
    }
    static (float, float) Turn(int t, float x, float z) => t switch { 1 => (z, -x), 2 => (-x, -z), 3 => (-z, x), _ => (x, z) };
    bool Free(float x, float z, float w, float d, float slope, float shore = 46)
    {
        foreach (var q in taken) if (x - w / 2 < q.x1 && x + w / 2 > q.x0 && z - d / 2 < q.z1 && z + d / 2 > q.z0) return false; float lo = 1e9f, hi = -1e9f;
        for (int k = 0; k <= 6; k++) for (int i = 0; i <= 6; i++) { float px = x + (i / 6f - 0.5f) * w, pz = z + (k / 6f - 0.5f) * d; if (isle.Inland(px, pz) < shore || town.Paved(px, pz) || RoadAt(px, pz) < 0.4f) return false; float h = isle.HeightAt(px, pz); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } return hi - lo < slope;
    }
    readonly List<(float x0, float z0, float x1, float z1, float y)> levels = new();
    /// <summary>Levels a lot. Who stands beside it already shares its level, as rows of houses do; false when that is too far up or down: there stays a gap.</summary>
    bool Flat(float x, float z, float w, float d, float run, float want = float.NaN)
    {
        float y = 0; for (int k = -1; k <= 1; k++) for (int i = -1; i <= 1; i++) y += isle.HeightAt(x + i * w * 0.4f, z + k * d * 0.4f); y /= 9; if (!float.IsNaN(want)) y = want; bool set = false;
        foreach (var q in levels) if (x - w / 2 - 9 < q.x1 && x + w / 2 + 9 > q.x0 && z - d / 2 - 9 < q.z1 && z + d / 2 + 9 > q.z0) { if (MathF.Abs(y - q.y) > (set ? 0.5f : float.IsNaN(want) ? 1.9f : 2.7f)) return false; if (!set) { y = q.y; set = true; } }
        levels.Add((x - w / 2, z - d / 2, x + w / 2, z + d / 2, y)); isle.Level(x, z, w, d, y, run, (a, b) => town.Paved(a, b) || levels.Exists(q => q.y != y && a > q.x0 - 4 && a < q.x1 + 4 && b > q.z0 - 4 && b < q.z1 + 4)); return true;
    }
    int Put(string name, float x, float z, int turn, float y = float.NaN)
    {
        int shape = Kind.Shape(name, turn); var k = Kind.Of(shape); if (float.IsNaN(y)) { y = 1e9f; for (int c = 0; c < 4; c++) y = MathF.Min(y, isle.HeightAt(x + ((c & 1) == 0 ? -k.W : k.W) / 2, z + ((c & 2) == 0 ? -k.D : k.D) / 2)); }
        town.Buildings.Add(new Building { X = x, Z = z, Y = y, W = k.W, D = k.D, H = k.H, Shape = shape, Skin = k.Skins[g.Int(k.Skins.Length)], Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }); return town.Buildings.Count - 1;
    }
    /// <summary>A house on this side of the street, s metres from the town; false if the land is not free.</summary>
    bool House(string name, in End e, float s, int side, float yard)
    {
        var k = Kind.Of(Kind.Shape(name)); float w = yard > 0 ? k.W + 8 : k.LotW, d = yard > 0 ? k.D + yard : k.LotD, front = yard > 0 ? yard - 2 : 8, road = Street + 1.1f, off = road + d / 2, back = road + front + k.D / 2; bool x = e.Dx != 0; float bx = e.X + e.Dx * s, bz = e.Z + e.Dz * s;
        float lx = x ? bx : bx + side * off, lz = x ? bz + side * off : bz, lw = x ? w : d, ld = x ? d : w; float mine = isle.Before(bx, bz); for (int q = -1; q <= 1; q++) if (MathF.Abs(isle.HeightAt(bx + e.Dx * q * (w / 2 + 3), bz + e.Dz * q * (w / 2 + 3)) - mine) > 2.3f) return false;   /* the street before it lies at another height already */
        if (!Free(lx, lz, lw - 0.6f, ld - 0.6f, 6.5f) || !Flat(lx, lz, lw, ld, 11, mine /* it meets the street: what the land is higher or lower becomes a bank behind the garden, not a step in the road */)) return false; int turn = x ? side > 0 ? 2 : 0 : side > 0 ? 3 : 1;
        int n = Put(name, x ? bx : bx + side * back, x ? bz + side * back : bz, turn); taken.Add((lx - lw / 2, lz - ld / 2, lx + lw / 2, lz + ld / 2)); Yards.Add((lx, lz, lw, ld)); if (yard == 0) Lots.Add(new(lx, lz, lw, ld, n, turn));
        var (dx, dz) = Turn(turn, yard > 0 ? 0 : w / 2 - 3, yard > 10 ? k.D / 2 + 8 : k.D / 2 + 1); var b = town.Buildings[n]; float ex = b.X + dx, ez = b.Z + dz, tx = x ? ex : bx, tz = x ? bz : ez; Draw(ex, ez, tx, tz, yard > 10 ? 7 : Drive); return true;
    }
    /// <summary>For the ground shader, two bytes a place: how far from the edge of a road (0.25 = on the edge, 1 = 12 m off), how far inside a garden (0 outside, 1 = 4 m).</summary>
    public byte[] Map()
    {
        var b = new byte[S * S * 2]; float c = 2 * half / S; for (int i = 0; i < S * S; i++) b[2 * i] = (byte)Math.Clamp((Road[i] + 4) / 16 * 255 + 0.5f, 0, 255);
        foreach (var y in Yards) for (int k = I(y.Z - y.D / 2 - c); k <= I(y.Z + y.D / 2 + c); k++) for (int i = I(y.X - y.W / 2 - c); i <= I(y.X + y.W / 2 + c); i++) { float d = MathF.Min(y.W / 2 - MathF.Abs((i + 0.5f) * c - half - y.X), y.D / 2 - MathF.Abs((k + 0.5f) * c - half - y.Z)); ref byte q = ref b[2 * (k * S + i) + 1]; q = Math.Max(q, (byte)Math.Clamp((d + 1) / 5 * 255, 0, 255)); }
        return b; int I(float v) => Math.Clamp((int)((v + half) / c), 0, S - 1);
    }
    /// <summary>Until the nature lane plants the gardens: a tree or two in each.</summary>
    public void PlantStandIn(Action<float, float, float, byte> plant) { var near = new int[4]; foreach (var l in Lots) for (int i = 0, n = 1 + g.Int(3); i < n; i++) { var (x, z) = Turn(l.Turn, g.Range(-0.42f, 0.42f) * ((l.Turn & 1) == 0 ? l.W : l.D), g.Range(-0.46f, -0.2f) * ((l.Turn & 1) == 0 ? l.D : l.W)); if (RoadAt(l.X + x, l.Z + z) > 1 && town.Near(l.X + x, l.Z + z, 1.5f, near) == 0) plant(l.X + x, l.Z + z, g.Range(0.6f, 1.0f), 2); } }
}
