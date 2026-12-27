using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Play;

/// <summary>
/// Where to go: a place with much food for one's size, told when growth stands still, or the nearest thing a goal asks for. It only looks; nothing in the world depends on it, so it may run on one computer of an online match and not on the other.
/// </summary>
public sealed class Lead
{
    /// <summary>There is a place worth telling.</summary>
    public bool On { get; private set; } public float X { get; private set; } public float Z { get; private set; }
    /// <summary>What there is most of at that place, for the sign: "Houses", "Small islands", "Planets".</summary>
    public string What { get; private set; } = "Food"; int most = -1;
    /// <summary>In space: how high it lies, and that no distance is told (the sizes shown there run ahead of the true ones).</summary>
    public float? High { get; private set; }
    /// <summary>Radius of the body it points at; 0: a place, not one thing.</summary>
    public float Size { get; private set; }
    /// <summary>Growth counts as standing still when the mass has grown by less than this share in Window seconds.</summary>
    public const float Slow = 0.1f, Window = 20;
    /// <summary>Seconds without food about a small hero before the sign lights up.</summary>
    public const int Bare = 4; int bare;
    readonly float[] past = new float[(int)Window]; int seconds; float next, since, had; Dictionary<long, (double mass, double x, double z, float top, int thing)> cells = new();
    public void Reset() { bare = 0; On = false; seconds = 0; next = 0; islet = named = -1; eaten = 0; look = 0; size = 0; }
    /// <summary>Smaller than this share of the hero nothing is seen beside it, and no sign points there.</summary>
    public const float Seen = 0.15f; float size;
    /// <summary>The sign stands over an island that fits into the jaws.</summary>
    public bool Isle => On && islet >= 0;

    /// <summary>At once, without waiting for the growth to stand still (pictures: --sign).</summary>
    public void Show(World w, Monster m) { if (On = Find(w, m, out float x, out float z)) { X = x; Z = z; What = Name(w, most); Size = 0; High = most >= 0 && w.Isles?.Skies is { Out: true } ? w.Food.Y[most] : null; had = m.Mass + m.Stomach; since = next = w.Time; } }

    /// <summary>From this size on the way leads out to sea, and the first few small islands are pointed at without waiting: that they are food now nobody guesses.</summary>
    public const float OutR = 25; public const int Lessons = 3; int islet = -1, eaten;
    /// <summary>Points at the next small island that fits into the jaws, until a few have been eaten. True: it does.</summary>
    public bool Outward(World w, Monster m)
    {
        /* all at once much larger or smaller (a cheat, a later world): what was pointed at belongs to the old size */ if (size > 0 && (m.R > 1.5f * size || m.R < size / 1.5f)) Reset(); size = m.R;
        if (w.Isles?.Skies is { Out: true } sky) return Named(w, m, sky); var f = w.Food; if (islet >= 0 && !f.Alive[islet]) { islet = -1; eaten++; if (On) { On = false; seconds = 0; } } if (w.Isles is not { Open: true, Skies: not { Out: true } } sea || m.R < OutR || eaten >= Lessons) { if (islet >= 0) { islet = -1; On = false; } return false; }
        /* every three seconds it looks round: what was too big a while ago may lie right here by now, and the one pointed at 20 km away */
        float best = 0; if (islet >= 0) { if (f.Size[islet] < m.MaxFood && f.Size[islet] > Seen * m.R) { if (w.Time < again && w.Time > again - 4) return On = true; best = 1.4f * Mouth(m, X, Z, f.Size[islet]); } else { islet = -1; On = false; } }
        again = w.Time + 3; int old = islet; foreach (var q in sea.Islets) { if (q.Food < 0 || !f.Alive[q.Food] || f.Size[q.Food] > 0.97f * m.MaxFood || f.Size[q.Food] < 1.2f * Seen * m.R) continue; float v = Mouth(m, q.X, q.Z, f.Size[q.Food]); if (v > best) { best = v; islet = q.Food; X = q.X; Z = q.Z; } }
        if (islet < 0) return false; if (islet != old) { What = Name(w, islet); High = null; } return On = true;
    }
    float again;
    /// <summary>Farther than this many R a lone island is no next meal: then the best place anywhere is told (Find), and that is often the town.</summary>
    public const float FarOut = 90;
    /// <summary>What an island is worth for the way there: a good mouthful; beyond that the nearer one is the better. 0: too far.</summary>
    static float Mouth(Monster m, float x, float z, float size) { float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); return d > FarOut * m.R ? 0 : MathF.Min(1, size / (0.4f * m.R)) / (d + 20 * m.R + 30); }

    int named = -1;
    /// <summary>In space: the planets one by one, each with its name, as soon as it fits into the jaws.</summary>
    bool Named(World w, Monster m, Skies sky)
    {
        if (islet >= 0) { islet = -1; On = false; } if (w.Time < look && named >= 0 && w.Food.Alive[sky.Orbs[named].Food]) return On = true; if (w.Time < look && named < 0) return false; look = w.Time + 1; int was = named; named = sky.Next(m.MaxFood); if (named < 0) { if (was >= 0) { On = false; seconds = 0; } return false; }
        int e = sky.Orbs[named].Food; X = w.Food.X[e]; Z = w.Food.Z[e]; High = w.Food.Y[e]; Size = w.Food.Size[e]; What = Skies.NameOf(sky.Orbs[named]); return On = true;
    }
    float look, beside = -1;

    /// <summary>Once a step or once a picture; it works once a second.</summary>
    public void Step(World w, Monster m)
    {
        if (w.Time < next) return; if (!m.Alive) { Reset(); next = w.Time + 1; return; }
        /* a slow picture may cover several seconds: each of them counts */
        float all = m.Mass + m.Stomach, was = all; if (next <= 0) next = w.Time; for (int i = 0; i < 2 * past.Length && next <= w.Time; i++, next++) { was = past[seconds % past.Length]; past[seconds++ % past.Length] = all; } if (next <= w.Time) next = w.Time + 1;
        if (On)
        {
            /* there, or fed on the way: the sign has done its work. Every ten seconds it looks again, the place may be empty by now */
            float dx = X - m.X, dz = Z - m.Z, near = 5 * m.R + 12; bool there = dx * dx + dz * dz < near * near;
            /* at sea it stands over one island, and stays until that is eaten: it went out five sizes before it, and whoever followed turned away. Ten seconds beside it without a bite are enough, though */
            if (most >= 0 && m.R >= 120 && w.Isles?.Skies is not { Out: true }) { if (!w.Food.Alive[most] || w.Food.Want(most) > 0.98f * m.MaxFood) there = true; else if (there) there = w.Time - (beside < 0 ? beside = w.Time : beside) > 10; else beside = -1; } if (there || all > 1.25f * had && !(beside >= 0)) { On = false; beside = -1; seconds = 0; return; }
            if (most >= 0 && m.R >= 120 && w.Isles?.Skies is not { Out: true } && w.Time - since < 60) return; /* one goal at a time: another one every ten seconds led to and fro */
            if (w.Time - since > 10) { since = w.Time; On = Find(w, m, out float x, out float z); if (On) { X = x; Z = z; What = Name(w, most); Size = 0; High = most >= 0 && w.Isles?.Skies is { Out: true } ? w.Food.Y[most] : null; } } return;
        }
        /* a small one with nothing to eat about him is told at once: 20 seconds of a growth that stands still are long for who has just begun, and he swam out to sea in them */
        if (m.R < OutR) { bare = Around(w, m).Food ? 0 : bare + 1; if (bare >= Bare) { bare = 0; if (Find(w, m, out float nx, out float nz)) { On = true; X = nx; Z = nz; What = Name(w, most); Size = 0; High = null; had = all; since = w.Time; return; } } }
        if (seconds <= past.Length || all > (1 + Slow) * was) return;
        if (Find(w, m, out float fx, out float fz)) { On = true; X = fx; Z = fz; What = Name(w, most); Size = 0; High = most >= 0 && w.Isles?.Skies is { Out: true } ? w.Food.Y[most] : null; had = all; since = w.Time; } else seconds = 0;
    }

    /// <summary>The place that feeds best for the way there: food within reach of the jaws and, for who can bite houses, the houses. False: nothing worth a walk.</summary>
    public bool Find(World w, Monster m, out float x, out float z)
    {
        x = z = 0; most = -1; cells.Clear(); var f = w.Food; float cell = MathF.Max(40, 7 * m.R), least = MathF.Max(0.1f, Growth.EatMin) * m.R;
        void Put(float px, float pz, float mass, int thing) { long k = (long)MathF.Floor(px / cell) << 32 ^ (uint)(int)MathF.Floor(pz / cell); cells.TryGetValue(k, out var c); bool top = mass > c.top; cells[k] = (c.mass + mass, c.x + (double)px * mass, c.z + (double)pz * mass, top ? mass : c.top, top ? thing : c.thing); }
        bool space = w.Isles?.Skies is { Out: true };   /* the bodies of space can be reached only from there, and there they lie above and below as well */
        for (int i = 0; i < f.Count; i++) if (f.Alive[i] && f.Want(i) < 0.97f * m.MaxFood && f.Size[i] > least && (space || f.Kind[i] != (byte)Skies.OrbFood && f.Kind[i] != (byte)Skies.EarthFood && f.Y[i] > -1.5f * m.R)) Put(f.X[i], f.Z[i], f.Mass[i], i);
        if (w.Town != null && m.R >= Breaking.BiteR) for (int i = 0; i < w.Town.Buildings.Count; i++)
            {
                var b = w.Town.Buildings[i]; if (b.H <= 0 || i >= w.Town.Here && (b.Down > 0 || w.Town.Mouthful(i, m.MaxFood))) continue; float rooms = w.Breaking != null && w.Breaking.Houses.TryGetValue(i, out var h) ? h.Count : b.W * b.D * b.H / (House.Room * House.Room * House.Room); Put(b.X, b.Z, 0.5f * rooms * Breaking.RoomMass * Breaking.Feeds, -2);   /* half: a house is work */
            }
        /* a body takes in only so much at one place, and the way costs time */
        /* on the first island what lies round the place counts too: a town of small houses feeds longer than one far block. A place that was told already is kept until another is worth half as much again, or whoever follows is sent to and fro */
        bool wide = m.R > 16 && m.R < 120; /* at sea the next place is a swim of its own, and below R 16 it made a newcomer slower (32 seeds: 93 s instead of 70 from R 8 to 16) */ float best = 0, full = 0.6f * m.Mass, floor = 0.06f * m.Mass; long told = On ? (long)MathF.Floor(X / cell) << 32 ^ (uint)(int)MathF.Floor(Z / cell) : long.MinValue; foreach (var (key, c) in cells)
        {
            if (c.mass < 0.3f * floor) continue; int kx = (int)(key >> 32), kz = (int)key; double round = !wide ? c.mass : 0; if (wide) for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) if (cells.TryGetValue((long)(kx + i) << 32 ^ (uint)(kz + j), out var o)) round += o.mass; if (round < floor) continue; float cx = (float)(c.x / c.mass), cz = (float)(c.z / c.mass), dx = cx - m.X, dz = cz - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 5 * m.R + 12) continue; float v = (wide && key == told ? 1.5f : 1) * MathF.Min(full, (float)round) / (d + 20 * m.R + 30);
            if (v > best) { best = v; x = cx; z = cz; most = c.thing; if (most >= 0 && m.R >= 120 && !space) { x = f.X[most]; z = f.Z[most]; } }
        }
        return best > 0;
    }

    static string Name(World w, int thing)
    {
        if (thing == -2) return "Houses"; if (thing < 0) return "Food"; if (w.Isles?.Skies is { } s && s.Of(thing) is >= 0 and var o) return s.Orbs[o].Kind switch { OrbKind.Rock or OrbKind.Ice or OrbKind.Comet => "Asteroids", OrbKind.Moon => "Moons", OrbKind.Planet => "Planets", OrbKind.Earth => "The Earth", OrbKind.Sun => "The Sun", OrbKind.Star or OrbKind.Giant => "Stars", OrbKind.Cluster => "Star clusters", OrbKind.Nebula or OrbKind.Remnant => "Nebulae", OrbKind.Hole => "A black hole", OrbKind.Galaxy => "Galaxies", _ => "Food" };
        var k = (FoodKind)w.Food.Kind[thing]; if (k == Isles.IsletKind || k == Isles.IsleKind) return w.Food.Size[thing] switch { < 300 => "Small islands", < 8000 => "Islands", < 200000 => "Lands", _ => "Continents" }; if (k == Isles.ShipKind) return "Ships"; if (k == Herds.Kind) return thing >= 0 && w.Food.Size[thing] > 12 ? "Shoals" : "Whales"; /* the whales of the first island are of the same kind */ if (k == Cyclone.Kind) return "Cyclones"; if (k == Isles.BlockKind || k == Isles.CityKind) return "Towns"; if (k == Isles.WoodsKind || k == FoodKind.Tree) return "Woods";
        if (Bites.Is((byte)k)) return Bites.Of((byte)k) switch { Ground.Ice => "Ice", Ground.Mountains => "Mountains", Ground.Forest => "Forests", Ground.City => "Cities", _ => "Continents" }; return k switch { FoodKind.Person => "People", FoodKind.Car or FoodKind.Truck => "Cars", FoodKind.Animal => "Animals", FoodKind.Police or FoodKind.Tank => "Army", FoodKind.Boat => "Boats", _ => "Food" };
    }

    /// <summary>What lies within a few steps, for the lessons: something to eat, and something a little too big for it.</summary>
    public static (bool Food, bool Big) Around(World w, Monster m)
    {
        Span<int> near = stackalloc int[128]; int n = w.Food.Near(m.X, m.Z, 9 * m.R + 2, near, 0.12f * m.R); bool food = false, big = false; for (int i = 0; i < n; i++) { float s = w.Food.Want(near[i]); if (s < 0.97f * m.MaxFood) food = true; else if (s < 3 * m.MaxFood) big = true; } return (food, big);
    }

    /// <summary>The nearest thing that counts and fits into the jaws.</summary>
    public static bool Nearest(World w, Monster m, Func<int, bool> wanted, out float x, out float z)
    {
        x = z = 0; var f = w.Food; float best = 1e18f; for (int i = 0; i < f.Count; i++)
        {
            if (!f.Alive[i] || f.Want(i) > 0.97f * m.MaxFood) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, d = dx * dx + dz * dz; if (d < best && wanted(f.Kind[i])) { best = d; x = f.X[i]; z = f.Z[i]; }
        }
        return best < 1e18f;
    }
}
