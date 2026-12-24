#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using Deepmaw.Core;
using Deepmaw.Core.Combat;

namespace Deepmaw.Net;

/// <summary>For tests: when everything in a fight began and ended, in steps of the match, as this PC showed it. Two PCs' books must be the same.</summary>
public sealed class FightBook
{
    public static readonly string[] Names = { "down", "held", "thrown", "shoving", "sweep", "ray", "bite" };
    public static bool Is(Fighter f, int k) => f.M.Alive && k switch { 0 => f.Down > 0, 1 => f.Holder >= 0, 2 => f.Flying, 3 => f.Lock >= 0, 4 => f.SweepT >= 0, 5 => f.RayTime > 0, _ => f.Attack != Attack.None };
    /// <summary>tick: of the first picture that shows it; before: of the picture before that, which did not. It is right when the step it happened in lies between.</summary>
    public readonly List<(int who, int what, bool on, int tick, int before)> L = new(); private int _last = -1; private readonly bool[,] _was = new bool[NetConst.MaxActors, 7];
    /// <summary>skip: the own monster of a guest; its swings are shown ahead of the match, on purpose</summary>
    public void Look(WorldSim s, int tick, int skip = -1) { for (int i = 0; i < Math.Min(NetConst.MaxActors, s.World.Monsters.Count); i++) { Fighter f = s.Brawl[i]; if (f == null) continue; for (int k = 0; k < 7; k++) { if (i == skip && k >= 4) continue; bool b = Is(f, k); if (b != _was[i, k]) { _was[i, k] = b; L.Add((i, k, b, tick, _last)); } } } _last = tick; }
    /// <summary>steps between what happened at step t and an entry of the book</summary>
    public static int Off((int who, int what, bool on, int tick, int before) e, int t) => t > e.tick ? t - e.tick : t <= e.before ? e.before + 1 - t : 0;
    public string Json() { var b = new StringBuilder("["); foreach (var (a, k, on, t, t0) in L) b.Append(b.Length > 1 ? "," : "").Append('[').Append(a).Append(',').Append(k).Append(',').Append(on ? 1 : 0).Append(',').Append(t).Append(',').Append(t0).Append(']'); return b.Append(']').ToString(); }
}

/// <summary>goes for the nearest, bites, taps when held, uses its powers now and then; sees only what its own PC shows</summary>
public sealed class Sparrer
{
    readonly Random r; float side = 1; int ray, tap; public Sparrer(int seed) { r = new Random(seed); }
    public Command Think(World w, WorldSim s, int me)
    {
        var c = new Command(); if (me < 0 || me >= w.Monsters.Count || s.Brawl[me] == null) return c; Monster m = w.Monsters[me], foe = null!; float best = 1e9f; if (!m.Alive) return c; foreach (Monster o in w.Monsters) { if (o == m || !o.Alive) continue; float q = (o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z); if (q < best) { best = q; foe = o; } } if (foe == null) return c;
        Fighter f = s.Brawl[me]; float d = MathF.Sqrt(best) + 0.01f, x = (foe.X - m.X) / d, z = (foe.Z - m.Z) / d; if (r.Next(200) == 0) side = -side; c.AimYaw = MathF.Atan2(x, z); float reach = 1.7f * m.R + 0.7f * foe.R; if (f.Holder >= 0 || f.Lock >= 0) { c.Bite = ++tap % 8 < 2; return c; }
        bool near = d < 0.95f * reach; c.MoveX = x * (near ? 0.2f : 1) + z * side * 0.5f; c.MoveZ = z * (near ? 0.2f : 1) - x * side * 0.5f; c.Run = d > 3 * reach; if (near && r.Next(25) == 0) c.Bite = true; if (d < reach && r.Next(150) == 0) c.Sweep = true; if (d > reach && r.Next(200) == 0) c.Dash = true; if (d < 3 * reach && r.Next(400) == 0) c.Stomp = true; if (d > reach && ray <= 0 && r.Next(200) == 0) ray = 70; if (ray-- > 0) { c.Breath = true; c.MoveX = c.MoveZ = 0; } c.Guard = r.Next(400) == 0; return c;
    }
}
