#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Story;

namespace Deepmaw.Net;

/// <summary>Chapter 7 online: the machine is a body in the snapshot; what it is up to, where it searches and its sonar come five times a second. Boats sail by the same rule on every PC (WorldSim.Sails).</summary>
public sealed partial class WorldSim
{
    private readonly int[] _deepTold = new int[NetConst.MaxPlayers]; private int _deepTick = -1; private (int tick, Hunting mood, bool stunned, float x, float z, int ambushes, int rams, int pings) _deep; private bool _deepNew;
    private void Deep(int seat, ref BitWriter w, int bits)
    {
        if (Story?.Abyss is not { } a || w.Bits >= bits) return; bool say = _tick - _deepTold[seat] >= 4 * NetConst.SnapEvery && w.Bits + 64 <= bits; w.Bool(say); if (!say) return; _deepTold[seat] = _tick; w.U((uint)a.Mood, 2); w.Bool(a.Stunned); w.U(Far(a.Last.X, 4, 16), 16); w.U(Far(a.Last.Z, 4, 16), 16); w.U((uint)Math.Min(a.Ambushes, 63), 6); w.U((uint)Math.Min(a.Rams, 63), 6); w.U((uint)a.Pings & 255, 8);
    }
    private int _coreTold = -1;
    private void CoreTells() { if (Story?.Reactor is not { } c) return; int now = c.Phase | Math.Min(c.Downs, 15) << 2 | (c.Melting ? 64 : 0) | (c.Dead ? 128 : 0); if (now == _coreTold) return; _coreTold = now; Say(Tale.Core, now); }
    private void TakeDeep(ref BitReader r, int tick)
    {
        if (Story?.Abyss == null || r.Bad || !r.Bool()) return; var q = (tick, (Hunting)Math.Min(r.U(2), 2), r.Bool(), Far(r.U(16), 4, 16), Far(r.U(16), 4, 16), (int)r.U(6), (int)r.U(6), (int)r.U(8)); if (r.Bad || tick <= _deepTick) return; _deepTick = tick; _deep = q; _deepNew = true;
    }
    private void AbyssFollow() { if (!_deepNew || Story?.Abyss is not { } a) return; _deepNew = false; a.Tell(_deep.mood, _deep.stunned, _deep.x, _deep.z, _deep.ambushes, _deep.rams, _deep.pings); }
}
