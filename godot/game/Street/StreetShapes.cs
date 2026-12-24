using System;
using System.Collections.Generic;
using Godot;
using Rng = Deepmaw.Core.Rng;

namespace Deepmaw;

/// <summary>The meshes of the street, made here until the city lane brings better ones: people, cars, vans, buses, and the crabs of the beach.</summary>
public static class StreetShapes
{
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>While a mesh is made: 0 fine, 1 for the middle distance, 2 for far away and for the shadow.</summary>
    [ThreadStatic] static int rough;
    // ---------------------------------------------------------------- rings of points joined to a smooth skin
    static void Tube(Mesher m, (Vector3 c, float rx, float rz)[] rings, int n, float a, float b, float c, bool cap = true)
    {
        if (rough > 0) { n = rough == 1 ? Math.Max(4, n / 2 + 1) : 3; if (rings.Length > 3) rings = rough == 1 ? new[] { rings[0], rings[rings.Length / 2], rings[^1] } : new[] { rings[rings.Length / 2], rings[^1] with { rx = rings[rings.Length / 2].rx, rz = rings[rings.Length / 2].rz } }; }
        int s = 0; for (int r = 0; r < rings.Length; r++) for (int i = 0; i < n; i++) { float t = i * Mathf.Tau / n; var dir = V(Mathf.Cos(t), 0, Mathf.Sin(t)); var q = rings[r]; float slope = 0; if (rings.Length > 1) { var p0 = rings[Math.Max(0, r - 1)]; var p1 = rings[Math.Min(rings.Length - 1, r + 1)]; slope = (p0.rx - p1.rx) / Mathf.Max(0.02f, p1.c.Y - p0.c.Y); } int k = m.Vert(q.c + V(dir.X * q.rx, 0, dir.Z * q.rz), V(dir.X, Mathf.Clamp(slope, -2, 2), dir.Z).Normalized(), a, b, c, 0); if (r + i == 0) s = k; }
        for (int r = 0; r + 1 < rings.Length; r++) for (int i = 0; i < n; i++) { int j = (i + 1) % n; m.Quad(s + r * n + i, s + r * n + j, s + (r + 1) * n + j, s + (r + 1) * n + i); }
        if (cap) { int t = s + (rings.Length - 1) * n; for (int i = 1; i + 1 < n; i++) m.Tri(t, t + i, t + i + 1); }
    }
    public static ArrayMesh Person(Material mat, int far = 0)
    {
        rough = far; var m = new Mesher(); try {
        foreach (int s in new[] { 1, -1 })
        {
            float leg = s > 0 ? 1 : 2, arm = s > 0 ? 3 : 4, x = 0.1f * s, ax = 0.23f * s;
            if (far < 2) Tube(m, new[] { (V(x, 0.02f, 0.05f), 0.05f, 0.13f), (V(x, 0.09f, 0.02f), 0.055f, 0.1f) }, 6, leg, 0.9f, 4); Tube(m, far == 2 ? new[] { (V(x, 0.02f, 0), 0.06f, 0.07f), (V(x, 0.92f, 0), 0.095f, 0.1f) } : new[] { (V(x, 0.08f, 0), 0.055f, 0.06f), (V(x, 0.48f, 0.01f), 0.07f, 0.075f), (V(x, 0.92f, 0), 0.095f, 0.1f) }, 6, leg, 0.9f, 1, false);
            if (far == 2) continue; if (far == 0) Tube(m, new[] { (V(ax * 1.12f, 0.78f, 0.03f), 0.035f, 0.045f), (V(ax * 1.1f, 0.88f, 0.02f), 0.035f, 0.038f) }, 5, arm, 1.4f, 2); Tube(m, new[] { (V(ax * 1.1f, 0.87f, 0.01f), 0.045f, 0.045f), (V(ax * 1.03f, 1.15f, 0), 0.05f, 0.055f), (V(ax, 1.42f, 0), 0.058f, 0.065f) }, 6, arm, 1.4f, 0);
        }
        if (far == 2) { Tube(m, new[] { (V(0, 0.86f, 0), 0.2f, 0.13f), (V(0, 1.48f, 0), 0.21f, 0.12f) }, 4, 0, 0, 0); Tube(m, new[] { (V(0, 1.48f, 0), 0.08f, 0.1f), (V(0, 1.8f, 0), 0.08f, 0.1f) }, 4, 0, 0, 3); return m.Done(mat); }
        Tube(m, new[] { (V(0, 0.86f, 0), 0.165f, 0.115f), (V(0, 1.02f, 0), 0.155f, 0.11f), (V(0, 1.3f, 0.01f), 0.19f, 0.125f), (V(0, 1.44f, 0), 0.17f, 0.095f), (V(0, 1.5f, 0), 0.07f, 0.06f) }, 8, 0, 0, 0);
        Tube(m, new[] { (V(0, 1.48f, 0.01f), 0.05f, 0.05f), (V(0, 1.56f, 0.02f), 0.06f, 0.07f), (V(0, 1.66f, 0.02f), 0.078f, 0.095f), (V(0, 1.75f, 0.01f), 0.06f, 0.075f) }, 8, 0, 0, 2); Tube(m, new[] { (V(0, 1.6f, -0.03f), 0.078f, 0.07f), (V(0, 1.7f, -0.012f), 0.088f, 0.1f), (V(0, 1.78f, -0.005f), 0.062f, 0.08f), (V(0, 1.81f, 0), 0.02f, 0.03f) }, 8, 0, 0, 3);
        return m.Done(mat); } finally { rough = 0; }
    }

    /// <summary>kind 0 a car, 1 a van, 2 a bus. Stations along the length: z, half width, sill, belt line, roof (roof = belt where there is no cabin).</summary>
    public static ArrayMesh Car(int kind, Material mat, int far = 0)
    {
        var m = new Mesher(); float[][] st = kind switch
        {
            0 => new[] { new[] { -2.2f, .72f, .42f, .78f, .78f }, new[] { -2.05f, .84f, .24f, .95f, .95f }, new[] { -1.55f, .89f, .2f, .98f, 1.0f }, new[] { -1.0f, .9f, .2f, .98f, 1.38f }, new[] { -.2f, .9f, .2f, .97f, 1.46f }, new[] { .4f, .9f, .2f, .95f, 1.38f }, new[] { 1.05f, .9f, .2f, .92f, .94f }, new[] { 1.75f, .87f, .22f, .82f, .82f }, new[] { 2.15f, .74f, .34f, .62f, .62f } },
            1 => new[] { new[] { -2.5f, .9f, .4f, 1.1f, 2.1f }, new[] { -2.4f, .97f, .3f, 1.15f, 2.2f }, new[] { -.4f, .98f, .28f, 1.15f, 2.24f }, new[] { .9f, .98f, .28f, 1.12f, 2.1f }, new[] { 1.7f, .97f, .28f, 1.08f, 1.16f }, new[] { 2.3f, .92f, .3f, .95f, .95f }, new[] { 2.5f, .82f, .42f, .74f, .74f } },
            _ => new[] { new[] { -6f, 1.18f, .45f, 1.25f, 2.85f }, new[] { -5.85f, 1.25f, .35f, 1.25f, 3f }, new[] { 5.7f, 1.25f, .35f, 1.25f, 3f }, new[] { 6f, 1.16f, .45f, 1.2f, 2.8f } }
        };
        int n = st.Length; const int P = 8; var pt = new Vector3[n, P]; for (int i = 0; i < n; i++) { float z = st[i][0], w = st[i][1], y0 = st[i][2], yb = st[i][3], yr = st[i][4], c = Mathf.Clamp((yr - yb) / 0.45f, 0, 1), wr = Mathf.Lerp(w * 0.8f, w * (kind == 0 ? 0.68f : 0.92f), c); pt[i, 0] = V(w * 0.93f, y0, z); pt[i, 1] = V(w, (y0 + yb) * 0.5f, z); pt[i, 2] = V(w * 0.97f, yb, z); pt[i, 3] = V(wr, yr, z); pt[i, 4] = V(-wr, yr, z); pt[i, 5] = V(-w * 0.97f, yb, z); pt[i, 6] = V(-w, (y0 + yb) * 0.5f, z); pt[i, 7] = V(-w * 0.93f, y0, z); }
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float part) { var nn = (c - a).Cross(b - a) + (d - a).Cross(c - a); nn = nn.Normalized(); if (nn == Vector3.Zero) return; int k = m.Vert(a, nn, part, 0, 0, 0); m.Vert(b, nn, part, 0, 0, 0); m.Vert(c, nn, part, 0, 0, 0); m.Vert(d, nn, part, 0, 0, 0); m.Quad(k, k + 1, k + 2, k + 3); }
        for (int i = 0; i + 1 < n; i++) for (int p = 0; p + 1 < P; p++)
        {
            bool cabin = Mathf.Max(st[i][4] - st[i][3], st[i + 1][4] - st[i + 1][3]) > 0.12f, sideGlass = cabin && (p == 2 || p == 4), pane = cabin && p == 3 && Mathf.Abs(st[i][4] - st[i + 1][4]) > 0.2f; float part = sideGlass && !(kind == 1 && st[i][0] < 0.5f) || pane ? 1 : 0;
            Face(pt[i + 1, p], pt[i + 1, p + 1], pt[i, p + 1], pt[i, p], part);
        }
        for (int e = 0; e < 2; e++) { int i = e == 0 ? 0 : n - 1; Vector3 A(int p) => pt[i, p]; if (e == 0) { Face(A(1), A(6), A(7), A(0), 3); Face(A(2), A(5), A(6), A(1), 0); Face(A(3), A(4), A(5), A(2), kind == 0 ? 0 : 1); } else { Face(A(6), A(1), A(0), A(7), 3); Face(A(5), A(2), A(1), A(6), 0); Face(A(4), A(3), A(2), A(5), kind == 2 ? 1 : 0); } }
        void Lamp(float x, float y, float z, float w, float h, float part) { float s = Mathf.Sign(z); Vector3 a = V(x - w, y - h, z), b = V(x - w, y + h, z), c = V(x + w, y + h, z), d = V(x + w, y - h, z); if (s > 0) Face(a, b, c, d, part); else Face(d, c, b, a, part); }
        float fz = st[n - 1][0], bz = st[0][0], ly = kind == 2 ? 0.8f : kind == 1 ? 0.7f : 0.58f; foreach (int s in new[] { 1, -1 }) { Lamp(s * st[n - 1][1] * 0.72f, ly, fz + 0.02f, 0.17f, 0.075f, 4); Lamp(s * st[0][1] * 0.78f, ly + 0.08f, bz - 0.02f, 0.14f, 0.09f, 5); }
        float wr0 = kind == 2 ? 0.48f : kind == 1 ? 0.36f : 0.32f; foreach (float z in kind == 2 ? new[] { -3.4f, 3.7f } : new[] { bz + 0.85f, fz - 0.82f }) foreach (int s in new[] { 1, -1 })
        {
            float x = st[n / 2][1] * 0.99f; int k = far == 0 ? 14 : far == 1 ? 8 : 5; for (int i = 0; i < k; i++) { float a0 = i * Mathf.Tau / k, a1 = (i + 1) * Mathf.Tau / k; Vector3 R(float a, float r, float o) => V(s * (x + o), wr0 + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r);
                void F2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float part) { if (s > 0) Face(a, b, c, d, part); else Face(d, c, b, a, part); }
                F2(R(a0, wr0, -0.2f), R(a0, wr0, 0.03f), R(a1, wr0, 0.03f), R(a1, wr0, -0.2f), 2); if (far == 2) { if (i > 0 && i + 1 < k) Face(R(0, wr0, 0.03f), s > 0 ? R(a1, wr0, 0.03f) : R(a0, wr0, 0.03f), s > 0 ? R(a0, wr0, 0.03f) : R(a1, wr0, 0.03f), R(0, wr0, 0.03f), 2); continue; } F2(R(a0, wr0, 0.03f), R(a0, wr0 * 0.66f, 0.035f), R(a1, wr0 * 0.66f, 0.035f), R(a1, wr0, 0.03f), 2); F2(R(a0, wr0 * 0.66f, 0.03f), R(a0, 0.02f, 0.045f), R(a1, 0.02f, 0.045f), R(a1, wr0 * 0.66f, 0.03f), i % 2 == 0 ? 6 : 3); }
        }
        return m.Done(mat);
    }

    /// <summary>An iron cover with a pattern of studs in its frame, and round it the worn yellow ring by which one finds it in Survival. COLOR: as it is.</summary>
    public static ArrayMesh Lid()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int N = 28; var iron = new Color(0.075f, 0.07f, 0.066f); var frame = new Color(0.13f, 0.125f, 0.12f); var paint = new Color(0.62f, 0.43f, 0.05f);
        void Tri(Vector3 a, Vector3 b, Vector3 c, Color q) { var n = (c - a).Cross(b - a).Normalized(); foreach (var v in new[] { a, b, c }) { st.SetColor(q); st.SetNormal(n); st.AddVertex(v); } }
        Vector3 At(float r, float t, float y) => new(r * Mathf.Sin(t), y, r * Mathf.Cos(t));
        void Ring(float r0, float y0, float r1, float y1, Color q, int gap = 0) { for (int i = 0; i < N; i++) { if (gap > 0 && i % gap == gap - 1) continue; float a = i * Mathf.Tau / N, b = (i + 1) * Mathf.Tau / N; if (r0 > 0) Tri(At(r0, a, y0), At(r1, b, y1), At(r1, a, y1), q); if (r0 > 0) Tri(At(r0, a, y0), At(r0, b, y0), At(r1, b, y1), q); else Tri(At(0, 0, y0), At(r1, b, y1), At(r1, a, y1), q); } }
        Ring(0, 0.022f, 0.33f, 0.022f, iron); Ring(0.33f, 0.022f, 0.34f, 0.008f, iron); Ring(0.34f, 0.008f, 0.36f, 0.008f, iron); Ring(0.36f, 0.026f, 0.42f, 0.026f, frame); Ring(0.42f, 0.026f, 0.45f, 0.006f, frame); Ring(0.56f, 0.012f, 0.68f, 0.012f, paint, 7);
        for (int i = -3; i <= 3; i++) for (int k = -3; k <= 3; k++) { float x = i * 0.085f, z = k * 0.085f; if (x * x + z * z > 0.085f) continue; float h = 0.024f, y = 0.034f, d = 0.016f; Vector3 a = V(x - h, y, z), b = V(x, y, z + h), c = V(x + h, y, z), e = V(x, y, z - h), l = V(0, d, 0); Tri(a, b, c, frame); Tri(a, c, e, frame); foreach (var (p, q) in new[] { (a, b), (b, c), (c, e), (e, a) }) { Tri(p - l, q - l, q, frame); Tri(p - l, q, p, frame); } }
        return st.Commit();
    }

    /// <summary>A crab about 1 in half width: shell, six legs, two claws. CUSTOM0.r: 0 shell, 1 leg, 2 claw, 3 eye; g: side and row of a leg for its beat.</summary>
    public static ArrayMesh Crab(Material mat, int far = 0)
    {
        var m = new Mesher(); int side = far == 0 ? 5 : 3; rough = far; try { Tube(m, new[] { (V(0, 0.2f, 0), 0.45f, 0.3f), (V(0, 0.36f, 0), 0.72f, 0.5f), (V(0, 0.52f, -0.02f), 0.66f, 0.45f), (V(0, 0.64f, -0.04f), 0.36f, 0.25f), (V(0, 0.67f, -0.04f), 0.05f, 0.04f) }, far == 2 ? 5 : 14, 0, 0, 0);
        void Bar(Vector3 a, Vector3 b, float ra, float rb, float kind, float beat) { var d = (b - a).Normalized(); var s = d.Cross(Vector3.Up).Normalized(); var t = d.Cross(s); int k = -1; for (int e = 0; e < 2; e++) for (int i = 0; i < side; i++) { float q = i * Mathf.Tau / side; var o = s * Mathf.Cos(q) + t * Mathf.Sin(q); int v = m.Vert((e == 0 ? a : b) + o * (e == 0 ? ra : rb), o, kind, beat, 0, 0); if (k < 0) k = v; } for (int i = 0; i < side; i++) { int j = (i + 1) % side; m.Quad(k + j, k + i, k + side + i, k + side + j); } }
        foreach (int s in new[] { 1, -1 })
        {
            for (int i = 0; i < 3; i++) { if (far == 2) break; float z = -0.32f + i * 0.24f, beat = i + (s > 0 ? 0 : 0.5f) + 1; Bar(V(s * 0.55f, 0.38f, z), V(s * 1.02f, 0.62f, z * 1.5f), 0.07f, 0.055f, 1, beat); Bar(V(s * 1.02f, 0.62f, z * 1.5f), V(s * 1.38f, 0, z * 1.9f), 0.055f, 0.015f, 1, beat); }
            if (far == 2) { Bar(V(s * 0.5f, 0.4f, 0f), V(s * 1.3f, 0.1f, 0f), 0.3f, 0.2f, 1, 1); continue; } Bar(V(s * 0.5f, 0.4f, 0.32f), V(s * 0.82f, 0.45f, 0.72f), 0.09f, 0.08f, 2, 0); Bar(V(s * 0.82f, 0.45f, 0.68f), V(s * 0.5f, 0.42f, 1.0f), 0.17f, 0.05f, 2, 0); Bar(V(s * 0.8f, 0.4f, 0.75f), V(s * 0.42f, 0.34f, 0.98f), 0.07f, 0.02f, 2, 0); Bar(V(s * 0.16f, 0.5f, 0.42f), V(s * 0.18f, 0.72f, 0.5f), 0.035f, 0.055f, 3, 0);
        }
        return m.Done(mat); } finally { rough = 0; }
    }
}
