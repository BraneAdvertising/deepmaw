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
    /// <summary>The Sun's place from the Earth, and how far out the planets go round it, in units: Mercury to Neptune, and the belt of rocks. What the orbits are drawn from.</summary>
    public float SunX { get; private set; } public float SunZ { get; private set; } public const float EarthRing = 190, BeltFrom = 272, BeltTo = 318; public static readonly float[] Rings = { 75, 125, EarthRing, 245, 352, 415, 465, 508 };
    readonly World world; readonly Food food; readonly int first; readonly Dictionary<(int, int), List<int>> cells = new();

    public Skies(World w, Rng r)
    {
        world = w; food = w.Food; first = food.Count; Earth = food.Add(EarthFood, 0, -Isles.EarthR, 0, 0, Isles.EarthR); Orbs.Add(new Orb(OrbKind.Earth, 0, 0, -Isles.EarthR, 0, Isles.EarthR, Earth));
        float u = U4, a = r.Range(0, Num.Tau);
        /* ONE solar system: the Sun in the middle, the planets round it in their true order, each on its own ring (Rings), the Moon beside the Earth. Sizes and distances are squeezed, their order is not: whoever has eaten the small ones fits the next.
           The angle is told from the line Sun - Earth: the outer ones stand on this side of the Sun, or they would lie beyond the end of it all. */
        SunX = MathF.Cos(a) * EarthRing * u; SunZ = MathF.Sin(a) * EarthRing * u; float home = a + MathF.PI;
        int Round(OrbKind kind, int form, float ring, float turn, float size, float up, float mass) { float b = home + turn + r.Range(-0.12f, 0.12f); return Add(kind, form, SunX + MathF.Cos(b) * ring * u, up * size * u, SunZ + MathF.Sin(b) * ring * u, size * u, mass); }
        int Moons(int of, OrbKind kind, int form, float away, float size, float mass = 6) { var o = Orbs[of]; float b = r.Range(0, Num.Tau), x = o.X, z = o.Z; for (int t = 0; t < 30; t++, b += 0.7f) { x = o.X + MathF.Cos(b) * away * u; z = o.Z + MathF.Sin(b) * away * u; if (Free(x, z, 1.2f * size * u)) break; } return Add(kind, form, x, o.Y + r.Range(-1.5f, 1.5f) * size * u, z, size * u, mass); }
        Moons(0, OrbKind.Moon, 0, 17, 1.5f, 2); var luna = Orbs[1]; Orbs[1] = luna with { Y = 2.2f * u }; food.Move(luna.Food, luna.X, 2.2f * u, luna.Z, 0);
        Round(OrbKind.Planet, 0, 75, 0.85f, 2.3f, 1, 6); Round(OrbKind.Planet, 2, 245, 0.42f, 3.2f, -0.9f, 6); Round(OrbKind.Planet, 7, 532, -0.2f, 1.9f, 1.6f, 6); Round(OrbKind.Planet, 1, 125, -0.85f, 6, -0.4f, 5); int neptune = Round(OrbKind.Planet, 6, 508, 0.32f, 11, 0.4f, 5), uranus = Round(OrbKind.Planet, 5, 465, -1.15f, 12, -0.4f, 5), saturn = Round(OrbKind.Planet, 4, 415, 1.05f, 17, 0.3f, 4), jupiter = Round(OrbKind.Planet, 3, 352, -0.6f, 21, -0.2f, 3.5f); Add(OrbKind.Sun, 0, SunX, 0, SunZ, 31 * u, 1);
        /* their large moons, each beside its planet */
        Moons(3, OrbKind.Rock, 1, 6, 0.5f); Moons(3, OrbKind.Rock, 2, 8, 0.4f); int k = 11; foreach (var (of, away, size) in new[] { (jupiter, 29f, 2.4f), (jupiter, 36, 2.1f), (jupiter, 45, 3.6f), (jupiter, 55, 3.2f), (saturn, 47, 1.4f), (saturn, 54, 1.7f), (saturn, 64, 3.4f), (uranus, 18, 1.5f), (uranus, 23, 1.7f), (uranus, 29, 2), (uranus, 35, 1.9f), (neptune, 20, 2.6f), (neptune, 27, 1.2f) }) Moons(of, OrbKind.Moon, k++, away, size);
        /* great rocks between Mars and Jupiter, great lumps of ice beyond Neptune */
        for (int i = 0; i < 34; i++) Belted(r, BeltFrom, BeltTo, 1.8f * MathF.Pow(4.5f / 1.8f, MathF.Pow((i + 0.5f) / 34, 1.6f)), u, 5, OrbKind.Rock, i); for (int i = 0; i < 24; i++) Belted(r, 492, 640, 1.8f * MathF.Pow(5 / 1.8f, MathF.Pow((i + 0.5f) / 24, 1.6f)), u, 5, OrbKind.Ice, i);
        Belt(r, u, 30, 6, new[] { (0.35f, 1f, 560), (1, 1.75f, 760), (1.75f, 3, 240) }, (q, s) => r.Chance(0.06f) ? OrbKind.Comet : q > 400 || r.Chance(0.12f) ? OrbKind.Ice : OrbKind.Rock, true);
        for (int i = 0; i < 74; i++) Spot(r, 9, 46, r.Range(0.4f, 1.5f), u, 3.5f, i % 4 == 0 ? OrbKind.Ice : OrbKind.Rock, i);   // the first mouthfuls are in sight when the Earth is let go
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
    /// <summary>The height of the Earth's own surface there while it hangs in space: nobody sinks into it. Far below everything beside it, and once it is eaten.</summary>
    public float Surface(float x, float z) { if (!food.Alive[Earth]) return -1e30f; float d2 = (x - TopX) * (x - TopX) + (z - TopZ) * (z - TopZ), r = Isles.EarthR; return d2 < r * r ? MathF.Sqrt(r * r - d2) - r : -1e30f; }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);
    /// <summary>A free place between two distances (in units), nearer ones as likely as farther ones.</summary>
    void Spot(Rng r, float from, float to, float s, float u, float mass, OrbKind kind, int form) { for (int t = 0; t < 40; t++) { float b = r.Range(0, Num.Tau), d = MathF.Sqrt(Num.Lerp(from * from, to * to, r.Next())), x = MathF.Cos(b) * d * u, z = MathF.Sin(b) * d * u; if (!Free(x, z, 1.4f * s * u)) continue; Add(kind, form, x, r.Range(-Tall, Tall) * s * u, z, s * u, mass); return; } }
    /// <summary>The same between two rings round the Sun, not beyond the end of the system.</summary>
    void Belted(Rng r, float from, float to, float s, float u, float mass, OrbKind kind, int form) { for (int t = 0; t < 80; t++) { float b = r.Range(0, Num.Tau), d = r.Range(from, to), x = SunX + MathF.Cos(b) * d * u, z = SunZ + MathF.Sin(b) * d * u; if (Far(x, z) > (543 - s) * u || !Free(x, z, 1.3f * s * u)) continue; Add(kind, form, x, r.Range(-3f, 3f) * s * u, z, s * u, mass); return; } }
    /// <summary>solar: most of them lie in the belt and beyond Neptune, few between the planets, none at the Sun.</summary>
    void Belt(Rng r, float u, float inner, float mass, (float lo, float hi, int count)[] kinds, Func<float, float, OrbKind> kind, bool solar = false)
    {
        const float E = 543; foreach (var (s0, s1, count) in kinds)
        {
            float c = MathF.Sqrt(MathF.PI * E * E / count) * (solar ? 0.78f : 1), ox = r.Range(0, c), oz = r.Range(0, c); int form = 0;
            for (float gx = -E - c + ox; gx < E; gx += c) for (float gz = -E - c + oz; gz < E; gz += c) for (int t = 0; t < 6; t++) { float s = s0 * MathF.Pow(s1 / s0, r.Next()), x = gx + r.Range(0, c), z = gz + r.Range(0, c), d = Far(x, z); if (d < inner + s || d > E - s || !Free(x * u, z * u, 1.1f * s * u)) continue; if (solar) { d = Far(x - SunX / u, z - SunZ / u); if (d < 45 || d is not (> BeltFrom and < BeltTo or > 492) && r.Chance(0.62f) || d > 492 && r.Chance(0.6f)) break; } Add(kind(d, s), form++, x * u, r.Range(-Tall, Tall) * s * u, z * u, s * u, mass); break; }
        }
    }
    // what is taken is looked up in squares, one size of them for each of the two rings
    float Cell(float x, float z) => MathF.Max(MathF.Abs(x), MathF.Abs(z)) > Reach4 ? 40 * U5 : 40 * U4;
    bool Free(float x, float z, float s)
    {
        if (Far(x, z) < 1.15f * Isles.EarthR + s) return false; float c = Cell(x, z); int k = c > 100 * U4 ? 1 << 20 : 0, i0 = (int)MathF.Floor(x / c), j0 = (int)MathF.Floor(z / c); for (int j = j0 - 1; j <= j0 + 1; j++) for (int i = i0 - 1; i <= i0 + 1; i++) if (cells.TryGetValue((i + k, j), out var l)) foreach (int n in l) { var o = Orbs[n]; if (Far(o.X - x, o.Z - z) < o.Size + s) return false; } return true;
    }
    int Add(OrbKind kind, int form, float x, float y, float z, float s, float mass) { float c = Cell(x, z); int k = c > 100 * U4 ? 1 << 20 : 0; for (int j = (int)MathF.Floor((z - s) / c); j <= (int)MathF.Floor((z + s) / c); j++) for (int i = (int)MathF.Floor((x - s) / c); i <= (int)MathF.Floor((x + s) / c); i++) { if (!cells.TryGetValue((i + k, j), out var l)) cells[(i + k, j)] = l = new(); l.Add(Orbs.Count); } Orbs.Add(new Orb(kind, form, x, y, z, s, food.Add(OrbFood, x, y, z, 0, s, mass))); return Orbs.Count - 1; }

    /// <summary>Is it one of the bodies of space? Which one: index in Orbs, or -1.</summary>
    public int Of(int foodIndex) => foodIndex >= first && foodIndex < first + Orbs.Count ? foodIndex - first : -1;
    /// <summary>The bodies that have a name, the Moon to the Sun: index in Orbs.</summary>
    public const int NamedFrom = 1, NamedTo = 11;
    public static string NameOf(Orb o) => o.Kind switch { OrbKind.Moon => "The Moon", OrbKind.Sun => "The Sun", OrbKind.Earth => "The Earth", _ => o.Form switch { 0 => "Mercury", 1 => "Venus", 2 => "Mars", 3 => "Jupiter", 4 => "Saturn", 5 => "Uranus", 6 => "Neptune", _ => "Pluto" } };
    /// <summary>The largest body with a name that fits this body's jaws, or -1: the next one to eat.</summary>
    public int Next(float fits) { int best = -1; for (int i = 0; i < NamedTo; i++) if (food.Alive[Orbs[i].Food] && Orbs[i].Size < 0.97f * fits && Orbs[i].Size > 0.012f * fits /* a crumb is no goal: beside a hero of 140 million light years stood "Mars 33 AU" */ && (best < 0 || Orbs[i].Size > Orbs[best].Size)) best = i; return best; }
    /// <summary>What of the cosmos has been eaten, 0 to 1, by mass, and by whomever. The smaller things of the solar system hardly count.</summary>
    public float Eaten { get; private set; } double all; int look;
    /// <summary>What still stood on the Earth when somebody outgrew it: the ball that is left behind goes on showing that, bites included (Isles.There).</summary>
    public bool[] Then { get; private set; }
    /// <summary>Online the host says when (Net/WorldSim.cs, Outgrown): the word that all is struck from the rules reaches a guest before its picture gets there.</summary>
    public void Keep() => Then ??= food.Alive.AsSpan(0, first).ToArray();
    public void Step(World w)
    {
        if (!Out)
        {
            Monster big = null; foreach (var m in w.Monsters) if (m.Alive && (big == null || m.IsPlayer && !big.IsPlayer || m.IsPlayer == big.IsPlayer && m.R > big.R)) big = m; if (big == null) return; TopX = big.X; TopZ = big.Z; if (big.R < Leaves || Then == null && w.Isles is { Follows: true } /* a guest waits for the word: whoever comes late sees the giant before it has heard what was eaten */) return;
            Out = true; w.Obstacles = null; Keep(); for (int i = 0; i < first; i++) food.Remove(i);   // what is left on the Earth goes on being drawn, and is swallowed with it
            foreach (var o in Orbs) { food.Move(o.Food, TopX + o.X, o.Y, TopZ + o.Z, 0); food.Show(o.Food); } foreach (var m in w.Monsters) if (m.Alive) { m.Vy = 0; m.Air = false; } w.Emit(EventKind.Grow, big.X, big.Y, big.Z, big.R, big.Id);
        }
        if (--look > 0) return; look = 60; double left = 0; foreach (var o in Orbs) if (food.Alive[o.Food]) left += food.Mass[o.Food]; if (all == 0) { foreach (var o in Orbs) all += food.Mass[o.Food]; } Eaten = (float)(1 - left / all);
    }
}
