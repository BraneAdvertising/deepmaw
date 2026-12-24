#nullable enable
using System;

namespace Deepmaw.Net;

/// <summary>What a player asks for in one step of 1/60 s. Integers, so host and guest feed exactly the same numbers into the same rule.</summary>
public struct PlayerInput : IEquatable<PlayerInput>
{
    public sbyte MoveX, MoveZ;     // -127..127, in the world's axes
    public ushort AimYaw;          // 0..65535 = one turn
    public sbyte AimPitch;         // -127..127 = -90..90 degrees
    public ushort Buttons;         // NetButtons: held keys and counters-by-edge are the simulation's business
    public readonly bool Equals(PlayerInput o) => MoveX == o.MoveX && MoveZ == o.MoveZ && AimYaw == o.AimYaw && AimPitch == o.AimPitch && Buttons == o.Buttons;
    public override readonly bool Equals(object? o) => o is PlayerInput p && Equals(p);
    public override readonly int GetHashCode() => HashCode.Combine(MoveX, MoveZ, AimYaw, AimPitch, Buttons);
}

/// <summary>
/// One monster (player or rival) as it goes over the line. Every field is an integer in a fixed unit, so a difference to an older state is exact.
/// Positions in 1/1024 of the tier's unit, speeds in the same per second. The simulation keeps what PredictOwn touches in exactly these integers between two steps, on the host as well: then guess and truth are equal to the last bit. Limbs: one byte each, 255 = whole (js/body.js packBody).
/// </summary>
public struct ActorState
{
    public const int Fields = 27;
    public int X, Y, Z, VX, VY, VZ;
    public int Yaw, AimYaw, AimPitch;
    public int Size;               // radius R in 1/16384 of the unit: the speed follows from it
    public int Health;             // 0..1000
    public int Flags;              // ActorFlags
    public int Action, ActionTick; // what it is doing and the tick it began (the picture runs from there)
    public int Target;             // whom it holds or bites, -1 nobody
    public int LimbsA, LimbsB;     // head, armL, armR, legL | legR, tail, two spare
    public int Heat, Food;         // heat of the throat 0..1000; mass eaten and still being digested, 1/1000 of the own mass
    public int Seat;               // -1 a rival of the computer, else the player's seat
    public int KnockX, KnockZ;     // what a blow still pushes, as VX
    public int Heavy, Stride, Rooted; // 0..4096 weight; the stride in 1/4096 turns; ticks the feet stay planted. A guest needs them to walk on exactly as the host does
    public int Species, Depth;     // Depth: of the water it stood in one step ago, its speed follows from it

    public int this[int i]
    {
        readonly get => i switch { 0 => X, 1 => Y, 2 => Z, 3 => VX, 4 => VY, 5 => VZ, 6 => Yaw, 7 => AimYaw, 8 => AimPitch, 9 => Size, 10 => Health, 11 => Flags, 12 => Action, 13 => ActionTick, 14 => Target, 15 => LimbsA, 16 => LimbsB, 17 => Heat, 18 => Food, 19 => Seat, 20 => KnockX, 21 => KnockZ, 22 => Heavy, 23 => Stride, 24 => Rooted, 25 => Species, _ => Depth };
        set { switch (i) { case 0: X = value; break; case 1: Y = value; break; case 2: Z = value; break; case 3: VX = value; break; case 4: VY = value; break; case 5: VZ = value; break; case 6: Yaw = value; break; case 7: AimYaw = value; break; case 8: AimPitch = value; break; case 9: Size = value; break; case 10: Health = value; break; case 11: Flags = value; break; case 12: Action = value; break; case 13: ActionTick = value; break; case 14: Target = value; break; case 15: LimbsA = value; break; case 16: LimbsB = value; break; case 17: Heat = value; break; case 18: Food = value; break; case 19: Seat = value; break; case 20: KnockX = value; break; case 21: KnockZ = value; break; case 22: Heavy = value; break; case 23: Stride = value; break; case 24: Rooted = value; break; case 25: Species = value; break; default: Depth = value; break; } }
    }
}

[Flags] public enum ActorFlags { Alive = 1, Down = 2, Air = 4, Water = 8, Dive = 16, Ray = 32, Swallowed = 64 }

/// <summary>Something that happened to the world and stays so: a house lost cells, a thing was eaten, a tier began. Sent once, reliably and in order, and replayed to whoever joins later.</summary>
public struct WorldEvent { public byte Kind; public int A, B, C, D; }

/// <summary>What the net needs of the game. The core lane's simulation implements it; tools/port/net_test has a small stand-in.</summary>
public interface INetSim
{
    /// <summary>host: one step of everything. inputs[seat] of the players that are in</summary>
    void Step(int tick, ReadOnlySpan<PlayerInput> inputs);
    int ActorCount { get; }
    ref ActorState Actor(int i);
    /// <summary>host: a player comes (returns its actor) or goes (the computer may take over)</summary>
    int Join(int seat, int species);
    void Leave(int seat);
    /// <summary>host: moves on what happened since the last call into the list; guest: takes one over</summary>
    int TakeEvents(Span<WorldEvent> into);
    void Apply(in WorldEvent e);
    /// <summary>guest: the part of a step that only concerns the own body (walking, turning, water). The SAME code the host's Step uses, or the guest's guess drifts</summary>
    void PredictOwn(ref ActorState own, in PlayerInput input, int tick);
}

/// <summary>Datagrams between numbered peers. ENet in the game (godot/game/Net), a simulated bad line in the tests.</summary>
public interface ITransport
{
    void Send(int peer, ReadOnlySpan<byte> data, bool reliable);
    /// <summary>next thing that arrived; kind Data writes into the buffer</summary>
    bool Poll(byte[] buffer, out int peer, out int length, out NetSignal signal);
    void Drop(int peer);
}
public enum NetSignal { Data, Connected, Gone }

public static class NetConst
{
    public const int Version = 4, Rate = 60, MaxPlayers = 4, MaxActors = 32;
    public const int SnapEvery = 3;         // 20 snapshots a second
    public const int InputEvery = 2;        // 30 input packets a second, each with the last Repeat steps: two lost in a row cost nothing
    public const int Repeat = 8;
    public const int MaxPacket = 1200;      // below every usual MTU: a datagram in pieces is lost when one piece is
    public const int LookBack = 24;         // 0.4 s: covers 100 ms each way
    public const int LostTicks = 10 * Rate; // silence after which a peer counts as gone
    public const int BuildTicks = 60 * Rate; // ... but one who has just come in (not yet heard for five seconds) builds the island and its first pictures, and cannot speak meanwhile
    public const float Unit = 1024f, SizeUnit = 16384f;   // a hatchling moves 1.7 cm in a step: 1/64 m would round its walk away
}
internal enum Msg : byte { Hello = 1, Welcome, Refused, Input, Snap, Event, Bye }
public enum Refusal : byte { Full = 1, Version, Closed }
