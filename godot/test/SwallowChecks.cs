using System; using System.Linq; using System.Threading.Tasks; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>DEEPMAW swallows one that lies beaten (core/Body/Mover.Swallow.cs): it hangs from the jaws, goes in head first, does not stick through the head that eats it, and is gone at the end.</summary>
public static class SwallowChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>The skin of the prey as it is drawn while it goes down.</summary>
    static Vector3[] Drawn(Skin s, Mover m)
    {
        var P = m.Pose; int n = P.P.Length; var at = new Vector3[n]; var size = new float[n]; for (int i = 0; i < n; i++) { int p = s.Rig.Parent[i]; float k = m.Shrunk?[i] ?? 1; if (p < 0) { at[i] = P.P[i]; size[i] = k; } else { at[i] = at[p] + (P.P[i] - P.P[p]) * size[p]; size[i] = size[p] * k; } }
        var o = new Vector3[s.Rest.Length]; for (int i = 0; i < o.Length; i++) { var (a, b, w) = s.Two(i); Vector3 V(int j) => at[j] + Vector3.Transform(s.Rest[i] - s.Rig.At[j], P.Q[j]) * size[j]; var v = w * V(a) + (1 - w) * V(b); o[i] = m.Carried > 0 ? m.CarryAt + Vector3.Transform(v * m.Scale, m.CarryTurn) : m.ToWorld(v); } return o;
    }
    public static (float through, float mean, float off, float left, bool headFirst, float jump, float at) Of(Species prey, float q, bool finish, float r = 8)
    {
        var w = new World(5); var b = new Brawl(); w.Systems.Add(b); float rv = r * q; var A = w.Add(new Monster(Species.Deepmaw, 0, 0, r) { IsPlayer = true }); var V = w.Add(new Monster(prey, 0, 0.86f * Tuning.Reach(r, rv), rv, MathF.PI)); b.Enter(A, Skill.Of(Level.Normal), false); b.Enter(V, Skill.Of(Level.Normal), false); Skin sa = Skin.Of(A.Species, r), sv = Skin.Of(prey, rv); Mover ma = new(sa.Rig, A.Species, 1), mv = new(sv.Rig, prey, 2); var g = new Flat(); float at = 0, through = 0, mean = 0, off = 0, left = 9, jump = 0; int n = 0; bool head = false; Vector3 was = default; float full = 0;
        for (int i = 0; i < 60 * 6; i++)
        {
            A.In = default; V.In = default; if (finish && i < 60) { b[1].Down = 4; b[1].FallTime = 0.5f; } foreach (var m in w.Monsters) { m.Air = false; m.Depth = 0; } w.Step(); w.Events.Clear(); if (i == 60) b.Seize(0, 1); A.Y = A.PrevY = Island.Plate; if (i < 60) V.Y = V.PrevY = Island.Plate; bool eats = b[0].Attack == Attack.Seize && b[0].Phase == Phase.Hold; float u = b[0].PhaseU; if (i > 62 && !eats || eats && b[0].T >= b[0].Hold) break;
            ma.Bites(mv, A, b[0], b[1]); ma.Update(A, g, A.X, A.Y, A.Z, A.Yaw, A.R, World.Dt, b[0]); mv.Bitten(b[1].Holder >= 0 ? ma : null, b[1], b[0]); mv.Update(V, g, V.X, V.Y, V.Z, V.Yaw, V.R, World.Dt, b[1]); if (!eats || i % 9 != 0) continue; var pv = Drawn(sv, mv); var pa = sa.Pose(ma); Vector3 lo = new(1e9f), hi = new(-1e9f), mid = default; foreach (var p in pv) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); mid += p / pv.Length; } float size = (hi - lo).Length() / r; if (i <= 72) full = size; left = size / full; if (u > 0.15f && was != default) jump = MathF.Max(jump, (mid - was).Length() / r / 9); was = mid;
            if (u is > 0.2f and < 0.9f) { var mouth = u > 0.5f ? ma.Gullet : ma.MouthAt; int best = 0; for (int k = 0; k < pv.Length; k++) if ((pv[k] - mouth).LengthSquared() < (pv[best] - mouth).LengthSquared()) best = k; if (u is < 0.4f or > 0.56f and < 0.85f && left > 0.12f /* less than that is down the throat and not to be seen */) off = MathF.Max(off, (pv[best] - mouth).Length() / r); /* in between it flies */ if (u is > 0.5f and < 0.6f) { bool Head(int bone) { for (; bone >= 0; bone = sv.Rig.Parent[bone]) if (bone == sv.Rig.Neck2) return true; return false; } var hd = pv.Where((_, k) => Head(sv.Main[k])).Aggregate(default(Vector3), (s, p) => s + p) / Math.Max(1, sv.Main.Count(Head)); head |= (hd - mouth).Length() < (mid - mouth).Length(); }
                /* what of the prey stands in the skull or the neck of the eater, farther than a tooth from the mouth */ float deep = 0; for (int k = 0; k < pv.Length; k += 11) { if (!sv.Counts[k] || (pv[k] - mouth).Length() < 0.3f * r || (pv[k] - mouth).Length() > 2 * r) continue; if (sa.Winding(pa, pv[k]) > 0.5f) deep = MathF.Max(deep, sa.Far(pa, pv[k]) / r); } if (deep > through) at = u; through = MathF.Max(through, deep); mean += deep; n++; }
        }
        return (through, mean / MathF.Max(1, n), off, left, head, jump, at);
    }
    public static void Run()
    {
        var list = new[] { (Species.Skritch, 0.6f, true), (Species.Gormaul, 0.9f, true), (Species.Ferrox, 0.9f, true), (Species.Deepmaw, 1.1f, true), (Species.Ferrox, 0.5f, false) }; var got = list.Select(_ => default((float through, float mean, float off, float left, bool headFirst, float jump, float at))).ToArray(); Parallel.For(0, list.Length, k => got[k] = Of(list[k].Item1, list[k].Item2, list[k].Item3)); for (int k = 0; k < list.Length; k++) { var (p, q, _) = list[k]; var x = got[k]; T.Check($"swallowing {p} x{q}: held by the jaws, head first, not through the head, gone at the end", x.mean < 0.12f && x.through < 0.3f && x.headFirst && x.left < 0.12f && x.off < 0.45f, $"through {x.mean:F2} R, at worst {x.through:F2} at {x.at:F2}; farthest from the mouth {x.off:F2}; head first {x.headFirst}; left at the end {x.left:P0}; quickest {x.jump:F2} R a step"); }
    }
}
