using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>What the fight does to the pose: bite, hold, sweep, ray, guard, roar, a blow taken, falling, lying and getting up, lost limbs. The rules (core/Combat/Fighter) say what happens and how far it is; here it gets its shape.</summary>
public sealed partial class Mover
{
    /// <summary>The wishes of all acts of this picture, added up; the trunk, the arms and the jaw read them. Angles in radians: x forward / down, y to its left, z over to its right side.</summary>
    struct Act
    {
        public float Crouch, Forward, Rear, Bow, Twist, Side, NeckX, NeckY, Jaw, Tail;
        public float ArmsUp, ArmsOut, Elbow, ArmLeftOnly;      // both arms; then how much only the striking one moves (-1 right .. 1 left, 0 both)
        public float Grip;                                     // 0..1: the mouth is laid on Aim
        public float AimHead;                                  // 0..1: the head points along AimYaw, AimPitch
        public float Shake;
        public float FistLeft, FistRight;                      // 0..1: how far a fist is laid on Aim
        public float HandLeft, HandRight;                      // 0..1: how far a hand is busy with what it eats (Mover.Eat.cs)
        public float Drum;                                     // 0..1: both fists beat the breast
        public float UpLeft, UpRight;                          // more of ArmsUp for one of the free arms
        public float FreeLeft, FreeRight;                      // 0..1: on four legs, how far this fore limb has left the ground to strike, swing or grapple
    }
    Act act; Vector3 aim; bool hasAim, aimLow; float aimYaw, aimPitch, roarT = -1, roarLong, roarUp, hurtSeen = -99, spin; bool wasSweeping;
    readonly float[] lost = new float[7]; bool striking; float strikeSide = 1;

    // falling and rising (web: fallRise in js/kaijuAnim.js): how far it lies on its side, how far the legs are folded under it, 0..1 through the way up
    float bareK, furyK, woundK; float lying, folded, rising; int fallState; float fallP, riseU, layFor; float fallSide = 1, fallWay = -1; /* a machine is as broad as it is high: on its side it would seem to sit, so it goes over like a tower, on its back or on its face */
    public float Lying => lying;

    /// <summary>A place in the world for the jaws: the part it bites. Set by the view before Update, from the pose of the other monster.</summary>
    /// <summary>The place of the trunk, from the throat to the root of the tail, that is nearest to a point: where jaws from behind or from the side close (rules: Monster.Toward).</summary>
    public Vector3 Nearest(Vector3 from)
    {
        var a = PlaceOf(Part.Trunk); var b = ToWorld(Pose.P[Rig.Hips]); var c = b - a; from.Y = a.Y; float t = Vector3.Dot(from - a, c) / MathF.Max(1e-6f, c.LengthSquared()); return a + c * Num.Clamp01(t);
    }
    /// <param name="low">it lies on the ground</param>
    public void Aim(Vector3 world, bool low = false) { aim = world; hasAim = true; aimLow = low; }
    /// <summary>It roars for so many seconds.</summary>
    public void Roar(float seconds) { roarT = 0; roarLong = seconds; }
    /// <summary>Where a part of it is now, for whoever bites it.</summary>
    public Vector3 PlaceOf(Part p) => ToWorld(p switch
    {
        Part.Head => Pose.P[Rig.Head], Part.ArmL => Mid(Rig.Limbs[2]), Part.ArmR => Mid(Rig.Limbs[3]), Part.LegL => Mid(Rig.Limbs[0]), Part.LegR => Mid(Rig.Limbs[1]),
        Part.Tail => Rig.Tail.Length > 3 ? Pose.P[Rig.Tail[2]] : Pose.P[Rig.Hips], _ => 0.4f * Pose.P[Rig.Chest] + 0.6f * Pose.P[Rig.Neck1] + new Vector3(0, 0.05f, 0.1f),
    });
    Vector3 Mid(Rig.Limb l) => 0.6f * Pose.P[l.Lower] + 0.4f * Pose.P[l.Upper];
int hurtsSeen; Part struck; float struckT = 9, struckK;
    public Vector3 MouthAt => ToWorld(Pose.P[Rig.Head] + Vector3.Transform(Rig.Mouth, Pose.Q[Rig.Head]));

    static float Bell(float a, float b, float u) => u <= a || u >= b ? 0 : MathF.Sin(MathF.PI * (u - a) / (b - a));

    void Acts(Monster m, Fighter f, float r, float dt)
    {
        act = default; stuffs = false; float slow = 0.45f + 0.55f * soft; for (int i = 0; i < 6; i++) lost[i] = f == null ? 0 : f.Parts.Lost((Part)i); float now = f?.Down ?? m.Downed;
        FallAndRise(m, f, now, r, dt);
        // ---- a roar: breath drawn low, the head thrown up and swept round, down again
        if (roarT >= 0)
        {
            roarT += dt; float draw = 0.2f / slow, u = roarT / draw; bool on = roarT < roarLong; float a = Num.Smooth(0, 0.6f, u) * (1 - Num.Smooth(0.8f, 1.9f, u)); roarUp = Num.Damp(roarUp, on && u > 0.75f ? 1 : 0, on ? 7.2f * slow : 4 + 5 * slow, dt); float k = roarUp, sweep = MathF.Sin(MathF.Max(0, roarT - draw) * 3.4f * slow) * k;
            act.Crouch += 0.16f * a; act.Bow += 0.24f * a - 0.24f * k; act.NeckX += 0.38f * a - 0.3f * k + 0.02f * k * MathF.Sin(time * 47 * slow); act.NeckY += 0.26f * sweep; act.Twist += 0.2f * sweep; act.Tail -= 0.05f * sweep; act.Jaw += 1.05f * k + 0.04f * k * MathF.Sin(time * 41 * slow); act.ArmsUp += 0.5f * k; act.ArmsOut += 0.7f * k; act.Elbow += 0.5f * k; if (Species == Species.Gormaul) act.Drum = k; act.Rear += (Species == Species.Gormaul ? 0.42f : Species == Species.Skritch ? 0.21f : 0) * k; if (!on && k < 0.01f) { roarT = -1; roarUp = 0; }
        }
        if (m.Air && Swim < 0.5f && (f == null || !f.Stomping && !f.Flying && f.Holder < 0) && lying <= 0) { float rise = Math.Clamp(m.Vy / (6.2f * MathF.Sqrt(r * MathF.Max(1, r / 20)) + 1e-3f), -1, 1), off = MathF.Max(0, rise) * airOn, land = MathF.Max(0, -rise) * airOn; /* not from one picture to the next */ float top1 = airOn * MathF.Max(0, 1 - 1.6f * MathF.Abs(rise)); /* thrown up, folded at the top, bowed over its landing: the body goes through the arc, it does not hang in it */ act.Bow += -0.2f * off + 0.26f * top1 + 0.12f * land; act.Rear += four ? 0.3f * off - 0.24f * land : 0.3f * off - 0.2f * land; act.NeckX += -0.05f * off - 0.2f * top1 - 0.06f * land; act.ArmsOut += 0.3f * (1 - off) * airOn; act.ArmsUp += 0.5f * off - 0.3f * top1 + 0.6f * land; act.Elbow += 0.5f * top1; act.Tail += 0.05f * land; }
        OutOfTheDeep(m, r, slow, dt); droops = Num.Damp(droops, Droop, 1.8f * slow, dt); if (droops > 0.01f) { act.Crouch += 0.2f * droops; act.Bow += 0.3f * droops; act.NeckX += 0.62f * droops; act.ArmsUp -= 0.2f * droops; act.NeckY += 0.07f * droops * MathF.Sin(time * 1.1f); act.Tail += 0.02f * droops; if (C.Machine) { float jerk = MathF.Pow(MathF.Max(0, MathF.Sin(time * 2.3f)), 24); act.NeckY += 0.35f * droops * jerk; act.NeckX += 0.18f * droops * MathF.Sin(time * 0.9f); act.Twist += 0.1f * droops * jerk; act.Side += 0.08f * droops; act.ArmsOut += 0.12f * droops; } /* it runs down: a last twitch now and then */ else act.Side += 0.05f * droops * MathF.Sin(time * 1.3f); }
        feast = 0; Cheers(slow, dt); Feed(m, f, r, slow, dt); Dine(f, r, dt); Idle(m, f, dt); if (f == null) { hasAim = false; return; } if (f.Attack != Attack.Blow) striking = false;
        // ---- a blow: the body gives way where it comes from
        if (fresh) hurtSeen = f.HurtAt; if (f.HurtAt > hurtSeen) { { float k = MathF.Sqrt(m.KnockX * m.KnockX + m.KnockZ * m.KnockZ) / r, s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), ahead = (m.KnockX * s + m.KnockZ * c) / r, left = (m.KnockX * c - m.KnockZ * s) / r, hit = Math.Clamp(0.5f + 0.2f * k, 0.5f, 1.6f); squash.V -= 0.8f * hit * soft; lean.V += Math.Clamp(0.35f * ahead, -2.4f, 2.4f) * soft; tilt.V -= Math.Clamp(0.4f * left, -2, 2) * soft; neckX.V -= 2.2f * hit * soft; neckY.V += (rng.Chance(0.5f) ? 2.4f : -2.4f) * hit * soft; }
            /* by place and by force (fight lane, Fighter.HurtPart): the head snaps back, an arm turns the trunk, the belly folds it, a leg gives way, the tail swings the hips round */
            if (f.Hurts != hurtsSeen)
            {
                hurtsSeen = f.Hurts; float k = 0.35f + 0.9f * f.HurtForce, g = k * soft; struck = f.HurtPart; struckT = FightClips ? 9 : 0; struckK = k; if (FightClips) { float s1 = MathF.Sin(Yaw), c1 = MathF.Cos(Yaw); Taken(m, f, (m.KnockX * s1 + m.KnockZ * c1) / r, (m.KnockX * c1 - m.KnockZ * s1) / r); g *= 0.45f; } float l = f.HurtPart is Part.ArmL or Part.LegL ? 1 : -1;
                if (struck == Part.Head) { neckX.V -= 5.5f * g; lean.V -= 1.1f * g; } else if (struck is Part.ArmL or Part.ArmR) { tilt.V -= 1.6f * l * g; neckY.V += 2.6f * l * g; } else if (struck == Part.Trunk) { lean.V += 2.2f * g; neckX.V += 3 * g; squash.V -= 1.2f * g; } else if (struck is Part.LegL or Part.LegR) { squash.V -= 1.9f * g; tilt.V += 1.9f * l * g; } else { lean.V += 1.4f * g; neckY.V += 3 * l * g; }
            }
            hurtSeen = f.HurtAt; }
        if (struckT < 1.2f)
        {
            struckT += dt * slow; float u = struckT / 0.75f, k = u < 1 ? struckK * Num.Smooth(0, 0.12f, u) * (1 - Num.Smooth(0.2f, 1, u)) : 0, l = struck is Part.ArmL or Part.LegL ? 1 : -1;
            switch (struck) { case Part.Head: act.NeckX -= 0.5f * k; act.Jaw += 0.45f * k; act.ArmsOut += 0.3f * k; break; case Part.ArmL: case Part.ArmR: act.Twist -= 0.45f * l * k; act.ArmsUp += 0.35f * k; break; case Part.Trunk: act.Bow += 0.42f * k; act.NeckX += 0.3f * k; act.Crouch += 0.12f * k; act.Jaw += 0.3f * k; break; case Part.LegL: case Part.LegR: act.Crouch += 0.24f * k; act.Side += 0.16f * l * k; break; case Part.Tail: act.Twist += 0.3f * l * k; act.NeckY += 0.7f * l * k; act.Tail += 0.16f * k; break; }
        }
        if (f.Stun > 0) { float k = MathF.Min(1, 3 * f.Stun), t = time * 5 * slow; act.Side += 0.12f * k * MathF.Sin(t); act.NeckX += 0.3f * k; act.NeckY += 0.35f * k * MathF.Sin(t * 0.8f + 1); act.Crouch += 0.08f * k; act.Jaw += 0.2f * k; }
        /* it has struck past its foe or into a guard and stands open (rules: Fighter.Bare): it stumbles on over its own swing, arms wide, throat bare; up again after a fall it is furious (Fury): the mark on its hide burns, its breath goes hard */
        bareK = Num.Damp(bareK, f.Bare > 0 && f.Stun <= 0 && f.Down <= 0 ? 1 : 0, f.Bare > 0 ? 9 * slow : 6 * slow, dt); if (bareK > 0.01f) { act.Bow += 0.2f * bareK; act.NeckX -= 0.3f * bareK; act.NeckY += 0.22f * bareK * MathF.Sin(time * 6 * slow); act.ArmsOut += 0.4f * bareK; act.Side += 0.1f * bareK * MathF.Sin(time * 4.4f * slow); act.Jaw += 0.4f * bareK; act.Crouch += 0.08f * bareK; }
        furyK = Num.Damp(furyK, f.Fury > 0 && f.Down <= 0 ? 1 : 0, 3, dt); if (furyK > 0.01f) { feast = MathF.Max(feast, furyK * (0.6f + 0.2f * MathF.Sin(time * 9 * slow))); }
        // ---- wounded: the head hangs, the back is round
        woundK = Num.Damp(woundK, Num.Clamp01((1 - f.Health - 0.12f) / 0.76f), 4, dt); float hurt = woundK * (1 - lying); act.NeckX += 0.24f * hurt; act.Bow += 0.1f * hurt; act.Side -= 0.05f * hurt; effort = MathF.Max(effort, 0.7f * hurt);
        // ---- guard and the shoving match
        guard = Num.Damp(guard, f.Braced ? 1 : 0, 11 * slow, dt); if (guard > 0.01f) Shield(guard); if (f.Lock >= 0) { act.Crouch += 0.12f; act.Bow += 0.14f; act.NeckX -= 0.1f; act.ArmsUp += 0.7f; act.ArmsOut += 0.15f; act.Elbow += 0.7f; { lockUp = Num.Damp(lockUp, 1, 6 * slow, dt); act.FreeLeft = act.FreeRight = lockUp; act.Rear += four ? 0.5f * lockUp : 0; act.Bow += 0.16f; act.Side += 0.05f * MathF.Sin(time * 7 * slow); act.Shake += 0.4f; } }
        Warn(f, slow, dt);
        // ---- the jaws
        var before = act;
        if (f.Attack is Attack.Chomp or Attack.Quick or Attack.Throw) { Bite(f, slow); Down(f); Heave(f); }
        else if (f.Attack == Attack.Seize) { if (dine != null) { } else if (Plays && Gulps(f)) GulpAct(f); else if (Fists && Eats(f) && EndOf(f) is Finish.Smash or Finish.None && Fists) Stuff(f); else if (!Ends(f)) Gulp(f); }
        else if (f.Attack == Attack.Blow) Strike(f);
        else if (f.Holder >= 0 || dined) { act.Bow -= 0.16f; act.NeckX -= 0.3f; act.NeckY += 0.3f * MathF.Sin(time * 6.5f * slow); act.Side += 0.08f * MathF.Sin(time * 5.2f * slow); act.Jaw += 0.5f; act.ArmsUp += 0.5f + 0.3f * MathF.Sin(time * 7 * slow); act.Tail += 0.06f * MathF.Sin(time * 6 * slow); }   // held: it strains away
        if (Plays && f.Attack is (Attack.Chomp or Attack.Quick or Attack.Blow) || Punches && f.Attack == Attack.Blow || (Gnaws || Punches) && f.Attack is (Attack.Chomp or Attack.Quick)) { float grip = f.Attack == Attack.Blow ? 0 : act.Grip; act = before; act.Grip = grip; }   /* the clips act (Mover.Blows.cs) */
        Loom(f, dt);
        // ---- the ray: it braces, rears its head back while it draws, then leans into the thrust
        if (f.RayTime > 0)
        {
            float draw = Tuning.RayDraw(r), u = Num.Clamp01(f.RayTime / draw), k = f.Beam.Lit ? 1 : 0; aimYaw = Num.AngDiff(Yaw, f.AimYaw); aimPitch = f.AimPitch; if (Species == Species.Skritch) act.Rear += 0.8f * u; /* on its hind legs, or its mouth would be in the ground when it aims down */ act.AimHead = Num.Smooth(0, 0.9f, u); act.Crouch += 0.1f * u; act.Bow += -0.2f * u * (1 - k) + 0.05f * k; act.Jaw += 0.2f * u + 0.9f * k; act.ArmsOut += 0.45f * u; act.ArmsUp -= 0.4f * u; act.Elbow += 0.3f * u; act.Shake += 0.5f * k; act.Forward -= 0.05f * k;
        }
        if (f.Lock < 0) lockUp = 0; Leap(m, f, r); HandsUp();
        if (f.DashT > 0 && !Gnaws) { act.Bow += 0.22f; act.NeckX -= 0.2f; act.ArmsUp -= 0.5f; act.Crouch += 0.08f; }
        if (f.Flying) { act.ArmsUp += 0.8f + 0.5f * MathF.Sin(time * 9); act.ArmsOut += 0.6f; act.Jaw += 0.6f; act.FreeLeft = act.FreeRight = 1; }
        if (Species is Species.Deepmaw or Species.Skritch) { var still = act; Spin(m, f, r, dt); if (Plays) act = still; } else if (f.SweepT >= 0) Swing(f); else crane = 0;
        act.Side += 0.14f * (lost[4] - lost[3]);   // it leans over the leg it has left
    }

    /// <summary>Reach: head drawn back and to the side, jaws opening, then the whole front thrown forward. Hold: the jaws lie on the place, haul in jerks and wring, until the piece comes off. Recoil: back up, the mouth working.</summary>
    void Bite(Fighter f, float slow)
    {
        if (f.Phase == Phase.Reach)
        {
            float wind = MathF.Max(0.02f, f.Wind), back = f.T < wind ? Num.Smooth(0, 0.8f, f.T / wind) : 1 - Num.Smooth(wind, wind + 0.6f * (f.Contact - wind), f.T), go = Num.Smooth(wind, f.Contact, f.T);
            act.Bow += -0.24f * back + 0.24f * go; act.NeckX += -0.46f * back + 0.22f * go; act.NeckY += 0.16f * back; act.Crouch += 0.1f * back; act.Forward += -0.1f * back + 0.2f * go; act.Jaw += 0.3f * back + 1.05f * MathF.Max(0.45f * back, Num.Smooth(0, 0.6f, go)); act.ArmsUp -= 0.35f * go; act.Tail += 0.03f * back; act.Grip = hasAim ? go * go : 0;
        }
        else if (f.Phase == Phase.Hold)
        {
            float u = f.PhaseU, tear = Tuning.TearAt, haul = u < tear ? MathF.Sin(u / tear * 3 * Num.Tau) * (0.4f + 0.6f * u / tear) : 0, wring = MathF.Sin(u * 5 * Num.Tau) * (u < tear ? 0.5f + 0.5f * u : MathF.Max(0, 1 - (u - tear) * 6)); bool torn = f.Torn;
            act.Grip = hasAim && !torn ? 1 : 0; act.Jaw += torn ? 0.12f : 0.3f; act.Crouch += 0.13f; act.Bow += 0.2f - 0.16f * MathF.Max(0, haul); act.Forward += 0.12f - 0.14f * MathF.Max(0, haul); act.Side += 0.1f * wring; act.Twist += 0.2f * wring; if (torn) { float k = Bell(tear, 1.05f, u); act.NeckX -= 0.75f * k; act.Bow -= 0.35f * k; act.NeckY += 0.4f * k * MathF.Sin(time * 14 * slow); } else act.NeckY += 0.12f * wring; act.ArmsUp += 0.7f; act.Elbow += 0.3f; act.Tail += 0.05f * wring;
        }
        else { float u = f.PhaseU, k = 1 - Num.Smooth(0.2f, 1, u); act.Bow += 0.06f * k; act.NeckX -= 0.3f * k * (f.Missed ? 0.3f : 1); act.Jaw += f.Missed ? 0.5f * k : 0.3f * MathF.Max(0, MathF.Sin(u * 3 * Num.Tau)) * (1 - 0.5f * u); }   // it swallows what it tore off; a miss leaves the mouth open
    }
    /// <summary>A smaller monster in the jaws: they snap shut, the head lifts it high and shakes it, then it is thrown back and swallowed.</summary>
    void Gulp(Fighter f)
    {
        float u = Num.Clamp01(f.T / MathF.Max(0.1f, f.Hold)), lift = Num.Smooth(0.08f, 0.6f, u), toss = Num.Smooth(0.78f, 1, u), shake = MathF.Sin(u * 7 * Num.Tau) * lift * (1 - toss);
        act.Grip = hasAim ? Num.Smooth(0, 0.12f, u) * (1 - 0.95f * toss) : 0; act.Jaw += 0.95f * (1 - Num.Smooth(0.04f, 0.16f, u)) + 0.42f + 0.6f * toss; act.Crouch += 0.12f * (1 - lift); act.Bow += 0.2f * (1 - lift) - 0.28f * lift - 0.12f * toss; act.NeckX -= 0.3f * lift + 0.5f * toss;
        act.NeckY += 0.16f * shake; act.Twist += 0.1f * shake; act.ArmsUp += 0.6f; act.Elbow += 0.3f; act.Tail += 0.04f * shake; act.Rear += four ? 0.2f * lift : 0;
    }
    /// <summary>The tail sweep: it winds up against the turn, then goes once round on one foot, the tail stiff and low, and catches itself on the other. The rules leave the heading alone, so the turn is only in the picture.</summary>
    void Spin(Monster m, Fighter f, float r, float dt)
    {
        bool on = f.SweepT >= 0; if (!on) { spin = 0; wasSweeping = false; return; } wasSweeping = true; float side = f.SweepLeft ? 1 : -1, w = f.SweepWind, t = f.SweepTurn, x = f.SweepT, turn;
        if (x < w) { float b = Num.Smooth(0, 0.9f, x / w); turn = -0.5f * b; act.Crouch += 0.15f * b; act.Twist -= side * 0.3f * b; act.NeckY += side * 0.5f * b; }
        else if (x < w + t) { float u = (x - w) / t; turn = -0.5f * (1 - Num.Smooth(0, 0.25f, u)) + u * u * (3 - 2 * u) * Num.Tau; act.Crouch += 0.15f; act.Twist += side * 0.3f * Bell(0, 1, u); act.NeckY += side * 0.6f * Bell(0, 1, u); act.Side -= side * 0.12f * Bell(0, 1, u); act.Bow += 0.12f; act.Jaw += 0.4f; act.ArmsOut += 0.5f; }
        else { float k = 1 - Num.Smooth(0, 0.8f, (x - w - t) / f.SweepEnd); turn = Num.Tau + 0.16f * Bell(0, 1, (x - w - t) / f.SweepEnd); act.Crouch += 0.15f * k; act.Twist += side * 0.12f * k; }
        spin = side * turn;
    }
    /// <summary>FERROX is a machine: the legs stand braced and the whole upper body goes once round on the hip like a crane, one arm stretched out low. It winds up the other way until the arm points back, is where the rules have the blow all the way round (Brawl.Sweep), runs on to the front, stops hard and rocks back.</summary>
    void Crane(Fighter f)
    {
        float side = f.SweepLeft ? 1 : -1, w = f.SweepWind, t = f.SweepTurn, x = f.SweepT, quarter = Num.Tau / 4, u = Num.Clamp01((x - w) / t), e = Num.Clamp01((x - w - t) / f.SweepEnd), up = Num.Smooth(0, 0.8f * w, x) * (1 - Num.Smooth(0.3f, 1, e)), brake = Num.Lerp(0.95f, 0.45f, Num.Smooth(2.5f, 9, Scale)) /* a small one has a quarter of a second for it all */, stop = Num.Clamp01(e / brake);
        crane = side * (x < w ? -quarter * Num.Smooth(0, 0.92f * w, x) : x < w + t ? -quarter + Num.Tau * u * u * (3 - 2 * u) : Num.Tau - quarter * MathF.Pow(1 - stop, 1.5f) + 0.14f * MathF.Exp(-7 * MathF.Max(0, e - brake)) * MathF.Sin(MathF.Max(0, e - brake) * 16)); if (e >= 1) crane = 0;
        act.ArmLeftOnly = -side; act.ArmsOut += 1.12f * up; act.ArmsUp += 0.1f * up; act.Crouch += 0.34f * up; act.Side += side * 0.16f * Bell(0, 1, u); act.Bow += 0.1f * up;
    }
    float crane;
    /// <summary>GORMAUL and FERROX have no tail for it: up on the hind legs, both arms out, the trunk swung from one side to the other and back.</summary>
    void Swing(Fighter f)
    {
        if (C.Machine) { Crane(f); return; }
        float low = watches ? Num.Clamp01((1.35f - (watched.Y - Root.Y) / Scale) / 0.8f) : 0; /* a small one before it: the arms go lower and the back bends */ float side = f.SweepLeft ? 1 : -1, w = f.SweepWind, t = f.SweepTurn, x = f.SweepT, up = Num.Smooth(0, w, x) * (1 - Num.Smooth(w + t, w + t + f.SweepEnd, x)), u = Num.Clamp01((x - w) / t), way = x < w ? -Num.Smooth(0, w, x) : -MathF.Cos(MathF.PI * u * u * (3 - 2 * u));
        act.Twist += side * 0.75f * way * up; spin = side * 0.55f * way * up; act.ArmsOut += 1.3f * up; act.ArmsUp += (0.9f - 0.75f * low) * up; act.ArmsOut -= 0.45f * low * up; act.Bow += 0.4f * low * up; act.Crouch += 0.16f * low * up; act.Rear += four ? (0.62f - 0.4f * low) * up : 0; act.FreeLeft = act.FreeRight = up; act.Bow += 0.12f * up; act.NeckY += side * 0.4f * way * up; act.Jaw += 0.5f * up; act.Crouch += 0.08f * up;
    }

    void FallAndRise(Monster m, Fighter f, float down, float r, float dt)
    {
        float size = Math.Clamp(r, 0.7f, 40), fall = f is { Fall: > 0 } ? f.FallTime : Math.Clamp(0.36f * MathF.Sqrt(size / 1.4f), 0.3f, 0.95f), up = Math.Clamp(0.8f * MathF.Sqrt(size / 1.4f), 0.85f, 1.8f); if (f is { Flying: true } or { Prone: > 0 }) fall = 0.3f;
        bool want = down > 0.7f * up || f is { Prone: > 0.3f } or { Flying: true }; rising = 0; float e = 0, g = 0;
        if (want && fallState != 1) { fallState = 1; fallP = 0; layFor = 0; { float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), left = m.KnockX * c - m.KnockZ * s, ahead = m.KnockX * s + m.KnockZ * c; fallWay = ahead > 0.1f * r ? 1 : -1; fallSide = MathF.Abs(left) > 0.25f * MathF.Abs(ahead) + 0.05f * r ? left > 0 ? -1 : 1 : rng.Chance(0.5f) ? 1 : -1; Overturn(left / r, ahead / r); }   /* away from the blow */ } else if (!want && fallState == 1) { fallState = 2; riseU = fallP < 0.6f ? 1 - fallP : 0; wholly = fallP >= 1; }
        if (fallState == 1)
        {
            if (fallP < 1) { fallP += dt / fall; if (fallP >= 1) { fallP = 1; float k = 0.5f + 0.5f * soft; squash.V -= 2.2f * k; neckX.V += 2.5f * k; danglerX.V += 1.5f * k; for (int i = 0; i < tailXv.Length; i++) tailXv[i] += 2.6f * k * (i + 1) / tailXv.Length; } } else layFor += dt;
            float p = fallP; e = p < 1 ? MathF.Pow(Num.Smooth(0.1f, 1, p) * 0.35f + 0.65f * p * p, 1.25f) : 1 - 0.07f * MathF.Exp(-5 * layFor) * MathF.Abs(MathF.Sin(layFor * 11 * soft)); g = 0.75f * Num.Smooth(0, 0.55f, p) * (1 - e);
            if (!FightClips && f is { Down: > 0, Flying: false } && p < 0.6f)   /* beaten: the last blow throws the head back and the arms wide, for a breath it stands like that, then the knees give way */
            { float hit = Num.Smooth(0, 0.05f, p) * (1 - Num.Smooth(0.16f, 0.5f, p)), sag = Num.Smooth(0.1f, 0.34f, p) * (1 - Num.Smooth(0.34f, 0.6f, p)); act.NeckX -= 0.5f * hit; act.NeckY += 0.35f * fallSide * hit; act.Bow -= 0.2f * hit; act.Twist += 0.16f * fallSide * hit; act.Jaw += 0.75f * hit; act.ArmsOut += 0.5f * hit; act.ArmsUp += 0.35f * hit; act.Crouch += 0.3f * sag; act.NeckX += 0.3f * sag; }
        }
        else if (fallState == 2)
        {
            float before = riseU; riseU += dt / up * (m.In.MoveX != 0 || m.In.MoveZ != 0 ? 1.4f : 1); if (riseU >= 1) { fallState = 0; riseU = fallP = 0; }
            else { float u = riseU; if (C.Machine) { float even = u; u = u < 0.5f ? 0.5f * Num.Smooth(0, 0.88f, u * 2) : 0.5f + 0.5f * Num.Smooth(0.08f, 0.95f, u * 2 - 1); if (Rises && even < 0.5f) u = Num.Lerp(u, even, 0.6f); /* the arm first, the jerk of the motors when it stands on it */ } if (before < 0.88f && riseU >= 0.88f) neckY.V += (Rises ? 0 : 2.4f) * soft; if (Rises && !C.Machine) act.NeckY += 0.5f * MathF.Sin((riseU - 0.78f) / 0.22f * MathF.Tau * 1.5f) * Bell(0.78f, 1, riseU); /* he shakes his head */ rising = u; e = 1 - Num.Smooth(0, 0.46f, u); g = Num.Smooth(0, 0.3f, u) * (1 - Num.Smooth(four ? 0.6f : 0.5f, 1, u)); float heave = FightClips ? 0 : MathF.Sin(MathF.PI * Num.Smooth(0.35f, 1, u)); act.Bow += 0.26f * heave; act.NeckX += 0.2f * heave - (FightClips ? 0 : 0.5f) * Bell(0, 0.55f, u); act.ArmsOut += 0.35f * heave; act.ArmsUp += 0.5f * g; }
        }
        if (Topples) { if (fallState == 1) e = Species == Species.Skritch ? MathF.Pow(Num.Smooth(0.06f, 1.12f, fallP) / Num.Smooth(0.06f, 1.12f, 1), 1.15f) : Tipping(fallP); else if (fallState == 2) e = Rises ? 1 - Num.Smooth(0.1f, 0.92f, rising) : 1 - Num.Smooth(0.06f, 0.7f, riseU); g = 0; } limp = fallState == 0 ? 0 : fallState == 1 ? Num.Smooth(0.04f, 0.75f, e) : Num.Smooth(0.05f, 1.05f, e); lying = e < 0.001f ? 0 : e; folded = g; if (C.Machine) act.NeckX -= (Topples ? 2.3f * (1 - Carried) /* in somebody's jaws it hangs straight */ : fallWay < 0 ? 1.1f : 0.5f) * lying; else if (Topples && Species == Species.Gormaul) act.NeckX -= (onFace ? 0.8f : 1.0f) * (1 - Carried) * lying;
    }

    /// <summary>Lying on its side: height of the hips, the side bend that keeps the shoulders down, and how the limbs hang (degrees): the side on top, the side underneath: arm forward, out, elbow, hip forward, knee, thigh out.</summary>
    static readonly (float H, float Bend, float[] Top, float[] Under)[] lie =
    {
        (0.46f, 0, new[] { 46, -78, 30, 40, 66, -68f }, new[] { 60, -36, 40, 70, 92, -36f }), (0.54f, 0, new[] { -38, 50, 12, 0, 12, 14f }, new[] { -52, 34, 20, 10, 26, 8f }),
        (0.55f, 10, new[] { 48, -66, 30, 40, 64, -62f }, new[] { 78, -48, 40, 64, 88, -34f }), (0.44f, 4, new[] { 26, -66, 30, 30, 60, -66f }, new[] { 50, -40, 50, 60, 86, -36f }),
    };
    /// <summary>Limp limbs of a body that lies, blended with the pose that is there.</summary>
    void Limp(Rig.Limb l)
    {
        if (Topples) { Sprawl(l); return; }
        var a = l.Left == fallSide > 0 ? lie[(int)Species].Top : lie[(int)Species].Under; float s = l.Left ? 1 : -1, drift = 2 * MathF.Sin(time * 2.1f + (l.Left ? 0 : 2)) * MathF.Sin(time * 0.77f); var P = Pose;
        void To(int b, Quaternion q) { P.Turn[b] = Quaternion.Slerp(P.Turn[b], q, lying); P.Bone(b); }
        if (l.Fore) { To(l.Upper, Pose.Euler(-Rad * (a[0] + (C.Machine && fallWay < 0 ? 26 : 0) + drift), 0, s * Rad * a[1])); To(l.Lower, Pose.Euler(-Rad * a[2], 0, 0)); To(l.End, Quaternion.Identity); }
        else { To(l.Upper, Pose.Euler(-Rad * (a[3] - (C.Machine && fallWay < 0 ? 12 : 0) /* on its back the legs drop to the ground */ + drift), 0, s * Rad * a[5])); To(l.Lower, Pose.Euler(Rad * a[4], 0, 0)); To(l.End, Pose.Euler(0.4f, 0, 0)); }
        if (l.Toe >= 0) P.Bone(l.Toe);
    }

    // ---------------------------------------------------------------- the head goes where it must
    int[] toMouth; static readonly float[] bends = { 0.3f, 0.34f, 0.34f, 0.2f, 0.16f, 0.16f };
    /// <summary>The joints from the small of the back to the skull turn a little each, in three rounds, until the mouth lies on the point; what they cannot do is left undone.</summary>
    void MouthTo(Vector3 to, float weight)
    {
        if (weight < 0.01f) return; var P = Pose; var chain = toMouth ??= new[] { Rig.Head, Rig.Neck2, Rig.Neck1, Rig.Chest, Rig.Spine2, Rig.Spine1 }; var most = bends;
        for (int round = 0; round < 3; round++)
            for (int i = 0; i < chain.Length; i++)
            {
                int b = chain[i]; Vector3 mouth = P.P[Rig.Head] + Vector3.Transform(Rig.Mouth, P.Q[Rig.Head]), a = mouth - P.P[b], c = to - P.P[b]; float la = a.Length(), lc = c.Length(); if (la < 1e-4f || lc < 1e-4f) continue; a /= la; c /= lc;
                var axis = Vector3.Cross(a, c); float s = axis.Length(); if (s < 1e-4f) continue; float ang = Math.Min(MathF.Atan2(s, Vector3.Dot(a, c)), most[i]) * weight; Turn(b, Quaternion.CreateFromAxisAngle(axis / s, ang)); Neck(b);
            }
    }
    /// <summary>The head points along a direction (yaw against the body, pitch up), shared out over neck and chest.</summary>
    void HeadAlong(float yaw, float up, float weight)
    {
        if (weight < 0.01f) return; var P = Pose; var want = new Vector3(MathF.Sin(yaw) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(yaw) * MathF.Cos(up)); Span<int> chain = stackalloc int[] { Rig.Chest, Rig.Neck1, Rig.Neck2, Rig.Head }; Span<float> share = stackalloc float[] { 0.2f, 0.33f, 0.5f, 1 };
        for (int i = 0; i < 4; i++) { var fwd = Vector3.Transform(Vector3.UnitZ, P.Q[Rig.Head]); var axis = Vector3.Cross(fwd, want); float s = axis.Length(); if (s < 1e-4f) return; Turn(chain[i], Quaternion.CreateFromAxisAngle(axis / s, MathF.Atan2(s, Vector3.Dot(fwd, want)) * share[i] * weight)); Neck(chain[i]); }
    }
    /// <summary>Turns a solved bone by q, given in the frame of the model.</summary>
    void Turn(int b, Quaternion q) { var parent = Pose.Q[Rig.Parent[b]]; Pose.Turn[b] = Quaternion.Normalize(Quaternion.Conjugate(parent) * q * parent * Pose.Turn[b]); }
    void Neck(int from) { if (from == Rig.Spine1) Pose.Bone(Rig.Spine1); if (from == Rig.Spine1 || from == Rig.Spine2) Pose.Bone(Rig.Spine2); if (from != Rig.Neck1 && from != Rig.Neck2 && from != Rig.Head) Pose.Bone(Rig.Chest); if (from != Rig.Neck2 && from != Rig.Head) Pose.Bone(Rig.Neck1); if (from != Rig.Head) Pose.Bone(Rig.Neck2); Pose.Bone(Rig.Head); }
}
