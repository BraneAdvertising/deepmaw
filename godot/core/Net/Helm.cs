#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Making;

namespace Deepmaw.Net;

/// <summary>
/// WHOEVER STEERS A MADE THING, STEERS IT WITHOUT DELAY. The host alone says who sits at the helm. A guest that does is told the whole motion of the thing (place, turn, speed, spin) at a step, and from there works out with its own keys, by the same rules
/// (Doings.One, Bodies.Step) and in a small list of its own, where the thing is by now: as its own body is worked out (GuestSession.SetRight), and set right in the same way. Everybody on it is where the thing is shown.
/// </summary>
public sealed partial class WorldSim
{
    private struct Motion { public int Tick; public V At, Speed, Spin, Right, Up; public float Yaw, Breath, Next, Off, Beat, Still, Grip; public bool Rests; }
    private sealed class Wheel { public int Id, Place; public Body Mine = null!; public Bodies Near = null!; public Doings Does = null!; public Rider Hand = null!; public readonly Motion[] Told = new Motion[256]; public readonly Dictionary<int, Body> Copies = new(); }
    private Wheel? _helm; private bool _helmOff; private float _turnOff; private int _helmAt = -1; private (int tick, int id, int place, Motion m) _helmWord = (-1, -1, 0, default);
    /// <summary>guest: the thing this PC works out beforehand, -1: none (tests)</summary>
    public int Steering => _helm?.Id ?? -1; public int HelmWords, HelmWrong; public float HelmFar;
    bool INetSim.Again => _helmOff;

    /// <summary>nobody at the other end steers any more: the helm goes free at once, not only when the line is given up</summary>
    public void Silent(int seat) { if (Craft != null && (uint)seat < 4 && _walk[seat] == seat) Craft.Lost(Foot!.People[seat]); }
    /// <summary>A thing that was shown in the past, as everything else, and now is shown in the present, or the other way round, goes over in half a second.</summary>
    private int _slides = -1; private bool _slidTo; private V _slide, _slidAt;
    private void WasShown() { int id = _helm?.Id ?? _slides; if (id >= 0 && Craft!.Things.Find(id) is { } b) _slidAt = b.At; }
    private void Slides(float passed)
    {
        int now = _helm?.Id ?? -1; bool mine = now >= 0; int id = mine ? now : _slides; if (id < 0 || Craft!.Things.Find(id) is not { Gone: false } b) { _slides = -1; return; } if (_slides != id) { _slides = id; _slidTo = false; _slide = V.Zero; }
        if (mine != _slidTo) { _slidTo = mine; _slide = _slidAt + b.Speed * passed - b.At; if (_slide.Length > 12) _slide = V.Zero; } _slide *= MathF.Exp(-7 * passed); b.At += _slide; b.Was = b.At; if (!mine && _slide.Length < 0.002f) _slides = -1;
    }

    // ---- host
    private void HelmTold(int seat, ref BitWriter w)
    {
        Rider? r = (uint)seat < 4 && _walk[seat] == seat ? Craft!.Doings.Riding(seat) : null; if (r is not { Steers: true } || r.On.Id > 4095) { w.Bool(false); return; } Body b = r.On; Ongoing d = Craft!.Doings.Of(b); w.Bool(true); w.U((uint)b.Id, 12); w.U((uint)Math.Min(31, r.Place), 5); w.Bool(b.Rests);
        Span<float> f = stackalloc float[22]; Wide(f, new Motion { At = b.At, Speed = b.Speed, Spin = b.Spin, Right = b.Turn.Right, Up = b.Turn.Up, Yaw = d.Yaw, Breath = d.Breath, Next = d.Next, Off = d.Off, Beat = d.Beat, Still = b.Still, Grip = b.Grip }); foreach (float v in f) w.U(BitConverter.SingleToUInt32Bits(v), 32);
    }
    private static void Wide(Span<float> f, in Motion m) { int i = 0; void P(Span<float> f, V v) { f[i++] = v.X; f[i++] = v.Y; f[i++] = v.Z; } P(f, m.At); P(f, m.Speed); P(f, m.Spin); P(f, m.Right); P(f, m.Up); f[i++] = m.Yaw; f[i++] = m.Breath; f[i++] = m.Next; f[i++] = m.Off; f[i++] = m.Beat; f[i++] = m.Still; f[i++] = m.Grip; }

    // ---- guest
    private void HelmHeard(ref BitReader r, int tick)
    {
        _helmOff = false; if (!r.Bool()) { _helm = null; _helmWord.tick = -1; return; } int id = (int)r.U(12), place = (int)r.U(5); var m = new Motion { Tick = tick, Rests = r.Bool() }; Span<float> f = stackalloc float[22]; bool good = true; for (int i = 0; i < 22; i++) { f[i] = BitConverter.UInt32BitsToSingle(r.U(32)); good &= MathF.Abs(f[i]) < 2e6f; } if (r.Bad || !good) return;
        m.At = new V(f[0], f[1], f[2]); m.Speed = new V(f[3], f[4], f[5]); m.Spin = new V(f[6], f[7], f[8]); m.Right = new V(f[9], f[10], f[11]); m.Up = new V(f[12], f[13], f[14]); (m.Yaw, m.Breath, m.Next, m.Off, m.Beat, m.Still, m.Grip) = (f[15], f[16], f[17], f[18], f[19], f[20], f[21]); _helmWord = (tick, id, place, m);
        if (_helm is not { } h || h.Id != id || h.Place != place) { _helm = null; if (Craft!.Things.Find(id) is not { Gone: false } b) return; var near = new Bodies(Craft); var does = new Doings(near, Craft, Craft); h = _helm = new Wheel { Id = id, Place = place, Near = near, Does = does }; h.Mine = near.Put(b.Thing, V.Zero, 0); h.Mine.Like(b); if (does.Board(Own >= OnFoot ? Own - OnFoot : 0, Maker.Heavy, h.Mine, place) is not { } hand) { _helm = null; return; } h.Hand = hand; hand.Steers = true; for (int i = 0; i < h.Told.Length; i++) h.Told[i].Tick = -1; _turnOff = 0; _helmAt = -1; }
        ref Motion mine = ref h.Told[tick & 255]; float off = mine.Tick == tick ? (mine.At - m.At).Length + (mine.Right - m.Right).Length + 0.1f * (mine.Speed - m.Speed).Length : 1e9f; HelmWords++; if (off < 1e8f) { HelmFar = MathF.Max(HelmFar, (mine.At - m.At).Length); if (off > 0.05f) HelmWrong++; } mine = m; _helmOff = off > 1e-4f; if (_helmOff) Around(h);
    }
    /// <summary>What stands near it is there for the thing to run into, as it was last told; who else is on it weighs as much as there.</summary>
    private void Around(Wheel h)
    {
        Maker k = Craft!; if (k.Things.Find(h.Id) is not { } real) return; h.Mine.Weight = real.Weight; h.Mine.Half = real.Half; h.Mine.Middle = real.Middle; h.Mine.Reach = real.Reach; h.Mine.Size = real.Size; h.Mine.Age = MathF.Max(1, real.Age); h.Near.All.Clear(); h.Near.All.Add(h.Mine);
        foreach (Body b in k.Things.All) if (b != real && !b.Gone && !b.Held && b.On == null && (b.At - real.At).Length < b.Reach + real.Reach + 12 && h.Near.All.Count < 24) { if (!h.Copies.TryGetValue(b.Id, out Body? c)) { c = h.Near.Put(b.Thing, V.Zero, 0); h.Near.All.Remove(c); h.Copies[b.Id] = c; } c.Like(b); h.Near.All.Add(c); } if (h.Copies.Count > 200) h.Copies.Clear();
        h.Does.Riders.Clear(); h.Does.Riders.Add(h.Hand); foreach (Rider r in k.Doings.Riders) if (r.On == real && r.Place != h.Place && r.Hold.How != Grasp.Take) h.Does.Riders.Add(new Rider { Who = 1000 + r.Place, Weight = r.Weight, On = h.Mine, Hold = r.Hold, Place = r.Place });
    }
    /// <summary>before a guessed step of my own body: the thing as it was one step ago. false: I steer nothing</summary>
    private bool Helm(Person p, int tick)
    {
        Craft!.Instead = null; if (_helm is not { } h) return false; ref Motion m = ref h.Told[tick - 1 & 255]; if (m.Tick != tick - 1) return false; Body b = h.Mine; b.At = m.At; b.Speed = m.Speed; b.Spin = m.Spin; b.Turn = new Pose(m.Right, m.Up, V.Cross(m.Right, m.Up), V.Zero); b.Rests = m.Rests; b.Still = m.Still; b.Grip = m.Grip; Ongoing d = h.Does.Of(b); d.Yaw = m.Yaw; d.Breath = m.Breath; d.Next = m.Next; d.Off = m.Off; d.Beat = m.Beat; Craft.Instead = h.Hand; return true;
    }
    private void Helmed(int tick)
    {
        Craft!.Instead = null; Wheel h = _helm!; Body b = h.Mine; h.Does.One(b, World.Dt); h.Near.Step(World.Dt); if (!h.Near.All.Contains(b)) h.Near.All.Add(b); Ongoing d = h.Does.Of(b); ref Motion m = ref h.Told[tick & 255]; float was = m.Tick == tick ? MathF.Atan2(-m.Right.Z, m.Right.X) : float.NaN;
        m = new Motion { Tick = tick, At = b.At, Speed = b.Speed, Spin = b.Spin, Right = b.Turn.Right, Up = b.Turn.Up, Yaw = d.Yaw, Breath = d.Breath, Next = d.Next, Off = d.Off, Beat = d.Beat, Still = b.Still, Grip = b.Grip, Rests = b.Rests }; if (tick == _helmAt && !float.IsNaN(was)) _turnOff = Math.Clamp(_turnOff + Num.AngDiff(MathF.Atan2(-m.Right.Z, m.Right.X), was), -1, 1); _helmAt = Math.Max(_helmAt, tick);
    }
    /// <summary>My own thing is shown where my keys have brought it by now; the place I sit at is where my body is.</summary>
    private void HelmShow(float passed)
    {
        if (_helm is not { } h || _from is not { } g || Craft!.Things.Find(h.Id) is not { Gone: false } b || Craft.Doings.Of(b).Nature.Places is not { } l || h.Place >= l.Count) return; ref Motion m = ref h.Told[g.Tick & 255]; if (m.Tick != g.Tick) return; _turnOff *= MathF.Exp(-9 * passed); g.Own(out float x, out float y, out float z); float t = g.Part / NetConst.Rate;
        V r = m.Right + V.Cross(m.Spin * t, m.Right), u = m.Up + V.Cross(m.Spin * t, m.Up); float s = MathF.Sin(_turnOff), c = MathF.Cos(_turnOff); V About(V v) => new(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s); u = About(u).Unit; r = About(r); r = (r - u * V.Dot(r, u)).Unit; b.Turn = new Pose(r, u, V.Cross(r, u), V.Zero); b.Speed = m.Speed; b.Spin = m.Spin; b.Rests = false; Craft.Doings.Of(b).Beat = m.Beat;
        /* where the seat is one step before is where the body is (Maker.Carries), and one step is as far as its speed goes */ V hold = l[h.Place].At; if (l[h.Place].How == Grasp.Hang) y += 1.9f; b.At = V.Zero; V off = b.Stand.Place(hold * b.Size); b.At = new V(x, y, z) - off + m.Speed * World.Dt; b.Was = b.At; b.WasTurn = b.Turn; Rider? mine = Craft.Doings.At(b, h.Place); if (mine != null) { mine.Ahead = h.Hand.Ahead; mine.Turn = h.Hand.Turn; mine.Up = h.Hand.Up; }
    }
}
