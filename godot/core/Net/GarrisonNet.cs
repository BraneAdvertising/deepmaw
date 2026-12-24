#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Story;

namespace Deepmaw.Net;

/// <summary>
/// The soldiers and roadblocks of chapter 5 online. The host alone moves them (core/Story/Garrison.cs) and tells with every snapshot of up to 12 men in turn, those who move first; how alarmed they are and where they search five times a
/// second. A guest shows them between two such words; their bursts are light and noise there. The tanks and helicopters are the army's (ArmyNet.cs), a roadblock that breaks is a change with its step.
/// </summary>
public sealed partial class WorldSim
{
    private const int MostTroops = 64, TroopBits = 1 + 6 + 20 + 18 + 18 + 7 + 4 + 4 + 1 + 1 + 1; private readonly int[] _manFood = new int[MostTroops]; private bool _squadded; private int[][]? _troopTold; private readonly int[] _alarmTold = new int[NetConst.MaxPlayers]; private Word[,]? _troopWord; private readonly int[] _troopAt = new int[MostTroops]; private double _troopsAt = -1; private int _alarmTick = -1; private bool[]? _blockTold; private bool _outTold;
    private readonly Trooper?[] _bySlot = new Trooper?[MostTroops];

    private bool[]? _hallTold, _postTold;
    private void HallsFell()
    {
        if (Story?.Fort is not { } f) return; _hallTold ??= new bool[f.Works_.Count]; for (int i = 0; i < _hallTold.Length; i++) if (f.Works_[i].Down && !_hallTold[i]) { _hallTold[i] = true; Say(Tale.Hall, i); } _postTold ??= new bool[f.FenceDown.Length]; for (int i = 0; i < _postTold.Length; i++) if (f.FenceDown[i] >= 0 && !_postTold[i]) { _postTold[i] = true; Say(Tale.Post, i); }
    }
    private void BlocksFell()
    {
        HallsFell(); CoreTells();
        if (Story?.Cordon is not { } c) return; _blockTold ??= new bool[c.Blocks.Count]; for (int i = 0; i < _blockTold.Length; i++) if (c.Blocks[i].Broken && !_blockTold[i]) { _blockTold[i] = true; Say(Tale.Block, i, Q(c.Blocks[i].FromX), Q(c.Blocks[i].FromZ)); } if (c.Out && !_outTold) { _outTold = true; Say(Tale.Past); }
    }

    private void Squads(int seat, ref BitWriter w, int bits)
    {
        if (Story?.Army is not { } g || w.Bits >= bits) return; Food f = World.Food; if (!_squadded) { _squadded = true; Array.Fill(_manFood, -1); } for (int i = 0; i < MostTroops; i++) { int food = _manFood[i]; if (food < 0) continue; Trooper? t = _bySlot[i]; if (t == null || t.Food != food || !f.Alive[food]) { _manFood[i] = -1; _bySlot[i] = null; } }
        foreach (Trooper t in g.Troops) { if (t.Food < 0 || !f.Alive[t.Food]) continue; int free = -1; bool has = false; for (int i = 0; i < MostTroops && !has; i++) { has = _bySlot[i] == t; if (free < 0 && _manFood[i] < 0) free = i; } if (!has && free >= 0) { _bySlot[free] = t; _manFood[free] = t.Food; if (_troopTold != null) foreach (int[]? q in _troopTold) if (q != null) q[free] = 0; } }
        bool say = _tick - _alarmTold[seat] >= 4 * NetConst.SnapEvery && w.Bits + 1 + 6 + 36 + 1 <= bits; w.Bool(say); if (say) { _alarmTold[seat] = _tick; w.U((uint)Math.Clamp(MathF.Round(g.Alert * 12), 0, 63), 6); w.U(Far(g.Lx, 16, 18), 18); w.U(Far(g.Lz, 16, 18), 18); w.Bool(g.Eyes); }
        int[] told = (_troopTold ??= new int[NetConst.MaxPlayers][])[seat] ??= new int[MostTroops]; int n = 0, most = Math.Min(12, (bits - w.Bits - 1) / TroopBits);
        for (int i = 0; i < MostTroops && most > 0; i++) { if (_bySlot[i] is not { } t) continue; float k = (_tick - told[i]) * (t.Deed is Deed.Walk or Deed.Run or Deed.Panic ? 3 : 1); if (n == most && k <= _score[n - 1]) continue; int at = n < most ? n++ : n - 1; for (; at > 0 && _score[at - 1] < k; at--) { _score[at] = _score[at - 1]; _best[at] = _best[at - 1]; } _score[at] = k; _best[at] = i; }
        for (int q = 0; q < n; q++) { int i = _best[q]; Trooper t = _bySlot[i]!; told[i] = _tick; w.Bool(true); w.U((uint)i, 6); w.U((uint)t.Food, 20); w.U(Far(t.X, 16, 18), 18); w.U(Far(t.Z, 16, 18), 18); w.U((uint)Turn16(t.Yaw) >> 9, 7); w.U((uint)t.Deed, 4); w.U((uint)(Num.Clamp01(t.Aware) * 15), 4); w.Bool(t.Sees); w.Bool(t.Rocket); w.Bool(t.Watch == Deepmaw.Core.Story.Watch.Flee); }
        if (w.Bits < bits) w.Bool(false);
    }

    private void TakeSquads(ref BitReader r, int tick)
    {
        if (Story?.Army is not { } g || r.Bad) return; if (_troopWord == null) { _troopWord = new Word[MostTroops, Kept]; for (int i = 0; i < MostTroops; i++) for (int k = 0; k < Kept; k++) _troopWord[i, k].Tick = -1; }
        if (r.Bool()) { float alert = r.U(6) / 12f, x = Far(r.U(18), 16, 18), z = Far(r.U(18), 16, 18); bool eyes = r.Bool(); if (r.Bad) return; if (tick > _alarmTick) { _alarmTick = tick; g.Tell(alert, x, z, eyes); } }
        while (r.Bool()) { int i = (int)r.U(6); var q = new Word { Tick = tick, Live = true, Food = (int)r.U(20), X = Far(r.U(18), 16, 18), Z = Far(r.U(18), 16, 18), Yaw = Angle(r.U(7), 7), Mood = (int)r.U(4), A = r.U(4) / 15f, Falling = r.Bool(), Target = r.Bool() ? 1 : 0, B = r.Bool() ? 1 : 0 }; if (r.Bad) return; Keep(_troopWord, _troopAt, i, q); }
    }

    private void TroopsFollow(double view)
    {
        if (Story?.Army is not { } g) return; g.Bangs.Clear(); if (_troopWord == null) return; float dt = _troopsAt < 0 ? 0 : (float)Math.Clamp((view - _troopsAt) / NetConst.Rate, 0, 0.25); _troopsAt = view; Food f = World.Food; Story.Fort?.Swing(dt);
        for (int i = g.Troops.Count - 1; i >= 0; i--) if (g.Troops[i].Food < 0 || !f.Alive[g.Troops[i].Food]) { int at = Array.IndexOf(_bySlot, g.Troops[i]); if (at >= 0) _bySlot[at] = null; /* a meal that is given back brings him back */ g.Troops.RemoveAt(i); }
        for (int i = 0; i < MostTroops; i++)
        {
            if (!Told(_troopWord, i, view, out Word a, out float x, out float z, out float yaw)) continue; Trooper? t = _bySlot[i]; if (t == null || t.Food != a.Food) { t = null; foreach (Trooper q in g.Troops) if (q.Food == a.Food) t = q; if (t == null) g.Troops.Add(t = new Trooper { Food = a.Food, X = x, Z = z }); _bySlot[i] = t; }
            float way = MathF.Sqrt((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z)); t.X = x; t.Z = z; t.Yaw = yaw; t.Aware = a.A; t.Sees = a.Falling; t.Rocket = a.Target > 0; t.Hold = t.Rocket ? (byte)3 : (byte)2; t.Watch = a.B > 0 ? Deepmaw.Core.Story.Watch.Flee : t.Sees ? Deepmaw.Core.Story.Watch.Engage : Deepmaw.Core.Story.Watch.Go; t.For += dt; t.Do((Deed)a.Mood); t.Phase += MathF.Min(way, 1) / (t.Deed is Deed.Run or Deed.Panic ? 2.5f : 1.45f); f.Move(t.Food, x, World.Island.HeightAt(x, z), z, yaw); if (Story.Playing) g.Fires(t, dt);
        }
    }
}
