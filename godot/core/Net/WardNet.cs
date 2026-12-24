#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Story;

namespace Deepmaw.Net;

/// <summary>
/// The hospital of chapter 4 online. The host alone moves staff, patients, guards and ambulances (core/Story/Hospital.cs). With every snapshot it tells of up to 16 people in turn, those who walk first: what each does and where; five times a
/// second of the ambulances and cots, the floors above and the alarm. A guest shows them between two such words. A wall that falls is a change like any other and counts for the guest's own body at once. Tasers are only light on a guest.
/// </summary>
public sealed partial class WorldSim
{
    private const int ManyPeople = 128, PersonBits = 1 + 7 + 20 + 14 + 14 + 6 + 7 + 2 + 4 + 5 + 1 + 1, AboardBits = 1 + 3 + 20 + 14 + 14 + 8 + 1; private const float WardFine = 32;
    private int[][]? _personTold; private readonly int[] _wardTold = new int[NetConst.MaxPlayers]; private Word[,]? _personWord, _aboard; private readonly int[] _personAt = new int[ManyPeople], _aboardAt = new int[4]; private double _wardAt = -1; private int _wardTick = -1; private float[]? _hx, _hz;
    private readonly List<int> _fallen = new();

    private void WallsFell() { if (Story?.Hospital is not { } h) return; foreach (Wall q in h.Fell) if (!q.Lintel) Say(Tale.Wall, h.Walls.IndexOf(q)); }
    private void WallFalls(int i) { if (Story?.Hospital is { } h && (uint)i < (uint)h.Walls.Count && !h.Walls[i].Down) { _fallen.Add(i); h.Fall(h.Walls[i]); } }

    private void Inmates(int seat, ref BitWriter w, int bits)
    {
        if (Story?.Hospital is not { } h || w.Bits >= bits) return; bool say = _tick - _wardTold[seat] >= 4 * NetConst.SnapEvery && w.Bits + 14 + 4 * AboardBits <= bits; w.Bool(say); Food f = World.Food;
        if (say)
        {
            _wardTold[seat] = _tick; var (above, waiting, stairs) = h.Upstairs; w.Bool(h.Seen); w.Bool(h.Alert); w.U((uint)above, 3); w.U((uint)(waiting + 1), 3); w.U((uint)stairs, 1); w.Bool(h.Short);
            foreach (Ambulance a in h.Fleet) { Aboard(ref w, a.Food, (int)a.State, a.X, a.Z, a.Yaw, a.Lights, h); bool cot = a.Cot >= 0 && a.Cot < f.Count && f.Alive[a.Cot]; Aboard(ref w, a.Cot, 0, cot ? f.X[a.Cot] : 0, cot ? f.Z[a.Cot] : 0, cot ? f.Yaw[a.Cot] : 0, false, h); }
        }
        int[] told = (_personTold ??= new int[NetConst.MaxPlayers][])[seat] ??= new int[ManyPeople]; int n = 0, count = Math.Min(h.People.Count, ManyPeople), most = Math.Min(16, (bits - w.Bits - 1) / PersonBits); _hx ??= new float[ManyPeople]; _hz ??= new float[ManyPeople];
        for (int i = 0; i < count && most > 0; i++)
        {
            Inmate p = h.People[i]; if (p.Gone) continue; float k = (_tick - told[i]) * (p.Deed is Deed.Walk or Deed.Run or Deed.Panic || p.Mind is Mind.Carried or Mind.Engage ? 4 : 1); if (n == most && k <= _score[n - 1]) continue; int at = n < most ? n++ : n - 1; for (; at > 0 && _score[at - 1] < k; at--) { _score[at] = _score[at - 1]; _best[at] = _best[at - 1]; } _score[at] = k; _best[at] = i;
        }
        for (int q = 0; q < n; q++)
        {
            int i = _best[q]; Inmate p = h.People[i]; told[i] = _tick; w.Bool(true); w.U((uint)i, 7); w.U((uint)p.Food, 20); w.U(Far(p.X - h.Lot.X, WardFine, 14), 14); w.U(Far(p.Z - h.Lot.Z, WardFine, 14), 14); w.U((uint)Turn16(p.Yaw) >> 10, 6); w.U((uint)Math.Clamp(MathF.Round(p.Up * 100), 0, 127), 7); w.U((uint)p.Role, 2); w.U((uint)p.Mind, 4); w.U((uint)p.Deed, 5); w.Bool(p.Sees); w.Bool(p.Lie);
        }
        if (w.Bits < bits) w.Bool(false);
    }
    private static void Aboard(ref BitWriter w, int food, int state, float x, float z, float yaw, bool lights, Hospital h) { bool on = food >= 0; w.Bool(on); if (!on) return; w.U((uint)state, 3); w.U((uint)food, 20); w.U(Far(x - h.Lot.X, 16, 14), 14); w.U(Far(z - h.Lot.Z, 16, 14), 14); w.U((uint)Turn16(yaw) >> 8, 8); w.Bool(lights); }

    private void TakeInmates(ref BitReader r, int tick)
    {
        if (Story?.Hospital is not { } h || r.Bad) return; if (_personWord == null) { _personWord = new Word[ManyPeople, Kept]; _aboard = new Word[4, Kept]; for (int k = 0; k < Kept; k++) { for (int i = 0; i < ManyPeople; i++) _personWord[i, k].Tick = -1; for (int i = 0; i < 4; i++) _aboard[i, k].Tick = -1; } }
        if (r.Bool())
        {
            bool seen = r.Bool(), alert = r.Bool(); int above = (int)r.U(3), waiting = (int)r.U(3) - 1, stairs = (int)r.U(1); bool wants = r.Bool(); if (r.Bad) return; if (tick > _wardTick) { _wardTick = tick; h.Tell(seen, alert, above, waiting, stairs, wants); }
            for (int i = 0; i < 4; i++) { var q = new Word { Tick = tick, Live = r.Bool() }; if (q.Live) { q.Mood = (int)r.U(3); q.Food = (int)r.U(20); q.X = h.Lot.X + Far(r.U(14), 16, 14); q.Z = h.Lot.Z + Far(r.U(14), 16, 14); q.Yaw = Angle(r.U(8), 8); q.Falling = r.Bool(); } if (r.Bad) return; Keep(_aboard!, _aboardAt, i, q); }
        }
        while (r.Bool()) { int i = (int)r.U(7); var q = new Word { Tick = tick, Live = true, Food = (int)r.U(20), X = h.Lot.X + Far(r.U(14), WardFine, 14), Z = h.Lot.Z + Far(r.U(14), WardFine, 14), Yaw = Angle(r.U(6), 6), A = r.U(7) / 100f, Target = (int)r.U(2), Mood = (int)r.U(4) | (int)r.U(5) << 4, Falling = r.Bool() }; q.B = r.Bool() ? 1 : 0; if (r.Bad) return; Keep(_personWord, _personAt, i, q); }
    }

    private void InmatesFollow(double view)
    {
        if (Story?.Hospital is not { } h) return; h.Zaps.Clear(); h.Fell.Clear(); foreach (int i in _fallen) { h.Fell.Add(h.Walls[i]); foreach (Wall o in h.Walls) if (o.Lintel && o.Down && !_lintels.Contains(o)) { _lintels.Add(o); h.Fell.Add(o); } } _fallen.Clear(); if (_personWord == null) return; float dt = _wardAt < 0 ? 0 : (float)Math.Clamp((view - _wardAt) / NetConst.Rate, 0, 0.25); _wardAt = view; Food f = World.Food;
        for (int i = 0; i < ManyPeople; i++)
        {
            if (_personWord[i, _personAt[i]].Tick < 0) { if (i < h.People.Count && h.People[i] is { Food: >= 0 } still && !f.Alive[still.Food]) still.Food = -1; continue; }
            if (!Told(_personWord, i, view, out Word a, out float x, out float z, out float yaw)) { if (i < h.People.Count && h.People[i] is { Food: >= 0 } gone && (gone.Food >= f.Count || !f.Alive[gone.Food])) gone.Food = -1; continue; }
            Inmate p = h.Newcomer(i); bool was = p.Food == a.Food; float way = was ? MathF.Sqrt((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z)) : 0; p.Food = a.Food; p.Role = (Role)Math.Min(a.Target, 3); p.Mind = (Mind)(a.Mood & 15); p.Sees = a.Falling; p.Lie = a.B > 0; p.Up = a.A; p.Hold = p.Role == Role.Guard ? (byte)1 : (byte)0; p.For += dt; p.Do((Deed)(a.Mood >> 4)); p.Recoil = MathF.Max(0, p.Recoil - 3 * dt); p.Phase += MathF.Min(way, 1) / (p.Deed is Deed.Run or Deed.Panic ? 2.5f : 1.45f); p.X = x; p.Z = z; p.Yaw = yaw;
            f.Move(p.Food, x, (h.Inside(x, z, 0.4f) ? h.Lot.Y + 0.1f : World.Island.HeightAt(x, z)) + p.Up, z, yaw); if (Story.Playing) h.Fires(p, dt);
        }
        for (int i = 0; i < 2; i++)
        {
            Ambulance m = h.Fleet[i]; if (Told(_aboard!, 2 * i, view, out Word a, out float x, out float z, out float yaw)) { m.State = (Trip)a.Mood; m.Food = a.Food; m.Lights = a.Falling; if (dt > 0) m.Speed = MathF.Sqrt((x - m.X) * (x - m.X) + (z - m.Z) * (z - m.Z)) / dt; m.X = x; m.Z = z; m.Yaw = yaw; f.Move(m.Food, x, World.Island.HeightAt(x, z), z, yaw); } else { m.State = Trip.Off; m.Food = -1; m.Lights = false; }
            if (Told(_aboard!, 2 * i + 1, view, out a, out x, out z, out yaw)) { m.Cot = a.Food; f.Move(a.Food, x, h.Inside(x, z, 0.4f) ? h.Lot.Y + 0.1f : World.Island.HeightAt(x, z), z, yaw); }
        }
    }
    private readonly HashSet<Wall> _lintels = new();
}
