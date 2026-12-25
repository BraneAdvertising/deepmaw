#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;

namespace Deepmaw.Net;

/// <summary>
/// Houses online. The host tells every hit that took rooms, on a grid, with its step. Each PC strikes the same and lets its own core/City/Breaking work out what falls: those rules know only rooms and steps.
/// A guest's houses follow the picture (the others' jaws are drawn at that moment) and never run ahead of the word from the host. In case a PC computes differently after all, the host sends a sum of every changed house
/// once a second, and of the others in turn; a guest whose sum differs asks for the house, and gets it room by room.
/// </summary>
public sealed partial class WorldSim
{
    private const byte Struck = 4, Sum = 5, Rooms = 6, Dug = 12, Thrown = 18, Dented = 19, Took = 17 /* 16 is Bitten (WorldSim.cs) */; private const float Grid = 64; private Breaking? Broken => World.Breaking;
    private readonly List<int> _sorted = new(); private readonly Queue<int> _wanted = new();

    // ---- host
    private readonly List<WorldEvent> _thrown = new(); private int _thrownAt;
    private void TownBegins() { if (World.Furniture is { } street) { if (_host) street.Told = i => _new.Add(new WorldEvent { Kind = Thrown, A = (int)World.Tick, B = i, C = street.Word(i) }); else street.Follows = true; } if (World.Crowd is { } cars) { if (_host) cars.CarTold = i => { var q = cars.Say(i); _new.Add(new WorldEvent { Kind = Dented, A = (int)World.Tick, B = i, C = q.Item1, D = q.Item2, E = q.Item3, F = q.Item4, G = q.Item5, H = q.Item6, I = q.Item7 }); }; else cars.Follows = true; } if (Broken == null) return; if (_host) { Broken.Told = Tell; Broken.ToldTaken = TellTaken; Broken.ToldDug = (t, x, z, r, v) => { _lastHit = (int)t; _new.Add(new WorldEvent { Kind = Dug, A = (int)t, C = G(x), D = G(z), E = G(r), F = G(v) }); }; } else Broken.Follows = true; }
    private static int G(float v) => (int)MathF.Round(v * Grid);
    private int _lastHit; private bool _sumDue; private void Tell(Breaking.Struck s) { _lastHit = (int)s.Tick; _new.Add(new WorldEvent { Kind = Struck, A = (int)s.Tick, B = (int)s.Kind | (s.Late ? 4 : 0) | s.Most << 3, C = G(s.Ax), D = G(s.Ay), E = G(s.Az), F = G(s.R), G = G(s.Bx - s.Ax), H = G(s.By - s.Ay), I = G(s.Bz - s.Az), J = s.Who + 1 }); }
    /// <summary>Rooms a body took out of a house: five runs in each message, a run as the gap since the last one and how many follow each other.</summary>
    private void TellTaken(long tick, bool late, int id, int x, int z, List<int> rooms, int who)
    {
        _lastHit = (int)tick; Span<int> run = stackalloc int[5]; int n = 0, end = 0;
        for (int i = 0; i < rooms.Count;) { int k = 1; while (k < 64 && i + k < rooms.Count && rooms[i + k] == rooms[i] + k) k++; if (n == 0) end = 0; run[n++] = (rooms[i] - end) << 6 | k - 1; end = rooms[i] + k; i += k; if (n < 5 && i < rooms.Count) continue; run[n..].Fill(-1); n = 0; _new.Add(new WorldEvent { Kind = Took, A = (int)tick, B = (late ? 4 : 0) | (i < rooms.Count ? 1 : 0) /* the same blow goes on in the next word */ | who + 1 << 3, C = id, D = x, E = z, F = run[0], G = run[1], H = run[2], I = run[3], J = run[4] }); }
    }
    private readonly List<int> _took = new();
    private bool _more;
    private void TakeRooms(in WorldEvent e) { if (!_more) _took.Clear(); int end = 0; Run(e.F, ref end); Run(e.G, ref end); Run(e.H, ref end); Run(e.I, ref end); Run(e.J, ref end); _more = (e.B & 1) != 0; if (_more) return; /* one blow is one blow: a house struck hard falls otherwise than one bitten twice */ if ((uint)e.C < (uint)World.Town!.Buildings.Count) Broken!.Taken(e.C, e.D, e.E, _took, (e.B >> 3) - 1); void Run(int v, ref int at) { if (v < 0) return; at += v >> 6; for (int k = v & 63; k >= 0; k--) _took.Add(at++); } }
    private readonly Dictionary<int, int> _summed = new(); private readonly List<int> _order = new(); private readonly HashSet<int> _known = new(); private int _turn;
    private void TownStep()
    {
        if (Broken == null) return;
        while (_wanted.Count > 0) { int id = _wanted.Dequeue(); if (!Broken.Houses.TryGetValue(id, out House? h)) continue; for (int from = 0; from < h.Whole; from += 224) { var e = new WorldEvent { Kind = Rooms, A = _tick + 1, B = id | from / 224 << 16 }; e.C = Bits(h, from); e.D = Bits(h, from + 32); e.E = Bits(h, from + 64); e.F = Bits(h, from + 96); e.G = Bits(h, from + 128); e.H = Bits(h, from + 160); e.I = Bits(h, from + 192); _new.Add(e); } }
        _sumDue |= _tick % NetConst.Rate == 0; if (!_sumDue || _lastHit > _tick) return; _sumDue = false; _sorted.Clear(); foreach (var (id, h) in Broken.Houses) if (!_summed.TryGetValue(id, out int v) || v != h.Version) _sorted.Add(id); for (int k = 0, n = _order.Count; k < 4 && k < n; k++) { int id = _order[_turn = (_turn + 1) % n]; if (!_sorted.Contains(id)) _sorted.Add(id); }   /* and four of the quiet ones in turn */ foreach (var id in Broken.Houses.Keys) if (_known.Add(id)) _order.Add(id); _sorted.Sort();
        foreach (int id in _sorted) { House h = Broken.Houses[id]; _summed[id] = h.Version; _new.Add(new WorldEvent { Kind = Sum, A = _tick, B = id, C = SumOf(h) }); }
    }
    private static int Bits(House h, int from) { int b = 0; for (int i = 0; i < 32 && from + i < h.Whole; i++) if (h.Cells[from + i] != 0) b |= 1 << i; return b; }
    private static int SumOf(House h) { uint s = 2166136261; for (int i = 0; i < h.Whole; i += 32) s = (s ^ (uint)Bits(h, i)) * 16777619; return (int)(s ^ s >> 16); }
    public void Doubted(int id) { if (_host && Broken != null && Broken.Houses.ContainsKey(id) && !_wanted.Contains(id)) _wanted.Enqueue(id); }

    // ---- guest
    private readonly List<WorldEvent> _hits = new(256); private int _hitAt; private int _town = -1; private readonly Queue<int> _doubts = new();
    /// <summary>houses that had to be set right because this PC had worked out something else (should stay 0)</summary>
    public int HousesSetRight { get; private set; }
    /// <summary>the step up to which this PC's houses are worked out</summary>
    public int TownTick => _host ? _tick : _town;
    public int Doubt() => _doubts.Count > 0 ? _doubts.Dequeue() : -1;
    private void TownFollows(int view, int complete)
    {
        if (Broken == null) return; int to = Math.Min(view, complete); if (_town < 0) _town = _hitAt < _hits.Count ? Math.Min(to, _hits[_hitAt].A - 1) : to; long shown = World.Tick;
        for (int steps = 0, had = World.Events.Count; _town < to && steps < 240; steps++)   // who comes late works through what has happened, a few seconds of it in every picture
        {
            if (Broken.Still && (_hitAt >= _hits.Count || _hits[_hitAt].A > _town + 1)) { _town = _hitAt >= _hits.Count ? to : Math.Min(to, _hits[_hitAt].A - 1); continue; }
            _town++; World.At(_town); Due(false); Broken.Step(World, World.Dt); Due(true); Compared?.Invoke(_town); if (steps == 60) World.Events.RemoveRange(had, World.Events.Count - had);   /* the noise of long ago */
        }
        if (_hitAt > 512 && _hitAt * 2 > _hits.Count) { _hits.RemoveRange(0, _hitAt); _hitAt = 0; } World.At(shown);
    }
    /// <summary>tests: called after every step of the houses</summary>
    public Action<int>? Compared;
    private void Due(bool late)
    {
        for (; _hitAt < _hits.Count; _hitAt++)
        {
            WorldEvent e = _hits[_hitAt]; if (e.Kind == Rooms && e.B < 0) continue; if (e.A > _town || !late && (e.Kind == Sum || e.Kind is Struck or Took && (e.B & 4) != 0)) return;
            if (e.Kind == Struck) { float x = e.C / Grid, y = e.D / Grid, z = e.E / Grid; Broken!.Strike((BlowKind)(e.B & 3), x, y, z, x + e.G / Grid, y + e.H / Grid, z + e.I / Grid, e.F / Grid, e.J - 1, e.B >> 3); }
            else if (e.Kind == Took) TakeRooms(e);
            else if (e.Kind == Dug) Broken!.Mounds.Take(e.C / Grid, e.D / Grid, e.E / Grid, e.F / Grid);
            else if (e.Kind == Sum) { if (!Broken!.Houses.TryGetValue(e.B, out House? h) || SumOf(h) != e.C) { HousesSetRight++; if (!_doubts.Contains(e.B)) _doubts.Enqueue(e.B); } }
            else Become(e);
        }
    }
    private void Become(in WorldEvent e)
    {
        int id = e.B & 65535, from = (e.B >> 16) * 224; if (id >= World.Town!.Buildings.Count) return; if (!Broken!.Houses.TryGetValue(id, out House? h)) Broken.Houses[id] = h = ((IHouses)World.Town).Open(id);
        for (int k = 0; k < 224 && from + k < h.Whole; k++) { int w = (k >> 5) switch { 0 => e.C, 1 => e.D, 2 => e.E, 3 => e.F, 4 => e.G, 5 => e.H, _ => e.I }; h.Become(from + k, (w >> (k & 31) & 1) != 0); }
        if (h.Count == 0) ((IHouses)World.Town).Gone(id);
    }

    /// <summary>The state of every room of the town in one number: the list that two PCs compare.</summary>
    public ulong TownHash() { ulong s = 14695981039346656037; if (Broken == null) return s; _sorted.Clear(); _sorted.AddRange(Broken.Houses.Keys); _sorted.Sort(); foreach (int id in _sorted) { s = (s ^ (uint)id) * 1099511628211; s = (s ^ (uint)SumOf(Broken.Houses[id])) * 1099511628211; s = (s ^ (uint)Broken.Houses[id].Count) * 1099511628211; } return s; }

    /// <summary>A body that is big enough takes whole rooms, so on the host no wall stops it; a guest hears of the open wall later than it walks there, and its guess must not be stopped either.</summary>
    private sealed class NoWalls : IObstacles { public IObstacles Real = null!; public void Collide(ref float x, ref float z, float radius, float y0, float y1) { (Real as Deepmaw.Core.Story.Hospital)?.Wing(ref x, ref z, radius, y0); (Real as Deepmaw.Core.Story.Fort)?.Halls(ref x, ref z, radius, y0); } public float FloorAt(float x, float z, float y, float radius) => Real.FloorAt(x, z, y, radius); public float FloorOver(float x, float z, float y, float low) => Real.FloorOver(x, z, y, low); }
    private readonly NoWalls _noWalls = new();
}
