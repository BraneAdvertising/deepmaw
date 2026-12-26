namespace Deepmaw.Core.Body;

/// <summary>How a species carries itself (web: CARRY and STEP in js/kaijuAnim.js and js/weight.js). Angles in degrees at full pace, lengths in radii.</summary>
public sealed record Carriage
{
    /// <summary>Height a foot is lifted, heel up before it leaves, toes up before it lands.</summary>
    public float Lift, HeelOff, ToesUp;
    /// <summary>The pelvis turns with the forward leg, the shoulders against it, the back bends over the standing leg, the shoulders sink over the standing arm, the head dips with each step, how much of the shoulders' turn the neck takes back.</summary>
    public float Pelvis, Shoulders, Bend, Sink, Nod, Steady;
    /// <summary>Speed and damping of the body's springs, how long the tail takes to follow (s at house size), how far head and eyes look round.</summary>
    public float Stiff = 9, Damping = 0.42f, TailLag = 0.2f, Look = 50, LookRate = 7;
    /// <summary>How long a small one's foot stands, and the share of it for a forefoot: 1 is as far as the leg reaches. Shorter keeps the body up.</summary>
    public float Stand = 1, StandLow = 1, StandHeavy = 1, ForeStand = 1, ForeLow = 1;
    /// <summary>How much of its standing time is still to come when the foot is under the hips: 0.5 lands as far ahead as it leaves behind. Less keeps the hips up, for the leg behind stands on its toes and that ahead does not.</summary>
    public float Ahead = 0.5f;
    /// <summary>How far a footfall pushes the body down. SKRITCH's four quick feet bring down a part of it each: with the full blow a large one dragged its chest along.</summary>
    public float Thud = 1;
    /// <summary>How far the breast may come down to an arm that would not reach, as a part of the shoulders' height.</summary>
    public float Dip = 0.3f;
    /// <summary>How much lower a small one carries its hips at a walk, as a part of their height: its feet reach farther and stay near the ground between two steps.</summary>
    public float Low = 0;
    /// <summary>How much of its standing time is still to come at such a low walk; 0: as Ahead.</summary>
    public float AheadLow = 0;
    /// <summary>How much lower its feet are carried at such a walk, as a part of their height.</summary>
    public float Skim = 0;
    /// <summary>The same for a run: a heavy machine drops into its knees and stamps, one foot down nearly always, and does not fly. 0: it runs upright.</summary>
    public float Stamp = 0;
    public bool Machine;
    public static readonly Carriage[] Of =
    {
        new() { Stamp = 0.16f, StandLow = 1.05f, Low = 0.12f, AheadLow = 0.5f, Skim = 0.15f, Stand = 0.95f, Ahead = 0.45f, Thud = 0.2f, Lift = 0.3f, HeelOff = 44, ToesUp = 14, Pelvis = 8, Shoulders = 6, Bend = 7, Sink = -3, Nod = 3.5f, Steady = 0.8f },
        new() { StandLow = 0.94f, Low = 0.08f, AheadLow = 0.41f, Skim = -0.7f, Stamp = 0.12f, Ahead = 0.34f, Stand = 0.75f, Lift = 0.14f, HeelOff = 34, ToesUp = 4, Pelvis = 4, Shoulders = 3, Bend = 0, Sink = 0, Nod = 0.6f, Steady = 1, Stiff = 14, Damping = 0.5f, Look = 58, LookRate = 5, Machine = true },
        new() { Stand = 0.9f, StandLow = 0.95f, StandHeavy = 0.85f, Ahead = 0.5f, ForeStand = 0.95f, ForeLow = 0.95f, Lift = 0.14f, HeelOff = 28, ToesUp = 11, Pelvis = 5, Shoulders = 8, Bend = 4, Sink = 9, Nod = 5, Steady = 0.85f },
        new() { Ahead = 0.45f, Dip = 0.12f, Thud = 0.4f, StandHeavy = 0.75f, ForeStand = 0.5f, ForeLow = 0.88f, Lift = 0.13f, HeelOff = 31, ToesUp = 11, Pelvis = 8, Shoulders = 7, Bend = 10, Sink = 3, Nod = 1.5f, Steady = 0.9f, Look = 56, LookRate = 11 },
    };
}
