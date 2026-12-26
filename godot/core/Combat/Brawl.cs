using System;
using Deepmaw.Core.Ai;
using Deepmaw.Core.Modes;
using static Deepmaw.Core.Combat.Tuning;

namespace Deepmaw.Core.Combat;

/// <summary>What a beam cannot pass; the city may implement it beside IObstacles.</summary>
public interface IRayStop { /// <summary>Metres to the first wall along the line, or more than max.</summary>
    float Cast(float x, float y, float z, float dx, float dy, float dz, float max); }

/// <summary>A wave that went out in this step: along the ground (a stomp) or a ball of fire.</summary>
public readonly record struct Burst(float X, float Y, float Z, float R, int By, bool Ground);

/// <summary>The rules of a fight between monsters: health, chomps that hold and tear, blows, throws, the shoving match, tail sweep, heat ray, knock-downs, lost parts.
/// A system of the world: it runs after the monsters have walked and sets what they may do in the next step. It never allocates in a step.</summary>
public sealed partial class Brawl : IBrawl
{
    Fighter[] f = new Fighter[8]; Duelist[] minds = new Duelist[8]; World w; int n;
    public bool Open { get; set; } = true;
    /// <summary>Hits that landed, by who struck.</summary>
    public readonly int[] Hits = new int[64];
    /// <summary>Health taken from others, by who did it and with what: for the tables of `test/fight -- duels`. Not sent online, nothing in the rules reads it.</summary>
    public readonly float[,] Dealt = new float[16, 12]; public readonly int[,] Landed = new int[16, 12]; Move how;
    public Fighter this[int id] => id >= 0 && id < f.Length ? f[id] : null;

    // ---------------------------------------------------------------- what the modes ask
    public float Health(int id) => f[id].Health;
    public bool Down(int id) => f[id].Down > 0;
    public bool Falling(int id) => f[id].Fall > 0.15f * f[id].FallTime;
    public bool Winding(int id) => f[id].Winding;
    /// <summary>One line about what it is doing, for tests and the on-screen debug text.</summary>
    public string Say(int id) => $"{minds[id]?.Mood} {f[id].Attack} {f[id].Phase} rest {f[id].Rest:F2} health {f[id].Health:F2}";
    public float HurtAt(int id) => f[id].HurtAt;
    public int HurtBy(int id) => f[id].HurtBy;
    /// <summary>The head of a computer rival, for tests.</summary>
    public Duelist Head(int id) => minds[id];
    public bool Fighting(int id) => f[id].Foe >= 0;
    public void Stay(int id, float seconds) { if (f[id].Down > 0) f[id].Down += seconds; }
    public void Heal(int id, float share) => f[id].Health = MathF.Min(1, f[id].Health + share);
    /// <summary>Story for two: players do each other no harm.</summary>
    bool Mates(Fighter a, Fighter o) => w.Mates && a.M.IsPlayer && o.M.IsPlayer;
    public void Enter(Monster m, Skill s, bool computer)
    {
        if (m.Id >= f.Length) { Array.Resize(ref f, m.Id * 2); Array.Resize(ref minds, m.Id * 2); }
        f[m.Id] = new Fighter(m, s, computer); minds[m.Id] = computer ? new Duelist() : null; n = Math.Max(n, m.Id + 1); if (computer) m.Powers.Allowed = static p => p != Power.Atomic;   // no rival burns the city down because it has eaten enough people
    }
    public void Fight(int id, int foe) { if (f[id].Foe == foe) return; f[id].Foe = foe; minds[id]?.Begin(); }
    public void Rest(int id) { var a = f[id]; if (a.Foe < 0) return; a.Foe = -1; a.Braced = false; a.M.GuardYaw = float.NaN; }

    /// <summary>The stomps and blasts of this step, for whatever else stands there (army, houses).</summary>
    public int Waves { get; private set; } readonly Burst[] waves = new Burst[8]; public ref readonly Burst WaveAt(int i) => ref waves[i];
    /// <summary>Hit by the army: health and flesh, a small push. It never fells anybody and never costs more than a little of what a body has gained.</summary>
    public void Shelled(int id, float health, float mass, float dx, float dz)
    {
        var a = f[id]; if (a.Safe > 0 || a.Down > 0) return; var m = a.M; if (m.Mass > 0.85f * Growth.MassOf(m.PeakR)) m.Lose(mass); if (health > 0.02f) a.ShelledAt = w.Time; /* a scratch does not keep wounds open */ if (a.Health > Army.Spare) a.Health = MathF.Max(Army.Spare, a.Health - health * (a.Braced ? Brace : 1)); float k = 2 * MathF.Max(0.2f, Growth.Small(m.R)); m.KnockX += dx * k; m.KnockZ += dz * k;
        if (health > 0.004f) /* not for every bullet */ w.Emit(EventKind.Hurt, m.X, m.ChestY, m.Z, m.R, id, -1);
    }

    /// <summary>A falling light, sign or shelter hit it (Furniture.Lands): this share of its health, a fifth of that of its mass, and half a second dazed (web: hurt 'crush').</summary>
    public void Crushed(int id, float health, float dx, float dz) { var a = this[id]; if (a == null || a.Safe > 0 || a.Down > 0) return; Shelled(id, health / Army.Hide(a.M.R), 0.2f * health * a.M.Mass, dx, dz); Daze(a, 0.5f); }

    /// <summary>A thing felled it (core/Modes/Maker): it goes down as after a lost fight, with its health and its flesh, and stays there for so many seconds. dx, dz: the way it falls.</summary>
    public void Topple(int id, float seconds, float dx, float dz) { var v = this[id]; if (v == null || v.Down > 0 || v.Safe > 0 || !v.M.Alive) return; v.Falls++; v.FallTime = v.Fall = FallTime(v.M.Species, v.M.R); v.Down = seconds + 1.7f * v.FallTime; v.Stun = 0; if (v.Attack != Attack.None) End(v); v.Hurts++; v.HurtForce = 1; v.HurtDx = dx; v.HurtDz = dz; v.HurtPart = Part.LegL; }
    public void Stagger(int id, float seconds) { if (this[id] is { } v) { v.Hurts++; v.HurtForce = MathF.Min(1, seconds); Daze(v, seconds); } }

    // ---------------------------------------------------------------- online (core/Net/FightNet.cs)
    /// <summary>Host: true = for a moment the others stand where this guest saw them when it pressed the button.</summary>
    public Action<int, bool> Eyes;
    /// <summary>Guest: its own monster answers a key at once; what comes of it is the host's word.</summary>
    public void Ask(World world, int id) { w = world; bool open = Open; Open = true; Want(f[id], 0); Open = open; }
    public void Shine(World world, int id, float dt) { w = world; Ray(f[id], dt); }

    // ---------------------------------------------------------------- one step
    public void Step(World world, float dt)
    {
        w = world; Waves = 0;
        for (int i = 0; i < n; i++) if (f[i] is { } a) if (a.M.Alive) Body(a, dt); else if (a.Attack != Attack.None || a.Holder >= 0 || a.Lock >= 0) LetGo(a);
        Apart(dt); bool back = (w.Tick & 1) != 0; /* they take turns in going first: the first in the list, online the host, won 53.3 of 100 even duels, now 50.2 (3000 each) */ for (int k = 0; k < n; k++) if (f[back ? n - 1 - k : k] is { } a && a.M.Alive) { int i = a.M.Id; Eyes?.Invoke(i, true); Want(a, dt); Eyes?.Invoke(i, false); }
        for (int k = 0; k < n; k++) if (f[back ? n - 1 - k : k] is { } a && a.M.Alive)
            {
                int i = a.M.Id;
                if (a.Attack != Attack.None) Strike(a, dt); if (a.SweepT >= 0) Sweep(a, dt); if (a.DashT > 0) Dash(a, dt); if (a.Stomping) Stomp(a); if (a.Charge >= 0) Atomic(a, dt); Eyes?.Invoke(i, true); Ray(a, dt); Eyes?.Invoke(i, false); if (a.Lock > i) Shove(a, f[a.Lock], dt);
            }
        for (int i = 0; i < n; i++) if (f[i] is { } a) { var m = a.M; m.Health = a.Health; m.Downed = MathF.Max(0, a.Down); m.Powers.SetActive(Power.Ray, a.Beam.Lit); m.Powers.SetActive(Power.Sweep, a.SweepT >= 0); m.Powers.SetActive(Power.Dash, a.DashT > 0); m.Powers.SetActive(Power.Stomp, a.Stomping); m.Powers.SetActive(Power.Atomic, a.Charge >= 0); }   // what the picture reads
    }

    /// <summary>What time does to a body: falls, daze, healing, parts that grow back; and what is left of its walk.</summary>
    void Body(Fighter a, float dt)
    {
        var m = a.M; m.Carried = false; float now = w.Time; if (m.God) { a.Safe = MathF.Max(a.Safe, 1); a.Health = 1; a.Down = a.Fall = a.Stun = a.Prone = 0; if (a.Holder >= 0) LetGo(a); } a.Safe -= dt; a.Hatched -= dt; a.NoHold -= dt; a.Rest -= dt; a.Bare -= dt; a.Fury -= dt; a.Scorched -= dt; a.StunFree -= dt; if (a.Stun > 0 && (a.Stun -= dt) <= 0) a.StunFree = StunGap;
        float have = m.Mass + m.Stomach, ate = have - a.fed; a.fed = have; bool hot = now - a.HurtAt < 6; float calm = Calm(m) ? 1 : Hunted;
        if (ate > 0 && a.Health < 1) a.Health = MathF.Min(1, a.Health + MathF.Min(EatHealMost, EatHeal * ate / m.Mass) * (hot ? EatHot : 1) * calm);
        if (a.Down <= 0 && a.Health < 1 && now - MathF.Max(a.HurtAt, a.ShelledAt) > RegenDelay) a.Health = MathF.Min(1, a.Health + Regen * calm * dt);
        a.Parts.Step(dt, now - a.HurtAt > Parts.Calm);
        if (a.Flying && !m.Air) { a.Flying = false; a.Prone = 0.8f + 0.5f * Big(m.R); w.Emit(EventKind.Down, m.X, m.Y, m.Z, m.R, m.Id, a.ThrownBy); }
        if (a.Prone > 0) a.Prone -= dt;
        if (a.Down > 0)
        {
            bool fell = a.Fall > 0; a.Fall -= dt; if (fell && a.Fall <= 0) w.Emit(EventKind.Down, m.X, m.Y, m.Z, m.R, m.Id, a.HurtBy);
            if ((a.Down -= dt) <= 0) { a.Health = MathF.Max(a.Health, a.Falls <= 1 ? FirstUp : UpHealth); a.Safe = UpSafe; a.Stun = 0; w.Emit(EventKind.Up, m.X, m.Y, m.Z, m.R, m.Id); Rises(a); }
        }
        float limp = a.Health < LimpBelow ? 1 - LimpSlow * (1 - a.Health / LimpBelow) : 1, held = 1;
        if (a.Holder >= 0) { float q = f[a.Holder].M.R / m.R; held = Num.Lerp(VictimMove, 1, Num.Smooth(1, 0.25f, q)); }
        if (a.Attack != Attack.None) held *= a.Phase == Phase.Hold ? 0.12f : a.Phase == Phase.Reach ? a.Attack == Attack.Blow ? 0.2f : 0.35f : Num.Lerp(0.3f, 1, a.PhaseU);
        m.MoveK = a.Parts.Move * limp * held * (a.Scorched > 0 ? RaySlow : 1); m.TurnK = a.Parts.Turn * (a.Attack != Attack.None && a.Phase == Phase.Hold ? 0.3f : 1);
        if (!(a.Down <= 0 && a.Stun <= 0 && a.Prone <= 0) || a.Parts.Headless || a.Lock >= 0) m.RootedFor = MathF.Max(m.RootedFor, 0.05f);
        m.Nimble = !a.Computer; if (!a.Computer) m.GuardYaw = m.In.Guard ? m.In.AimYaw : a.Attack == Attack.None ? Shies(m.Id, m.X, m.Z, m.In.MoveX, m.In.MoveZ) : float.NaN;   // guard held: it faces where the player looks and its feet go anywhere
    }

    /// <summary>Metres at which a foe is shaken off at the latest, however large the two are. Where rivals are kept near the middle (Story/Titans.cs, Leash) 30 body lengths of a giant cannot be had.</summary>
    public float Shaken = float.PositiveInfinity;
    bool Calm(Monster m) { for (int i = 0; i < n; i++) if (f[i] is { } o && o.M.Alive /* one that lies there counts as well: the winner ate itself well beside it, and every fall wiped out its wounds */ && (o.Foe == m.Id || f[m.Id].Foe == o.M.Id && !o.Computer /* a player marks nobody as its foe: a rival at grips with one healed five times as fast as the player did */)) { float dx = o.M.X - m.X, dz = o.M.Z - m.Z, r = MathF.Min(HuntedNear * m.R, Shaken); if (dx * dx + dz * dz < r * r) return false; } return true; }
    /// <summary>What its player or its mind asks for in this step.</summary>
    void Want(Fighter a, float dt)
    {
        var m = a.M; if (a.Computer && a.Foe >= 0) minds[m.Id].Step(w, this, a, f[a.Foe], dt);
        bool bite = m.In.Bite; m.In.Bite = false; a.Braced = (a.Computer ? a.Braced : m.In.Guard && m.SpeedNow < 0.25f * m.Speed) && a.Able && !a.Busy;
        if (a.Holder >= 0 || a.Lock >= 0) { if (bite) Pull(a); return; }
        if (!a.Able || a.Parts.Headless) return;
        if (m.In.Dash) { m.In.Dash = false; StartDash(a); } if (m.In.Stomp) { m.In.Stomp = false; StartStomp(a); } if (m.In.Atomic) { m.In.Atomic = false; StartAtomic(a); } if (m.In.Sweep) { m.In.Sweep = false; StartSweep(a); }
        if (bite && Flings(a)) return;
        if (bite && a.Rest <= 0 && !a.Busy && !a.Beam.Lit) StartBite(a);
    }
    /// <summary>One pull at the jaws that hold it, or one shove; keeping the key down hardly helps (web: tap in js/melee_grab.js).</summary>
    void Pull(Fighter a)
    {
        float gap = w.Time - a.tapAt; a.tapAt = w.Time; if (gap < 0.07f) { if (w.Time - a.autoAt > 0.4f) { a.autoAt = w.Time; a.Pulls += 0.35f; } return; }
        a.autoAt = w.Time; a.Pulls += 1;
    }

    // ---------------------------------------------------------------- bites, blows, throws
    void StartBite(Fighter a)
    {
        var m = a.M; Fighter v = null; float best = 1e9f, gap = 0; a.Rest = BiteGap;
        for (int i = 0; i < n; i++)
        {
            var o = f[i]; if (o == null || o == a || !o.M.Alive || Mates(a, o)) continue; o.M.Toward(m.X, m.Z, out float dx, out float dz); float d = MathF.Sqrt(dx * dx + dz * dz);
            if (d > Reach(m.R, o.M.R) || MathF.Abs(o.M.Y - m.Y) > 2 * MathF.Max(m.R, o.M.R) || MathF.Cos(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) < 0.35f) continue; if (d - 0.7f * o.M.R < best) { best = d - 0.7f * o.M.R; v = o; gap = d; }
        }
        if (w.Time - a.BitAt > StringGap) a.String = 0; a.BitAt = w.Time; w.Emit(EventKind.Bite, m.X, m.ChestY, m.Z, m.R, m.Id, v?.M.Id ?? -1); if (v == null) m.Biting = 0.35f; if (v == null || !Open) return;
        float b = Big(m.R), q = m.R / v.M.R; bool quick = v.Holder >= 0 || v.NoHold > 0 || v.Flying || v.Sweeping || v.Safe > 0;
        bool blow = !quick && v.Down <= 0 && (a.Computer ? w.Rng.Chance(a.Style.Blows) && (a.Parts.ArmLeft(true) || a.Parts.ArmLeft(false)) : Strikes(a, v)); a.Counter = false;
        bool third = !a.Computer && m.Species == Species.Gormaul && !blow && !quick; if (!quick) a.String++; a.Attack = blow ? Attack.Blow : quick ? Attack.Quick : Attack.Chomp; a.Phase = Phase.Reach; a.T = 0; a.Victim = v.M.Id; a.Torn = a.Missed = false;
        if (a.Attack == Attack.Chomp && (++a.Chomps % ThrowEvery == 0 || third) && m.Species == Species.Gormaul && q is > 0.8f and < 2.4f && v.Down <= 0 && a.Parts.ArmLeft(true) && a.Parts.ArmLeft(false)) a.Attack = Attack.Throw;
        if (Under(m, v.M) > 0) { v.M.Toward(m.X, m.Z, out float ux, out float uz, Under(m, v.M)); gap = MathF.Sqrt(ux * ux + uz * uz); } float far = MathF.Max(0, gap - Touch(m, v.M)), k = BlowTime(m.R); a.Lunge = far + 0.1f * m.R;
        if (blow) { a.Wind = MathF.Max((m.Species == Species.Skritch ? 0.24f + 0.07f * Num.Smooth(8, 2, m.R) : 0.24f) * k, a.Computer ? (a.Skill.Wit < 0.5f ? 1 : 0.6f) * a.Skill.Wind * (0.95f + 2.1f * b) + ForEyes(a, v) : 0) /* a rival shows this one too */; a.Contact = a.Wind + 0.13f * k; a.Hold = 0.07f * k; a.Recoil = (m.Species == Species.Skritch ? 0.26f + 0.19f * Num.Smooth(8, 2, m.R) /* a small one put its arm down in a jerk */ : 0.26f) * k; }
        else
        {
            a.Wind = quick ? 0 : Num.Lerp(0.08f, 0.6f, b); a.Contact = a.Wind + Math.Clamp(far / (m.R * (9 - 5.5f * b)), 0.09f, 0.44f); a.Hold = quick ? 0.2f + 0.2f * b : Num.Lerp(0.4f, 2.3f, MathF.Pow(b, 1.25f)) * Briskly(a, v, m.R); a.Recoil = Num.Lerp(0.24f, 0.95f, b) * (quick ? 0.6f : 1);
            if (a.Attack == Attack.Throw) a.Hold *= 1.3f; if (m.Species == Species.Skritch && !quick) a.Hold *= Num.Lerp(1, SkritchHold, Num.Smooth(2, 8, m.R)) /* a small one bites as fast as its neck can already */; float show = (a.Computer ? a.Skill.Wind : PlayerWind) * (0.95f + 2.1f * b) + ForEyes(a, v); if (!quick && a.Wind < show) { a.Contact += show - a.Wind; a.Wind = show; } a.closed = false; a.Fierce = a.Attack == Attack.Chomp && Gathers(a, v); if (a.Fierce) { a.Contact += FierceMore * show; a.Wind += FierceMore * show; }   // a rival shows its bite long enough for a person to step out of it
        }
    }
    /// <summary>Distance of the two middles when the jaws are on the skin.</summary>
    /// <summary>How far in under a much bigger one the bite goes: 0 for an equal, half the way from its jaws to its hips for one of half its size. Only DEEPMAW carries its head so far out; the others have legs or fists there.</summary>
    static float Under(Monster m, Monster o) => o.Species == Species.Deepmaw ? 0.5f * Num.Smooth(1.4f, 1.9f, o.R / m.R) : 0;
    static float Touch(Monster m, Monster o) => 0.95f * m.R + 0.45f * o.R;

    void Strike(Fighter a, float dt)
    {
        var m = a.M; var v = f[a.Victim]; a.T += dt;
        if (!v.M.Alive || a.Phase != Phase.Recoil && !(a.Down <= 0 && a.Stun <= 0 && a.Prone <= 0 && !a.Flying && !a.Parts.Headless)) { if (a.Phase == Phase.Hold && v.M.Alive && !a.Torn && a.Attack is not (Attack.Blow or Attack.Seize)) Tear(a, v, 0.5f); End(a); return; }
        v.M.Toward(m.X, m.Z, out float dx, out float dz, Under(m, v.M)); float d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f, ang = MathF.Atan2(dx, dz);   /* the nearest place of its body */
        if (a.Phase == Phase.Reach)
        {
            float to = Num.AngDiff(m.Yaw, ang); m.Yaw += to * (1 - MathF.Exp(-(a.T < a.Wind ? 5 : 2.5f) * dt)); m.GuardYaw = m.Yaw;
            if (a.T < a.Wind && !v.Computer) a.Lunge = MathF.Min(a.Lunge, MathF.Max(0, d - Touch(m, v.M)) + 0.1f * m.R);   /* a person that runs in while the claw goes up and then steps back: the leap reaches as far as it stood nearest, not as far as it stood at first; before, nobody got away who was running, and in a duel one mostly is */
            if (a.T >= a.Wind) { float left = MathF.Max(dt, a.Contact - a.T), go = Math.Clamp((d - Touch(m, v.M)) * dt / left, -2 * m.R * dt, MathF.Min(MathF.Max(0, a.Lunge), 9 * m.R * dt)); a.Lunge -= MathF.Max(0, go); Shift(m, dx / d * go, dz / d * go); }   /* it throws itself at the place where the other one was: whoever runs is not followed */
            if (a.T < a.Contact) return; Eyes?.Invoke(m.Id, true); v.M.Toward(m.X, m.Z, out dx, out dz, Under(m, v.M)); d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f;
            if (d > Touch(m, v.M) + 0.25f * m.R + 0.1f * v.M.R || MathF.Abs(v.M.Y - m.Y) > 2 * MathF.Max(m.R, v.M.R) /* it dived away */ || MathF.Cos(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) < 0.25f || v.Safe > 0 && v.Down <= 0) { a.Missed = true; w.Emit(EventKind.Miss, m.X, m.ChestY, m.Z, m.R, m.Id, v.M.Id); Eyes?.Invoke(m.Id, false); Back(a); Opens(a, a.Recoil); return; }
            Eyes?.Invoke(m.Id, false); dx = v.M.X - m.X; dz = v.M.Z - m.Z; d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f;
            if (v.Attack != Attack.None && v.Phase == Phase.Reach && v.Victim == m.Id)   // both were biting: the first one there counts, together they clash
            {
                if (MathF.Abs(v.Contact - v.T) < Tie) { Clash(a, v); return; }
                v.Missed = true; Back(v);
            }
            a.Phase = Phase.Hold; a.T = 0; Hits[m.Id & 63]++; float side = Num.AngDiff(v.M.Yaw, MathF.Atan2(-dx, -dz)); a.Site = v.Parts.Choose(side, m.R < 0.7f * v.M.R, w.Rng);
            a.Counter = Answers(a, v);
            if (a.Attack == Attack.Blow) { how = Move.Blow; Hurt(a, v, QuickShare * BlowPower, 0.35f, a.Computer && v.Computer || m.R > 1.2f * v.M.R ? BlowPush : PartBlow, dx / d, dz / d); a.Torn = true; w.Emit(EventKind.Blow, v.M.X, v.M.ChestY, v.M.Z, m.R, m.Id, v.M.Id); return; }
            if (a.Attack == Attack.Quick) { Tear(a, v, QuickShare); return; }
            if (a.Attack == Attack.Chomp && !a.Fierce && v.Braced && m.R < WardBig * v.M.R && MathF.Cos(side) > 0.3f)   /* it saw the bite coming and holds its guard: the jaws slip off, and the biter stands open */
            {
                how = Move.Ward; Hurt(a, v, WardShare / Brace, 0, 2.2f, dx / d, dz / d); a.Torn = true; Back(a); a.Recoil *= WardOpen; Opens(a, a.Recoil); { float k = 2.5f * m.R / Growth.Inertia(m.R); m.KnockX -= dx / d * k; m.KnockZ -= dz / d * k; } w.Emit(EventKind.Clash, v.M.X, v.M.ChestY, v.M.Z, m.R, m.Id, v.M.Id); return;
            }
            v.Holder = m.Id; v.Pulls = 0; v.PullsNeeded = Briskly(a, v, m.R) * (5 + 2.5f * MathF.Max(0, m.R / v.M.R - 1)) * (1.2f - 0.2f * v.Health) * a.Parts.Grip; v.FreeAt = v.Computer && w.Rng.Chance(0.02f + 0.16f * MathF.Max(0, v.Skill.Dodge - 0.25f)) ? a.Hold * w.Rng.Range(0.35f, 0.65f) : -1; if (v.Beam.Lit) { v.HeatLock = MathF.Max(v.HeatLock, 0.7f); }
            if (a.Computer != v.Computer && a.Attack == Attack.Chomp && v.Down <= 0 && v.Health > 0.15f) { bool c = a.Counter; a.Counter = false; how = Move.Bite; Hurt(a, v, Closing * (a.Fierce ? FierceShare : 1), 0, 0, 0, 0); a.Counter = c; a.closed = true; } /* and the bar answers in the same moment: a fifth of the bite now, the rest with the piece */
            Felt(a, v, 0.045f, dx / d, dz / d); /* the jaws close: that is a hit one feels. Before, the first jolt came with the piece torn out, up to a second and a half later */ if (v.Attack != Attack.None && v.Phase == Phase.Reach) End(v); return;
        }
        if (a.Attack == Attack.Seize && a.Phase == Phase.Hold) { Clutch(a, v, dt); return; }
        if (a.Phase == Phase.Hold)
        {
            float u = a.T / a.Hold; if (a.Attack is Attack.Quick or Attack.Blow) { if (u >= 1) Back(a); return; }
            if (v.Sweeping) { Tear(a, v, 0.6f); Back(a); return; }   // it tears itself loose
            if (!a.Torn && v.Down <= 0 && (!v.Computer ? v.Pulls >= v.PullsNeeded : v.FreeAt > 0 && a.T >= v.FreeAt)) { Free(a, v, dx / d, dz / d); return; }
            if (a.Torn) { m.GuardYaw = m.Yaw; if (u >= 1) Back(a); return; }   // the piece is off: the other one is thrown back, nothing holds it any more
            /* the two are tied together: the lighter one is dragged, with every haul a little further */
            float share = Math.Clamp(v.M.Mass / (v.M.Mass + m.Mass), 0.08f, 1), pull = 0.16f * MathF.Min(m.R, v.M.R) * MathF.Sin(MathF.Min(1, u / TearAt) * 3 * Num.Tau) * u, e = (d - Touch(m, v.M) + pull) * (1 - MathF.Exp(-14 * dt));
            Shift(m, dx / d * e * share, dz / d * e * share); Shift(v.M, -dx / d * e * (1 - share), -dz / d * e * (1 - share)); m.Yaw += Num.AngDiff(m.Yaw, ang) * (1 - MathF.Exp(-8 * dt)); m.GuardYaw = m.Yaw;
            if (a.Attack == Attack.Throw && !a.Torn) Heave(m, v.M, u);
            if (!a.Torn && u >= TearAt) { Tear(a, v, (a.Fierce ? FierceShare : 1) * (a.closed ? 1 - Closing : 1)); if (a.Attack == Attack.Throw && v.M.Alive && v.Down <= 0) { Throw(a, v, dx / d, dz / d); return; } }
            if (u >= 1) Back(a); return;
        }
        if (a.T >= a.Recoil) End(a);
    }
    // ---------------------------------------------------------------- the grab before the swallow
    public bool Seizes(int id, int prey) => f[id] is { Attack: Attack.Seize, Phase: Phase.Hold } a && a.Victim == prey;
    public bool Held(int id) => f[id].Holder >= 0;
    /// <summary>The modes ask this for as long as one could swallow the other. True: it goes down now. False: wait (it struggles, or has just got away).</summary>
    public bool Seize(int id, int prey)
    {
        var a = f[id]; var v = f[prey]; if (v.Hatched > 0) return false; var m = a.M; var o = v.M; if (a.Attack == Attack.Seize) return a.Phase == Phase.Hold && a.Victim == prey && a.T >= a.Hold; float q = m.R / o.R; if (q > Morsel) return true;
        if (w == null || v.freedFrom == id && w.Time - v.freedAt < SeizeSafe || w.Time < a.seizeAt || a.Lock >= 0 || a.Holder >= 0 || v.Holder >= 0 && v.Holder != id || a.Stomping || a.Charge >= 0 || a.SweepT >= 0 || o.Air || m.Air) return false;
        if (a.Attack != Attack.None) End(a); if (v.Attack != Attack.None) End(v); if (v.Lock >= 0) { f[v.Lock].Lock = -1; v.Lock = -1; } v.SweepT = -1; v.Beam.Lit = false; v.RayTime = 0; v.DashT = 0;
        a.Attack = Attack.Seize; a.Phase = Phase.Hold; a.T = 0; a.Hold = SeizeTime; a.Recoil = Num.Lerp(0.24f, 0.95f, Big(m.R)); a.Victim = prey; a.Torn = a.Missed = false; v.Holder = id; v.Pulls = 0; bool down = v.Down > 0;
        v.PullsNeeded = q >= SeizeNever ? 60 : (SeizePulls + SeizePullsQ * MathF.Max(0, q - 1.3f)) * w.Rng.Range(0.6f, 1.6f) * (1.1f - 0.1f * v.Health) * (down ? SeizeDown + SeizeFall * v.Falls : 1) * a.Parts.Grip; a.Finish = down ? Way(m.Species) : Finish.None; if (down) { a.Hold = FinishTime; a.finishAt = w.Time; }
        /* a rival gets away with a chance of its skill; whoever lies beaten does not */
        float p = down || !v.Computer ? 0 : (0.05f + 0.45f * MathF.Max(0, v.Skill.Dodge - 0.3f)) * Num.Clamp01(1 - (q - 1.3f) / 1.6f) * (0.5f + 0.5f * v.Health); v.FreeAt = w.Rng.Chance(p) ? SeizeTime * w.Rng.Range(0.55f, 0.95f) : -1;
        w.Emit(EventKind.Seize, o.X, o.ChestY, o.Z, m.R, id, prey); return false;
    }
    void Clutch(Fighter a, Fighter v, float dt)
    {
        if (a.Finish != Finish.None && Finishes(a, v, dt)) return; var m = a.M; var o = v.M; float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), k = 1 - MathF.Exp(-9 * dt), far = 0.75f * m.R + 0.35f * o.R, up = m.Y + MathF.Max(0, 1.9f * m.R - 0.6f * o.R) * Num.Smooth(0, 0.7f, a.T); m.RootedFor = MathF.Max(m.RootedFor, 0.05f); o.RootedFor = MathF.Max(o.RootedFor, 0.05f); o.Carried = true;
        if (!v.Computer ? v.Pulls >= v.PullsNeeded : v.FreeAt > 0 && a.T >= v.FreeAt)
        {
            if (v.Down > 0) { a.Stun = a.StunFree = 0; Daze(a, SeizeDaze); LoseIt(a, v, s, c); return; }   /* it lay beaten and still tore itself loose: up it gets */
            a.Stun = a.StunFree = 0; Daze(a, SeizeDaze); /* its jaw hurts: the head start */ Tear(a, v, SeizeTorn); Free(a, v, s, c); v.freedFrom = m.Id; v.freedAt = w.Time; a.seizeAt = w.Time + SeizeAgain; v.Safe = MathF.Max(v.Safe, 1); return;
        }
        if (a.Finish == Finish.None) { o.X += (m.X + s * far - o.X) * k; o.Z += (m.Z + c * far - o.Z) * k; o.Y += (up - o.Y) * k; } o.Vx = o.Vz = o.Vy = o.KnockX = o.KnockZ = 0; if (a.T > a.Hold + 0.3f) { Back(a); a.seizeAt = w.Time + SeizeAgain; }   // nobody swallows it: let go
    }
    void Back(Fighter a) { Unhold(a); a.Phase = Phase.Recoil; a.T = 0; }
    void End(Fighter a) { Unhold(a); a.Attack = Attack.None; a.Victim = -1; a.Rest = MathF.Max(a.Rest, BiteGap * SizeTime(a.M.R)); if (a.Computer) a.M.GuardYaw = float.NaN; }
    void Unhold(Fighter a) { if (a.Victim >= 0 && f[a.Victim].Holder == a.M.Id) { f[a.Victim].Holder = -1; f[a.Victim].NoHold = MathF.Max(f[a.Victim].NoHold, Guard); } }
    void LetGo(Fighter a) { if (a.Holder >= 0) { End(f[a.Holder]); a.Holder = -1; } if (a.Attack != Attack.None) End(a); if (a.Lock >= 0) { f[a.Lock].Lock = -1; a.Lock = -1; } a.SweepT = -1; a.Beam.Lit = false; a.Stomping = false; a.Charge = -1; }
    /// <summary>Whoever holds it lets go, whomever it holds goes free, what it was about to do is off; and a limb gone at once (core/Play/Cheats.cs).</summary>
    public void Release(int id) { if (this[id] is { } a) LetGo(a); }
    public void Sever(int id, Part p) { if (this[id] is { } a) a.Parts.Sever(p); }
    void Shift(Monster m, float x, float z) { float nx = m.X + x, nz = m.Z + z; m.Walls(w, ref nx, ref nz); m.X = nx; m.Z = nz; }

    void Tear(Fighter a, Fighter v, float share)
    {
        a.Torn = true; how = a.Attack switch { Attack.Quick => Move.Quick, Attack.Throw => Move.Throw, _ => Move.Bite }; var m = a.M; bool fin = v.Down > 0; float q = m.R / v.M.R, pow = MathF.Pow(Math.Clamp(q, 0.12f, 2.6f), 1.3f) * share * (a.Attack == Attack.Quick ? Parts.Quick : 1) * (fin ? Parts.Finisher : 1) * a.Parts.Grip;
        float dx = v.M.X - m.X, dz = v.M.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; bool head = !v.M.IsPlayer || !a.M.IsPlayer; head &= q >= Parts.HeadSize && (fin || v.Health < Parts.HeadHealth) && a.Attack == Attack.Chomp;
        bool apart = a.Computer != v.Computer && share > FreeShare && a.Attack != Attack.Seize && Against(v.M.Id) < 2 /* thrown out of the reach of the next one, three were no more dangerous than one */; /* who tears itself loose is thrown back by that already */ float hp = v.Health, lost = Hurt(a, v, share * Flank(a, v) * (m.Species == Species.Skritch && a.Attack == Attack.Chomp ? 0.85f : 1), fin ? 0 : apart ? PartStun : TearStun, apart ? PartPush : TearPush, dx / d, dz / d); if (lost <= 0) return; if (m.Species == Species.Deepmaw && !fin) a.Health = MathF.Min(1, a.Health + Feeds * MathF.Max(0, hp - v.Health));
        bool off = v.Parts.Tear(a.Site, pow, share >= 0.5f, head, w.Time); w.Emit(off ? EventKind.Tear : EventKind.Hurt, v.M.X, v.M.ChestY, v.M.Z, v.M.R, v.M.Id, m.Id);
        if (off && a.Site != Part.Trunk) v.M.Lose(0.03f * v.M.Mass);
        if (m.Species != Species.Ferrox) m.Gain(0.25f * lost); Drop(v.M, (m.Species == Species.Ferrox ? 0.8f : 0.55f) * lost, q > 1.05f ? 3 : 2);
    }
    void Free(Fighter a, Fighter v, float dx, float dz)
    {
        Tear(a, v, FreeShare); float k = MathF.Min(a.M.R, v.M.R) / Growth.Inertia(MathF.Min(a.M.R, v.M.R)); Back(a); v.NoHold = FreeGuard; v.Safe = MathF.Max(v.Safe, 0.5f); a.M.KnockX -= dx * 4 * k; a.M.KnockZ -= dz * 4 * k; v.M.KnockX += dx * 3 * k; v.M.KnockZ += dz * 3 * k; Daze(a, 0.45f); w.Emit(EventKind.Free, v.M.X, v.M.ChestY, v.M.Z, v.M.R, v.M.Id, a.M.Id);
    }
    /// <summary>Before the throw GORMAUL lifts its catch: one of half its size over its shoulders, an equal one off its feet, a much bigger one not at all.</summary>
    static void Heave(Monster m, Monster o, float u)
    {
        float light = Num.Clamp01(1.5f - o.R / m.R), up = 1.6f * m.R * light * Num.Smooth(0.2f, TearAt, u); if (up <= 0) return;
        o.Y = MathF.Max(o.Y, m.Y + up); o.Vx = o.Vy = o.Vz = 0; o.RootedFor = MathF.Max(o.RootedFor, 0.05f); o.Carried = true;
    }
    void Throw(Fighter a, Fighter v, float dx, float dz)
    {
        var o = v.M; float q = Math.Clamp(a.M.R / o.R, 0.6f, 1.6f), k = MathF.Min(a.M.R, o.R); Back(a); v.Flying = true; v.ThrownBy = a.M.Id; v.NoHold = 2.5f; o.Air = true; o.Vy = MathF.Sqrt(2 * Growth.Gravity(o.R) * 1.1f * o.R); o.KnockX = dx * 3.6f * k * q; o.KnockZ = dz * 3.6f * k * q; if (v.Attack != Attack.None) End(v); v.SweepT = -1; w.Emit(EventKind.Throw, o.X, o.ChestY, o.Z, a.M.R, a.M.Id, o.Id);
    }

    /// <summary>A hit of this share of a full chomp: health, mass, stagger, push. Returns the mass it cost (0: it did not count).</summary>
    float Hurt(Fighter a, Fighter v, float share, float stun, float push, float dx, float dz)
    {
        if (!Open || v.Safe > 0) return 0; var m = a.M; var o = v.M; bool down = v.Down > 0;
        float amount = Chomp * share * MathF.Min(m.Mass, o.Mass * CapMass) * (1 + Heavy * Big(m.R)) * a.Parts.Grip * a.Might * (v.Braced ? Brace : 1);
        return Damage(a, v, amount * (down ? 0.5f * Finisher : 1), v.Braced ? 0 : stun, push, dx, dz);
    }
    float Damage(Fighter a, Fighter v, float amount, float stun, float push, float dx, float dz)
    {
        var o = v.M; if (a.Computer && v.Computer) amount *= Style.Versus[4 * (int)a.M.Species + (int)o.Species]; if (Duel) amount *= 1 + LateShare * Num.Smooth(240, 420, w.Time); if (Duel && a.Computer != v.Computer) amount *= a.Computer ? Edge * RivalEdge[(int)a.M.Species] * SizeEdge(a.M.R) : HeroEdge[(int)a.M.Species]; if (how is not (Move.Ray or Move.Clash or Move.Ward)) { if (a.Fury > 0) amount *= FuryShare; if (a.Counter) { amount *= CounterShare; stun = MathF.Max(stun, CounterDaze); push = MathF.Max(push, CounterPush); a.Counter = a.SweepT >= 0; } } float mass = amount * PvpScale; o.Lose(mass); v.HurtAt = w.Time; v.HurtBy = a.M.Id; if (push > 0.5f || stun > 0) Felt(a, v, MathF.Min(MaxHit, mass / (HealthMass * o.Mass) * PvpHealth), dx, dz); if (v.Down > 0) return mass;
        float lost = MathF.Min(MaxHit, mass / (HealthMass * o.Mass) * PvpHealth * (a.Computer && v.Computer ? RivalsHealth : 1)); if (a.M.Id < 16) { Dealt[a.M.Id, (int)how] += MathF.Min(lost, v.Health); Landed[a.M.Id, (int)how]++; } v.Health -= lost; if (stun > 0) Daze(v, stun);
        if (push > 0) { float k = push * MathF.Min(a.M.R, o.R) * Heft(a.M.R / o.R) * (v.Braced ? 0.45f : 1); k /= Growth.Inertia(o.R); o.KnockX += dx * k; o.KnockZ += dz * k; }
        if (v.Health <= 0) Fell(a, v); return mass;
    }
    /// <summary>Where it struck: the jaws know; a tail sweeps the legs; a fist lands high on a smaller one, low on a bigger one, and from behind on the tail.</summary>
    static void Felt(Fighter a, Fighter v, float share, float dx, float dz)
    {
        v.Hurts++; v.HurtDx = dx; v.HurtDz = dz; v.HurtForce = Num.Clamp01(share / 0.11f) * (v.Braced ? 0.4f : 1); float side = Num.AngDiff(v.M.Yaw, MathF.Atan2(-dx, -dz)), q = a.M.R / v.M.R;
        v.HurtPart = a.Attack is Attack.Chomp or Attack.Quick or Attack.Throw ? a.Site : MathF.Abs(side) > 2.3f && v.M.Species != Species.Gormaul ? Part.Tail : a.SweepT >= 0 || q < 0.7f ? side > 0 ? Part.LegL : Part.LegR : q > 1.5f || v.Hurts % 3 == 0 ? Part.Head : v.Hurts % 3 == 1 ? Part.Trunk : side > 0 ? Part.ArmL : Part.ArmR;
    }
    /// <summary>How a blow moves a body, by their sizes: one of half the size flies, one of double the size sways.</summary>
    static float Heft(float q) => Math.Clamp(MathF.Pow(q, 1.5f), 0.12f, 2.6f);
    /// <summary>Dazed for a moment; nobody can be kept dazed.</summary>
    void Daze(Fighter v, float t) { if (v.StunFree > 0 || v.Stun > 0 || v.Down > 0) return; v.Stun = MathF.Min(StunMost, t); if (v.Attack != Attack.None && v.Phase == Phase.Reach && t > 0.3f) End(v); }
    void Fell(Fighter a, Fighter v)
    {
        var o = v.M; v.Health = 0; v.Falls++; v.FallTime = v.Fall = FallTime(o.Species, o.R); v.Down = DownTime + 0.7f * v.FallTime; v.Stun = 0; if (v.Attack != Attack.None) End(v); v.SweepT = -1; v.Beam.Lit = false; v.RayTime = 0; if (v.Lock >= 0) { f[v.Lock].Lock = -1; v.Lock = -1; }
        float shed = MathF.Max(0, MathF.Min(Shed * o.Mass, o.Mass - o.StartMass)); o.Lose(shed); Drop(o, ShedKeep * shed, 6);
    }
    /// <summary>Torn flesh lies about and can be eaten, by whoever comes first.</summary>
    void Drop(Monster o, float mass, int pieces)
    {
        if (mass <= 1e-6f) return; float size = Growth.RadiusOf(mass / pieces);
        for (int i = 0; i < pieces; i++) { float t = w.Rng.Range(0, Num.Tau), d = o.R * w.Rng.Range(1.6f, 2.8f), x = o.X + MathF.Cos(t) * d, z = o.Z + MathF.Sin(t) * d; w.Food.Add(FoodKind.Debris, x, w.Island.HeightAt(x, z), z, t, size); }
    }

    // ---------------------------------------------------------------- jaws meet: shoulder against shoulder
    void Clash(Fighter a, Fighter v)
    {
        var m = a.M; var o = v.M; float dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; End(a); End(v); how = Move.Clash; Hurt(a, v, ClashShare, 0, 0, 0, 0); Hurt(v, a, ClashShare, 0, 0, 0, 0); w.Emit(EventKind.Clash, 0.5f * (m.X + o.X), m.ChestY, 0.5f * (m.Z + o.Z), MathF.Max(m.R, o.R), m.Id, o.Id);
        if (a.Down > 0 || v.Down > 0 || m.R > 1.7f * o.R || o.R > 1.7f * m.R) return; a.Lock = o.Id; v.Lock = m.Id; a.LockT = v.LockT = 0; a.LockEnd = v.LockEnd = Briskly(a, v, MathF.Max(m.R, o.R)) * (1.1f + 1.1f * Big(MathF.Max(m.R, o.R))) * w.Rng.Range(0.85f, 1.2f); a.LockPush = v.LockPush = 0; a.Pulls = v.Pulls = 0; a.FreeAt = v.FreeAt = w.Rng.Range(-0.25f, 0.25f); /* for both: Shove reads that of the first in the list, whoever began; before, a clash begun by the second was decided by an old clock */
    }
    /// <summary>The heavier one walks the other back; whoever pushes harder (taps) can turn it round.</summary>
    void Shove(Fighter a, Fighter b, float dt)
    {
        var m = a.M; var o = b.M; if (!(a.Down <= 0 && b.Down <= 0 && a.Stun <= 0 && b.Stun <= 0)) { a.Lock = b.Lock = -1; return; }
        float dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; dx /= d; dz /= d; a.LockT += dt; b.LockT = a.LockT; float Will(Fighter q) => q.M.Mass * q.Parts.Grip * (0.8f + 0.2f * q.Health) * (1 + (q.Computer ? 0.35f * q.Skill.Aggression : MathF.Min(0.6f, 0.09f * q.Pulls)));
        float s = MathF.Log(Will(a) / Will(b)) + a.FreeAt; a.LockPush += s * dt; float v = Math.Clamp(1.1f * s, -0.9f, 0.9f) * MathF.Min(m.R, o.R) * dt, e = (d - 0.62f * (m.R + o.R) * 1.02f) * (1 - MathF.Exp(-10 * dt)); Shift(m, dx * (v + 0.5f * e), dz * (v + 0.5f * e)); Shift(o, dx * (v - 0.5f * e), dz * (v - 0.5f * e));
        m.Yaw += Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz)) * (1 - MathF.Exp(-6 * dt)); o.Yaw += Num.AngDiff(o.Yaw, MathF.Atan2(-dx, -dz)) * (1 - MathF.Exp(-6 * dt)); if (a.LockT < a.LockEnd) return;
        a.Lock = b.Lock = -1; bool won = a.LockPush >= 0; var win = won ? a : b; var los = won ? b : a; float sg = won ? 1 : -1, k = 5 * MathF.Min(m.R, o.R) / Growth.Inertia(los.M.R); los.M.KnockX += sg * dx * k; los.M.KnockZ += sg * dz * k; los.StunFree = 0; Daze(los, 0.6f); win.Rest = 0; w.Emit(EventKind.Blow, los.M.X, los.M.ChestY, los.M.Z, win.M.R, win.M.Id, los.M.Id);
    }

    // ---------------------------------------------------------------- the sweep
    /// <summary>Farthest middle the tail (or the fists) of m reaches on o.</summary>
    public static float SweepReach(Monster m, Monster o) => (m.Species is Species.Deepmaw or Species.Skritch ? 2.5f : 1.9f) * m.R + 0.6f * o.R;
    public bool CanSweep(Fighter a) => a.M.Powers.Ready(Power.Sweep) && a.Able && !a.Busy && a.Parts.CanSweep && a.RayTime <= 0;
    void StartSweep(Fighter a)
    {
        if (!CanSweep(a)) return; float r = a.M.R, t = Math.Clamp(0.62f * MathF.Pow(MathF.Max(1, r) / 4, 0.42f) * (a.M.Species == Species.Gormaul ? 1.05f : a.M.Species == Species.Skritch ? 0.88f : 1), 0.42f, 2.2f);
        a.SweepT = 0; a.SweepWind = 0.6f * t; a.SweepTurn = t; a.SweepEnd = 0.8f * t; a.sweepHit = 0; a.met = -1; a.SweepLeft = w.Rng.Chance(0.5f); a.M.Powers.Use(Power.Sweep); w.Emit(EventKind.Sweep, a.M.X, a.M.Y, a.M.Z, r, a.M.Id);
    }
    /// <summary>The tail starts behind the body and goes once round; whoever it passes is struck at that moment, once.</summary>
    void Sweep(Fighter a, float dt)
    {
        var m = a.M; if (!(a.Down <= 0 && a.Stun <= 0 && a.Holder < 0 && a.Parts.CanSweep)) { a.SweepT = -1; return; }
        a.SweepT += dt; m.RootedFor = MathF.Max(m.RootedFor, 0.05f); if (a.SweepT >= a.SweepWind + a.SweepTurn + a.SweepEnd) { a.SweepT = -1; return; } if (a.SweepT > a.SweepWind + a.SweepTurn && a.sweepHit == 0 && a.Bare <= 0) Opens(a, a.SweepEnd); if (!a.Sweeping || !Open) return;
        float u = (a.SweepT - a.SweepWind) / a.SweepTurn, gone = u * u * (3 - 2 * u) * Num.Tau;
        for (int i = 0; i < n && i < 31; i++)
        {
            var v = f[i]; if (v == null || v == a || !v.M.Alive || Mates(a, v) || (a.sweepHit & 1 << i) != 0) continue; v.M.Toward(m.X, m.Z, out float dx, out float dz); float d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if (d > SweepReach(m, v.M) || MathF.Abs(v.M.Y - m.Y) > 1.6f * m.R) continue;
            float at = Num.AngDiff(m.Yaw + MathF.PI, MathF.Atan2(dx, dz)) * (a.SweepLeft ? 1 : -1); at = (at + Num.Tau) % Num.Tau; if (gone < at) continue; a.sweepHit |= 1 << i;
            if (v.Safe > 0) continue; if (v.Holder == m.Id) End(a); Lash(a, v, dx / d, dz / d);
        }
    }
    /// <summary>It leaps at one that swings: it runs up against the body, staggers, and the tail is still to come. The hit is the tail's, in the moment one sees it.</summary>
    void Stalls(Fighter a, Fighter v, float dx, float dz)
    {
        float left = v.SweepWind + v.SweepTurn - v.SweepT; a.DashT = 0; a.M.KnockX = -0.6f * dx * a.M.R; a.M.KnockZ = -0.6f * dz * a.M.R; a.StunFree = 0; a.Stun = MathF.Max(a.Stun, left); a.Bare = MathF.Max(a.Bare, left); v.met = a.M.Id; if (a.Attack != Attack.None) End(a); Felt(v, a, 0.03f, -dx, -dz);
    }
    /// <summary>The tail (or the fists) meets a body; one that comes leaping runs right into it.</summary>
    void Lash(Fighter a, Fighter v, float dx, float dz)
    {
        var m = a.M; float share = (SweepDamage + SweepPerLevel * a.SweepLevel) * a.Might * (v.Braced ? Brace : 1); if (v.DashT > 0 && Beats(a, v)) { Lays(v); v.DashT = 0; v.M.KnockX = v.M.KnockZ = 0; a.met = v.M.Id; } if (a.met == v.M.Id) share *= LashShare; a.met = -1; Hits[m.Id & 63]++; a.Counter = Answers(a, v);
        how = Move.Sweep; Damage(a, v, share * MathF.Min(m.Mass, v.M.Mass * CapMass), v.Braced ? 0 : 0.4f, SweepPush, dx, dz); a.Counter = false; w.Emit(EventKind.Blow, v.M.X, v.M.ChestY, v.M.Z, m.R, m.Id, v.M.Id);
    }

    // ---------------------------------------------------------------- the dash
    public bool CanDash(Fighter a) => a.M.Powers.Ready(Power.Dash) && a.Able && !a.Busy && a.RayTime <= 0 && a.Parts.Move > 0.55f && !a.M.Air;
    void StartDash(Fighter a)
    {
        if (!CanDash(a)) return; var m = a.M; float x = m.In.MoveX, z = m.In.MoveZ, l = MathF.Sqrt(x * x + z * z); if (l < 0.1f) { x = MathF.Sin(m.Yaw); z = MathF.Cos(m.Yaw); l = 1; }
        /* computers among themselves dart as ever: they step out of the way of a slow one, and FERROX won 86 of 100 against SKRITCH */ a.DashFor = a.Computer && f[Math.Max(0, a.Foe)] is { Computer: true } && a.Foe >= 0 ? DashTime * SizeTime(m.R) : DashLast(m.R); float k = DashFar / a.DashFor * m.R; m.KnockX = x / l * k; m.KnockZ = z / l * k; a.DashT = a.DashFor; a.M.Powers.Use(Power.Dash); w.Emit(EventKind.Dash, m.X, m.Y, m.Z, m.R, m.Id);
    }
    void Dash(Fighter a, float dt)
    {
        var m = a.M; a.DashT -= dt; if (!a.Able) { a.DashT = 0; return; } float kl = MathF.Sqrt(m.KnockX * m.KnockX + m.KnockZ * m.KnockZ) + 1e-3f; if (a.DashT <= 0) { m.KnockX *= 0.45f; m.KnockZ *= 0.45f; if (a.Foe >= 0 || !a.Computer) Opens(a, 0.25f * SizeTime(m.R)); return; } if (!m.Air) { float hold = DashFar / a.DashFor * m.R / kl; m.KnockX *= hold; m.KnockZ *= hold; } if (!Open) return;
        for (int i = 0; i < n; i++)
        {
            var v = f[i]; if (v == null || v == a || !v.M.Alive || v.Safe > 0 || Mates(a, v)) continue; v.M.Toward(m.X, m.Z, out float dx, out float dz); float d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if (d > 0.72f * (m.R + v.M.R) || (dx * m.KnockX + dz * m.KnockZ) / (d * kl) < 0.6f) continue;
            if (Beats(a, v)) { if (Meets(v) && (v.sweepHit & 1 << (m.Id & 31)) == 0) { Stalls(a, v, dx / d, dz / d); return; } if (Fires(v)) Lays(v); }
            a.DashT = 0; m.KnockX *= 0.2f; m.KnockZ *= 0.2f; Hits[m.Id & 63]++; a.Counter = Answers(a, v); bool breaks = v.Braced && m.R > 0.6f * v.M.R; if (breaks) { v.Braced = false; v.StunFree = 0; v.M.In.Guard = false; } how = Move.Ram; Hurt(a, v, RamShare, breaks ? RamDaze : 0.35f, RamPush, dx / d, dz / d); w.Emit(EventKind.Blow, v.M.X, v.M.ChestY, v.M.Z, m.R, m.Id, v.M.Id); return;
        }
    }

    // ---------------------------------------------------------------- stomp and Atomic Breath
    public bool CanStomp(Fighter a) => a.M.Powers.Ready(Power.Stomp) && a.Able && !a.Busy && !a.M.Air && a.RayTime <= 0 && a.M.Wade < 0.8f && a.Parts.Move > 0.55f;
    void StartStomp(Fighter a) { if (!CanStomp(a)) return; var m = a.M; m.Powers.Use(Power.Stomp); a.Stomping = true; m.Air = true; m.Vy = MathF.Sqrt(2 * Growth.Gravity(m.R) * StompJump * m.R); w.Emit(EventKind.Jump, m.X, m.Y, m.Z, m.R, m.Id); }
    void Stomp(Fighter a)
    {
        var m = a.M; if (a.Down > 0) { a.Stomping = false; return; } if (m.Air) return; a.Stomping = false; m.RootedFor = MathF.Max(m.RootedFor, 0.3f * SizeTime(m.R)); int level = Math.Max(1, m.Powers.Level(Power.Stomp)); float rad = StompRadius(m.R, level); w.Emit(EventKind.Quake, m.X, m.Y, m.Z, rad, m.Id); Wave(a, m.X, m.Y, m.Z, rad, StompDamage + StompPerLevel * level, StompPush, 0.6f, true);
    }
    /// <summary>Everybody within the radius, the nearer the harder; who is in the air feels nothing of a quake.</summary>
    void Wave(Fighter a, float x, float y, float z, float rad, float share, float push, float stun, bool ground)
    {
        if (Waves < waves.Length) waves[Waves++] = new Burst(x, y, z, rad, a.M.Id, ground); if (!Open) return;
        for (int i = 0; i < n; i++)
        {
            var v = f[i]; if (v == null || v == a || !v.M.Alive || v.Safe > 0 || Mates(a, v) || ground && v.M.Air) continue; float dx = v.M.X - x, dz = v.M.Z - z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f, k = 1 - Num.Smooth(0.35f, 1, (d - 0.5f * v.M.R) / rad); if (k <= 0) continue;
            Hits[a.M.Id & 63]++; how = ground ? Move.Stomp : Move.Blast; Damage(a, v, share * k * MathF.Min(a.M.Mass, v.M.Mass * CapMass) * a.Might * (v.Braced ? Brace : 1), v.Braced ? 0 : stun * k, push * k, dx / d, dz / d); w.Emit(EventKind.Hurt, v.M.X, v.M.ChestY, v.M.Z, v.M.R, v.M.Id, a.M.Id);
        }
    }
    public bool CanAtomic(Fighter a) => a.M.Powers.Ready(Power.Atomic) && a.Able && !a.Busy && !a.M.Air && a.Parts.CanFire;
    /// <summary>The story lets a computer fighter charge one (chapter 8).</summary>
    public void Fire(int id) => StartAtomic(f[id]);
    void StartAtomic(Fighter a) { if (!CanAtomic(a)) return; a.Charge = 0; a.AimYaw = a.M.Yaw; a.AimPitch = 0; w.Emit(EventKind.Charge, a.M.X, a.M.ChestY, a.M.Z, a.M.R, a.M.Id); }
    /// <summary>It stands and charges. A blow that dazes it, a hold or a fall breaks the charge, and most of the waiting is spared (web: js/monster.js nukeT).</summary>
    void Atomic(Fighter a, float dt)
    {
        var m = a.M; if (!a.Able || a.Parts.Headless || a.HurtAt > w.Time - 0.02f && a.Stun > 0) { a.Charge = -1; w.Emit(EventKind.Fizzle, m.X, m.ChestY, m.Z, m.R, m.Id); return; }
        a.Charge += dt; m.RootedFor = MathF.Max(m.RootedFor, 0.05f); float turn = 1.2f / SizeTime(m.R) * dt; a.AimYaw += Math.Clamp(Num.AngDiff(a.AimYaw, m.In.AimYaw), -turn, turn); a.AimPitch += Math.Clamp(Math.Clamp(m.In.AimPitch, -1, 0.8f) - a.AimPitch, -turn, turn); m.GuardYaw = a.AimYaw; if (a.Charge < AtomicCharge(m.R)) return;
        a.Charge = -1; m.Powers.Use(Power.Atomic); int level = Math.Max(1, m.Powers.Level(Power.Atomic)); float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), cp = MathF.Cos(a.AimPitch), dx = s * cp, dy = MathF.Sin(a.AimPitch), dz = c * cp; var b = new Beam { Width = 0.6f * m.R }; RayAim.Mouth(m, m.Yaw, a.AimPitch, out b.X, out b.Y, out b.Z);
        float len = RayLength(m.R, 3) * 1.6f; len = Clear(b.X, b.Y, b.Z, dx, dy, dz, len); len = Ground(b.X, b.Y, b.Z, dx, dy, dz, len); Fighter hit = null; for (int i = 0; i < n; i++) if (f[i] is { } o && o != a && o.M.Alive && !Mates(a, o)) { float t = MathF.Min(Meet(ref b, dx, dy, dz, o.M, 0), Meet(ref b, dx, dy, dz, o.M, o.M.Behind)); if (t < len) { len = t; hit = o; } }
        float x = b.X + dx * len, y = b.Y + dy * len, z = b.Z + dz * len; w.Emit(EventKind.Blast, x, y, z, AtomicRadius(m.R, level), m.Id, hit?.M.Id ?? -1); if (Open && hit != null && hit.Safe <= 0) { Hits[m.Id & 63]++; how = Move.Blast; Damage(a, hit, 10 * hit.M.Mass * HealthMass, 0, 9, dx, dz); hit.Safe = MathF.Max(hit.Safe, 0.05f); }   // the most one hit can do, and not the wave on top: a healthy one just survives it
        Wave(a, x, y, z, AtomicRadius(m.R, level), AtomicBlast, 8, 0.8f, false);
    }

    // ---------------------------------------------------------------- the heat ray
    public bool CanFire(Fighter a) => a.RayLevel > 0 && a.HeatLock <= 0 && a.Able && !a.Busy && a.Parts.CanFire && a.Heat > 0.04f;
    /// <summary>Whoever fires stands still, draws breath, and then only neck and trunk follow the aim; past what they can do the feet turn the body, slowly (web: js/moves.js).</summary>
    void Ray(Fighter a, float dt)
    {
        var m = a.M; a.HeatLock -= dt; int level = Math.Clamp(a.RayLevel, 1, 3); bool on = m.In.Breath && CanFire(a);
        if (!on) { if (a.RayTime > 0 && a.Heat <= 0.04f) a.HeatLock = RayLock; a.RayTime = 0; a.Beam.Lit = false; a.Heat = MathF.Min(1, a.Heat + dt * (a.HeatLock > 0 ? 0.5f : 1) * RayFill * (1 + 0.3f * a.RayLevel)); return; }
        if (a.RayTime <= 0) { a.AimYaw = m.Yaw; a.AimPitch = 0; w.Emit(EventKind.Ray, m.X, m.ChestY, m.Z, m.R, m.Id); }
        a.RayTime += dt; m.RootedFor = MathF.Max(m.RootedFor, 0.05f); a.Beam.Yaw0 = a.AimYaw; a.Beam.Pitch0 = a.AimPitch; float turn = 3.3f / SizeTime(m.R) * dt, soft = 1 - MathF.Exp(-10 / SizeTime(m.R) * dt); /* follows softly and never faster than this: no jump when something else comes under the crosshair (web: aimTick) */ a.AimYaw += Math.Clamp(Num.AngDiff(a.AimYaw, m.In.AimYaw) * soft, -turn, turn); a.AimPitch += Math.Clamp((Math.Clamp(m.In.AimPitch, RayAim.Down, RayAim.Up) - a.AimPitch) * soft, -0.8f * turn, 0.8f * turn);
        float off = Num.AngDiff(m.Yaw, a.AimYaw); if (MathF.Abs(off) > 0.9f) { m.GuardYaw = a.AimYaw - MathF.CopySign(0.85f, off); a.AimYaw = m.Yaw + Math.Clamp(off, -1.25f, 1.25f); } else m.GuardYaw = m.Yaw;
        ref var b = ref a.Beam; float s = MathF.Sin(a.AimYaw), c = MathF.Cos(a.AimYaw), cp = MathF.Cos(a.AimPitch), dy = MathF.Sin(a.AimPitch); RayAim.Mouth(m, a.AimYaw, a.AimPitch, out b.X, out b.Y, out b.Z); b.Level = level; b.Width = RayWidth[level - 1] * m.R; b.Hit = -1;
        if (!(a.RayTime >= RayDraw(m.R))) { b.Lit = false; return; } b.Lit = true; if ((a.Heat -= RayDrain[level - 1] * dt) <= 0) { a.Heat = 0; a.HeatLock = RayLock; b.Lit = false; a.RayTime = 0; return; }
        float dx = s * cp, dz = c * cp, full = RayLength(m.R, level), len = full * RayAim.Far; float open = Clear(b.X, b.Y, b.Z, dx, dy, dz, len); b.Wall = open < len; len = open; float land = Ground(b.X, b.Y, b.Z, dx, dy, dz, len); if (land < len) { len = land; b.Wall = false; } Fighter v = null;
        for (int i = 0; i < n; i++) if (f[i] is { } o && o != a && o.M.Alive && !Mates(a, o)) { float t = MathF.Min(Meet(ref b, dx, dy, dz, o.M, 0), Meet(ref b, dx, dy, dz, o.M, o.M.Behind)); if (t < len) { len = t; v = o; b.Wall = false; } }
        b.Length = len; b.ToX = b.X + dx * len; b.ToY = b.Y + dy * len; b.ToZ = b.Z + dz * len; if (v == null) return; b.Hit = v.M.Id; if (!Open || v.Safe > 0) return; v.Scorched = 0.25f;
        if (v.SweepT >= 0 && v.SweepT < v.SweepWind + v.SweepTurn && Beats(a, v)) { Lays(v); v.SweepT = -1; how = Move.Blast; a.Counter = Answers(a, v); Hurt(a, v, BurnShare, CounterDaze, 2, dx, dz); a.Counter = false; if (v.Down > 0) return; }
        how = Move.Ray; Damage(a, v, RayDamage[level - 1] * RayPvp * MathF.Min(m.Mass, v.M.Mass * CapMass) * a.Might * (v.Braced && MathF.Cos(Num.AngDiff(v.M.Yaw, MathF.Atan2(-dx, -dz))) > 0.3f ? RayGuard : v.Braced ? Brace : 1) * RayFade(len / full) * RayNear(a, len * cp / Reach(m.R, v.M.R)) * dt, 0, 0.9f * dt, dx, dz);
        if (len < full && v.Down <= 0 && v.Parts.Burn(PartAt(v.M, b.ToX, b.ToY, b.ToZ), RayBurnLimb * (0.75f + 0.25f * level) * MathF.Min(2, m.R / v.M.R) * dt)) w.Emit(EventKind.Tear, b.ToX, b.ToY, b.ToZ, v.M.R, v.M.Id, m.Id);
    }
    /// <summary>The houses, if there are any: behind them nobody is hit by a ray.</summary>
    public ICover Walls;
    /// <summary>Metres along a line until a house stands in the way.</summary>
    float Clear(float x, float y, float z, float dx, float dy, float dz, float max)
    {
        if (w.Obstacles is IRayStop wall) max = MathF.Min(max, wall.Cast(x, y, z, dx, dy, dz, max)); if (Walls == null) return max;
        float from = 1, to = max; if (Walls is Town town && !town.Along(x, y, z, dx, dy, dz, max, out from, out to)) return max; /* only where houses can stand: the ray of a giant is kilometres long */
        if (to - from > 3000) return max; /* to feel for a house every 1.5 m cost up to 16 ms a step */
        for (float t = 1 + 1.5f * MathF.Max(0, MathF.Floor((from - 1) / 1.5f)); t < to; t += 1.5f) if (Walls.Solid(x + dx * t, y + dy * t, z + dz * t)) { if (t <= 1) return 1; float lo = t - 1.5f, hi = t; for (int i = 0; i < 4; i++) { float q = 0.5f * (lo + hi); if (Walls.Solid(x + dx * q, y + dy * q, z + dz * q)) hi = q; else lo = q; } return hi; } return max;
    }
    /// <summary>Metres along a line of sight to a house, the ground or another monster.</summary>
    public float Sight(Monster m, float x, float y, float z, float dx, float dy, float dz, float max)
    {
        max = Ground(x, y, z, dx, dy, dz, Clear(x, y, z, dx, dy, dz, max)); var b = new Beam { X = x, Y = y, Z = z, Width = 0.05f * m.R }; for (int i = 0; i < n; i++) if (f[i] is { } o && o.M != m && o.M.Alive) max = MathF.Min(max, MathF.Min(Meet(ref b, dx, dy, dz, o.M, 0), Meet(ref b, dx, dy, dz, o.M, o.M.Behind))); return max;
    }
    float Ground(float x, float y, float z, float dx, float dy, float dz, float max)
    {
        float step = MathF.Max(2, max / 96), last = 0; for (float t = step; t <= max; t += step) { if (y + dy * t < MathF.Max(Island.Sea, w.Island.HeightAt(x + dx * t, z + dz * t))) { float lo = last, hi = t; for (int i = 0; i < 6; i++) { float q = 0.5f * (lo + hi); if (y + dy * q < MathF.Max(Island.Sea, w.Island.HeightAt(x + dx * q, z + dz * q))) hi = q; else lo = q; } return hi; } last = t; } return max;
    }
    /// <summary>Metres along the beam to a body (an upright barrel), or far beyond.</summary>
    static float Meet(ref Beam b, float dx, float dy, float dz, Monster o, float behind)
    {
        float hx = MathF.Sqrt(dx * dx + dz * dz); if (hx < 0.05f) return float.PositiveInfinity; float ux = dx / hx, uz = dz / hx, px = o.X - MathF.Sin(o.Yaw) * behind - b.X, pz = o.Z - MathF.Cos(o.Yaw) * behind - b.Z, along = px * ux + pz * uz, side = MathF.Abs(px * uz - pz * ux), r = 0.7f * o.R + b.Width; if (along < 0 || side > r) return float.PositiveInfinity;
        float t = MathF.Max(0, along - MathF.Sqrt(r * r - side * side)) / hx, y = b.Y + dy * t; return y < o.Y - b.Width || y > o.Y + Growth.ModelHeight * o.R + b.Width ? float.PositiveInfinity : t;
    }
    static Part PartAt(Monster o, float x, float y, float z)
    {
        float h = (y - o.Y) / o.R, left = ((x - o.X) * MathF.Cos(o.Yaw) - (z - o.Z) * MathF.Sin(o.Yaw)) / o.R, front = ((x - o.X) * MathF.Sin(o.Yaw) + (z - o.Z) * MathF.Cos(o.Yaw)) / o.R; if (h < 0.75f) return front < -0.55f && MathF.Abs(left) < 0.3f ? Part.Tail : left > 0 ? Part.LegL : Part.LegR; if (h > 1.8f && front > 0) return Part.Head; return MathF.Abs(left) > 0.33f ? left > 0 ? Part.ArmL : Part.ArmR : Part.Trunk;
    }
}
