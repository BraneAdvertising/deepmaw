using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>What a group of parts can do when its thing is told to move.</summary>
public enum Limb : byte { /* everything hangs on it */ Trunk, /* stands on the ground */ Leg, /* hangs at the side */ Arm, /* a rail between legs: goes with all of them */ Rail, /* sits on top */ Head, /* door, lid, wing, fin: claps */ Flap }

/// <summary>A thing that does not live, taken apart into what it could move: legs that it stands on, arms at its sides, a head on top, lids and doors. Out of places, sizes and jobs alone (Jobs.cs), never out of the name of the thing; most recipes hang all parts on the first one, so the tree of parts does not tell.</summary>
public sealed class Limbs
{
    /// <param name="At">where it turns, at rest</param> <param name="End">the far end: of a leg its sole</param> <param name="Axis">of a flap: about what it opens</param> <param name="Side">1 where x is above 0</param>
    public readonly record struct One(Limb Kind, int[] Parts, V At, V End, V Axis, float Side, float Off, bool Fore);
    public readonly List<One> All = new(); public readonly int[] Of; /* for every part its limb, -1: the trunk */ public int Legs { get; private set; } /* of a rail: the legs */ public readonly Dictionary<int, int[]> Joins = new();
    readonly struct Box { public readonly V Lo, Hi; public Box(V lo, V hi) { Lo = lo; Hi = hi; } public V Mid => (Lo + Hi) * 0.5f; public V Size => Hi - Lo; public float Gap(in Box b) { float x = MathF.Max(0, MathF.Max(Lo.X - b.Hi.X, b.Lo.X - Hi.X)), y = MathF.Max(0, MathF.Max(Lo.Y - b.Hi.Y, b.Lo.Y - Hi.Y)), z = MathF.Max(0, MathF.Max(Lo.Z - b.Hi.Z, b.Lo.Z - Hi.Z)); return MathF.Sqrt(x * x + y * y + z * z); } public Box With(in Box b) => new(V.Least(Lo, b.Lo), V.Most(Hi, b.Hi)); }
    static Box Round(Part p) { V c = p.Pose.Place(p.Middle), h = p.Half, r = p.Pose.Right, u = p.Pose.Up, a = p.Pose.Ahead; V e = new(MathF.Abs(r.X) * h.X + MathF.Abs(u.X) * h.Y + MathF.Abs(a.X) * h.Z, MathF.Abs(r.Y) * h.X + MathF.Abs(u.Y) * h.Y + MathF.Abs(a.Y) * h.Z, MathF.Abs(r.Z) * h.X + MathF.Abs(u.Z) * h.Y + MathF.Abs(a.Z) * h.Z); return new(c - e, c + e); }
    public Limbs(Thing t)
    {
        var p = t.Parts; int n = p.Count; Of = new int[n]; Array.Fill(Of, -1); if (n < 2) return; var b = new Box[n]; Box all = Round(p[0]); for (int i = 0; i < n; i++) { b[i] = Round(p[i]); all = all.With(b[i]); } V size = all.Size; float tall = MathF.Max(1e-4f, size.Y), wide = MathF.Max(1e-4f, MathF.Max(size.X, size.Z)), touch = 0.012f * size.Length;
        // the trunk: the bulkiest part that does not close
        int core = 0; float most = -1; for (int i = 0; i < n; i++) { V s = b[i].Size; float a = (s.X + 0.02f * wide) * (s.Y + 0.02f * tall) * (s.Z + 0.02f * wide); if ((p[i].Jobs & (Job.Closes | Job.Flies)) != 0) a *= 0.2f; if (a > most) { most = a; core = i; } }
        bool Slim(in Box q) => q.Size.X < 0.6f * size.X && q.Size.X * q.Size.Z < 0.26f * size.X * size.Z;
        // legs: columns that begin at the ground and go up until something broader lies on them
        var legs = new List<(List<int> Parts, Box Box)>(); for (int i = 0; i < n; i++) if (i != core && Of[i] < 0 && b[i].Lo.Y < all.Lo.Y + 0.03f * tall && Slim(b[i]) && (p[i].Jobs & Job.Rolls) == 0 && b[i].Size.Y > 0.02f * tall)
            {
                var list = new List<int> { i }; Box q = b[i]; Of[i] = -2; float gx = 0.35f * q.Size.X + touch, gz = 0.35f * q.Size.Z + touch; for (bool more = true; more;) { more = false; for (int k = 0; k < n; k++) if (Of[k] == -1 && k != core && b[k].Lo.X > q.Lo.X - gx && b[k].Hi.X < q.Hi.X + gx && b[k].Lo.Z > q.Lo.Z - gz && b[k].Hi.Z < q.Hi.Z + gz && b[k].Lo.Y < q.Hi.Y + touch && b[k].Hi.Y < all.Lo.Y + 0.72f * tall) { Of[k] = -2; list.Add(k); q = q.With(b[k]); more = true; } } legs.Add((list, q));
            }
        for (int i = legs.Count - 1; i >= 0; i--) if (legs[i].Box.Hi.Y - all.Lo.Y < 0.09f * tall || legs[i].Box.Gap(b[core]) < touch && MathF.Min(legs[i].Box.Hi.Y, b[core].Hi.Y) - MathF.Max(legs[i].Box.Lo.Y, b[core].Lo.Y) > 0.55f * legs[i].Box.Size.Y) { foreach (int k in legs[i].Parts) Of[k] = -1; legs.RemoveAt(i); } /* a knob to stand on is no leg, nor a strap round a chest */
        for (int i = legs.Count - 1; i > 0; i--) for (int k = 0; k < i; k++) if (legs[i].Box.Gap(legs[k].Box) <= 0) { var (l, q) = legs[k]; l.AddRange(legs[i].Parts); legs[k] = (l, q.With(legs[i].Box)); legs.RemoveAt(i); break; }
        if (legs.Count is < 2 or > 12) { foreach (var (l, _) in legs) foreach (int k in l) Of[k] = -1; legs.Clear(); } float midZ = 0; foreach (var (_, q) in legs) midZ += q.Mid.Z / legs.Count;
        foreach (var (l, q) in legs) { V m = q.Mid; float side = m.X >= all.Mid.X ? 1 : -1; bool fore = m.Z > midZ + 0.05f * wide; foreach (int k in l) Of[k] = All.Count; All.Add(new(Limb.Leg, l.ToArray(), m with { Y = q.Hi.Y }, m with { Y = q.Lo.Y }, V.Right, side, (side > 0 ? 0 : 0.5f) + (fore ? 0.5f : 0), fore)); } Legs = legs.Count;
        // rails between the legs
        if (legs.Count > 0) for (int i = 0; i < n; i++) if (i != core && Of[i] == -1 && b[i].Gap(b[core]) > touch && b[i].Hi.Y < b[core].Lo.Y) { var on = new List<int>(); for (int k = 0; k < Legs; k++) foreach (int j in All[k].Parts) if (b[i].Gap(b[j]) < touch) { on.Add(k); break; } if (on.Count == 0) for (int k = 0; k < All.Count; k++) if (All[k].Kind == Limb.Rail && b[i].Gap(b[All[k].Parts[0]]) < touch) foreach (int j in Joins[k]) if (!on.Contains(j)) on.Add(j); if (on.Count == 0) continue; Of[i] = All.Count; /* its two ends: legs on the one, legs on the other */ V long_ = b[i].Size.X > b[i].Size.Z ? new V(b[i].Size.X * 0.5f, 0, 0) : new V(0, 0, b[i].Size.Z * 0.5f), one = b[i].Mid - long_, other = b[i].Mid + long_; on.Sort((x, y) => V.Dot(All[x].At, long_).CompareTo(V.Dot(All[y].At, long_))); Joins[All.Count] = on.ToArray(); All.Add(new(Limb.Rail, new[] { i }, one, other, V.Right, 0, 0, false)); }
        // doors, lids, wings
        for (int i = 0; i < n; i++) if (i != core && Of[i] < 0 && ((p[i].Jobs & (Job.Closes | Job.Flies)) != 0 || p[i].Joint.Kind == Hold.Hinge) && (p[i].Jobs & Job.Rolls) == 0)
            {
                V h = p[i].Half; if (p[i].Joint.Kind == Hold.Slide || h.Length < 0.05f * size.Length) continue; V at, axis; Box q = b[i]; if (p[i].Joint.Kind == Hold.Hinge) { at = p[i].Joint.At; axis = p[i].Joint.Axis.Unit; }
                else
                {   // it turns about that edge of the sheet which lies nearest to the middle of the trunk
                    var o = p[i].Pose; V c = o.Place(p[i].Middle); int thin = h.X < h.Y ? h.X < h.Z ? 0 : 2 : h.Y < h.Z ? 1 : 2; V A(int k) => k == 0 ? o.Right : k == 1 ? o.Up : o.Ahead; float H(int k) => k == 0 ? h.X : k == 1 ? h.Y : h.Z; int e = (thin + 1) % 3, f = (thin + 2) % 3; at = c; axis = V.Right; float near = 1e9f; foreach (var (a, d) in new[] { (e, f), (f, e) }) for (int s = -1; s <= 1; s += 2) { V m = c + A(a) * (s * H(a)), w = m - b[core].Mid; float far = MathF.Abs(w.X) / size.X + MathF.Abs(w.Z) / size.Z + (w.Y > 0 ? w.Y / size.Y : 0) - 0.1f * H(d) / wide; if (far < near) { near = far; at = m; axis = A(d); } }
                }
                V out_ = q.Mid - at; V way = V.Cross(axis, out_); if (V.Dot(way, q.Mid - b[core].Mid + new V(0, 0.2f * tall, 0)) < 0) axis = -axis; Of[i] = All.Count; All.Add(new(Limb.Flap, new[] { i }, at, at + out_ * 2, axis, q.Mid.X >= all.Mid.X ? 1 : -1, 0, false));
            }
        // what is left falls apart into lumps that touch each other without the trunk
        var lump = new int[n]; var lumps = new List<List<int>>(); for (int i = 0; i < n; i++) { if (i == core || Of[i] != -1 || lump[i] != 0) continue; var l = new List<int> { i }; lumps.Add(l); lump[i] = lumps.Count; for (int k = 0; k < l.Count; k++) for (int j = 0; j < n; j++) if (j != core && Of[j] == -1 && lump[j] == 0 && b[l[k]].Gap(b[j]) < 0.4f * touch) { lump[j] = lumps.Count; l.Add(j); } }
        Box body = b[core]; foreach (var l in lumps)
        {
            Box q = b[l[0]]; foreach (int k in l) q = q.With(b[k]); V m = q.Mid - body.Mid, s = q.Size; if (s.Length < 0.09f * size.Length) continue; int flat = l[0]; foreach (int k in l) if (b[k].Size.X * b[k].Size.Z > b[flat].Size.X * b[flat].Size.Z) flat = k; bool above = b[flat].Mid.Y > body.Hi.Y && q.Lo.Y > body.Lo.Y + 0.72f * body.Size.Y && q.Hi.Y - body.Hi.Y > MathF.Max(0.02f * tall, 0.45f * s.Y) /* most of it stands over the trunk: the sound board of a piano lies in it */ && MathF.Abs(m.X) < 0.25f * size.X; bool beside = MathF.Abs(m.X) > 0.36f * body.Size.X && (q.Lo.X > body.Mid.X || q.Hi.X < body.Mid.X) && s.Y > 0.12f * tall && s.X < 0.5f * size.X && MathF.Max(q.Hi.X - body.Hi.X, body.Lo.X - q.Lo.X) > 0.4f * s.X;
            if (above) { foreach (int k in l) Of[k] = All.Count; All.Add(new(Limb.Head, l.ToArray(), new V(q.Mid.X, MathF.Max(q.Lo.Y, MathF.Min(q.Hi.Y, body.Hi.Y)), q.Mid.Z), new V(q.Mid.X, q.Hi.Y, q.Mid.Z), V.Right, 0, 0, false)); }
            else if (beside) { float side = MathF.Sign(m.X); V at = new(side > 0 ? MathF.Max(q.Lo.X, body.Hi.X - 0.1f * body.Size.X) : MathF.Min(q.Hi.X, body.Lo.X + 0.1f * body.Size.X), q.Hi.Y - 0.12f * s.Y, q.Mid.Z); bool high = q.Mid.Y > at.Y; foreach (int k in l) Of[k] = All.Count; All.Add(new(Limb.Arm, l.ToArray(), at, new V(q.Mid.X, high ? q.Hi.Y : q.Lo.Y, q.Mid.Z), V.Ahead, side, 0, false)); }
        }
        foreach (var kind in new[] { Limb.Arm, Limb.Head }) { int count = 0, best = -1; float large = -1; for (int i = 0; i < All.Count; i++) if (All[i].Kind == kind) { count++; if (All[i].Parts.Length > large) { large = All[i].Parts.Length; best = i; } } if (count <= (kind == Limb.Arm ? 4 : 1)) continue; /* the windows of a house are no arms */ for (int i = All.Count - 1; i >= 0; i--) if (All[i].Kind == kind && (kind == Limb.Arm || i != best)) { All.RemoveAt(i); for (int k = 0; k < n; k++) if (Of[k] == i) Of[k] = -1; else if (Of[k] > i) Of[k]--; } }
        // small parts go with whatever they sit on: a handle with its door, eyes with the head
        for (int i = 0; i < n; i++) if (Of[i] == -1 && i != core) { float near = MathF.Max(touch, b[i].Gap(body)); for (int k = 0; k < n; k++) if (k != i && Of[k] == -1 && b[k].Size.Length > b[i].Size.Length) near = MathF.Min(near, b[i].Gap(b[k])); if (near <= 0) continue; /* it lies on the trunk */ float least = near; int who = -1; for (int k = 0; k < n; k++) if (Of[k] >= 0 && All[Of[k]].Kind is not (Limb.Leg or Limb.Rail)) { float g = b[i].Gap(b[k]); if (g < least - 1e-5f || g <= 0 && b[i].Size.Length < 0.8f * b[k].Size.Length && b[i].Gap(body) > 0) { least = g; who = Of[k]; } } if (who >= 0) Of[i] = who; }
        for (int i = 0; i < All.Count; i++) { int c = 0; foreach (int o in Of) if (o == i) c++; if (c != All[i].Parts.Length) { var l = new int[c]; c = 0; for (int k = 0; k < n; k++) if (Of[k] == i) l[c++] = k; All[i] = All[i] with { Parts = l }; } } for (int i = 0; i < n; i++) if (Of[i] == -2) Of[i] = -1;
    }
}
