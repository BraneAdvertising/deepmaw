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
    public bool Machine;
    public static readonly Carriage[] Of =
    {
        new() { Lift = 0.18f, HeelOff = 34, ToesUp = 14, Pelvis = 8, Shoulders = 6, Bend = 7, Sink = -3, Nod = 3.5f, Steady = 0.8f },
        new() { Lift = 0.14f, HeelOff = 9, ToesUp = 4, Pelvis = 4, Shoulders = 3, Bend = 0, Sink = 0, Nod = 0.6f, Steady = 1, Stiff = 14, Damping = 0.5f, Look = 58, LookRate = 5, Machine = true },
        new() { Lift = 0.14f, HeelOff = 28, ToesUp = 11, Pelvis = 5, Shoulders = 8, Bend = 4, Sink = 9, Nod = 5, Steady = 0.85f },
        new() { Lift = 0.13f, HeelOff = 31, ToesUp = 11, Pelvis = 8, Shoulders = 7, Bend = 10, Sink = 3, Nod = 1.5f, Steady = 0.9f, Look = 56, LookRate = 11 },
        // Low, heavy shoulders, short stride, and a long trailing tail.
        new() { Lift = 0.19f, HeelOff = 19, ToesUp = 10, Pelvis = 6, Shoulders = 5, Bend = 4, Sink = -2, Nod = 2, Steady = 0.9f, TailLag = 0.27f },
    };
}
