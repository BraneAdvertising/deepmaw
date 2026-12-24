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
