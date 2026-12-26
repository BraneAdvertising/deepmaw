using System;
using Deepmaw.Core.Combat;
using static Deepmaw.Core.Combat.Tuning;

namespace Deepmaw.Core.Ai;

public enum Mood : byte { Approach, Stare, Circle, Watch, Tell, Rush, Recover, Trade, Finish, Back, Evade, Ray, Steal, Part }

/// <summary>How a computer rival fights somebody of its own size (web: js/duel.js). Modes say who and when; this says how, through nothing but the commands a player has.
/// It sees only what its foe STARTS (a bite drawn back, a sweep, a ray), and answers after Skill.Read seconds: rightly with the chance Skill.Dodge, or it is baited.
/// It keeps the ring of its species, shows its own big attack before it comes, steps back out after an exchange, and stands and trades when it is not left alone.</summary>
public sealed class Duelist
{
    /// <summary>Not every attack is read, even by the best: two that dodge everything never finish.</summary>
    public static float DodgeShare = 0.8f, HumanShare = 1;
    /// <summary>How much sooner it comes back at a person than at another computer (share of Skill.Rest).</summary>
    public static float HumanRest = 0.2f;
    public Mood Mood { get; private set; }
    float t, until, rest, turn = 1, heading, crowd, seenAt = -1, ringK = 1, lastGap, closing, rayFor, stuck, trade, hurry = 1; bool punished; bool seen, wasMine, wasHeld, tired, stared, landed, charge, turnNow = true, early, wary, waits; /* what a person can see of its wit, counted for the tests */ public int Openings, Punished, Early, Waited, Parted, IntoGuard, Rushes, Broke; int loot = -1; float lootAt; readonly int[] near = new int[48];

    public void Begin() { Set(Mood.Approach); rest = 0; crowd = 0; seen = wasMine = wasHeld = tired = false; seenAt = -1; lastGap = -1; turnNow = true; }
    /// <summary>For films and checks: what it does next (0 a leap, 1 its ray, 2 a sweep).</summary>
    public void Order(int what, Fighter a) { if (what == 0) { charge = true; wary = false; a.M.Powers.SetLevel(Power.Dash, 1); Set(Mood.Tell, a.Style.Tell * (0.6f + a.Skill.Wind) * SizeTime(a.M.R)); } else if (what == 1) { a.Heat = 1; a.HeatLock = 0; Set(Mood.Ray, 2); } else swing = true; }
    bool swing, parted;
    /// <summary>Below this health a rival breaks off once, gets room and comes back; from PartAgain on it may do so again. Seconds it runs, reaches it wants between the two.</summary>
    public const float PartAt = 0.35f, PartAgain = 0.6f, PartTime = 2.4f, PartFar = 2.6f;
    void Set(Mood m, float length = 0) { Mood = m; t = 0; until = length; }

    public void Step(World w, Brawl g, Fighter a, Fighter v, float dt)
    {
        var m = a.M; var o = v.M; ref var c = ref m.In; float run = 0; c.Bite = c.Sweep = c.Breath = c.Jump = c.Guard = c.Dash = c.Stomp = c.Atomic = false; c.Run = false; c.MoveX = c.MoveZ = 0; a.Braced = false; a.Warns = 0; a.Coming = Coming.Some; /* held or thrown it announces nothing: the warning stood there for four seconds */ if (!o.Alive) { m.GuardYaw = float.NaN; return; }
        o.Toward(m.X, m.Z, out float dx, out float dz); float d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f, at = MathF.Atan2(dx, dz), reach = Reach(m.R, o.R), ring = a.Style.Ring * reach * ringK, off = MathF.Abs(Num.AngDiff(m.Yaw, at)); t += dt; rest -= dt; rayFor -= dt; hurry = v.Computer ? 1 : HumanRest; if (lastGap < 0) lastGap = d; closing = Num.Damp(closing, (lastGap - d) / dt, 6, dt); lastGap = d;
        if (a.Holder >= 0 || a.Lock >= 0) { m.GuardYaw = float.NaN; wasHeld |= a.Holder >= 0; return; }
        if (!a.Able || a.Parts.Headless) { tired = true; m.GuardYaw = float.NaN; return; }
        if (tired) { tired = false; if (w.Rng.Chance(0.35f + 0.5f * a.Skill.Dodge) && d < 1.4f * reach) Attack(w, a, true); else Out(w, a); }
        bool mine = a.Attack != Combat.Attack.None; if (mine) { landed = !a.Missed; wasMine = true; seenAt = -1; return; }
        { bool was = turnNow; turnNow = g.MyTurn(a); if (turnNow && !was && !wasMine && v.Down <= 0 && d < 2.6f * reach) { rest = 0; Attack(w, a, false); } }   /* now it: the warning first, then it comes */ if (wasMine) { wasMine = false; g.TurnOver(a); After(w, a, v, d, reach); }
        if (wasHeld) { wasHeld = false; if (w.Rng.Chance(0.5f)) Attack(w, a, true); else Out(w, a); }
        if (swing) { swing = false; c.Sweep = true; return; }
        if (a.SweepT >= 0) return;
        /* badly hurt: out of there once, and then back in, with a warning. */ if (a.Health > PartAgain) parted = false; else if (!parted && a.Health < PartAt && a.Down <= 0 && v.Down <= 0 && !a.Busy && d < 1.6f * reach) { parted = true; Parted++; Set(Mood.Part, PartTime * SizeTime(m.R)); if (g.CanDash(a)) { float b = at + MathF.PI + 0.4f * turn; c.Dash = true; c.MoveX = MathF.Sin(b); c.MoveZ = MathF.Cos(b); m.GuardYaw = float.NaN; return; } }
        crowd = d < 0.95f * reach ? crowd + dt : MathF.Max(0, crowd - 1.5f * dt);
        if (Mood != Mood.Part) Sense(w, g, a, v, d, reach, dt);
        if (v.Down > 0 && Mood != Mood.Finish) Set(Mood.Finish); else if (v.Down <= 0 && Mood == Mood.Finish) Out(w, a);

        /* a foe that runs away is run down: no circling, no guard, straight after it, and the jaws as soon as they reach */
        bool flees = v.Down <= 0 && (!v.Computer || v.Foe < 0) /* SKRITCH darts out and in again: that is no flight */ && o.SpeedNow > 0.55f * o.Speed && MathF.Cos(Num.AngDiff(at, MathF.Atan2(o.Vx, o.Vz))) > 0.4f; if (flees && d > 0.9f * reach && (Mood is Mood.Circle or Mood.Watch or Mood.Stare || Mood == Mood.Back && rest <= 0)) Set(Mood.Approach);
        float want = at, pace = 1; bool guard = true;
        /* FERROX wants room: a leap backwards out of the other one's reach */
        if (m.Species == Species.Ferrox && d < 1.35f * reach && Mood is Mood.Circle or Mood.Watch or Mood.Back && v.Down <= 0 && g.CanDash(a) && w.Rng.Chance(2.2f * dt)) { float b = at + MathF.PI + 0.5f * turn; c.Dash = true; c.MoveX = MathF.Sin(b); c.MoveZ = MathF.Cos(b); m.GuardYaw = at; Set(Mood.Back, 0.6f); return; }
        if (m.Species == Species.Skritch && (lootAt -= dt) <= 0 && Mood == Mood.Back && v.Health > 0.25f) { lootAt = 0.4f; if (Loot(w, m, o)) { lootAt = w.Rng.Range(5, 9); Set(Mood.Steal, 1.6f); } }   /* while it is on its way out anyway */
        if (!turnNow && Mood is Mood.Rush or Mood.Tell or Mood.Trade && !turnNow) { charge = false; Out(w, a); }   /* another one is at it: back into the ring */
        if (!turnNow) ring = MathF.Max(1.45f * ring, 2 * reach);
        a.Warns = 0; switch (Mood)
        {
            case Mood.Approach:   // from afar it runs, facing where it goes; near the ring it takes its guard
                guard = !flees && d < 2.2f * reach; run = flees || d > 2.6f * reach ? 1 : 0; want = at + (!flees && d > 1.6f * reach ? a.Style.Flank * turn : 0); if (flees && d < 0.95f * reach) { if (off < 0.7f && a.Rest <= 0) c.Bite = true; break; } if (d > 1.15f * reach && closing < 0.25f * m.Speed && v.M.SpeedNow > 0.4f * v.M.Speed)   // it runs away: a leap after it, or the ray in its back
                {
                    if (d < DashReach(m.R, o.R) && off < 0.5f && g.CanDash(a) && w.Rng.Chance((1 + 3 * a.Skill.Aggression) * dt)) { c.Dash = true; Set(Mood.Rush, 1.4f); heading = at; break; }
                    if (d < (m.Species == Species.Ferrox ? 5 : t > 6 ? 6.5f /* a long chase: at the same pace one swam round the island before it for twenty minutes. From there it hardly burns, but it slows */ : 3) * reach && d < 0.85f * RayLength(m.R, a.RayLevel) && off < 0.6f && a.Heat > 0.5f && g.CanFire(a) && w.Rng.Chance((0.4f + 1.6f * a.Style.Ray) * dt)) { Set(Mood.Ray, w.Rng.Range(1.6f, 2.8f)); break; }
                }
                if (!flees && d < 1.25f * ring) { if (!stared && w.Rng.Chance(0.7f)) Set(Mood.Stare, w.Rng.Range(0.7f, 1.3f)); else Ring(w, a); stared = true; } break;
            case Mood.Stare: pace = 0; if (t > until || d < 0.9f * reach) Ring(w, a); break;
            case Mood.Circle:
                { float need = (d - ring) / reach; want = at + turn * MathF.PI / 2 * Num.Clamp01(1 - MathF.Abs(need) * 1.4f); if (need < -0.12f) want = at + turn * (MathF.PI / 2 + 1.1f * Num.Clamp01(-need * 2.5f)); pace = MathF.Min(1, a.Style.Pace + 0.8f * MathF.Abs(need)); if (d > 2 * ring) { Set(Mood.Approach); break; } if (Blocked(m, dt)) turn = -turn; if (t > until) Choose(w, g, a, v, d, reach, off); break; }
            case Mood.Watch: pace = d < 0.9f * ring ? 0.5f : 0; want = at + MathF.PI; a.Braced = m.Species == Species.Ferrox || v.Winding; if (t > until) Choose(w, g, a, v, d, reach, off); break;
            case Mood.Tell:   // the warning before the big one: rooted, and at the end it no longer turns
                pace = 0; a.Warns = Num.Clamp01(t / until); if (charge && g.CanDash(a)) { a.Coming = Coming.Leap; if (!v.Computer && t < 0.65f * until && d < 1.5f * reach) { pace = 0.9f; want = at + MathF.PI; } /* it backs away to take its run-up: that is how one knows */ } if (t < 0.7f * until) heading = at; if (t > until && wary && v.Braced && d < DashReach(m.R, o.R) && d > 0.8f * (m.R + o.R) && off < 0.5f && g.CanDash(a)) { c.Dash = true; c.MoveX = MathF.Sin(at); c.MoveZ = MathF.Cos(at); Broke++; Set(Mood.Rush, 1.2f); heading = at; return; } /* a guard is broken by a leap */ if (t > until && wary && v.Braced && t < until + 2.4f) { if (!waits) { waits = true; Waited++; } heading = at; break; }   /* it sees the guard and waits for it to drop */ if (t > until) { Set(Mood.Rush, 2.6f); run = 1; if (charge && g.CanDash(a) && off < 0.8f) { c.Dash = true; want = heading; } charge = false; } break;
            case Mood.Steal:   // SKRITCH: off with what was torn out
                {
                    var f = w.Food; guard = false; run = 1; if (loot < 0 || !f.Alive[loot] || t > until) { loot = -1; Ring(w, a); break; } float lx = f.X[loot] - m.X, lz = f.Z[loot] - m.Z, l = MathF.Sqrt(lx * lx + lz * lz) + 1e-3f; want = l < 0.3f * m.R ? m.Yaw : MathF.Atan2(lx, lz); break;
                }
            case Mood.Rush:
                run = 1; if (t < 0.35f || a.Skill.Aggression > 0.8f) heading += Num.AngDiff(heading, at) * MathF.Min(1, 3 * dt); want = heading; guard = false; if (v.Computer /* at a person it leaps only when it has shown it: Tell */ && d > 1.2f * reach && d < DashReach(m.R, o.R) && off < 0.4f && g.CanDash(a) && w.Rng.Chance((a.Style.Turns ? 4 : 1.6f) * dt)) c.Dash = true; if (wary && v.Braced && d < 1.35f * reach /* also right in front of it, where a leap has put it: the good ones bit into the guard there */) { if (!waits) { waits = true; Waited++; } Ring(w, a); break; }   /* broken off before the guard: a feint */ if (d < (early ? 1.3f : 0.92f) * reach && off < 0.75f && a.Rest <= 0) { if (early) Early++; if (v.Braced) IntoGuard++; c.Bite = true; break; } if (t > until || t > 0.4f && MathF.Cos(Num.AngDiff(heading, at)) < 0.1f) Set(Mood.Recover, 0.7f * a.Skill.Rest); break;
            case Mood.Recover: pace = 0; guard = false; if (t > until) Out(w, a); break;   // it missed: a moment to punish it
            case Mood.Trade:
                pace = d > 0.8f * reach ? 0.8f : 0; trade -= dt; if (d < 0.95f * reach && off < 0.7f && a.Rest <= 0 && rest <= 0 && !(wary && v.Braced) /* the good ones do not bite into a guard here either */) { c.Bite = true; rest = a.Skill.Rest * hurry * w.Rng.Range(0.25f, 0.7f); } else if (d < 0.9f * reach && w.Rng.Chance((v.Computer ? 0.7f : 1.3f) * a.Style.Sweep * dt)) c.Sweep = true; else if (g.CanStomp(a) && w.Rng.Chance(0.5f * a.Style.Lunge * dt)) c.Stomp = true; if (d > 1.6f * reach || trade < 0) Out(w, a); break;
            case Mood.Finish:
                guard = false; run = d > 1.5f * reach ? 1 : 0; pace = d < 0.62f * (m.R + o.R) * 1.1f ? 0.1f : 1; if (!turnNow) { pace = d < 1.6f * reach ? 0 : 1; break; } if (v.Fall <= 0 && d < 0.9f * reach && off < 0.7f && a.Rest <= 0) c.Bite = true; break;
            case Mood.Back:
                want = at + MathF.PI + 0.35f * turn; guard = !a.Style.Turns || d < 0.9f * reach; pace = a.Style.BackPace; if (a.Style.Turns) run = 1; if (t > until || d > 1.35f * ring) { if (rest <= 0 && d < 1.3f * ring && w.Rng.Chance(0.4f)) Choose(w, g, a, v, d, reach, off); else Ring(w, a); } break;
            case Mood.Part: want = at + MathF.PI + 0.4f * turn; run = 1; guard = false; if (t > until || d > PartFar * reach) { rest = 0; if (d < 1.2f * PartFar * reach) Attack(w, a, false); else Set(Mood.Approach); } break;
            case Mood.Evade: want = at + turn * (MathF.PI / 2 + 0.75f); run = 1; pace = 1; if (t > until) { if (d < 1.15f * reach && (v.Phase == Phase.Recoil || v.Missed || v.SweepT >= 0) && !v.Sweeping) Attack(w, a, true); else Ring(w, a); } break;
            case Mood.Ray:
                pace = 0; { float tell = 0.55f * (0.6f + a.Skill.Wind) * SizeTime(m.R) + 0.15f; if (t < tell) { a.Warns = Num.Clamp01(t / tell); a.Coming = Coming.Ray; until += dt; if (d < 0.85f * reach) Set(Mood.Watch, 0.2f); break; } } /* it draws breath, and one sees it */ if (!g.CanFire(a) && a.RayTime <= 0 || t > until || d < 0.85f * reach || off > 1.2f) { rayFor = w.Rng.Range(8, 13) / (0.7f + a.Style.Ray) * (m.Species == Species.Ferrox ? 0.5f : 1); Set(Mood.Watch, 0.2f); break; }
                float err = (0.11f - 0.09f * a.Skill.Aggression) * (0.55f + 0.75f * MathF.Exp(-0.9f * a.RayTime)), q = w.Time * 1.7f + 2.1f * m.Id; c.Breath = true; c.AimYaw = at + err * MathF.Sin(q); c.AimPitch = RayAim.Pitch(m, d, o.Y + 1.1f * o.R) + 0.6f * err * MathF.Sin(1.37f * q + 1); break;
        }
        if (turnNow && crowd > a.Style.Grit * (0.5f + a.Skill.Read) && Mood is Mood.Circle or Mood.Watch or Mood.Back or Mood.Stare) { crowd = 0; trade = w.Rng.Range(1.6f, 3.4f); Set(Mood.Trade); }   // it is not left alone: it stands its ground
        /* it waits for its turn: out of the way of the one who attacks, on the other side of the foe, and one can see that it waits */
        if (!turnNow && v.Down <= 0 && Mood is Mood.Circle or Mood.Watch or Mood.Back or Mood.Recover && !turnNow)
        {
            int k = g.TurnOf(v); if (k >= 0 && k != m.Id) { var q = w.Monsters[k]; float side = Num.AngDiff(MathF.Atan2(m.X - o.X, m.Z - o.Z), MathF.Atan2(q.X - o.X, q.Z - o.Z)); if (MathF.Abs(side) < 1.9f) turn = side > 0 ? 1 : -1; }
            if (d < 0.9f * ring) { want = at + MathF.PI - 0.8f * turn; pace = 1; run = 1; guard = d < 1.1f * reach; }
        }
        if (Shore(w, m, o, ref want)) pace = MathF.Max(pace, 0.4f);
        c.Run = run > 0; c.MoveX = MathF.Sin(want) * pace; c.MoveZ = MathF.Cos(want) * pace; if (Mood != Mood.Ray || a.RayTime <= 0) m.GuardYaw = guard ? at : float.NaN;
    }

    /// <summary>Torn flesh that does not lie at its foe's feet.</summary>
    bool Loot(World w, Monster m, Monster o)
    {
        int n = w.Food.Near(m.X, m.Z, 7 * m.R, near, 0.02f * m.R); float best = 0; loot = -1; for (int i = 0; i < n; i++)
        {
            int e = near[i]; if ((FoodKind)w.Food.Kind[e] != FoodKind.Debris || w.Food.Size[e] > m.MaxFood || w.Food.Size[e] < 0.08f * m.R) continue; float mx = w.Food.X[e] - m.X, mz = w.Food.Z[e] - m.Z, ox = w.Food.X[e] - o.X, oz = w.Food.Z[e] - o.Z, d = MathF.Sqrt(mx * mx + mz * mz); if (ox * ox + oz * oz < 2.25f * o.R * o.R) continue;
            float worth = MathF.Cbrt(w.Food.Mass[e]) / (d + 2 * m.R); if (worth > best) { best = worth; loot = e; }
        }
        return loot >= 0;
    }
    /// <summary>Against a person it circles and watches shorter: a Normal rival came four times in a whole duel.</summary>
    public static float Press = 0.42f; static float Haste(World w, Fighter a) => a.Foe >= 0 && w.Monsters[a.Foe].IsPlayer ? Press : 1;
    void Ring(World w, Fighter a) { ringK = w.Rng.Range(0.92f, 1.12f); if (w.Rng.Chance(0.4f)) turn = -turn; Set(Mood.Circle, w.Rng.Range(a.Style.CircleMin, a.Style.CircleMax) * MathF.Sqrt(a.Skill.Rest) * Haste(w, a)); }
    void Out(World w, Fighter a) { if (w.Rng.Chance(0.4f)) turn = -turn; Set(Mood.Back, a.Style.BackTime * w.Rng.Range(0.8f, 1.3f)); rest = a.Skill.Rest * hurry * w.Rng.Range(0.5f, 1.3f) * MathF.Sqrt(Haste(w, a)); }
    /// <summary>How often a rival's announced attack on a person is a leap, if there is room for one.</summary>
    const float LeapOften = 0.7f;
    void Attack(World w, Fighter a, bool snap)
    {
        heading = a.M.Yaw; Rushes++; waits = false; bool person = a.Foe >= 0 && w.Monsters[a.Foe].IsPlayer; early = person && w.Rng.Chance(0.55f * (1 - a.Skill.Wit)); wary = person && w.Rng.Chance(a.Skill.Wit);
        if (person) { var o = w.Monsters[a.Foe]; float d = MathF.Sqrt((o.X - a.M.X) * (o.X - a.M.X) + (o.Z - a.M.Z) * (o.Z - a.M.Z)); if (snap) charge = false; else charge |= a.M.Powers.Ready(Power.Dash) && d < DashReach(a.M.R, o.R) && w.Rng.Chance(LeapOften); }
        if (snap) Set(Mood.Rush, 1.2f); else Set(Mood.Tell, a.Style.Tell * (0.6f + a.Skill.Wind) * SizeTime(a.M.R)); }
    /// <summary>What to do next when it has circled or watched long enough.</summary>
    void Choose(World w, Brawl g, Fighter a, Fighter v, float d, float reach, float off)
    {
        if (!turnNow) { if (w.Rng.Chance(0.4f)) Set(Mood.Watch, Haste(w, a) * w.Rng.Range(a.Style.HoldMin, a.Style.HoldMax)); else Ring(w, a); return; }   /* it waits for its turn */
        /* GORMAUL waits until there is room for a charge, warns, and comes like a landslide */
        if (a.M.Species == Species.Gormaul && rest <= 0.4f && v.Down <= 0 && off < 0.9f && d > 1.25f * reach && d < DashReach(a.M.R, v.M.R) && g.CanDash(a) && w.Rng.Chance(0.55f + 0.4f * a.Skill.Aggression)) { charge = true; Attack(w, a, false); return; }
        if (a.M.Species == Species.Ferrox && d > 1.5f * reach && v.Health > 0.3f && w.Rng.Chance(0.6f)) { if (rayFor <= 0 && off < 0.6f && a.Heat > 0.4f && g.CanFire(a)) Set(Mood.Ray, w.Rng.Range(1.4f, 2.6f)); else if (w.Rng.Chance(0.5f)) Set(Mood.Watch, Haste(w, a) * w.Rng.Range(a.Style.HoldMin, a.Style.HoldMax)); else Ring(w, a); return; }   // from afar it fires or waits for the next shot
        if (rest > 0) { if (Mood == Mood.Circle && w.Rng.Chance(0.45f)) Set(Mood.Watch, Haste(w, a) * w.Rng.Range(a.Style.HoldMin, a.Style.HoldMax) * a.Skill.Rest); else Ring(w, a); return; }
        if (rayFor <= 0 && off < 0.6f && d > 1.15f * reach && d < 0.85f * RayLength(a.M.R, a.RayLevel) && a.Heat > 0.5f && g.CanFire(a) && w.Rng.Chance(a.Style.Ray)) { Set(Mood.Ray, w.Rng.Range(1.3f, 2.4f)); return; }
        if (d < 1.05f * reach && g.CanSweep(a) && w.Rng.Chance((v.Computer ? 0.45f : 0.8f) * a.Style.Sweep)) { a.M.In.Sweep = true; rest = 0.5f; Ring(w, a); return; }
        bool weary = v.Health < 0.4f || v.Stun > 0 || v.Phase == Phase.Recoil && v.Attack != Combat.Attack.None; if (weary || w.Rng.Chance(0.35f + 0.6f * a.Skill.Aggression + (Haste(w, a) < 1 ? 0.3f : 0) /* six seconds went by in which it walked round a person and did nothing */)) Attack(w, a, !w.Rng.Chance(a.Style.Lunge)); else if (w.Rng.Chance(0.5f)) Set(Mood.Watch, Haste(w, a) * w.Rng.Range(a.Style.HoldMin, a.Style.HoldMax)); else Ring(w, a);
    }
    void After(World w, Fighter a, Fighter v, float d, float reach)
    {
        if (v.Down > 0) { Set(Mood.Finish); return; } if (!landed) { Set(Mood.Recover, 0.55f * a.Skill.Rest); return; }
        if (w.Rng.Chance(a.Style.Second) && d < 1.1f * reach) { rest = 0; trade = 1.5f; Set(Mood.Trade); return; } Out(w, a);
    }
    /// <summary>The foe starts something: seen after Read seconds, answered rightly with the chance Dodge. FERROX plants its feet instead of stepping aside.</summary>
    void Sense(World w, Brawl g, Fighter a, Fighter v, float d, float reach, float dt)
    {
        /* its jaws are still closing after a bite: the moment to strike back */
        bool open = v.Attack != Combat.Attack.None && v.Phase == Phase.Recoil || v.SweepT > v.SweepWind + v.SweepTurn; if (!open) punished = false;
        else if (turnNow && !punished && d < 1.25f * reach && a.Rest <= 0 && Mood is not (Mood.Rush or Mood.Tell or Mood.Trade or Mood.Finish)) { punished = true; Openings++; if (w.Rng.Chance(v.Computer ? 0.15f * (0.6f + a.Skill.Aggression) : 0.1f + 0.9f * a.Skill.Wit)) { Punished++; Attack(w, a, true); return; } }
        bool danger = v.Winding && (v.Attack == Combat.Attack.None ? d < 1.15f * Brawl.SweepReach(v.M, a.M) : v.Victim == a.M.Id) || v.Beam.Hit == a.M.Id && v.Beam.Lit;
        if (v.Charge > 0.3f && a.Rest <= 0 && Mood is not (Mood.Rush or Mood.Finish) && d < 3.2f * reach) { heading = a.M.Yaw; Set(Mood.Rush, 3); if (g.CanDash(a) && d > 1.3f * reach) a.M.In.Dash = true; return; }   // an Atomic Breath is broken by whoever gets there in time
        if (!danger) { seen = false; seenAt = -1; return; } if (seen) return; if (seenAt < 0) { seenAt = 0; return; } seenAt += dt; if (seenAt < a.Skill.Read * 0.6f) return; seen = true;
        if (!w.Rng.Chance((v.Computer ? DodgeShare : HumanShare) * a.Skill.Dodge)) return; if (Mood is Mood.Rush or Mood.Tell && w.Rng.Chance(a.Style.Meet)) return;   // it meets the attack head-on
        if (Plants(a, w)) { a.Braced = true; Set(Mood.Watch, 0.7f); return; } if (w.Rng.Chance(0.5f)) turn = -turn; if (v.Beam.Lit && g.Walls != null) { if (Hides(g, a, v, turn, d)) { } else if (Hides(g, a, v, -turn, d)) turn = -turn; }   /* out of the ray, and behind a house if one is near */ Set(Mood.Evade, w.Rng.Range(0.35f, 0.6f) * SizeTime(a.M.R));
    }
    /// <summary>Would a few steps to this side bring a house between it and the foe?</summary>
    static bool Hides(Brawl g, Fighter a, Fighter v, float side, float d) { var m = a.M; var o = v.M; float at = MathF.Atan2(o.X - m.X, o.Z - m.Z) + side * (MathF.PI / 2 + 0.75f), s = 3.5f * m.R; return g.Walls.Blocks(o.X, o.Y + 1.75f * o.R, o.Z, m.X + MathF.Sin(at) * s, m.ChestY, m.Z + MathF.Cos(at) * s); }
    static bool Plants(Fighter a, World w) => a.M.Species == Species.Ferrox ? w.Rng.Chance(0.7f) : w.Rng.Chance(0.15f);
    /// <summary>It wants to walk and does not get anywhere.</summary>
    bool Blocked(Monster m, float dt) { stuck = m.SpeedNow > 0.05f * m.Speed && MathF.Abs(m.X - m.PrevX) + MathF.Abs(m.Z - m.PrevZ) < 0.1f * m.SpeedNow * dt ? stuck + dt : 0; if (stuck < 0.5f) return false; stuck = 0; return true; }
    /// <summary>Not backwards into the sea.</summary>
    static bool Shore(World w, Monster m, Monster o, ref float want)
    {
        if (m.Depth > 0.6f * m.R && o.Depth > 0.4f * o.R) return false;   /* both swim: then they fight there, and do not turn home in the middle of it */
        if (o.Depth > 0.3f * o.R && MathF.Cos(Num.AngDiff(want, MathF.Atan2(o.X - m.X, o.Z - m.Z))) > 0.25f) return false;   /* forward to a foe that stands in the water: whoever stood half a body deep was safe, the rival trod to and fro on the beach for ever */
        if (m.R > 45) return false;   /* from 100 m up the sea is no obstacle, and home may be far away or eaten */ float s = 3 * m.R; if (w.Island.HeightAt(m.X + MathF.Sin(want) * s, m.Z + MathF.Cos(want) * s) > -0.4f * m.R) return false; float home = MathF.Atan2(-m.X, -m.Z); if (MathF.Cos(Num.AngDiff(want, home)) > 0.2f) return false; want += Num.AngDiff(want, home) * 0.7f; return true;
    }
}
