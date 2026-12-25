#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Story;

namespace Deepmaw.Net;

/// <summary>
/// The police of chapter 3 online. The host alone drives and walks them (core/Story/Police.cs) and tells five times a second what each car and officer does and where; a guest shows them between two such words. How hot it is, where they search and
/// what they have noticed come along. Cars and officers are things of the shore on every PC, with the same place in the list (New). Shots are light and noise on a guest: the health they cost is the host's word.
/// </summary>
public sealed partial class WorldSim
{
    private const int CarBits = 1 + 2 + 20 + 18 + 18 + 8 + 1, CopBits = 1 + 3 + 20 + 18 + 18 + 8 + 5 + 1, CopsAll = 1 + 8 + 18 + 18 + 1 + 1 + 5 + 8 + 4 * CarBits + 8 * CopBits; private readonly int[] _copsTold = new int[NetConst.MaxPlayers]; private Word[,]? _copWord; private readonly int[] _copAt = new int[12]; private double _copsAt = -1; private int _copsTick = -1;

    private void Cops(int seat, ref BitWriter w, int bits)
    {
        if (Story?.Police is not { } P || w.Bits >= bits) return; bool say = _tick - _copsTold[seat] >= 4 * NetConst.SnapEvery && w.Bits + CopsAll <= bits; w.Bool(say); if (!say) return; _copsTold[seat] = _tick;
        w.U((uint)Math.Clamp(MathF.Ceiling(P.Heat * 50), 0, 255), 8); w.U(Far(P.Lx, 16, 18), 18); w.U(Far(P.Lz, 16, 18), 18); w.Bool(P.Eyes); w.Bool(P.Leaving); w.U((uint)(Math.Clamp(P.Noticed, 0, 1) * 31), 5); w.U((uint)Math.Min(P.Eaten, 255), 8);
        foreach (Cruiser c in P.Fleet)
        {
            bool on = c.State != Drive.Off && c.Food >= 0; w.Bool(on); if (on) { w.U((uint)c.State, 2); w.U((uint)c.Food, 20); w.U(Far(c.X, 16, 18), 18); w.U(Far(c.Z, 16, 18), 18); w.U((uint)Turn16(c.Yaw) >> 8, 8); w.Bool(c.Lights); }
            foreach (Officer o in c.Crew) { w.Bool(o.Food >= 0); if (o.Food < 0) continue; w.U((uint)o.Duty, 3); w.U((uint)o.Food, 20); w.U(Far(o.X, 16, 18), 18); w.U(Far(o.Z, 16, 18), 18); w.U((uint)Turn16(o.Yaw) >> 8, 8); w.U((uint)(Math.Clamp(o.Aware, 0, 1) * 31), 5); w.Bool(o.Sees); }
        }
    }

    private void TakeCops(ref BitReader r, int tick)
    {
        if (Story?.Police is not { } P || r.Bad || !r.Bool()) return; if (_copWord == null) { _copWord = new Word[12, Kept]; for (int i = 0; i < 12; i++) for (int k = 0; k < Kept; k++) _copWord[i, k].Tick = -1; }
        float heat = r.U(8) / 50f, x = Far(r.U(18), 16, 18), z = Far(r.U(18), 16, 18); bool eyes = r.Bool(), leaving = r.Bool(); float noticed = r.U(5) / 31f; int eaten = (int)r.U(8); if (r.Bad) return; if (tick > _copsTick) { _copsTick = tick; P.Tell(heat, x, z, eyes, leaving, noticed, eaten); }
        for (int c = 0; c < 4; c++) for (int k = 0; k < 3; k++)
            {
                var q = new Word { Tick = tick, Live = r.Bool() }; if (q.Live) { q.Mood = (int)r.U(k == 0 ? 2 : 3); q.Food = (int)r.U(20); q.X = Far(r.U(18), 16, 18); q.Z = Far(r.U(18), 16, 18); q.Yaw = Angle(r.U(8), 8); if (k > 0) q.A = r.U(5) / 31f; q.Falling = r.Bool(); } if (r.Bad) return; Keep(_copWord, _copAt, 3 * c + k, q);
            }
    }

    private void CopsFollow(double view)
    {
        if (Story?.Police is not { } P) return; P.Bangs.Clear(); if (_copWord == null) return; float dt = _copsAt < 0 ? 0 : (float)Math.Clamp((view - _copsAt) / NetConst.Rate, 0, 0.25); _copsAt = view; Food f = World.Food;
        for (int i = 0; i < 4; i++)
        {
            Cruiser c = P.Fleet[i]; if (Told(_copWord!, 3 * i, view, out Word a, out float x, out float z, out float yaw)) { c.State = (Drive)a.Mood; c.Food = a.Food; c.Lights = a.Falling; if (dt > 0) c.Speed = MathF.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)) / dt; c.X = x; c.Z = z; c.Yaw = yaw; f.Move(c.Food, x, World.Island.HeightAt(x, z), z, yaw); } else { c.State = Drive.Off; c.Food = -1; c.Lights = false; }
            for (int k = 0; k < 2; k++)
            {
                Officer o = c.Crew[k]; if (!Told(_copWord!, 3 * i + 1 + k, view, out a, out x, out z, out yaw)) { o.Food = -1; o.Sees = false; o.Aware = 0; continue; } bool was = o.Food == a.Food; o.Food = a.Food; o.Duty = (Duty)a.Mood; o.Aware = a.A; o.Sees = a.Falling; o.Torch = true; if (was) o.Gait += MathF.Min(1, MathF.Sqrt((x - o.X) * (x - o.X) + (z - o.Z) * (z - o.Z))); o.X = x; o.Z = z; o.Yaw = yaw; f.Move(o.Food, x, World.Island.HeightAt(x, z), z, yaw); if (Story.Playing) P.Fires(o, dt);
            }
        }
    }
    /// <summary>guest: a thing of the shore that came later is told to the shore too, or it has no body</summary>
    private bool ToShore(in WorldEvent e, float x, float z) { int kind = e.B - 1; if (Story == null || !Deepmaw.Core.Story.Shore.Is(kind)) return false; bool sails = e.H != 0; float room = NetConst.At(e.G), yaw = e.F * (Num.Tau / 65536); if (sails) { x = BitConverter.Int32BitsToSingle(e.I); z = BitConverter.Int32BitsToSingle(e.J); } if (e.H == 2) { Story.Shore.Sent(x, z, yaw, NetConst.Unpack(e.E, 4096) / Deepmaw.Core.Story.Shore.Of(kind).Size); if (_shoreTick > e.G) Story.Shore.CatchUp(Math.Min(_shoreTick - e.G, 120) * World.Dt, World.Dt); return true; } Story.Shore.Put(kind - Deepmaw.Core.Story.Shore.First, x, sails ? 0 : World.Island.HeightAt(x, z), z, yaw, NetConst.Unpack(e.E, 4096) / Deepmaw.Core.Story.Shore.Of(kind).Size, sails ? Habit.Sail : Habit.Still, room); return true; }
    /// <summary>host: a boat goes round a point (Habit.Sail); with the place, the way and how wide, every PC sails it alike</summary>
    private void Sails(int food) { ShoreLife life = Story!.Shore; if (!life.Owns(food) || life.HabitOf(food) != Habit.Sail && food != life.Big) return; WorldEvent e = _new[^1]; e.F = Turn16(World.Food.Yaw[food]); e.G = food == life.Big ? _tick /* when it was here: it swims on while the word is under way */ : Q(life.RoomOf(food)); e.H = food == life.Big ? 2 : 1 /* the big fish of chapter 1 hunts on every PC by the same rule */; e.I = BitConverter.SingleToInt32Bits(World.Food.X[food]); e.J = BitConverter.SingleToInt32Bits(World.Food.Z[food]); _new[^1] = e; }
    /// <summary>guest, nobody near: a police car that drove home, an officer who got in</summary>
    private bool DroveOff(int food) => Story?.Police != null && Deepmaw.Core.Story.Shore.Is(World.Food.Kind[food]);
    private bool Told(Word[,] all, int i, double view, out Word a, out float x, out float z, out float yaw)
    {
        x = z = yaw = 0; if (!Round(all, i, view, out a, out float u, out Word b) || a.Food >= World.Food.Count || !World.Food.Alive[a.Food]) return false; bool two = b.Tick > a.Tick && b.Live && b.Food == a.Food; x = two ? Num.Lerp(a.X, b.X, u) : a.X; z = two ? Num.Lerp(a.Z, b.Z, u) : a.Z; yaw = two ? a.Yaw + Num.AngDiff(a.Yaw, b.Yaw) * u : a.Yaw; return true;
    }
}
