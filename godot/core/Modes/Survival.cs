using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Modes;

public enum SpotKind : byte { Car, RescueCar, Lid }
public struct Spot { public SpotKind Kind; public float X, Z; public bool Used; }

/// <summary>One person on foot (web: tick in js/survivor.js). Metres and seconds.</summary>
public sealed class Person
{
    public const float Height = 1.75f, BodyR = 0.76f, Run = 4.3f, Sprint = 7.6f, Creep = 1.9f, DiveSpeed = 9.5f, DiveTime = 0.46f, DiveGap = 1.3f;
    public float X, Z, Y, Vx, Vz, Yaw, Stamina = 1, Winded, Crouch, Safe = 2.5f, DiveLeft, DiveWait, Under, Moved; public bool Alive = true, Aboard; public int Flares = 2; public float LidWait; public int No;
    /// <summary>Two or more: knocked down it can only wait, Bleed seconds long; a friend beside it who holds the use key (Holds) helps it up: Help runs from 0 to 1. Gone: its player has left.</summary>
    public bool Down, Holds, Gone; public float Bleed, Help; public int Falls, Helped;
    /// <summary>Somebody a monster can still find.</summary>
    /// <summary>Seconds on one spot. Who stays is smelled out: a search goes straight there (standing at one corner for four minutes was worth three stars).</summary>
    public float Stays; internal float StayX, StayZ;
    public bool Here => Alive && !Aboard && !Gone;
    public float MoveX, MoveZ; /* only with a maker (Maker/Hands.cs): metres a second upward while it is in the air, the height it fell from; jump and throw; where the eyes look */ public float Vy, From, AimYaw, AimPitch; public bool Air, WantJump, WantThrow; public bool WantSprint, WantCrouch, WantDive, WantUse, WantFlare; public float FlareYaw;
    public float Speed => MathF.Sqrt(Vx * Vx + Vz * Vz);
    /// <summary>How far off it is noticed: a sprinting figure catches the eye, a still one less, a crouching one least.</summary>
    public float Loud => Speed > 5 ? 1.2f : Crouch > 0.5f ? (Speed < 0.5f ? 0.55f : 0.65f) : Speed < 0.5f ? 0.75f : 1;
}
public enum Hunt { Feed, Search, Lured, Stare, Chase, /* only with a maker (Maker/Maker.cs): caught, driven off */ Held, Gone }

/// <summary>SURVIVAL: a person against monsters (web: js/escape.js and survivalAI in js/survivor.js). They eat and grow, but only to a size that still cares for people. After a quiet while one of them comes to look, near but not exactly
/// where the person is. Only what it SEES starts a chase; it stands and roars first, and it runs hardly faster than a person sprints: corners save you, not legs. Ways out: a car alarm, a flare, a manhole. When the clock runs out a helicopter lands.</summary>
public sealed class Survival : ISystem
{
    public const float Early = 34, StareTime = 1.9f, PaceWary = 7.2f, PaceKeen = 8.0f, Blind = 8, TireWary = 8, TireKeen = 15, /* the last two: seconds until it is tired of running after a mouthful; */ /* m/s after a person, by appetite; seconds before one that has lost you can notice you again */ LookTime = 2.6f, AlarmTime = 13, HearCar = 170, FlareTime = 11, SeeFlare = 230, FlareThrow = 32, LidWait = 26, UnderTime = 2.3f, UseReach = 2.6f, RescueTime = 45, BoardReach = 5, HardR = 26, StaysLong = 40, /* together: seconds a friend has to come, seconds of help, metres, health of nobody: a person is up or down */ BleedTime = 30, HelpTime = 3, HelpReach = 2.4f;
    public sealed class Hunter { public Monster M; public Hunt State; public float X, Z, T, Until, SeenAt, Cap, BlindTill, /* seconds it still hurries to something new (Maker) */ Rush; public int Leg; /* whom it is after: place in People */ public int Prey; /* a player's keys drive it (online, with a maker); how many it has eaten */ public bool Played; public int Ate; internal readonly Forage Food = new() { Eats = true }; internal readonly Ai.Steer Way = new(); }
    public readonly World World; public readonly Setup Setup; public readonly ICover Cover; /* who sees whom, for all monsters */ public readonly Sight Sight; public readonly List<Person> People = new(); /// <summary>the first one; alone: the player</summary>
    public Person Person => People[0]; public readonly List<Hunter> Hunters = new(); public readonly List<Spot> Spots = new(); public readonly List<Notice> Notices = new(64);
    public float Elapsed, Rescue = -1, LandX, LandZ; /* the last flare and the last car that rang: for the picture */ public float FlareX, FlareZ, FlareAt = -99, AlarmX, AlarmZ, AlarmAt = -99; /// <summary>online, on a guest: it only shows what the host tells (core/Net)</summary>
    public bool Follows; /// <summary>nothing moves yet: people are still coming</summary>
    public bool Waits; public Ending Ending; public bool Escaped; public int Searches, Chases, Shaken, Alarms, FlaresThrown, Lids; public float Nearest = 1e9f;
    /// <summary>The person can make things (Maker/Maker.cs); null in the Survival that was always there.</summary>
    public Maker Maker; /// <summary>One of the players is the monster (online): what it perceives; null otherwise.</summary>
    public Prey Prey; public bool Hunted;
    float quiet, wait, think; readonly float hungry; readonly List<(Person p, float d)> order = new();
    public bool Open => Elapsed >= Setup.Truce;
    public bool LidReady => Person.LidWait <= 0;

    public Survival(World w, Setup s, ICover cover)
    {
        World = w; Setup = s; Cover = cover; Sight = new Sight(this); hungry = s.Appetite; People.Add(new Person()); var I = w.Island; float a0 = w.Rng.Range(0, Num.Tau); int n = s.Rivals.Count;
        /* in a street, about a minute's walk from the shore where the first one lands */
        float best = 1e9f; for (int i = 0; i < 200; i++) { float x = w.Rng.Range(-I.R0, I.R0), z = MathF.Round(w.Rng.Range(-I.R0, I.R0) / Scatter.Block) * Scatter.Block, a = MathF.Atan2(z, x), q = MathF.Sqrt(x * x + z * z) / I.CoastAt(a), v = MathF.Abs(q - 0.55f) * 100 + 45 * MathF.Max(0, MathF.Abs(Num.AngDiff(a0, a)) - 0.25f); if (v < best && !cover.Solid(x, I.HeightAt(x, z) + 1, z)) { best = v; Person.X = x; Person.Z = z; } }
        Person.Y = I.HeightAt(Person.X, Person.Z);
        for (int i = 0; i < n; i++) { float a = a0 + i * Num.Tau / n, d = I.CoastAt(a) - 12; var m = w.Add(new Monster(s.Rivals[i].Species, MathF.Cos(a) * d, MathF.Sin(a) * d, s.StartR * s.Rivals[i].Size, a + MathF.PI)); Hunters.Add(new Hunter { M = m }); }
        w.Systems.Add(this);
    }
    /// <summary>Another one, beside the first (web: freeSpot in js/coop.js).</summary>
    public Person Join()
    {
        var p = new Person { No = People.Count }; People.Add(p); Beside(p); return p;
    }
    public void Beside(Person p)
    {
        var o = Person; p.X = o.X; p.Z = o.Z; for (int i = 0; i < 24; i++) { float r = 1.6f + 0.8f * (i / 8), a = i * Num.Tau / 8 + 0.4f + p.No, x = o.X + MathF.Cos(a) * r, z = o.Z + MathF.Sin(a) * r; if (World.Island.HeightAt(x, z) < 0.3f || Cover.Solid(x, World.Island.HeightAt(x, z) + 1, z) || Cover.Blocks(o.X, World.Island.HeightAt(o.X, o.Z) + 1, o.Z, x, World.Island.HeightAt(x, z) + 1, z)) continue; bool free = true; foreach (var q in People) free &= q == p || MathF.Abs(q.X - x) + MathF.Abs(q.Z - z) > 1; if (free) { p.X = x; p.Z = z; break; } }
        p.Y = World.Island.HeightAt(p.X, p.Z); p.Yaw = o.Yaw;
    }
    Town town;
    /// <summary>In the real town: the person stands in a street, cars at the kerbs and lids in the middle of the streets can be used, the helicopter lands in a street. The same for the same seed.</summary>
    public void Settle(Town real, uint seed)
    {
        town = real; var p = Person; if (Setup.Quarter == 1) { p.X = 40 * MathF.Sin(seed); p.Z = 40 * MathF.Cos(seed * 1.7f); foreach (var h in Hunters) { float a = MathF.Atan2(h.M.Z, h.M.X), d = MathF.Min(190, 0.6f * World.Island.CoastAt(a)); h.M.X = h.M.PrevX = MathF.Cos(a) * d; h.M.Z = h.M.PrevZ = MathF.Sin(a) * d; h.M.Y = h.M.PrevY = World.Island.HeightAt(h.M.X, h.M.Z); } } Street(ref p.X, ref p.Z, 5); p.Y = World.Island.HeightAt(p.X, p.Z); if (Setup.Peace) foreach (var h in Hunters) { h.State = Hunt.Gone; h.M.X = h.M.PrevX = 9000; h.M.Z = h.M.PrevZ = 9000; h.M.GrowthMul = 0; } else if (Setup.Makes && !Setup.Grows) foreach (var h in Hunters) { /* with a maker nobody waits long: it prowls two streets away */ float dx = h.M.X - p.X, dz = h.M.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 95) continue; float x = p.X + dx / d * 95, z = p.Z + dz / d * 95; Street(ref x, ref z, 0); h.M.X = h.M.PrevX = x; h.M.Z = h.M.PrevZ = z; h.M.Y = h.M.PrevY = World.Island.HeightAt(x, z); } var r = new Rng(seed + 91); for (int row = 0; row < Town.Rows; row++) for (int c = 0; c < Town.Cols; c++)
            {
                if (town.At(c, row) == 0) continue; float x0 = Town.ColX(c), kerb = Town.RowZ(row) - 1.6f; for (int k = 0; k < 3; k++) if (r.Chance(0.7f)) Spots.Add(new Spot { Kind = r.Chance(0.12f) ? SpotKind.RescueCar : SpotKind.Car, X = x0 + 8 + 26 * k + r.Range(0, 18), Z = kerb }); if (r.Chance(0.7f)) Spots.Add(new Spot { Kind = SpotKind.Lid, X = x0 + r.Range(8, 80), Z = kerb - 6.4f });
            }
    }
    /// <summary>The nearest place in a street of the town, off metres beside its middle (they run along x at every PitchZ).</summary>
    void Street(ref float x, ref float z, float off)
    {
        float x0 = x, z0 = z, best = 1e9f; for (int k = -Town.HalfRows; k <= Town.HalfRows; k++) for (int c = 0; c < Town.Cols; c++) { if (town.At(c, k + Town.HalfRows) == 0 && town.At(c, k + Town.HalfRows - 1) == 0) continue; float q = k * Town.PitchZ + off, w = Math.Clamp(x0, Town.ColX(c) + 6, Town.ColX(c) + Town.BlockW - 6), d = MathF.Sqrt((w - x0) * (w - x0) + (q - z0) * (q - z0)); if (d < best && !town.Solid(w, World.Island.HeightAt(w, q) + 1, q)) { best = d; x = w; z = q; } }
    }
    /// <summary>Until the city lane hands over its own: cars and lids along the streets of the stand-in town.</summary>
    public void FillSpots() { var I = World.Island; var r = World.Rng; for (float x = -I.R0; x < I.R0; x += Scatter.Block) for (float z = -I.R0; z < I.R0; z += Scatter.Block) { if (I.Inland(x, z) < 40) continue; for (int k = 0; k < 2; k++) if (r.Chance(0.75f)) Spots.Add(new Spot { Kind = r.Chance(0.12f) ? SpotKind.RescueCar : SpotKind.Car, X = x + r.Range(8, 56), Z = z + 4 }); if (r.Chance(0.5f)) Spots.Add(new Spot { Kind = SpotKind.Lid, X = x, Z = z + r.Range(8, 56) }); } }
    void Tell(News n, int who = -1, float v = 0, int whom = -1) { if (Notices.Count < 512) Notices.Add(new Notice(Elapsed, n, who, whom, v)); }
    float Quiet => Maker != null ? 5 : hungry < 0.4f ? 60 : hungry > 0.8f ? 20 : 36;

    public void Step(World w, float dt)
    {
        if (Follows || Waits || Ending != Ending.None) return; Elapsed += dt; foreach (var p in People) { if (!p.Here) continue; if (Several) Hurt(p, dt); bool below = p.Under > 0; Walk(p, dt); if (below) continue; if (p.WantUse) Use(p); if (p.WantFlare) Throw(p); p.WantUse = p.WantFlare = false; } if ((think -= dt) <= 0) { Think(0.25f); think = 0.25f; }
        foreach (var p in People) { float sx = p.X - p.StayX, sz = p.Z - p.StayZ; if (sx * sx + sz * sz > 14 * 14) { p.StayX = p.X; p.StayZ = p.Z; p.Stays = 0; } else if (Open) p.Stays += dt; }
        foreach (var h in Hunters) { Drive(h, dt); if (h.M.Alive && !h.Played && !(h.State == Hunt.Feed && h.Food.AtHouse)) h.Way.Bend(World, h.M); /* round the houses: without it one stood before a wall for minutes and "searched" */ }
        bool any = false, left = false; foreach (var p in People) { any |= p.Alive && !p.Gone; left |= p.Here; } if (!any) { End(Ending.Lost); return; }
        if (Setup.Peace) return; if (Rescue < 0) { if (Elapsed >= Setup.Length) { Rescue = RescueTime; Land(); if (town != null) Street(ref LandX, ref LandZ, 0); Tell(News.Rescue); } return; }
        Rescue -= dt; foreach (var p in People) { float dx = LandX - p.X, dz = LandZ - p.Z; if (p.Here && !p.Down && Rescue < RescueTime - 14 && dx * dx + dz * dz < BoardReach * BoardReach && p.Under <= 0) { p.Aboard = Escaped = true; left = false; foreach (var q in People) left |= q.Here; } } if (!left || Rescue <= 0) End(Ending.Won);   // it waits for whoever can still come
    }
    /// <summary>Together only: a monster that walks over somebody it does not hunt knocks them down; a friend helps them up (web: js/coop.js).</summary>
    void Hurt(Person p, float dt)
    {
        if (!p.Down)
        {
            if (p.Safe > 0 || p.Under > 0 || Maker?.Doings.Riding(p.No) != null) return; foreach (var h in Hunters) if (h.M.Alive && h.State is not (Hunt.Chase or Hunt.Stare) && h.M.R > 1.3f * Person.BodyR && h.M.SpeedNow > 0.5f && Dist(h.M, p.X, p.Z) < 0.75f * h.M.R + 0.3f) { p.Down = true; p.Bleed = BleedTime; p.Help = 0; p.Falls++; p.DiveLeft = 0; Tell(News.Down, p.No); break; } return;
        }
        p.MoveX = p.MoveZ = 0; p.WantUse = p.WantFlare = p.WantDive = p.WantSprint = false; Person by = null; foreach (var q in People) if (q != p && q.Here && !q.Down && q.Holds && q.Under <= 0 && (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) < HelpReach * HelpReach) by = q;
        if (by != null) { p.Help += dt / HelpTime; if (p.Help >= 1) { p.Down = false; p.Help = p.Bleed = 0; p.Safe = 1.5f; by.Helped++; Tell(News.Up, p.No); } return; }   /* a friend at your side stops the clock */
        p.Help = MathF.Max(0, p.Help - 2 * dt / HelpTime); if ((p.Bleed -= dt) <= 0) { p.Alive = false; Tell(News.Died, p.No); }
    }
    /// <summary>The player has gone home (or never comes back): nobody looks for this one any more.</summary>
    public void Quit(Person p) { p.Gone = true; foreach (var h in Hunters) if (h.State is Hunt.Chase or Hunt.Stare && h.Prey == p.No) Lose(h); }
    void End(Ending e) { Ending = e; Tell(News.End, -1, (int)e); }
    /// <summary>45 to 120 m off, as far from the monsters as there is.</summary>
    void Land() { float bs = -1e9f; var r = World.Rng; var Person = this.Person; foreach (var q in People) if (q.Here) { Person = q; break; } for (int i = 0; i < 80; i++) { float a = r.Range(0, Num.Tau), d = r.Range(45, 120), x = MathF.Round((Person.X + MathF.Cos(a) * d) / Scatter.Block) * Scatter.Block, z = Person.Z + MathF.Sin(a) * d; if (World.Island.Inland(x, z) < 25 || Cover.Solid(x, World.Island.HeightAt(x, z) + 1, z)) continue; float s = 8 * r.Next(); foreach (var h in Hunters) s += 0.25f * MathF.Min(140, Dist(h.M, x, z)); if (s > bs) { bs = s; LandX = x; LandZ = z; } } }
    static float Dist(Monster m, float x, float z) => MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z));

    // ---- the person
    /// <summary>One step of a person. It changes nothing but the person, so a guest's PC may guess its own ahead.</summary>
    public void Walk(Person p, float dt)
    {
        p.Safe -= dt; p.DiveWait -= dt; p.LidWait -= dt; if (Maker != null && Maker.Carries(p, dt)) return; if (p.Down) { p.Vx = p.Vz = 0; p.DiveLeft = 0; p.WantDive = false; return; } if (p.Under > 0) { p.Under -= dt; p.Stamina = MathF.Min(1, p.Stamina + 0.3f * dt); return; }
        float l = MathF.Sqrt(p.MoveX * p.MoveX + p.MoveZ * p.MoveZ), ix = l > 0.05f ? p.MoveX / l : 0, iz = l > 0.05f ? p.MoveZ / l : 0; p.Crouch = Num.Damp(p.Crouch, p.WantCrouch ? 1 : 0, 9, dt);
        bool sprint = p.WantSprint && l > 0.05f && !p.WantCrouch && p.Winded <= 0 && p.Stamina > 0.02f; if (sprint) { p.Stamina -= 0.2f * dt; if (p.Stamina <= 0.02f) p.Winded = 1.6f; } else { p.Winded -= dt; p.Stamina = MathF.Min(1, p.Stamina + (l > 0.05f ? 0.1f : 0.17f) * dt); }
        if (p.WantDive && p.DiveWait <= 0) { p.DiveLeft = Person.DiveTime; p.DiveWait = Person.DiveGap; p.Safe = MathF.Max(p.Safe, 0.38f); } p.WantDive = false; float sp = p.DiveLeft > 0 ? Person.DiveSpeed : p.WantCrouch ? Person.Creep : sprint ? Person.Sprint : Person.Run; p.DiveLeft -= dt; if (World.Island.HeightAt(p.X, p.Z) < 0.2f) sp *= 0.5f;
        p.Vx = Num.Damp(p.Vx, ix * sp, 11, dt); p.Vz = Num.Damp(p.Vz, iz * sp, 11, dt); float nx = p.X + p.Vx * dt, nz = p.Z + p.Vz * dt; bool walled = Cover.Solid(p.X, p.Y + 1, p.Z), wet = World.Island.HeightAt(p.X, p.Z) < 0.2f; /* put there by a thing it let go of, or by one that fell on it: from there every way is open, or it would never get out again */ bool Bars(float x, float z) => !walled && Cover.Solid(x, p.Y + 1, z) || !wet && World.Island.HeightAt(x, z) < 0.2f;
        if (Bars(nx, p.Z)) nx = p.X; if (Bars(nx, nz)) nz = p.Z;
        p.Moved += MathF.Abs(nx - p.X) + MathF.Abs(nz - p.Z); p.X = nx; p.Z = nz; p.Y = MathF.Max(-0.6f /* it swims */, Maker?.Under(p, nx, nz) ?? World.Island.HeightAt(nx, nz)); if (l > 0.05f) p.Yaw = MathF.Atan2(ix, iz);
    }
    /// <summary>The nearest thing the person could use from here, or -1.</summary>
    public int InReach() => InReach(Person);
    public int InReach(Person me) { int b = -1; float bd = UseReach; for (int i = 0; i < Spots.Count; i++) { var s = Spots[i]; if (s.Used || s.Kind == SpotKind.Lid && me.LidWait > 0) continue; float d = MathF.Sqrt((s.X - me.X) * (s.X - me.X) + (s.Z - me.Z) * (s.Z - me.Z)); if (d < bd) { bd = d; b = i; } } return b; }
    void Use(Person me)
    {
        if (Maker != null && Maker.Use(me)) return; int i = InReach(me); if (i < 0) return; var s = Spots[i]; if (s.Kind == SpotKind.RescueCar) { s.Used = true; Spots[i] = s; me.Flares = Math.Min(5, me.Flares + 1); return; }
        if (s.Kind == SpotKind.Car) { s.Used = true; Spots[i] = s; Alarms++; AlarmX = s.X; AlarmZ = s.Z; AlarmAt = Elapsed; Lure(s.X, s.Z, HearCar, AlarmTime); return; }
        int best = -1; float bs = -1e9f; for (int k = 0; k < Spots.Count; k++) { var q = Spots[k]; if (q.Kind != SpotKind.Lid) continue; float d = MathF.Sqrt((q.X - s.X) * (q.X - s.X) + (q.Z - s.Z) * (q.Z - s.Z)); if (d < 45 || d > 150) continue; float v = -0.1f * d + 8 * World.Rng.Next(); foreach (var h in Hunters) v += 0.5f * MathF.Min(140, Dist(h.M, q.X, q.Z)); if (v > bs) { bs = v; best = k; } }
        if (best < 0) return; Lids++; me.LidWait = LidWait; me.Under = UnderTime; me.Safe = UnderTime + 1.2f; me.X = Spots[best].X; me.Z = Spots[best].Z; me.Y = World.Island.HeightAt(me.X, me.Z); me.Vx = me.Vz = 0; foreach (var h in Hunters) if (h.State is Hunt.Chase or Hunt.Stare && h.Prey == me.No) Lose(h);
    }
    void Throw(Person me) { if (me.Flares <= 0) return; me.Flares--; FlaresThrown++; float s = MathF.Sin(me.FlareYaw), c = MathF.Cos(me.FlareYaw), d = 6; while (d < FlareThrow && !Cover.Solid(me.X + s * d, me.Y + 1.4f + 5 * MathF.Sin(MathF.PI * d / FlareThrow), me.Z + c * d)) d += 2; FlareX = me.X + s * d; FlareZ = me.Z + c * d; FlareAt = Elapsed; Lure(FlareX, FlareZ, SeeFlare, FlareTime); }
    /// <summary>Whoever hears or sees it goes there, except one that looks at the person this moment and is nearer to them.</summary>
    void Lure(float x, float z, float reach, float time) { foreach (var h in Hunters) { if (h.State is Hunt.Held or Hunt.Gone) continue; /* caught or beaten (Maker): a car alarm made it hunt again */ float d = Dist(h.M, x, z); if (d > reach || h.Played) continue; if (h.State == Hunt.Chase && Elapsed - h.SeenAt < 0.4f && Dist(h.M, People[h.Prey].X, People[h.Prey].Z) < 1.3f * d + 2 * h.M.R) continue; if (h.State == Hunt.Chase) Lose(h); h.State = Hunt.Lured; h.X = x; h.Z = z; h.Until = Elapsed + time + 2; Tell(News.Lured, h.M.Id); } }

    // ---- the monsters
    public bool Sees(Monster m) => Sees(m, Person);
    public bool Sees(Monster m, Person p)
    {
        if (p.Under > 0 || !p.Here || Maker != null && Maker.Hides(p, m)) return false; float d = Dist(m, p.X, p.Z), ang = MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(p.X - m.X, p.Z - m.Z))); if (ang > 1.25f && d > 0.9f * m.R + 1.5f) return false;
        return d < MathF.Min(80, (22 + 5 * m.R) * (0.7f + 0.6f * hungry)) * p.Loud && Sight.Open(m, p);
    }
    void Lose(Hunter h) { h.State = Hunt.Feed; h.BlindTill = Elapsed + (Maker != null ? 5 : Blind); Shaken++; quiet = 0; wait = Quiet * World.Rng.Range(0.6f, 0.9f); Tell(News.Lost, h.M.Id); }
    void Think(float dt)
    {
        if (Setup.Peace) return; float u = Num.Clamp01(Elapsed / Setup.Length), end = Setup.Grows ? 4.5f : Setup.Makes ? 1.5f * Setup.StartR : Setup.MonsterGrowth <= 1 ? 6.5f : Setup.MonsterGrowth <= 2 ? 9 : 14; bool busy = false;
        foreach (var h in Hunters)
        {
            var m = h.M; h.Cap = MathF.Max(1.35f * Setup.StartR, Num.Lerp(1.6f * Setup.StartR, MathF.Max(end, 1.6f * Setup.StartR), MathF.Pow(u, 0.75f))); if (Hunted) h.Cap = 1.7f * Setup.StartR; /* at most twice as large by the end of the round: hiding stays possible */ m.GrowthMul = Setup.MonsterGrowth * Math.Clamp(3 * (1.12f - m.R / h.Cap), 0.004f, 1); foreach (var q in People) if (q.Here) Nearest = MathF.Min(Nearest, Dist(m, q.X, q.Z));
            if (h.Played || h.State is Hunt.Held or Hunt.Gone) continue; bool can = Open && Elapsed > h.BlindTill && m.R > 1.3f * Person.BodyR && m.R < HardR; if (h.State is Hunt.Chase or Hunt.Stare) { var p = People[h.Prey]; busy = true; if (Sees(m, p)) { h.X = p.X; h.Z = p.Z; h.SeenAt = Elapsed; } else if (h.State == Hunt.Chase && (Dist(m, h.X, h.Z) < 0.8f * m.R + 1 || Elapsed - h.SeenAt > 5) || !p.Here) Lose(h); continue; }
            busy |= h.State == Hunt.Search; if (!can) continue; order.Clear(); foreach (var q in People) if (q.Here) order.Add((q, Dist(m, q.X, q.Z))); if (order.Count > 1) order.Sort(static (a, b) => a.d.CompareTo(b.d));
            foreach (var (p, _) in order) if (Sees(m, p) && World.Rng.Chance(hungry * 0.5f * (h.State == Hunt.Search ? 1.6f : h.State == Hunt.Lured ? 0.35f : MathF.Min(1, 8 / m.R)))) { h.Prey = p.No; h.State = Hunt.Stare; h.T = StareTime; h.X = p.X; h.Z = p.Z; h.SeenAt = Elapsed; Chases++; Tell(News.Spotted, m.Id, 0, p.No); break; }
        }
        if (busy || Elapsed < Setup.Truce - Early) { quiet = 0; return; } bool stays = false; foreach (var p in People) stays |= p.Here && p.Stays > StaysLong; if ((quiet += stays ? 2 * dt : dt) < wait) return; Hunter b = null; float bd = 1e9f; foreach (var h in Hunters) foreach (var p in People) { if (!p.Here) continue; float d = Dist(h.M, p.X, p.Z); if (h.State == Hunt.Feed && !h.Played && h.M.R > 1 && h.M.R < HardR && d < bd) { bd = d; b = h; b.Prey = p.No; } }
        if (b == null) return; Searches++; b.Leg = 0; b.State = Hunt.Search; Lead(b); wait = Quiet;
    }
    /// <summary>The next spot of a search: beside the person, later ones nearer.</summary>
    /// <summary>The nearest one that is only feeding comes to look for the player now (core/Play/Cheats.cs).</summary>
    public bool Scent() { Hunter b = null; float bd = 1e38f; foreach (var h in Hunters) if (h.M.Alive && h.State is Hunt.Feed or Hunt.Lured && Dist(h.M, Person.X, Person.Z) is var d && d < bd) { bd = d; b = h; } if (b == null) return false; Elapsed = MathF.Max(Elapsed, Setup.Truce); b.Prey = Person.No; Searches++; b.Leg = 0; b.State = Hunt.Search; Lead(b); return true; }
    void Lead(Hunter h) { for (int i = 0; i < 10; i++) { float a = World.Rng.Range(0, Num.Tau), r = World.Rng.Range(15, 27) * (1 - 0.18f * h.Leg) * (People[h.Prey].Stays > StaysLong ? 0.25f : 1) + 0.6f * h.M.R; h.X = People[h.Prey].X + MathF.Sin(a) * r; h.Z = People[h.Prey].Z + MathF.Cos(a) * r; if (World.Island.HeightAt(h.X, h.Z) > 0.3f && !Cover.Solid(h.X, World.Island.HeightAt(h.X, h.Z) + 1.2f, h.Z)) break; } h.T = 0; h.Until = Elapsed + 14 + Dist(h.M, h.X, h.Z) / MathF.Max(1, 0.5f * h.M.Speed); }
    /// <summary>For the maker: one of them goes to a place for a while; one of them loses the person; the last of them is driven off or caught.</summary>
    internal void Lure(Hunter h, float x, float z, float time) { if (h.Played) return; if (h.State is Hunt.Chase or Hunt.Stare) Lose(h); h.State = Hunt.Lured; h.X = x; h.Z = z; h.Until = Elapsed + time + Dist(h.M, x, z) / MathF.Max(2, 0.7f * h.M.Speed); Tell(News.Lured, h.M.Id); }
    internal void Forget(Hunter h, Hunt then = Hunt.Feed) { if (h.State is Hunt.Chase or Hunt.Stare) Lose(h); h.State = then; }
    internal void Finish() => End(Ending.Won);
    /// <summary>More than one person is, or was, in it: then a fallen one can be helped up.</summary>
    bool Several { get { if (Maker == null && !Hunted) return People.Count > 1; int n = 0; foreach (var p in People) if (!p.Gone) n++; return n > 1; } }
    /// <summary>As fast as a hungry one on the hunt while it runs, else a good deal slower: the same on every PC.</summary>
    public static void Pace(Monster m) { m.SpeedMul = 1; m.SpeedMul = MathF.Min(1, PaceKeen / m.Speed) * (m.In.Run ? 1 : 0.75f); }
    /// <summary>A player's monster: it goes where the keys say, and swallows whoever is before its jaws when it bites.</summary>
    void Plays(Hunter h)
    {
        var m = h.M; if (h.State is not (Hunt.Held or Hunt.Gone)) h.State = Hunt.Feed; Pace(m); if (!m.In.Bite || !Open || !m.Alive || m.Downed > 0) return;
        foreach (var p in People) if (p.Here && p.Under <= 0 && p.Safe <= 0 && Dist(m, p.X, p.Z) < m.R + 0.8f && (Prey?.Locked == p.No || MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(p.X - m.X, p.Z - m.Z))) < 1.2f) && (Maker == null || Maker.Open(p, m))) { p.Alive = false; h.Ate++; Tell(News.Swallowed, m.Id, 0, p.No); break; }
    }
    void Drive(Hunter h, float dt)
    {
        if (Maker != null && Maker.Drives(h, dt)) return;
        if (h.Played) { Plays(h); return; } var m = h.M; m.SpeedMul = 1; m.In.Run = false; switch (h.State)
        {
            case Hunt.Feed: h.Food.Go(World, m); break;
            case Hunt.Stare: Forage.Head(m, h.X, h.Z); m.In.MoveX *= 0.06f; m.In.MoveZ *= 0.06f; if ((h.T -= dt) <= 0) { h.State = Hunt.Chase; h.T = Num.Lerp(TireWary, TireKeen, hungry); } break;
            case Hunt.Chase: m.SpeedMul = MathF.Min(1, Num.Lerp(PaceWary, PaceKeen, hungry) / m.Speed); Forage.Head(m, h.X, h.Z); if ((h.T -= dt) <= 0) { Lose(h); break; } if (People[h.Prey] is { Here: true } q && q.Under <= 0 && q.Safe <= 0 && Dist(m, q.X, q.Z) < m.R + 0.45f && (Maker == null || Maker.Open(q, m))) { q.Alive = false; Tell(News.Swallowed, m.Id, 0, q.No); if (People.Count > 1) Lose(h); } break;
            default:
                bool there = Dist(m, h.X, h.Z) < (h.Rush > 0 ? 0.3f * m.R : 0.9f * m.R + 2); if (there) { m.In.MoveX = MathF.Sin(m.Yaw + 0.9f) * 0.06f; m.In.MoveZ = MathF.Cos(m.Yaw + 0.9f) * 0.06f; h.T += dt; } else { Forage.Head(m, h.X, h.Z); if (h.Rush > 0 && h.State == Hunt.Lured) { /* something new: it hurries, and most where nobody sees it */ h.Rush -= dt; m.In.Run = true; float left = Dist(m, h.X, h.Z); m.SpeedMul = left > 60 ? 2.2f : left > 22 ? 1.35f : 1; } }
                if (Elapsed > h.Until) { h.State = Hunt.Feed; quiet = 0; wait = Quiet * World.Rng.Range(0.8f, 1.2f); } else if (h.State == Hunt.Search && h.T > LookTime) { if (++h.Leg >= (Searches < 2 ? 1 : hungry > 0.8f ? 3 : 2)) { h.State = Hunt.Feed; quiet = 0; } else Lead(h); } break;
        }
    }
}

/// <summary>Plays the person for tests and balance: stands about near a way out, goes round the corner when somebody comes, uses what it has when it is chased. Skill 0 only stands there.</summary>
public sealed class Runner
{
    readonly Survival g; readonly Person p; readonly float skill; readonly Rng rnd; float think, tx, tz; bool go, sprint;
    public Runner(Survival s, float skill, uint seed, Person who = null) { g = s; p = who ?? s.Person; this.skill = skill; rnd = new Rng(seed * 17 + 3); }
    public void Step(float dt)
    {
        if (skill <= 0) return; if ((think -= dt) > 0) { Move(); return; } think = 0.6f - 0.4f * skill; Survival.Hunter worst = null; float wd = 1e9f; foreach (var h in g.Hunters) { float d = D(h.M); if (h.State is Hunt.Chase or Hunt.Stare) d *= 0.3f; else if (h.State == Hunt.Search) d *= 0.6f; if (d < wd) { wd = d; worst = h; } }
        bool chased = worst != null && worst.State is Hunt.Chase or Hunt.Stare, near = worst != null && wd < 25 + 25 * skill; go = false; sprint = chased; p.WantCrouch = false;
        p.Holds = false; if (g.People.Count > 1 && !chased && !p.Down) foreach (var q in g.People) if (q != p && q.Here && q.Down) { go = true; tx = q.X; tz = q.Z; sprint = true; p.Holds = (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) < 4; Move(); return; }
        if (g.Rescue >= 0) { go = true; tx = g.LandX; tz = g.LandZ; sprint = g.Rescue < 30; }
        int s = g.InReach(p); if ((chased || near && worst.State == Hunt.Search) && s >= 0 && rnd.Chance(0.4f + 0.6f * skill)) p.WantUse = true;
        if (chased && p.Flares > 0 && D(worst.M) > 1.5f * worst.M.R + 3 && rnd.Chance(0.35f * skill)) { p.WantFlare = true; p.FlareYaw = MathF.Atan2(worst.M.X - p.X, worst.M.Z - p.Z) + 1.9f; }
        if (chased && D(worst.M) < 1.6f * worst.M.R + 2.5f && rnd.Chance(skill)) p.WantDive = true;
        if (near || chased) { float best = -1e9f; for (int i = 0; i < 16; i++) for (int k = 1; k < 4; k++) { float a = i * Num.Tau / 16, r = 11 * k, x = p.X + MathF.Sin(a) * r, z = p.Z + MathF.Cos(a) * r; if (g.World.Island.HeightAt(x, z) < 0.4f || g.Cover.Solid(x, p.Y + 1, z)) continue; float v = 0.6f * MathF.Sqrt((x - worst.M.X) * (x - worst.M.X) + (z - worst.M.Z) * (z - worst.M.Z)) - 0.25f * r; if (g.Cover.Blocks(worst.M.X, worst.M.Y + 1.9f * worst.M.R, worst.M.Z, x, p.Y + 1.2f, z)) v += 22 * skill + 8; if (g.Cover.Blocks(p.X, p.Y + 1, p.Z, x, p.Y + 1, z)) v -= 25; if (g.Rescue >= 0) v -= 0.5f * MathF.Sqrt((x - g.LandX) * (x - g.LandX) + (z - g.LandZ) * (z - g.LandZ)); v += 6 * (1 - skill) * rnd.Next(); if (v > best) { best = v; tx = x; tz = z; } } go = true; if (chased && skill > 0.3f) ToLid(40); }
        else if (!go) { if (InLid() > 6) go = ToLid(120); p.WantCrouch = !go; }
        Move();
        float D(Monster m) => MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z));
        float InLid() { float b = 1e9f; foreach (var q in g.Spots) if (q.Kind != SpotKind.RescueCar && !q.Used) b = MathF.Min(b, MathF.Abs(q.X - p.X) + MathF.Abs(q.Z - p.Z)); return b; }
        bool ToLid(float far) { float b = far; bool ok = false; foreach (var q in g.Spots) { if (q.Used || q.Kind == SpotKind.RescueCar || chased && q.Kind != SpotKind.Lid || q.Kind == SpotKind.Lid && p.LidWait > 0) continue; float d = MathF.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z)); if (chased && MathF.Sqrt((q.X - worst.M.X) * (q.X - worst.M.X) + (q.Z - worst.M.Z) * (q.Z - worst.M.Z)) < 1.3f * d + worst.M.R) continue; /* it would be there first */ if (d < b && !g.Cover.Blocks(p.X, p.Y + 1, p.Z, q.X, p.Y + 1, q.Z)) { b = d; tx = q.X; tz = q.Z; ok = true; } } return ok; }
        void Move() { float dx = tx - p.X, dz = tz - p.Z; bool m = go && dx * dx + dz * dz > 1.5f; p.MoveX = m ? dx : 0; p.MoveZ = m ? dz : 0; p.WantSprint = sprint && p.Stamina > 0.1f; }
    }
}
