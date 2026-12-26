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
/// Positions in 1/1024 of the tier's unit, speeds in the same per second. The simulation keeps what PredictOwn touches in exactly these integers between two steps, on the host as well: then guess and truth are equal to the last bit. Everything in a fight is told by the tick at which it began or will end, not by a clock that runs: it is exact to the step however rarely a snapshot comes, and costs nothing while it does not change.
/// </summary>
public struct ActorState
{
    public const int Fields = 64, Groups = 8;   // sent in groups of 8: a group in which nothing changed costs one bit
    [System.Runtime.CompilerServices.InlineArray(Fields)] private struct Row { private int _first; }
    private Row _f;
    internal static ref int At(ref ActorState a, int i) => ref System.Runtime.CompilerServices.Unsafe.Add(ref System.Runtime.CompilerServices.Unsafe.As<ActorState, int>(ref a), i);
    public int this[int i] { readonly get => _f[i]; set => _f[i] = value; }
    public int X { readonly get => _f[0]; set => _f[0] = value; }
    public int Y { readonly get => _f[1]; set => _f[1] = value; }
    public int Z { readonly get => _f[2]; set => _f[2] = value; }
    public int VX { readonly get => _f[3]; set => _f[3] = value; }
    public int VY { readonly get => _f[4]; set => _f[4] = value; }
    public int VZ { readonly get => _f[5]; set => _f[5] = value; }
    public int Yaw { readonly get => _f[6]; set => _f[6] = value; }
    public int Flags { readonly get => _f[7]; set => _f[7] = value; }   // ActorFlags
    public int Size { readonly get => _f[8]; set => _f[8] = value; }   // radius R in 1/16384 of the unit: the speed follows from it
    public int AimYaw { readonly get => _f[9]; set => _f[9] = value; }
    public int AimPitch { readonly get => _f[10]; set => _f[10] = value; }
    public int Kin { readonly get => _f[11]; set => _f[11] = value; }   // seat and species
    /// <summary>-1 a rival of the computer, else the player's seat</summary>
    public int Seat { readonly get => (sbyte)Kin - 1; set => Kin = Kin & ~255 | value + 1 & 255; }
    public int Species { readonly get => Kin >> 8; set => Kin = Kin & 255 | value << 8; }
    public int Turning { readonly get => _f[12]; set => _f[12] = value; }   // 1/1000 radians a second
    public int Food { readonly get => _f[13]; set => _f[13] = value; }   // eaten and still being digested, 1/1000 of the own mass
    public int Health { readonly get => _f[14]; set => _f[14] = value; }   // 0..1000; of a dead one: minus the tick of its death
    public int Heat { readonly get => _f[15]; set => _f[15] = value; }   // of the throat, 0..1000
    public int KnockX { readonly get => _f[16]; set => _f[16] = value; }   // what a blow still pushes, as VX
    public int KnockZ { readonly get => _f[17]; set => _f[17] = value; }
    public int Heavy { readonly get => _f[18]; set => _f[18] = value; }   // 0..4096
    public int Stride { readonly get => _f[19]; set => _f[19] = value; }   // 1/4096 turns
    public int Rooted { readonly get => _f[20]; set => _f[20] = value; }   // ticks the feet stay planted
    public int Depth { readonly get => _f[21]; set => _f[21] = value; }   // of the water it stood in one step ago
    public int MoveK { readonly get => _f[22] & 0xffff; set => _f[22] = _f[22] & ~0xffff | Math.Clamp(value, 0, 0xffff); }   // 1/1000: what wounds and holds leave of walking
    public int TurnK { readonly get => _f[22] >> 16; set => _f[22] = _f[22] & 0xffff | Math.Clamp(value, 0, 0x7fff) << 16; }   // 1/1000
    public int Sunk { readonly get => _f[23]; set => _f[23] = value; }   // under the place where it would float, as X
    public int GuardYaw { readonly get => _f[24]; set => _f[24] = value; }   // 65536: none
    public int Speedy { readonly get => _f[25]; set => _f[25] = value; }   // 1/1000: SpeedMul
    public int DownAt { readonly get => _f[26]; set => _f[26] = value; }   // tick at which it was beaten last
    public int Act { readonly get => _f[27]; set => _f[27] = value; }   // attack, phase, part and yes/no things, see WorldSim
    public int ActAt { readonly get => _f[28]; set => _f[28] = value; }   // first tick of that phase
    public int Times { readonly get => _f[29]; set => _f[29] = value; }   // ticks: wind-up, contact
    public int Times2 { readonly get => _f[30]; set => _f[30] = value; }   // ticks: hold, recoil
    public int Tied { readonly get => _f[31]; set => _f[31] = value; }   // victim, holder, partner of a shoving match: 6 bits each, 63 nobody
    public int DownEnd { readonly get => _f[32]; set => _f[32] = value; }   // tick at which it gets up, 0: it stands
    public int FallEnd { readonly get => _f[33]; set => _f[33] = value; }   // tick at which it has fallen
    public int StunEnd { readonly get => _f[34]; set => _f[34] = value; }
    public int ProneEnd { readonly get => _f[35]; set => _f[35] = value; }
    public int SafeEnd { readonly get => _f[36]; set => _f[36] = value; }
    public int DashEnd { readonly get => _f[37]; set => _f[37] = value; }
    public int SweepAt { readonly get => _f[38]; set => _f[38] = value; }   // tick at which a sweep began, 0 none
    public int SweepTimes { readonly get => _f[39]; set => _f[39] = value; }   // ticks: wind-up, turn, end: 10 bits each
    public int RayYaw { readonly get => _f[40]; set => _f[40] = value; }
    public int RayPitch { readonly get => _f[41]; set => _f[41] = value; }   // 1/1000
    public int RayLen { readonly get => _f[42]; set => _f[42] = value; }   // of the beam, as X
    public int ChargeAt { readonly get => _f[43]; set => _f[43] = value; }   // tick at which the Atomic Breath began to charge, minus the tick at which that ended
    public int LockEnd { readonly get => _f[44]; set => _f[44] = value; }   // tick at which the throat has cooled
    public int LimbsA { readonly get => _f[45]; set => _f[45] = value; }   // length of head, arms, left leg: a byte each, 255 whole
    public int LimbsB { readonly get => _f[46]; set => _f[46] = value; }   // right leg, tail
    public int Strength { readonly get => _f[47]; set => _f[47] = value; }   // of the six parts, 4 bits each
    public int Levels { readonly get => _f[48]; set => _f[48] = value; }   // of the five powers, 2 bits each
    public int Wait0 { readonly get => _f[49]; set => _f[49] = value; }   // tick at which that power is ready again
    public int Wait1 { readonly get => _f[50]; set => _f[50] = value; }
    public int Wait2 { readonly get => _f[51]; set => _f[51] = value; }
    public int Wait3 { readonly get => _f[52]; set => _f[52] = value; }
    public int Falls { readonly get => _f[53]; set => _f[53] = value; }   // how often it has been beaten
    public int Eaten { readonly get => _f[54]; set => _f[54] = value; }
    public int HeldAt { readonly get => _f[55]; set => _f[55] = value; }   // tick at which jaws closed on it or let go
    public int RayAt { readonly get => _f[56]; set => _f[56] = value; }   // tick at which it drew breath for the heat ray, minus the tick at which that ended
    public int StunAt { readonly get => _f[57]; set => _f[57] = value; }
    public int ProneAt { readonly get => _f[58]; set => _f[58] = value; }
    public int DashAt { readonly get => _f[59]; set => _f[59] = value; }
    public int LockAt { readonly get => _f[60]; set => _f[60] = value; }   // tick at which a shoving match began or ended
    public int HurtAt { readonly get => _f[61]; set => _f[61] = value; }
    public int Pulls { readonly get => _f[62]; set => _f[62] = value; }   // quarters of a pull: done, needed (12 bits each)
    public int By { readonly get => _f[63]; set => _f[63] = value; }   // who hurt it last, who threw it: 6 bits each, 63 nobody
}

[Flags] public enum ActorFlags { Alive = 1, Down = 2, Air = 4, Water = 8, Dive = 16, Ray = 32, Swallowed = 64, Computer = 128, /* it runs: Monster.Speed, the gallop and what hunts by the speed of its prey ask for it */ Run = 256 }

/// <summary>Something that happened to the world and stays so: a house lost cells, a thing was eaten, a tier began. Sent once, reliably and in order, and replayed to whoever joins later.</summary>
/// <summary>From Moment on it is only a moment of a fight (a blow, a throw), B the tick it belongs to: whoever comes later does not get it.</summary>
/// <summary>A change that every PC must get. Kinds in use, take the next free one: 1 to 3 WorldSim, 4 to 6 and 12 TownNet, 7 to 11 PartyNet, 13 StoryNet, 14 FootNet, 15 CardNet; next free 16; from 128 on moments of the fight (128 + EventKind), 250 news.</summary>
public struct WorldEvent { public const byte Moment = 128; public byte Kind; public int A, B, C, D, E, F, G, H, I, J; }

/// <summary>What the net needs of the game. The core lane's simulation implements it; tools/port/net_test has a small stand-in.</summary>
public interface INetSim
{
    /// <summary>host: one step of everything. inputs[seat] of the players that are in</summary>
    void Step(int tick, ReadOnlySpan<PlayerInput> inputs);
    int ActorCount { get; }
    ref ActorState Actor(int i);
    /// <summary>is there anybody at this number?</summary>
    bool There(int i);
    /// <summary>host: a player comes (returns its actor) or goes (the computer may take over)</summary>
    int Join(int seat, int species);
    void Leave(int seat);
    /// <summary>host: moves on what happened since the last call into the list; guest: takes one over</summary>
    int TakeEvents(Span<WorldEvent> into);
    void Apply(in WorldEvent e);
    /// <summary>guest: the part of a step that only concerns the own body (walking, turning, water). The SAME code the host's Step uses, or the guest's guess drifts</summary>
    /// <summary>host: something began or ended in this step that every PC must show on time; it is told at once and again with the next snapshots</summary>
    bool Urgent { get; }
    void PredictOwn(ref ActorState own, in PlayerInput input, int tick);
    /// <summary>guest: something that hangs on my own body (the thing I steer) was guessed wrong: the inputs since then are played again</summary>
    bool Again => false;
    /// <summary>guest: a is the older of two states around the moment that is drawn; take from the newer one what had begun by then</summary>
    void Between(ref ActorState a, in ActorState newer, double view);
    /// <summary>host: what else fits into this seat's snapshot, at most so many bits; guest: reads it. What is lost is not sent again</summary>
    void Extra(int seat, ref BitWriter w, int bits);
    void TakeExtra(ref BitReader r, int tick, int now);
    /// <summary>guest: the number of a house whose rooms are not the host's, -1 none; it goes to the host, which answers with a change like any other</summary>
    int Doubt();
    void Doubted(int id);
    /// <summary>host: a guest wants a thing made (the maker's mode)</summary>
    void Wish(int seat, string text, float x, float y, float z, float yaw) { }
    /// <summary>guest: the next wish that waits, or false</summary>
    bool Wants(out (string text, float x, float y, float z, float yaw) wish) { wish = default; return false; }
    /// <summary>host: nothing was heard of this seat for two seconds; it may come back</summary>
    void Silent(int seat) { }
    /// <summary>host: what one seat hears of another when it speaks; whether both are of one side</summary>
    Ear Hears(int from, int to) => new(Hearing.Plain, 1, false);
    bool Mates(int from, int to) => true;
    /// <summary>host: whose body this seat moves now, if that can change (the maker's lobby); -1: as it was given</summary>
    int ActorAt(int seat) => -1;
    /// <summary>host: how the player of a seat wants to be called and which monster it wants to be</summary>
    void Card(int seat, int species, string name);
    /// <summary>buttons that mean one press: if the packet with it came too late, it counts in the next step</summary>
    ushort Presses { get; }
}

/// <summary>Datagrams between numbered peers. ENet in the game (godot/game/Net), a simulated bad line in the tests.</summary>
public interface ITransport
{
    void Send(int peer, ReadOnlySpan<byte> data, bool reliable);
    /// <summary>speech: on a way of its own, never sent again</summary>
    void Voice(int peer, ReadOnlySpan<byte> data) => Send(peer, data, false);
    /// <summary>next thing that arrived; kind Data writes into the buffer</summary>
    bool Poll(byte[] buffer, out int peer, out int length, out NetSignal signal);
    void Drop(int peer);
}
public enum NetSignal { Data, Connected, Gone }

public static class NetConst
{
    public const int Version = 31, Rate = 60, MaxPlayers = 4, MaxActors = 32;
    /// <summary>Different for every build of the game: two files that are not the same do not play together, even if nobody thought of the number above. The same source gives the same one.</summary>
    public static readonly uint Build = SourcePrint.Number; /* made while building, from the text of all sources of the core (Core.csproj): the same for Windows, Linux and the Mac */
    public const int SnapEvery = 3;         // 20 snapshots a second
    public const int InputEvery = 2;        // 30 input packets a second, each with the last Repeat steps: two lost in a row cost nothing
    public const int Repeat = 8;
    public const int MaxPacket = 1200;      // below every usual MTU: a datagram in pieces is lost when one piece is
    public const int LookBack = 24;         // 0.4 s: covers 100 ms each way
    public const int LostTicks = 15 * Rate; // silence after which a peer counts as gone in play: a PC may stand still for some seconds
    public const int LobbyTicks = 60 * Rate; // ... and in the lobby, where nobody waits for its steps
    public const int BuildTicks = 120 * Rate; // ... but one who has not said yet that it is awake builds the island and its first pictures, and cannot speak meanwhile
    /// <summary>Metres as a whole number: exact steps up to 1900 km (sizes: 116 km), beyond that steps of a six-millionth of the value, up to the end of the cosmos.</summary>
    public static int Pack(float v, float unit) { double a = Math.Abs((double)v * unit); if (a <= Line) return (int)Math.Round((double)v * unit); int c = Line + (int)Math.Min(240e6, Math.Round(MathF.Log2Wide(a / Line) * Octave)); return v < 0 ? -c : c; }
    public static float Unpack(int i, float unit) { int a = i == int.MinValue ? int.MaxValue : Math.Abs(i); if (a <= Line) return i / unit; double v = Line * MathF.Exp2Wide((a - Line) / Octave) / unit; return (float)(i < 0 ? -v : v); }
    public static float At(int i) => Unpack(i, Unit); /* a place, a way, a speed */ public static float Big(int i) => Unpack(i, SizeUnit); /* a body's size */
    private const int Line = 1900000000; private const double Octave = 4e6;
    public const float Unit = 1024f, SizeUnit = 16384f;   // a hatchling moves 1.7 cm in a step: 1/64 m would round its walk away
}
internal enum Msg : byte { Hello = 1, Welcome, Refused, Input, Snap, Event, Bye, Doubt, Again, Card, Awake, Wish, Voice, Say }
public enum Refusal : byte { Full = 1, Version, Closed }
