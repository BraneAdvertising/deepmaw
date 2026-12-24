#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>
/// Police, army and the hunters of the sea online. The host alone moves them (core/Combat/Army.cs, Hunters.cs) and tells ten times a second where they are; a guest shows them between two such words, at the moment at which it shows
/// the other players. Shots are told once, with place and speed, and fly on every PC by the same rule until the word of their impact. The same objects are filled as offline, so pictures and sounds need no second way.
/// </summary>
public sealed partial class WorldSim
{
    /// <summary>null in a world without a town</summary>
    public Army? Army { get; private set; }
    public Hunters? Hunters { get; private set; }
    private const int UnitBits = 118, HunterBits = 124, Kept = 8; private int _firstUnit;
    private struct Word { public int Tick; public bool Live, Falling; public int Kind, Food, Target, Mood; public float X, Y, Z, Yaw, A, B, C, D; }
    private Word[,]? _unit, _hunter; private readonly int[] _unitAt = new int[32], _hunterAt = new int[Hunters.Most];

    private void ForcesBegin()
    {
        if (World.Town == null || Foot != null) return; if (Story != null) { Army = World.Troops; if (_host || Army == null) return; } else if (Match != null) { Army = Match.Army; Hunters = Match.Hunters; if (Army != null) Army.March = true; if (_host || Army == null || Hunters == null) return; } else { Brawl.Walls = World.Obstacles as ICover; Army = new Army(World, Brawl, World.Town); Hunters = new Hunters(World, Brawl); } if (_host) { World.Systems.Add(Army); World.Systems.Add(new Collateral(Brawl, Army)); World.Systems.Add(Hunters); return; }
        _unit = new Word[Army.Units.Length, Kept]; if (Story == null) _hunter = new Word[Hunters.Most, Kept]; for (int i = 0; i < Army.Units.Length; i++) for (int k = 0; k < Kept; k++) _unit[i, k].Tick = -1; if (_hunter != null) for (int i = 0; i < Hunters.Most; i++) for (int k = 0; k < Kept; k++) _hunter[i, k].Tick = -1;
    }

    // ---- host
    private static uint Far(float v, float per, int bits) => (uint)Math.Clamp((long)MathF.Round(v * per) + (1L << bits - 1), 0, (1L << bits) - 1); private static float Far(uint v, float per, int bits) => (v - (float)(1L << bits - 1)) / per;
    private void Forces(int seat, ref BitWriter w, int bits)
    {
        bool say = Army != null && (_tick / NetConst.SnapEvery & 1) == 0 && w.Bits + 1 + 32 + Hunters.Most <= bits; w.Bool(say); if (!say) return; Vehicle[] U = Army!.Units; uint live = 0; for (int i = 0; i < U.Length; i++) if (U[i].Live) live |= 1u << i; w.U(live, 32); uint sea = 0; if (Hunters != null) for (int i = 0; i < Hunters.Most; i++) if (Hunters.All[i].Live) sea |= 1u << i; w.U(sea, Hunters.Most);
        for (int i = 0; i < Hunters.Most; i++)
        {
            if ((sea >> i & 1) == 0) continue; bool fits = w.Bits + 1 + HunterBits + Hunters.Most + U.Length <= bits; w.Bool(fits); if (!fits) continue; Hunter h = Hunters!.All[i];
            w.U((uint)h.Kind, 3); w.U((uint)h.Mood, 3); w.U(Far(h.X, 16, 28), 28); w.U(Far(h.Z, 16, 28), 28); w.U(Far(h.Y, 16, 18), 18); w.U((uint)Turn16(h.Yaw) >> 6, 10); w.U((uint)Math.Clamp(h.Length * 8, 0, 131071), 17); w.U((uint)(Num.Clamp01(h.Jaws) * 31), 5); w.U((uint)(Num.Clamp01(h.Health) * 63), 6); w.U((uint)(h.Target + 1), 6);
        }
        int next = -1; for (int k = 0; k < U.Length; k++)
        {
            int i = (_firstUnit + k) % U.Length; if ((live >> i & 1) == 0) continue; if (w.Bits + 1 + 5 + UnitBits > bits) { next = i; break; } Vehicle v = U[i];
            w.Bool(true); w.U((uint)i, 5); w.U((uint)v.Kind, 3); w.Bool(v.Falling >= 0); w.U((uint)(v.Food + 1), 20); w.U(Far(v.X, 16, 20), 20); w.U(Far(v.Z, 16, 20), 20); w.U(Far(v.Y, 16, 16), 16); w.U((uint)Turn16(v.Yaw) >> 6, 10); w.U((uint)Turn16(v.Turret) >> 6, 10); w.U((uint)Turn16(v.Gun) >> 7, 9); w.U((uint)Turn16(v.Roll) >> 7, 9);
        }
        if (w.Bits < bits) w.Bool(false); if (seat == 1) _firstUnit = Math.Max(0, next);   // what did not fit comes first next time
    }
    /// <summary>the speed of the shot that this vehicle has just fired</summary>
    private void Aim(int by, ref int x, ref int y, ref int z) { if (Army == null) return; foreach (ref readonly Shell s in Army.Shots.AsSpan()) if (s.Live && s.By == by && s.Left > 7 - 2 * World.Dt) { x = (int)MathF.Round(s.Vx * 64); y = (int)MathF.Round(s.Vy * 64); z = (int)MathF.Round(s.Vz * 64); return; } }

    // ---- guest
    private static float Angle(uint v, int bits) => v * (Num.Tau / (1 << bits));
    private void TakeForces(ref BitReader r, int tick)
    {
        if (!r.Bool() || _unit == null) return; uint live = r.U(32), sea = r.U(Hunters.Most); if (r.Bad) return;
        for (int i = 0; i < 32; i++) if ((live >> i & 1) == 0) Keep(_unit, _unitAt, i, new Word { Tick = tick });
        for (int i = 0; i < Hunters.Most; i++)
        {
            if (_hunter == null) break; /* the story has none, and tells of none */ if ((sea >> i & 1) == 0) { Keep(_hunter, _hunterAt, i, new Word { Tick = tick }); continue; } if (!r.Bool()) continue;
            var q = new Word { Tick = tick, Live = true, Kind = (int)r.U(3), Mood = (int)r.U(3), X = Far(r.U(28), 16, 28), Z = Far(r.U(28), 16, 28), Y = Far(r.U(18), 16, 18), Yaw = Angle(r.U(10), 10), A = r.U(17) / 8f, B = r.U(5) / 31f, C = r.U(6) / 63f, Target = (int)r.U(6) - 1 }; if (r.Bad || q.Kind > (int)Beast.Nightgape || q.Mood > (int)Chase.Flee) return; Keep(_hunter, _hunterAt, i, q);
        }
        while (r.Bool())
        {
            int i = (int)r.U(5); var q = new Word { Tick = tick, Live = true, Kind = (int)r.U(3), Falling = r.Bool(), Food = (int)r.U(20) - 1, X = Far(r.U(20), 16, 20), Z = Far(r.U(20), 16, 20), Y = Far(r.U(16), 16, 16), Yaw = Angle(r.U(10), 10), A = Angle(r.U(10), 10), B = Angle(r.U(9), 9), C = Angle(r.U(9), 9) }; if (r.Bad || q.Kind > (int)Unit.Jet) return; Keep(_unit, _unitAt, i, q);
        }
    }
    private static void Keep(Word[,] all, int[] at, int i, in Word q) { at[i] = (at[i] + 1) % Kept; all[i, at[i]] = q; }
    /// <summary>the two words round a moment; false: nothing is known of it, or it was not there</summary>
    private static bool Round(Word[,] all, int i, double view, out Word a, out float u, out Word b)
    {
        int lo = -1, hi = -1; for (int k = 0; k < Kept; k++) { int t = all[i, k].Tick; if (t < 0) continue; if (t <= view) { if (lo < 0 || t > all[i, lo].Tick) lo = k; } else if (hi < 0 || t < all[i, hi].Tick) hi = k; }
        a = b = default; u = 0; if (lo < 0) return false; a = b = all[i, lo]; if (!a.Live || view - a.Tick > NetConst.Rate) return false; if (hi >= 0 && all[i, hi].Live && all[i, hi].Kind == a.Kind && all[i, hi].Food == a.Food) { b = all[i, hi]; u = (float)((view - a.Tick) / (b.Tick - a.Tick)); } return true;
    }
    /// <summary>tests: the steps at which shots and impacts were told (host) or shown (guest)</summary>
    public readonly System.Collections.Generic.List<(bool shot, int tick)> ShotBook = new();
    private double _forcesAt = -1;
    private void ForcesFollow(double view)
    {
        if (Army == null || _unit == null) return; float dt = _forcesAt < 0 ? 0 : (float)Math.Clamp((view - _forcesAt) / NetConst.Rate, 0, 0.25); _forcesAt = view; Food f = World.Food; MenFollow(view, dt);
        for (int i = 0; i < Army.Units.Length; i++)
        {
            Vehicle v = Army.Units[i]; bool was = v.Live; v.Live = Round(_unit, i, view, out Word a, out float u, out Word b); if (!v.Live) continue; if (!was || (int)v.Kind != a.Kind) { v.Age = 0; v.Recoil = 0; v.Falling = -1; } v.Kind = (Unit)a.Kind; v.Age += dt; v.Recoil = MathF.Max(0, v.Recoil - dt / 1.1f); v.Food = a.Food < f.Count ? a.Food : -1; v.Falling = !a.Falling ? -1 : v.Falling < 0 ? 0 : v.Falling + dt;
            float x = Num.Lerp(a.X, b.X, u), y = Num.Lerp(a.Y, b.Y, u), z = Num.Lerp(a.Z, b.Z, u); if (b.Tick > a.Tick) v.Speed = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)) * NetConst.Rate / (b.Tick - a.Tick); v.X = v.PrevX = x; v.Y = v.PrevY = y; v.Z = v.PrevZ = z; v.Yaw = a.Yaw + Num.AngDiff(a.Yaw, b.Yaw) * u; v.Turret = Num.AngDiff(0, a.A + Num.AngDiff(a.A, b.A) * u); v.Gun = Num.AngDiff(0, a.B + Num.AngDiff(a.B, b.B) * u); v.Roll = Num.AngDiff(0, a.C + Num.AngDiff(a.C, b.C) * u);
            if (v.Food >= 0) { if (!f.Alive[v.Food]) v.Live = false; else if ((FoodKind)f.Kind[v.Food] is FoodKind.Police or FoodKind.Tank) f.Move(v.Food, x, y, z, v.Yaw); }
        }
        if (_hunter != null) for (int i = 0; i < Hunters.Most; i++)
        {
            Hunter h = Hunters!.All[i]; h.Live = Round(_hunter, i, view, out Word a, out float u, out Word b); if (!h.Live) continue; if ((int)h.Mood != a.Mood) h.T = 0; h.T += dt; h.Kind = (Beast)a.Kind; h.Mood = (Chase)a.Mood; h.Length = a.A; h.Jaws = Num.Lerp(a.B, b.B, u); h.Hurt = a.C < h.Health ? 0 : h.Hurt + dt; h.Health = a.C; h.Target = Known(a.Target); if (b.Tick > a.Tick) h.Speed = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)) * NetConst.Rate / (b.Tick - a.Tick);
            h.X = h.PrevX = Num.Lerp(a.X, b.X, u); h.Y = h.PrevY = Num.Lerp(a.Y, b.Y, u); h.Z = h.PrevZ = Num.Lerp(a.Z, b.Z, u); h.Yaw = a.Yaw + Num.AngDiff(a.Yaw, b.Yaw) * u;
        }
        for (int i = 0; i < Army.Shots.Length; i++)
        {
            ref Shell q = ref Army.Shots[i]; if (!q.Live) continue; if ((q.Left -= dt) < -1) { q.Live = false; continue; } Monster? t = (uint)q.Target < (uint)World.Monsters.Count ? World.Monsters[q.Target] : null;
            if (q.Rocket && t is { Alive: true }) { float dx = t.X - q.X, dy = t.ChestY - q.Y, dz = t.Z - q.Z, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-3f, k = MathF.Min(1, 2.6f * dt), s = Army.RocketSpeed; q.Vx += (dx / d * s - q.Vx) * k; q.Vy += (dy / d * s - q.Vy) * k; q.Vz += (dz / d * s - q.Vz) * k; }
            q.PrevX = q.X += q.Vx * dt; q.PrevY = q.Y += q.Vy * dt; q.PrevZ = q.Z += q.Vz * dt;
        }
    }
    /// <summary>a moment of theirs has come in the picture</summary>
    private void Act(EventKind k, int who, int whom, float x, float y, float z, in WorldEvent e)
    {
        if (Army != null && k == EventKind.Wreck && (uint)who < (uint)Army.Units.Length && (uint)whom < (uint)World.Monsters.Count && Army.Units[who] is { Flies: true, Falling: < 0 } fly)
        {   /* bitten out of the air: it is in that one's jaws now, in the picture as on the host (Army.EatenFlyer) */
            Monster m = World.Monsters[whom]; m.Ate = new Monster.Meal { Food = Army.EatenFlyer(who), Kind = (byte)FoodKind.Tank, X = x, Y = y, Z = z, Yaw = fly.Yaw, Size = NetConst.Unpack(e.E, 256), Time = World.Time }; m.Meals++; fly.Live = false; if (_unit != null) for (int i = 0; i < Kept; i++) if (_unit[who, i].Tick <= e.B) _unit[who, i].Live = false; return;
        }
        if (Army == null || k is not (EventKind.Shot or EventKind.Impact)) return; Shell[] S = Army.Shots; ShotBook.Add((k == EventKind.Shot, e.B));
        if (k == EventKind.Shot) { if ((uint)who < (uint)Army.Units.Length) Army.Units[who].Recoil = 1; for (int i = 0; i < S.Length; i++) if (!S[i].Live) { S[i] = new Shell { Live = true, Rocket = e.E > 288, X = x, Y = y, Z = z, PrevX = x, PrevY = y, PrevZ = z, Vx = e.G / 64f, Vy = e.H / 64f, Vz = e.I / 64f, Left = 7, Target = whom, By = who }; return; } return; }
        int hit = -1; float near = float.MaxValue; for (int i = 0; i < S.Length; i++) { if (!S[i].Live || S[i].By != who) continue; float dx = S[i].X - x, dy = S[i].Y - y, dz = S[i].Z - z, d = dx * dx + dy * dy + dz * dz; if (d < near) { near = d; hit = i; } } if (hit >= 0) S[hit].Live = false;   // a vehicle can have two in the air
    }
}
