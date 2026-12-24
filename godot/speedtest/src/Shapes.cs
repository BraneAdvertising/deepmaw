// The meshes of the test, made here: houses, people, cars, trees, the ground and the sea.
using System;
using System.Collections.Generic;
using Godot;
using SpeedTest.Core;

namespace SpeedTest;

/// <summary>Collects triangles with one extra colour of four floats (CUSTOM0) that the shaders read.</summary>
public sealed class Mesher
{
    readonly List<Vector3> _v = new(), _n = new(); readonly List<float> _c = new(); readonly List<Vector2> _uv = new(), _uv2 = new(); readonly List<int> _i = new(); public bool Uvs;
    public int Tris => _i.Count / 3;
    public int Vert(Vector3 p, Vector3 n, float a, float b, float c, float d, Vector2 uv = default, Vector2 uv2 = default) { _v.Add(p); _n.Add(n); _c.Add(a); _c.Add(b); _c.Add(c); _c.Add(d); _uv.Add(uv); _uv2.Add(uv2); return _v.Count - 1; }
    public void Tri(int a, int b, int c) { _i.Add(a); _i.Add(b); _i.Add(c); }
    /// <summary>Corner points in order round the face as seen from outside (clockwise, as the engine wants them).</summary>
    public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
    public ArrayMesh Done(Material m)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); a[(int)Mesh.ArrayType.Normal] = _n.ToArray(); a[(int)Mesh.ArrayType.Custom0] = _c.ToArray(); a[(int)Mesh.ArrayType.Index] = _i.ToArray();
        if (Uvs) { a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray(); }
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, m); return mesh;
    }
}

public static class Shapes
{
    // ---------------------------------------------------------------- houses: unit size, corners moved by metres
    const float Wall = 0, Flat = 1, Trim = 2, Metal = 3, Pitched = 4;
    /// <summary>A box from a to b (parts of the house: x, y, z) with its corners moved by oa and ob (metres). bottom: also the face below.</summary>
    static void Box(Mesher m, Vector3 a, Vector3 oa, Vector3 b, Vector3 ob, float side, float top, bool bottom = false)
    {
        void Face(Vector3 n, float kind, params (int x, int y, int z)[] c) { int s = 0; for (int i = 0; i < 4; i++) { var (x, y, z) = c[i]; int k = m.Vert(new(x > 0 ? b.X : a.X, y > 0 ? b.Y : a.Y, z > 0 ? b.Z : a.Z), n, x > 0 ? ob.X : oa.X, y > 0 ? ob.Y : oa.Y, z > 0 ? ob.Z : oa.Z, kind); if (i == 0) s = k; } m.Quad(s, s + 1, s + 2, s + 3); }
        Face(Vector3.Back, side, (0, 0, 1), (0, 1, 1), (1, 1, 1), (1, 0, 1)); Face(Vector3.Forward, side, (1, 0, 0), (1, 1, 0), (0, 1, 0), (0, 0, 0));
        Face(Vector3.Right, side, (1, 0, 1), (1, 1, 1), (1, 1, 0), (1, 0, 0)); Face(Vector3.Left, side, (0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1));
        if (top >= 0) Face(Vector3.Up, top, (0, 1, 1), (0, 1, 0), (1, 1, 0), (1, 1, 1)); if (bottom) Face(Vector3.Down, side, (0, 0, 0), (0, 0, 1), (1, 0, 1), (1, 0, 0));
    }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>A storey block with its roof, rim and ledge; x0..x1, z0..z1 and y0..y1 are parts of the house.</summary>
    static void Tower(Mesher m, float x0, float z0, float x1, float z1, float y0, float y1, bool near, int gear, ref Rng g)
    {
        Box(m, V(x0, y0, z0), V(0, 0, 0), V(x1, y1, z1), V(0, 0, 0), Wall, near ? -1 : Flat); if (!near) return;
        const float r = 0.35f, h = 0.95f; Vector3 lo = V(x0, y1, z0), hi = V(x1, y1, z1);
        Box(m, lo, V(0.05f, -0.3f, 0.05f), hi, V(-0.05f, 0, -0.05f), Flat, Flat);
        // the rim of the roof: four bars, standing out a little
        Box(m, V(x0, y1, z1), V(-0.15f, -0.25f, -r), V(x1, y1, z1), V(0.15f, h, 0.15f), Trim, Trim, true); Box(m, V(x0, y1, z0), V(-0.15f, -0.25f, -0.15f), V(x1, y1, z0), V(0.15f, h, r), Trim, Trim, true);
        Box(m, V(x0, y1, z0), V(-0.15f, -0.25f, r), V(x0, y1, z1), V(r, h, -r), Trim, Trim, true); Box(m, V(x1, y1, z0), V(-r, -0.25f, r), V(x1, y1, z1), V(0.15f, h, -r), Trim, Trim, true);
        for (int i = 0; i < gear; i++)
        {
            float x = Mathf.Lerp(x0, x1, g.R(0.25f, 0.75f)), z = Mathf.Lerp(z0, z1, g.R(0.28f, 0.72f)), w = g.R(0.7f, 2.2f), d = g.R(0.7f, 1.8f), k = g.R(0.9f, 2.4f); Box(m, V(x, y1, z), V(-w, 0, -d), V(x, y1, z), V(w, k, d), i == 0 ? Trim : Metal, Metal); if (i == 0) Box(m, V(x, y1, z), V(-w * 0.4f, k, -d * 0.4f), V(x, y1, z), V(-w * 0.4f + 0.12f, k + 4.5f, -d * 0.4f + 0.12f), Metal, Metal);
        }
    }
    public const int Houses = 5;
    public static ArrayMesh House(int shape, bool near, Material mat)
    {
        var m = new Mesher(); var g = new Rng((ulong)(shape * 7 + 3)); const float e = 0.5f;
        switch (shape)
        {
            case 0: Tower(m, -e, -e, e, e, 0, 1, near, 5, ref g); if (near) { Ledge(m, -e, -e, e, e, 4.1f); } break;
            case 1: Tower(m, -e, -e, e, e, 0, 0.42f, near, 1, ref g); Tower(m, -0.38f, -0.38f, 0.38f, 0.38f, 0.42f, 0.8f, near, 0, ref g); Tower(m, -0.25f, -0.25f, 0.25f, 0.25f, 0.8f, 1, near, 3, ref g); if (near) Ledge(m, -e, -e, e, e, 4.1f); break;
            case 2: Tower(m, -e, -e, 0.05f, e, 0, 1, near, 3, ref g); Tower(m, 0.05f, -e, e, 0.02f, 0, 0.72f, near, 3, ref g); if (near) Box(m, V(0.05f, 0, 0.02f), V(0, 0, 0), V(e, 0, e), V(0, 4.4f, 0), Trim, Flat); break;
            case 3:   // a pitched roof over the wider side
                Box(m, V(-e, 0, -e), default, V(e, 1, e), V(0, -2.6f, 0), Wall, -1);
                foreach (int s in new[] { 1, -1 }) { var n = V(0, 0.92f, s * 0.4f).Normalized(); int k = m.Vert(V(-e, 1, s * e), n, -0.35f, -2.9f, s * 0.6f, Pitched); m.Vert(V(-e, 1, 0), n, -0.35f, 0.9f, 0, Pitched); m.Vert(V(e, 1, 0), n, 0.35f, 0.9f, 0, Pitched); m.Vert(V(e, 1, s * e), n, 0.35f, -2.9f, s * 0.6f, Pitched); if (s > 0) m.Quad(k, k + 1, k + 2, k + 3); else m.Quad(k + 3, k + 2, k + 1, k); }
                foreach (int s in new[] { 1, -1 }) { int k = m.Vert(V(s * e, 1, -e), V(s, 0, 0), 0, -2.6f, 0, Trim); m.Vert(V(s * e, 1, 0), V(s, 0, 0), 0, 0.8f, 0, Trim); m.Vert(V(s * e, 1, e), V(s, 0, 0), 0, -2.6f, 0, Trim); if (s < 0) m.Tri(k, k + 1, k + 2); else m.Tri(k + 2, k + 1, k); }
                if (near) { Box(m, V(0.2f, 1, 0.12f), V(-0.4f, -1.4f, -0.4f), V(0.2f, 1, 0.12f), V(0.4f, 1.9f, 0.4f), Trim, Trim); Box(m, V(-0.12f, 0, e), V(-0.9f, 0, 0), V(-0.12f, 0, e), V(0.9f, 0.35f, 1.1f), Trim, Trim); }
                break;
            default:  // tall, with cut corners and a crown
                Tower(m, -0.5f, -0.36f, 0.5f, 0.36f, 0, 0.94f, near, 0, ref g); Tower(m, -0.36f, -0.5f, 0.36f, 0.5f, 0, 0.94f, near, 0, ref g); Tower(m, -0.3f, -0.3f, 0.3f, 0.3f, 0.94f, 1, near, 4, ref g);
                if (near) for (int i = -2; i <= 2; i++) foreach (int s in new[] { 1, -1 }) Box(m, V(i * 0.15f, 0, s * 0.5f), V(-0.22f, 4.4f, s > 0 ? 0 : -0.5f), V(i * 0.15f, 0.94f, s * 0.5f), V(0.22f, 1.2f, s > 0 ? 0.5f : 0), Trim, Trim); break;
        }
        return m.Done(mat);
    }
    static void Ledge(Mesher m, float x0, float z0, float x1, float z1, float y)
    {
        Box(m, V(x0, 0, z1), V(-0.35f, y - 0.2f, 0), V(x1, 0, z1), V(0.35f, y + 0.12f, 0.35f), Trim, Trim, true); Box(m, V(x0, 0, z0), V(-0.35f, y - 0.2f, -0.35f), V(x1, 0, z0), V(0.35f, y + 0.12f, 0), Trim, Trim, true);
        Box(m, V(x0, 0, z0), V(-0.35f, y - 0.2f, 0), V(x0, 0, z1), V(0, y + 0.12f, 0), Trim, Trim, true); Box(m, V(x1, 0, z0), V(0, y - 0.2f, 0), V(x1, 0, z1), V(0.35f, y + 0.12f, 0), Trim, Trim, true);
    }

    // ---------------------------------------------------------------- rings of points joined to a smooth skin
    static void Tube(Mesher m, (Vector3 c, float rx, float rz)[] rings, int n, float a, float b, float c, bool cap = true)
    {
        int s = 0; for (int r = 0; r < rings.Length; r++) for (int i = 0; i < n; i++) { float t = i * Mathf.Tau / n; var dir = V(Mathf.Cos(t), 0, Mathf.Sin(t)); var q = rings[r]; float slope = 0; if (rings.Length > 1) { var p0 = rings[Math.Max(0, r - 1)]; var p1 = rings[Math.Min(rings.Length - 1, r + 1)]; slope = (p0.rx - p1.rx) / Mathf.Max(0.02f, p1.c.Y - p0.c.Y); } int k = m.Vert(q.c + V(dir.X * q.rx, 0, dir.Z * q.rz), V(dir.X, Mathf.Clamp(slope, -2, 2), dir.Z).Normalized(), a, b, c, 0); if (r + i == 0) s = k; }
        for (int r = 0; r + 1 < rings.Length; r++) for (int i = 0; i < n; i++) { int j = (i + 1) % n; m.Quad(s + r * n + i, s + r * n + j, s + (r + 1) * n + j, s + (r + 1) * n + i); }
        if (cap) { int t = s + (rings.Length - 1) * n; for (int i = 1; i + 1 < n; i++) m.Tri(t, t + i, t + i + 1); }
    }
    public static ArrayMesh Person(Material mat)
    {
        var m = new Mesher();
        foreach (int s in new[] { 1, -1 })
        {
            float leg = s > 0 ? 1 : 2, arm = s > 0 ? 3 : 4, x = 0.1f * s, ax = 0.23f * s;
            Tube(m, new[] { (V(x, 0.02f, 0.05f), 0.05f, 0.13f), (V(x, 0.09f, 0.02f), 0.055f, 0.1f) }, 6, leg, 0.9f, 4); Tube(m, new[] { (V(x, 0.08f, 0), 0.055f, 0.06f), (V(x, 0.48f, 0.01f), 0.07f, 0.075f), (V(x, 0.92f, 0), 0.095f, 0.1f) }, 6, leg, 0.9f, 1, false);
            Tube(m, new[] { (V(ax * 1.12f, 0.78f, 0.03f), 0.035f, 0.045f), (V(ax * 1.1f, 0.88f, 0.02f), 0.035f, 0.038f) }, 5, arm, 1.4f, 2); Tube(m, new[] { (V(ax * 1.1f, 0.87f, 0.01f), 0.045f, 0.045f), (V(ax * 1.03f, 1.15f, 0), 0.05f, 0.055f), (V(ax, 1.42f, 0), 0.058f, 0.065f) }, 6, arm, 1.4f, 0);
        }
        Tube(m, new[] { (V(0, 0.86f, 0), 0.165f, 0.115f), (V(0, 1.02f, 0), 0.155f, 0.11f), (V(0, 1.3f, 0.01f), 0.19f, 0.125f), (V(0, 1.44f, 0), 0.17f, 0.095f), (V(0, 1.5f, 0), 0.07f, 0.06f) }, 8, 0, 0, 0);
        Tube(m, new[] { (V(0, 1.48f, 0.01f), 0.05f, 0.05f), (V(0, 1.56f, 0.02f), 0.06f, 0.07f), (V(0, 1.66f, 0.02f), 0.078f, 0.095f), (V(0, 1.75f, 0.01f), 0.06f, 0.075f) }, 8, 0, 0, 2); Tube(m, new[] { (V(0, 1.6f, -0.03f), 0.078f, 0.07f), (V(0, 1.7f, -0.012f), 0.088f, 0.1f), (V(0, 1.78f, -0.005f), 0.062f, 0.08f), (V(0, 1.81f, 0), 0.02f, 0.03f) }, 8, 0, 0, 3);
        return m.Done(mat);
    }

    /// <summary>kind 0 a car, 1 a van, 2 a bus. Stations along the length: z, half width, sill, belt line, roof (roof = belt where there is no cabin).</summary>
    public static ArrayMesh Car(int kind, Material mat)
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
            float x = st[n / 2][1] * 0.99f; const int k = 14; for (int i = 0; i < k; i++) { float a0 = i * Mathf.Tau / k, a1 = (i + 1) * Mathf.Tau / k; Vector3 R(float a, float r, float o) => V(s * (x + o), wr0 + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r);
                void F2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float part) { if (s > 0) Face(a, b, c, d, part); else Face(d, c, b, a, part); }
                F2(R(a0, wr0, -0.2f), R(a0, wr0, 0.03f), R(a1, wr0, 0.03f), R(a1, wr0, -0.2f), 2); F2(R(a0, wr0, 0.03f), R(a0, wr0 * 0.66f, 0.035f), R(a1, wr0 * 0.66f, 0.035f), R(a1, wr0, 0.03f), 2); F2(R(a0, wr0 * 0.66f, 0.03f), R(a0, 0.02f, 0.045f), R(a1, 0.02f, 0.045f), R(a1, wr0 * 0.66f, 0.03f), i % 2 == 0 ? 6 : 3); }
        }
        return m.Done(mat);
    }

    public static ArrayMesh Tree(bool near, Material mat)
    {
        var m = new Mesher { Uvs = true }; var g = new Rng(5); int n = near ? 8 : 4;
        void Limb(Vector3 a, Vector3 b, float ra, float rb) { var d = (b - a).Normalized(); var s = d.Cross(Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); var t = d.Cross(s); int k = -1; for (int e = 0; e < 2; e++) for (int i = 0; i <= n; i++) { float q = i * Mathf.Tau / n; var o = s * Mathf.Cos(q) + t * Mathf.Sin(q); int v = m.Vert((e == 0 ? a : b) + o * (e == 0 ? ra : rb), o, 0, 0, 0, 0, new(i / (float)n, (e == 0 ? a : b).Y * 0.3f), new(0, 1)); if (k < 0) k = v; } for (int i = 0; i < n; i++) m.Quad(k + i + 1, k + i, k + n + 1 + i, k + n + 2 + i); }
        Limb(V(0, -0.2f, 0), V(0.1f, 2.6f, 0.05f), 0.24f, 0.16f); Limb(V(0.1f, 2.6f, 0.05f), V(0, 5.6f, 0), 0.16f, 0.06f); if (near) for (int i = 0; i < 6; i++) { float a = i * 1.05f; Limb(V(0.08f, 2.4f + i * 0.35f, 0.04f), V(Mathf.Cos(a) * 1.7f, 4.2f + i * 0.32f, Mathf.Sin(a) * 1.7f), 0.09f, 0.03f); }
        var mid = V(0, 5.0f, 0); int cards = near ? 110 : 26; for (int i = 0; i < cards; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / cards, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; var d = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); float lump = 0.82f + 0.22f * Mathf.Sin(a * 3 + y * 5) + g.R(-0.12f, 0.08f), k = i % 4 == 3 ? 0.55f : 0.86f; var p = mid + V(d.X * 2.5f, d.Y * 2.15f, d.Z * 2.5f) * lump * k; float s = (near ? g.R(0.85f, 1.25f) : g.R(1.5f, 2.0f));
            var nx = (d + V(g.R(-.7f, .7f), g.R(-.5f, .7f), g.R(-.7f, .7f))).Normalized(); var ux = nx.Cross(Vector3.Up).Normalized(); if (ux.LengthSquared() < 0.1f) ux = Vector3.Right; var uy = ux.Cross(nx); float turn = g.R(0, 6.28f); (ux, uy) = (ux * Mathf.Cos(turn) + uy * Mathf.Sin(turn), uy * Mathf.Cos(turn) - ux * Mathf.Sin(turn)); int q = g.I(4); float u0 = (q % 2) * 0.5f, v0 = (q / 2) * 0.5f; var no = (d * 0.8f + V(0, 0.35f, 0)).Normalized(); float shade = Mathf.Lerp(0.55f, 1.15f, Mathf.Clamp((p.Y - 2.9f) / 4.2f, 0, 1)) * (k < 0.6f ? 0.6f : 1);
            int b = m.Vert(p - ux * s - uy * s, no, 0, 0, 0, 0, new(u0, v0 + 0.5f), new(1, shade)); m.Vert(p - ux * s + uy * s, no, 0, 0, 0, 0, new(u0, v0), new(1, shade)); m.Vert(p + ux * s + uy * s, no, 0, 0, 0, 0, new(u0 + 0.5f, v0), new(1, shade)); m.Vert(p + ux * s - uy * s, no, 0, 0, 0, 0, new(u0 + 0.5f, v0 + 0.5f), new(1, shade)); m.Quad(b, b + 1, b + 2, b + 3);
        }
        return m.Done(mat);
    }

    /// <summary>The ground as pieces of a grid, finer near the town, so that what is behind the camera is not drawn.</summary>
    public static IEnumerable<ArrayMesh> Ground(Material mat)
    {
        float[] xs = Steps(-5200, 5200, 8), zs = Steps(-6200, 1000, 8); for (int a = 0; a < xs.Length - 1; a++) for (int b = 0; b < zs.Length - 1; b++)
        {
            var m = new Mesher(); const int n = 32; float x0 = xs[a], x1 = xs[a + 1], z0 = zs[b], z1 = zs[b + 1]; for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0, x1, i / (float)n), z = Mathf.Lerp(z0, z1, j / (float)n), e = 6, h = CityPlan.Ground(x, z); var nn = V(CityPlan.Ground(x - e, z) - CityPlan.Ground(x + e, z), 2 * e, CityPlan.Ground(x, z - e) - CityPlan.Ground(x, z + e)).Normalized(); m.Vert(V(x, h, z), nn, 0, 0, 0, 0); }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int k = j * (n + 1) + i; m.Quad(k + n + 1, k, k + 1, k + n + 2); } yield return m.Done(mat);
        }
        static float[] Steps(float a, float b, int n) { if (b < 2000) return new[] { -6200f, -4600, -3400, -2300, -1700, -1200, -800, -400, -100, -20, 60, 300, 1000 }; return new[] { -5200f, -3600, -2400, -1600, -1100, -600, -200, 200, 600, 1100, 1600, 2400, 3600, 5200 }; }
    }
    /// <summary>The sea: a sheet, fine near the middle, that follows the camera in steps.</summary>
    public static ArrayMesh Sea(Material mat)
    {
        var m = new Mesher(); const int n = 220; float P(int i) { float t = i * 2f / n - 1; return Mathf.Sign(t) * (Mathf.Abs(t) * 160 + Mathf.Pow(Mathf.Abs(t), 5) * 8000); } for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++) m.Vert(V(P(i), 0, P(j)), Vector3.Up, 0, 0, 0, 0); for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int k = j * (n + 1) + i; m.Quad(k + n + 1, k, k + 1, k + n + 2); } return m.Done(mat);
    }
}
