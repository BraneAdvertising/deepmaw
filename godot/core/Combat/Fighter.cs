using System;
using Deepmaw.Core.Modes;

namespace Deepmaw.Core.Combat;

public enum Attack : byte { None, Chomp, Quick, Blow, Throw,
    /* a smaller one in its jaws, to be swallowed when Hold is over; always in Phase.Hold, the prey has Holder */ Seize }
public enum Phase : byte { Reach, Hold, Recoil }
/// <summary>What a rival announces: something, a leap, its ray.</summary>
public enum Coming : byte { Some, Leap, Ray }
/// <summary>With what somebody was hurt, for the tables.</summary>
public enum Move : byte { Bite, Quick, Blow, Throw, Ward, Clash, Ram, Sweep, Ray, Stomp, Blast }

/// <summary>The line of a heat ray in this step, for the picture and for the city.</summary>
public struct Beam { /* Wall: a house stops it */ public bool Lit, Wall; public float X, Y, Z, ToX, ToY, ToZ, Width, Length; public int Level, Hit; /* the aim one step before, for the pictures between */ public float Yaw0, Pitch0; }

/// <summary>Everything one monster is doing in a fight. The rules are in Brawl; pictures and sounds only read.</summary>
public sealed class Fighter
{
    public readonly Monster M; public Skill Skill; public readonly bool Computer; public readonly Parts Parts; public readonly Style Style;
    public float Health = 1, HurtAt = -99; public int HurtBy = -1, Foe = -1;
    /// <summary>Seconds: on the ground, of that still falling, dazed, untouchable.</summary>
    public float Down, Fall, FallTime, Stun, Safe, StunFree, /* seconds in which nobody can seize or swallow it: just hatched again (online, core/Net/PartyNet.cs) */ Hatched; public int Falls;
    /// <summary>Feet planted, arms up: it takes about half of what it sees coming.</summary>
    public bool Braced;
    /// <summary>0..1: a rival announces its big attack (it stands and shows it before it comes); for the pose.</summary>
    public float Warns; /* and which one, so that the body and the sign can tell them apart (Openings.cs, Beats) */ public Coming Coming;
    /// <summary>Seconds it stands open after a miss or a bite into a guard; seconds of fury after getting up (Openings.cs). Counter: the attack under way is an answer into an opening. String: how many blows of a player's string so far.</summary>
    public float Bare, Fury; /* the bite under way is the heavy one a guard does not hold (Openings.cs) */ public bool Fierce; internal bool closed; internal bool Counter; public int String;
    /// <summary>The last hard hit, for the picture: how many so far, where it struck, how hard (1 = a full bite), and the way it pushed. Not for rays, which burn all the time.</summary>
    public int Hurts; public Part HurtPart; public float HurtForce, HurtDx, HurtDz;
    /// <summary>Held, and quick hands can still get out: more than SeizeHope taps a second nobody does, and then the screen does not ask for them. hold: how long the jaws stay shut.</summary>
    public bool Hope(float hold) => Holder >= 0 && PullsNeeded < Tuning.SeizeHope * MathF.Max(0.1f, hold - 0.35f);

    // the attack under way
    public Attack Attack; public Phase Phase; public float T, Wind, Contact, Hold, Recoil, Rest, Lunge; public int Victim = -1; public bool Torn, Missed; public Part Site; public int Chomps;
    /// <summary>Who has it in its jaws, how often it has pulled to get loose, and how often it must.</summary>
    public int Holder = -1; public float Pulls, PullsNeeded, FreeAt = -1, NoHold; public float BitAt = -9, ShelledAt = -99; internal float tapAt = -9, autoAt;
    /// <summary>Thrown, and lying after it.</summary>
    public bool Flying; public float Prone; /* how it ends a beaten one, while Attack is Seize */ public Finish Finish; internal float finishAt; internal int freedFrom = -1; internal float freedAt = -99, seizeAt; public int ThrownBy = -1;

    // powers
    public int RayLevel => M.Powers.Level(Power.Ray); public int SweepLevel => M.Powers.Level(Power.Sweep); public int DashLevel => M.Powers.Level(Power.Dash); public float DashT, Scorched; /* how long the leap under way lasts */ public float DashFor = 0.3f;
    /// <summary>In the air for a stomp; seconds into the charge of the Atomic Breath (-1: none).</summary>
    public bool Stomping; public float Charge = -1; public float Heat = 1, HeatLock, RayTime, AimYaw, AimPitch, RayRest; public Beam Beam;
    /// <summary>0: no sweep; otherwise how far the tail has gone round (0..1 over wind-up, turn and follow-through), and the seconds of the three.</summary>
    public float SweepT = -1, SweepWind, SweepTurn, SweepEnd; internal int sweepHit, met = -1; public bool SweepLeft;

    // the shoving match
    public int Lock = -1; public float LockT, LockEnd, LockPush; internal float fed;

    public Fighter(Monster m, Skill s, bool computer) { M = m; Skill = s; Computer = computer; Parts = new Parts(m.Species, m.IsPlayer); Style = Style.Of(m.Species); fed = m.Mass + m.Stomach; }

    public float Might => Skill.Damage * Style.Might[(int)M.Species];
    public bool Busy => Attack != Attack.None || SweepT >= 0 || Lock >= 0 || Stomping || Charge >= 0;
    public bool Able => M.Alive && Down <= 0 && Stun <= 0 && Prone <= 0 && !Flying && Holder < 0;
    public bool Winding => Attack != Attack.None && Phase == Phase.Reach || SweepT >= 0 && SweepT < SweepWind || Stomping && M.Vy > 0;
    public bool Sweeping => SweepT >= SweepWind && SweepT < SweepWind + SweepTurn;
    /// <summary>0..1 through the current phase, for the pose.</summary>
    public float PhaseU => Attack == Attack.None ? 0 : Num.Clamp01(T / MathF.Max(1e-3f, Phase == Phase.Reach ? Contact : Phase == Phase.Hold ? Hold : Recoil));
}
