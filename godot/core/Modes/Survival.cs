using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Modes;

public enum SpotKind : byte { Car, RescueCar, Lid }
public struct Spot { public SpotKind Kind; public float X, Z; public bool Used; }

/// <summary>One person on foot (web: tick in js/survivor.js). Metres and seconds.</summary>
public sealed class Person
{
    public const float Height = 1.75f, BodyR = 0.76f, Run = 4.3f, Sprint = 7.6f, Creep = 1.9f, DiveSpeed = 9.5f, DiveTime = 0.46f, DiveGap = 1.3f;
    public float X, Z, Y, Vx, Vz, Yaw, Stamina = 1, Winded, Crouch, Safe = 2.5f, DiveLeft, DiveWait, Under, Moved; public bool Alive = true, Aboard; public int Flares = 2;
    public float MoveX, MoveZ; public bool WantSprint, WantCrouch, WantDive, WantUse, WantFlare; public float FlareYaw;
    public float Speed => MathF.Sqrt(Vx * Vx + Vz * Vz);
    /// <summary>How far off it is noticed: a sprinting figure catches the eye, a still one less, a crouching one least.</summary>
    public float Loud => Speed > 5 ? 1.2f : Crouch > 0.5f ? (Speed < 0.5f ? 0.55f : 0.65f) : Speed < 0.5f ? 0.75f : 1;
}
public enum Hunt { Feed, Search, Lured, Stare, Chase }

/// <summary>SURVIVAL: a person against monsters (web: js/escape.js and survivalAI in js/survivor.js). They eat and grow, but only to a size that still cares for people. After a quiet while one of them comes to look, near but not exactly
/// where the person is. Only what it SEES starts a chase; it stands and roars first, and it runs hardly faster than a person sprints: corners save you, not legs. Ways out: a car alarm, a flare, a manhole. When the clock runs out a helicopter lands.</summary>
public sealed class Survival : ISystem
{
    public const float Early = 34, StareTime = 1.9f, PaceWary = 7.2f, PaceKeen = 8.4f, Blind = 8, TireWary = 8, TireKeen = 15, /* the last two: seconds until it is tired of running after a mouthful; */ /* m/s after a person, by appetite; seconds before one that has lost you can notice you again */ LookTime = 2.6f, AlarmTime = 13, HearCar = 170, FlareTime = 11, SeeFlare = 230, FlareThrow = 32, LidWait = 26, UnderTime = 2.3f, UseReach = 2.6f, RescueTime = 45, BoardReach = 5, HardR = 26;
    public sealed class Hunter { public Monster M; public Hunt State; public float X, Z, T, Until, SeenAt, Cap, BlindTill; public int Leg; internal readonly Forage Food = new(); }
    public readonly World World; public readonly Setup Setup; public readonly ICover Cover; public readonly Person Person = new(); public readonly List<Hunter> Hunters = new(); public readonly List<Spot> Spots = new(); public readonly List<Notice> Notices = new(64);
    public float Elapsed, Rescue = -1, LandX, LandZ; public Ending Ending; public bool Escaped; public int Searches, Chases, Shaken, Alarms, FlaresThrown, Lids; public float Nearest = 1e9f;
    float quiet, wait, think, lidWait; readonly float hungry;
    public bool Open => Elapsed >= Setup.Truce;
    public bool LidReady => lidWait <= 0;

    public Survival(World w, Setup s, ICover cover)
    {
        World = w; Setup = s; Cover = cover; hungry = s.Appetite; var I = w.Island; float a0 = w.Rng.Range(0, Num.Tau); int n = s.Rivals.Count;
        /* in a street, about a minute's walk from the shore where the first one lands */
        float best = 1e9f; for (int i = 0; i < 200; i++) { float x = w.Rng.Range(-I.R0, I.R0), z = MathF.Round(w.Rng.Range(-I.R0, I.R0) / Scatter.Block) * Scatter.Block, a = MathF.Atan2(z, x), q = MathF.Sqrt(x * x + z * z) / I.CoastAt(a), v = MathF.Abs(q - 0.55f) * 100 + 45 * MathF.Max(0, MathF.Abs(Num.AngDiff(a0, a)) - 0.25f); if (v < best && !cover.Solid(x, I.HeightAt(x, z) + 1, z)) { best = v; Person.X = x; Person.Z = z; } }
        Person.Y = I.HeightAt(Person.X, Person.Z);
        for (int i = 0; i < n; i++) { float a = a0 + i * Num.Tau / n, d = I.CoastAt(a) - 12; var m = w.Add(new Monster(s.Rivals[i].Species, MathF.Cos(a) * d, MathF.Sin(a) * d, s.StartR * s.Rivals[i].Size, a + MathF.PI)); Hunters.Add(new Hunter { M = m }); }
        w.Systems.Add(this);
    }
    /// <summary>Until the city lane hands over its own: cars and lids along the streets of the stand-in town.</summary>
    public void FillSpots() { var I = World.Island; var r = World.Rng; for (float x = -I.R0; x < I.R0; x += Scatter.Block) for (float z = -I.R0; z < I.R0; z += Scatter.Block) { if (I.Inland(x, z) < 40) continue; for (int k = 0; k < 2; k++) if (r.Chance(0.75f)) Spots.Add(new Spot { Kind = r.Chance(0.12f) ? SpotKind.RescueCar : SpotKind.Car, X = x + r.Range(8, 56), Z = z + 4 }); if (r.Chance(0.5f)) Spots.Add(new Spot { Kind = SpotKind.Lid, X = x, Z = z + r.Range(8, 56) }); } }
    void Tell(News n, int who = -1, float v = 0) { if (Notices.Count < 512) Notices.Add(new Notice(Elapsed, n, who, -1, v)); }
    float Quiet => hungry < 0.4f ? 60 : hungry > 0.8f ? 20 : 36;

    public void Step(World w, float dt)
    {
        if (Ending != Ending.None) return; Elapsed += dt; Walk(dt); if ((think -= dt) <= 0) { Think(0.25f); think = 0.25f; }
        foreach (var h in Hunters) Drive(h, dt);
        if (!Person.Alive) { End(Ending.Lost); return; }
        if (Rescue < 0) { if (Elapsed >= Setup.Length) { Rescue = RescueTime; Land(); Tell(News.Rescue); } return; }
        Rescue -= dt; float dx = LandX - Person.X, dz = LandZ - Person.Z; if (Rescue < RescueTime - 14 && dx * dx + dz * dz < BoardReach * BoardReach && Person.Under <= 0) { Person.Aboard = Escaped = true; End(Ending.Won); } else if (Rescue <= 0) End(Ending.Won);
    }
    void End(Ending e) { Ending = e; Tell(News.End, -1, (int)e); }
    /// <summary>45 to 120 m off, as far from the monsters as there is.</summary>
    void Land() { float bs = -1e9f; var r = World.Rng; for (int i = 0; i < 80; i++) { float a = r.Range(0, Num.Tau), d = r.Range(45, 120), x = MathF.Round((Person.X + MathF.Cos(a) * d) / Scatter.Block) * Scatter.Block, z = Person.Z + MathF.Sin(a) * d; if (World.Island.Inland(x, z) < 25 || Cover.Solid(x, World.Island.HeightAt(x, z) + 1, z)) continue; float s = 8 * r.Next(); foreach (var h in Hunters) s += 0.25f * MathF.Min(140, Dist(h.M, x, z)); if (s > bs) { bs = s; LandX = x; LandZ = z; } } }
    static float Dist(Monster m, float x, float z) => MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z));

    // ---- the person
    void Walk(float dt)
    {
        var p = Person; p.Safe -= dt; p.DiveWait -= dt; lidWait -= dt; if (p.Under > 0) { p.Under -= dt; p.Stamina = MathF.Min(1, p.Stamina + 0.3f * dt); return; }
        float l = MathF.Sqrt(p.MoveX * p.MoveX + p.MoveZ * p.MoveZ), ix = l > 0.05f ? p.MoveX / l : 0, iz = l > 0.05f ? p.MoveZ / l : 0; p.Crouch = Num.Damp(p.Crouch, p.WantCrouch ? 1 : 0, 9, dt);
        bool sprint = p.WantSprint && l > 0.05f && !p.WantCrouch && p.Winded <= 0 && p.Stamina > 0.02f; if (sprint) { p.Stamina -= 0.2f * dt; if (p.Stamina <= 0.02f) p.Winded = 1.6f; } else { p.Winded -= dt; p.Stamina = MathF.Min(1, p.Stamina + (l > 0.05f ? 0.1f : 0.17f) * dt); }
        if (p.WantDive && p.DiveWait <= 0) { p.DiveLeft = Person.DiveTime; p.DiveWait = Person.DiveGap; p.Safe = MathF.Max(p.Safe, 0.38f); } p.WantDive = false; float sp = p.DiveLeft > 0 ? Person.DiveSpeed : p.WantCrouch ? Person.Creep : sprint ? Person.Sprint : Person.Run; p.DiveLeft -= dt;
        p.Vx = Num.Damp(p.Vx, ix * sp, 11, dt); p.Vz = Num.Damp(p.Vz, iz * sp, 11, dt); float nx = p.X + p.Vx * dt, nz = p.Z + p.Vz * dt; if (Cover.Solid(nx, p.Y + 1, p.Z) || World.Island.HeightAt(nx, p.Z) < 0.2f) nx = p.X; if (Cover.Solid(nx, p.Y + 1, nz) || World.Island.HeightAt(nx, nz) < 0.2f) nz = p.Z;
        p.Moved += MathF.Abs(nx - p.X) + MathF.Abs(nz - p.Z); p.X = nx; p.Z = nz; p.Y = World.Island.HeightAt(nx, nz); if (l > 0.05f) p.Yaw = MathF.Atan2(ix, iz);
        if (p.WantUse) Use(); if (p.WantFlare) Throw(); p.WantUse = p.WantFlare = false;
    }
    /// <summary>The nearest thing the person could use from here, or -1.</summary>
    public int InReach() { int b = -1; float bd = UseReach; for (int i = 0; i < Spots.Count; i++) { var s = Spots[i]; if (s.Used || s.Kind == SpotKind.Lid && lidWait > 0) continue; float d = MathF.Sqrt((s.X - Person.X) * (s.X - Person.X) + (s.Z - Person.Z) * (s.Z - Person.Z)); if (d < bd) { bd = d; b = i; } } return b; }
    void Use()
    {
        int i = InReach(); if (i < 0) return; var s = Spots[i]; if (s.Kind == SpotKind.RescueCar) { s.Used = true; Spots[i] = s; Person.Flares = Math.Min(5, Person.Flares + 1); return; }
        if (s.Kind == SpotKind.Car) { s.Used = true; Spots[i] = s; Alarms++; Lure(s.X, s.Z, HearCar, AlarmTime); return; }
        int best = -1; float bs = -1e9f; for (int k = 0; k < Spots.Count; k++) { var q = Spots[k]; if (q.Kind != SpotKind.Lid) continue; float d = MathF.Sqrt((q.X - s.X) * (q.X - s.X) + (q.Z - s.Z) * (q.Z - s.Z)); if (d < 45 || d > 150) continue; float v = -0.1f * d + 8 * World.Rng.Next(); foreach (var h in Hunters) v += 0.5f * MathF.Min(140, Dist(h.M, q.X, q.Z)); if (v > bs) { bs = v; best = k; } }
        if (best < 0) return; Lids++; lidWait = LidWait; Person.Under = UnderTime; Person.Safe = UnderTime + 1.2f; Person.X = Spots[best].X; Person.Z = Spots[best].Z; Person.Y = World.Island.HeightAt(Person.X, Person.Z); Person.Vx = Person.Vz = 0; foreach (var h in Hunters) if (h.State is Hunt.Chase or Hunt.Stare) Lose(h);
    }
    void Throw() { if (Person.Flares <= 0) return; Person.Flares--; FlaresThrown++; float s = MathF.Sin(Person.FlareYaw), c = MathF.Cos(Person.FlareYaw), d = 6; while (d < FlareThrow && !Cover.Solid(Person.X + s * d, Person.Y + 1.4f + 5 * MathF.Sin(MathF.PI * d / FlareThrow), Person.Z + c * d)) d += 2; Lure(Person.X + s * d, Person.Z + c * d, SeeFlare, FlareTime); }
    /// <summary>Whoever hears or sees it goes there, except one that looks at the person this moment and is nearer to them.</summary>
    void Lure(float x, float z, float reach, float time) { foreach (var h in Hunters) { float d = Dist(h.M, x, z); if (d > reach) continue; if (h.State == Hunt.Chase && Elapsed - h.SeenAt < 0.4f && Dist(h.M, Person.X, Person.Z) < 1.3f * d + 2 * h.M.R) continue; if (h.State == Hunt.Chase) Lose(h); h.State = Hunt.Lured; h.X = x; h.Z = z; h.Until = Elapsed + time + 2; Tell(News.Lured, h.M.Id); } }

    // ---- the monsters
    public bool Sees(Monster m)
    {
        var p = Person; if (p.Under > 0) return false; float d = Dist(m, p.X, p.Z), ang = MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(p.X - m.X, p.Z - m.Z))); if (ang > 1.25f && d > 0.9f * m.R + 1.5f) return false;
        return d < MathF.Min(80, (22 + 5 * m.R) * (0.7f + 0.6f * hungry)) * p.Loud && !Cover.Blocks(m.X, m.Y + 1.9f * m.R, m.Z, p.X, p.Y + 1.45f - 0.55f * p.Crouch, p.Z);
    }
    void Lose(Hunter h) { h.State = Hunt.Feed; h.BlindTill = Elapsed + Blind; Shaken++; quiet = 0; wait = Quiet * World.Rng.Range(0.6f, 0.9f); Tell(News.Lost, h.M.Id); }
    void Think(float dt)
    {
        var p = Person; float u = Num.Clamp01(Elapsed / Setup.Length), end = Setup.MonsterGrowth <= 1 ? 6.5f : Setup.MonsterGrowth <= 2 ? 9 : 14; bool busy = false;
        foreach (var h in Hunters)
        {
            var m = h.M; h.Cap = MathF.Max(1.35f * Setup.StartR, Num.Lerp(1.6f * Setup.StartR, MathF.Max(end, 1.6f * Setup.StartR), MathF.Pow(u, 0.75f))); m.GrowthMul = Setup.MonsterGrowth * Math.Clamp(3 * (1.12f - m.R / h.Cap), 0.004f, 1); Nearest = MathF.Min(Nearest, Dist(m, p.X, p.Z));
            bool can = Open && Elapsed > h.BlindTill && m.R > 1.3f * Person.BodyR && m.R < HardR, sees = (can || h.State is Hunt.Chase or Hunt.Stare) && Sees(m);
            if (h.State is Hunt.Chase or Hunt.Stare) { busy = true; if (sees) { h.X = p.X; h.Z = p.Z; h.SeenAt = Elapsed; } else if (h.State == Hunt.Chase && (Dist(m, h.X, h.Z) < 0.8f * m.R + 1 || Elapsed - h.SeenAt > 5)) Lose(h); }
            else { busy |= h.State == Hunt.Search; if (sees && World.Rng.Chance(hungry * 0.5f * (h.State == Hunt.Search ? 1.6f : h.State == Hunt.Lured ? 0.35f : MathF.Min(1, 8 / m.R)))) { h.State = Hunt.Stare; h.T = StareTime; h.X = p.X; h.Z = p.Z; h.SeenAt = Elapsed; Chases++; Tell(News.Spotted, m.Id); } }
        }
        if (busy || Elapsed < Setup.Truce - Early) { quiet = 0; return; } if ((quiet += dt) < wait) return; Hunter b = null; float bd = 1e9f; foreach (var h in Hunters) { float d = Dist(h.M, p.X, p.Z); if (h.State == Hunt.Feed && h.M.R > 1 && h.M.R < HardR && d < bd) { bd = d; b = h; } }
        if (b == null) return; Searches++; b.Leg = 0; b.State = Hunt.Search; Lead(b); wait = Quiet;
    }
    /// <summary>The next spot of a search: beside the person, later ones nearer.</summary>
    void Lead(Hunter h) { for (int i = 0; i < 10; i++) { float a = World.Rng.Range(0, Num.Tau), r = World.Rng.Range(15, 27) * (1 - 0.18f * h.Leg) + 0.6f * h.M.R; h.X = Person.X + MathF.Sin(a) * r; h.Z = Person.Z + MathF.Cos(a) * r; if (World.Island.HeightAt(h.X, h.Z) > 0.3f && !Cover.Solid(h.X, World.Island.HeightAt(h.X, h.Z) + 1.2f, h.Z)) break; } h.T = 0; h.Until = Elapsed + 14 + Dist(h.M, h.X, h.Z) / MathF.Max(1, 0.5f * h.M.Speed); }
    void Drive(Hunter h, float dt)
    {
        var m = h.M; m.SpeedMul = 1; m.In.Run = false; switch (h.State)
        {
            case Hunt.Feed: h.Food.Go(World, m); break;
            case Hunt.Stare: Forage.Head(m, h.X, h.Z); m.In.MoveX *= 0.06f; m.In.MoveZ *= 0.06f; if ((h.T -= dt) <= 0) { h.State = Hunt.Chase; h.T = Num.Lerp(TireWary, TireKeen, hungry); } break;
            case Hunt.Chase: m.SpeedMul = MathF.Min(1, Num.Lerp(PaceWary, PaceKeen, hungry) / m.Speed); Forage.Head(m, h.X, h.Z); if ((h.T -= dt) <= 0) { Lose(h); break; } if (Person.Under <= 0 && Person.Safe <= 0 && Dist(m, Person.X, Person.Z) < m.R + 0.45f) { Person.Alive = false; Tell(News.Swallowed, m.Id); } break;
            default:
                bool there = Dist(m, h.X, h.Z) < 0.9f * m.R + 2; if (there) { m.In.MoveX = MathF.Sin(m.Yaw + 0.9f) * 0.06f; m.In.MoveZ = MathF.Cos(m.Yaw + 0.9f) * 0.06f; h.T += dt; } else Forage.Head(m, h.X, h.Z);
                if (Elapsed > h.Until) { h.State = Hunt.Feed; quiet = 0; wait = Quiet * World.Rng.Range(0.8f, 1.2f); } else if (h.State == Hunt.Search && h.T > LookTime) { if (++h.Leg >= (Searches < 2 ? 1 : hungry > 0.8f ? 3 : 2)) { h.State = Hunt.Feed; quiet = 0; } else Lead(h); } break;
        }
    }
}

/// <summary>Plays the person for tests and balance: stands about near a way out, goes round the corner when somebody comes, uses what it has when it is chased. Skill 0 only stands there.</summary>
public sealed class Runner
{
    readonly Survival g; readonly float skill; readonly Rng rnd; float think, tx, tz; bool go, sprint;
    public Runner(Survival s, float skill, uint seed) { g = s; this.skill = skill; rnd = new Rng(seed * 17 + 3); }
    public void Step(float dt)
    {
        var p = g.Person; if (skill <= 0) return; if ((think -= dt) > 0) { Move(); return; } think = 0.6f - 0.4f * skill; Survival.Hunter worst = null; float wd = 1e9f; foreach (var h in g.Hunters) { float d = D(h.M); if (h.State is Hunt.Chase or Hunt.Stare) d *= 0.3f; else if (h.State == Hunt.Search) d *= 0.6f; if (d < wd) { wd = d; worst = h; } }
        bool chased = worst != null && worst.State is Hunt.Chase or Hunt.Stare, near = worst != null && wd < 25 + 25 * skill; go = false; sprint = chased; p.WantCrouch = false;
        if (g.Rescue >= 0) { go = true; tx = g.LandX; tz = g.LandZ; sprint = g.Rescue < 30; }
        int s = g.InReach(); if ((chased || near && worst.State == Hunt.Search) && s >= 0 && rnd.Chance(0.4f + 0.6f * skill)) p.WantUse = true;
        if (chased && p.Flares > 0 && D(worst.M) > 1.5f * worst.M.R + 3 && rnd.Chance(0.35f * skill)) { p.WantFlare = true; p.FlareYaw = MathF.Atan2(worst.M.X - p.X, worst.M.Z - p.Z) + 1.9f; }
        if (chased && D(worst.M) < 1.6f * worst.M.R + 2.5f && rnd.Chance(skill)) p.WantDive = true;
        if (near || chased) { float best = -1e9f; for (int i = 0; i < 16; i++) for (int k = 1; k < 4; k++) { float a = i * Num.Tau / 16, r = 11 * k, x = p.X + MathF.Sin(a) * r, z = p.Z + MathF.Cos(a) * r; if (g.World.Island.HeightAt(x, z) < 0.4f || g.Cover.Solid(x, p.Y + 1, z)) continue; float v = 0.6f * MathF.Sqrt((x - worst.M.X) * (x - worst.M.X) + (z - worst.M.Z) * (z - worst.M.Z)) - 0.25f * r; if (g.Cover.Blocks(worst.M.X, worst.M.Y + 1.9f * worst.M.R, worst.M.Z, x, p.Y + 1.2f, z)) v += 22 * skill + 8; if (g.Cover.Blocks(p.X, p.Y + 1, p.Z, x, p.Y + 1, z)) v -= 25; if (g.Rescue >= 0) v -= 0.5f * MathF.Sqrt((x - g.LandX) * (x - g.LandX) + (z - g.LandZ) * (z - g.LandZ)); v += 6 * (1 - skill) * rnd.Next(); if (v > best) { best = v; tx = x; tz = z; } } go = true; if (chased && skill > 0.3f) ToLid(40); }
        else if (!go) { if (InLid() > 6) go = ToLid(120); p.WantCrouch = !go; }
        Move();
        float D(Monster m) => MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z));
        float InLid() { float b = 1e9f; foreach (var q in g.Spots) if (q.Kind != SpotKind.RescueCar && !q.Used) b = MathF.Min(b, MathF.Abs(q.X - p.X) + MathF.Abs(q.Z - p.Z)); return b; }
        bool ToLid(float far) { float b = far; bool ok = false; foreach (var q in g.Spots) { if (q.Used || q.Kind == SpotKind.RescueCar || chased && q.Kind != SpotKind.Lid || q.Kind == SpotKind.Lid && !g.LidReady) continue; float d = MathF.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z)); if (chased && MathF.Sqrt((q.X - worst.M.X) * (q.X - worst.M.X) + (q.Z - worst.M.Z) * (q.Z - worst.M.Z)) < 1.3f * d + worst.M.R) continue; /* it would be there first */ if (d < b && !g.Cover.Blocks(p.X, p.Y + 1, p.Z, q.X, p.Y + 1, q.Z)) { b = d; tx = q.X; tz = q.Z; ok = true; } } return ok; }
        void Move() { float dx = tx - p.X, dz = tz - p.Z; bool m = go && dx * dx + dz * dz > 1.5f; p.MoveX = m ? dx : 0; p.MoveZ = m ? dz : 0; p.WantSprint = sprint && p.Stamina > 0.1f; }
    }
}
