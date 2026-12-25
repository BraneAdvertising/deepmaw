using System; using System.Collections.Generic;
namespace Deepmaw.Core.Story;

/// <summary>What the sonar crew has to say.</summary>
public enum Sonar { Begin, Surface, Dived, Lost, Sweep, Wading, Pong, Rising, Reef, Growing, Nets }
public enum Hunting : byte { Patrol, Chase, Search }

/// <summary>
/// Chapter 7 (web: js/story_deep.js): the army's machine walks the coast and hunts the hero; the sea is the hero's. Whoever has it all under water is seen by nobody. The machine goes for what it sees, looks for it with sonar
/// where it was lost (who swims fast nearby is heard), and lies in wait there. Boats and whales are the food; one that is taken by a hero who comes up from below counts as an ambush.
/// </summary>
public sealed class Abyss : ISystem
{
    /// <summary>Kinds of boats, how many of each. They sail between Near and Wide metres off the coast, where the water is deep enough to hide.</summary>
    static readonly (string Kind, int Count)[] Fleet = { ("trawler", 7), ("yacht", 7), ("ferry", 4) }; const float Near = 320, Wide = 780;
    public const float Ashore = 0.12f, AtSea = 0.55f; /* a swimmer is nearly twice as fast since the owner's first play and finds as much more: the chapter was over in 116 s instead of 161 */
    readonly World w; readonly Monster hero; readonly ShoreLife life; readonly Rng r; public readonly Monster Proto; public readonly List<int> Boats = new(24);
    public Hunting Mood { get; private set; } public int Ambushes { get; private set; } public int Rams { get; private set; } public float PingAt { get; private set; } = -99; public (float X, float Z) Last { get; private set; } public bool Stunned => stun > 0; public int Blows { get; private set; } public int Pings { get; private set; }
    /// <summary>Difficulty: harm of a blow, and a little of its speed. Feast: what all the boats of one fleet weigh together.</summary>
    public float Harm = 1, Feast; public event Action<Sonar> Said;
    /// <summary>On land there is hardly anything for it: the big meals are out at sea.</summary>
    public bool OnLand => Dry(hero); public static bool Dry(Monster m) => m.Wade < 0.5f && !m.Air;
    /// <summary>It is after the hero now.</summary>
    public bool Hunted => Mood == Hunting.Chase; public float Distance => Far(hero); public float Far(Monster m) => MathF.Sqrt((Proto.X - m.X) * (Proto.X - m.X) + (Proto.Z - m.Z) * (Proto.Z - m.Z));
    float t, lost, search, ping = 3, orbit, sweep, stun, hitIn = 2, leapIn = 6, refill = 6, stuck, sideFor, side = 1, lx, lz, talk = 8;
    /// <summary>One who swims here: the hero, and the friend when two play. Each lies in wait, comes up and rams for itself.</summary>
    sealed class Swimmer { public Monster M; public float FromBelow, RamIn; public bool Hid, Struck; public int Was; } readonly Swimmer first, second = new();
    int Swimmers { get { if (life.Friend is not { Alive: true } f) return 1; if (second.M != f) { second.M = f; second.Was = f.Eaten; } return 2; } } Swimmer At(int i) => i == 0 ? first : second;
    /// <summary>Whom the machine is after: the nearest it sees or feels, so it has lost them only when both are hidden; of two hidden ones the nearer.</summary>
    Monster Aim()
    {
        if (Swimmers == 1) return hero; Monster best = null; float bd = 1e9f; for (int i = 0; i < 2; i++) { var m = At(i).M; float d = Far(m); if (Sees(m, d) || Feels(m, d)) { if (m.Downed > 0) d += 1e6f; if (d < bd) { bd = d; best = m; } } } return best ?? life.Nearer(Proto.X, Proto.Z);
    }
    bool Sees(Monster m, float d) => !m.Hidden && d < 300 + 4 * m.R; bool Feels(Monster m, float d) => m.Hidden && d * d + (m.Y - Proto.Y) * (m.Y - Proto.Y) < 0.64f * (Proto.R + m.R) * (Proto.R + m.R);
    /// <summary>Online, on a guest (core/Net/AbyssNet.cs): what the machine is up to; where it stands comes with the snapshot.</summary>
    internal void Tell(Hunting mood, bool stunned, float x, float z, int ambushes, int rams, int pings) { Mood = mood; stun = stunned ? 1 : 0; Last = (x, z); Ambushes = ambushes; Rams = rams; if (pings != (Pings & 255)) { Pings = pings; PingAt = w.Time; } }

    public Abyss(World world, Monster m, ShoreLife shore, uint seed, float angle, float size)
    {
        w = world; hero = m; life = shore; r = new Rng(seed ^ 0x7d33u); float a = angle + (r.Chance(0.5f) ? 0.62f : -0.62f), d = w.Island.CoastAt(a) - 14; orbit = r.Range(0, Num.Tau);
        Proto = w.Add(new Monster(Species.Ferrox, MathF.Cos(a) * d, MathF.Sin(a) * d, size, 0) { GrowthMul = 0 }); Proto.Yaw = Proto.PrevYaw = MathF.Atan2(m.X - Proto.X, m.Z - Proto.Z); lx = Proto.X; lz = Proto.Z; first = new Swimmer { M = m, Was = m.Eaten };
    }
    public void Launch() { foreach (var (k, n) in Fleet) for (int i = 0; i < n; i++) Put(k, true); }
    void Put(string kind, bool first)
    {
        for (int t = 0; t < 40; t++)
        {
            float a = r.Range(0, Num.Tau); if (first && Boats.Count < 6) a = MathF.Atan2(hero.Z, hero.X) + r.Range(-0.55f, 0.55f); /* some of them within sight of the start */ float d = w.Island.CoastAt(a) + r.Range(Near, Wide), x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; if (w.Island.HeightAt(x, z) > -50) continue;
            float hx = x - hero.X, hz = z - hero.Z; if (hx * hx + hz * hz < (first ? 90 * 90 : 260 * 260)) continue; bool room = true; foreach (int b in Boats) if (w.Food.Alive[b]) { float bx = w.Food.X[b] - x, bz = w.Food.Z[b] - z; room &= bx * bx + bz * bz > 95 * 95; } if (!room) continue;
            int k = Shore.IndexOf(kind), f = life.Put(k, x, 0, z, r.Range(0, Num.Tau), 1, Habit.Sail, r.Range(40, 90)); int all = 0; float share = 0; foreach (var (q, n) in Fleet) { all += n; share += n * Weight(q); } w.Food.Mass[f] = Feast * Weight(kind) / share / (Growth.EarlyBonus(hero.R) * Growth.LateBonus(hero.R));   /* what is meant here is what it becomes */ Boats.Add(f); return;
        }
    }
    static float Weight(string k) => k switch { "ferry" => 2, "trawler" => 1.2f, _ => 0.8f };
    static string Kind(int foodKind) => Shore.Of(foodKind).Name;
    /// <summary>The nearest boat, away from the machine if that is possible.</summary>
    public int Prey(float x, float z, bool wary)
    {
        int best = -1; float bs = 1e9f; var F = w.Food; foreach (int f in Boats) { if (!F.Alive[f]) continue; float dx = F.X[f] - x, dz = F.Z[f] - z, d = MathF.Sqrt(dx * dx + dz * dz); if (wary) { float px = F.X[f] - Proto.X, pz = F.Z[f] - Proto.Z, p = MathF.Sqrt(px * px + pz * pz); if (p < 220) d += 2 * (220 - p); } if (d < bs) { bs = d; best = f; } } return best;
    }

    public void Step(World _, float dt)
    {
        Proto.In = default; int all = Swimmers; if (life.Safe) { for (int i = 0; i < all; i++) At(i).Was = At(i).M.Eaten; return; } if (t == 0) Said?.Invoke(Sonar.Begin); t += dt;
        Proto.Haul = 0; for (int i = 0; i < all; i++) { var s = At(i); s.M.Haul = 0; s.M.GrowthMul = Dry(s.M) ? Ashore : AtSea; } for (int i = 0; i < all; i++) Ambush(At(i), dt); for (int i = 0; i < all; i++) Ram(At(i), dt);
        if ((refill -= dt) <= 0) { refill = 5; Boats.RemoveAll(f => !w.Food.Alive[f]); foreach (var (k, n) in Fleet) { int have = 0; foreach (int f in Boats) if (Kind(w.Food.Kind[f]) == k) have++; if (have < n) { Put(k, false); break; } } }
        if ((talk -= dt) <= 0) { talk = 21; Said?.Invoke(MathF.Max(hero.R, all > 1 ? second.M.R : 0) > 27 ? Sonar.Growing : Mood == Hunting.Search ? Sonar.Reef : Proto.Wade > 0.3f ? Sonar.Wading : Sonar.Sweep); }
        Hunt(dt);
    }
    /// <summary>It lay hidden a moment ago and has something in its mouth now: that came from below, however far it jumped.</summary>
    void Ambush(Swimmer me, float dt)
    {
        var hero = me.M; me.FromBelow = hero.Hidden ? 2.6f : me.FromBelow - dt; if (hero.Hidden || hero.Burst <= 0 && !hero.Air && hero.Sunk <= 0) me.Struck = false; int n = 0; if (hero.Eaten != me.Was) { me.Was = hero.Eaten; foreach (int f in Boats) if (!w.Food.Alive[f]) n++; foreach (var a in w.Life?.All ?? none) if (a.Food >= 0 && a.Size > 1.4f && !w.Food.Alive[a.Food] && !eaten.Contains(a.Food)) { eaten.Add(a.Food); n++; } Boats.RemoveAll(f => !w.Food.Alive[f]); }
        if (n > 0 && me.FromBelow > 0 && !me.Struck) { me.Struck = true; Ambushes++; if (Mood != Hunting.Chase) { /* the crew ashore tells it where a boat has gone */ Last = (hero.X, hero.Z); Mood = Hunting.Search; search = 22; ping = 2; } Said?.Invoke(Ambushes % 2 == 1 ? Sonar.Rising : Sonar.Nets); }
    }
    static readonly List<SeaLife.Animal> none = new(); readonly HashSet<int> eaten = new();
    /// <summary>Up from the deep into the machine: it stands dazed for a while.</summary>
    void Ram(Swimmer me, float dt)
    {
        var hero = me.M; me.RamIn -= dt; if (me == first) stun -= dt; if (me.RamIn > 0 || me.FromBelow <= 0 || hero.Burst <= 0.2f || Proto.Depth < 0.25f * Proto.R) return; float dx = Proto.X - hero.X, dz = Proto.Z - hero.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (d > 0.95f * (hero.R + Proto.R)) return;
        me.RamIn = 8; stun = 5; Rams++; Proto.KnockX += dx / d * 1.6f * Proto.R; Proto.KnockZ += dz / d * 1.6f * Proto.R; hitIn = 3; w.Emit(EventKind.Blow, Proto.X - dx / d * 0.6f * Proto.R, Proto.ChestY, Proto.Z - dz / d * 0.6f * Proto.R, hero.R, hero.Id, Proto.Id);
    }

    // ------------------------------------------------------------------ the machine
    void Hunt(float dt)
    {
        var hero = Aim(); float dx = hero.X - Proto.X, dz = hero.Z - Proto.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, R = Proto.R; hitIn -= dt; leapIn -= dt; if (stun > 0) return;
        bool sees = Sees(hero, d), feels = Feels(hero, d);   /* through that much water it feels nothing */
        for (int i = 0, all = Swimmers; i < all; i++) { var s = At(i); if (s.M.Hidden != s.Hid) { s.Hid = s.M.Hidden; if (Far(s.M) < 500) Said?.Invoke(s.Hid ? Sonar.Dived : Sonar.Surface); } }
        if (t < 5) { sees = false; } /* a few seconds to look around */
        if (sees || feels) { if (Mood != Hunting.Chase) { Mood = Hunting.Chase; w.Emit(EventKind.Siren, Proto.X, Proto.ChestY, Proto.Z, R, Proto.Id, hero.Id); } Last = (hero.X, hero.Z); lost = 0; }
        else if (Mood == Hunting.Chase && (lost += dt) > 0.9f) { Mood = Hunting.Search; search = 18; ping = 1.5f; Said?.Invoke(Sonar.Lost); }
        /* in the water it is a little slower than the hero, on land faster: who stays ashore is caught */
        float wet = Num.Clamp01(Proto.Wade), /* in the water against the hero's own pace there, swimmers are faster than they were */ pace = Num.Lerp(1.12f, (0.96f + 0.08f * Harm) * hero.Wet / 0.79f, wet) * Growth.Speed(hero.R); void Go(float x, float z, float k) { float gx = x - Proto.X, gz = z - Proto.Z, g = MathF.Sqrt(gx * gx + gz * gz) + 1e-3f; Proto.In.MoveX = gx / g; Proto.In.MoveZ = gz / g; Proto.SpeedMul = k * pace / Growth.Speed(R) / (wet > 0 ? Proto.Wet : 1); }
        if (Mood == Hunting.Chase)
        {
            float lead = Math.Clamp(d / 60, 0, 1.2f), reach = 0.82f * (R + hero.R); if (hero.Downed > 0) { hitIn = MathF.Max(hitIn, 4.5f); if (d > 1.5f * reach) return; Go(Proto.X - dx, Proto.Z - dz, 0.5f); return; }   /* it lets a beaten one get up again */
            if (d > 0.8f * reach) Go(hero.X + hero.Vx * lead, hero.Z + hero.Vz * lead, 1);
            if (hero.Hidden && d < 2.4f * R && Proto.Depth > 1.5f * R) Proto.In.Down = true;   /* found by the sonar: down after it */
            if (d < reach && hitIn <= 0 && MathF.Abs(hero.Y - Proto.Y) < (hero.Hidden ? 0.75f : 1.6f) * R) { hitIn = 2.7f; Blows++; hero.KnockX += dx / d * 26; hero.KnockZ += dz / d * 26; w.Emit(EventKind.Blow, hero.X, hero.ChestY, hero.Z, R, Proto.Id, hero.Id); life.Wound(0.34f * Harm, dx / d, dz / d, 0, -1, 0, hero == life.Friend ? 1 : 0); }
            else if (leapIn <= 0 && d < 3.4f * R && d > 1.2f * R && Proto.Wade > 0.8f && hero.Wade > 0.8f && !hero.Hidden) { leapIn = 9; Proto.In.Jump = true; Proto.KnockX += dx / d * 1.5f * R; Proto.KnockZ += dz / d * 1.5f * R; hitIn = MathF.Max(hitIn, 0.5f); }   /* out of the water at a swimmer within reach */
        }
        else if (Mood == Hunting.Search)
        {
            search -= dt; float ex = Last.X - Proto.X, ez = Last.Z - Proto.Z; if (ex * ex + ez * ez > 2.6f * R * R) Go(Last.X, Last.Z, 1); else { orbit += 0.25f * dt; Go(Last.X + MathF.Cos(orbit) * 2.4f * R, Last.Z + MathF.Sin(orbit) * 2.4f * R, 0.55f); }
            if (Proto.Depth > 1.6f * R) Proto.In.Down = true;   /* where it is deep it lies under the surface */
            if ((ping -= dt) <= 0) { ping = 4; PingAt = w.Time; Pings++; bool near = false, loud = false; for (int i = 0, all = Swimmers; i < all && !loud; i++) { var m = At(i).M; if (!(Far(m) < 5.5f * R)) continue; near = true; if (MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz) > 0.4f * Growth.Speed(m.R)) { loud = true; Last = (m.X, m.Z); Mood = Hunting.Chase; lost = -2.5f; } } if (near && !loud) Said?.Invoke(Sonar.Pong); }
            if (search <= 0) Mood = Hunting.Patrol;
        }
        else
        {
            sweep += 0.05f * dt; float at = MathF.Atan2(Proto.Z, Proto.X), to = MathF.Atan2(hero.Z, hero.X) + 0.7f * MathF.Sin(sweep), step = Math.Clamp(Num.AngDiff(at, to), -0.3f, 0.3f), c = w.Island.CoastAt(at + step) - (Proto.Depth > 0.5f * R ? 40 : 6); Go(MathF.Cos(at + step) * c, MathF.Sin(at + step) * c, MathF.Abs(step) < 0.02f && Proto.Depth < 0.5f * R ? 0.25f : 0.8f);
        }
        /* something big in the way: sideways for a moment */
        if ((stuck += dt) > 2) { stuck = 0; float mx = Proto.X - lx, mz = Proto.Z - lz; lx = Proto.X; lz = Proto.Z; if (mx * mx + mz * mz < 0.09f * R * R && MathF.Abs(Proto.In.MoveX) + MathF.Abs(Proto.In.MoveZ) > 0.3f && d > R + hero.R) { sideFor = 1.2f; side = -side; } }
        if ((sideFor -= dt) > 0) { float q = MathF.Atan2(Proto.In.MoveX, Proto.In.MoveZ) + 1.2f * side; Proto.In.MoveX = MathF.Sin(q); Proto.In.MoveZ = MathF.Cos(q); }
    }
    /// <summary>From a checkpoint.</summary>
    public void Restore(int ambushes, int rams) { Ambushes = ambushes; Rams = rams; }
}
