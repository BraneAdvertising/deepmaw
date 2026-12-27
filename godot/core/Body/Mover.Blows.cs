using System;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>
/// The fight by clips (docs/MOTION.md, group B): key poses by hand (tools/motion/deepmaw_fight.py), so far for DEEPMAW: both bites, the tail, the claw, blows taken from three sides, falling and getting up.
/// The rules hold the clock: a clip is stretched so that its blow lands in the step in which the rules strike. The formulas of Mover.Acts and Mover.Moods stand back for these moves; the grip (Mover.Grip.cs) lies on top.
/// </summary>
public sealed partial class Mover
{
    /// <summary>Off: the formulas alone, to compare.</summary>
    public static bool FightClips = true;
    bool Plays => FightClips && Species == Species.Deepmaw;
    /// <summary>What each does when it is struck from the front, from the side, from behind, when it falls and when it gets up.</summary>
    static readonly short[][][] suffers =
    {
        new[] { ClipsDeepmawFight.HitFront, ClipsDeepmawFight.HitSide, ClipsDeepmawFight.HitBack, ClipsDeepmawFight.Fall, ClipsDeepmawFight.Rise }, new[] { ClipsFerroxFight.HitFront, ClipsFerroxFight.HitSide, ClipsFerroxFight.HitBack, ClipsFerroxFight.Fall, ClipsFerroxFight.Rise },
        new[] { ClipsGormaulFight.HitFront, ClipsGormaulFight.HitSide, ClipsGormaulFight.HitBack, ClipsGormaulFight.Fall, ClipsGormaulFight.Rise }, new[] { ClipsSkritchFight.HitFront, ClipsSkritchFight.HitSide, ClipsSkritchFight.HitBack, ClipsSkritchFight.Fall, ClipsSkritchFight.Rise },
    };
    readonly float[] blowAll = new float[3 + 3 * 24];
    /// <summary>GORMAUL's blows (tools/motion/gormaul_fight.py): a hook with one fist, one with the other, then both from above. Its arms walk; the rows of an arm say how far it is raised, out, bent and off the ground.</summary>
    bool Fists => FightClips && Species == Species.Gormaul;
    /// <summary>FERROX punches like a piston (tools/motion/ferrox_fight.py).</summary>
    bool Piston => FightClips && Species == Species.Ferrox;
    /// <summary>A fist lands on the skin in the step of the rules.</summary>
    bool Punches => Fists || Piston;
    /// <summary>SKRITCH bites and leaps (tools/motion/skritch_fight.py).</summary>
    bool Gnaws => FightClips && Species == Species.Skritch;
    float leapT = 9, vault, vaultU; /* the leap: 0 to 1 in the air, to 1.45 the landing; how far the legs are off the ground; the rules only slide it along */
    void Vault(Monster m, Fighter f, float r, float dt)
    {
        vault = 0; float whole = f?.DashFor ?? 1; if (!Gnaws || f == null || m.Air || Swim > 0.3f || lying > 0) { leapT = 9; return; }
        if (f.DashT > 0) leapT = Num.Clamp01(1 - f.DashT / whole); else if (leapT < 1) leapT = 1; else if (leapT < 9) leapT += dt / whole; if (leapT > 1.45f) { leapT = 9; return; } vaultU = MathF.Min(1, leapT); vault = Num.Smooth(0.03f, 0.16f, leapT) * (1 - Num.Smooth(1, 1.12f, leapT));
    }
    bool Slams => Strokes % 3 == 0 && mine != null && mine.Parts.ArmLeft(true) && mine.Parts.ArmLeft(false);
    /// <summary>How many blows it has struck: every third is the one with both fists.</summary>
    public int Strokes; bool winds; /* the arms are raised no faster than an arm that holds may turn: a small one raises them less high */ float raiseL, raiseR, outL, outR, bendL, bendR;
    short[] blow, blowWas; float blowSide = 1, blowAt, blowMix = 1; readonly float[] blowNow = new float[3 + 3 * 24], blowFrom = new float[3 + 3 * 24], blowSeen = new float[3 + 3 * 24];
    short[] taken; float takenT = 9, takenK, takenSide = 1; int takenSeen = -1;

    /// <summary>A bite without a hold: the quick one, one that missed, one that let go before the piece came off.</summary>
    static bool Short(Fighter f) => f.Attack == Attack.Quick || f.Missed || f.Phase == Phase.Recoil && !f.Torn;
    /// <summary>Where in its clip an attack is: the rules' phases, stretched.</summary>
    float Clock(Fighter f) => f.Phase switch
    {
        Phase.Reach => f.T < f.Wind ? ClipsDeepmawFight.Wound * MathF.Min(1, f.T / MathF.Max(1e-3f, Looming(f) ? Draws(f) : f.Wind)) : Num.Lerp(ClipsDeepmawFight.Wound, ClipsDeepmawFight.Struck, Num.Clamp01((f.T - f.Wind) / MathF.Max(1e-3f, f.Contact - f.Wind))),
        Phase.Hold => Num.Lerp(ClipsDeepmawFight.Struck, ClipsDeepmawFight.Held, f.PhaseU), _ => Num.Lerp(ClipsDeepmawFight.Held, 1, f.PhaseU),
    };
    /// <summary>One row of a clip added on; mirrored, the arms change places as well.</summary>
    static void Lay(float[] to, short[] c, float t, float k, float side)
    {
        int rows = c.Length / Wide; float at = Num.Clamp01(t) * (rows - 1); int a = Math.Min((int)at, rows - 2); float f = at - a; a *= Wide; int b = a + Wide;
        for (int i = 0; i < Wide; i++) { int j = i; float s = 1; if (side < 0) { int bone = i / 3 - 1; if (bone is >= 8 and < 11) j = i + 9; else if (bone is >= 11 and < 14) j = i - 9; if (i < 3 ? i == 0 : i % 3 != 0) s = -1; } to[i] += (c[a + j] + (c[b + j] - c[a + j]) * f) * k * s; }
    }
    /// <summary>A blow is taken: from where, and how hard (0.3 to 1.3).</summary>
    void Taken(Monster m, Fighter f, float ahead, float left)
    {
        float by = MathF.Abs(ahead) + MathF.Abs(left); if (by < 0.05f) { (ahead, left) = f.HurtPart switch { Part.ArmL or Part.LegL => (0, -1), Part.ArmR or Part.LegR => (0, 1), Part.Tail => (1, 0), _ => (-1f, 0f) }; }
        bool beside = MathF.Abs(left) > 0.9f * MathF.Abs(ahead); taken = suffers[(int)Species][beside ? 1 : ahead < 0 ? 0 : 2]; takenSide = beside ? left < 0 ? 1 : -1 : rng.Chance(0.5f) ? 1 : -1; takenT = 0.09f * Num.Smooth(2.5f, 7, Scale) /* already bent in the picture that stands still; a small one is over in a moment anyway, and fists would miss it */; takenK = Math.Clamp(0.55f + 0.88f * f.HurtForce, 0.65f, 1.3f) /* 0.4 and 0.45 to 1.25: who was hit hardly answered */;
    }
    /// <summary>Once a picture, on top of what the walk's clips say (in the units of the clips).</summary>
    void Blows(Monster m, Fighter f, float dt)
    {
        raiseL = raiseR = outL = outR = bendL = bendR = 0; winds = Punches && f is { Attack: Attack.Blow, Phase: Phase.Reach or Phase.Recoil } || Fists && f is { Attack: Attack.Chomp or Attack.Quick } || Gnaws && loom > 0; Vault(m, f, Scale, dt); if (!FightClips) return; if (Punches && (takenT < 1 || fallState != 0)) winds = true; float slow = 0.45f + 0.55f * soft; short[] now = null; float at = 0, side = 1;
        if (fallState == 1 && f is not { Flying: true }) { now = suffers[(int)Species][3]; at = fallP < 1 ? 0.7f * fallP : 0.7f + 0.3f * Num.Clamp01(layFor * slow / 0.9f); side = fallSide; }
        else if (fallState == 2) { now = suffers[(int)Species][4]; at = riseU; side = fallSide; }
        else if (Fists) { if (f is { Attack: Attack.Blow }) { now = Slams ? ClipsGormaulFight.Slam : ClipsGormaulFight.Hook; at = Clock(f); side = strikeSide; } else if (f is { Attack: Attack.Quick or Attack.Chomp }) { now = Short(f) ? ClipsGormaulFight.Nip : ClipsGormaulFight.Maul; at = Clock(f); side = (f.Chomps & 1) == 0 ? 1 : -1; } }
        else if (Gnaws) { if (leapT < 9) { now = ClipsSkritchFight.Leap; at = leapT < 1 ? 0.7f * leapT : 0.7f + 0.3f * (leapT - 1) / 0.45f; } else if (f is { Attack: Attack.Quick or Attack.Chomp }) { now = Short(f) ? ClipsSkritchFight.Nip : ClipsSkritchFight.Gnaw; at = Clock(f); side = (f.Chomps & 1) == 0 ? 1 : -1; } }
        else if (Piston) { if (f is { Attack: Attack.Blow }) { now = ClipsFerroxFight.Punch; at = Clock(f); side = strikeSide; } else if (f is { Attack: Attack.Quick or Attack.Chomp }) { now = Short(f) ? ClipsFerroxFight.Snap : ClipsFerroxFight.Press; at = Clock(f); side = (f.Chomps & 1) == 0 ? 1 : -1; } }
        else if (f is { SweepT: >= 0 }) { now = ClipsDeepmawFight.Sweep; float x = f.SweepT, w = f.SweepWind, t = f.SweepTurn; at = x < w ? 0.25f * x / w : x < w + t ? 0.25f + 0.5f * (x - w) / t : 0.75f + 0.25f * Num.Clamp01((x - w - t) / f.SweepEnd); side = f.SweepLeft ? 1 : -1; }
        else if (f != null) switch (f.Attack) { case Attack.Quick: now = ClipsDeepmawFight.Bite; at = Clock(f); side = (f.Chomps & 1) == 0 ? 1 : -1; break; case Attack.Chomp: now = f.Missed || f.Phase == Phase.Recoil && !f.Torn ? ClipsDeepmawFight.Bite : ClipsDeepmawFight.Latch; at = Clock(f); side = (f.Chomps & 1) == 0 ? 1 : -1; break; case Attack.Seize when Gulps(f) && dine == null: now = ClipsDeepmawFight.Gulp; at = f.PhaseU; break; case Attack.Blow: now = ClipsDeepmawFight.Claw; at = Clock(f); side = strikeSide; break; }
        if (now != blow || at < blowAt - 0.02f || at > blowAt + 0.15f) { Array.Copy(blowNow, blowFrom, Wide); blowMix = 0; } blow = now; blowAt = at; blowMix = MathF.Min(1, blowMix + dt / (now == null ? 0.2f : 0.09f) * slow);
        Array.Clear(blowNow); if (now != null) Lay(blowNow, now, at, 1 - 0.7f * Swim, side); if (blowMix < 1) { float k = 1 - Num.Smooth(0, 1, blowMix); for (int i = 0; i < Wide; i++) blowNow[i] = Num.Lerp(blowNow[i], blowFrom[i], k); } 
        /* a small one's hold lasts half a second: outside of the snap itself no joint of the clip goes faster than this, the shake gets smaller instead */
        bool snap = f != null && f.Attack != Attack.None && (f.Phase == Phase.Reach && f.T > f.Wind || f.Phase == Phase.Hold && (f.T < 0.12f || f.PhaseU > 0.66f && f.PhaseU < 0.9f)) || f is { SweepT: >= 0 } && f.SweepT > f.SweepWind || fallState == 1 || leapT < 9; float most = 250 * 60 * dt; if (!snap && !fresh) for (int i = 3; i < (Punches ? 27 : Wide); i++) blowNow[i] = Math.Clamp(blowNow[i], blowSeen[i] - most, blowSeen[i] + most); Array.Copy(blowNow, blowSeen, Wide);
        Array.Copy(blowNow, blowAll, Wide); if (takenT < 1) { takenT += dt * slow / 0.8f; Lay(blowAll, taken, takenT, takenK * (1 - lying) * (now == null ? 1 : fallState == 0 ? 0.45f : 0) * (1 - 0.5f * Swim), takenSide); }
        if (Fists)
        {
            const float deg = MathF.PI / 18000; for (int i = 0; i < 27; i++) clip[i] += blowAll[i]; raiseL = blowAll[27] * deg; outL = blowAll[29] * deg; bendL = blowAll[30] * deg; raiseR = blowAll[36] * deg; outR = -blowAll[38] * deg; bendR = blowAll[39] * deg; float left = Num.Clamp01(blowAll[33] * 1e-4f), right = Num.Clamp01(blowAll[42] * 1e-4f);
            act.FreeLeft = MathF.Max(act.FreeLeft, left); act.FreeRight = MathF.Max(act.FreeRight, right); fists = MathF.Max(fists, MathF.Max(left, right)); return;
        }
        for (int i = 0; i < Wide; i++) if (!Gnaws || i is < 27 or >= 45) clip[i] += blowAll[i];
    }
}
