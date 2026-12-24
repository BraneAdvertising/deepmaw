#nullable enable
using System;

namespace Deepmaw.Net;

/// <summary>All monsters at one tick, as one side holds them.</summary>
public sealed class Frame
{
    public int Tick = -1;
    public uint Present;                                   // bit i: actor i exists
    public readonly ActorState[] A = new ActorState[NetConst.MaxActors];
    public void CopyFrom(Frame o) { Tick = o.Tick; Present = o.Present; Array.Copy(o.A, A, A.Length); }
    public void Clear() { Tick = -1; Present = 0; Array.Clear(A); }
}

/// <summary>
/// Writes a frame as the difference to one the receiver is known to have. Places are guessed from the old speed first, so a monster that walks straight on costs a few bits.
/// If all of it does not fit, the rest keeps its old state on both sides and comes first next time.
/// </summary>
public static class Snapshot
{
    private static int Guess(in ActorState b, int field, int ticks) => field < 3 ? b[field] + (int)((long)b[field + 3] * ticks / NetConst.Rate) : b[field];

    /// <summary>held: becomes what the receiver will have after reading. first: with which actor to begin</summary>
    public static void Write(ref BitWriter w, Frame now, Frame? basis, Frame held, int first, int maxBits, out int cut)
    {
        cut = -1; uint bp = basis?.Present ?? 0; int dt = basis == null ? 0 : now.Tick - basis.Tick; uint had = bp & now.Present;
        if (basis != null) held.CopyFrom(basis); else held.Clear();
        held.Tick = now.Tick; held.Present = had;
        w.U(now.Present, NetConst.MaxActors);
        for (int k = 0; k < NetConst.MaxActors; k++)
        {
            int i = (first + k) % NetConst.MaxActors; uint bit = 1u << i; if ((now.Present & bit) == 0) continue;
            ref ActorState n = ref now.A[i]; bool old = (bp & bit) != 0; ActorState b = old ? basis!.A[i] : default; ulong mask = 0; int bits = 1 + 5 + ActorState.Groups;
            for (int f = 0; f < ActorState.Fields; f++) { int d = n[f] - Guess(b, f, dt); if (d != 0) { mask |= 1ul << f; bits += Cost(d); } }
            for (int q = 0; q < ActorState.Groups; q++) if ((mask >> 8 * q & 255) != 0) bits += 8;
            if (old && mask == 0) { Advance(ref held.A[i], dt); continue; }
            if (w.Bits + bits + 1 > maxBits) { if (cut < 0) cut = i; continue; }
            w.Bool(true); w.U((uint)i, 5); for (int q = 0; q < ActorState.Groups; q++) { uint g = (uint)(mask >> 8 * q & 255); w.Bool(g != 0); if (g != 0) w.U(g, 8); }
            for (int f = 0; f < ActorState.Fields; f++) if ((mask >> f & 1) != 0) w.Var(n[f] - Guess(b, f, dt));
            held.A[i] = n; held.Present |= bit;
        }
        w.Bool(false);
        // what was cut keeps the receiver's old state, moved on by the same guess
        if (cut >= 0) for (int i = 0; i < NetConst.MaxActors; i++) { uint bit = 1u << i; if ((had & bit) != 0 && !Same(held.A[i], now.A[i]) && Same(held.A[i], basis!.A[i])) Advance(ref held.A[i], dt); }
    }

    public static bool Read(ref BitReader r, Frame? basis, Frame into, int tick)
    {
        uint present = r.U(NetConst.MaxActors), bp = basis?.Present ?? 0; int dt = basis == null ? 0 : tick - basis.Tick;
        if (basis != null) into.CopyFrom(basis); else into.Clear();
        into.Tick = tick; into.Present = present & bp; uint got = 0;
        while (r.Bool())
        {
            int i = (int)r.U(5); uint bit = 1u << i; ulong mask = 0; for (int q = 0; q < ActorState.Groups; q++) if (r.Bool()) mask |= (ulong)r.U(8) << 8 * q; if (r.Bad || (present & bit) == 0 || (got & bit) != 0) return false; got |= bit;
            ActorState b = (bp & bit) != 0 ? basis!.A[i] : default, n = default;
            for (int f = 0; f < ActorState.Fields; f++) n[f] = unchecked(Guess(b, f, dt) + ((mask >> f & 1) != 0 ? r.Var() : 0));
            into.A[i] = n; into.Present |= bit;
        }
        for (int i = 0; i < NetConst.MaxActors; i++) if ((into.Present & ~got & (1u << i)) != 0) Advance(ref into.A[i], dt);
        return !r.Bad;
    }

    private static void Advance(ref ActorState a, int dt) { ActorState b = a; a.X = Guess(b, 0, dt); a.Y = Guess(b, 1, dt); a.Z = Guess(b, 2, dt); }
    private static bool Same(in ActorState a, in ActorState b) { for (int f = 0; f < ActorState.Fields; f++) if (a[f] != b[f]) return false; return true; }
    private static int Cost(int d) { uint z = (uint)((d << 1) ^ (d >> 31)); int n = 5; while ((z >>= 4) != 0) n += 5; return n; }
}
