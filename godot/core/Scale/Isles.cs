using System; using System.Collections.Generic; using System.Threading.Tasks;
namespace Deepmaw.Core;

/// <summary>An island beyond the first one: its shape in heights, where it lies, and its entry in World.Food (-1: only to look at).</summary>
public sealed class Isle
{
    public float X, Z, R0, Half, Cell; public int N, Food = -1; public bool Town; public float[] H; public readonly List<Block> Blocks = new();
    internal float[] Coast;
    /// <summary>Metres to its own waterline, positive on land.</summary>
    public float Inland(float dx, float dz) { float f = (MathF.Atan2(dz, dx) / Num.Tau % 1 + 1) % 1 * (Coast.Length - 1); int i = Math.Min((int)f, Coast.Length - 2); return Num.Lerp(Coast[i], Coast[i + 1], f - i) - MathF.Sqrt(dx * dx + dz * dz); }
}
/// <summary>One block of houses of a town, W by D metres and Tall high.</summary>
public struct Block { public float X, Y, Z, W, D, Tall; public int Food; }
public struct Ship { public float X, Z, Way, Phase, Turn, Length; public int Food; }

/// <summary>
/// The sea around the first island out to 48 km (web: js/tiers/t1_isles.js): towns made by the same rules, wild islands in chains, islets everywhere between them, ships. All of it stands there from
/// the first minute, first as a line on the horizon, later as food. The same seed gives the same sea on every PC. What has been eaten is known from World.Food alone, so there is nothing else to send.
/// </summary>
public sealed class Isles : ISystem
{
    public const FoodKind Rock = (FoodKind)16, IsletKind = (FoodKind)17, IsleKind = (FoodKind)18, ShipKind = (FoodKind)19, BlockKind = (FoodKind)20;
    /// <summary>The web's length unit of this stage in metres, and how far the sea reaches from the middle.</summary>
    public static readonly float U = Ladder.Stages[1].Unit, Reach = 560 * U;
    public readonly List<Isle> All = new(); public readonly List<(float X, float Z, float Size, int Food)> Islets = new(); public readonly Ship[] Ships;
    /// <summary>The first island itself as something to swallow.</summary>
    public readonly int Home = -1;
    /// <summary>False: islands and ships are only a view (modes that end with the city).</summary>
    public readonly bool Open;
    /// <summary>Which coast is nearest: for the surf.</summary>
    public readonly Coasts Coasts;
    readonly World world; readonly Food food; readonly Island home; bool homeTaken; readonly bool[] taken;
    const float Square = 2000; readonly int side; readonly List<int>[] at;   // which islands (index) and islets (-1 - index) touch a square of the sea

    public Isles(World w, bool open)
    {
        world = w; food = w.Food; home = w.Island; Open = open; side = (int)(2 * Reach / Square) + 3; at = new List<int>[side * side]; var r = new Rng(home.Seed * 7919 + 101);
        if (open) Home = food.Add(IsleKind, 0, 0, 0, 0, home.R0);
        // towns: distance and size against the first island, as on the web
        (float d, float mul)[] towns = { (34, 0.5f), (58, 0.8f), (84, 1), (112, 0.4f), (146, 0.75f), (176, 0.5f), (214, 1), (250, 0.6f), (292, 0.85f), (338, 0.45f), (386, 0.7f) }; float a0 = r.Range(0, Num.Tau);
        for (int i = 0; i < towns.Length; i++) { float a = a0 + (i + 1) * 2.39996f, d = towns[i].d * U, size = home.R0 * towns[i].mul; for (int t = 0; t < 12 && !Free(MathF.Cos(a) * d, MathF.Sin(a) * d, size * 1.3f + 1200); t++) { d += 16 * U; a += 0.35f; } All.Add(new Isle { X = MathF.Cos(a) * d, Z = MathF.Sin(a) * d, R0 = size, Town = true }); }
        // wild islands lie in chains with open sea between them; few large ones, many small ones
        var hubs = new List<(float x, float z, float a)>(); for (int t = 0; t < 400 && hubs.Count < 9; t++) { float a = r.Range(0, Num.Tau), d = r.Range(110, 480) * U, x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!hubs.Exists(h => Far(h.x - x, h.z - z) < 150 * U)) hubs.Add((x, z, r.Range(0, Num.Tau))); }
        for (int i = 0; i < 84; i++) for (int t = 0; t < 40; t++)
            {
                float size = 5.5f * U * MathF.Pow(36 / 5.5f, MathF.Pow((i + 0.5f) / 84, 1.7f)); var h = hubs[r.Int(hubs.Count)]; float u = (r.Range(0, 1) + r.Range(0, 1) + r.Range(0, 1) - 1.5f) * 120 * U, v = (r.Range(0, 1) + r.Range(0, 1) - 1) * 40 * U, x = h.x + MathF.Cos(h.a) * u - MathF.Sin(h.a) * v, z = h.z + MathF.Sin(h.a) * u + MathF.Cos(h.a) * v, d = Far(x, z);
                if (d > 0.95f * Reach || d < 44 * U + 1.4f * size || !Free(x, z, 1.3f * size + 300)) continue; All.Add(new Isle { X = x, Z = z, R0 = size }); break;
            }
        Parallel.For(0, All.Count, i => Shape(All[i], (uint)(home.Seed * 31 + 977 * (i + 1)))); for (int i = 0; i < All.Count; i++) Mark(All[i].X, All[i].Z, 1.4f * All[i].R0, i);
        foreach (var o in All) { if (open) o.Food = food.Add(IsleKind, o.X, 0, o.Z, 0, o.R0); if (o.Town) Build(o, r); }
        // islets on a loose grid, a fixed number for each size, so that whoever swims anywhere finds mouthfuls of its own size
        foreach (var (s0, s1, count) in new (float, float, int)[] { (0.35f, 1, 500), (1, 1.75f, 800), (1.75f, 3, 260), (3, 5, 150) })
        {
            float E = 0.97f * Reach, c = MathF.Sqrt(MathF.PI * E * E / count), ox = r.Range(0, c), oz = r.Range(0, c);
            for (float gx = -E - c + ox; gx < E; gx += c) for (float gz = -E - c + oz; gz < E; gz += c) for (int t = 0; t < 6; t++)
                    {
                        float s = s0 * MathF.Pow(s1 / s0, r.Range(0, 1)) * U, x = gx + r.Range(0, c), z = gz + r.Range(0, c), d = Far(x, z); if (d < 26 * U + s || d > E - s || !Free(x, z, s + 60) || !Clear(x, z, s)) continue;
                        Mark(x, z, 1.5f * s, -1 - Islets.Count); Islets.Add((x, z, s, open ? food.Add(IsletKind, x, 0, z, r.Range(0, Num.Tau), s, 0.6f) : -1)); break;
                    }
        }
        // a belt of islets round the first island: whoever outgrows the city is still slow and finds the next mouthful in sight
        foreach (var (from, to, lo, hi, count) in new (float, float, float, float, int)[] { (home.Half + 150, 2900, 28, 95, 34), (2900, 9500, 45, 190, 150) }) for (int t = 0, n = 0; t < 1500 && n < count; t++)
            {
                float a = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(from * from, to * to, r.Range(0, 1))), s = r.Range(lo, hi), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (!Free(x, z, s) || !Clear(x, z, 1.5f * s)) continue;
                n++; Mark(x, z, 1.5f * s, -1 - Islets.Count); Islets.Add((x, z, s, open ? food.Add(IsletKind, x, 0, z, r.Range(0, Num.Tau), s, 0.6f) : -1));
            }
        // ships go round in wide rings of open water: a place is a function of the time alone
        var ships = new List<Ship>(); for (int t = 0; t < 4000 && ships.Count < 150; t++)
        {
            float a = r.Range(0, Num.Tau), d = MathF.Sqrt(r.Range(0.004f, 0.8f)) * Reach, way = r.Range(300, 900), len = r.Chance(0.4f) ? r.Range(60, 130) : r.Range(180, 330), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (d < home.R0 * 2.2f + way || !Free(x, z, way + len) || !Clear(x, z, way + len)) continue;
            ships.Add(new Ship { X = x, Z = z, Way = way, Phase = r.Range(0, Num.Tau), Turn = (r.Chance(0.5f) ? 1 : -1) * r.Range(5, 9) / way, Length = len, Food = open ? food.Add(ShipKind, x, 0, z, 0, 0.42f * len, 0.25f) : -1 });
        }
        Ships = ships.ToArray(); taken = new bool[All.Count]; Coasts = new Coasts(this); home.Beyond = this; w.Systems.Add(this); Sail(0);
    }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);
    bool Free(float x, float z, float r) { if (Far(x, z) < home.Half + r) return false; foreach (var o in All) if (Far(o.X - x, o.Z - z) < 1.4f * o.R0 + r) return false; return true; }
    bool Clear(float x, float z, float r) { int i0 = Sq(x - r - 500), i1 = Sq(x + r + 500), j0 = Sq(z - r - 500), j1 = Sq(z + r + 500); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) if (at[j * side + i] is { } l) foreach (int k in l) if (k < 0) { var q = Islets[-1 - k]; if (Far(q.X - x, q.Z - z) < q.Size + r + 40) return false; } return true; }
    int Sq(float v) => Math.Clamp((int)((v + Reach + Square) / Square), 0, side - 1);
    void Mark(float x, float z, float r, int id) { for (int j = Sq(z - r); j <= Sq(z + r); j++) for (int i = Sq(x - r); i <= Sq(x + r); i++) (at[j * side + i] ??= new()).Add(id); }

    // ------------------------------------------------------------------ shapes
    static void Shape(Isle o, uint seed)
    {
        var n = new Noise(seed); float px = seed % 97 * 0.37f; o.Coast = new float[1025]; for (int i = 0; i < 1025; i++) { float th = (i % 1024) * Num.Tau / 1024, c = MathF.Cos(th), s = MathF.Sin(th); o.Coast[i] = o.R0 * Math.Clamp(1 + 0.42f * n.Fbm(c * 1.3f + 3.1f + px, s * 1.3f + 7.7f, 4) + 0.05f * n.Fbm(c * 9 + px, s * 9, 2), 0.55f, 1.32f); }
        o.Half = 1.4f * o.R0; o.N = o.R0 > 1200 ? 97 : 65; o.Cell = 2 * o.Half / (o.N - 1); o.H = new float[o.N * o.N];
        for (int j = 0; j < o.N; j++) for (int i = 0; i < o.N; i++)
            {
                float x = -o.Half + i * o.Cell, z = -o.Half + j * o.Cell, u = o.Inland(x, z), q = 2.4f / o.R0, h; if (u < 0) { o.H[j * o.N + i] = MathF.Max(-0.10f * -u, -90); continue; }
                float t = u / o.R0, ridge = 1 - MathF.Abs(n.Fbm(x * q + 40, z * q + 40 + px, 5)) * 2.2f, hill = 0.5f + 0.5f * n.Fbm(x * q * 1.7f - 20, z * q * 1.7f + px, 4);
                if (o.Town) { float back = Num.Smooth(0.1f, -0.55f, (x * 0.8f + z * 0.6f) / o.R0); h = 6 * Num.Smooth(0, 0.08f, t) + back * Num.Smooth(0.1f, 0.4f, t) * (20 + 90 * MathF.Max(0, ridge) * hill); }
                else h = o.R0 * (0.02f * Num.Smooth(0, 0.05f, t) + 0.09f * hill * Num.Smooth(0.03f, 0.3f, t) + 0.17f * MathF.Max(0, ridge) * MathF.Max(0, ridge) * hill * Num.Smooth(0.08f, 0.6f, t));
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
    static float Height(Isle o, float dx, float dz) { float fx = (dx + o.Half) / o.Cell, fz = (dz + o.Half) / o.Cell; if (!(fx >= 0 && fz >= 0 && fx < o.N - 1 && fz < o.N - 1)) return -1e9f; int i = (int)fx, j = (int)fz, k = j * o.N + i; fx -= i; fz -= j; return Num.Lerp(Num.Lerp(o.H[k], o.H[k + 1], fx), Num.Lerp(o.H[k + o.N], o.H[k + o.N + 1], fx), fz); }
    /// <summary>Height of an islet of size 1 at q of its radius: a low dome with a beach, below the water a cone. The view draws the same line.</summary>
    public static float IsletAt(float q) => q < 1 ? 0.24f * (1 - q * q) * (0.55f + 0.45f * (1 - q)) : -0.35f * (q - 1);

    static readonly Noise rim = new(5);
    /// <summary>Waterline of an islet of size 1 in the direction (c, s), before it is turned by IsletYaw.</summary>
    public static float IsletRim(float c, float s) => 1 + 0.16f * rim.Fbm(c * 1.6f + 9, s * 1.6f, 3);
    public static float IsletYaw(int i) => i * 2.4f % Num.Tau;

    // ------------------------------------------------------------------ rules
    public bool There(int foodIndex) => foodIndex < 0 || food.Alive[foodIndex];
    public bool HomeThere => There(Home);
    /// <summary>The ground away from the first island: whichever island stands there, else the sea bed. It falls to 600 m far out; from there a monster of a kilometre can stand in the open sea.</summary>
    public float HeightAt(float x, float z)
    {
        float off = MathF.Max(0, Far(x, z) - home.R0), h = HomeThere || off > 1500 ? -MathF.Min(Island.SeaDepth(off), 600) : -120; if (at[Sq(z) * side + Sq(x)] is not { } l) return h;
        for (int n = 0; n < l.Count; n++) { int k = l[n]; if (k >= 0) { var o = All[k]; if (There(o.Food)) h = MathF.Max(h, Height(o, x - o.X, z - o.Z)); } else { var q = Islets[-1 - k]; if (There(q.Food)) h = MathF.Max(h, q.Size * IsletAt(Far(x - q.X, z - q.Z) / q.Size)); } }
        return h;
    }
    public (float x, float z, float yaw) ShipAt(int i, float time) { var s = Ships[i]; float a = s.Phase + s.Turn * time; return (s.X + MathF.Cos(a) * s.Way, s.Z + MathF.Sin(a) * s.Way, s.Turn > 0 ? -a : -a + MathF.PI); }
    void Sail(float time) { if (Open) for (int i = 0; i < Ships.Length; i++) if (food.Alive[Ships[i].Food]) { var (x, z, yaw) = ShipAt(i, time); food.Move(Ships[i].Food, x, 0, z, yaw); } }
    /// <summary>An island that is swallowed takes along what stood on it.</summary>
    public void Step(World w, float dt)
    {
        if (!Open) return; Sail(w.Time);
        for (int i = 0; i < All.Count; i++) if (!taken[i] && !food.Alive[All[i].Food]) { taken[i] = true; foreach (var b in All[i].Blocks) food.Remove(b.Food); }
        if (!homeTaken && !HomeThere) { homeTaken = true; w.Obstacles = null; float q = home.Half * home.Half; for (int i = 0; i < food.Count; i++) if (food.Alive[i] && food.X[i] * food.X[i] + food.Z[i] * food.Z[i] < q) food.Remove(i); }
    }
}
