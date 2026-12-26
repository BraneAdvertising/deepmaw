using System;
using static Deepmaw.Core.Combat.Tuning;

namespace Deepmaw.Core.Combat;

/// <summary>Several computers on one: they take turns. One attacks, the others wait a step farther out and close the ring; after an attack, or when it takes too long, the next one comes. So whoever stands alone against two or three can read one attack at a time. (The web has no such rule: js/ai.js lets every rival come when it likes.)</summary>
public sealed partial class Brawl
{
    /// <summary>Longest turn in seconds, and the break before the next one comes.</summary>
    public const float TurnMost = 5, TurnBreak = 0.1f;
    readonly int[] turnOf = NoTurns(); readonly float[] turnAt = new float[64];
    static int[] NoTurns() { var a = new int[64]; Array.Fill(a, -1); return a; }

    bool Presses(Fighter q, Fighter v) => q != null && q != v && q.Computer && q.M.Alive && q.Foe == v.M.Id && q.Down <= 0 && !q.Parts.Headless && Near2(q.M, v.M) < Sq(5 * Reach(q.M.R, v.M.R));
    static float Near2(Monster a, Monster b) { float x = a.X - b.X, z = a.Z - b.Z; return x * x + z * z; }
    static float Sq(float x) => x * x;
    /// <summary>May this one attack its foe now? Alone always. What it has begun it may end; and one that its foe is itself fighting is never made to wait for a third.</summary>
    public bool MyTurn(Fighter a)
    {
        if (a.Foe < 0) return true; var v = f[a.Foe]; if (v == null || v.Computer && v.Foe == a.M.Id || Against(v.M.Id) < 2) return true; int k = v.M.Id & 63, h = turnOf[k], me = a.M.Id; bool held = h >= 0 && h < n && Presses(f[h], v);
        if (held && h != me && w.Time - turnAt[k] < TurnMost) return false; if (h == me && w.Time - turnAt[k] < TurnMost) return w.Time >= turnAt[k];
        /* the next one after the last, round the table */
        int next = -1; for (int i = 1; i <= n; i++) { int j = (Math.Max(h, 0) + i) % n; if (Presses(f[j], v)) { next = j; break; } }
        if (next < 0) next = me; bool alone = next == h; turnOf[k] = next; turnAt[k] = w.Time + (alone ? 0 : TurnBreak); return next == me && alone;
    }
    /// <summary>Whose turn it is against this one, or -1.</summary>
    public int TurnOf(Fighter v) => turnOf[v.M.Id & 63];
    /// <summary>It has had its attack: the next one, if there is one.</summary>
    internal void TurnOver(Fighter a) { if (a.Foe >= 0 && turnOf[a.Foe & 63] == a.M.Id) turnAt[a.Foe & 63] = MathF.Min(turnAt[a.Foe & 63], w.Time - TurnMost); }
    /// <summary>How many are on this one, and whether this rival only waits for its turn: for the words on the screen.</summary>
    public int Against(int id) { int c = 0; var v = this[id]; if (v != null) for (int i = 0; i < n; i++) if (Presses(f[i], v)) c++; return c; }
    public bool Waits(int id) { var a = this[id]; return a != null && a.Foe >= 0 && Against(a.Foe) > 1 && turnOf[a.Foe & 63] != id; }
}
