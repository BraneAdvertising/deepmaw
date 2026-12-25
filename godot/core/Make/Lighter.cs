using System;
using System.Collections.Generic;

namespace Making;

/// <summary>
/// Takes triangles away where nobody misses them. Points are drawn together along edges, the cheapest first; the cost is the distance from the planes that met there (quadrics: Garland and Heckbert, "Surface Simplification Using Quadric Error Metrics", 1997; written anew).
/// A point only ever moves onto a neighbour, so every place, normal, colour and print that is left was there before; hard edges, borders and the lines between two colours have planes of their own that hold them.
/// </summary>
public static class Lighter
{
    struct Q
    {
        double a, b, c, d, e, f, g, h, i, j;   // the upper half of a 4 x 4 matrix
        public void Plane(double x, double y, double z, double w, double k) { a += k * x * x; b += k * x * y; c += k * x * z; d += k * x * w; e += k * y * y; f += k * y * z; g += k * y * w; h += k * z * z; i += k * z * w; j += k * w * w; }
        public void Add(in Q o) { a += o.a; b += o.b; c += o.c; d += o.d; e += o.e; f += o.f; g += o.g; h += o.h; i += o.i; j += o.j; }
        public readonly double At(V p) { double x = p.X, y = p.Y, z = p.Z; return a * x * x + 2 * b * x * y + 2 * c * x * z + 2 * d * x + e * y * y + 2 * f * y * z + 2 * g * y + h * z * z + 2 * i * z + j; }
    }
    /// <summary>The triangles from index `from` on, brought down to about `want`. Points nobody uses any more stay in the lists of the mesh until Swept.</summary>
    /// <param name="most">no plane may be left by more than this (metres), however many triangles stay</param>
    public static void Reduce(Mesh m, int from, int want, float most)
    {
        int tris = (m.Index.Count - from) / 3; if (tris <= want || tris < 24) return; var ix = m.Index; int least = int.MaxValue, high = 0; for (int i = from; i < ix.Count; i++) { least = Math.Min(least, ix[i]); high = Math.Max(high, ix[i]); } int n = high - least + 1;
        // points in one place are one corner of the body, whatever their normals
        var spot = new int[n]; var at = new List<V>(); var by = new Dictionary<V, int>(n); for (int i = 0; i < n; i++) { V p = m.At[least + i]; if (!by.TryGetValue(p, out int k)) { by[p] = k = at.Count; at.Add(p); } spot[i] = k; } int c = at.Count;
        var tri = new int[tris * 3]; for (int i = 0; i < tri.Length; i++) tri[i] = ix[from + i] - least; var gone = new bool[tris]; var q = new Q[c]; int S(int corner) => spot[tri[corner]];
        var count = new int[c + 1]; for (int i = 0; i < tri.Length; i++) count[S(i) + 1]++; for (int i = 0; i < c; i++) count[i + 1] += count[i]; var fill = (int[])count.Clone(); var list = new int[tri.Length]; for (int i = 0; i < tri.Length; i++) list[fill[S(i)]++] = i / 3; var of = new List<int>[c]; for (int i = 0; i < c; i++) { of[i] = new List<int>(count[i + 1] - count[i] + 4); for (int k = count[i]; k < count[i + 1]; k++) if (of[i].Count == 0 || of[i][^1] != list[k]) of[i].Add(list[k]); }
        var sides = new Dictionary<long, int>(tri.Length / 2); static long Key(int u, int v) => (long)u << 32 | (uint)v; for (int t = 0; t < tris; t++)
        {
            int a = S(3 * t), b = S(3 * t + 1), d = S(3 * t + 2); if (a == b || b == d || a == d) { gone[t] = true; continue; } V nn = V.Cross(at[b] - at[a], at[d] - at[a]); float l = nn.Length; if (l < 1e-14f) continue; nn *= 1 / l; double w = -V.Dot(nn, at[a]); foreach (int s in stackalloc int[] { a, b, d }) q[s].Plane(nn.X, nn.Y, nn.Z, w, l);
            for (int e = 0; e < 3; e++) { int x = 3 * t + e, y = 3 * t + (e + 1) % 3, u = S(x), v = S(y); if (!sides.Remove(Key(v, u), out int other)) { sides[Key(u, v)] = x; continue; } int ox = other, oy = other / 3 * 3 + (other % 3 + 1) % 3; if (Like(tri[x], tri[oy]) && Like(tri[y], tri[ox])) continue; Hold(u, v, nn, 1); Hold(u, v, nn, 1); }
        }
        foreach (var (key, x) in sides) { int t = x / 3, u = (int)(key >> 32), v = (int)key; if (!gone[t]) Hold(u, v, V.Cross(at[S(3 * t + 1)] - at[S(3 * t)], at[S(3 * t + 2)] - at[S(3 * t)]).Unit, 4); }
        void Hold(int u, int v, V face, double k) { V d = at[v] - at[u], o = V.Cross(d, face); float l = o.Length; if (l < 1e-12f) return; o *= 1 / l; double w = -V.Dot(o, at[u]), s = k * V.Dot(d, d); q[u].Plane(o.X, o.Y, o.Z, w, s); q[v].Plane(o.X, o.Y, o.Z, w, s); }
        bool Like(int a, int b) { a += least; b += least; return a == b || m.Colour[a] == m.Colour[b] && V.Dot(m.Normal[a], m.Normal[b]) > 0.85f && MathF.Abs(m.Print[a].U - m.Print[b].U) + MathF.Abs(m.Print[a].V - m.Print[b].V) < 1e-3f; }

        int left = 0; foreach (bool g in gone) if (!g) left++; var locked = new int[c]; var best = new (double Cost, int To)[c]; var dirty = new bool[c]; Array.Fill(dirty, true); var near = new List<int>(); var moved = new List<(int, int)>(); double limit = 0; float area = 0; for (int t = 0; t < tris; t++) if (!gone[t]) area += V.Cross(at[S(3 * t + 1)] - at[S(3 * t)], at[S(3 * t + 2)] - at[S(3 * t)]).Length; double mean = area / Math.Max(1, left), stop = (double)most * most * mean * 6;
        for (int round = 1; round < 60 && left > want; round++)
        {
            limit = limit == 0 ? stop * 1e-7 : limit * 2.2; bool last = limit > stop; if (last) limit = stop; int before = left; for (int a = 0; a < c && left > want; a++)
            {
                if (of[a].Count == 0 || locked[a] == round) continue; if (dirty[a]) { best[a] = Cheapest(a); dirty[a] = false; } var (cost, b) = best[a]; if (b < 0 || cost > limit || locked[b] == round) continue; if (!Fits(a, b, out bool ever)) { best[a] = (1e300, -1); if (ever) dirty[a] = false; continue; } Join(a, b, round);
            }
            if (last && left == before) break; if (last) limit = stop / 2.2; if (left == before) for (int a = 0; a < c; a++) if (best[a].To < 0) dirty[a] = false;
        }
        (double, int) Cheapest(int a) { double least = 1e300; int to = -1; foreach (int t in of[a]) { int e = S(3 * t) == a ? 0 : S(3 * t + 1) == a ? 1 : 2, b = S(3 * t + (e + 1) % 3); /* every neighbour comes next in one triangle */ Q s = q[a]; s.Add(q[b]); double k = Math.Max(0, s.At(at[b])) + 1e-9 * V.Dot(at[a] - at[b], at[a] - at[b]) * mean; if (k < least || k == least && b < to) { least = k; to = b; } } return (least, to); }
        // may a be drawn onto b? No face may turn over, no two sheets grow together, and every corner that comes along must find one like it at b
        bool Fits(int a, int b, out bool ever)
        {
            ever = true; int shared = 0; near.Clear(); foreach (int t in of[a]) { bool with = false; for (int e = 0; e < 3; e++) with |= S(3 * t + e) == b; if (with) shared++; else for (int e = 0; e < 3; e++) { int s = S(3 * t + e); if (s != a && !near.Contains(s)) near.Add(s); } } if (shared is 0 or > 2) return false;
            int common = 0; foreach (int t in of[b]) { bool with = false; for (int e = 0; e < 3; e++) with |= S(3 * t + e) == a; if (with) continue; for (int e = 0; e < 3; e++) { int s = S(3 * t + e); if (s != b && s != a && near.Contains(s)) { near.Remove(s); common++; } } } if (common > shared) return false;
            foreach (int t in of[a])
            {
                int x = S(3 * t), y = S(3 * t + 1), z = S(3 * t + 2); if (x == b || y == b || z == b) continue; V n0 = V.Cross(at[y] - at[x], at[z] - at[x]), n1 = V.Cross((y == a ? at[b] : at[y]) - (x == a ? at[b] : at[x]), (z == a ? at[b] : at[z]) - (x == a ? at[b] : at[x])); if (V.Dot(n0, n1) <= 0.25f * n0.Length * n1.Length || n1.Length < 1e-4f * n0.Length) return false; int corner = 3 * t + (x == a ? 0 : y == a ? 1 : 2); int like = Corner(b, tri[corner]); if (like < 0 || V.Dot(n1, m.Normal[like + least]) >= 0) return false; /* corners run with the clock: n1 looks inward */ int c1 = tri[3 * t + (corner + 1) % 3], c2 = tri[3 * t + (corner + 2) % 3]; if (V.Dot(n1, m.Normal[c1 + least]) >= 0 || V.Dot(n1, m.Normal[c2 + least]) >= 0) return false;
            }
            return true;
        }
        int Corner(int b, int own) { int who = -1; float good = 0.3f; foreach (int t in of[b]) for (int e = 0; e < 3; e++) if (S(3 * t + e) == b) { int p = tri[3 * t + e]; if (m.Colour[p + least] != m.Colour[own + least] || m.Print[p + least].U < 0 != m.Print[own + least].U < 0) continue; float k = V.Dot(m.Normal[p + least], m.Normal[own + least]); if (k > good) { good = k; who = p; } } return who; }
        void Join(int a, int b, int round)
        {
            near.Clear(); foreach (int t in of[a]) { if (gone[t]) continue; int x = S(3 * t), y = S(3 * t + 1), z = S(3 * t + 2); if (x == b || y == b || z == b) { gone[t] = true; left--; near.Add(x != a && x != b ? x : y != a && y != b ? y : z); } }
            moved.Clear(); foreach (int t in of[a]) if (!gone[t]) { int corner = 3 * t + (S(3 * t) == a ? 0 : S(3 * t + 1) == a ? 1 : 2); moved.Add((corner, Corner(b, tri[corner]))); } foreach (var (corner, p) in moved) { tri[corner] = p; of[b].Add(corner / 3); } of[a].Clear(); for (int k = of[b].Count - 1; k >= 0; k--) if (gone[of[b][k]]) of[b].RemoveAt(k); q[b].Add(q[a]);
            foreach (int t in of[b]) for (int e = 0; e < 3; e++) { int s = S(3 * t + e); locked[s] = round; dirty[s] = true; } foreach (int s in near) for (int k = of[s].Count - 1; k >= 0; k--) if (gone[of[s][k]]) of[s].RemoveAt(k);
        }
        ix.RemoveRange(from, ix.Count - from); for (int t = 0; t < tris; t++) if (!gone[t]) { ix.Add(tri[3 * t] + least); ix.Add(tri[3 * t + 1] + least); ix.Add(tri[3 * t + 2] + least); }
    }
}
