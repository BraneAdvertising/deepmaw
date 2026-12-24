using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The bodies of the animals of the sea, built once in code. Each is one long: the nose at z +0.5, the tail at -0.5, y up.
/// Vertex colour: r what it is (0 skin, 0.25 fin, 0.5 eye, 0.75 shell or arm), g how much it takes part in the beat, b darkness (1 open, 0 a crease), a which arm.</summary>
public sealed class SeaLifeMesh
{
    readonly List<Vector3> v = new(); readonly List<Color> c = new(); readonly List<int> ix = new();
    int Add(Vector3 p, float part, float beat, float open = 1, float arm = 0) { v.Add(p); c.Add(new Color(part, beat, open, arm)); return v.Count - 1; }
    void Quad(int a, int b, int d, int e) { ix.Add(a); ix.Add(b); ix.Add(d); ix.Add(b); ix.Add(e); ix.Add(d); }
    ArrayMesh Done()
    {
        var n = new Vector3[v.Count]; for (int i = 0; i < ix.Count; i += 3) { var k = (v[ix[i + 1]] - v[ix[i]]).Cross(v[ix[i + 2]] - v[ix[i]]); n[ix[i]] += k; n[ix[i + 1]] += k; n[ix[i + 2]] += k; } for (int i = 0; i < n.Length; i++) n[i] = n[i].LengthSquared() > 1e-20f ? n[i].Normalized() : Vector3.Up;
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n; a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    static float At((float z, float y, float w, float up, float down)[] p, float t, Func<(float z, float y, float w, float up, float down), float> f)
    {   // smooth through the given stations
        float u = t * (p.Length - 1); int i = Math.Min((int)u, p.Length - 2); u -= i; float a = f(p[Math.Max(0, i - 1)]), b = f(p[i]), d = f(p[i + 1]), e = f(p[Math.Min(p.Length - 1, i + 2)]); return b + 0.5f * u * (d - a + u * (2 * a - 5 * b + 4 * d - e + u * (3 * (b - d) + e - a)));
    }
    /// <summary>A body through stations from nose to tail: z, height of its middle, half its width, how far it goes up and down from there.</summary>
    void Body((float z, float y, float w, float up, float down)[] p, int rings, int sides, float part = 0, float square = 1)
    {
        int first = v.Count; for (int s = 0; s <= rings; s++)
        {
            float t = s / (float)rings, z = At(p, t, q => q.z), y = At(p, t, q => q.y), w = MathF.Max(0.0005f, At(p, t, q => q.w)), up = MathF.Max(0.0005f, At(p, t, q => q.up)), dn = MathF.Max(0.0005f, At(p, t, q => q.down));
            for (int k = 0; k < sides; k++) { float a = k * Num.Tau / sides, x = MathF.Sin(a), h = MathF.Cos(a); x = MathF.Sign(x) * MathF.Pow(MathF.Abs(x), square); Add(new Vector3(x * w, y + h * (h > 0 ? up : dn), z), part, 0.5f - z); }
        }
        for (int s = 0; s < rings; s++) for (int k = 0; k < sides; k++) { int k1 = (k + 1) % sides, a = first + s * sides, b = a + sides; Quad(a + k, a + k1, b + k, b + k1); }
        int nose = Add(new Vector3(0, p[0].y, p[0].z + 0.4f * p[0].w), part, 0.5f - p[0].z), end = Add(new Vector3(0, p[^1].y, p[^1].z - 0.4f * p[^1].w), part, 0.5f - p[^1].z); for (int k = 0; k < sides; k++) { int k1 = (k + 1) % sides, b = first + rings * sides; ix.Add(nose); ix.Add(first + k1); ix.Add(first + k); ix.Add(end); ix.Add(b + k); ix.Add(b + k1); }
    }
    /// <summary>A fin: root from a (front) to b (back), tip from d to e; bow: how far its front edge bends. It is a thin sheet, seen from both sides.</summary>
    void Fin(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 bow, int steps, int across, float beat0, float beat1, float part = 0.25f)
    {
        int first = v.Count; for (int s = 0; s <= steps; s++) for (int k = 0; k <= across; k++) { float t = s / (float)steps, u = k / (float)across; var p = a.Lerp(b, u).Lerp(d.Lerp(e, u), t) + bow * (MathF.Sin(MathF.PI * t) * (1 - 0.6f * u)); Add(p, part, Num.Lerp(beat0, beat1, t)); }
        int w = across + 1; for (int s = 0; s < steps; s++) for (int k = 0; k < across; k++) { int o = first + s * w + k; Quad(o, o + 1, o + w, o + w + 1); }
    }
    void Eye(Vector3 p, float r, float beat, int sides = 6) { int first = v.Count, rings = 3; for (int s = 0; s <= rings; s++) for (int k = 0; k < sides; k++) { float t = MathF.PI * s / rings, a = k * Num.Tau / sides; Add(p + new Vector3(MathF.Cos(t) * 0.7f, MathF.Sin(t) * MathF.Cos(a), MathF.Sin(t) * MathF.Sin(a)) * r, 0.5f, beat); } for (int s = 0; s < rings; s++) for (int k = 0; k < sides; k++) { int k1 = (k + 1) % sides, a = first + s * sides; Quad(a + k, a + k1, a + sides + k, a + sides + k1); } }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>A bent rod through the given points.</summary>
    void Tube(Vector3[] p, float r0, float r1, int sides, float part, float beat = 0, float arm = 0, float open = 1)
    {
        int last = -1; for (int s = 0; s < p.Length; s++)
        {
            var d = (p[Math.Min(s + 1, p.Length - 1)] - p[Math.Max(s - 1, 0)]).Normalized(); var side = d.Cross(MathF.Abs(d.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var up = d.Cross(side); float r = Num.Lerp(r0, r1, s / (float)(p.Length - 1)); int now = v.Count;
            for (int k = 0; k < sides; k++) { float a = k * Num.Tau / sides; Add(p[s] + (side * MathF.Cos(a) + up * MathF.Sin(a)) * r, part, beat, open, arm); } if (last >= 0) for (int k = 0; k < sides; k++) { int k1 = (k + 1) % sides; Quad(last + k, now + k, last + k1, now + k1); } last = now;
        }
    }
    void Box(Vector3 mid, Vector3 half, float part) { for (int f = 0; f < 6; f++) { int ax = f / 2; float s = f % 2 * 2 - 1; Vector3 n = default, a = default, b = default; n[ax] = s; a[(ax + 1) % 3] = 1; b[(ax + 2) % 3] = 1; int q = v.Count; for (int k = 0; k < 4; k++) Add(mid + half * (n + a * ((k & 1) * 2 - 1) + b * ((k >> 1) * 2 - 1)), part, 0); if (s > 0) Quad(q, q + 1, q + 2, q + 3); else Quad(q + 1, q, q + 3, q + 2); } }
    /// <summary>The nightgape: an armoured eel whose head is mostly jaw, needle teeth too long to close over, a ragged sail of spines, two rows of cold lights along its flanks. Arm 1: belongs to the lower jaw.</summary>
    void Nightgape()
    {
        Body(new[] { (0.495f, 0.022f, 0.012f, 0.012f, 0.006f), (0.46f, 0.022f, 0.044f, 0.032f, 0.012f), (0.38f, 0.016f, 0.060f, 0.052f, 0.018f), (0.30f, 0.006f, 0.062f, 0.062f, 0.046f), (0.22f, 0, 0.054f, 0.060f, 0.060f), (0.10f, 0, 0.044f, 0.052f, 0.050f), (-0.05f, 0, 0.036f, 0.045f, 0.042f), (-0.22f, 0, 0.025f, 0.033f, 0.030f), (-0.38f, 0, 0.012f, 0.019f, 0.017f), (-0.5f, 0, 0.002f, 0.004f, 0.004f) }, 40, 16);
        int j0 = v.Count; Body(new[] { (0.505f, -0.030f, 0.012f, 0.006f, 0.014f), (0.46f, -0.030f, 0.043f, 0.008f, 0.024f), (0.38f, -0.030f, 0.056f, 0.008f, 0.034f), (0.29f, -0.028f, 0.052f, 0.012f, 0.034f), (0.22f, -0.024f, 0.030f, 0.010f, 0.026f) }, 12, 14); for (int i = j0; i < v.Count; i++) c[i] = new Color(0, 0, 1, 1);
        var r = new Rng(5); for (int row = 0; row < 2; row++) for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 9; i++)
                { float t = i / 8f, z = 0.488f - 0.165f * t, w = 0.055f * MathF.Sqrt(MathF.Min(1, 0.06f + 1.6f * t)), h = (row == 0 ? 0.030f : 0.052f) * r.Range(0.65f, 1.15f) * (1 - 0.45f * t); bool low = row == 1; var a = V(s * w * 0.94f, low ? -0.026f : 0.008f, z); Tube(new[] { a, a + V(s * 0.003f, low ? 0.55f * h : -0.55f * h, 0.002f), a + V(-s * 0.002f, low ? h : -h, -0.010f) }, 0.0042f, 0.0005f, 4, 0.75f, 0, low ? 1 : 0); }
        foreach (int s in new[] { -1, 1 })
        {
            Eye(V(s * 0.050f, 0.046f, 0.385f), 0.0125f, 0, 9); for (int i = 0; i < 4; i++) { var a = V(s * (0.040f + 0.004f * i), 0.052f + 0.004f * i, 0.42f - 0.032f * i); Tube(new[] { a, a + V(s * 0.008f, 0.018f, -0.018f), a + V(s * 0.012f, 0.026f + 0.006f * i, -0.046f) }, 0.007f, 0.0008f, 5, 0.75f); }
            for (int i = 0; i < 30; i++) { float z = 0.23f - i * 0.0225f, k = 1 - i / 30f, w = 0.019f + 0.036f * k; int e = v.Count; Eye(V(s * w * 0.985f, 0.010f * k, z), 0.0024f + 0.0030f * k, 0.5f - z, 5); for (int q = e; q < v.Count; q++) c[q] = new Color(0.9f, 0.5f - z, 1, k); }
            Fin(V(s * 0.05f, -0.02f, 0.20f), V(s * 0.045f, -0.025f, 0.15f), V(s * 0.15f, -0.075f, 0.09f), V(s * 0.14f, -0.075f, 0.05f), V(s * 0.01f, 0, 0.012f), 5, 3, 0.25f, 0.35f);
        }
        for (int i = 0; i < 22; i++) { float z = 0.27f - i * 0.031f, k = i / 22f, y = 0.058f - 0.042f * k, h = 0.012f + 0.056f * MathF.Sin(MathF.PI * MathF.Min(1, 0.12f + k)) * r.Range(0.75f, 1.2f); Tube(new[] { V(0, y - 0.006f, z), V(0, y + 0.6f * h, z - 0.3f * h), V(0, y + h, z - 0.75f * h) }, 0.0042f, 0.0006f, 4, 0.75f, 0.5f - z); if (i < 21) Fin(V(0, y - 0.004f, z), V(0, y - 0.006f, z - 0.031f), V(0, y + 0.8f * h, z - 0.5f * h), V(0, y + 0.42f * h, z - 0.031f - 0.2f * h), V(0, 0, 0), 2, 1, 0.5f - z, 0.52f - z); }
        Fin(V(0, 0.016f, -0.34f), V(0, 0, -0.5f), V(0, 0.066f, -0.45f), V(0, 0.05f, -0.53f), V(0, 0, 0), 4, 3, 0.86f, 1); Fin(V(0, -0.016f, -0.34f), V(0, 0, -0.5f), V(0, -0.06f, -0.45f), V(0, -0.046f, -0.53f), V(0, 0, 0), 4, 3, 0.86f, 1);
    }
    public static ArrayMesh Gape() { var m = new SeaLifeMesh(); m.Nightgape(); return m.Done(); }

    /// <summary>Wrecks, one long, the bow at +0.5, the keel near y 0. Vertex colour r: 0 plating (full of holes), 0.25 thin things that stay whole, 0.5 deck, 0.75 bone.</summary>
    public static ArrayMesh Of(Wrecks.Kind k) { var m = new SeaLifeMesh(); switch (k) { case Wrecks.Kind.Bow: m.Ship(-0.42f, 0.5f, 0); break; case Wrecks.Kind.Stern: m.Ship(-0.5f, 0.42f, 1); break; case Wrecks.Kind.Trawler: m.Ship(-0.5f, 0.5f, 2); break; case Wrecks.Kind.Plane: m.Plane(); break; default: m.Bones(); break; } return m.Done(); }
    void Ship(float z0, float z1, int kind)
    {   // kind 0: the fore part of a freighter, 1: the aft part with its house, 2: a whole fishing boat
        float wide = kind == 2 ? 0.145f : 0.17f, high = kind == 2 ? 0.17f : 0.23f; float W(float z) => wide * (kind != 1 ? MathF.Pow(MathF.Max(0, 1 - MathF.Pow(Math.Clamp((z - (kind == 2 ? 0 : 0.05f)) / (kind == 2 ? 0.5f : 0.45f), 0, 1), 2.4f)), 0.75f) : 1) * (kind != 0 ? 1 - 0.45f * MathF.Pow(Math.Clamp((-z - 0.15f) / 0.35f, 0, 1), 2) : 1); float Top(float z) => high * (1 + (kind != 1 ? 0.35f * MathF.Pow(Math.Clamp(z / 0.5f, 0, 1), 2) : 0) + (kind == 2 ? 0.12f * MathF.Pow(Math.Clamp(-z / 0.5f, 0, 1), 2) : 0));
        const int N = 34, M = 18; int first = v.Count; for (int i = 0; i <= N; i++) { float z = Num.Lerp(z0, z1, i / (float)N), w = W(z), top = Top(z); for (int j = 0; j <= M; j++) { float a = MathF.PI * j / M, x = -MathF.Cos(a), y = MathF.Sin(a); x = MathF.Sign(x) * MathF.Pow(MathF.Abs(x), 0.45f); y = MathF.Pow(y, 0.55f); float rake = kind != 1 ? 0.05f * (1 - y) * MathF.Pow(Math.Clamp(z / 0.5f, 0, 1), 6) : 0; Add(V(x * w * (1 - 0.25f * y * Math.Clamp(z * 2, 0, 1)), top * (1 - y), z + rake), 0, 0); } }
        for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { int o = first + i * (M + 1) + j; Quad(o, o + 1, o + M + 1, o + M + 2); }
        for (int i = 1; i < 13; i++) { float z = Num.Lerp(z0, z1 - 0.06f, i / 13f), w = W(z) * 0.97f, top = Top(z); var p = new Vector3[11]; for (int j = 0; j < 11; j++) { float a = MathF.PI * j / 10, x = -MathF.Cos(a), y = MathF.Sin(a); p[j] = V(MathF.Sign(x) * MathF.Pow(MathF.Abs(x), 0.45f) * w, top * (1 - 0.97f * MathF.Pow(y, 0.55f)), z); } Tube(p, 0.0035f, 0.0035f, 4, 0.25f); }   // frames, seen through the holes
        first = v.Count; for (int i = 0; i <= N; i++) { float z = Num.Lerp(z0, z1 - 0.02f, i / (float)N), w = W(z) * 0.97f, top = Top(z) * 0.86f; for (int j = 0; j <= 6; j++) Add(V((j / 3f - 1) * w, top, z), 0.5f, 0); } for (int i = 0; i < N; i++) for (int j = 0; j < 6; j++) { float z = Num.Lerp(z0, z1, (i + 0.5f) / N); if (kind < 2 && j is > 1 and < 5 - 1 && (kind == 0 ? z < 0.25f : z > 0) && i % 8 < 6) continue; int o = first + i * 7 + j; Quad(o, o + 7, o + 1, o + 8); }   // deck with its hatches
        if (kind == 1) { Box(V(0, 0.30f, -0.30f), V(0.13f, 0.085f, 0.085f), 0); Box(V(0, 0.42f, -0.29f), V(0.105f, 0.04f, 0.065f), 0); Tube(new[] { V(0, 0.45f, -0.35f), V(0, 0.58f, -0.37f) }, 0.032f, 0.03f, 10, 0); Tube(new[] { V(0, 0.2f, 0.16f), V(0.01f, 0.5f, 0.15f), V(0.05f, 0.62f, 0.10f) }, 0.009f, 0.005f, 6, 0.25f); }
        else if (kind == 0) { Tube(new[] { V(0, 0.2f, 0.05f), V(-0.02f, 0.55f, 0.06f) }, 0.010f, 0.006f, 6, 0.25f); Tube(new[] { V(-0.01f, 0.27f, 0.05f), V(0.10f, 0.42f, -0.20f) }, 0.006f, 0.004f, 5, 0.25f); Tube(new[] { V(0.01f, 0.27f, 0.05f), V(-0.24f, 0.10f, 0.28f) }, 0.006f, 0.004f, 5, 0.25f); }
        else { Box(V(0, 0.23f, 0.06f), V(0.07f, 0.075f, 0.075f), 0); Tube(new[] { V(0, 0.16f, -0.08f), V(0, 0.55f, -0.10f) }, 0.009f, 0.005f, 6, 0.25f); Tube(new[] { V(0, 0.20f, -0.09f), V(0.05f, 0.42f, -0.42f) }, 0.007f, 0.004f, 5, 0.25f); Tube(new[] { V(-0.12f, 0.16f, -0.40f), V(-0.10f, 0.34f, -0.40f), V(0.10f, 0.34f, -0.40f), V(0.12f, 0.16f, -0.40f) }, 0.007f, 0.007f, 5, 0.25f); }
    }
    void Plane()
    {   // two engines, on its belly, one wing bent
        Body(new[] { (0.5f, 0.055f, 0.012f, 0.010f, 0.012f), (0.42f, 0.055f, 0.045f, 0.040f, 0.045f), (0.25f, 0.062f, 0.060f, 0.068f, 0.058f), (0.0f, 0.062f, 0.058f, 0.060f, 0.055f), (-0.25f, 0.066f, 0.036f, 0.040f, 0.032f), (-0.5f, 0.075f, 0.008f, 0.018f, 0.010f) }, 26, 14);
        foreach (int s in new[] { -1, 1 })
        {
            float bend = s > 0 ? 0.02f : -0.03f; for (int face = -1; face <= 1; face += 2) Fin(V(s * 0.04f, 0.045f + face * 0.010f, 0.20f), V(s * 0.04f, 0.045f + face * 0.003f, 0.02f), V(s * 0.62f, 0.06f + bend + face * 0.003f, 0.12f), V(s * 0.62f, 0.06f + bend + face * 0.001f, 0.04f), V(0, 0.01f, 0), 12, 5, 0, 0, 0);
            Body(new[] { (0.31f, 0.05f, 0.022f, 0.022f, 0.022f), (0.24f, 0.05f, 0.036f, 0.036f, 0.036f), (0.12f, 0.05f, 0.030f, 0.028f, 0.030f), (0.02f, 0.05f, 0.006f, 0.006f, 0.006f) }, 8, 10); for (int i = v.Count - 9 * 10 - 2; i < v.Count; i++) v[i] += V(s * 0.20f, 0, 0); for (int b = 0; b < 3; b++) { float a = b * 2.094f + s; var m = V(s * 0.20f, 0.05f, 0.322f); var o = V(MathF.Sin(a), MathF.Cos(a), b == 1 ? -0.5f : 0); Fin(m + V(0.008f, 0, 0), m - V(0.008f, 0, 0), m + o * 0.10f + V(0.007f, 0, 0), m + o * 0.10f - V(0.007f, 0, 0), V(0, 0, 0), 3, 1, 0, 0); }
            Fin(V(s * 0.01f, 0.085f, -0.38f), V(s * 0.01f, 0.085f, -0.48f), V(s * 0.20f, 0.09f, -0.43f), V(s * 0.20f, 0.09f, -0.485f), V(0, 0, 0), 4, 2, 0, 0, 0);
        }
        Fin(V(0, 0.09f, -0.36f), V(0, 0.08f, -0.5f), V(0, 0.23f, -0.46f), V(0, 0.22f, -0.52f), V(0, 0, 0), 4, 3, 0, 0, 0);
    }
    void Bones()
    {
        var spine = new Vector3[17]; for (int i = 0; i < 17; i++) { float z = 0.22f - i * 0.045f; spine[i] = V(0.012f * MathF.Sin(i * 0.5f), 0.115f * MathF.Exp(-MathF.Max(0, -z) * 4) + 0.012f, z); Box(spine[i] + V(0, 0.012f, 0), V(0.006f, 0.022f, 0.010f), 0.75f); Box(spine[i], V(0.028f, 0.005f, 0.009f), 0.75f); } Tube(spine, 0.013f, 0.005f, 7, 0.75f);
        for (int i = 0; i < 11; i++) foreach (int s in new[] { -1, 1 }) { if (i == 4 && s > 0) continue; float z = 0.20f - i * 0.032f, big = MathF.Sin(MathF.PI * (0.25f + 0.62f * i / 10f)) * 0.125f; var p = new Vector3[8]; for (int j = 0; j < 8; j++) { float a = j / 7f * 2.35f; p[j] = V(s * (0.012f + big * MathF.Sin(a)), 0.118f - 0.13f * (1 - MathF.Cos(a)) * 0.58f, z - 0.03f * j / 7f); } Tube(p, 0.0065f, 0.0035f, 5, 0.75f); }
        Body(new[] { (0.27f, 0.07f, 0.055f, 0.05f, 0.045f), (0.33f, 0.07f, 0.062f, 0.045f, 0.04f), (0.40f, 0.055f, 0.038f, 0.022f, 0.02f), (0.5f, 0.03f, 0.010f, 0.008f, 0.008f) }, 12, 12, 0.75f); foreach (int s in new[] { -1, 1 }) Tube(new[] { V(s * 0.06f, 0.03f, 0.27f), V(s * 0.095f, 0.016f, 0.38f), V(s * 0.05f, 0.012f, 0.49f), V(s * 0.01f, 0.012f, 0.53f) }, 0.010f, 0.006f, 6, 0.75f);
    }

    public static ArrayMesh Of(SeaLife.Kind kind) { var m = new SeaLifeMesh(); switch (kind) { case SeaLife.Kind.Shoal: m.Fish(); break; case SeaLife.Kind.Turtle: m.Turtle(); break; case SeaLife.Kind.Manta: m.Manta(); break; case SeaLife.Kind.Shark: m.Shark(); break; case SeaLife.Kind.Whale: m.Whale(); break; default: m.Squid(); break; } return m.Done(); }
    void Fish()
    {
        Body(new[] { (0.5f, 0f, 0.004f, 0.005f, 0.005f), (0.36f, 0, 0.05f, 0.08f, 0.08f), (0.12f, 0, 0.07f, 0.135f, 0.14f), (-0.15f, 0, 0.045f, 0.10f, 0.10f), (-0.36f, 0, 0.012f, 0.03f, 0.03f) }, 5, 6);
        Fin(V(0, 0.02f, -0.34f), V(0, -0.02f, -0.34f), V(0, 0.16f, -0.5f), V(0, 0, -0.42f), V(0, 0, 0), 1, 1, 0.84f, 1); Fin(V(0, 0.02f, -0.34f), V(0, -0.02f, -0.34f), V(0, 0, -0.42f), V(0, -0.16f, -0.5f), V(0, 0, 0), 1, 1, 0.84f, 1);
        Fin(V(0, 0.12f, 0.12f), V(0, 0.08f, -0.18f), V(0, 0.21f, 0.0f), V(0, 0.12f, -0.22f), V(0, 0, 0), 1, 1, 0.4f, 0.6f);
    }
    void Shark()
    {
        Body(new[] { (0.5f, 0.012f, 0.004f, 0.004f, 0.004f), (0.46f, 0.010f, 0.030f, 0.020f, 0.022f), (0.38f, 0.004f, 0.056f, 0.044f, 0.048f), (0.26f, 0, 0.074f, 0.068f, 0.070f), (0.12f, 0, 0.082f, 0.083f, 0.080f), (-0.02f, 0, 0.074f, 0.080f, 0.074f), (-0.16f, 0.004f, 0.052f, 0.058f, 0.052f), (-0.28f, 0.008f, 0.030f, 0.034f, 0.030f), (-0.37f, 0.012f, 0.020f, 0.016f, 0.014f), (-0.42f, 0.014f, 0.006f, 0.014f, 0.012f) }, 26, 16);
        Fin(V(0, 0.075f, 0.10f), V(0, 0.072f, -0.03f), V(0, 0.192f, -0.035f), V(0, 0.182f, -0.065f), V(0, 0.012f, 0.012f), 5, 3, 0.45f, 0.55f);   // the fin that cuts the surface
        Fin(V(0, 0.028f, -0.25f), V(0, 0.026f, -0.285f), V(0, 0.05f, -0.29f), V(0, 0.046f, -0.305f), V(0, 0, 0), 2, 1, 0.78f, 0.8f); Fin(V(0, -0.02f, -0.26f), V(0, -0.018f, -0.29f), V(0, -0.042f, -0.30f), V(0, -0.038f, -0.31f), V(0, 0, 0), 2, 1, 0.78f, 0.8f);
        foreach (int s in new[] { -1, 1 }) { Fin(V(s * 0.062f, -0.035f, 0.21f), V(s * 0.062f, -0.04f, 0.10f), V(s * 0.235f, -0.105f, 0.05f), V(s * 0.225f, -0.105f, 0.03f), V(s * 0.01f, 0.012f, 0.018f), 5, 3, 0.3f, 0.35f); Fin(V(s * 0.03f, -0.045f, -0.13f), V(s * 0.03f, -0.04f, -0.18f), V(s * 0.075f, -0.075f, -0.19f), V(s * 0.07f, -0.072f, -0.2f), V(0, 0, 0), 2, 1, 0.65f, 0.7f); Eye(V(s * 0.044f, 0.014f, 0.405f), 0.0075f, 0.1f); }
        Fin(V(0, 0.03f, -0.385f), V(0, 0.004f, -0.415f), V(0, 0.155f, -0.5f), V(0, 0.14f, -0.515f), V(0, -0.006f, 0.012f), 5, 2, 0.89f, 1); Fin(V(0, 0.02f, -0.385f), V(0, 0.01f, -0.415f), V(0, -0.095f, -0.465f), V(0, -0.088f, -0.48f), V(0, 0.005f, 0.012f), 5, 2, 0.89f, 0.97f);
    }
    void Whale()
    {   // a humpback: long arms, a small fin far back, flukes that lie flat
        Body(new[] { (0.5f, -0.014f, 0.026f, 0.010f, 0.024f), (0.45f, -0.012f, 0.058f, 0.026f, 0.056f), (0.34f, -0.006f, 0.084f, 0.046f, 0.092f), (0.20f, 0, 0.100f, 0.074f, 0.108f), (0.04f, 0, 0.100f, 0.086f, 0.098f), (-0.12f, 0.004f, 0.076f, 0.074f, 0.070f), (-0.26f, 0.008f, 0.044f, 0.052f, 0.042f), (-0.38f, 0.010f, 0.020f, 0.028f, 0.022f), (-0.45f, 0.010f, 0.010f, 0.012f, 0.010f) }, 26, 18);
        foreach (int s in new[] { -1, 1 })
        {
            Fin(V(s * 0.085f, -0.05f, 0.25f), V(s * 0.085f, -0.055f, 0.17f), V(s * 0.27f, -0.15f, 0.06f), V(s * 0.26f, -0.15f, 0.035f), V(s * 0.02f, 0.01f, 0.03f), 7, 3, 0.25f, 0.3f, 0.75f);
            Fin(V(0, 0.012f, -0.415f), V(0, 0.010f, -0.475f), V(s * 0.155f, 0.012f, -0.5f), V(s * 0.150f, 0.012f, -0.515f), V(s * 0.01f, 0, 0.022f), 6, 3, 0.92f, 1); Eye(V(s * 0.083f, -0.022f, 0.315f), 0.006f, 0.2f);
        }
        Fin(V(0, 0.078f, -0.10f), V(0, 0.055f, -0.21f), V(0, 0.105f, -0.165f), V(0, 0.09f, -0.195f), V(0, 0.004f, 0), 3, 2, 0.6f, 0.68f);
    }
    void Turtle()
    {
        Body(new[] { (0.24f, 0.0f, 0.03f, 0.02f, 0.015f), (0.19f, 0.004f, 0.17f, 0.07f, 0.035f), (0.05f, 0.006f, 0.255f, 0.125f, 0.05f), (-0.12f, 0.004f, 0.235f, 0.115f, 0.048f), (-0.28f, 0, 0.13f, 0.055f, 0.03f), (-0.37f, -0.004f, 0.015f, 0.01f, 0.008f) }, 12, 16, 0.75f);
        Body(new[] { (0.5f, 0.012f, 0.012f, 0.012f, 0.02f), (0.46f, 0.016f, 0.048f, 0.040f, 0.038f), (0.38f, 0.016f, 0.060f, 0.052f, 0.046f), (0.30f, 0.008f, 0.045f, 0.036f, 0.036f), (0.16f, 0, 0.06f, 0.04f, 0.036f) }, 7, 10);
        foreach (int s in new[] { -1, 1 }) { Fin(V(s * 0.15f, 0, 0.2f), V(s * 0.18f, -0.005f, 0.08f), V(s * 0.56f, -0.04f, -0.09f), V(s * 0.53f, -0.04f, -0.13f), V(s * 0.04f, 0, 0.07f), 7, 2, 0, 1); Fin(V(s * 0.12f, -0.01f, -0.24f), V(s * 0.07f, -0.01f, -0.31f), V(s * 0.24f, -0.02f, -0.42f), V(s * 0.17f, -0.02f, -0.46f), V(0, 0, 0), 3, 1, 0, 0.3f); Eye(V(s * 0.052f, 0.03f, 0.43f), 0.011f, 0); }
    }
    void Manta()
    {   // wings with a curved front edge, thick in the middle
        int rows = 14, cols = 24, first = v.Count; for (int face = 0; face < 2; face++) for (int j = 0; j <= cols; j++) for (int i = 0; i <= rows; i++)
                { float x = j / (float)cols * 2 - 1, q = MathF.Abs(x), t = i / (float)rows, front = 0.30f - 0.10f * q - 0.42f * q * q * q, back = -0.24f - 0.05f * MathF.Exp(-60 * q * q) + 0.20f * MathF.Sin(MathF.PI * MathF.Min(1, q * 1.15f)) - 0.02f * q; if (q > 0.98f) back = front - 0.02f; float z = Num.Lerp(front, back, t), thick = 0.085f * MathF.Exp(-9 * q * q) * MathF.Pow(MathF.Sin(MathF.PI * Num.Lerp(0.06f, 0.97f, MathF.Sqrt(t))), 0.8f) + 0.006f * (1 - q) * MathF.Sin(MathF.PI * t); Add(V(x * 0.98f, face == 0 ? thick : -0.6f * thick, z), 0.75f, q); }
        int w = rows + 1, half = w * (cols + 1); for (int face = 0; face < 2; face++) for (int j = 0; j < cols; j++) for (int i = 0; i < rows; i++) { int o = first + face * half + j * w + i; if (face == 0) Quad(o, o + w, o + 1, o + w + 1); else Quad(o, o + 1, o + w, o + w + 1); }
        foreach (int s in new[] { -1, 1 }) { Fin(V(s * 0.10f, 0.01f, 0.27f), V(s * 0.155f, 0.0f, 0.24f), V(s * 0.10f, -0.03f, 0.42f), V(s * 0.125f, -0.035f, 0.41f), V(s * 0.015f, 0, 0), 4, 1, 0, 0); Eye(V(s * 0.165f, 0.012f, 0.245f), 0.012f, 0); }
        Body(new[] { (-0.26f, 0.004f, 0.012f, 0.012f, 0.010f), (-0.5f, 0.004f, 0.005f, 0.005f, 0.005f), (-0.78f, 0.002f, 0.002f, 0.002f, 0.002f) }, 6, 4);
    }
    void Squid()
    {   // it swims with the point of its mantle first; the head and the arms trail behind
        Body(new[] { (0.5f, 0f, 0.004f, 0.004f, 0.004f), (0.44f, 0, 0.022f, 0.021f, 0.021f), (0.30f, 0, 0.050f, 0.048f, 0.048f), (0.14f, 0, 0.062f, 0.060f, 0.060f), (0.04f, 0, 0.058f, 0.056f, 0.056f), (0.022f, 0, 0.040f, 0.038f, 0.038f), (0.0f, 0, 0.040f, 0.036f, 0.036f), (-0.04f, 0, 0.044f, 0.036f, 0.036f), (-0.08f, 0, 0.030f, 0.028f, 0.028f) }, 24, 14);
        foreach (int s in new[] { -1, 1 }) { Fin(V(0, 0.004f, 0.49f), V(s * 0.03f, 0.004f, 0.30f), V(s * 0.12f, 0.004f, 0.38f), V(s * 0.09f, 0.004f, 0.31f), V(0, 0, 0.03f), 4, 4, 0.1f, 0.9f); Eye(V(s * 0.040f, 0.004f, -0.028f), 0.016f, 0, 9); }
        for (int k = 0; k < 10; k++)
        {   // eight arms, and two long feelers with a club at the end
            bool feeler = k >= 8; float a = feeler ? (k == 8 ? 1.4f : -1.4f) : (k + 0.5f) * Num.Tau / 8, len = feeler ? 0.62f : 0.33f, r0 = feeler ? 0.008f : 0.0165f; int steps = feeler ? 18 : 12, sides = 5, last = -1; var o = V(MathF.Sin(a), MathF.Cos(a), 0);
            for (int s = 0; s <= steps; s++) { float t = s / (float)steps, r = feeler ? r0 * (t > 0.84f ? 1 + 1.7f * MathF.Sin(MathF.PI * (t - 0.84f) / 0.16f) : 1 - 0.25f * t) : r0 * (1 - 0.92f * t), wide = 0.020f + (feeler ? 0.025f : 0.055f) * MathF.Sin(1.9f * t); var mid = o * wide + V(0, 0, -0.07f - len * t); int now = v.Count; for (int q = 0; q < sides; q++) { float b = q * Num.Tau / sides; Add(mid + V(MathF.Cos(b), MathF.Sin(b), 0) * r, 0.75f, t, 1, k / 10f); } if (last >= 0) for (int q = 0; q < sides; q++) { int q1 = (q + 1) % sides; Quad(last + q, last + q1, now + q, now + q1); } last = now; }
        }
    }
}
