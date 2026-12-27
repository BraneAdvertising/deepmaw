using System; using System.Collections.Generic;
namespace Deepmaw.Core;

public enum OrbKind : byte { Rock, Ice, Comet, Moon, Planet, Sun, Star, Giant, Cluster, Nebula, Remnant, Hole, Galaxy, Earth }
/// <summary>One body of space: where it lies from the Earth, its size, its look. Form: which planet (0 Mercury, 1 Venus, 2 Mars, 3 Jupiter, 4 Saturn, 5 Uranus, 6 Neptune, 7 a dwarf), or a number for its colours.</summary>
public readonly record struct Orb(OrbKind Kind, int Form, float X, float Y, float Z, float Size, int Food);

/// <summary>
/// What lies beyond the Earth: the solar system, and round it the cosmos (web: js/tiers/t4_solar.js, t5_cosmos.js). The same recipe a fourth and a fifth time, each 21 times larger than the one before, in the same metres and the same grids:
/// planets stand far closer and stars are far smaller than in truth, only the height that is shown (Growth.Height) runs away to light years. So no unit changes, nothing is swapped, and a number stays below 1.1e10 m and 1e27 of mass, well inside what a 32-bit number holds.
/// All of it stands round the Earth, and until somebody has outgrown that, the Earth's top is wherever this one stands: the sky goes along with whoever walks. Then it is let go (Out): the one who was that large floats off, and the Earth is one more thing to swallow.
/// </summary>
public sealed class Skies
{
    public const FoodKind OrbFood = (FoodKind)60, EarthFood = (FoodKind)61;
    public static readonly float U4 = Ladder.Stages[4].Unit, U5 = Ladder.Stages[5].Unit, Reach4 = 560 * U4, Reach5 = 560 * U5;
    /// <summary>From this radius on a body is in space: a little more than the end of the continents.</summary>
    public static readonly float Leaves = 1.1f * Ladder.Stages[4].From;
    /// <summary>In space nothing lies on a ground: the bodies stand above and below the hero's way, up to Tall of their own sizes, and jaws that can hold one draw it in from Pull times their size. All on one height they looked like beads on a string along the horizon.</summary>
    public const float Pull = 8, Tall = 6.5f;
    public readonly List<Orb> Orbs = new(); public readonly int Earth;
    /// <summary>Somebody has left the Earth; its top lies at TopX, TopZ (before: under the largest).</summary>
    public bool Out { get; private set; } public float TopX { get; private set; } public float TopZ { get; private set; }
    readonly World world; readonly Food food; readonly int first; readonly Dictionary<(int, int), List<int>> cells = new();

    public Skies(World w, Rng r)
    {
        world = w; food = w.Food; first = food.Count; Earth = food.Add(EarthFood, 0, -Isles.EarthR, 0, 0, Isles.EarthR); Orbs.Add(new Orb(OrbKind.Earth, 0, 0, -Isles.EarthR, 0, Isles.EarthR, Earth));
        float u = U4, a = r.Range(0, Num.Tau);
        // the planets, each a turn further round and further out; those of a size with the hero first
        int turn = 0; void Planet(int form, float dist, float size, OrbKind kind = OrbKind.Planet) { float up = (turn++ % 4) switch { 0 => 5.5f, 1 => -3.5f, 2 => 3.8f, _ => -5 } * size; a += 2.39996f + r.Range(-0.2f, 0.2f); Add(kind, form, MathF.Cos(a) * dist * u, up * u, MathF.Sin(a) * dist * u, size * u, 1); }
        Planet(0, 42, 1.5f, OrbKind.Moon); Planet(0, 74, 2.3f); Planet(2, 104, 3.2f); Planet(7, 128, 1.9f); Planet(1, 150, 6); Planet(6, 262, 11); Planet(5, 318, 12); Planet(4, 150, 17); Planet(3, 300, 21); Planet(0, 470, 31, OrbKind.Sun);
        // moons and dwarf planets, few large ones and many small ones
        for (int i = 0; i < 74; i++) { float s = 2 * MathF.Pow(13 / 2f, MathF.Pow((i + 0.5f) / 74, 1.9f)); Spot(r, 60, 540, s, u, 2.5f, i % 3 == 0 ? OrbKind.Moon : OrbKind.Planet, 7 + i); }
        Belt(r, u, 30, 4, new[] { (0.35f, 1f, 560), (1, 1.75f, 760), (1.75f, 3, 240) }, (q, s) => r.Chance(0.06f) ? OrbKind.Comet : q > 330 || r.Chance(0.25f) ? OrbKind.Ice : OrbKind.Rock);
        for (int i = 0; i < 70; i++) Spot(r, 9, 40, r.Range(0.4f, 1.5f), u, 2, i % 4 == 0 ? OrbKind.Ice : OrbKind.Rock, i);   // the first mouthfuls are in sight when the Earth is let go
        u = U5; float inner = 1.15f * Reach4 / u;
        // the cosmos: galaxies along a few threads, stars and clouds everywhere
        var hubs = new List<(float x, float z, float a)>(); for (int t = 0; t < 400 && hubs.Count < 9; t++) { float b = r.Range(0, Num.Tau), d = r.Range(110, 480), x = MathF.Cos(b) * d, z = MathF.Sin(b) * d; if (!hubs.Exists(h => Far(h.x - x, h.z - z) < 150)) hubs.Add((x, z, r.Range(0, Num.Tau))); }
        for (int i = 0; i < 84; i++) for (int t = 0; t < 40; t++)
            {
                float s = 5.5f * MathF.Pow(36 / 5.5f, MathF.Pow((i + 0.5f) / 84, 1.7f)); var h = hubs[r.Int(hubs.Count)]; float p = (r.Range(0, 1) + r.Range(0, 1) + r.Range(0, 1) - 1.5f) * 120, q = (r.Range(0, 1) + r.Range(0, 1) - 1) * 40, x = h.x + MathF.Cos(h.a) * p - MathF.Sin(h.a) * q, z = h.z + MathF.Sin(h.a) * p + MathF.Cos(h.a) * q, d = Far(x, z);
                if (d > 530 || d < 1.3f * inner + s || !Free(x * u, z * u, 1.15f * s * u)) continue; Add(i % 7 == 3 ? OrbKind.Hole : i % 5 == 1 ? OrbKind.Nebula : OrbKind.Galaxy, i, x * u, r.Range(-4f, 4f) * s * u, z * u, s * u, 1); break;
            }
        Belt(r, u, inner, 0.6f, new[] { (0.35f, 1f, 560), (1, 1.75f, 800), (1.75f, 3, 260), (3, 5, 150) }, (_, s) => s < 1 ? OrbKind.Star : r.Next() switch { < 0.45f => OrbKind.Star, < 0.62f => OrbKind.Giant, < 0.8f => OrbKind.Cluster, < 0.92f => OrbKind.Nebula, _ => OrbKind.Remnant });
        for (int i = 0; i < 130; i++) Spot(r, inner, 4 * inner, r.Range(0.4f, 1.9f), u, 0.6f, i % 6 == 0 ? OrbKind.Cluster : OrbKind.Star, i);
        cells.Clear(); for (int i = Orbs.Count - 1; i > 0; i--) food.Hide(Orbs[i].Food);   // from the ground nobody reaches them: they are things to swallow only once the Earth is let go
    }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);
    /// <summary>A free place between two distances (in units), nearer ones as likely as farther ones.</summary>
    void Spot(Rng r, float from, float to, float s, float u, float mass, OrbKind kind, int form) { for (int t = 0; t < 40; t++) { float b = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(from * from, to * to, r.Next())), x = MathF.Cos(b) * d * u, z = MathF.Sin(b) * d * u; if (!Free(x, z, 1.4f * s * u)) continue; Add(kind, form, x, r.Range(-Tall, Tall) * s * u, z, s * u, mass); return; } }
    void Belt(Rng r, float u, float inner, float mass, (float lo, float hi, int count)[] kinds, Func<float, float, OrbKind> kind)
    {
        const float E = 543; foreach (var (s0, s1, count) in kinds)
        {
            float c = MathF.Sqrt(MathF.PI * E * E / count), ox = r.Range(0, c), oz = r.Range(0, c); int form = 0;
            for (float gx = -E - c + ox; gx < E; gx += c) for (float gz = -E - c + oz; gz < E; gz += c) for (int t = 0; t < 6; t++) { float s = s0 * MathF.Pow(s1 / s0, r.Next()), x = gx + r.Range(0, c), z = gz + r.Range(0, c), d = Far(x, z); if (d < inner + s || d > E - s || !Free(x * u, z * u, 1.1f * s * u)) continue; Add(kind(d, s), form++, x * u, r.Range(-Tall, Tall) * s * u, z * u, s * u, mass); break; }
        }
    }
    // what is taken is looked up in squares, one size of them for each of the two rings
    float Cell(float x, float z) => MathF.Max(MathF.Abs(x), MathF.Abs(z)) > Reach4 ? 40 * U5 : 40 * U4;
    bool Free(float x, float z, float s)
    {
        if (Far(x, z) < 1.15f * Isles.EarthR + s) return false; float c = Cell(x, z); int k = c > 100 * U4 ? 1 << 20 : 0, i0 = (int)MathF.Floor(x / c), j0 = (int)MathF.Floor(z / c); for (int j = j0 - 1; j <= j0 + 1; j++) for (int i = i0 - 1; i <= i0 + 1; i++) if (cells.TryGetValue((i + k, j), out var l)) foreach (int n in l) { var o = Orbs[n]; if (Far(o.X - x, o.Z - z) < o.Size + s) return false; } return true;
    }
    void Add(OrbKind kind, int form, float x, float y, float z, float s, float mass) { float c = Cell(x, z); int k = c > 100 * U4 ? 1 << 20 : 0; for (int j = (int)MathF.Floor((z - s) / c); j <= (int)MathF.Floor((z + s) / c); j++) for (int i = (int)MathF.Floor((x - s) / c); i <= (int)MathF.Floor((x + s) / c); i++) { if (!cells.TryGetValue((i + k, j), out var l)) cells[(i + k, j)] = l = new(); l.Add(Orbs.Count); } Orbs.Add(new Orb(kind, form, x, y, z, s, food.Add(OrbFood, x, y, z, 0, s, mass))); }

    /// <summary>Is it one of the bodies of space? Which one: index in Orbs, or -1.</summary>
    public int Of(int foodIndex) => foodIndex >= first && foodIndex < first + Orbs.Count ? foodIndex - first : -1;
    /// <summary>The top of the Earth beneath a body in space, until the Earth is swallowed.</summary>
    public float Surface(float x, float z)
    {
        float dx = x - TopX, dz = z - TopZ, y2 = Isles.EarthR * Isles.EarthR - dx * dx - dz * dz;
        return food.Alive[Earth] && y2 >= 0 ? MathF.Sqrt(y2) - Isles.EarthR : float.NegativeInfinity;
    }

    /// <summary>The bodies that have a name, the Moon to the Sun: index in Orbs.</summary>
    public const int NamedFrom = 1, NamedTo = 11;
    public static string NameOf(Orb o) => o.Kind switch { OrbKind.Moon => "The Moon", OrbKind.Sun => "The Sun", OrbKind.Earth => "The Earth", _ => o.Form switch { 0 => "Mercury", 1 => "Venus", 2 => "Mars", 3 => "Jupiter", 4 => "Saturn", 5 => "Uranus", 6 => "Neptune", _ => "Pluto" } };
    /// <summary>The largest named body that fits the jaws and is still big enough to feed the monster.</summary>
    public int Next(float fits)
    {
        float least = Growth.EatMin * (fits / Growth.EatMax);
        int best = -1;
        for (int i = 0; i < NamedTo; i++)
        {
            var o = Orbs[i];
            if (!food.Alive[o.Food] || o.Size < least || o.Size >= 0.97f * fits) continue;
            if (best < 0 || o.Size > Orbs[best].Size) best = i;
        }
        return best;
    }
    /// <summary>What of the cosmos has been eaten, 0 to 1, by mass, and by whomever. The smaller things of the solar system hardly count.</summary>
    public float Eaten { get; private set; } double all; int look;
    public void Step(World w)
    {
        if (!Out)
        {
            Monster big = null; foreach (var m in w.Monsters) if (m.Alive && (big == null || m.IsPlayer && !big.IsPlayer || m.IsPlayer == big.IsPlayer && m.R > big.R)) big = m; if (big == null) return; TopX = big.X; TopZ = big.Z; if (big.R < Leaves) return;
            Out = true; w.Obstacles = null; for (int i = 0; i < first; i++) food.Remove(i);   // what is left on the Earth goes on being drawn, and is swallowed with it
            foreach (var o in Orbs) { food.Move(o.Food, TopX + o.X, o.Y, TopZ + o.Z, 0); food.Show(o.Food); }
            foreach (var m in w.Monsters) if (m.Alive) { m.Vy = 0; m.SpacePose(); }
            w.Emit(EventKind.Grow, big.X, big.Y, big.Z, big.R, big.Id);
        }
        if (--look > 0) return; look = 60; double left = 0; foreach (var o in Orbs) if (food.Alive[o.Food]) left += food.Mass[o.Food]; if (all == 0) { foreach (var o in Orbs) all += food.Mass[o.Food]; } Eaten = (float)(1 - left / all);
    }
}
