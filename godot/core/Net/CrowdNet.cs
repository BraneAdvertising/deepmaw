#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>
/// People and cars online. Who is eaten is a lasting change like any other (its number in Food), so it is the same everywhere. Where they walk, every PC works out with the same core/Street/Crowd, in the step in which the own body
/// is; away from monsters that alone gives the same streets. Near monsters it drifts, because a guest sees the others a moment late: with every snapshot the host tells the true places of a few, those near this guest first, everybody in turn.
/// </summary>
public sealed partial class WorldSim
{
    private const int Few = 16, OneBits = 84; private const float Walk32 = 32;
    private int[][]? _toldAt; private byte[][]? _toldTurns; private readonly int[] _best = new int[Few]; private readonly float[] _score = new float[Few];
    private static uint Place(float v) => (uint)Math.Clamp((int)MathF.Round(v * Walk32) + 65536, 0, 131071); private static float Place(uint v) => ((int)v - 65536) / Walk32;

    public void Extra(int seat, ref BitWriter w, int bits) { PreyTold(seat, ref w); Things(seat, ref w, bits - 400); Few16(seat, ref w, bits - 1); Forces(seat, ref w, bits); Men(seat, ref w, bits); Cops(seat, ref w, bits); Inmates(seat, ref w, bits); Squads(seat, ref w, bits); Deep(seat, ref w, bits); Small(seat, ref w, bits); }
    public void TakeExtra(ref BitReader r, int tick, int now) { PreyHeard(ref r); TakeThings(ref r, tick); TakeFew(ref r, tick, now); TakeForces(ref r, tick); TakeMen(ref r, tick); TakeCops(ref r, tick); TakeInmates(ref r, tick); TakeSquads(ref r, tick); TakeDeep(ref r, tick); TakeSmall(ref r, tick); }
    private void Few16(int seat, ref BitWriter w, int bits)
    {
        Crowd? c = World.Crowd; if (c == null || c.People + c.Cars == 0 || c.People > 4096 || c.Cars > 512 || w.Bits + 5 + OneBits > bits) { w.U(0, 5); return; }
        _toldAt ??= new int[NetConst.MaxPlayers][]; int[] told = _toldAt[seat] ??= new int[c.People + c.Cars]; _toldTurns ??= new byte[NetConst.MaxPlayers][]; byte[] turns = _toldTurns[seat] ??= new byte[c.Cars]; Monster? me = null; for (int i = 0; i < _seat.Length; i++) if (_seat[i] == seat && i < World.Monsters.Count) me = World.Monsters[i]; Person? walker = At(seat); float mx = walker?.X ?? me?.X ?? 0, mz = walker?.Z ?? me?.Z ?? 0, near = walker != null ? 60 : 8 * (me?.R ?? 1) + 15;
        int n = 0, most = Math.Min(Few, (bits - w.Bits - 5) / OneBits); bool[] alive = World.Food.Alive;
        for (int i = 0; i < told.Length; i++)
        {
            bool car = i >= c.People; int k = car ? i - c.People : i; if (!alive[car ? c.CarFood[k] : c.PersonFood[k]] || car && c.Wreck[k] != 0) continue; float dx = (car ? c.Cx[k] : c.X[k]) - mx, dz = (car ? c.Cz[k] : c.Z[k]) - mz, u = (dx * dx + dz * dz) / (near * near), s = (_tick - told[i]) / (1 + 2 * u) * (car || c.Fear[k] < 0.05f ? 1 : 2); if (car && (told[i] == 0 || turns[k] != c.Turns[k])) s = 4000 / (1 + 0.01f * u); /* a car this guest has never heard of (it came late), or one that has taken another street: first of all, wherever it is */
            if (n == most && s <= _score[n - 1]) continue; int at = n < most ? n++ : n - 1; for (; at > 0 && _score[at - 1] < s; at--) { _score[at] = _score[at - 1]; _best[at] = _best[at - 1]; } _score[at] = s; _best[at] = i;
        }
        w.U((uint)n, 5);
        for (int q = 0; q < n; q++)
        {
            int i = _best[q]; told[i] = _tick; bool car = i >= c.People; w.Bool(car);
            if (car) { i -= c.People; turns[i] = c.Turns[i]; w.U((uint)i, 9); w.Bool(c.alongX[i]); w.Bool(c.Left[i]); w.U(Place(c.s[i]), 17); w.U(Place(c.laneNow[i]), 17); w.U(Place(c.lane[i]), 17); w.Bool(c.cd[i] > 0); w.U((uint)Math.Clamp((int)MathF.Round(c.Cv[i] * 8), 0, 255), 8); }
            else { w.U((uint)i, 12); w.U(Place(c.X[i]), 17); w.U(Place(c.Z[i]), 17); w.U((uint)Turn16(c.Yaw[i]) >> 8, 8); w.U((uint)MathF.Round(c.Fear[i] * 15), 4); w.Bool(c.dir[i] > 0); w.U((uint)c.block[i], 10); w.U(c.Inside[i], 2); if (c.Inside[i] != 0) w.U((uint)c.GoesTo[i], 12); }
        }
    }
    /// <summary>how far people were from where the host has them, when it said so: all of them together, how many, the largest (tests)</summary>
    public double CrowdOff { get; private set; }
    public int CrowdTold { get; private set; }

    private void TakeFew(ref BitReader r, int tick, int now)
    {
        int n = (int)r.U(5); Crowd? c = World.Crowd; if (c == null || n == 0) return; float since = Math.Clamp((_crowd < 0 ? now : _crowd) - tick, 0, 60) * World.Dt;
        for (int q = 0; q < n && !r.Bad; q++)
        {
            if (r.Bool())
            {
                int i = (int)r.U(9); bool ax = r.Bool(), left = r.Bool(); float s = Place(r.U(17)), ln = Place(r.U(17)), lane = Place(r.U(17)); int d = r.Bool() ? 1 : -1; float v = r.U(8) / 8f; if (r.Bad || i >= c.Cars) return; if (c.Wreck[i] != 0) continue; s += d * v * since; bool same = ax == c.alongX[i]; float off = same ? MathF.Abs(s - c.s[i]) + MathF.Abs(ln - c.laneNow[i]) : MathF.Abs(s - c.laneNow[i]) + MathF.Abs(ln - c.s[i]), k = off < 6 && same && d == c.cd[i] ? 0.4f : 1; Off(off);
                c.s[i] += (s - c.s[i]) * k; c.laneNow[i] += (ln - c.laneNow[i]) * k; c.lane[i] = lane; if (!same || d != c.cd[i]) { c.alongX[i] = ax; /* it has taken another street at a crossing */ c.cd[i] = (sbyte)d; c.Cyaw[i] = c.alongX[i] ? d * MathF.PI / 2 : d > 0 ? 0 : MathF.PI; } c.Cv[i] = v; c.Left[i] = left; if (World.Food.Alive[c.CarFood[i]]) c.Placed(i, true);
            }
            else
            {
                int i = (int)r.U(12); float x = Place(r.U(17)), z = Place(r.U(17)), yaw = r.U(8) * (Num.Tau / 256), fear = r.U(4) / 15f; int d = r.Bool() ? 1 : -1, block = (int)r.U(10), door = 0; uint inside = r.U(2); if (inside != 0) door = (int)r.U(12); if (r.Bad || i >= c.People || block >= World.Town!.Block.Length) return;
                float v = MathF.Sqrt(c.Vx[i] * c.Vx[i] + c.Vz[i] * c.Vz[i]), dx, dz; int slot = tick % Walks; bool known = _walked != null && tick >= 0 && _walkedAt![slot] == tick;
                if (known) { dx = x - _walked![slot][3 * i]; dz = z - _walked[slot][3 * i + 1]; yaw = c.Yaw[i] + Num.AngDiff(_walked[slot][3 * i + 2], yaw); } /* the difference at that very step, laid on where it is by now: one that flees turns all the time, and a straight line from the old place led metres past it */
                else { dx = x + MathF.Sin(yaw) * v * since - c.X[i]; dz = z + MathF.Cos(yaw) * v * since - c.Z[i]; }
                float turn = Num.AngDiff(c.Yaw[i], yaw), off = MathF.Sqrt(dx * dx + dz * dz), k = off < 4 ? known ? 0.7f : 0.4f : 1; Off(off); dx *= k; dz *= k; c.X[i] += dx; c.Z[i] += dz; c.Yaw[i] = yaw;
                if (known) for (int q2 = 0; q2 < Walks; q2++) if (_walkedAt![q2] >= tick) { float[] p = _walked![q2]; p[3 * i] += dx; p[3 * i + 1] += dz; p[3 * i + 2] += turn; } /* or the next word, sent before this one was heard, would do it again */
                c.Fear[i] = fear; c.dir[i] = (sbyte)d; c.block[i] = block; c.Vx[i] = MathF.Sin(yaw) * v; c.Vz[i] = MathF.Cos(yaw) * v; if (World.Food.Alive[c.PersonFood[i]]) { c.Told(i, (int)inside, door); c.Placed(i, false); }
            }
        }
        void Off(float o) { CrowdOff += o; CrowdTold++; }
    }
    private int _crowd = -1; private const int Walks = 64; private float[][]? _walked; private int[]? _walkedAt; /* where everybody walked in the last second: x, z, yaw */
    private void CrowdFollows(int now)
    {
        if (World.Crowd == null) return; if (_crowd < 0 || now - _crowd > 60 || _crowd - now > 30) _crowd = now - 1; long shown = World.Tick; while (_crowd < now) { World.At(++_crowd); World.Crowd.Step(World, World.Dt); Remember(World.Crowd); } World.At(shown);
    }
    private void Remember(Crowd c)
    {
        if (_walked == null || _walked[0].Length != 3 * c.People) { _walked = new float[Walks][]; for (int i = 0; i < Walks; i++) _walked[i] = new float[3 * c.People]; _walkedAt = new int[Walks]; Array.Fill(_walkedAt, -1); }
        int slot = _crowd % Walks; float[] p = _walked[slot]; _walkedAt![slot] = _crowd; for (int i = 0, k = 0; i < c.People; i++) { p[k++] = c.X[i]; p[k++] = c.Z[i]; p[k++] = c.Yaw[i]; }
    }
}
