using System; using System.Collections.Generic; using System.Threading.Tasks;
namespace Deepmaw.Core;

/// <summary>An island beyond the first one: its shape in heights, where it lies, and its entry in World.Food (-1: only to look at).</summary>
public sealed class Isle
{
    public float X, Z, R0, Half, Cell; public int N, Food = -1; public bool Town; public float[] H; public readonly List<Block> Blocks = new(); /* 1 in the first sea, 21 in the next: how much larger its hills, beaches and fields are drawn */ public float Unit = 1; public readonly List<int> Patches = new();
    /// <summary>A continent is eaten in pieces (Bites.cs); null: only as a whole.</summary>
    public Bites Bites;
    /// <summary>Streets, parks and harbour of its town, if it has one (core/City/FarPlan.cs).</summary>
    public FarPlan Plan;
    internal float[] Coast;
    /// <summary>Metres to its own waterline, positive on land.</summary>
    public float Inland(float dx, float dz) { float f = (MathF.Atan2(dz, dx) / Num.Tau % 1 + 1) % 1 * (Coast.Length - 1); int i = Math.Min((int)f, Coast.Length - 2); return Num.Lerp(Coast[i], Coast[i + 1], f - i) - MathF.Sqrt(dx * dx + dz * dz); }
}
/// <summary>One block of houses of a town, W by D metres and Tall high.</summary>
public struct Block { public float X, Y, Z, W, D, Tall; public int Food; }
public readonly record struct Islet(float X, float Z, float Size, float Unit, int Food);
/// <summary>A forest or a city on a land of the next sea.</summary>
public readonly record struct Patch(float X, float Y, float Z, float Size, bool City, int Food);
public struct Ship { public float X, Z, Way, Phase, Turn, Length; public int Food; }

/// <summary>
/// The sea around the first island out to 48 km (web: js/tiers/t1_isles.js): towns made by the same rules, wild islands in chains, islets everywhere between them, ships. All of it stands there from
/// the first minute, first as a line on the horizon, later as food. The same seed gives the same sea on every PC. What has been eaten is known from World.Food alone, so there is nothing else to send.
/// </summary>
public sealed class Isles : ISystem
{
    public const FoodKind Rock = (FoodKind)16, IsletKind = (FoodKind)17, IsleKind = (FoodKind)18, ShipKind = (FoodKind)19, BlockKind = (FoodKind)20, WoodsKind = (FoodKind)21, CityKind = (FoodKind)22;
    /// <summary>The web's length unit of this stage in metres, and how far the sea reaches from the middle.</summary>
    public static readonly float U = Ladder.Stages[1].Unit, Reach = 560 * U;
    public readonly List<Isle> All = new(); public readonly List<Islet> Islets = new(); public readonly List<Patch> Patches = new(); public Ship[] Ships;
    /// <summary>The first island itself as something to swallow.</summary>
    public readonly int Home = -1;
    /// <summary>False: islands and ships are only a view (modes that end with the city).</summary>
    public readonly bool Open;
    /// <summary>The next sea: the same made 21 times larger, lands of 10 to 66 km out to 1000 km.</summary>
    public static readonly float U2 = Ladder.Stages[2].Unit, Reach2 = 560 * U2;
    /// <summary>And once more 21 times larger: the continents, 200 to 1400 km, on the rest of the Earth. The map is as wide as the way from one pole to the other (20 015 km), so that the picture can lay it round a ball (game/Scale/Bend.cs).</summary>
    public static readonly float U3 = Ladder.Stages[3].Unit, Reach3 = 0.85f * 560 * U3; public const float EarthR = 6371000;
    /// <summary>Canyon, basins and trenches between the islands.</summary>
    public readonly Deeps Deeps;
    /// <summary>Which coast is nearest: for the surf.</summary>
    public readonly Coasts Coasts;
    /// <summary>What lies beyond the Earth; null when the match ends with the city.</summary>
    public readonly Skies Skies;
    /// <summary>Shoals with whales in them, and islands with a fire: what stirs between R 300 and 10,000.</summary>
    public readonly Herds Herds;
    readonly World world; readonly Food food; readonly Island home; bool homeTaken; bool[] taken; Func<int, Patch> patch; readonly int firstFood;
    /// <summary>Which islands (index) and islets (-1 - index) touch a square of the sea; one grid for each size of sea.</summary>
    sealed class Net { public readonly float Square, Reach; public readonly int Side; public readonly List<int>[] At; public Net(float square, float reach) { Square = square; Reach = reach; Side = (int)(2 * reach / square) + 3; At = new List<int>[Side * Side]; } public int Sq(float v) => Math.Clamp((int)((v + Reach + Square) / Square), 0, Side - 1); }
    readonly Net near = new(2000, Reach), far = new(2000 * U2 / U, Reach2), wide = new(2000 * U3 / U, Reach3); float core; /* what lies in the middle of the sea that is being laid out */
    /// <summary>Did this thing belong to the city (or was it laid down later)? For rules that count how much of the first island is gone.</summary>
    public bool OfSea(int foodIndex) => foodIndex >= firstFood && foodIndex < firstFood + seaFood; readonly int seaFood;

    public Isles(World w, bool open)
    {
        world = w; food = w.Food; home = w.Island; Deeps = new Deeps(home); Open = open; firstFood = food.Count; core = home.Half; var r = new Rng(home.Seed * 7919 + 101); if (open) Home = food.Add(IsleKind, 0, 0, 0, 0, home.R0);
        // towns: distance and size against the first island, as on the web
        (float d, float mul)[] towns = { (34, 0.5f), (58, 0.8f), (84, 1), (112, 0.4f), (146, 0.75f), (176, 0.5f), (214, 1), (250, 0.6f), (292, 0.85f), (338, 0.45f), (386, 0.7f) }; float a0 = r.Range(0, Num.Tau);
        for (int i = 0; i < towns.Length; i++) { float a = a0 + (i + 1) * 2.39996f, d = towns[i].d * U, size = home.R0 * towns[i].mul; for (int t = 0; t < 12 && !Free(MathF.Cos(a) * d, MathF.Sin(a) * d, size * 1.3f + 1200, 0); t++) { d += 16 * U; a += 0.35f; } All.Add(new Isle { X = MathF.Cos(a) * d, Z = MathF.Sin(a) * d, R0 = size, Town = true, Unit = 1 }); }
        Wild(r, 84, U, Reach, 0); Islands(0, All.Count, near);
        foreach (var o in All) if (o.Town) Build(o, r);
        /* a loose grid of islets, a fixed number for each size, so that whoever swims anywhere finds mouthfuls of its own size */
        Sprinkle(r, near, 0, 1, 26 * U, new[] { (0.35f, 1f, 500), (1, 1.75f, 800), (1.75f, 3, 260), (3, 5, 150) });
        // a belt of islets round the first island: whoever outgrows the city is still slow and finds the next mouthful in sight
        foreach (var (from, to, lo, hi, count) in new (float, float, float, float, int)[] { (home.Half + 150, 2900, 28, 95, 34), (2900, 9500, 45, 190, 150) }) for (int t = 0, n = 0; t < 1500 && n < count; t++)
            {
                float a = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(from * from, to * to, r.Range(0, 1))), s = r.Range(lo, hi), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s, 0) || !Clear(near, x, z, 1.5f * s)) continue; n++; Put(near, x, z, s, r, 0.6f, 1);
            }
        // ships go round in wide rings of open water: a place is a function of the time alone
        var ships = new List<Ship>(); for (int t = 0; t < 4000 && ships.Count < 150; t++)
        {
            float a = r.Range(0, Num.Tau), d = MathF.Sqrt(r.Range(0.004f, 0.8f)) * Reach, way = r.Range(300, 900), len = r.Chance(0.4f) ? r.Range(60, 130) : r.Range(180, 330), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (d < home.R0 * 2.2f + way || !Free(x, z, way + len, 0) || !Clear(near, x, z, way + len)) continue;
            ships.Add(new Ship { X = x, Z = z, Way = way, Phase = r.Range(0, Num.Tau), Turn = (r.Chance(0.5f) ? 1 : -1) * r.Range(5, 9) / way, Length = len, Food = open ? food.Add(ShipKind, x, 0, z, 0, 0.42f * len, 0.25f) : -1 });
        }
        Ships = ships.ToArray();
        // rocks and small islets off the first coast: between R 20 and 45 nothing that fits lay nearer than 1.5 to 26 km, and the town is bare by then. Dice of their own, so that all else stays where it was; not in a ship's way
        { var own = new Rng(home.Seed * 4099 + 17); for (int t = 0, n = 0; t < 900 && n < 30; t++) { float a = own.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp((home.Half + 120) * (home.Half + 120), 2700f * 2700, own.Range(0, 1))), s = own.Range(17, 40), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s, 0) || !Clear(near, x, z, 1.5f * s) || ships.Exists(q => Far(q.X - x, q.Z - z) < q.Way + 0.6f * q.Length + s)) continue; n++; Put(near, x, z, s, own, 0.6f, 1); } }
        // ---- the next sea round this one: the 48 km above are one spot in its middle
        core = 1.02f * Reach; int first = All.Count; Wild(r, 84, U2, Reach2, first); Islands(first, All.Count, far); for (int i = first; i < All.Count; i++) Grow(All[i], r, U2);
        Sprinkle(r, far, first, U2 / U, 1.15f * Reach, new[] { (0.35f, 1f, 420), (1, 1.75f, 620), (1.75f, 3, 260), (3, 5, 150) });
        for (int t = 0, n = 0; t < 1500 && n < 130; t++) { float a = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(1.1f * 1.1f, 16, r.Range(0, 1))) * Reach, s = r.Range(0.4f, 1.9f) * U2 * (0.5f + 0.5f * d / (4 * Reach)), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s, first) || !Clear(far, x, z, 1.5f * s)) continue; n++; Put(far, x, z, s, r, 0.6f, U2 / U); }
        // real mouthfuls for R 5,000 to 40,000: there lay crumbs of 0.2 R in heaps, and the next good bite 10 to 14 R off. Dice of their own again
        { var own = new Rng(home.Seed * 4099 + 18); for (int t = 0, n = 0; t < 4000 && n < 240; t++) { float a = own.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(1.1f * 1.1f, 56, own.Range(0, 1))) * Reach, s = (n < 170 ? own.Range(2, 4.6f) : own.Range(4.6f, 9)) * U2, x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s, first) || !Clear(far, x, z, 1.5f * s)) continue; n++; Put(far, x, z, s, own, 0.6f, U2 / U); } }
        foreach (var o in All) if (o.Blocks.Count > 0) o.Plan = new FarPlan(o, (x, z) => Height(o, x, z)); { var moored = new List<Ship>(Ships); foreach (var o in All) if (o.Plan != null) foreach (var (x, z, yaw, len) in o.Plan.Moored) moored.Add(new Ship { X = o.X + x, Z = o.Z + z, Phase = MathF.PI - yaw, Length = len, Food = open ? food.Add(ShipKind, o.X + x, 0, o.Z + z, 0, MathF.Max(20, 0.42f * len), 0.25f) : -1 }); Ships = moored.ToArray(); }
        w.Town?.FarTowns(this, food, home.Seed); if (w.Town != null && w.Breaking != null) { var lands = new List<(float, float, int)>(); for (int i = 0; i < All.Count; i++) if (All[i].Plan != null) lands.Add((All[i].X, All[i].Z, i)); w.Breaking.Mounds.Islands(lands); }
        // ---- and the rest of the Earth round that
        core = 1.02f * Reach2; first = All.Count; Wild(r, 120, U3, Reach3, first, 76); Islands(first, All.Count, wide); for (int i = first; i < All.Count; i++) Grow(All[i], r, U3);
        Sprinkle(r, wide, first, U3 / U, 1.15f * Reach2, new[] { (0.35f, 1f, 420), (1, 1.75f, 560), (1.75f, 3, 200), (3, 5, 100) });
        for (int t = 0, n = 0; t < 1500 && n < 130; t++) { float a = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(1.1f * 1.1f, 16, r.Range(0, 1))) * Reach2, s = r.Range(0.4f, 1.9f) * U3 * (0.5f + 0.5f * d / (4 * Reach2)), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s, first) || !Clear(wide, x, z, 1.5f * s)) continue; n++; Put(wide, x, z, s, r, 0.6f, U3 / U); }
        if (open) for (int i = first; i < All.Count; i++) All[i].Bites = new Bites(this, All[i], food, k => Patches[k], (uint)(home.Seed * 53 + i)); if (open) Skies = new Skies(w, r); Herds = new Herds(w); Stir(open); taken = new bool[All.Count]; patch = k => Patches[k]; seaFood = food.Count - firstFood; Coasts = new Coasts(this); home.Beyond = this; w.Systems.Add(this); Sail(0);
    }
    /// <summary>Herds where there is open water, and which islands burn. Dice of their own, so that all else stays where it was.</summary>
    void Stir(bool open)
    {
        var r = new Rng(home.Seed * 4099 + 19); int seas = All.FindIndex(o => o.Unit > 1), last = All.FindIndex(o => o.Unit > 100);
        void Lay(Net net, int first, int count, float from, float to, float s0, float s1, float w0 = 2.2f, float w1 = 3.6f) { float was = core; core = net == near ? 1.5f * home.Half : 1.03f * Reach; for (int t = 0, n = 0; t < 6000 && n < count; t++) { float a = r.Range(0, Num.Tau), k = r.Range(0, 1), d = MathF.Sqrt(Num.Lerp(from * from, to * to, k)), s = s0 * MathF.Pow(s1 / s0, 0.6f * k + r.Range(0, 0.4f)), way = s * r.Range(w0, w1), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, way + s, first) || !Clear(net, x, z, way + 0.6f * s)) continue; n++; Herds.Add(x, z, way, s, r, open); } core = was; }
        Lay(near, 0, 46, 2.5f * home.Half, 0.45f * Reach, 90, 330); Lay(near, 0, 40, 0.40f * Reach, 0.95f * Reach, 160, 480); Lay(near, 0, 34, 0.12f * Reach, 0.97f * Reach, 480, 1100, 0.7f, 1.1f); /* the largest of the first sea turn in narrow rounds between its islets */ Lay(far, seas, 44, 1.1f * Reach, 3.2f * Reach, 450, 2600); Lay(far, seas, 60, 3 * Reach, 12 * Reach, 1400, 5800); Lay(far, seas, 46, 1.2f * Reach, 9 * Reach, 2600, 8200, 0.7f, 1.1f);
        /* five burning cones in an arc off the first island, each larger than the last: what a giant of 600 m sees and goes for, and eats one after the other from R 250 to 620 */
        float laid = core; core = 1.2f * home.Half; for (int t = 0; t < 9000 && Herds.Chain.Count == 0; t++)
        {
            float a = r.Range(0, Num.Tau), d = home.Half + 1800 + t * 1.6f + r.Range(0, 2500) /* as near as there is room */, turn = (r.Chance(0.5f) ? 1 : -1) * 1.15f; var at = new (float x, float z, float s)[5]; bool ok = true; float x = MathF.Cos(a) * d, z = MathF.Sin(a) * d, way = a + turn;
            for (int k = 0; k < 5; k++) { float s = 300 * MathF.Pow(1.25f, k); at[k] = (x, z, s); ok &= Free(x, z, s, 0) && Clear(near, x, z, s); way -= 0.24f * turn; x += MathF.Cos(way) * 3.1f * s; z += MathF.Sin(way) * 3.1f * s; }
            if (!ok) continue; foreach (var (cx, cz, s) in at) { Herds.Chain.Add(Islets.Count); Put(near, cx, cz, s, r, 0.6f, 1); Herds.Fires.Add(new Fire(cx, 0.95f * s, cz, s, Islets[^1].Food, true)); }
        }
        core = laid;
        /* cyclones, the smaller ones nearer: the first can be swallowed at R 2,500, the largest at 13,000; none starts in another */
        for (int t = 0, n = 0; t < 4000 && n < 34; t++) { float k = n < 3 ? 0.1f * n : r.Range(0, 1) /* never by the count alone: where there was no room left it tried the same ring for ever */, d = Reach * (1.3f + 9 * k), a = r.Range(0, Num.Tau), s = 3200 * MathF.Pow(5, 0.7f * k + r.Range(0, 0.3f)), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (Herds.Storms.Exists(c => Far(c.X - x, c.Z - z) < 6 * (c.Size + s))) continue; n++; Herds.Storm(x, z, s, r, open); }
        for (int i = 0, n = 0; i < last; i++) { var o = All[i]; if (o.Town || n++ % 3 != 0) continue; int top = 0; for (int k = 0; k < o.H.Length; k++) if (o.H[k] > o.H[top]) top = k; Herds.Fires.Add(new Fire(o.X - o.Half + top % o.N * o.Cell, o.H[top], o.Z - o.Half + top / o.N * o.Cell, o.R0, o.Food)); }
        for (int i = 0, n = 0; i < Islets.Count; i++) { var q = Islets[i]; if (q.Unit > 100 || q.Size < 250 * q.Unit || n++ % 6 != 0) continue; Herds.Fires.Add(new Fire(q.X, q.Size * IsletAt(0), q.Z, q.Size, q.Food)); }
    }
    /// <summary>Wild islands lie in chains with open sea between them; few large ones, many small ones.</summary>
    void Wild(Rng r, int count, float u, float reach, int first, float largest = 36)
    {
        float inner = first == 0 ? 44 * u : 1.3f * core; var hubs = new List<(float x, float z, float a)>(); for (int t = 0; t < 400 && hubs.Count < 9; t++) { float a = r.Range(0, Num.Tau), d = r.Range(110, 480) * u, x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!hubs.Exists(h => Far(h.x - x, h.z - z) < 150 * u)) hubs.Add((x, z, r.Range(0, Num.Tau))); }
        for (int n = 0; n < count; n++) for (int t = 0; t < (largest > 36 ? 160 : 40); t++)
            {
                int i = largest > 36 ? count - 1 - n : n; /* continents: the largest first, else they find no room */ float size = 5.5f * u * MathF.Pow(largest / 5.5f, MathF.Pow((i + 0.5f) / count, 1.7f)); var h = hubs[r.Int(hubs.Count)]; float p = (r.Range(0, 1) + r.Range(0, 1) + r.Range(0, 1) - 1.5f) * 120 * u, q = (r.Range(0, 1) + r.Range(0, 1) - 1) * 40 * u, x = h.x + MathF.Cos(h.a) * p - MathF.Sin(h.a) * q, z = h.z + MathF.Sin(h.a) * p + MathF.Cos(h.a) * q, d = Far(x, z);
                bool ring = largest > 36 && n < 4; if (ring) { size = 1.4e6f - 1e5f * n; float th = 1.5708f * n + r.Range(-0.1f, 0.1f); d = core + 1.36f * size + 4 * u; x = MathF.Cos(th) * d; z = MathF.Sin(th) * d; }   /* four continents right round the sea one comes from: whoever outgrows it sees land */
                if (d > 0.95f * reach || largest > 36 && d + 1.33f * size > 1.04f * reach /* the map ends there: nobody could reach its far coast */ || !ring && d < inner + 1.4f * size || !Free(x, z, 1.3f * size + 3.5f * u, first)) continue; All.Add(new Isle { X = x, Z = z, R0 = size, Unit = u / U }); break;
            }
    }
    void Islands(int from, int to, Net net)
    {
        Parallel.For(from, to, i => Shape(All[i], (uint)(home.Seed * 31 + 977 * (i + 1)))); for (int i = from; i < to; i++) { var o = All[i]; Mark(net, o.X, o.Z, 1.4f * o.R0, i); if (Open) o.Food = food.Add(IsleKind, o.X, 0, o.Z, 0, o.R0); }
    }
    void Sprinkle(Rng r, Net net, int first, float scale, float inner, (float lo, float hi, int count)[] kinds)
    {
        float u = U * scale, E = 0.97f * net.Reach;
        foreach (var (s0, s1, count) in kinds)
        {
            float c = MathF.Sqrt(MathF.PI * E * E / count), ox = r.Range(0, c), oz = r.Range(0, c);
            for (float gx = -E - c + ox; gx < E; gx += c) for (float gz = -E - c + oz; gz < E; gz += c) for (int t = 0; t < 6; t++)
                    {
                        float s = s0 * MathF.Pow(s1 / s0, r.Range(0, 1)) * u, x = gx + r.Range(0, c), z = gz + r.Range(0, c), d = Far(x, z); if (d < inner + s || d > E - s || !Free(x, z, s + 60 * scale, first) || !Clear(net, x, z, s)) continue; Put(net, x, z, s, r, 0.6f, scale); break;
                    }
        }
    }
    void Put(Net net, float x, float z, float s, Rng r, float mass, float unit) { Mark(net, x, z, 2.6f * s, -1 - Islets.Count); Islets.Add(new Islet(x, z, s, unit, Open ? food.Add(IsletKind, x, 0, z, r.Range(0, Num.Tau), s, mass) : -1)); }
    /// <summary>A land is far too big for whoever gets there first: forests and cities on it are its food until it is big enough for the whole.</summary>
    void Grow(Isle o, Rng r, float u)
    {
        int want = Math.Clamp((int)(o.R0 / (1.1f * u)), 4, 26); for (int t = 0, n = 0; t < 12 * want && n < want; t++)
        {
            float a = r.Range(0, Num.Tau), d = MathF.Sqrt(r.Range(0, 1)) * o.R0, dx = MathF.Cos(a) * d, dz = MathF.Sin(a) * d, s = r.Range(0.6f, 1.9f) * u; if (o.Inland(dx, dz) < 1.1f * s || o.Patches.Exists(k => Far(Patches[k].X - o.X - dx, Patches[k].Z - o.Z - dz) < Patches[k].Size + s)) continue; n++; bool city = r.Chance(0.3f); float y = Height(o, dx, dz);
            o.Patches.Add(Patches.Count); Patches.Add(new Patch(o.X + dx, y, o.Z + dz, s, city, Open ? food.Add(city ? CityKind : WoodsKind, o.X + dx, y, o.Z + dz, a, s, city ? 0.5f : 0.35f) : -1));
        }
    }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);
    bool Free(float x, float z, float r, int first) { if (Far(x, z) < core + r) return false; for (int i = first; i < All.Count; i++) { var o = All[i]; if (Far(o.X - x, o.Z - z) < 1.4f * o.R0 + r) return false; } return true; }
    bool Clear(Net g, float x, float z, float r) { float m = g.Square * 0.25f; int i0 = g.Sq(x - r - m), i1 = g.Sq(x + r + m), j0 = g.Sq(z - r - m), j1 = g.Sq(z + r + m); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) if (g.At[j * g.Side + i] is { } l) foreach (int k in l) if (k < 0) { var q = Islets[-1 - k]; if (Far(q.X - x, q.Z - z) < q.Size + r + g.Square * 0.02f) return false; } return true; }
    void Mark(Net g, float x, float z, float r, int id) { for (int j = g.Sq(z - r); j <= g.Sq(z + r); j++) for (int i = g.Sq(x - r); i <= g.Sq(x + r); i++) (g.At[j * g.Side + i] ??= new()).Add(id); }

    // ------------------------------------------------------------------ shapes
    void Shape(Isle o, uint seed)
    {
        var n = new Noise(seed); float px = seed % 97 * 0.37f; o.Coast = new float[1025]; for (int i = 0; i < 1025; i++) { float th = (i % 1024) * Num.Tau / 1024, c = MathF.Cos(th), s = MathF.Sin(th); o.Coast[i] = o.R0 * Math.Clamp(1 + 0.42f * n.Fbm(c * 1.3f + 3.1f + px, s * 1.3f + 7.7f, 4) + 0.05f * n.Fbm(c * 9 + px, s * 9, 2), 0.55f, 1.32f); }
        o.Half = 1.4f * o.R0; o.N = o.R0 > 1.2e6f ? 193 : o.R0 > 1200 ? 97 : 65; o.Cell = 2 * o.Half / (o.N - 1); o.H = new float[o.N * o.N];
        for (int j = 0; j < o.N; j++) for (int i = 0; i < o.N; i++)
            {
                float x = -o.Half + i * o.Cell, z = -o.Half + j * o.Cell, u = o.Inland(x, z), q = 2.4f / o.R0, h; if (u < 0)
                {   // the shelf, and before the square ends the slope down to the sea bed that lies round it: it ended in the open water like a tile
                    float d = MathF.Sqrt(x * x + z * z), edge = d * (o.Half - 1.5f * o.Cell) / MathF.Max(MathF.Abs(x), MathF.Abs(z)), k = Num.Smooth(0.25f, 1, -u / MathF.Max(1, edge - d - u)), bed = -MathF.Min(Island.SeaDepth(MathF.Max(0, Far(o.X + x, o.Z + z) - home.R0)), 600);
                    o.H[j * o.N + i] = Num.Lerp(MathF.Max(0.10f * u, -90 * MathF.Sqrt(o.Unit)), MathF.Min(bed, 0.10f * u) - 1, k); continue;
                }
                float t = u / o.R0, ridge = 1 - MathF.Abs(n.Fbm(x * q + 40, z * q + 40 + px, 5)) * 2.2f, hill = 0.5f + 0.5f * n.Fbm(x * q * 1.7f - 20, z * q * 1.7f + px, 4);
                if (o.Town) { float back = Num.Smooth(0.1f, -0.55f, (x * 0.8f + z * 0.6f) / o.R0); h = 6 * Num.Smooth(0, 0.08f, t) + back * Num.Smooth(0.1f, 0.4f, t) * (20 + 90 * MathF.Max(0, ridge) * hill); }
                else h = (o.Unit > 100 ? 0.05f : o.Unit > 1 ? 0.32f : 1) /* mountains stop at a few kilometres */ * MathF.Min(o.R0, 1.2e6f) * (0.02f * Num.Smooth(0, 0.05f, t) + 0.09f * hill * Num.Smooth(0.03f, 0.3f, t) + 0.17f * MathF.Max(0, ridge) * MathF.Max(0, ridge) * hill * Num.Smooth(0.08f, 0.6f, t));
                o.H[j * o.N + i] = h;
            }
    }
    void Build(Isle o, Rng r)
    {
        const float step = 66; for (float x = -o.R0; x <= o.R0; x += step) for (float z = -o.R0; z <= o.R0; z += step)
            {
                float u = o.Inland(x, z); if (u < 45 || r.Chance(0.12f)) continue; float g = Height(o, x, z); if (g > 14) continue; float mid = 1 - Num.Clamp01(Far(x, z) / (0.7f * o.R0)), w = r.Range(34, 50), d = r.Range(34, 50), tall = r.Range(12, 30) + mid * mid * r.Range(20, 190), big = MathF.Max(tall, MathF.Max(w, d));
                float size = 0.6f * big + 0.4f * MathF.Cbrt(w * d * tall); o.Blocks.Add(new Block { X = o.X + x, Y = g - 1, Z = o.Z + z, W = w, D = d, Tall = tall, Food = Open ? food.Add(BlockKind, o.X + x, g, o.Z + z, 0, size * 0.5f, 0.5f) : -1 });
            }
    }
    /// <summary>The ground of this land at a place counted from its middle, also when the rules know no Earth any more: for the picture.</summary>
    public static float Ground(Isle o, float dx, float dz) => MathF.Max(0, Height(o, dx, dz));
    internal static float Height(Isle o, float dx, float dz) { float fx = (dx + o.Half) / o.Cell, fz = (dz + o.Half) / o.Cell; if (!(fx >= 0 && fz >= 0 && fx < o.N - 1 && fz < o.N - 1)) return -1e9f; int i = (int)fx, j = (int)fz, k = j * o.N + i; fx -= i; fz -= j; return Num.Lerp(Num.Lerp(o.H[k], o.H[k + 1], fx), Num.Lerp(o.H[k + o.N], o.H[k + o.N + 1], fx), fz); }
    /// <summary>Height of an islet of size 1 at q of its radius: a low dome with a beach, below the water a cone. The view draws the same line.</summary>
    public static float IsletAt(float q) => q < 1 ? 0.24f * (1 - q * q) * (0.55f + 0.45f * (1 - q)) : -0.35f * (q - 1) - (q > 1.5f ? (1.5f + 2 * (q - 1.5f)) * (q - 1.5f) : 0) /* the shelf ends: their gentle cones filled the sea between them */;

    static readonly Noise rim = new(5);
    /// <summary>Waterline of an islet of size 1 in the direction (c, s), before it is turned by IsletYaw.</summary>
    public static float IsletRim(float c, float s) => 1 + 0.16f * rim.Fbm(c * 1.6f + 9, s * 1.6f, 3);
    public static float IsletYaw(int i) => i * 2.4f % Num.Tau;

    // ------------------------------------------------------------------ rules
    /// <summary>The map ends where the other side of the Earth is, and later where the cosmos ends: there is nothing beyond, one slides along it.</summary>
    public void Edge(ref float x, ref float z) { if (MathF.Abs(x) < 1e7f && MathF.Abs(z) < 1e7f) return; float ox = 0, oz = 0, most = 1.05f * Reach3; if (Skies is { Out: true } s) { ox = s.TopX; oz = s.TopZ; most = 1.02f * Skies.Reach5; } float dx = x - ox, dz = z - oz, d = MathF.Sqrt(dx * dx + dz * dz); if (d <= most) return; x = ox + dx * most / d; z = oz + dz * most / d; }
    /// <summary>Does it still stand? On an Earth that was left behind: did it stand then?</summary>
    public bool There(int foodIndex) => foodIndex < 0 || food.Alive[foodIndex] || Skies is { Then: { } t } && foodIndex < t.Length && t[foodIndex];
    public bool HomeThere => Home < 0 || food.Alive[Home];
    /// <summary>The ground away from the first island: whichever island stands there, else the sea bed. It falls to 600 m far out, and in basins and trenches to ten kilometres (core/Sea/Deeps.cs); beyond the first sea a monster of a kilometre can stand, and for one of ten the sea is a puddle.</summary>
    public float HeightAt(float x, float z)
    {
        if (Skies is { Out: true }) return -1e10f; float away = Far(x, z), off = MathF.Max(0, away - home.R0), more = Deeps.Extra(x, z, away), h = (HomeThere || off > 1500 ? -MathF.Min(Island.SeaDepth(off), 600) : -120) - more; h = Over(near, x, z, h, more); if (away > Reach) h = Over(far, x, z, h); return away > Reach2 ? Over(wide, x, z, h) : h;
    }
    float Over(Net g, float x, float z, float h, float more = 0)
    {
        if (g.At[g.Sq(z) * g.Side + g.Sq(x)] is not { } l) return h;
        for (int n = 0; n < l.Count; n++) { int k = l[n]; if (k >= 0) { var o = All[k]; if (There(o.Food) && !(o.Bites?.Gone(x - o.X, z - o.Z) ?? false)) { float dx = x - o.X, dz = z - o.Z, y = Height(o, dx, dz); if (more > 0 && y < 0) y -= more * Num.Smooth(0.70f, 0.96f, MathF.Max(MathF.Abs(dx), MathF.Abs(dz)) / o.Half) * Num.Smooth(4, 60, -y); /* its square of ground goes down with the sea bed round it */ h = MathF.Max(h, y); } } else { var q = Islets[-1 - k]; if (There(q.Food)) h = MathF.Max(h, q.Size * IsletAt(Far(x - q.X, z - q.Z) / q.Size)); } }
        return h;
    }
    public (float x, float z, float yaw) ShipAt(int i, float time) { var s = Ships[i]; float a = s.Phase + s.Turn * time; return (s.X + MathF.Cos(a) * s.Way, s.Z + MathF.Sin(a) * s.Way, s.Turn > 0 ? -a : -a + MathF.PI); }
    void Sail(float time) { if (Open) for (int i = 0; i < Ships.Length; i++) if (food.Alive[Ships[i].Food]) { var (x, z, yaw) = ShipAt(i, time); food.Move(Ships[i].Food, x, 0, z, yaw); } }
    /// <summary>Online guest: what goes with the first island comes from the host by number; places differ by a hair between two PCs, and one shoal at the rim would be enough for two different worlds.</summary>
    public bool Follows;
    /// <summary>An island that is swallowed takes along what stood on it.</summary>
    public void Step(World w, float dt)
    {
        if (!Open) return; Skies.Step(w); if (Skies.Out) { Herds.Leave(); return; } Sail(w.Time); Herds.Step(w.Time, w.Tick);
        for (int i = 0; i < All.Count; i++) if (!taken[i] && !There(All[i].Food)) { taken[i] = true; if (All[i].Blocks.Count > 0) w.Town?.FarSunk(i, w.Time); foreach (var b in All[i].Blocks) food.Remove(b.Food); foreach (int k in All[i].Patches) food.Remove(Patches[k].Food); All[i].Bites?.Clear(); } else if (!taken[i]) All[i].Bites?.Step(patch);
        w.Town?.FarStep(w.Time, Follows);
        if (!homeTaken && HomeThere && w.Tick % 30 == 0) foreach (var m in w.Monsters) if (m.Alive && m.R > 20 * home.R0) { food.Remove(Home); break; }   // somebody grew past it without coming back for it: a dot beside a toe, and all who live there no longer matter
        if (!homeTaken && !HomeThere) { homeTaken = true; if (w.Town != null && w.Town == w.Obstacles) w.Town.HomeSunk(w.Time); /* the far towns still stand in the way */ else w.Obstacles = null; if (Follows) return; float q = home.Half * home.Half; for (int i = 0; i < food.Count; i++) if (food.Alive[i] && food.Kind[i] < (byte)Skies.OrbFood && food.X[i] * food.X[i] + food.Z[i] * food.Z[i] < q) food.Remove(i); }
    }
}
