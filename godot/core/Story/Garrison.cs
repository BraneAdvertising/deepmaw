using System; using System.Collections.Generic; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

public enum Watch : byte { Guard, Go, Search, Return, Engage, Flee }
public sealed class Trooper : Actor { public Watch Watch; public float X, Z, Yaw, Aware; public bool Sees, Rocket, Holds; public int Squad = -1; internal float PostX, PostZ, PostYaw, Gx, Gz, Look, Blind, Fire, Aim, Rest, Tube, T, Pause, Scan, Stuck, Lx, Lz, Again; internal int Burst, At; internal bool Vis, Dead; internal int Old; internal readonly List<(float X, float Z)> Way = new(12); }
/// <summary>What the army says over the radio.</summary>
public enum Order { Line, Spotted, Engaged, ManDown, Breach, Lost, Armour, Air, Out, Gate, Radar, Fuel, Runway, Hangar9, Engineers, Unfinished, Doors }

/// <summary>
/// Soldiers on foot for chapters 5 and 6 (web: class MilSys in js/military.js). They stand their posts, look with a cone that houses stop, fire short bursts, call squads to where the monster was seen last; now and then one has a launcher. Alert 0..5 says how much is out.
/// The vehicles are the fight's own army (core/Combat/Army.cs); this only adds the men, and what the monster does to things that stand about (Wear).
/// </summary>
public abstract class Garrison : ISystem
{
    protected readonly World W; protected readonly Monster Hero; protected readonly ShoreLife Life; protected ICover Cover; protected readonly Crossings Net; protected readonly Rng R; readonly int soldier; readonly List<int> nodes = new(64);
    public readonly List<Trooper> Troops = new(48); public readonly List<Bang> Bangs = new(32); public float Alert { get; protected set; } public float Lx { get; protected set; } public float Lz { get; protected set; } public bool Eyes { get; private set; } public float Harm = 1; public int Eaten { get; private set; } public event Action<Order> Said;
    /// <summary>What a bullet takes, before the difficulty; how many men and squads at once; seconds between squads; from what size on they run.</summary>
    protected float ShotHp = 0.0028f, SquadGap = 14, FleeR = 99, Floor; protected int MostMen = 34, MostSquads = 4; protected float NextSquad = 20; protected float T; float seenAt = -99, manAt = -99, engagedAt = -99; bool known, hot, armour, air; int squads; readonly bool night;
    protected Garrison(World w, Monster hero, ShoreLife life, ICover cover, Crossings net, uint seed) { W = w; Hero = hero; Life = life; Cover = cover; Net = net; R = new Rng(seed ^ 0xa12e); soldier = Shore.IndexOf("soldier"); Lx = hero.X; Lz = hero.Z; float h = w.Setup.Hour; night = h < 6 || h > 19; }
    protected void Say(Order o) => Said?.Invoke(o); public int Level => Math.Min(5, (int)(Alert + 0.5f));
    /// <summary>Two together: the one nearer to this place that is on its feet. Alone the hero.</summary>
    protected Monster Of(float x, float z) => Life.Friend == null ? Hero : Life.Nearer(x, z);
    protected float Dist(float x, float z) { var m = Of(x, z); return MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); } protected float Ground(float x, float z) => W.Island.HeightAt(x, z);

    // ------------------------------------------------------------------ men
    protected Trooper Add(float x, float z, float yaw, Watch watch, bool rocket = false, bool holds = false)
    {
        int n = 0; foreach (var q in Troops) if (q.Food >= 0) n++; if (n >= MostMen || Ground(x, z) < 0.3f) return null; for (int k = 0; k < 12 && Cover.Solid(x, Ground(x, z) + 1, z); k++) { x += R.Range(-3, 3); z += R.Range(-3, 3); } if (Cover.Solid(x, Ground(x, z) + 1, z)) return null;
        var t = new Trooper { X = x, Z = z, Yaw = yaw, Watch = watch, PostX = x, PostZ = z, PostYaw = yaw, Gx = x, Gz = z, Rocket = rocket, Holds = holds, Hold = rocket ? (byte)3 : (byte)2, Look = R.Range(0, 0.2f), Fire = R.Range(0.6f, 1.6f), Tube = R.Range(4, 8), Scan = R.Range(0, 6) }; t.Food = Life.Put(soldier, x, Ground(x, z), z, yaw, 1, Habit.Still, 0); Troops.Add(t); return t;
    }
    protected void Squad(float x, float z, float yaw, int men)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); squads++; for (int i = 0; i < men; i++) { float o = (i - (men - 1) / 2f) * 1.7f; var t = Add(x + c * o, z - s * o, yaw, Watch.Go, i == 0 && Alert >= 2.5f); if (t == null) continue; t.Squad = squads; t.Gx = Lx + R.Range(-6, 6); t.Gz = Lz + R.Range(-6, 6); }
    }
    /// <summary>Where the next squad comes from.</summary>
    protected abstract bool Muster(out float x, out float z, out float yaw);
    public virtual void Ate(int food, Monster by) { foreach (var t in Troops) if (t.Food == food) { t.Food = -1; Eaten++; Alert = MathF.Min(5, MathF.Max(Alert, 1.5f) + 0.6f); Lx = by.X; Lz = by.Z; if (T - manAt > 8) { manAt = T; Say(Order.ManDown); } return; } if ((FoodKind)W.Food.Kind[food] is FoodKind.Tank or FoodKind.Police) { Alert = MathF.Min(5, Alert + 0.8f); Lx = by.X; Lz = by.Z; } }
    protected void Rouse(float least, float more, Monster by = null) { by ??= Hero; Alert = MathF.Min(5, MathF.Max(Alert, least) + more); Lx = by.X; Lz = by.Z; }
    /// <summary>Online, on a guest (core/Net/GarrisonNet.cs): the host's word about all of them; their shots are light and noise there.</summary>
    internal void Tell(float alert, float lx, float lz, bool eyes) { Alert = alert; Lx = lx; Lz = lz; Eyes = eyes; }
    internal void Fires(Trooper t, float dt)
    {
        t.Recoil = MathF.Max(0, t.Recoil - 9 * dt); if (!t.Sees || t.Deed != Deed.Film) { t.Fire = 0.5f; t.Burst = 0; return; } var m = Of(t.X, t.Z); float dx = m.X - t.X, dz = m.Z - t.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (d > 95 || m.Downed > 0) return;
        if (t.Burst > 0) { if ((t.Rest -= dt) <= 0) { t.Burst--; t.Rest = 0.085f; Shoot(t, dx, dz, d); } } else if ((t.Fire -= dt) <= 0) { t.Fire = R.Range(1.2f, 2.3f); t.Burst = 3 + R.Int(3); t.Rest = 0; }
    }

    bool See(Trooper t)
    {
        var Hero = Of(t.X, t.Z); 
        float dx = Hero.X - t.X, dz = Hero.Z - t.Z, d = MathF.Sqrt(dx * dx + dz * dz), size = Hero.R; if (!Hero.Alive || Hero.Sunk > 0.4f * size || Hero.Wade > 0.75f && size < 7) return false; float reach = (55 + 9 * size) * (night ? 0.6f : 1) * (Hero.SpeedNow > 4 ? 1.15f : Hero.SpeedNow < 0.4f ? 0.85f : 1); if (d > reach || MathF.Abs(Num.AngDiff(t.Yaw, MathF.Atan2(dx, dz))) > 1.25f && d > 4 + size) return false;
        float y = W.Food.Y[t.Food] + 1.6f, k = MathF.Max(0, 1 - 0.55f * size / (d + 0.01f)); return !Cover.Blocks(t.X, y, t.Z, t.X + dx * k, y + (Hero.Y + 1.5f * size - y) * k, t.Z + dz * k);
    }
    static void Face(Trooper t, float yaw, float most) => t.Yaw += Math.Clamp(Num.AngDiff(t.Yaw, yaw), -most, most);
    /// <summary>Toward a point: straight on when nothing is in the way, along the streets otherwise. Metres that are left.</summary>
    float Go(Trooper t, float x, float z, float v, float dt, bool face = true)
    {
        float left = MathF.Sqrt((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z)), y = Ground(t.X, t.Z) + 1.2f; t.Do(v > 2.4f ? Deed.Run : Deed.Walk);
        if (left > 12 && face && T > t.Again) { t.Again = T + R.Range(1.5f, 2.5f); t.Way.Clear(); t.At = 0; if (Cover.Blocks(t.X, y, t.Z, x, y, z) && Net.Route(t.X, t.Z, x, z, nodes)) for (int i = 0; i < nodes.Count && i < 10; i++) { var p = Net.At(nodes[i]); if (i == 0 && nodes.Count > 1) { var q = Net.At(nodes[1]); if ((q.X - p.X) * (t.X - p.X) + (q.Z - p.Z) * (t.Z - p.Z) > 0 && !Cover.Blocks(t.X, y, t.Z, q.X, y, q.Z)) continue; } t.Way.Add(p); } }
        if (t.At < t.Way.Count && left > 12) { (x, z) = t.Way[t.At]; if (MathF.Abs(x - t.X) + MathF.Abs(z - t.Z) < 4) t.At++; }
        float dx = x - t.X, dz = z - t.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 0.05f) return left; dx /= d; dz /= d; float s = MathF.Min(d, v * dt); if (face) Face(t, MathF.Atan2(dx, dz), 8 * dt);
        if (Cover.Solid(t.X + dx * 0.9f, y, t.Z + dz * 0.9f)) { if (!Cover.Solid(t.X + MathF.Sign(dx) * 0.9f, y, t.Z) && MathF.Abs(dx) > 0.1f) { dx = MathF.Sign(dx); dz = 0; } else if (!Cover.Solid(t.X, y, t.Z + MathF.Sign(dz) * 0.9f)) { dx = 0; dz = MathF.Sign(dz); } else { t.Stuck += dt; if (t.Stuck > 1) { t.Stuck = 0; t.Again = 0; t.Gx = t.X + R.Range(-9, 9); t.Gz = t.Z + R.Range(-9, 9); } return left; } }
        float nx = t.X + dx * s, nz = t.Z + dz * s; if (Ground(nx, nz) < 0.25f) return 0; t.X = nx; t.Z = nz; return left;
    }
    void One(Trooper t, float dt)
    {
        if (!W.Food.Alive[t.Food]) { t.Dead = true; return; } t.T += dt; t.For += dt; t.Recoil = MathF.Max(0, t.Recoil - 9 * dt); var Hero = Of(t.X, t.Z); float dx = Hero.X - t.X, dz = Hero.Z - t.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, to = MathF.Atan2(dx, dz), size = Hero.R; if ((t.Look -= dt) <= 0) { t.Look = d > 200 ? 0.4f : 0.18f; t.Vis = See(t); }
        if (t.Vis) { t.Aware = MathF.Min(1.4f, t.Aware + dt * (0.8f + 9 / (1 + d / 8)) * (Alert >= 2 ? 2.2f : 1)); t.Blind = 0; } else { t.Blind += dt; t.Aware = MathF.Max(0, t.Aware - dt * (t.Sees ? 0.15f : 0.28f)); } bool was = t.Sees; t.Sees = t.Aware >= 1 && t.Blind < 2;
        if (t.Sees) { Lx = Hero.X; Lz = Hero.Z; seenAt = T; Eyes = true; if (!was) { Alert = MathF.Max(Alert, 2.2f); if (!known) Say(Order.Spotted); known = true; } if (t.Watch != Watch.Flee) t.Watch = Watch.Engage; } if (size >= FleeR && d < 6 + 1.6f * size && t.Watch != Watch.Flee) { t.Watch = Watch.Flee; t.T = 0; }
        switch (t.Watch)
        {
            case Watch.Engage:
                if (!t.Sees) { t.Watch = Watch.Go; t.Gx = Lx + R.Range(-5, 5); t.Gz = Lz + R.Range(-5, 5); t.Aim = 0; t.Burst = 0; break; } bool near = d < 4 + size; if (d > 95 && !near) { Go(t, Hero.X, Hero.Z, 5, dt); t.Aim = 0; t.Burst = 0; break; }
                if (near) Go(t, t.X - dx / d * 6, t.Z - dz / d * 6, 2.2f, dt, false); else t.Do(Deed.Film); Face(t, to, 6 * dt); t.Aim += dt; t.Fire -= dt; bool on = MathF.Abs(Num.AngDiff(t.Yaw, to)) < 0.3f;
                if (t.Burst > 0) { if ((t.Rest -= dt) <= 0) { t.Burst--; t.Rest = 0.085f; Shoot(t, dx, dz, d); } } else if (t.Aim > 0.5f && t.Fire <= 0 && t.Vis && on) { t.Fire = R.Range(1.2f, 2.3f); t.Burst = 3 + R.Int(3); t.Rest = 0; }
                if (t.Rocket && (t.Tube -= dt) <= 0 && t.Vis && on && Alert >= 1.5f && d > 12) { t.Tube = R.Range(7, 12); t.Recoil = 1; W.Troops?.Launch(t.X + dx / d * 0.8f, W.Food.Y[t.Food] + 1.6f, t.Z + dz / d * 0.8f, Hero); }
                if (T - engagedAt > 14) { engagedAt = T; Say(Order.Engaged); } break;
            case Watch.Go: if (t.Aware > 0.3f) { Face(t, to, 3 * dt); Go(t, Hero.X, Hero.Z, 1.4f, dt); } else if (Go(t, t.Gx, t.Gz, Alert >= 2 ? 4.8f : 1.9f, dt) < 3) { t.Watch = Watch.Search; t.T = 0; t.Pause = 0; t.Gx = t.X; t.Gz = t.Z; } break;
            case Watch.Search:
                if (t.Pause > 0) { t.Pause -= dt; t.Do(Deed.Idle); Face(t, t.Yaw + MathF.Sin(T * 1.2f + t.Scan), 1.4f * dt); } else if (Go(t, t.Gx, t.Gz, 1.6f, dt) < 2) { float a = R.Range(0, Num.Tau), q = R.Range(6, 28), cx = t.Squad < 0 ? t.PostX : Lx, cz = t.Squad < 0 ? t.PostZ : Lz; t.Gx = cx + MathF.Sin(a) * q; t.Gz = cz + MathF.Cos(a) * q; t.Pause = R.Range(1, 2.5f); }
                if (t.T > (Alert >= 1 ? 30 : 14)) { if (t.Squad < 0) t.Watch = Watch.Return; else { t.T = 0; } } break;
            case Watch.Return: if (Go(t, t.PostX, t.PostZ, 1.7f, dt) < 1.5f) t.Watch = Watch.Guard; if (Alert >= 1.5f) { t.Watch = Watch.Go; t.Gx = Lx; t.Gz = Lz; } break;
            case Watch.Flee: Go(t, t.X - dx / d * 20, t.Z - dz / d * 20, 5.2f, dt); t.Do(Deed.Panic); if (d > 20 + 3 * size && t.T > 4) { t.Watch = Watch.Go; t.Gx = t.X; t.Gz = t.Z; } break;
            default: t.Do(t.Aware > 0.3f ? Deed.Film : Deed.Idle); Face(t, t.Aware > 0.3f ? to : t.PostYaw + MathF.Sin(T * 0.35f + t.Scan) * 0.7f, 2.5f * dt); if (Alert >= 2.5f && !t.Holds && MathF.Abs(Lx - t.X) + MathF.Abs(Lz - t.Z) < 150) { t.Watch = Watch.Go; t.Gx = Lx; t.Gz = Lz; } break;
        }
        W.Food.Move(t.Food, t.X, Ground(t.X, t.Z), t.Z, t.Yaw);
    }
    void Shoot(Trooper t, float dx, float dz, float d)
    {
        var Hero = Of(t.X, t.Z); 
        float size = Hero.R, hit = Math.Clamp(0.78f - d / 150 - Hero.SpeedNow * 0.02f + 0.03f * size, 0.15f, 0.9f); bool ok = R.Chance(hit); float off = ok ? 0.3f * size : 2 + size; t.Recoil = 1;
        Bangs.Add(new(t.X + dx / d * 0.8f, W.Food.Y[t.Food] + 1.5f, t.Z + dz / d * 0.8f, Hero.X + R.Range(-off, off), Hero.Y + R.Range(0.9f, 1.8f) * size, Hero.Z + R.Range(-off, off), ok)); if (ok) Life.Wound(ShotHp * Harm * MathF.Min(1, 3 / size) /* the bigger it is, the less a rifle does */, dx / d, dz / d, 0, Shore.First + soldier, 0, Hero == Life.Friend ? 1 : 0);
    }

    // ------------------------------------------------------------------ what the monster does to things that stand about
    /// <summary>Damage of this step to something round: jaws, tail, stomp, ray, a run into it. About 1 breaks a roadblock.</summary>
    protected float Wear(float x, float y, float z, float r) { float a = Wear(Hero, x, y, z, r); if (Life.Friend is { Alive: true } o) a += Wear(o, x, y, z, r); return a; }
    float Wear(Monster Hero, float x, float y, float z, float r)
    {
        if (W.Fights?[Hero.Id] is not { } f) return 0; float size = Hero.R, d = MathF.Sqrt((Hero.X - x) * (Hero.X - x) + (Hero.Z - z) * (Hero.Z - z)) - r, a = 0, dt = World.Dt; float k = Math.Clamp(size / 8, 0.5f, 3);
        if (d < 0.45f * size + 1.5f) a += dt * 0.22f * k * (Hero.SpeedNow > 1 ? 1 : 0.35f) * (f.DashT > 0 ? 6 : 1); if (d < 1.7f * size && W.Time - f.BitAt < 0.5f * dt && MathF.Cos(Num.AngDiff(Hero.Yaw, MathF.Atan2(x - Hero.X, z - Hero.Z))) > 0.2f) a += 0.16f * k; if (f.Sweeping && d < 2.3f * size) a += 1.6f * k * dt;
        if (f.Beam.Lit) { ref var b = ref f.Beam; float bx = b.ToX - b.X, by = b.ToY - b.Y, bz = b.ToZ - b.Z, u = Num.Clamp01(((x - b.X) * bx + (y - b.Y) * by + (z - b.Z) * bz) / (bx * bx + by * by + bz * bz + 1e-6f)), ex = b.X + bx * u - x, ez = b.Z + bz * u - z; if (MathF.Sqrt(ex * ex + ez * ez) < r + b.Width) a += dt * (0.5f + 0.35f * b.Level); }
        if (Hero == this.Hero) for (int i = 0; i < W.Fights.Waves; i++) { ref readonly var q = ref W.Fights.WaveAt(i); float ex = q.X - x, ez = q.Z - z; if (MathF.Sqrt(ex * ex + ez * ez) < 0.7f * q.R + r) a += 0.5f * k; } return a;
    }

    // ------------------------------------------------------------------ 60 times a second
    public void Step(World _, float dt)
    {
        Bangs.Clear(); Always(dt); if (Life.Safe) return; if (T == 0) Say(Order.Line); T += dt; Eyes = false; for (int i = 0; i < Troops.Count; i++) if (Troops[i].Food >= 0) One(Troops[i], dt); for (int i = Troops.Count - 1; i >= 0; i--) if (Troops[i].Food < 0 || Troops[i].Dead && ++Troops[i].Old > 2) Troops.RemoveAt(i);
        float ago = T - seenAt; if (!Eyes && ago > 12) Alert = MathF.Max(Floor, Alert - dt * (Alert > 2 ? 0.06f : 0.04f)); if (hot && Alert < 2 && known) Say(Order.Lost); hot = Alert >= 2;
        NextSquad -= dt; int want = Alert < 0.6f ? 0 : Math.Min(MostSquads, (int)MathF.Ceiling(Alert - 0.4f)), men = 0; foreach (var t in Troops) if (t.Squad >= 0 && t.Watch is not (Watch.Guard or Watch.Return)) men++; if (want * 4 > men + 2 && NextSquad <= 0) { NextSquad = SquadGap; if (Muster(out float x, out float z, out float yaw)) Squad(x, z, yaw, 4); }
        if (!armour && W.Troops is { Called: true }) { armour = true; Rouse(2.5f, 0); Say(Order.Armour); } if (!air && MathF.Max(Hero.R, Life.Friend?.R ?? 0) >= Army.Gunships) { air = true; Say(Order.Air); } Tick(dt);
    }
    protected abstract void Tick(float dt); /// <summary>Goes on in scenes, too.</summary>
    protected virtual void Always(float dt) { }
}

/// <summary>Sandbags, a boom, a floodlight, two jeeps and three guards across a street. Into: the way the guards look, unit vector.</summary>
public sealed class Roadblock { public float X, Y, Z, IntoX, IntoZ, Yaw, Health = 1, BrokeAt = -1, FromX, FromZ, Force; public bool Broken => BrokeAt >= 0; public int No; public readonly int[] Jeeps = { -1, -1 }; public (float X, float Z) At(float x, float z) => (X + x * MathF.Cos(Yaw) + z * MathF.Sin(Yaw), Z - x * MathF.Sin(Yaw) + z * MathF.Cos(Yaw)); public (float X, float Z) In(float x, float z) { float dx = x - X, dz = z - Z, c = MathF.Cos(Yaw), s = MathF.Sin(Yaw); return (dx * c - dz * s, dx * s + dz * c); } }

/// <summary>Chapter 5: a ring of roadblocks round the stretch of shore where it came out of the water (web: class Cordon in js/military.js).</summary>
public sealed class Cordon : Garrison
{
    public const float Radius = 235, Inland = 175; public readonly float Cx, Cz; public readonly List<Roadblock> Blocks = new(); public int Need { get; } public int Down { get; private set; } public bool Out { get; private set; }
    public Cordon(World w, Monster hero, ShoreLife life, ICover cover, Crossings net, uint seed, float came) : base(w, hero, life, cover, net, seed)
    {
        float l = MathF.Sqrt(hero.X * hero.X + hero.Z * hero.Z) + 1e-3f; Cx = hero.X * (1 - Inland / l); Cz = hero.Z * (1 - Inland / l); Alert = 0.6f; NextSquad = 20; Line(); Patrols(); Need = Math.Clamp(3 + (int)MathF.Ceiling((came - 3.1f) / 0.3f), 3, Math.Max(3, Math.Min(6, Blocks.Count - 1))); if (Blocks.Count > 0) Need = Math.Min(Need, Blocks.Count);
    }
    /// <summary>Where the streets cross the ring, at least 60 m apart.</summary>
    void Line()
    {
        var at = new List<(float X, float Z, float Ix, float Iz, float A)>(); for (int j = 0; j < Net.Rows; j++) for (int i = 0; i < Net.Columns; i++) for (int way = 0; way < 2; way++)
                {
                    int i1 = i + 1 - way, j1 = j + way; if (!Net.Open(i, j) || !Net.Open(i1, j1) || !Net.Joined(i, j, i1, j1)) continue; float ax = Net.X(i), az = Net.Z(j), bx = Net.X(i1), bz = Net.Z(j1), da = Far(ax, az), db = Far(bx, bz); if ((da - Radius) * (db - Radius) > 0) continue; bool inward = da < db; float u = Math.Clamp((Radius - da) / (db - da), 0.24f, 0.76f), x = ax + (bx - ax) * u, z = az + (bz - az) * u, len = MathF.Abs(bx - ax) + MathF.Abs(bz - az), s = inward ? -1 : 1; if (Ground(x, z) < 1 || W.Town != null && !W.Town.Paved(x, z)) continue; at.Add((x, z, s * (bx - ax) / len, s * (bz - az) / len, MathF.Atan2(x - Cx, z - Cz)));
                }
        at.Sort((p, q) => p.A.CompareTo(q.A)); foreach (var c in at)
        {
            bool free = true; foreach (var b in Blocks) free &= MathF.Abs(b.X - c.X) + MathF.Abs(b.Z - c.Z) > 70; if (!free || Blocks.Count == 9) continue; var n = new Roadblock { X = c.X, Y = Ground(c.X, c.Z), Z = c.Z, IntoX = c.Ix, IntoZ = c.Iz, Yaw = MathF.Atan2(c.Ix, c.Iz), No = Blocks.Count }; Blocks.Add(n); int jeep = Shore.IndexOf("jeep");
            for (int k = 0; k < 2; k++) { var p = n.At(k == 0 ? -4.4f : 4.4f, k == 0 ? -7.5f : -9.2f); n.Jeeps[k] = Life.Put(jeep, p.X, Ground(p.X, p.Z), p.Z, n.Yaw + (k == 0 ? 0.5f : -0.35f) + MathF.PI / 2, 1, Habit.Still, 0); } foreach (var (x, z) in new[] { (-3.5f, -2.8f), (3.8f, 1), (0.4f, -5.6f) }) { var p = n.At(x, z); Add(p.X, p.Z, n.Yaw, Watch.Guard, x > 3 && n.No % 2 == 0); }
        }
    }
    float Far(float x, float z) => MathF.Sqrt((x - Cx) * (x - Cx) + (z - Cz) * (z - Cz)); /* both have to be out */ public float FromMiddle => Life.Friend is { Alive: true } o ? MathF.Min(Far(Hero.X, Hero.Z), Far(o.X, o.Z)) : Far(Hero.X, Hero.Z);
    /// <summary>Online, on a guest: that roadblock is broken, by somebody who stood there.</summary>
    internal void Told(int i, float fx, float fz, float force) { if ((uint)i >= (uint)Blocks.Count || Blocks[i].Broken) return; var b = Blocks[i]; b.BrokeAt = W.Time; b.FromX = fx; b.FromZ = fz; b.Force = force; Down++; } internal void TellOut() => Out = true;
    void Patrols() { for (int k = 0, n = 0; k < 60 && n < 2; k++) { int i = R.Int(Net.Columns), j = R.Int(Net.Rows); if (!Net.Open(i, j)) continue; float x = Net.X(i), z = Net.Z(j), d = Far(x, z); if (d < 40 || d > Radius - 50 || Dist(x, z) < 90) continue; n++; for (int m = 0; m < 3; m++) Add(x + 1.6f * m, z + 0.8f * m, 0, Watch.Search); } }
    protected override bool Muster(out float x, out float z, out float yaw)
    {
        Roadblock b = null; float bd = 1e9f; for (int pass = 0; pass < 2 && b == null; pass++) foreach (var q in Blocks) { float d = Dist(q.X, q.Z); if ((pass > 0 || !q.Broken) && d > 60 && d < bd) { bd = d; b = q; } } if (b == null) { x = z = yaw = 0; return false; } (x, z) = b.At(0, -12); yaw = b.Yaw; return true;
    }
    /// <summary>The way out: just past the nearest roadblock, a smashed one first.</summary>
    public (float X, float Z) Exit { get { Roadblock b = null; float bd = 1e9f; foreach (var q in Blocks) { float d = Dist(q.X, q.Z) + (q.Broken ? 0 : 60); if (d < bd) { bd = d; b = q; } } return b == null ? (Hero.X, Hero.Z) : (b.X - 40 * b.IntoX, b.Z - 40 * b.IntoZ); } }
    public Roadblock Nearest(float x, float z, bool standing = false) { Roadblock b = null; float bd = 1e9f; foreach (var q in Blocks) { float d = MathF.Abs(q.X - x) + MathF.Abs(q.Z - z); if ((!standing || !q.Broken) && d < bd) { bd = d; b = q; } } return b; }
    void Break(Roadblock b)
    {
        var Hero = Of(b.X, b.Z);
        b.BrokeAt = W.Time; b.FromX = Hero.X; b.FromZ = Hero.Z; b.Force = 7 + Hero.R; Down++; W.Emit(EventKind.Break, b.X, b.Y + 1, b.Z, 4, Hero.Id); Rouse(2, 1.2f, Hero); Say(Order.Breach); foreach (var t in Troops) if (t.Food >= 0 && MathF.Abs(t.X - b.X) + MathF.Abs(t.Z - b.Z) < 20) { t.Aware = 1.2f; t.Blind = 0; t.Watch = Watch.Engage; }
    }
    static void Tread(Roadblock b, Monster Hero, float dt) { var (x, z) = b.In(Hero.X, Hero.Z); float r = 0.45f * Hero.R; if (MathF.Abs(z) < 4 + r && MathF.Abs(x) < 9 + r) b.Health -= dt * (0.7f + 0.12f * Hero.SpeedNow) * Math.Clamp(Hero.R / 3, 0.4f, 3); }
    protected override void Tick(float dt)
    {
        foreach (var b in Blocks)
        {
            if (b.Broken) continue; b.Health -= Wear(b.X, b.Y + 1, b.Z, 6); Tread(b, Hero, dt); if (Life.Friend is { Alive: true } o) Tread(b, o, dt); for (int k = 0; k < 2; k++) if (b.Jeeps[k] >= 0 && !W.Food.Alive[b.Jeeps[k]]) { b.Jeeps[k] = -1; b.Health -= 0.35f; } if (b.Health <= 0) Break(b);
        }
        if (!Out && FromMiddle > Radius + 25 && Hero.Wade < 0.3f && W.Island.Inland(Hero.X, Hero.Z) > 0) { Out = true; Rouse(0, 1.5f); Say(Order.Out); }
    }
}
