using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw;

/// <summary>The shapes of the plants and rocks (web: js/flora_models.js), built once at the start. Each corner carries four numbers for shaders/plants/plant.gdshader in CUSTOM0: what it is, and
/// 0 trunk: -; 1 leaf card: half size, corner u, v (turns to the eye; the normal is the way out of the crown); 2 bough: half width with sign, place along it, slope (turns about its own axis); 3 heart of a crown;
/// 4 rock. Which leaves a card shows is in the first number too: 1 oak, 1.5 small leaves.</summary>
public sealed class PlantMeshes
{
    readonly List<Vector3> v = new(), n = new(); readonly List<Color> c = new(); readonly List<float> f = new();
    static Color Hex(uint h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f).SrgbToLinear();
    static Color Dim(Color k, float s) => new(k.R * s, k.G * s, k.B * s);
    void Add(Vector3 p, Vector3 q, Color k, float a, float b = 0, float d = 0, float e = 0) { v.Add(p); n.Add(q); c.Add(k); f.Add(a); f.Add(b); f.Add(d); f.Add(e); }
    sealed class Dice { uint s; public Dice(uint x) { s = x; } public float Next() { s = s * 1664525 + 1013904223; return s / 4294967296f; } }

    public ArrayMesh Mesh()
    {
        var at = new Dictionary<(Vector3, Vector3, Color, Vector4), int>(); var ix = new int[v.Count]; var keep = new List<int>();
        for (int i = 0; i < v.Count; i++) { var key = (v[i], n[i], c[i], new Vector4(f[4 * i], f[4 * i + 1], f[4 * i + 2], f[4 * i + 3])); if (!at.TryGetValue(key, out int j)) { at[key] = j = keep.Count; keep.Add(i); } ix[i] = j; }
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = keep.Select(i => v[i]).ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = keep.Select(i => n[i]).ToArray(); a[(int)Godot.Mesh.ArrayType.Color] = keep.Select(i => c[i]).ToArray();
        a[(int)Godot.Mesh.ArrayType.Custom0] = keep.SelectMany(i => new[] { f[4 * i], f[4 * i + 1], f[4 * i + 2], f[4 * i + 3] }).ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.Surface(Godot.Mesh.PrimitiveType.Triangles, a, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); return m;
    }
    public int Triangles => v.Count / 3;

    void Tube(Vector3 a, Vector3 b, float r0, float r1, Color k, int seg, float kind = 0, float s0 = 1, float s1 = 1)
    {
        var d = (b - a).Normalized(); var x = d.Cross(MathF.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); var z = x.Cross(d);
        for (int i = 0; i < seg; i++) { float p = i * MathF.Tau / seg, q = (i + 1) * MathF.Tau / seg; Vector3 u = x * MathF.Cos(p) + z * MathF.Sin(p), w = x * MathF.Cos(q) + z * MathF.Sin(q); Color k0 = Dim(k, s0), k1 = Dim(k, s1); Add(a + u * r0, u, k0, kind); Add(b + u * r1, u, k1, kind); Add(b + w * r1, w, k1, kind); Add(a + u * r0, u, k0, kind); Add(b + w * r1, w, k1, kind); Add(a + w * r0, w, k0, kind); }
    }
    void Bough(float az, float y, float L, float s0, float k, float w, Color col, float sh, int segs, float r0 = 0.05f, float ny = 0.5f)
    {
        float dx = MathF.Sin(az), dz = MathF.Cos(az); var nn = new Vector3(dx, ny, dz).Normalized();
        void P(float t, float e, float q) { float r = r0 + L * t, h = y + L * (s0 * t + k * t * t), hw = w * q; Add(new Vector3(dx * r - dz * hw * e, h, dz * r + dx * hw * e), nn, Dim(col, sh * (0.5f + 0.62f * t)), 2, hw * e, t, s0 + 2 * k * t); }
        if (segs == 1) { P(0, -1, 1.12f); P(0, 1, 1.12f); P(1.08f, 1, 1e-4f); } else { P(0, -1, 1); P(0, 1, 1); P(0.5f, 1, 1); P(0, -1, 1); P(0.5f, 1, 1); P(0.5f, -1, 1); P(0.5f, -1, 1); P(0.5f, 1, 1); P(1.08f, 1, 1e-4f); }
    }
    /// <summary>A fir, 10.4 m: whorls of boughs that hang below and rise above, a dark heart, a leader on top.</summary>
    public static PlantMeshes Fir(bool far)
    {
        var m = new PlantMeshes(); var r = new Dice(911); const float H = 10.3f, y0 = 1.15f; Color[] G = { Hex(0x3c5236), Hex(0x334a34), Hex(0x465c38) }; var wood = Hex(0x54483d);
        m.Tube(Vector3.Zero, new Vector3(0, H - 0.4f, 0), 0.27f, 0.025f, wood, far ? 4 : 6, 0, 1, 0.4f); m.Tube(new Vector3(0, y0, 0), new Vector3(0, H - 0.7f, 0), far ? 0.72f : 0.55f, 0.02f, Hex(0x223024), far ? 4 : 5, 3, 0.5f, 0.95f);
        int lv = far ? 9 : 14; for (int i = 0; i < lv; i++)
        {
            float t = (i + (far ? 0.2f : 0)) / (lv - 0.6f), y = y0 + (H - y0 - 0.5f) * MathF.Pow(t, 0.84f), R = 2.6f * MathF.Pow(1 - t * 0.93f, 0.86f) * (i > 0 ? 1 : 0.8f), a0 = i * 2.39996f + r.Next(); int n = far ? (i < 7 ? 5 : 4) : i < 5 ? 6 : i < 11 ? 5 : 3;
            for (int k = 0; k < n; k++) { float L = R * (0.74f + 0.46f * r.Next()), q = r.Next(); m.Bough(a0 + (k + 0.45f * (r.Next() - 0.5f)) / n * MathF.Tau, y + (r.Next() - 0.5f) * 0.45f, L, -0.62f + 1.05f * t + 0.2f * (q - 0.5f), 0.3f - 0.12f * t, MathF.Min(L * (far ? 0.58f : 0.48f), 1) + 0.06f, G[(i + k) % 3], (0.72f + 0.42f * t) * (0.86f + 0.3f * r.Next()), far || i > 9 ? 1 : 2, 0.05f, 0.35f + 0.3f * r.Next()); }
        }
        m.Bough(0.4f, H - 1, 0.13f, 8.4f, 0, 0.17f, G[2], 1.1f, 1, 0.01f, 1.2f); return m;
    }
    static (Vector3, Vector3) CardBasis(Vector3 d) { var a = (MathF.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(d).Normalized(); return (a, d.Cross(a)); }
    void Card(Vector3 p, Vector3 d, float h, Color col, float sh, float kind)
    {
        var (A, B) = CardBasis(d); var k = Dim(col, sh); void P(float u, float w) => Add(p + h * (A * u + B * w), d, k, kind, h, u, w); P(-1, -1); P(1, -1); P(1, 1); P(-1, -1); P(1, 1); P(-1, 1);
    }
    /// <summary>What a broadleaf crown is made of: radius, height of its middle, half height, clumps, size of a clump as a share of the radius, leaf cards.</summary>
    readonly record struct Crown(float R, float Y, float Ry, int Clumps, float Size, int Cards, int FarCards, Color[] Cols, uint Seed, float Kind = 1, float Big = 1, float Flat = 0.45f, float Heart = 0.4f, uint HeartCol = 0x2c3a22) { public bool Bare { get; init; } }
    List<(Vector3 p, float r)> Leaves(Crown o, bool far)
    {
        var r = new Dice(o.Seed * 6007 + 11); var B = new List<(Vector3 p, float r, int c)>();
        for (int i = 0; i < o.Clumps; i++) { float u = 0.92f - (1.92f - o.Flat) * (i + 0.5f) / o.Clumps, a = i * 2.39996f + r.Next() * 0.9f, h = MathF.Sqrt(MathF.Max(0, 1 - u * u)), q = 0.5f + 0.24f * r.Next(); var p = new Vector3(MathF.Cos(a) * h * o.R * q, o.Y + u * o.Ry * (0.56f + 0.16f * r.Next()), MathF.Sin(a) * h * o.R * q); B.Add((p, o.R * o.Size * (0.78f + 0.5f * r.Next()), i % o.Cols.Length)); }
        if (!o.Bare) { int g = far ? 5 : 7, hs = far ? 3 : 4; var mid = new Vector3(0, o.Y, 0); var ext = new Vector3(o.R * o.Heart, o.Ry * o.Heart * 0.92f, o.R * o.Heart); Vector3 S(int i, int j) { float th = j * MathF.PI / hs, ph = i * MathF.Tau / g; return new Vector3(MathF.Sin(th) * MathF.Cos(ph), MathF.Cos(th), MathF.Sin(th) * MathF.Sin(ph)); } void P(Vector3 d) => Add(mid + d * ext, d, Dim(Hex(o.HeartCol), 0.9f + 0.2f * d.Y), 3); for (int j = 0; j < hs; j++) for (int i = 0; i < g; i++) { if (j > 0) { P(S(i, j)); P(S(i + 1, j)); P(S(i, j + 1)); } if (j < hs - 1) { P(S(i + 1, j)); P(S(i + 1, j + 1)); P(S(i, j + 1)); } } }
        var L = new List<(Vector3 p, Vector3 d, Vector3 g, float gl, int c)>();
        foreach (var b in B) for (int i = 0; i < 46; i++)
            {
                float uy = 1 - 2 * (i + 0.5f) / 46, a = i * 2.39996f + b.p.X, h = MathF.Sqrt(1 - uy * uy); var d = new Vector3(MathF.Cos(a) * h, uy, MathF.Sin(a) * h); float q = b.r * (0.72f + 0.34f * r.Next()); var p = b.p + d * q * new Vector3(1, 0.86f, 1);
                bool hid = false; foreach (var e in B) if (e.p != b.p && ((p - e.p) / new Vector3(1, 0.86f, 1)).Length() < e.r * 0.7f) { hid = true; break; }
                var g = new Vector3(p.X / o.R, (p.Y - o.Y) / o.Ry, p.Z / o.R); float gl = g.Length(); if (!hid && gl >= 0.42f) L.Add((p, d, g, gl, b.c));
            }
        for (int i = L.Count - 1; i > 0; i--) { int j = (int)(r.Next() * (i + 1)); (L[i], L[j]) = (L[j], L[i]); }
        int n = Math.Min(L.Count, far ? o.FarCards : o.Cards); float h0 = o.Big * o.R * 2.1f / MathF.Sqrt(n);
        for (int i = 0; i < n; i++) { var (p, d, g, gl, cl) = L[i]; var e = (d * 0.45f + g / gl * 0.55f + new Vector3(0, 0.12f, 0)).Normalized(); Card(p, e, h0 * (0.74f + 0.5f * r.Next()), o.Cols[cl], (0.36f + 0.4f * MathF.Min(1, gl) + 0.3f * MathF.Max(0, 0.5f + 0.5f * g.Y)) * (0.82f + 0.34f * r.Next()), o.Kind); }
        return B.Select(b => (b.p, b.r)).ToList();
    }
    void Stem(float H, float r0, float r1, List<(Vector3 p, float r)> B, int limbs, bool far, Color wood)
    {
        Tube(Vector3.Zero, new Vector3(0, H, 0), r0, r1, wood, far ? 4 : 7); if (far) return; if (limbs > 0) Tube(new Vector3(0, -0.05f * r0, 0), new Vector3(0, r0 * 1.65f, 0), r0 * 1.65f, r0 * 0.98f, wood, 7);
        int i = 0; foreach (var b in B.OrderByDescending(b => b.r).Take(limbs)) { Tube(new Vector3(0, H * (0.74f + 0.22f * i / limbs), 0), new Vector3(b.p.X * 0.86f, b.p.Y - b.r * 0.1f, b.p.Z * 0.86f), r1 * 0.8f, r1 * 0.3f, wood, 4); i++; }
    }
    /// <summary>A plant of a dozen to thirty triangles for where it is lower than about a dozen points of the picture: the same generator, the same colours and the same share of leaf, in fewer and larger cards. 0 fir, 1 oak, 2 birch, 3 bush, 4 palm.</summary>
    public static PlantMeshes Speck(int kind)
    {
        var m = new PlantMeshes(); switch (kind)
        {
            case 1: m.Tube(Vector3.Zero, new Vector3(0, 4.3f, 0), 0.3f, 0.2f, Hex(0x4d4a44), 3); m.Leaves(new Crown(2.75f, 4.95f, 2.35f, 9, 0.42f, 9, 9, Oaks, 5) { Bare = true }, true); break;
            case 2: m.Tube(Vector3.Zero, new Vector3(0, 2.9f, 0), 0.1f, 0.06f, Hex(0xa9a69c), 3); m.Leaves(new Crown(1.25f, 2.95f, 1.35f, 8, 0.4f, 7, 7, Birches, 3, 1.5f, 0.95f) { Bare = true }, true); break;
            case 3: m.Leaves(new Crown(0.86f, 0.5f, 0.62f, 6, 0.5f, 7, 7, Hedge, 7, 1.5f, 0.95f, 0.8f) { Bare = true }, true); break;
            case 4: { var r = new Dice(77); m.Tube(Vector3.Zero, new Vector3(0, 7, 0), 0.24f, 0.15f, Hex(0x7a6a52), 3); Color[] G = { Hex(0x5f7a34), Hex(0x4f6a2e), Hex(0x72883f) }; for (int i = 0; i < 7; i++) m.Bough(i * 2.39996f, 6.9f, 2.9f, 0.7f - 0.14f * i, -0.62f, 0.95f, G[i % 3], 1.05f, 1, 0.02f, 1.1f); break; }
            default: { var r = new Dice(911); Color[] G = { Hex(0x3c5236), Hex(0x334a34), Hex(0x465c38) }; m.Tube(Vector3.Zero, new Vector3(0, 9.8f, 0), 0.95f, 0.02f, Hex(0x2b3d2c), 3, 3, 0.6f, 1);
                for (int i = 0; i < 5; i++) { float t = i / 5f, y = 1.4f + 8 * MathF.Pow(t, 0.9f), R = 2.6f * MathF.Pow(1 - t * 0.9f, 0.86f); for (int k = 0; k < 4; k++) m.Bough(i * 2.39996f + k * MathF.Tau / 4, y, R, -0.55f + t, 0.25f, MathF.Min(R * 0.8f, 1.7f), G[(i + k) % 3], 0.78f + 0.4f * t, 1, 0.05f, 0.5f); } break; }
        }
        return m;
    }
    static readonly Color[] Oaks = { Hex(0x5a7038), Hex(0x4d6632), Hex(0x667a3e), Hex(0x465c30) }, Birches = { Hex(0x7a8c48), Hex(0x6c8242), Hex(0x88964e) }, Hedge = { Hex(0x4c6236), Hex(0x587040), Hex(0x425731) };
    public static PlantMeshes Oak(bool far) { var m = new PlantMeshes(); m.Stem(4.3f, 0.29f, 0.17f, m.Leaves(new Crown(2.75f, 4.95f, 2.35f, 9, 0.42f, 118, 38, Oaks, 5), far), 4, far, Hex(0x4d4a44)); return m; }
    /// <summary>A palm, 8 m, for the islands far out: a ringed stem, a head of hanging fronds.</summary>
    public static PlantMeshes Palm()
    {
        var m = new PlantMeshes(); var r = new Dice(77); var wood = Hex(0x7a6a52); m.Tube(Vector3.Zero, new Vector3(0, 7, 0), 0.24f, 0.13f, wood, 5); Color[] G = { Hex(0x5f7a34), Hex(0x4f6a2e), Hex(0x72883f) };
        for (int i = 0; i < 13; i++) m.Bough(i * 2.39996f, 6.9f, 2.7f + 0.7f * r.Next(), 0.75f - 0.075f * i, -0.62f, 0.62f, G[i % 3], 0.95f + 0.2f * r.Next(), 2, 0.02f, 1.1f); return m;
    }
    public static PlantMeshes Birch(bool far) { var m = new PlantMeshes(); m.Stem(2.9f, 0.085f, 0.045f, m.Leaves(new Crown(1.25f, 2.95f, 1.35f, 8, 0.4f, 64, 20, Birches, 3, 1.5f, 0.95f, 0.45f, 0.3f, 0x4a5a2c), far), 0, far, Hex(0xa9a69c)); return m; }
    public static PlantMeshes Bush(bool far) { var m = new PlantMeshes(); m.Leaves(new Crown(0.86f, 0.5f, 0.62f, 6, 0.5f, 52, 18, Hedge, 7, 1.5f, 0.95f, 0.8f, 0.34f, 0x35472a), far); return m; }
}
