using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Joins flat rectangles that lie side by side and look the same into one: a wall is worked out room by room, but where nothing is torn one rectangle does. The shaders draw by place, so no pixel changes.</summary>
public sealed class Joiner
{
    readonly struct Key(int axis, bool plus, int plane, int face, int paint) : IEquatable<Key> { readonly int a = axis * 2 + (plus ? 1 : 0), p = plane, f = face, c = paint; public bool Equals(Key o) => a == o.a && p == o.p && f == o.f && c == o.c; public override int GetHashCode() => HashCode.Combine(a, p, f, c); }
    struct Rect { public float U0, V0, U1, V1; }
    readonly Dictionary<Key, (List<Rect> all, float plane, float paint, float face, int axis, bool plus)> groups = new(); readonly Stack<List<Rect>> spare = new(); int[] move = new int[4096]; int[] keep = new int[4096];

    /// <summary>In place.</summary>
    public void Run(RuinMesh m)
    {
        foreach (var g in groups.Values) { g.all.Clear(); spare.Push(g.all); } groups.Clear(); if (move.Length < m.Points) move = new int[m.Pos.Length / 3]; Array.Fill(move, -1, 0, m.Points); int ni = 0;
        for (int i = 0; i < m.Corners;)
        {
            int a = m.Index[i]; if (i + 6 <= m.Corners && Quad(m, i, a)) { i += 6; continue; } m.Index[ni++] = m.Index[i]; m.Index[ni++] = m.Index[i + 1]; m.Index[ni++] = m.Index[i + 2]; i += 3;
        }
        // points that are still used move up
        int np = 0; for (int i = 0; i < ni; i++) move[m.Index[i]] = 0; for (int p = 0; p < m.Points; p++) if (move[p] == 0) { move[p] = np; if (np != p) { Array.Copy(m.Pos, p * 3, m.Pos, np * 3, 3); Array.Copy(m.Nor, p * 3, m.Nor, np * 3, 3); Array.Copy(m.Data, p * 4, m.Data, np * 4, 4); } np++; }
        for (int i = 0; i < ni; i++) m.Index[i] = move[m.Index[i]]; m.Points = np; m.Corners = ni;
        foreach (var g in groups.Values)
        {
            Join(g.all, true); Join(g.all, false); foreach (var r in g.all)
            {
                int P(float u, float v) { float n = g.plus ? 1 : -1; return g.axis switch { 0 => m.Add(g.plane, v, u, n, 0, 0, (Face)(int)g.face, 0, 0, g.paint), 1 => m.Add(u, g.plane, v, 0, n, 0, (Face)(int)g.face, 0, 0, g.paint), _ => m.Add(u, v, g.plane, 0, 0, n, (Face)(int)g.face, 0, 0, g.paint) }; }
                int a = P(r.U0, r.V0), b = P(r.U1, r.V0), c = P(r.U1, r.V1), d = P(r.U0, r.V1); bool flip = g.axis == 2 ? g.plus : !g.plus; if (flip) { m.Tri(a, c, b); m.Tri(a, d, c); } else { m.Tri(a, b, c); m.Tri(a, c, d); }   // the engine wants the front clockwise
            }
        }
    }
    bool Quad(RuinMesh m, int i, int a)
    {
        int lo = a, hi = a; for (int k = 1; k < 6; k++) { lo = Math.Min(lo, m.Index[i + k]); hi = Math.Max(hi, m.Index[i + k]); } if (lo != a || hi != a + 3) return false; float f = m.Data[a * 4], paint = m.Data[a * 4 + 3]; if ((int)f is (int)Face.Kit or (int)Face.Slope or (int)Face.Steel) return false;
        float nx = m.Nor[a * 3], ny = m.Nor[a * 3 + 1], nz = m.Nor[a * 3 + 2]; int axis = MathF.Abs(nx) > 0.9999f ? 0 : MathF.Abs(ny) > 0.9999f ? 1 : MathF.Abs(nz) > 0.9999f ? 2 : -1; if (axis < 0) return false; float plane = m.Pos[a * 3 + axis], u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f; int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
        for (int k = a; k < a + 4; k++) { if (m.Data[k * 4 + 1] != 0 || m.Data[k * 4 + 2] != 0 || MathF.Abs(m.Pos[k * 3 + axis] - plane) > 1e-4f) return false; float u = m.Pos[k * 3 + ua], v = m.Pos[k * 3 + va]; u0 = MathF.Min(u0, u); u1 = MathF.Max(u1, u); v0 = MathF.Min(v0, v); v1 = MathF.Max(v1, v); }
        for (int k = a; k < a + 4; k++) { float u = m.Pos[k * 3 + ua], v = m.Pos[k * 3 + va]; if (MathF.Min(u - u0, u1 - u) > 1e-4f || MathF.Min(v - v0, v1 - v) > 1e-4f) return false; } if (u1 - u0 < 1e-4f || v1 - v0 < 1e-4f) return true;
        bool plus = nx + ny + nz > 0; var key = new Key(axis, plus, (int)MathF.Round(plane * 1000), (int)f, (int)MathF.Round(paint * 4096)); if (!groups.TryGetValue(key, out var g)) groups[key] = g = (spare.Count > 0 ? spare.Pop() : new List<Rect>(), plane, paint, f, axis, plus); g.all.Add(new Rect { U0 = u0, V0 = v0, U1 = u1, V1 = v1 }); return true;
    }
    static void Join(List<Rect> l, bool along)
    {
        if (l.Count < 2) return; if (along) l.Sort((a, b) => { int c = a.V0.CompareTo(b.V0); if (c == 0) c = a.V1.CompareTo(b.V1); return c != 0 ? c : a.U0.CompareTo(b.U0); }); else l.Sort((a, b) => { int c = a.U0.CompareTo(b.U0); if (c == 0) c = a.U1.CompareTo(b.U1); return c != 0 ? c : a.V0.CompareTo(b.V0); });
        int n = 0; for (int i = 1; i < l.Count; i++) { var p = l[n]; var q = l[i]; if (along && p.V0 == q.V0 && p.V1 == q.V1 && MathF.Abs(p.U1 - q.U0) < 1e-4f) { p.U1 = q.U1; l[n] = p; } else if (!along && p.U0 == q.U0 && p.U1 == q.U1 && MathF.Abs(p.V1 - q.V0) < 1e-4f) { p.V1 = q.V1; l[n] = p; } else l[++n] = q; } l.RemoveRange(n + 1, l.Count - n - 1);
    }
}
