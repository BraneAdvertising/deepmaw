using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

public enum Duty : byte { InCar, Run, Search, Hunt, Return, Gone }
/// <summary>An officer on foot: the body is a thing in Food like any person, so it can be eaten. Aware: 0..1, from 0.3 on it comes to look, at 1 it sees the monster and shoots.</summary>
public sealed class Officer { public int Food = -1, Car; public Duty Duty; public float X, Z, Yaw, Aware, Aim, Fire, Since, Blind, Gx, Gz, Gait; public bool Sees, Torch; }
public enum Drive : byte { Off, Coming, Parked, Leaving }
public sealed class Cruiser { public Drive State; public float X, Z, Yaw, Speed, Wait; public bool Lights, Recall; public int Food = -1; public readonly List<int> Way = new(32); public int Next; public readonly Officer[] Crew = { new(), new() }; }
/// <summary>A shot of this step, for flash and sound.</summary>
public readonly record struct Bang(float X, float Y, float Z, float Tx, float Ty, float Tz, bool Hit);
public enum Radio { First, Report, OfficerDown, Seen, Shots, OnScene, Coming, Outside, Lost, CarEaten }

/// <summary>
/// The police of chapter 3 (web: js/police.js, numbers from POLICE_TUNE, but the first cars come after 3 s instead of 16 and a pistol does half as much harm again: a monster grows out of their reach in a minute, and before that it should have to hide). Heat 0..5 says how many cruisers are out. They drive the street grid to where the monster was last seen or reported, two officers get out and search with torches.
/// Each has a cone of sight that needs a clear line past the houses. Break the line and leave the circle round the last sighting, and the heat is gone in seconds; or grow until pistols do nothing.
/// </summary>
public sealed class Police : ISystem
{
    const int Cars = 4; const float FirstCall = 3, Gap = 6, CarSpeed = 17, SightNight = 20, SightTorch = 34, TorchCone = 0.32f, Fov = 1.15f, Gain = 0.9f, GainNear = 7, HotMul = 2.2f, Loss = 0.3f, Grace = 1.6f, AimTime = 0.55f, FireGap = 0.75f, FireJitter = 0.7f, ShotHp = 0.065f, ShotRef = 1.7f, ShotMin = 0.08f,
        SeenHeat = 2.2f, EatSeen = 0.65f, EatHidden = 0.12f, CopHeat = 1.2f, CarHeat = 0.6f, Witness = 22, CoolDelay = 10, CoolHot = 0.07f, CoolLow = 0.05f, SearchTime = 18, AreaBase = 70, AreaPer = 16, AreaHold = 1.5f, AreaCool = 1.1f, Run = 5.2f, Walk = 1.8f, Look = 1.3f, Engage = 26;
    readonly World w; readonly Monster hero; readonly ShoreLife life; readonly ICover cover; readonly Rng r; readonly int copKind, carKind; readonly int[] near = new int[64];
    public readonly Cruiser[] Fleet = new Cruiser[Cars]; public readonly List<Bang> Bangs = new(16); public event Action<Radio> Said;
    public float Heat { get; private set; } = 1.8f; public float Lx { get; private set; } public float Lz { get; private set; } public bool Eyes { get; private set; } public bool Leaving { get; private set; } public bool Captured { get; private set; } public int Eaten { get; private set; }
    float t, lastSeen = -99, call = -99, next = FirstCall, outside, spoke = -99; bool hot = true, saidOut; public float Harm = 1;
    public int Level => Heat < 0.3f ? 0 : Math.Clamp((int)(Heat + 0.5f), 1, 5); public bool Clear => Heat <= 0; public float AreaR => AreaBase + AreaPer * Math.Max(1, Level);
    /// <summary>Somebody still has to be found by them (the chapter asks for officers): a quiet town calls again after a quarter of a minute.</summary>
    public bool Wanted; float still;
    /// <summary>0..1: how much the officer who has noticed most has noticed.</summary>
    public float Noticed { get; private set; }

    public Police(World w, Monster hero, ShoreLife life, ICover cover, uint seed, Crossings streets = null)
    {
        this.w = w; this.hero = hero; this.life = life; this.cover = cover; r = new Rng(seed ^ 0x90a1); Lx = hero.X; Lz = hero.Z; copKind = Shore.IndexOf("cop"); carKind = Shore.IndexOf("police"); net = streets ?? Crossings.Grid(w); for (int i = 0; i < Cars; i++) { Fleet[i] = new Cruiser(); foreach (var o in Fleet[i].Crew) o.Car = i; }
    }
    void Say(Radio s) { if (!Follows) Said?.Invoke(s); }
    /// <summary>Two together (life.Friend): the one nearer to this place that is on its feet. An officer goes for that one, and whoever is down is only taken when the other one is not on its feet either.</summary>
    public Monster One(float x, float z) { if (life.Friend is not { Alive: true } f) return hero; if (f.Downed > 0 != hero.Downed > 0) return f.Downed > 0 ? hero : f; return (f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z) < (hero.X - x) * (hero.X - x) + (hero.Z - z) * (hero.Z - z) ? f : hero; }
    /// <summary>Online, on a guest: nothing moves by itself, the host's word is laid on (core/Net/PoliceNet.cs).</summary>
    public bool Follows; public void Tell(float heat, float lx, float lz, bool eyes, bool leaving, float noticed, int eaten) { Heat = heat; Lx = lx; Lz = lz; Eyes = eyes; Leaving = leaving; Noticed = noticed; Eaten = eaten; }
    /// <summary>On a guest the shots are only light and noise: an officer who sees somebody fires by itself.</summary>
    public void Fires(Officer o, float dt) { if (!o.Sees) { o.Aim = AimTime; return; } var m = One(o.X, o.Z); float dx = m.X - o.X, dz = m.Z - o.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (d > Engage * 1.2f || m.Downed > 0 || (o.Aim -= dt) > 0) return; o.Aim = FireGap + r.Next() * FireJitter; Shoot(o, m, d, dx, dz); }
    /// <summary>How many cruisers there are for this chapter.</summary>
    public int Most = Cars;
    /// <summary>Nobody is looking for it yet (chapter 4 begins like that).</summary>
    public void Cold() { Heat = 0; hot = false; t = 0.001f; }
    /// <summary>A guard telephones: it is here (web: callPolice in js/story_hospital.js).</summary>
    public void Call(float x, float z) { Heat = MathF.Min(3.2f, MathF.Max(Heat, 1.4f) + 0.4f); Lx = x; Lz = z; lastSeen = t; next = MathF.Min(next, 4); }

    // ------------------------------------------------------------------ the streets: crossings of columns and rows
    const float Lane = 0.21f * Scatter.Street; readonly Crossings net; int Ni(int n) => n % net.Columns; int Nj(int n) => n / net.Columns;
    public bool Route(float ax, float az, float bx, float bz, List<int> way) => net.Route(ax, az, bx, bz, way); public (float X, float Z) At(int node) => net.At(node); public Crossings Net => net; public int NodeAt(int i, int j) => net.NodeAt(i, j);
    bool Blocked(float ax, float az, float bx, float bz, float y) => cover.Blocks(ax, y + 1.4f, az, bx, y + MathF.Max(0.6f, MathF.Min(1.6f * One(bx, bz).R, 3)), bz);

    // ------------------------------------------------------------------ what the monster does
    void Reported(float heat, float least, Monster by) { Heat = MathF.Min(5, MathF.Max(Heat, least) + heat); Lx = by.X; Lz = by.Z; }
    public void Ate(int food, Monster by)
    {
        int kind = w.Food.Kind[food];
        if (kind == Shore.First + copKind) { Eaten++; foreach (var c in Fleet) foreach (var o in c.Crew) if (o.Food == food) { o.Duty = Duty.Gone; o.Food = -1; } Reported(CopHeat, 2, by); Say(Radio.OfficerDown); return; }
        foreach (var c in Fleet) if (c.Food == food) { c.State = Drive.Off; c.Food = -1; c.Lights = false; foreach (var o in c.Crew) if (o.Duty == Duty.InCar) { o.Duty = Duty.Gone; Eaten++; } Reported(CarHeat, 2, by); Say(Radio.CarEaten); return; }
        if ((Shore.TribeOf(kind) & Tribe.Person) == 0) return; bool seen = false; int n = w.Food.Near(by.X, by.Z, Witness, near); for (int k = 0; k < n && !seen; k++) { int f = near[k]; if (f != food && (Shore.TribeOf(w.Food.Kind[f]) & Tribe.Person) != 0) seen = !Blocked(w.Food.X[f], w.Food.Z[f], by.X, by.Z, w.Food.Y[f]); }
        if (!seen) { Heat = MathF.Min(5, Heat + EatHidden); return; } Reported(EatSeen, 0, by); if (t - call > 12) { call = t; Say(Radio.Report); }
    }

    // ------------------------------------------------------------------ 60 times a second
    public void Step(World _, float dt)
    {
        Bangs.Clear(); if (life.Safe || Follows) return; if (t == 0) Say(Radio.First); t += dt; bool seen = false, busy = false; Noticed = 0; Eyes = false; int active = 0; var found = hero;
        foreach (var c in Fleet)
        {
            if (c.State != Drive.Off) DriveOn(c, dt); if (c.State is Drive.Coming or Drive.Parked) active++; if (c.State == Drive.Coming) busy = true;
            foreach (var o in c.Crew) if (o.Food >= 0) { Foot(c, o, dt); if (o.Sees) { seen = true; found = One(o.X, o.Z); } Eyes |= o.Sees || o.Aware > 0.3f; Noticed = MathF.Max(Noticed, o.Aware); busy |= o.Duty == Duty.Run || o.Duty == Duty.Search && o.Since < SearchTime; if (One(o.X, o.Z).Downed > 0 && Heat >= 2 && Dist(o.X, o.Z) < 25) Captured = true; }
        }
        if (seen) { lastSeen = t; Lx = found.X; Lz = found.Z; Heat = MathF.Max(Heat, SeenHeat); } busy |= Heat >= 0.3f && active == 0;   // a report stays hot until somebody has been there and searched
        if (!seen && !busy && t - lastSeen > CoolDelay) Heat = MathF.Max(0, Heat - dt * (Heat > 2 ? CoolHot : CoolLow));
        bool away = Heat > 0 && !Eyes && Nearest(Lx, Lz) > AreaR; outside = away ? outside + dt : 0; Leaving = outside > AreaHold; if (Leaving) { if (Heat >= 0.3f && !saidOut) { saidOut = true; Say(Radio.Outside); } Heat = MathF.Max(0, Heat - dt * AreaCool); } else if (Heat >= 0.3f && !away) saidOut = false;
        if (hot && Heat < 0.3f) { Say(Radio.Lost); foreach (var c in Fleet) foreach (var o in c.Crew) if (o.Food >= 0) { o.Duty = Duty.Return; o.Aware = 0; } } hot = Heat >= 0.3f;
        still = Heat <= 0 && Wanted ? still + dt : 0; if (still > 15) { still = 0; Reported(1.2f, 0, hero); call = t; Say(Radio.Report); }
        next -= dt; int want = Heat < 0.3f ? 0 : Math.Min(Most, (int)MathF.Ceiling(Heat - 0.2f)); if (want > active && next <= 0) { next = Gap; Send(); }
    }
    float Dist(float x, float z) { var m = One(x, z); return Far(m, x, z); }
    static float Far(Monster m, float x, float z) => MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z));
    /// <summary>To the nearer of the two, down or not: the circle is only left when both have left it.</summary>
    float Nearest(float x, float z) => life.Friend is { Alive: true } f ? MathF.Min(Far(hero, x, z), Far(f, x, z)) : Far(hero, x, z);

    // ------------------------------------------------------------------ cruisers
    void Send()
    {
        Cruiser c = null; foreach (var q in Fleet) if (q.State == Drive.Off && Array.TrueForAll(q.Crew, o => o.Food < 0)) { c = q; break; } if (c == null) return;
        for (int k = 0; k < 12; k++)
        {
            float a = r.Range(0, Num.Tau), d = r.Range(120, 180), x = Lx + MathF.Cos(a) * d, z = Lz + MathF.Sin(a) * d; if (!Route(x, z, Lx, Lz, c.Way) || c.Way.Count < 3) continue; var (sx, sz) = At(c.Way[0]); if (Dist(sx, sz) < 85) continue; var (ex, ez) = At(c.Way[1]);
            c.X = sx; c.Z = sz; c.Yaw = MathF.Atan2(ex - sx, ez - sz); c.Speed = 12; c.Next = 1; c.State = Drive.Coming; c.Lights = true; c.Wait = 0; if (c.Food >= 0) w.Food.Remove(c.Food); c.Food = life.Put(carKind, c.X, Ground(c.X, c.Z), c.Z, c.Yaw, 1, Habit.Still, 0); foreach (var o in c.Crew) { o.Duty = Duty.InCar; o.Food = -1; o.Aware = 0; o.Sees = false; } Say(Radio.Coming); return;
        }
    }
    float Ground(float x, float z) => w.Island.HeightAt(x, z);
    void DriveOn(Cruiser c, float dt)
    {
        if (c.State == Drive.Parked)
        {
            c.Wait += dt; for (int i = 0; i < 2; i++) { var o = c.Crew[i]; if (o.Duty == Duty.InCar && Heat >= 0.3f && !c.Recall && c.Wait > 0.7f + 0.5f * i) Out(c, o, i == 0 ? 1 : -1); }
            /* the monster was seen far from here: everybody back in, and after it */
            float gone = MathF.Sqrt((c.X - Lx) * (c.X - Lx) + (c.Z - Lz) * (c.Z - Lz)); if (Heat >= 0.3f && gone > 85) c.Recall = true; bool alive = c.Crew[0].Duty != Duty.Gone || c.Crew[1].Duty != Duty.Gone;
            if (c.Recall) { bool all = true; foreach (var o in c.Crew) if (o.Food >= 0) { all = false; if (!o.Sees && o.Duty != Duty.Return) { o.Duty = Duty.Return; o.Aware = 0; } } if (gone < 60 || Heat < 0.3f) c.Recall = false; else if (all && alive && Route(c.X, c.Z, Lx, Lz, c.Way)) { c.Recall = false; c.Next = Math.Min(1, c.Way.Count); c.State = Drive.Coming; c.Lights = true; return; } }
            bool back = true; foreach (var o in c.Crew) back &= o.Food < 0; if (back && (Heat < 0.3f || c.Crew[0].Duty == Duty.Gone && c.Crew[1].Duty == Duty.Gone) && c.Wait > 3) { if (c.Crew[0].Duty == Duty.Gone && c.Crew[1].Duty == Duty.Gone) { c.State = Drive.Off; /* an empty car stays where it is */ c.Food = -1; return; } c.State = Drive.Leaving; c.Lights = false; var from = One(c.X, c.Z); if (!Route(c.X, c.Z, c.X - 260 * MathF.Sign(from.X - c.X + 0.1f), c.Z - 200 * MathF.Sign(from.Z - c.Z + 0.1f), c.Way)) c.Way.Clear(); c.Next = Math.Min(1, c.Way.Count); }
            return;
        }
        if (c.Next >= c.Way.Count) { if (c.State == Drive.Leaving) { if (Dist(c.X, c.Z) > 90 || c.Way.Count == 0) { w.Food.Remove(c.Food); c.Food = -1; c.State = Drive.Off; } return; } Stop(c); return; }
        var (tx, tz) = At(c.Way[c.Next]); var (px, pz) = At(c.Way[Math.Max(0, c.Next - 1)]); float dx = tx - px, dz = tz - pz, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; dx /= l; dz /= l; tx += dz * -Lane; tz += dx * Lane;   // the right lane
        float left = (tx - c.X) * dx + (tz - c.Z) * dz, want = Num.AngDiff(c.Yaw, MathF.Atan2(tx + dx * MathF.Min(0, 6 - left) - c.X, tz + dz * MathF.Min(0, 6 - left) - c.Z)); bool last = c.Next + 1 >= c.Way.Count; float top = c.State == Drive.Coming ? CarSpeed : 12; top *= MathF.Max(0.35f, 1 - MathF.Abs(want)); if (last || Turns(c)) top = MathF.Min(top, 5 + 0.55f * MathF.Max(0, left - 4));
        if (c.State == Drive.Coming) { float d = MathF.Sqrt((c.X - Lx) * (c.X - Lx) + (c.Z - Lz) * (c.Z - Lz)); if (d < 24 || Dist(c.X, c.Z) < 20 && One(c.X, c.Z) is var it && !Blocked(c.X, c.Z, it.X, it.Z, Ground(c.X, c.Z))) { c.Speed = MathF.Max(0, c.Speed - 16 * dt); top = 0; if (c.Speed < 0.5f) { Stop(c); return; } } }
        c.Speed += Math.Clamp(top - c.Speed, -14 * dt, 6 * dt); c.Yaw += Math.Clamp(want * 4, -1.9f, 1.9f) * dt * MathF.Min(1, c.Speed / 3); c.X += MathF.Sin(c.Yaw) * c.Speed * dt; c.Z += MathF.Cos(c.Yaw) * c.Speed * dt; w.Food.Move(c.Food, c.X, Ground(c.X, c.Z), c.Z, c.Yaw); if (left < (Turns(c) ? 5.5f : 2)) c.Next++;
    }
    bool Turns(Cruiser c) { if (c.Next < 1 || c.Next + 1 >= c.Way.Count) return false; int a = c.Way[c.Next - 1], b = c.Way[c.Next], d = c.Way[c.Next + 1]; return b - a != d - b; }
    void Stop(Cruiser c) { c.State = Drive.Parked; c.Speed = 0; c.Wait = 0; Say(Radio.OnScene); }
    void Out(Cruiser c, Officer o, float side) { float cs = MathF.Cos(c.Yaw), sn = MathF.Sin(c.Yaw); o.X = c.X + cs * side * 1.7f; o.Z = c.Z - sn * side * 1.7f; o.Yaw = c.Yaw; o.Food = life.Put(copKind, o.X, Ground(o.X, o.Z), o.Z, o.Yaw, 1, Habit.Still, 0); o.Duty = Duty.Run; o.Torch = true; o.Since = 0; o.Aware = 0; o.Fire = 1; o.Aim = 0; Spot(o, 10); }

    // ------------------------------------------------------------------ officers
    /// <summary>Where to look next: near the last sighting, on a street.</summary>
    void Spot(Officer o, float wide) { for (int k = 0; k < 10; k++) { float a = r.Range(0, Num.Tau), d = r.Range(2, wide), x = Lx + MathF.Cos(a) * d, z = Lz + MathF.Sin(a) * d; if (cover.Solid(x, Ground(x, z) + 1, z)) continue; o.Gx = x; o.Gz = z; return; } o.Gx = Lx; o.Gz = Lz; }
    void Foot(Cruiser c, Officer o, float dt)
    {
        if (!w.Food.Alive[o.Food]) { o.Duty = Duty.Gone; o.Food = -1; return; } o.Since += dt; var hero = One(o.X, o.Z); float d = Far(hero, o.X, o.Z), R = hero.R, dx = hero.X - o.X, dz = hero.Z - o.Z, off = MathF.Abs(Num.AngDiff(o.Yaw, MathF.Atan2(dx, dz)));
        /* does it see the monster? */
        float reach = (o.Torch && off < TorchCone ? SightTorch : SightNight) * (0.75f + 0.33f * R) * (hero.In.Run ? 1.2f : hero.SpeedNow < 0.3f ? 0.8f : 1); bool inView = Heat >= 0.3f && (o.Duty != Duty.Return || c.Recall) && d < reach && !(c.Recall && o.Duty == Duty.Return && d > 20) && (off < Fov || d < 2.5f + R) && !Blocked(o.X, o.Z, hero.X, hero.Z, w.Food.Y[o.Food]);
        if (inView) { o.Blind = 0; o.Aware = MathF.Min(1, o.Aware + dt * (Gain + GainNear / (1 + d / 5)) * (Heat >= 2 ? HotMul : 1) * 0.6f); if (o.Aware >= 1 && !o.Sees) { o.Sees = true; o.Duty = Duty.Hunt; o.Aim = AimTime; if (t - spoke > 6) { spoke = t; Say(Radio.Seen); } } }
        else { o.Blind += dt; if (o.Sees && o.Blind > Grace) { o.Sees = false; o.Duty = Duty.Search; o.Since = 0; o.Gx = Lx; o.Gz = Lz; } if (!o.Sees) o.Aware = MathF.Max(0, o.Aware - Loss * dt); }
        float v = 0;
        switch (o.Duty)
        {
            case Duty.Run: if (Go(o, o.Gx, o.Gz, Run, dt)) { o.Duty = Duty.Search; o.Since = 0; } v = Run; break;
            case Duty.Search:
                if (o.Aware > 0.3f) { Face(o, MathF.Atan2(dx, dz), 5 * dt); Go(o, hero.X, hero.Z, Walk, dt); v = Walk; break; }
                if (MathF.Abs(o.X - Lx) + MathF.Abs(o.Z - Lz) > 34 && t - lastSeen < 12) { o.Duty = Duty.Run; Spot(o, 8); break; }   /* the radio says it is over there now */
                if ((o.Fire -= dt) > 0) { Face(o, o.Yaw + MathF.Sin(t * 1.3f + o.Car) * 1.2f, 1.6f * dt); break; } if (Go(o, o.Gx, o.Gz, Look, dt)) { Spot(o, 8 + 0.5f * o.Since); o.Fire = r.Range(0.6f, 2.2f); } v = Look; break;
            case Duty.Hunt:
                if (!o.Sees) { o.Duty = Duty.Search; break; } Face(o, MathF.Atan2(dx, dz), 9 * dt); float keep = MathF.Max(9, 3.2f * R); if (d > Engage) { Go(o, hero.X, hero.Z, 4.6f, dt); v = 4.6f; } else if (d < keep && r.Chance(0.9f)) { Go(o, o.X - dx, o.Z - dz, 3.4f, dt, true); v = 3.4f; }
                if (d <= Engage * 1.2f && (o.Aim -= dt) <= 0 && inView) { o.Aim = FireGap + r.Next() * FireJitter; Shoot(o, hero, d, dx, dz); } break;
            case Duty.Return: if (c.State != Drive.Parked || Go(o, c.X, c.Z, c.Recall ? Run : Walk * 1.4f, dt)) { w.Food.Remove(o.Food); o.Food = -1; o.Duty = c.State == Drive.Parked ? Duty.InCar : Duty.Gone; return; } v = Walk; if (Heat >= 0.3f && !c.Recall) { o.Duty = Duty.Run; Spot(o, 10); } break;
        }
        o.Gait += v * dt; w.Food.Move(o.Food, o.X, Ground(o.X, o.Z), o.Z, o.Yaw);
    }
    static void Face(Officer o, float yaw, float most) => o.Yaw += Math.Clamp(Num.AngDiff(o.Yaw, yaw), -most, most);
    /// <summary>A step toward a point, along the houses where they stand in the way. True when it is there.</summary>
    bool Go(Officer o, float x, float z, float v, float dt, bool backwards = false)
    {
        float dx = x - o.X, dz = z - o.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 1.6f) return true; dx /= d; dz /= d; float y = Ground(o.X, o.Z) + 1, s = v * dt;
        if (cover.Solid(o.X + dx * 1.2f, y, o.Z + dz * 1.2f)) { float ax = MathF.Sign(dx), az = MathF.Sign(dz); if (!cover.Solid(o.X + ax * 1.2f, y, o.Z) && (MathF.Abs(dx) > 0.12f || cover.Solid(o.X, y, o.Z + az * 1.2f))) { dx = ax; dz = 0; } else if (!cover.Solid(o.X, y, o.Z + az * 1.2f)) { dx = 0; dz = az; } else return true; }
        o.X += dx * s; o.Z += dz * s; if (!backwards) Face(o, MathF.Atan2(dx, dz), 7 * dt); return false;
    }
    void Shoot(Officer o, Monster hero, float d, float dx, float dz)
    {
        float R = hero.R, hit = Math.Clamp(0.82f - d / 55 - hero.SpeedNow * 0.035f + 0.12f * R, 0.12f, 0.85f), y = w.Food.Y[o.Food] + 1.45f, ty = hero.Y + MathF.Min(1.5f * R, 1.1f + 0.4f * R); bool ok = r.Chance(hit); float mx = ok ? 0 : r.Range(-1.5f, 1.5f), mz = ok ? 0 : r.Range(-1.5f, 1.5f);
        Bangs.Add(new(o.X + dx / d * 0.7f, y, o.Z + dz / d * 0.7f, hero.X + mx, ty + (ok ? 0 : r.Range(-0.5f, 1.2f)), hero.Z + mz, ok)); if (t - spoke > 9) { spoke = t; Say(Radio.Shots); }
        /* a pistol against something the size of a bus */
        if (ok) life.Wound(ShotHp * Math.Clamp(ShotRef * ShotRef / (R * R), ShotMin, 1) * Harm, dx / d, dz / d, 0, Shore.First + copKind, 0, hero == life.Friend ? 1 : 0);
    }
}
