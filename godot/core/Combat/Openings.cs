using System;
using static Deepmaw.Core.Combat.Tuning;

namespace Deepmaw.Core.Combat;

/// <summary>
/// What makes a fight turn. Who strikes and misses, or bites into a guard, stands open for a moment: the answer to it hits harder and staggers. Who gets up after a fall throws the other one back and is furious for some seconds.
/// Before this (`test/fight -- duels`) the lead never changed in 77 of 100 duels, and whoever fell first won 9 of 100.
/// </summary>
public sealed partial class Brawl
{
    /// <summary>What an answer into an opening is worth, how long it staggers, how far it throws; seconds an attacker stays open beyond its own recoil.</summary>
    public static float CounterShare = 1.6f, CounterDaze = 0.55f, CounterPush = 4, OpenMore = 0.2f;
    /// <summary>Where a person fights, each of the three big moves beats one that can be seen coming, and counts as an answer into an opening:
    /// a SWEEP beats a leap (the leaper runs into the tail and lies open); a LEAP beats a ray (breath drawn or fire lit) and a guard; a RAY beats a sweep (whoever swings stands still for two seconds). Computers among themselves keep the old rules, by which they are balanced.</summary>
    static bool Beats(Fighter a, Fighter v) => !(a.Computer && v.Computer);
    /// <summary>From this share of its wind-up on a sweep holds a leap: before that the leap comes first.</summary>
    const float SweepMeets = 0.2f; const float BurnShare = 0.35f, /* of a sweep, for one that runs into it: the answer comes on top, and half a bar was too much */ LashShare = 0.65f;
    static bool Meets(Fighter a) => a.SweepT >= SweepMeets * a.SweepWind && a.SweepT < a.SweepWind + a.SweepTurn;
    static bool Fires(Fighter a) => a.RayTime > 0 || a.Warns > 0 && a.Coming == Coming.Ray;
    static void Lays(Fighter v) => v.Bare = MathF.Max(v.Bare, 0.1f);
    /// <summary>From R 6 to 45 a hold and a shoving match last three quarters as long as their weight would ask: there the two stood chest to chest for up to 2 s with nothing new to see. Who is held needs fewer pulls in the same measure. Only where a person fights: among computers it made SKRITCH win 64 of 100.</summary>
    const float Brisk = 0.75f; static float Briskly(Fighter a, Fighter v, float r) => a.Computer && v.Computer ? 1 : Num.Lerp(1, Brisk, Num.Smooth(3, 7, r) * (1 - Num.Smooth(22, 45, r)));
    /// <summary>Getting up: seconds of fury and what a hit is then worth; how far around it (radii) the others are thrown back, how hard, how long they are dazed.</summary>
    public static float FuryTime = 7, FuryShare = 1.25f, RiseFar = 2.6f, RisePush = 6, RiseDaze = 0.7f;
    /// <summary>Health after the first fall; after later ones Tuning.UpHealth.</summary>
    public static float FirstUp = 0.7f;
    /// <summary>Duel only, a computer against a person: what its hits are multiplied by on each level (Match sets Edge from it), and what those of the person are by hero, so that four ways to play are worth the same. Fitted with `test/fight -- duelfit`.</summary>
    public static readonly float[] DuelEdge = { 1.55f, 1.6f, 1.05f, 1.15f }, HeroEdge = { 0.46f, 1.03f, 0.82f, 1.13f }, /* of a rival by its species */ RivalEdge = { 0.8f, 1.05f, 0.98f, 1.32f }; public float Edge = 1; public bool Duel;
    /// <summary>Duel only: the bigger the two are, the longer a hold locks the one who was hit first, so the same rival won 17 of 100 at R 1 and 72 at R 20. At R 1, 8, 20, 100 and beyond.</summary>
    static float SizeEdge(float r) { float x = MathF.Log2(MathF.Max(1, r)); return x < 3 ? Num.Lerp(1.52f, 0.95f, x / 3) : x < 4.32f ? Num.Lerp(0.97f, 0.7f, (x - 3) / 1.32f) : Num.Lerp(0.7f, 1.12f, Num.Clamp01((x - 4.32f) / 2.32f)); }
    /// <summary>Duel only: from the fourth minute on every hit counts for more, up to that much in the seventh: it is fought out, not waited out.</summary>
    const float LateShare = 0.7f;
    /// <summary>A leap into a guard breaks it: dazed that long.</summary>
    public static float RamDaze = 0.8f;

    /// <summary>It struck past its foe: open until it has got its balance back.</summary>
    static void Opens(Fighter a, float seconds) => a.Bare = MathF.Max(a.Bare, seconds + OpenMore);
    /// <summary>Is this hit an answer into an opening? Used up by it.</summary>
    bool Answers(Fighter a, Fighter v)
    {
        if (v.Bare <= 0 || v.Down > 0 || v.Safe > 0 || !Open) return false; v.Bare = 0; v.StunFree = 0; Counters[a.M.Id & 63]++; w.Emit(EventKind.Counter, v.M.X, v.M.ChestY, v.M.Z, a.M.R, a.M.Id, v.M.Id); return true;
    }
    /// <summary>Answers that hit an opening, by who gave them.</summary>
    public readonly int[] Counters = new int[64];
    /// <summary>Up again, and not to be trifled with.</summary>
    void Rises(Fighter a)
    {
        var m = a.M; a.Fury = FuryTime; a.Rest = 0; if (!Open) return;
        for (int i = 0; i < n; i++)
        {
            var o = f[i]; if (o == null || o == a || !o.M.Alive || o.Down > 0 || o.Safe > 0 || o.M.Air || Mates(a, o)) continue; float dx = o.M.X - m.X, dz = o.M.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if (d > RiseFar * m.R + 0.7f * o.M.R || o.M.R > 1.7f * m.R) continue;
            if (o.Attack != Attack.None && o.Victim == m.Id) End(o); o.StunFree = 0; Daze(o, RiseDaze); float k = RisePush * MathF.Min(m.R, o.M.R) * Heft(m.R / o.M.R) / Growth.Inertia(o.M.R); o.M.KnockX += dx / d * k; o.M.KnockZ += dz / d * k;
        }
    }

    /// <summary>Against a person a rival bites in two ways. The quick bite: a guard throws it off. The heavy one, drawn back longer: it goes through a guard, only a step aside or a blow into its wind-up helps. Who stands behind his guard all the time gets more of these. Before, every warning had the same answer.</summary>
    public static float FierceOften = 0.22f, FierceGuarded = 0.55f; public const float FierceMore = 0.45f, FierceShare = 1.25f, /* of a bite, when the jaws close */ Closing = 0.2f;
    bool Gathers(Fighter a, Fighter v) => a.Computer && !v.Computer && v.Down <= 0 && w.Rng.Chance(v.Braced ? FierceGuarded : FierceOften);

    /// <summary>Seconds a rival shows its blow longer to a person: to see a claw go up, to understand it and to choose takes 0.3 to 0.45 s, and up to R 14 whoever took 0.4 was bitten all the same. The better ones give nothing.</summary>
    static float ForEyes(Fighter a, Fighter v) => !a.Computer || v.Computer ? 0 : a.Skill.Wit < 0.5f ? 0.08f * (1 - 0.8f * Num.Smooth(14, 45, a.M.R)) /* a giant is slow enough */ : 0;

    /// <summary>A blow is being drawn back at this player and it walks away or aside: it steps without turning its back, as with the guard held. Before, whoever just pressed "away" had to turn round first and was bitten from R 4 on, however quick it was. Where it faces then, or NaN.</summary>
    public float Shies(int id, float x, float z, float mx, float mz)
    {
        if (mx * mx + mz * mz < 0.04f) return float.NaN; for (int i = 0; i < n; i++)
        {
            var o = f[i]; if (o == null || i == id || !o.M.Alive || o.Attack is Attack.None or Attack.Seize || o.Phase != Phase.Reach || o.Victim != id) continue; float dx = o.M.X - x, dz = o.M.Z - z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if ((mx * dx + mz * dz) / (d * MathF.Sqrt(mx * mx + mz * mz)) < 0.35f) return MathF.Atan2(dx, dz);
        }
        return float.NaN;
    }

    /// <summary>In a fight with a person the two give each other room while neither strikes: they stood in each other up to 0.62 of both radii, in the picture one dark mass. A bite reaches from 1.2, so nobody loses his chance.</summary>
    public const float RoomFar = 0.95f;
    void Apart(float dt)
    {
        for (int i = 0; i < n; i++) for (int k = i + 1; k < n; k++)
            {
                if (f[i] is not { Able: true, Busy: false } a || f[k] is not { Able: true, Busy: false } b || a.Computer == b.Computer || !Open || a.DashT > 0 || b.DashT > 0 || Mates(a, b)) continue; var m = a.M; var o = b.M; if (m.Air || o.Air || m.R > 1.7f * o.R || o.R > 1.7f * m.R) continue;
                float dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f, near = RoomFar - d / (m.R + o.R); if (near <= 0 || MathF.Abs(m.Y - o.Y) > MathF.Max(m.R, o.R)) continue; float go = MathF.Min(1, 6 * near) * 1.1f * MathF.Min(m.R, o.R) * dt, mine = o.Mass / (o.Mass + m.Mass); dx /= d; dz /= d; Shift(m, -dx * go * mine, -dz * go * mine); Shift(o, dx * go * (1 - mine), dz * go * (1 - mine));
            }
    }

    // ---------------------------------------------------------------- four ways to use the same key
    /// <summary>Seconds after which a player's string of blows starts again from the first.</summary>
    const float StringGap = 4;
    /// <summary>What a player's key does this time: GORMAUL strikes, strikes and throws; FERROX punches and then closes its press; SKRITCH claws from the front and bites from the flank; DEEPMAW bites. (Rivals choose by Style.Blows.)</summary>
    /// <summary>Checks of the bite from the front switch SKRITCH's claws off.</summary>
    public bool Claws = true;
    bool Strikes(Fighter a, Fighter v)
    {
        if (!(a.Parts.ArmLeft(true) || a.Parts.ArmLeft(false))) return false; return a.M.Species switch { Species.Gormaul => a.String % 3 < 2, Species.Ferrox => a.String % 2 == 0, /* claws in the face, teeth in the flank */ Species.Skritch => Claws && Flank(a, v) <= 1, _ => false };
    }
    /// <summary>DEEPMAW has somebody in its jaws and its player presses the key again with a way to the side or back: it tears its head round and flings the other one there, instead of holding on and feeding. From FlingFrom of the hold on; pressing forward and hammering the key changes nothing.</summary>
    public const float FlingFrom = 0.3f, FlingShare = 0.75f;
    bool Flings(Fighter a)
    {
        if (a.Computer || a.M.Species != Species.Deepmaw || a.Attack != Attack.Chomp || a.Phase != Phase.Hold || a.Torn || a.T < FlingFrom * a.Hold || f[a.Victim] is not { } v || !v.M.Alive || v.Down > 0) return false;
        var m = a.M; float x = m.In.MoveX, z = m.In.MoveZ, l = MathF.Sqrt(x * x + z * z), dx = v.M.X - m.X, dz = v.M.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if (l < 0.3f || (x * dx + z * dz) / (l * d) > 0.5f || m.R < 0.7f * v.M.R) return false;
        Tear(a, v, FlingShare); if (v.M.Alive && v.Down <= 0) { Throw(a, v, x / l, z / l); Flung[m.Id & 63]++; } return true;
    }
    /// <summary>How often each of them has flung somebody.</summary>
    public readonly int[] Flung = new int[64];
    /// <summary>SKRITCH bites short and hard from the side or from behind: that much more than from the front.</summary>
    public const float FlankShare = 1.4f, SkritchHold = 0.75f;
    static float Flank(Fighter a, Fighter v) { if (a.M.Species != Species.Skritch) return 1; float dx = a.M.X - v.M.X, dz = a.M.Z - v.M.Z; return MathF.Cos(Num.AngDiff(v.M.Yaw, MathF.Atan2(dx, dz))) < 0.4f ? FlankShare : 1; }
    /// <summary>DEEPMAW swallows what it tears off: that share of what it cost the other one heals it.</summary>
    public const float Feeds = 0.1f;

    /// <summary>What is left of a ray against another monster, by distance in reaches: whoever runs gets away singed, not felled. FERROX's carries farther, that is its way of fighting.</summary>
    static float RayNear(Fighter a, float reaches) => a.M.Species == Species.Ferrox ? 1 - 0.55f * Num.Smooth(3, 6.5f, reaches) : 1 - 0.8f * Num.Smooth(1.8f, 4.5f, reaches);
    /// <summary>What a guard held towards it leaves of a ray.</summary>
    const float RayGuard = 0.35f;
}
