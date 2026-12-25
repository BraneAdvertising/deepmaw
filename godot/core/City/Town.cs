using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>One house. Shape and Skin choose its look (game/City); Y is the ground it stands on; Down is when it fell (0: stands).</summary>
public struct Building { public float X, Z, Y, W, D, H, Seed, Down; public int Shape, Skin; public readonly float Size => 0.5f * MathF.Cbrt(W * D * H); }
public struct TreeSpot { public byte Form /* which tree: Food.Form */; public float X, Y, Z, Size, Turn; public int Food; }

/// <summary>The town on the island's flat plate: a boulevard along z through the middle, a grid of streets, blocks of houses, parks, trees; high in the middle, low at the rim.
/// Streets along x have their middle at z = 72 k, streets along z at x = +-(118 + 104 k); the boulevard is x -22 .. 22. shaders/city/ground.gdshader paints the same numbers.</summary>
public sealed partial class Town : IObstacles, Modes.ICover, IHouses
{
    /// <summary>Houses that something has begun to break, as rooms (core/City/Breaking.cs). The others are whole boxes.</summary>
    public readonly Dictionary<int, House> Opened = new(); internal World World;
    /* Houses that were opened for a blow that then took no room: whole as before (House.Carve writes nothing without taking one), kept for the next blow beside them instead of being made anew, up to 400 KB a second. */
    readonly House[] spare = new House[12]; int spares;
    House IHouses.Open(int id) { House h = null; for (int i = 0; i < spare.Length; i++) if (spare[i]?.Id == id) { h = spare[i]; spare[i] = null; break; } Opened[id] = h ??= new House(id, Buildings[id]); if (id >= Here) farOpen.Add(id); return h; }
    void IHouses.Shut(int id) { if (Opened.Remove(id, out var h) && h.Count == h.Whole) spare[spares++ % spare.Length] = h; }
    bool IHouses.Reaches(int id, float ax, float ay, float az, float bx, float by, float bz, float r)
    {
        var b = Buildings[id]; float e = r + 1; double u0 = 0, u1 = 1; Cut(ax, bx - ax, b.X - b.W / 2 - e, b.X + b.W / 2 + e, ref u0, ref u1); Cut(ay, by - ay, b.Y - e, b.Y + b.H + e, ref u0, ref u1); Cut(az, bz - az, b.Z - b.D / 2 - e, b.Z + b.D / 2 + e, ref u0, ref u1); return u0 <= u1;   /* a box larger than what House.Carve looks at (r + 0.8) */
    }
    void IHouses.Gone(int id) { var b = Buildings[id]; b.Down = MathF.Max(0.001f, World?.Time ?? 1); Buildings[id] = b; }
    public const float BlockW = 88, BlockD = 56, Street = 16, PitchX = BlockW + Street, PitchZ = BlockD + Street, HalfBoulevard = 22, Walk = 3.2f;
    public const int Cols = 16, Rows = 22, HalfCols = Cols / 2, HalfRows = Rows / 2;
    public readonly Island Island; public readonly List<Building> Buildings = new(); public readonly List<TreeSpot> Trees = new();
    /// <summary>What grows in the gardens at the edge.</summary>
    public readonly Gardens Gardens;
    /// <summary>The fields round the town.</summary>
    public readonly Farm Farm; /// <summary>Suburbs, country roads, farms and the harbour round the town.</summary>
    public readonly Suburb Edge; readonly List<int>[] outer = new List<int>[OuterN * OuterN]; const int OuterN = 64; const float OuterCell = 32;
    int Outer(float v) => Math.Clamp((int)MathF.Floor(v / OuterCell) + OuterN / 2, 0, OuterN - 1);
    /// <summary>On a road or drive outside of the town.</summary>
    public bool OutRoad(float x, float z) => Edge != null && Edge.RoadAt(x, z) < 0; /// <summary>The lawn of a garden, the yard of a farm.</summary>
    public bool Garden(float x, float z) => Edge != null && Edge.Garden(x, z); public List<Lot> Lots => Edge.Lots;
    /// <summary>0 no block here, 1 houses, 2 park.</summary>
    public readonly byte[] Block = new byte[Cols * Rows]; readonly int[] first = new int[Cols * Rows + 1];

    public static float ColX(int c) => c < HalfCols ? -HalfBoulevard - BlockW - (HalfCols - 1 - c) * PitchX : HalfBoulevard + (c - HalfCols) * PitchX;
    public static float RowZ(int r) => (r - HalfRows) * PitchZ + Street / 2;
    public static int ColAt(float x) { float b = MathF.Abs(x) - HalfBoulevard; int k = Math.Max(0, (int)MathF.Floor(b / PitchX)); return x < 0 ? HalfCols - 1 - k : HalfCols + k; }
    public static int RowAt(float z) => (int)MathF.Floor(z / PitchZ) + HalfRows;
    public byte At(int c, int r) => c < 0 || r < 0 || c >= Cols || r >= Rows ? (byte)0 : Block[r * Cols + c];

    /// <summary>Chapter 4: the middle of the hospital's wing on the ground, which way its front looks (0: +z, pi: -z), the number of its tower in Buildings, of its closed wing (-1: left empty for the story), and the side the ambulances come to (+1: +x, -1: -x).</summary>
    public readonly record struct HospitalSite(float X, float Y, float Z, float Turn, int Tower, int Wing, int Bay);
    public HospitalSite? Hospital { get; private set; }
    /// <summary>What stands alone on a block, and how far from the middle of town (share of the way to the rim).</summary>
    static readonly (string Name, float Far)[] Landmarks = { ("mercy", 0.52f), ("opera", 0.2f), ("station", 0.36f), ("needle", 0.3f), ("church", 0.6f), ("school", 0.7f), ("church", 0.42f), ("school", 0.5f) };
    readonly bool openWing;

    /// <summary>openWing: the hospital's wing is left out, the story builds it.</summary>
    public Town(Island island, uint seed, bool openWing = false)
    {
        this.openWing = openWing; Island = island; island.Wild(); var g = new Rng(seed ^ 0x51ab);
        for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) if (Fits(ColX(c), RowZ(r))) Block[r * Cols + c] = (byte)(g.Chance(0.07f) && c != HalfCols && c != HalfCols - 1 ? 2 : 1);
        var own = Places(new Rng(seed ^ 0x7e11));
        for (int i = 0; i < Block.Length; i++) { first[i] = Buildings.Count; if (Block[i] == 1) { Houses(g, i); if (own[i] is { } name) Alone(i, name, seed); else Variety(i, seed); } else if (Block[i] == 2) for (int k = 0; k < 30; k++) Plant(ColX(i % Cols) + g.Range(5, BlockW - 5), RowZ(i / Cols) + g.Range(5, BlockD - 5), g.Range(0.8f, 1.5f), g, (byte)(k % 3 == 0 ? 3 : 2)); }
        first[Block.Length] = Buildings.Count;
        for (int r = 0; r < Rows; r++) for (int s = -1; s <= 1; s += 2) if (At(s < 0 ? HalfCols - 1 : HalfCols, r) != 0) for (float z = RowZ(r) + 3; z < RowZ(r) + BlockD; z += 12.5f) Plant(s * (HalfBoulevard - 5.5f), z, g.Range(0.85f, 1.2f), g, 2);
        Edge = new Suburb(this, seed); for (int i = first[Block.Length]; i < Buildings.Count; i++) { var b = Buildings[i]; for (int k = Outer(b.Z - b.D / 2), k1 = Outer(b.Z + b.D / 2); k <= k1; k++) for (int c = Outer(b.X - b.W / 2), c1 = Outer(b.X + b.W / 2); c <= c1; c++) (outer[k * OuterN + c] ??= new()).Add(i); }
        Doors = Core.Doors.Make(this);
        var green = new Rng(seed ^ 0x9e11); Gardens = new Gardens(this, seed, (x, z, size, form) => Plant(x, z, size, green, form)); bool Paved(float x, float z) => this.Paved(x, z) || Edge.Taken(x, z);
        Farm = new Farm(island, seed, (x, z) => Paved(x, z) || Edge.RoadAt(x, z) < 4 /* a green verge along the roads, where the avenue trees stand */); Farm.Plant(seed, (x, z, size, form) => { if (!Paved(x, z) && island.Inland(x, z) > 36) Plant(x, z, size / 1.9f, g, form); }); Grove(seed); int most = Trees.Count + 1700;
        // woods on the hills and loose trees behind the beach
        var n = new Noise(seed + 5); for (int k = 0; k < 9000 && Trees.Count < most; k++) { float x = g.Range(-1.3f, 1.3f) * island.R0, z = g.Range(-1.3f, 1.3f) * island.R0, u = island.Inland(x, z); if (u < 34 || Paved(x, z) || Farm.At(x, z) != Farm.Kind.None) continue; float wood = n.Fbm(x * 0.012f, z * 0.012f, 2); if (wood < (u > 90 ? -0.05f : 0.25f)) continue; Plant(x, z, g.Range(0.7f, 1.45f), g); }
    }
    /// <summary>A block for each landmark: a block of houses near the wished distance from the middle, each looking another way out of town.</summary>
    string[] Places(Rng g)
    {
        var own = new string[Block.Length]; float rim = 1; for (int i = 0; i < Block.Length; i++) if (Block[i] == 1) rim = MathF.Max(rim, Far(i)); float a0 = g.Range(0, Num.Tau);
        for (int q = 0; q < Landmarks.Length; q++)
        {
            float a = a0 + q * 2.4f, best = 1e9f; int at = -1; for (int i = 0; i < Block.Length; i++) { if (Block[i] != 1 || own[i] != null) continue; float x = ColX(i % Cols) + BlockW / 2, z = RowZ(i / Cols) + BlockD / 2, d = MathF.Abs(Far(i) - Landmarks[q].Far * rim) / rim * 3 + MathF.Abs(Num.AngDiff(MathF.Atan2(x, z), a)) * 0.5f; if (MathF.Abs(z) < 90 && MathF.Abs(x) < 130) d += 5; /* the first streets keep their houses */ if (d < best) { best = d; at = i; } } if (at >= 0) own[at] = Landmarks[q].Name;
        }
        return own; float Far(int i) { float x = ColX(i % Cols) + BlockW / 2, z = RowZ(i / Cols) + BlockD / 2; return MathF.Sqrt(x * x + z * z); }
    }
    /// <summary>One thing on a whole block; its front looks to the street that is nearer to the middle of town.</summary>
    void Alone(int i, string name, uint seed)
    {
        Buildings.RemoveRange(first[i], Buildings.Count - first[i]); float cx = ColX(i % Cols) + BlockW / 2, cz = RowZ(i / Cols) + BlockD / 2, s = cz > 0 ? -1 : 1, edge = BlockD / 2 - Walk; bool back = s < 0; var g = new Rng(seed ^ (uint)(i * 977 + 5)); float y = Low(cx, cz, BlockW - 2 * Walk, BlockD - 2 * Walk);
        if (name == "mercy")
        {
            float zw = cz + s * (edge - 16.5f), zt = zw - s * 21.5f; int bay = back ? -1 : 1, wing = -1; if (!openWing) { wing = Buildings.Count; Put("mercywing", cx, zw); } Hospital = new(cx, y, zw, back ? MathF.PI : 0, Buildings.Count, wing, bay); Put("mercytower", cx, zt); return;
        }
        var k = Kind.Of(Kind.Shape(name)); Put(name, cx, cz + s * (edge - k.D / 2 - k.Porch)); foreach (int q in new[] { -1, 1 }) if (BlockW / 2 - k.W / 2 > 14) for (int t = 0; t < 4; t++) Plant(cx + q * g.Range(k.W / 2 + 6, BlockW / 2 - 6), cz + g.Range(-edge + 5, edge - 5), g.Range(0.8f, 1.3f), g, 2);
        void Put(string what, float x, float z) { int shape = Kind.Shape(what, back ? 2 : 0); var o = Kind.Of(shape); Buildings.Add(new Building { X = x, Z = z, Y = y, W = o.W, D = o.D, H = o.H, Shape = shape, Skin = o.Skins[0], Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }); }
    }
    /// <summary>The open ground round a landmark: trees stand on its pavement.</summary>
    public bool Square(float x, float z) { int c = ColAt(x), r = RowAt(z); return At(c, r) == 1 && first[r * Cols + c] < Buildings.Count && Kind.Of(Buildings[first[r * Cols + c]].Shape) is { Alone: true }; }
    float Low(float x, float z, float w, float d) { float y = 1e9f; for (int c = 0; c < 4; c++) y = MathF.Min(y, Island.HeightAt(x + ((c & 1) == 0 ? -w : w) / 2, z + ((c & 2) == 0 ? -d : d) / 2)); return y; }
    /// <summary>Some of the plain houses of a block become one of the kinds that fit their lot and are about as high, so that the town keeps its shape. No kind twice side by side.</summary>
    void Variety(int i, uint seed)
    {
        var g = new Rng(seed ^ (uint)(i * 7919 + 11)); float mid = RowZ(i / Cols) + BlockD / 2; int last = -1; for (int n = first[i]; n < Buildings.Count; n++)
        {
            var b = Buildings[n]; int pick = -1; float sum = 0; bool back = b.Z < mid; if (!g.Chance(0.62f)) { last = -1; continue; }
            for (int k = 0; k < Kind.All.Length; k++) { var o = Kind.All[k]; if (o.Alone || k == last || b.W / o.W is < 0.86f or > 1.16f || b.D < 0.86f * o.D || b.H / o.H is < 0.62f or > 1.7f) continue; sum += 1; if (g.Next() * sum < 1) pick = k; }
            last = pick; if (pick < 0) continue; var own = Kind.All[pick]; float d = MathF.Min(b.D, 1.12f * own.D); b.Z += (back ? -1 : 1) * (b.D - d) / 2; b.D = d; b.H = own.H; b.Shape = Kind.First + 4 * pick + (back ? 2 : 0); b.Skin = own.Skins[g.Int(own.Skins.Length)]; Buildings[n] = b;
        }
    }
    void Plant(float x, float z, float size, Rng g, byte form = 0) => Trees.Add(new TreeSpot { X = x, Z = z, Y = Island.HeightAt(x, z), Size = size, Turn = g.Range(0, Num.Tau), Food = -1, Form = form });
    bool Fits(float x, float z)
    {
        float lo = 1e9f, hi = -1e9f; for (int j = 0; j <= 2; j++) for (int i = 0; i <= 2; i++) { float px = x - 8 + i * (BlockW + 16) / 2, pz = z - 8 + j * (BlockD + 16) / 2, h = Island.HeightAt(px, pz); if (Island.Inland(px, pz) < 46) return false; lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } return hi - lo < 3.2f;
    }
    void Houses(Rng g, int i)
    {
        float x0 = ColX(i % Cols) + Walk, z0 = RowZ(i / Cols) + Walk, w = BlockW - 2 * Walk, d = BlockD - 2 * Walk, cx = x0 + w / 2, cz = z0 + d / 2, k = Island.R0 / 560, a = MathF.Sqrt(cx * cx + cz * cz) / k, town = MathF.Exp(-(a * a) / (150 * 150)), mid = MathF.Exp(-(a * a) / (330 * 330));
        for (int side = 0; side < 2; side++)
        {
            float x = x0; while (x < x0 + w - 4)
            {
                float lot = town > 0.45f ? g.Range(16, 27) : g.Range(11, 19); if (x0 + w - x - lot < 9) lot = x0 + w - x; float dep = d / 2 * (town > 0.45f ? g.Range(0.86f, 1) : g.Range(0.62f, 0.95f)), u = g.Next();
                float h = 6.5f + 9 * g.Next() * (0.5f + mid) + mid * 20 * u * u + town * (18 + 105 * MathF.Pow(g.Next(), 2)); int floors = Math.Max(2, (int)(h / 3.5f)); h = floors * 3.5f + 0.7f;
                int shape = h > 60 ? (g.Chance(0.45f) ? 1 : g.Chance(0.5f) ? 4 : 0) : h > 26 ? (g.Chance(0.6f) ? 0 : g.Chance(0.6f) ? 2 : 1) : h < 12 && mid < 0.62f ? 3 : g.Chance(0.8f) ? 0 : 2, skin = shape == 3 ? 10 + g.Int(6) : h > 34 ? g.Int(10) : g.Chance(0.3f) ? g.Int(3) : 10 + g.Int(6);
                float gap = shape == 3 ? 1.2f : g.Chance(0.8f) ? 0.02f : 0.9f, bz = side == 0 ? z0 + d - dep / 2 : z0 + dep / 2, bx = x + lot / 2, bw = lot - gap, y = 1e9f; for (int c = 0; c < 4; c++) y = MathF.Min(y, Island.HeightAt(bx + ((c & 1) == 0 ? -bw : bw) / 2, bz + ((c & 2) == 0 ? -dep : dep) / 2));
                Buildings.Add(new Building { X = bx, Z = bz, Y = y, W = bw, D = dep, H = h, Shape = shape, Skin = skin, Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }); x += lot;
            }
        }
    }
    /// <summary>Is this place street, pavement or lot of the town?</summary>
    public bool Paved(float x, float z)
    {   // word for word what shaders/city/ground.gdshader paints
        int c = ColAt(x), r = RowAt(z); if (At(c, r) != 0) return true; float fx = MathF.Abs(x) - HalfBoulevard, fz = z - MathF.Floor(z / PitchZ) * PitchZ; bool wide = fx < 0, roadZ = wide || fx % PitchX > BlockW, roadX = fz < 8 || fz > 64; int near = fz < 36 ? -1 : 1, o = wide ? Cols - 1 - c : c + (x < 0 ? -1 : 1);
        return roadX && At(c, r + near) != 0 || roadZ && (At(o, r) != 0 || roadX && At(o, r + near) != 0);
    }
    /// <summary>The wood between the landing beach and the town: groves with clearings, bushes at their edges, a winding way through. Its own dice, so that the rest of the island stays as it is.</summary>
    void Grove(uint seed)
    {
        var g = new Rng(seed ^ 0x3f0e); var n = new Noise(seed + 77); var put = new List<(float x, float z)>(); bool Paved(float x, float z) => this.Paved(x, z) || Edge.Taken(x, z);
        for (int k = 0; k < 6000 && put.Count < 620; k++)
        {
            float x = g.Range(-240, 240), z = g.Range(368, 520), dice = g.Next(), size = g.Range(0.62f, 1.5f), wood = n.Fbm(x * 0.021f, z * 0.021f, 2); if (wood < -0.12f || Island.Inland(x, z) < 38 || Farm.At(x, z) != Farm.Kind.None || Paved(x, z) || Paved(x + 3, z) || Paved(x - 3, z) || Paved(x, z - 3)) continue;
            bool bush = wood < 0.02f ? dice < 0.75f : dice < 0.28f; float way = MathF.Abs(x - 10 * MathF.Sin(z * 0.045f)); if (way < (bush ? 3.2f : 5)) continue; float room = bush ? 1.7f : 3.4f; bool free = true; foreach (var q in put) if ((q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < room * room) { free = false; break; } if (!free) continue;
            put.Add((x, z)); Plant(x, z, bush ? g.Range(0.26f, 0.5f) : size, g, (byte)(bush ? 4 : wood > 0.2f ? 1 : dice < 0.5f ? 3 : dice < 0.8f ? 2 : 1));
        }
    }

    /// <summary>In a park: there the grass is mown.</summary>
    public bool Park(float x, float z) => At(ColAt(x), RowAt(z)) == 2;
    /// <summary>May grass stand here: outside the town, and on the lawns of its parks.</summary>
    public bool Meadow(float x, float z)
    {
        int c = ColAt(x), r = RowAt(z); if (At(c, r) != 2) return !Paved(x, z) && !OutRoad(x, z) && !Garden(x, z); float fx = x - ColX(c), fz = z - RowZ(r); if (fx < 3.5f || fx > BlockW - 3.5f || fz < 3.5f || fz > BlockD - 3.5f) return !Paved(x, z); float gx = MathF.Abs(x) - HalfBoulevard; gx -= MathF.Floor(gx / PitchX) * PitchX; return MathF.Abs(fz - 28 - MathF.Sin(gx * 0.09f) * 9) > 1.6f;
    }

    // ---------------------------------------------------------------- walls and roofs
    /// <summary>The houses whose block may touch this circle: calls back with their numbers through the span; returns how many.</summary>
    public int Near(float x, float z, float r, Span<int> found)
    {
        int n = 0, c0 = Math.Clamp(ColAt(x - r) - 1, 0, Cols - 1), c1 = Math.Clamp(ColAt(x + r) + 1, 0, Cols - 1), r0 = Math.Clamp(RowAt(z - r), 0, Rows - 1), r1 = Math.Clamp(RowAt(z + r), 0, Rows - 1); var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Buildings);
        for (int j = r0; j <= r1; j++) for (int i = c0; i <= c1; i++) for (int k = first[j * Cols + i], e = first[j * Cols + i + 1]; k < e; k++) { ref var b = ref all[k]; if (b.Down > 0 || MathF.Abs(x - b.X) > b.W / 2 + r || MathF.Abs(z - b.Z) > b.D / 2 + r) continue; found[n++] = k; if (n == found.Length) return n; }
        n = NearOuter(x, z, r, found, n); return here < 0 ? n : NearFar(x, z, r, found, n);
    }
    /// <summary>The houses outside of the blocks, each once.</summary>
    int NearOuter(float x, float z, float r, Span<int> found, int n)
    {
        int start = n; for (int k = Outer(z - r), k1 = Outer(z + r); k <= k1; k++) for (int c = Outer(x - r), c1 = Outer(x + r); c <= c1; c++) if (outer[k * OuterN + c] is { } l) foreach (int i in l)
                    { if (n == found.Length) return n; var b = Buildings[i]; if (b.Down > 0 || MathF.Abs(x - b.X) > b.W / 2 + r || MathF.Abs(z - b.Z) > b.D / 2 + r || found[start..n].Contains(i)) continue; found[n++] = i; } return n;
    }
    static readonly int Quay = Kind.Shape("quay");
    public void Collide(ref float x, ref float z, float radius, float y0, float y1)
    {
        Span<int> f = stackalloc int[64]; var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Buildings);
        for (int pass = 0; pass < 2; pass++)
        {
            int n = Near(x, z, radius, f); bool moved = false; for (int k = 0; k < n; k++)
            {
                ref var b = ref all[f[k]]; float step = f[k] >= Here || b.Shape >= Quay && b.Shape < Quay + 4 ? 0.4f * radius : 0; /* the far towns and every quay; for all houses of the first town it changed the course of chapter 9 */ if (y0 + step > b.Y + b.H - 0.3f || f[k] >= Here && Passes(f[k], Growth.EatMax * 2 * radius)) continue; /* the body of a monster is half its R; whoever can swallow the block is not stopped by it */ if (Opened.TryGetValue(f[k], out var o)) { moved |= o.Collide(ref x, ref z, radius, y0, y1, step); continue; } float hw = b.W / 2, hd = b.D / 2, dx = x - b.X, dz = z - b.Z, qx = Math.Clamp(dx, -hw, hw), qz = Math.Clamp(dz, -hd, hd), ex = dx - qx, ez = dz - qz, l = ex * ex + ez * ez; if (l >= radius * radius) continue; moved = true;
                if (l > 1e-8f) { l = MathF.Sqrt(l); x += ex / l * (radius - l); z += ez / l * (radius - l); }
                else if (hw - MathF.Abs(dx) < hd - MathF.Abs(dz)) x = b.X + (dx < 0 ? -hw - radius : hw + radius); else z = b.Z + (dz < 0 ? -hd - radius : hd + radius);
            }
            if (pass == 0 && World?.Breaking is { Lying.Count: > 0 } br) moved |= br.Push(ref x, ref z, radius, y0, y1);
            if (!moved) return;
        }
    }
    public void Walls(ref float x, ref float z, float radius, float y0, float y1) { }   // all of a town gives way to who breaks houses
    public float FloorAt(float x, float z, float y, float radius) => FloorOver(x, z, y, y, radius * 0.3f); public float FloorOver(float x, float z, float y, float low) => FloorOver(x, z, y, low, 0);
    float FloorOver(float x, float z, float y, float low, float r)
    {
        Span<int> f = stackalloc int[32]; int n = Near(x, z, r, f); float top = float.NaN; for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; float t = Opened.TryGetValue(f[k], out var o) ? o.FloorAt(x, z, low) : b.Y + b.H; if (t <= low + 0.3f && !(top >= t)) top = t; }
        if (World?.Breaking is { Mounds.Changes: > 0 } br && br.Mounds.HeightAt(x, z) is > 0.05f and var up) { float t = MathF.Min(Island.HeightAt(x, z) + up, y + 0.3f); if (!(top >= t)) top = t; }   // rubble never bars the way: who meets a high edge climbs it a step at a time
        return top;
    }

    // ---------------------------------------------------------------- what the modes ask (core/Modes/ICover.cs)
    public bool Solid(float x, float y, float z) { Span<int> f = stackalloc int[8]; int n = Near(x, z, 0, f); for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; if (y < b.Y + b.H && (!Opened.TryGetValue(f[k], out var o) || o.Solid(x, y, z))) return true; } return false; }
    /// <summary>Inside a house, whole or half eaten (House.Within).</summary>
    public bool Within(float x, float y, float z) { Span<int> f = stackalloc int[8]; int n = Near(x, z, 0, f); for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; if (b.Down <= 0 && y < b.Y + b.H && (!Opened.TryGetValue(f[k], out var o) || o.Within(x, y, z))) return true; } return false; }
    int boxed = -1; float x0, x1, z0, z1, top;
    /// <summary>Which part of the way from a to a + d lies between lo and hi.</summary>
    static void Cut(float a, float d, float lo, float hi, ref double u0, ref double u1) { if (MathF.Abs(d) < 1e-6f) { if (a < lo || a > hi) u1 = -1; return; } double p = ((double)lo - a) / d, q = ((double)hi - a) / d; if (p > q) (p, q) = (q, p); u0 = Math.Max(u0, p); u1 = Math.Min(u1, q); }
    void Box() { if (boxed != Here) { boxed = Here; x0 = z0 = 1e9f; x1 = z1 = top = -1e9f; for (int i = 0; i < boxed; i++) { var b = Buildings[i]; x0 = MathF.Min(x0, b.X - b.W / 2); x1 = MathF.Max(x1, b.X + b.W / 2); z0 = MathF.Min(z0, b.Z - b.D / 2); z1 = MathF.Max(z1, b.Z + b.D / 2); top = MathF.Max(top, b.Y + b.H); } } }
    /// <summary>The stretch of a line on which a house can stand. False: none can.</summary>
    public bool Along(float x, float y, float z, float dx, float dy, float dz, float max, out float from, out float to) { Box(); double u0 = 0, u1 = max; Cut(x, dx, x0 - 1, x1 + 1, ref u0, ref u1); Cut(z, dz, z0 - 1, z1 + 1, ref u0, ref u1); Cut(y, dy, -1e9f, top + 1, ref u0, ref u1); from = (float)u0; to = (float)u1; return u0 <= u1 && World?.Isles is not { HomeThere: false }; }
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz)
    {
        float dx = bx - ax, dy = by - ay, dz = bz - az, l = MathF.Sqrt(dx * dx + dz * dz); int n = Math.Max(1, (int)(l / 3));
        /* only where houses can stand: a giant is tens of kilometres away, and a point every 3 m on the whole way cost up to 190 ms a step */
        if (n > 700 && World?.Isles is { HomeThere: false }) return false; Box();
        double u0 = 0, u1 = 1; Cut(ax, dx, x0 - 1, x1 + 1, ref u0, ref u1); Cut(az, dz, z0 - 1, z1 + 1, ref u0, ref u1); Cut(ay, dy, -1e9f, top + 1, ref u0, ref u1); if (u0 > u1) return false;
        for (int i = Math.Max(1, (int)(u0 * n) - 1), e = Math.Min(n, (int)(u1 * n) + 3); i < e; i++) { float u = i / (float)n; if (Solid(ax + dx * u, ay + dy * u, az + dz * u)) return true; } return false;
    }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half)
    {
        hx = hz = half = 0; Span<int> f = stackalloc int[64]; int n = Near(x, z, reach, f); float best = reach; bool ok = false;
        for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; float d = MathF.Sqrt((b.X - x) * (b.X - x) + (b.Z - z) * (b.Z - z)); if (d < best) { best = d; hx = b.X; hz = b.Z; half = MathF.Max(b.W, b.D) / 2; ok = true; } } return ok;
    }
}
