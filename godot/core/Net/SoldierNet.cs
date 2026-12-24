#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;

namespace Deepmaw.Net;

/// <summary>
/// Soldiers on foot online. The host alone moves them (core/Combat/Soldiers.cs) and tells five times a second who is there, where, how fast, whether he aims or lies. A guest shows them between two such words, and goes on in the last known
/// direction where the next one is still on its way. Their bursts are only noise and light on a guest (the health they cost is the host's word), so each PC lets those who aim fire by itself. They are persons in World.Food on every PC: the same
/// place in the list, told as every other thing that comes later (New).
/// </summary>
public sealed partial class WorldSim
{
    private const int ManBits = 7 + 20 + 18 + 18 + 7 + 5 + 2; private int _firstMan; private Word[,]? _man; private readonly int[] _manAt = new int[Army.MostSoldiers]; private readonly float[] _rest = new float[Army.MostSoldiers]; private uint _noise = 12345;

    private void Men(int seat, ref BitWriter w, int bits)
    {
        if (w.Bits >= bits) return; bool say = Army is { March: true } && _tick / NetConst.SnapEvery % 4 == 1 && w.Bits + 2 + Army.MostSoldiers <= bits; w.Bool(say); if (!say) return; Soldier[] S = Army!.Soldiers; foreach (Soldier s in S) w.Bool(s.Live); int next = -1;
        for (int k = 0; k < S.Length; k++)
        {
            int i = (_firstMan + k) % S.Length; Soldier s = S[i]; if (!s.Live) continue; if (w.Bits + 1 + ManBits > bits) { next = i; break; }
            w.Bool(true); w.U((uint)i, 7); w.U((uint)Math.Clamp(s.Food + 1, 0, (1 << 20) - 1), 20); w.U(Far(s.X, 16, 18), 18); w.U(Far(s.Z, 16, 18), 18); w.U((uint)Turn16(s.Yaw) >> 9, 7); w.U((uint)Math.Clamp(MathF.Round(s.Speed * 4), 0, 31), 5); w.Bool(s.Aim > 0.5f); w.Bool(s.Down >= 0);
        }
        if (w.Bits < bits) w.Bool(false); if (seat == 1) _firstMan = Math.Max(0, next);
    }

    private void TakeMen(ref BitReader r, int tick)
    {
        if (r.Bad || !r.Bool() || Army == null) return; if (_man == null) { _man = new Word[Army.MostSoldiers, Kept]; for (int i = 0; i < Army.MostSoldiers; i++) for (int k = 0; k < Kept; k++) _man[i, k].Tick = -1; }
        Span<bool> live = stackalloc bool[Army.MostSoldiers]; for (int i = 0; i < live.Length; i++) live[i] = r.Bool(); if (r.Bad) return; for (int i = 0; i < live.Length; i++) if (!live[i]) Keep(_man, _manAt, i, new Word { Tick = tick });
        while (r.Bool()) { int i = (int)r.U(7); var q = new Word { Tick = tick, Live = true, Food = (int)r.U(20) - 1, X = Far(r.U(18), 16, 18), Z = Far(r.U(18), 16, 18), Yaw = Angle(r.U(7), 7), A = r.U(5) / 4f, B = r.Bool() ? 1 : 0, Falling = r.Bool() }; if (r.Bad || i >= Army.MostSoldiers) return; Keep(_man, _manAt, i, q); }
    }

    private void MenFollow(double view, float dt)
    {
        if (_man == null || Army == null) return; Food f = World.Food;
        for (int i = 0; i < Army.MostSoldiers; i++)
        {
            Soldier s = Army.Soldiers[i]; bool was = s.Live; s.Live = Round(_man, i, view, out Word a, out float u, out Word b) && a.Food >= 0 && a.Food < f.Count && f.Alive[a.Food]; if (!s.Live) continue; if (!was || s.Food != a.Food) { s.Down = -1; s.Aim = 0; s.Fired = -99; s.Phase = i * 0.618f % 1; s.X = a.X; s.Z = a.Z; s.Yaw = a.Yaw; _rest[i] = 1; } s.Food = a.Food;
            float x, z; if (b.Tick > a.Tick) { x = Num.Lerp(a.X, b.X, u); z = Num.Lerp(a.Z, b.Z, u); s.Speed = Num.Lerp(a.A, b.A, u); } else { float t = MathF.Min(0.4f, (float)(view - a.Tick) / NetConst.Rate); x = a.X + MathF.Sin(a.Yaw) * a.A * t; z = a.Z + MathF.Cos(a.Yaw) * a.A * t; s.Speed = a.A; }
            float way = MathF.Sqrt((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z)); s.Phase = (s.Phase + MathF.Min(way, 1) / 2.1f) % 1; s.X = s.PrevX = x; s.Z = s.PrevZ = z; s.Y = s.PrevY = MathF.Max(0, World.Island.HeightAt(x, z)) + (World.Breaking is { Mounds.Changes: > 0 } rubble ? rubble.Mounds.HeightAt(x, z) : 0); s.Yaw += Num.AngDiff(s.Yaw, a.Yaw + Num.AngDiff(a.Yaw, b.Yaw) * u) * (1 - MathF.Exp(-12 * dt)); f.Move(s.Food, s.X, s.Y, s.Z, s.Yaw);
            if (a.Falling) { s.Down = s.Down < 0 ? 0 : s.Down + dt; s.Aim = 0; continue; } s.Down = -1; s.Aim = Num.Damp(s.Aim, a.B, 6, dt); if (a.B == 0) continue; Monster? m = null; float near = 1e9f; foreach (Monster q in World.Monsters) { if (!q.Alive || q.R < Army.SoldiersFrom) continue; float e = (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z); if (e < near) { near = e; m = q; } }
            if (m == null) continue; s.Target = m.Id; s.Pitch = Num.Damp(s.Pitch, MathF.Atan2(m.ChestY - s.Y - 1.4f, MathF.Max(1, MathF.Sqrt(near))), 6, dt); if (s.Aim < 0.9f || (_rest[i] -= dt) > 0) continue; _noise = _noise * 1664525 + 1013904223; _rest[i] = 1.3f + 1.3f * (_noise >> 16) / 65536f; s.Fired = World.Time;
            World.Emit(EventKind.Rifle, s.X + MathF.Sin(s.Yaw) * 0.8f, s.Y + 1.4f, s.Z + MathF.Cos(s.Yaw) * 0.8f, 0.3f, i, m.Id);
        }
    }
}
