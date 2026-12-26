using System;

namespace Deepmaw.Core.Combat;

/// <summary>Every number of the fight. Lengths are in radii of the body they belong to, times in seconds, damage in shares of a full health bar (web: CMB in js/combat_core.js, MEL in js/melee.js, BODY in js/body.js).</summary>
public static class Tuning
{
    // health
    public const float HealthMass = 0.12f;          // a hit that takes this share of the victim's mass empties a full bar ...
    public const float PvpScale = 0.4f; public static float PvpHealth = 0.44f;   // ... after these two factors between monsters
    /// <summary>Two rivals take longer over each other, so that the player can find them at it.</summary>
    public const float RivalsHealth = 0.7f;
    public const float MaxHit = 0.6f, RegenDelay = 3, Regen = 0.03f, EatHeal = 1.6f, EatHealMost = 0.05f, EatHot = 0.2f;
    /// <summary>What is left of healing (time and food) while a foe that fights it is within HuntedNear body lengths: running away helps once it has been shaken off, not before.</summary>
    public static float Hunted = 0, HuntedNear = 30;
    public const float LimpBelow = 0.35f, LimpSlow = 0.18f;
    // knock-down
    public const float DownTime = 2.6f, UpHealth = 0.45f, UpSafe = 1.5f, Shed = 0.12f, ShedKeep = 0.7f, Finisher = 3;
    public const float StunMost = 1.4f, StunGap = 2.5f;
    // the chomp
    public const float Chomp = 0.081f, Heavy = 0.55f, CapMass = 2.2f, QuickShare = 0.55f, FreeShare = 0.45f, ClashShare = 0.3f, Tie = 0.055f, TearAt = 0.7f, Guard = 1, FreeGuard = 2.2f, VictimMove = 0.3f;
    public const float BiteGap = 0.35f, BlowPower = 0.8f;
    public const float Brace = 0.55f;
    /// <summary>Radii a second at which the other one is thrown back when a piece comes off, and by a blow with the arm; it slides about a third of that far.</summary>
    public static float TearPush = 3.2f, TearStun = 0.12f, BlowPush = 4.4f;
    /// <summary>In a fight with a person: the two come apart after every blow, so that a new round begins, and do not stand in each other. Among computers it made FERROX, who fights from afar, win two of three, and a third of the fights had no end.</summary>
    public static float PartPush = 4.6f, PartStun = 0.28f, PartBlow = 5.2f;
    /// <summary>How long a player's jaws are drawn back (a Normal rival: 0.3): it starts at once, but biting without a thought is answered.</summary>
    public static float PlayerWind = 0.3f;
    // the heat ray: levels 1 to 3 differ in width most of all (the owner's wish: level 1 thin, level 3 thick)
    public static readonly float[] RayWidth = { 0.25f, 0.4f, 0.6f }, RayDamage = { 0.066f, 0.082f, 0.098f }, RayDrain = { 0.26f, 0.22f, 0.18f };
    public const float RayPvp = 0.45f, RayFill = 0.2f, RayLock = 2.2f, RayBurnLimb = 0.21f;
    // the sweep
    public const float SweepDamage = 0.105f, SweepPerLevel = 0.03f, SweepPush = 8.5f;
    // the dash: a leap along the ground that rams what it meets
    public const float DashFar = 2.8f, DashTime = 0.45f, RamShare = 0.5f, RamPush = 6;
    /// <summary>Radii a second during the leap: the same all the way, so that it still hits hard at the end.</summary>
    public static float DashSpeed(float r) => DashFar / DashLast(r);
    /// <summary>Seconds of a leap: a small one darts, from R 4 on it comes like something heavy (docs/PORT_MEASURES.md, 7: at R 8 it had 70 m/s, the web 37), the same way in nearly twice the time, so that one can still step aside.</summary>
    public static float DashLast(float r) => DashTime * SizeTime(r) * Num.Lerp(1, 1.75f, Num.Smooth(1.5f, 4, r));
    /// <summary>From how far a leap still reaches somebody.</summary>
    public static float DashReach(float ra, float rv) => (DashFar - 0.5f) * ra + 0.72f * (ra + rv);
    /// <summary>A guard held towards the bite: the jaws slip off. What gets through, and how much longer the biter stands there open. Whoever is this much bigger bites through it; a throw always does.</summary>
    public const float WardShare = 0.3f, WardOpen = 1.5f, WardBig = 1.6f;
    /// <summary>What a beam on its body leaves of a runner's speed.</summary>
    public const float RaySlow = 0.6f;
    // the stomp: a leap, and a wave through the ground where it lands
    public const float StompJump = 1.5f, StompDamage = 0.1f, StompPerLevel = 0.03f, StompPush = 7;
    public static float StompRadius(float r, int level) => (3.2f + 0.7f * level) * r + 3;
    // the Atomic Breath: a long charge that anyone can see and break, then one stroke that decides
    public const float AtomicBlast = 0.2f;
    public static float AtomicCharge(float r) => 2.4f * SizeTime(r);
    public static float AtomicRadius(float r, int level) => (4 + level) * r;
    // being swallowed is a fight as well (web: GRAB in js/melee_grab.js): seconds the prey can struggle, from which size ratio on it is only a morsel, the pulls it needs, seconds it is then safe from this eater
    public const float SeizeTime = 1.8f, Morsel = 8, SeizePulls = 7.6f, SeizePullsQ = 14f, SeizeDaze = 1.4f, SeizeDown = 1.76f, SeizeFall = 0.12f, SeizeHope = 8, SeizeNever = 3.5f, SeizeSafe = 3.5f, SeizeAgain = 1.2f, SeizeTorn = 0.6f;
    // the throw
    public const int ThrowEvery = 3;

    /// <summary>0 a hatchling, 1 a titan: the bigger, the slower (web: big() in js/melee.js).</summary>
    public static float Big(float r) => Num.Clamp01(MathF.Log2(1 + r / 3) / 4.5f);
    /// <summary>How much slower a body of this size does things (web: sizeT in js/moves.js).</summary>
    public static float SizeTime(float r) => Math.Clamp(MathF.Pow(MathF.Max(0.5f, r) / 8, 0.3f), 0.7f, 2);
    /// <summary>Length of a blow (web: szT in js/blows.js).</summary>
    public static float BlowTime(float r) => Math.Clamp(0.8f + 0.75f * MathF.Pow(Math.Clamp(r, 0.5f, 150) / 14, 0.42f), 0.85f, 3);
    public static float RayDraw(float r) => 0.27f * SizeTime(r);
    /// <summary>What is left of the ray's strength at so many of its lengths.</summary>
    public static float RayFade(float lengths) => 1 - 0.85f * Num.Smooth(1, RayAim.Far, lengths);
    public static float RayLength(float r, int level) => ((10 + 7 * r) * (1 + 0.18f * (level - 1)) + 10) * 1.3f;
    /// <summary>Centre distance at which a's bite can start on v.</summary>
    public static float Reach(float ra, float rv) => 1.7f * ra + 0.7f * rv;
    /// <summary>How long a beaten body of this size takes to fall (web: js/finish.js).</summary>
    public static float FallTime(Species s, float r) { float b = Big(r); (float tot, float fall) = s switch { Species.Gormaul => (0.7f, 1.23f), Species.Skritch => (0.5f, 0.75f), Species.Ferrox => (1, 1.63f), _ => (1.15f, 1) }; return (0.12f + 0.34f * b) * tot + (0.3f + 0.85f * b) * fall; }
}

/// <summary>How a species uses its body (web: STYLE in js/duel.js, SET in js/blows.js).</summary>
public sealed record Style(float Ring, float Pace, float CircleMin, float CircleMax, float HoldMin, float HoldMax, float Lunge, float Tell, float Second, float BackTime, float BackPace, float Flank, float Ray, float Sweep, float Meet, float Grit, bool Turns, float Blows)
{
    /// <summary>How hard a species hits, so that four ways of fighting are worth the same. Fitted with `test/fight -- fit`.</summary>
    /// <summary>Computers against each other: what the damage of row against column is multiplied by, so that no pair of species is one-sided (order of the enum; `test/fight -- pairs`). Never when a person is in it.</summary>
    public static readonly float[] Versus = { 1, 0.798f, 0.968f, 0.978f,  1.253f, 1, 1.066f, 1.225f,  1.033f, 0.938f, 1, 1.112f,  1.023f, 0.816f, 0.899f, 1 };
    public static readonly float[] Might = { 1.425f, 0.921f, 0.992f, 0.765f };
    static readonly Style[] all =
    {
        new(1.22f, 0.42f, 1.2f, 2.4f, 0.3f, 0.8f, 0.75f, 0.62f, 0.2f, 0.9f, 0.7f, 0, 0.5f, 0.7f, 0.55f, 1.2f, false, 0.25f),      // DEEPMAW bites and holds
        new(2.3f, 0.45f, 0.8f, 1.6f, 0.8f, 1.8f, 0.5f, 0.5f, 0.1f, 1.2f, 0.62f, 0, 0.95f, 0.9f, 0.9f, 1, false, 0.5f),               // FERROX keeps away, braces, fires
        new(1.75f, 0.36f, 0.5f, 1.1f, 0.6f, 1.5f, 0.9f, 0.85f, 0.35f, 0.6f, 0.5f, 0, 0.35f, 0.6f, 0.8f, 0.8f, false, 0.55f),          // GORMAUL charges, pounds, throws
        new(1.35f, 0.8f, 0.6f, 1.5f, 0.1f, 0.3f, 1, 0.2f, 0, 1.5f, 1, 0.55f, 0.35f, 0.8f, 0.2f, 2.2f, true, 0.25f),              // SKRITCH darts in at the side and out again
    };
    public static Style Of(Species s) => all[(int)s];
}
