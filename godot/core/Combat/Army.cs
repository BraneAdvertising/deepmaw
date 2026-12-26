using System;
using Deepmaw.Core.Modes;

namespace Deepmaw.Core.Combat;

public enum Unit : byte { Patrol, Tank, Launcher, Eye, Gunship, Jet }

/// <summary>One vehicle. Pictures only read it.</summary>
public sealed class Vehicle
{
    public bool Live; public Unit Kind; public float X, Y, Z, PrevX, PrevY, PrevZ, Yaw, Roll, Speed, Age;
    /// <summary>The gun: its yaw against the hull, its pitch, and 1 at the shot, down to 0 in about a second.</summary>
    public float Turret, Gun, Recoil;
    /// <summary>Seconds since it was shot down, -1: it flies.</summary>
    public float Falling = -1;
    /// <summary>Its place in World.Food (what stands on the ground can be eaten), or -1.</summary>
    public int Food = -1;
    /// <summary>The monster it answers to, or -1.</summary>
    public int Target = -1;
    public bool Flies => Kind >= Unit.Eye;
    internal float Delay, Reload, Look, Climb, Orbit, Turn, Vy, Heat; internal int I, J, ToI, ToJ, FromI, FromJ, Killer; internal bool Sees;
}
/// <summary>A shell or a rocket on its way.</summary>
public struct Shell { public bool Live, Rocket; public float X, Y, Z, PrevX, PrevY, PrevZ, Vx, Vy, Vz, Left; public int Target, By; }

/// <summary>The crossings of a town, as rows and columns: where vehicles drive.</summary>
public sealed class Streets
{
    readonly float[] xs, zs; readonly Func<float, float, bool> open;
    public Streets(float[] xs, float[] zs, Func<float, float, bool> open) { this.xs = xs; this.zs = zs; this.open = open; }
    /// <summary>The grid of the stand-in city (World/Scatter.cs): a crossing every 64 m.</summary>
    public static Streets Grid(World w)
    {
        int half = (int)(w.Island.R0 * 1.3f / Scatter.Block) + 1; var a = new float[2 * half + 1]; for (int i = 0; i < a.Length; i++) a[i] = (i - half) * Scatter.Block;
        return new Streets(a, a, (x, z) => w.Island.Inland(x, z) > 34);
    }
    /// <summary>The town's streets with the boulevard in the middle (core/City/Town.cs).</summary>
    public static Streets Of(Town t)
    {
        const float half = Town.Street / 2; var a = new float[Town.Cols + 1]; for (int c = 0; c < Town.Cols; c++) a[c < Town.HalfCols ? c : c + 1] = c < Town.HalfCols ? Town.ColX(c) - half : Town.ColX(c) + Town.BlockW + half;
        var b = new float[Town.Rows + 1]; for (int r = 0; r <= Town.Rows; r++) b[r] = Town.RowZ(r) - half; return new Streets(a, b, t.Paved);
    }
    public int Columns => xs.Length; public int Rows => zs.Length; public float X(int i) => xs[i]; public float Z(int j) => zs[j];
    public bool Open(int i, int j) => i >= 0 && j >= 0 && i < xs.Length && j < zs.Length && open(xs[i], zs[j]);
}

/// <summary>
/// What the city sends against a monster (web: updateMilitary in js/game.js, tank, heli and jet in js/reactions.js, siegeStep in js/social.js).
/// The bigger the monster, the more comes: patrols from R 2.4, an unarmed helicopter from 3.3, tanks from 5.7, launchers from 6, gunships from 7, jets from 10. They answer to every monster alike, hero or rival.
/// Whoever they do not see they do not shoot, and a house stops a shell. They weaken; only a monster can fell a monster.
/// </summary>
public sealed partial class Army : ISystem
{
    public const float Cordon = 2.4f, EyeAt = 3.3f, Hostile = 5.7f, Rockets = 6, Gunships = 7, Jets = 10;
    /// <summary>Health a hit takes, less for a big one (Armour times R). Never below Spare: the army alone does not fell anybody.</summary>
    public const float ShellHealth = 0.035f, RocketHealth = 0.06f, Armour = 0.02f, Spare = 0.08f;
    public const float ShellSpeed = 90, RocketSpeed = 62, ShellBlast = 3.2f, RocketBlast = 4.5f;
    /// <summary>A shell stays the same size while its target grows: from Giant on it does less and less, and takes no more flesh than from a body of that size.</summary>
    public const float Giant = 14; public static float Hide(float r) => (1 + Armour * r) * (r > Giant ? MathF.Pow(r / Giant, 1.5f) : 1);
    /// <summary>Metres off the coast from which on a swimmer is left alone.</summary>
    public const float Offshore = 250;
    const float Think = 3.5f, Rush = 14, Refill = 9;

    public readonly Vehicle[] Units = new Vehicle[32]; public readonly Shell[] Shots = new Shell[64];
    /// <summary>The first tank has been called.</summary>
    public bool Called { get; private set; }
    public int Fired, Struck, Lost;
    readonly World w; readonly Brawl brawl; ICover cover; /// <summary>Other walls than those of the town alone.</summary>
    public void Within(ICover walls) => cover = walls; /// <summary>How much of its harm a shell does here (the story: less, there are soldiers as well).</summary>
    public float Might = 1; /// <summary>A monster of the army's own (Hangar 9): nobody shoots at it.</summary>
    public Monster Friend;
    readonly Streets streets; readonly Rng r; readonly int[] have = new int[6], want = new int[6];
    float think = 3, called, refill; bool over;
    /// <summary>Shells that ended in this step without hitting a monster, for the houses.</summary>
    public int Burst { get; private set; } readonly Burst[] bursts = new Burst[16]; public ref readonly Burst BurstAt(int i) => ref bursts[i];

    public Army(World world, Brawl fights, ICover houses = null, Streets roads = null)
    {
        w = world; brawl = fights; cover = houses; streets = roads ?? (houses is Town t ? Streets.Of(t) : Streets.Grid(world)); r = new Rng((world.Setup?.Seed ?? 1) ^ 0xa51u); for (int i = 0; i < Units.Length; i++) Units[i] = new Vehicle(); rs = new Rng((world.Setup?.Seed ?? 1) ^ 0x501d); for (int i = 0; i < Soldiers.Length; i++) Soldiers[i] = new Soldier();
    }

    /// <summary>A flyer has no place in World.Food; as a meal it goes by this number.</summary>
    public static int EatenFlyer(int id) => -2 - id;
    public static float SizeOf(Unit k) => k switch { Unit.Patrol => 1.7f, Unit.Tank or Unit.Launcher => 2.8f, Unit.Jet => 3.6f, _ => 3.2f };
    static float Pace(Unit k) => k switch { Unit.Patrol => 14, Unit.Tank => 14, Unit.Launcher => 12, Unit.Jet => 110, _ => 26 };
    /// <summary>How far the guns of a tank or launcher reach for a monster of this size.</summary>
    public static float Range(float monster) => 110 + 8 * monster;

    public void Step(World _, float dt)
    {
        Burst = 0; if (w.Isles is { HomeThere: false }) /* its island is swallowed: nobody is left to come, and looking for a giant's feet cost 30 ms a step */ { if (!over) { over = true; foreach (var v in Units) v.Live = false; for (int i = 0; i < Shots.Length; i++) Shots[i].Live = false; foreach (var s in Soldiers) s.Live = false; } return; } Patience(dt); if ((think -= dt) <= 0) { think = Called && w.Time - called < Rush ? 0.8f : Think; Muster(); }
        for (int i = 0; i < Units.Length; i++) if (Units[i].Live) Drive(i, Units[i], dt);
        for (int i = 0; i < Shots.Length; i++) if (Shots[i].Live) Fly(ref Shots[i], dt);
        StepSoldiers(dt);
    }
    /// <summary>The first island has been swallowed whole: nothing drives there any more, only jets and gunships still come.</summary>
    bool NoHome => w.Island.Beyond is { HomeThere: false };

    // ---------------------------------------------------------------- a nuisance for giants, no more
    /// <summary>What the whole army may take from one monster in a minute, as a share of its health: a quarter from R 20 on, more for smaller ones, no limit up to Giant.</summary>
    public static float PerMinute(float r) => r <= Giant ? float.PositiveInfinity : 0.25f + 2 * (1 - Num.Smooth(Giant, 20, r));
    /// <summary>Seconds two giants fight before the army leaves them to it.</summary>
    public const float LeaveAfter = 30;
    readonly float[] left = new float[64], duel = new float[64];
    void Patience(float dt)
    {
        foreach (var m in w.Monsters)
        {
            int i = m.Id & 63; float may = PerMinute(m.R); left[i] = float.IsInfinity(may) ? 1 : MathF.Min(0.06f, left[i] + may / 60 * dt);
            bool fights = false; if (m.R > Giant && brawl[m.Id] is { } a) foreach (var o in w.Monsters) if (o != m && o.Alive && o.R > Giant && Dist(o, m.X, m.Z) < 14 * MathF.Max(m.R, o.R) && brawl[o.Id] is { } b) fights |= a.Foe == o.Id || b.Foe == m.Id || a.HurtBy == o.Id && w.Time - a.HurtAt < 6 || b.HurtBy == m.Id && w.Time - b.HurtAt < 6;
            duel[i] = fights ? MathF.Min(LeaveAfter + 15, duel[i] + dt) : MathF.Max(0, duel[i] - dt);
        }
    }
    /// <summary>Two giants at each other: the army has seen enough and looks on.</summary>
    public bool LooksOn(int id) => duel[id & 63] > LeaveAfter;
    void Harm(Monster m, float health, float mass, float dx, float dz) { int i = m.Id & 63; float h = MathF.Min(health / Hide(m.R), left[i]); left[i] -= h; if (h > 0 || mass > 0) brawl.Shelled(m.Id, h, mass / Hide(m.R), dx, dz); }

    // ---------------------------------------------------------------- how many
    void Muster()
    {
        float most = 0; Monster biggest = null; foreach (var m in w.Monsters) if (m.Alive && m != Friend && m.R > most) { most = m.R; biggest = m; }
        Array.Clear(have); foreach (var v in Units) if (v.Live) have[(int)v.Kind]++; if (biggest == null || most < Cordon || w.Island.Beyond is { HomeThere: true } && w.Island.Inland(biggest.X, biggest.Z) < -6 * Offshore) return; /* far out among the isles nobody follows */ bool war = most > Hostile;
        want[(int)Unit.Patrol] = Math.Min(6, 1 + (int)(most * 0.4f)); want[(int)Unit.Eye] = most >= EyeAt && most < Gunships ? 1 : 0;
        want[(int)Unit.Tank] = war ? Math.Min(9, (int)(most / 2.2f)) + (most < Gunships ? 1 : 0) : 0; want[(int)Unit.Launcher] = most >= Rockets ? Math.Min(4, (int)(most / 6)) : 0;
        want[(int)Unit.Gunship] = most >= Gunships ? Math.Min(5, (int)(most / 5)) : 0; want[(int)Unit.Jet] = most >= Jets ? Math.Min(3, (int)(most / 12) + 1) : 0;
        if (war && !Called) { Called = true; called = w.Time; think = 0.6f; w.Emit(EventKind.Siren, biggest.X, biggest.Y, biggest.Z, biggest.R, -1, biggest.Id); }
        if (NoHome) want[(int)Unit.Patrol] = want[(int)Unit.Tank] = want[(int)Unit.Launcher] = 0; if (w.Time < refill) return;
        for (int k = 0; k < 6; k++) if (have[k] < want[k] && Send((Unit)k, biggest) && w.Time - called > Rush) { refill = w.Time + (k == 0 ? 2 : Refill * 0.5f); return; }
    }
    bool Send(Unit k, Monster m)
    {
        Vehicle v = null; foreach (var q in Units) if (!q.Live) { v = q; break; } if (v == null) return false; float x = 0, z = 0; int i = 0, j = 0; bool found = false;
        if (k >= Unit.Eye) { float a = r.Range(0, Num.Tau), d = k == Unit.Jet ? 900 : k == Unit.Eye ? 190 + 9 * m.R : 150 + 8 * m.R; x = m.X + MathF.Cos(a) * d; z = m.Z + MathF.Sin(a) * d; }
        else
        {
            float lo = (k == Unit.Patrol ? 60 : 120) + 6 * m.R, hi = lo + 200 + 8 * m.R;
            for (int t = 0; t < 40 && !found; t++) { i = r.Int(streets.Columns); j = r.Int(streets.Rows); if (!streets.Open(i, j)) continue; x = streets.X(i); z = streets.Z(j); float d = Dist(m, x, z); found = d > lo && d < hi; }
            if (!found) return false;
        }
        float ground = MathF.Max(0, w.Island.HeightAt(x, z)); v.Live = true; v.Kind = k; v.X = v.PrevX = x; v.Z = v.PrevZ = z; v.Y = v.PrevY = k switch { Unit.Jet => ground + 60 + 3 * m.R, Unit.Eye => ground + 45 + 2 * m.R, Unit.Gunship => ground + 0.3f, _ => ground };
        v.Yaw = MathF.Atan2(m.X - x, m.Z - z); v.Roll = v.Speed = v.Age = v.Turret = v.Gun = v.Recoil = v.Climb = v.Vy = v.Heat = 0; v.Falling = -1; v.Target = v.Killer = -1; v.Sees = false; v.Look = r.Range(0, 0.25f); v.Delay = r.Range(2.2f, 5.4f); v.Reload = r.Range(0.6f, 1.6f); v.Orbit = MathF.Atan2(z - m.Z, x - m.X); v.Turn = r.Chance(0.5f) ? 1 : -1; if (k == Unit.Gunship && w.Island.HeightAt(x, z) < 0.5f) { v.Y = v.PrevY = 45 + 2 * m.R; v.Age = 3; }   /* over the sea it comes flying: nothing takes off from open water */
        v.I = v.ToI = v.FromI = i; v.J = v.ToJ = v.FromJ = j; v.Food = v.Flies ? -1 : w.Food.Add(k == Unit.Patrol ? FoodKind.Police : FoodKind.Tank, x, v.Y, z, v.Yaw, SizeOf(k), 0.6f); return true;
    }
    static float Dist(Monster m, float x, float z) => MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z));
    /// <summary>How many armed vehicles see this monster and answer to it: enough of them, and somebody hurt had better leave.</summary>
    public int After(int id) { int n = 0; foreach (var v in Units) if (v.Live && v.Falling < 0 && v.Target == id && v.Sees && v.Kind is not (Unit.Patrol or Unit.Eye)) n++; return n; }
    /// <summary>The monster that matters most to a vehicle: near, and big counts as near.</summary>
    Monster Threat(Vehicle v)
    {
        float least = v.Kind == Unit.Patrol ? Cordon : v.Kind == Unit.Eye ? EyeAt : Hostile, best = 1e9f; Monster b = null; foreach (var m in w.Monsters) { if (!m.Alive || m == Friend || m.R < least || m.Wade > 0.85f && w.Island.Inland(m.X, m.Z) < -Offshore || m.Unseen(v.X, v.Z, 20) || LooksOn(m.Id)) continue; float d = Dist(m, v.X, v.Z) - 6 * m.R; if (d < best) { best = d; b = m; } } return b;
    }

    // ---------------------------------------------------------------- one vehicle, one step
    void Drive(int id, Vehicle v, float dt)
    {
        v.PrevX = v.X; v.PrevY = v.Y; v.PrevZ = v.Z; v.Age += dt; v.Recoil = MathF.Max(0, v.Recoil - dt / 1.1f); if (v.Falling >= 0) { Sink(id, v, dt); return; }
        if (v.Food >= 0 && !w.Food.Alive[v.Food]) { v.Live = false; Lost++; return; }   // eaten or trodden flat: the monster has told of it already
        if (Wounded(id, v, dt)) return; var m = Threat(v); int was = v.Target; v.Target = m?.Id ?? -1; if (m == null) v.Sees = false; else if (was < 0) v.Delay = v.Age < 1 ? v.Delay : r.Range(1, 3); v.Delay -= dt; v.Reload -= dt; if (m != null && Grips(m)) v.Reload = MathF.Max(v.Reload, 0.6f);
        if (m != null && (v.Look -= dt) <= 0) { v.Look = 0.25f; float eye = v.Y + (v.Flies ? 1 : 2.2f); v.Sees = cover == null || !cover.Blocks(v.X, eye, v.Z, m.X, m.ChestY, m.Z) || !cover.Blocks(v.X, eye, v.Z, m.X, m.Y + 2 * m.R, m.Z); }
        if (v.Kind == Unit.Jet) Jet(id, v, m, dt); else if (v.Flies) Hover(id, v, m, dt); else Roll(id, v, m, dt);
    }
    void Roll(int id, Vehicle v, Monster m, float dt)
    {
        float d = m == null ? 1e9f : Dist(m, v.X, v.Z); bool gun = v.Kind != Unit.Patrol, near = m != null && (gun ? d < Range(m.R) && v.Sees : d < 25 + 4 * m.R), aim = gun && near;
        if (gun)   /* the hull stands, the turret turns; nobody to aim at: back to the travelling position */
        {
            bool rocket = v.Kind == Unit.Launcher; float turn = aim ? Num.AngDiff(v.Yaw, MathF.Atan2(m.X - v.X, m.Z - v.Z)) : 0, up = !aim ? 0 : rocket ? 0.72f : Math.Clamp(MathF.Atan2(m.ChestY - v.Y - 1.9f, MathF.Max(1, d)), -0.1f, 0.62f), rate = (rocket ? 0.6f : 0.85f) * dt, off = Num.AngDiff(v.Turret, turn);
            v.Turret += Math.Clamp(off, -rate, rate); v.Gun += Math.Clamp(up - v.Gun, -0.45f * dt, 0.45f * dt); if (aim && v.Delay <= 0 && v.Reload <= 0 && MathF.Abs(off) < 0.05f && MathF.Abs(up - v.Gun) < 0.06f) { v.Reload = r.Range(3, 4.5f) * (rocket ? 1.65f : 1); Fire(id, v, m, rocket); }
        }
        float go = near ? 0 : Pace(v.Kind) * (m != null ? 1.3f : 0.7f); v.Speed += Math.Clamp(go - v.Speed, -14 * dt, 6 * dt); if (v.Speed < 0.05f) return;
        float tx = streets.X(v.ToI), tz = streets.Z(v.ToJ), dx = tx - v.X, dz = tz - v.Z, l = MathF.Sqrt(dx * dx + dz * dz); if (l < 1 + v.Speed * dt) { Turn(v, m); return; }
        float to = Num.AngDiff(v.Yaw, MathF.Atan2(dx, dz)); v.Yaw += Math.Clamp(to, -1.8f * dt, 1.8f * dt); float s = v.Speed * dt * (MathF.Abs(to) > 0.4f ? 0.25f : 1); v.X += dx / l * s; v.Z += dz / l * s; v.Y = MathF.Max(0, w.Island.HeightAt(v.X, v.Z)); w.Food.Move(v.Food, v.X, v.Y, v.Z, v.Yaw);
    }
    /// <summary>At a crossing: mostly the street that leads to the monster, now and then another one, back only when there is no other.</summary>
    void Turn(Vehicle v, Monster m)
    {
        int oi = v.FromI, oj = v.FromJ, i = v.ToI, j = v.ToJ, bi = oi, bj = oj; v.FromI = i; v.FromJ = j; float best = 1e18f; bool any = r.Chance(m == null ? 1 : 0.15f);
        for (int k = 0; k < 4; k++) { int a = i + (k == 0 ? 1 : k == 1 ? -1 : 0), b = j + (k == 2 ? 1 : k == 3 ? -1 : 0); if (!streets.Open(a, b) || a == oi && b == oj) continue; float s = any ? r.Next() : Dist(m, streets.X(a), streets.Z(b)); if (s < best) { best = s; bi = a; bj = b; } }
        v.ToI = bi; v.ToJ = bj;
    }
    void Hover(int id, Vehicle v, Monster m, float dt)
    {
        if (v.Kind == Unit.Gunship && v.Age < 3) return;   /* the rotor gathers speed on the ground: the take-off is seen */
        bool armed = v.Kind == Unit.Gunship; float x = v.X, z = v.Z, alt = 40;
        if (m != null) { v.Orbit += 0.35f * v.Turn * dt; float rad = (armed ? 35 : 30) + (armed ? 4 : 3.2f) * m.R; x = m.X + MathF.Cos(v.Orbit) * rad; z = m.Z + MathF.Sin(v.Orbit) * rad; alt = armed ? 12 + 2 * m.R : 19 + 2.6f * m.R; if (!v.Sees) alt += 9; }
        float dx = x - v.X, dz = z - v.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; v.Speed = Num.Damp(v.Speed, m == null ? 0 : MathF.Min(Pace(v.Kind), 0.8f * d + 2), 2, dt); dx /= d; dz /= d;
        if (cover != null && v.Climb <= 0) for (float s = 0; s <= 24; s += 8) if (cover.Solid(v.X + dx * s, v.Y + 1.5f, v.Z + dz * s)) { if (cover.Solid(v.X + dx * 16, v.Y + 24, v.Z + dz * 16)) v.Turn = -v.Turn; v.Climb = 2.2f; break; }   /* it does not fly through houses */
        v.X += dx * v.Speed * dt; v.Z += dz * v.Speed * dt; if (v.Climb > 0) { v.Climb -= dt; v.Y += 11 * dt; } else v.Y = Num.Damp(v.Y, MathF.Max(0, w.Island.HeightAt(v.X, v.Z)) + alt, 0.8f, dt);
        if (m == null) return; v.Yaw += Num.AngDiff(v.Yaw, MathF.Atan2(m.X - v.X, m.Z - v.Z)) * (1 - MathF.Exp(-2 * dt)); v.Roll = 0.06f * MathF.Sin(w.Time + id) + 0.1f * v.Turn * Num.Clamp01(v.Speed / 20);
        if (armed && v.Delay <= 0 && v.Reload <= 0 && v.Sees && Dist(m, v.X, v.Z) < 3 * (35 + 4 * m.R)) { v.Reload = r.Range(4, 6); Fire(id, v, m, true); }
    }
    void Jet(int id, Vehicle v, Monster m, float dt)
    {
        v.Speed = Pace(Unit.Jet); v.X += MathF.Sin(v.Yaw) * v.Speed * dt; v.Z += MathF.Cos(v.Yaw) * v.Speed * dt; if (m != null && v.Delay <= 0 && v.Reload <= 0 && v.Sees && Dist(m, v.X, v.Z) < 500 && MathF.Cos(Num.AngDiff(v.Yaw, MathF.Atan2(m.X - v.X, m.Z - v.Z))) > 0.5f /* only ahead: once past, its rocket went back through itself */) { v.Reload = 5; Fire(id, v, m, true); }
        if (v.Age > 22) v.Live = false;   // gone over the sea; the next one comes from somewhere else
    }

    // ---------------------------------------------------------------- shots
    /// <summary>In a duel the army looks on while the two are at each other: its shells burst on them in the same moment as the blows, and nobody saw any more what had struck whom.</summary>
    bool Grips(Monster m)
    {
        if (!brawl.Duel || !brawl.Open) return false; foreach (var o in w.Monsters) if (o != m && o.Alive && (o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z) < 6.25f * (o.R + m.R) * (o.R + m.R)) return true; return false;
    }
    void Fire(int id, Vehicle v, Monster m, bool rocket)
    {
        int k = Array.FindIndex(Shots, static s => !s.Live); if (k < 0) return; float a = v.Yaw + v.Turret, up = v.Gun, far = v.Kind == Unit.Tank ? 4.8f : v.Kind == Unit.Launcher ? 3 : 0.8f; ref var q = ref Shots[k]; float s = MathF.Sin(a), c = MathF.Cos(a);
        q = new Shell { Live = true, Rocket = rocket, Target = m.Id, By = id, Left = 7, X = v.X + s * far * MathF.Cos(up), Y = v.Y + (v.Flies ? 1.2f : 2) + far * MathF.Sin(up), Z = v.Z + c * far * MathF.Cos(up) }; q.PrevX = q.X; q.PrevY = q.Y; q.PrevZ = q.Z;
        float dx = m.X + 0.3f * m.Vx - q.X, dy = m.ChestY - q.Y, dz = m.Z + 0.3f * m.Vz - q.Z, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-3f, speed = rocket ? RocketSpeed : ShellSpeed; q.Vx = dx / d * speed; q.Vy = dy / d * speed + (rocket ? 12 : 0); q.Vz = dz / d * speed;
        v.Recoil = 1; Fired++; w.Emit(EventKind.Shot, q.X, q.Y, q.Z, rocket ? 1.3f : 1, id, m.Id);
    }
    /// <summary>A rocket from somebody who is no vehicle (the story's soldiers with a launcher).</summary>
    public void Launch(float x, float y, float z, Monster m)
    {
        int k = Array.FindIndex(Shots, static s => !s.Live); if (k < 0) return; float dx = m.X - x, dy = m.ChestY - y, dz = m.Z - z, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-3f;
        Shots[k] = new Shell { Live = true, Rocket = true, Target = m.Id, By = -1, Left = 7, X = x, Y = y, Z = z, PrevX = x, PrevY = y, PrevZ = z, Vx = dx / d * RocketSpeed, Vy = dy / d * RocketSpeed + 6, Vz = dz / d * RocketSpeed }; Fired++; w.Emit(EventKind.Shot, x, y, z, 1.3f, -1, m.Id);
    }
    void Fly(ref Shell q, float dt)
    {
        q.PrevX = q.X; q.PrevY = q.Y; q.PrevZ = q.Z; q.Left -= dt; var t = w.Monsters[q.Target];
        if (q.Rocket && t.Alive) { float dx = t.X - q.X, dy = t.ChestY - q.Y, dz = t.Z - q.Z, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-3f, k = MathF.Min(1, 2.6f * dt); q.Vx += (dx / d * RocketSpeed - q.Vx) * k; q.Vy += (dy / d * RocketSpeed - q.Vy) * k; q.Vz += (dz / d * RocketSpeed - q.Vz) * k; }
        q.X += q.Vx * dt; q.Y += q.Vy * dt; q.Z += q.Vz * dt;
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || m == Friend) continue; float dx = m.X - q.X, dz = m.Z - q.Z, reach = 0.62f * m.R + 1; if (dx * dx + dz * dz > reach * reach || q.Y < m.Y - 1 || q.Y > m.Y + Growth.ModelHeight * m.R + 1) continue;
            float d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; Struck++; Harm(m, Might * (q.Rocket ? RocketHealth : ShellHealth), Might * ((q.Rocket ? 0.008f : 0.005f) * MathF.Min(m.Mass, Growth.MassOf(Giant)) + 0.3f), dx / d, dz / d); End(ref q, m.Id); return;
        }
        if (q.Left <= 0 || q.Y < MathF.Max(0, w.Island.HeightAt(q.X, q.Z)) + 0.2f || cover != null && cover.Solid(q.X, q.Y, q.Z)) End(ref q, -1);
    }
    void End(ref Shell q, int hit) { q.Live = false; if (hit < 0 && Burst < bursts.Length) bursts[Burst++] = new Burst(q.X, q.Y, q.Z, q.Rocket ? RocketBlast : ShellBlast, -1, false); w.Emit(EventKind.Impact, q.X, q.Y, q.Z, q.Rocket ? RocketBlast : ShellBlast, q.By, hit); }

    // ---------------------------------------------------------------- what a monster does to them
    /// <summary>Ray, tail, leap, stomp and Atomic Breath, and jaws that reach a low flyer. True: it is gone, or going down.</summary>
    bool Wounded(int id, Vehicle v, float dt)
    {
        float size = SizeOf(v.Kind), y = v.Y + 0.4f * size; v.Heat = MathF.Max(0, v.Heat - 0.5f * dt);
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || brawl[m.Id] is not { } a) continue; float d = Dist(m, v.X, v.Z), up = v.Y - m.Y; bool low = up < 1.2f * m.R + size;
            if (a.Beam.Lit && Near(in a.Beam, v.X, y, v.Z) < a.Beam.Width + 0.7f * size) { v.Heat += dt; if (v.Heat > 0.12f) { Kill(id, v, m); return true; } }
            if (a.Sweeping && low && d < 2.3f * m.R + size || a.DashT > 0 && low && d < 0.9f * m.R + size) { Kill(id, v, m); return true; }
            if (v.Flies && a.BitAt > w.Time - 0.3f && d < 1.7f * m.R + size && up < 3.4f * m.R + 4 && MathF.Cos(Num.AngDiff(m.Yaw, MathF.Atan2(v.X - m.X, v.Z - m.Z))) > 0.3f) { m.Gain(Growth.MassOf(size) * 0.6f); m.Powers.Ate(FoodKind.Tank); m.Eaten++; m.Ate = new Monster.Meal { Food = EatenFlyer(id), Kind = (byte)FoodKind.Tank, X = v.X, Y = v.Y, Z = v.Z, Yaw = v.Yaw, Size = size, Time = w.Time }; m.Meals++; /* for the picture alone: it has it in its jaws */ v.Live = false; Lost++; w.Emit(EventKind.Wreck, v.X, v.Y, v.Z, size, id, m.Id); return true; }
        }
        for (int i = 0; i < brawl.Waves; i++) { ref readonly var q = ref brawl.WaveAt(i); float dx = v.X - q.X, dy = y - q.Y, dz = v.Z - q.Z; if (q.Ground ? !v.Flies && dx * dx + dz * dz < 0.49f * q.R * q.R : dx * dx + dy * dy + dz * dz < q.R * q.R) { Kill(id, v, w.Monsters[q.By]); return true; } }
        return false;
    }
    static float Near(in Beam b, float x, float y, float z)
    {
        float dx = b.ToX - b.X, dy = b.ToY - b.Y, dz = b.ToZ - b.Z, l = dx * dx + dy * dy + dz * dz + 1e-6f, t = Num.Clamp01(((x - b.X) * dx + (y - b.Y) * dy + (z - b.Z) * dz) / l), ax = x - b.X - dx * t, ay = y - b.Y - dy * t, az = z - b.Z - dz * t; return MathF.Sqrt(ax * ax + ay * ay + az * az);
    }
    void Kill(int id, Vehicle v, Monster by) { v.Killer = by.Id; if (v.Flies) { v.Falling = 0; v.Vy = 1.5f; return; } w.Food.Remove(v.Food); v.Food = -1; Wreck(id, v); }
    /// <summary>A flyer that is hit goes down burning and turning, and blows up where it lands.</summary>
    void Sink(int id, Vehicle v, float dt)
    {
        v.Falling += dt; v.Vy -= 7 * dt; v.Yaw += (v.Kind == Unit.Jet ? 0.4f : 3.5f) * v.Turn * dt; v.Roll += 0.5f * v.Turn * dt; v.X += MathF.Sin(v.Yaw) * v.Speed * dt * (v.Kind == Unit.Jet ? 1 : 0.4f); v.Z += MathF.Cos(v.Yaw) * v.Speed * dt * (v.Kind == Unit.Jet ? 1 : 0.4f); v.Y += v.Vy * dt; float g = MathF.Max(0, w.Island.HeightAt(v.X, v.Z));
        if (v.Y > g && !(cover != null && cover.Solid(v.X, v.Y, v.Z)) && v.Falling < 12) return; v.Y = MathF.Max(v.Y, g); Wreck(id, v);
    }
    void Wreck(int id, Vehicle v)
    {
        v.Live = false; Lost++; float s = SizeOf(v.Kind); w.Emit(EventKind.Wreck, v.X, v.Y, v.Z, s, id, v.Killer); float g = w.Island.HeightAt(v.X, v.Z); if (g > 0 && !(v.Y > g + 2)) w.Food.Add(FoodKind.Debris, v.X, g, v.Z, v.Yaw, 0.5f * s, 0.5f);   // what is left can still be eaten
    }
}
