#nullable enable
using System;
using System.Collections.Generic;

namespace Deepmaw.Net;

/// <summary>
/// STAND-IN until godot/core/Sim exists, for tests and the demo: bodies that walk, turn and dash over a plain, houses that lose floors, food that is eaten, rivals that walk in circles, bites that hurt.
/// It shows how the real simulation has to behave towards INetSim; delete it when the core lane's is there.
/// </summary>
public sealed class ToySim : INetSim
{
    public const ushort Bite = 1, Dash = 2; public const int Houses = 600, Food = 4000;
    private readonly ActorState[] _a = new ActorState[NetConst.MaxActors]; private int _n; private readonly List<WorldEvent> _new = new(); private int _taken;
    public readonly byte[] Floors = new byte[Houses]; public readonly bool[] Eaten = new bool[Food]; private readonly int _rivals; private readonly ushort[] _held = new ushort[NetConst.MaxActors]; private readonly uint _seed;
    /// <summary>host: what the biter saw of the other when it bit (HostSession.SeenBy); null: judge by the present</summary>
    public Func<int, int, ActorState>? SeenBy;
    public int Hits, Bites;
    /// <summary>the world stops changing here (tests compare it afterwards)</summary>
    public int QuietFrom = int.MaxValue;
    public ToySim(uint seed, int rivals) { _seed = seed; Array.Fill(Floors, (byte)12); _rivals = rivals; for (int i = 0; i < rivals; i++) Spawn(-1); }
    private int Spawn(int seat) { int i = _n++; _a[i] = new ActorState { Seat = seat, X = (int)((i * 9 - 20) * NetConst.Unit), Z = (int)(i % 3 * 8 * NetConst.Unit), Size = (int)(2 * NetConst.SizeUnit), Health = 1000, Flags = (int)ActorFlags.Alive, HeldAt = -1, LimbsA = -1, LimbsB = -1 }; return i; }
    public int ActorCount => _n; public bool There(int i) => i < _n;
    public ref ActorState Actor(int i) => ref _a[i];
    public int Join(int seat, int species) { for (int i = 0; i < _n; i++) if (_a[i].Seat == -2 - seat) { _a[i].Seat = seat; return i; } return Spawn(seat); }
    public void Leave(int seat) { for (int i = 0; i < _n; i++) if (_a[i].Seat == seat) _a[i].Seat = -2 - seat; }

    public void Step(int tick, ReadOnlySpan<PlayerInput> inputs)
    {
        for (int i = 0; i < _n; i++)
        {
            ref ActorState a = ref _a[i]; PlayerInput p = default;
            if (a.Seat >= 0 && a.Seat < inputs.Length) p = inputs[a.Seat]; else { float t = tick / 240f + i; p.MoveX = (sbyte)(100 * MathF.Cos(t)); p.MoveZ = (sbyte)(100 * MathF.Sin(t)); }
            PredictOwn(ref a, p, tick); if ((p.Buttons & Bite & ~_held[i]) != 0) DoBite(i, tick); _held[i] = p.Buttons;
        }
        if (tick >= QuietFrom) return;
        if (tick % 6 == 0) { int f = (int)((uint)(tick * 2654435761u + _seed) % Food); if (!Eaten[f]) Happen(new WorldEvent { Kind = 1, A = f, B = tick % Math.Max(1, _n) }); }
        if (tick % 40 == 0) { int h = (int)((uint)(tick * 40503u + _seed) % Houses); if (Floors[h] > 0) Happen(new WorldEvent { Kind = 2, A = h, B = Floors[h] - 1 }); }
    }
    private void Happen(WorldEvent e) { Apply(e); _new.Add(e); }
    private void DoBite(int i, int tick)
    {
        ref ActorState a = ref _a[i]; Bites++; a.Act = 1; a.ActAt = tick; float R = a.Size / NetConst.SizeUnit;
        for (int k = 0; k < _n; k++) { if (k == i) continue; ActorState o = a.Seat >= 0 && SeenBy != null ? SeenBy(a.Seat, k) : _a[k]; float dx = (o.X - a.X) / NetConst.Unit, dz = (o.Z - a.Z) / NetConst.Unit; if (dx * dx + dz * dz < 2.25f * R * R * 4) { Hits++; _a[k].Health = Math.Max(0, _a[k].Health - 40); a.HeldAt = k; } }
    }
    public int TakeEvents(Span<WorldEvent> into) { int n = Math.Min(into.Length, _new.Count - _taken); for (int i = 0; i < n; i++) into[i] = _new[_taken + i]; _taken += n; if (_taken == _new.Count) { _new.Clear(); _taken = 0; } return n; }
    public void Apply(in WorldEvent e) { if (e.Kind == 1 && (uint)e.A < Food) Eaten[e.A] = true; else if (e.Kind == 2 && (uint)e.A < Houses) Floors[e.A] = (byte)Math.Clamp(e.B, 0, 12); }

    /// <summary>speed eases towards what is asked, the body turns the way it walks (js/monster.js update). In: integers, out: integers</summary>
    public void PredictOwn(ref ActorState s, in PlayerInput p, int tick)
    {
        float R = s.Size / NetConst.SizeUnit, top = 5.2f * MathF.Pow(MathF.Max(0.1f, R), 0.62f) * ((p.Buttons & Dash) != 0 ? 1.9f : 1f), k = 1f - MathF.Exp(-6f / NetConst.Rate); if ((s.Flags & (int)ActorFlags.Down) != 0) top = 0;
        float vx = s.VX / NetConst.Unit, vz = s.VZ / NetConst.Unit; vx += (p.MoveX / 127f * top - vx) * k; vz += (p.MoveZ / 127f * top - vz) * k;
        s.VX = (int)MathF.Round(vx * NetConst.Unit); s.VZ = (int)MathF.Round(vz * NetConst.Unit); s.X += (int)MathF.Round(vx * NetConst.Unit / NetConst.Rate); s.Z += (int)MathF.Round(vz * NetConst.Unit / NetConst.Rate);
        if (vx * vx + vz * vz > 0.01f) s.Yaw = (int)(MathF.Atan2(vx, vz) * 65536f / MathF.Tau) & 65535; s.AimYaw = p.AimYaw; s.AimPitch = p.AimPitch;
    }
    public void Between(ref ActorState a, in ActorState newer, double view) { }
    public bool Urgent => false; public ushort Presses => 0; public void Extra(int seat, ref BitWriter w, int bits) { } public void TakeExtra(ref BitReader r, int tick, int now) { } public int Doubt() => -1; public void Doubted(int id) { } public void Card(int seat, int species, string name) { }
    public ulong WorldHash() { ulong h = 14695981039346656037; foreach (byte b in Floors) h = (h ^ b) * 1099511628211; foreach (bool b in Eaten) h = (h ^ (b ? 1u : 0u)) * 1099511628211; return h; }
}
