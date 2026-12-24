using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The shapes of the reef, built once in code. Vertex colour: r how pale the tip is, g how much it sways, b darkness between the branches (1 open, 0 deep inside).</summary>
public sealed class CoralMesh
{
    readonly List<Vector3> v = new(), n = new(); readonly List<Color> c = new(); readonly List<int> ix = new();
    int Add(Vector3 p, Vector3 normal, float tip = 0, float sway = 0, float open = 1) { v.Add(p); n.Add(normal.Normalized()); c.Add(new Color(tip, sway, open)); return v.Count - 1; }
    void Quad(int a, int b, int d, int e) { ix.Add(a); ix.Add(b); ix.Add(d); ix.Add(b); ix.Add(e); ix.Add(d); }
    ArrayMesh Done() { var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m; }

    /// <summary>A bent, tapering branch; returns where it ends and where it points.</summary>
    (Vector3, Vector3) Limb(Vector3 from, Vector3 dir, Vector3 pull, float len, float r0, float r1, int sides, int steps, float tip0, float tip1, float sway0 = 0, float sway1 = 0, float open0 = 1, bool cap = true)
    {
        dir = dir.Normalized(); var side = dir.Cross(MathF.Abs(dir.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); int last = -1; var p = from;
        for (int s = 0; s <= steps; s++)
        {
            float t = s / (float)steps, r = Num.Lerp(r0, r1, t); var up = dir.Cross(side).Normalized(); int first = v.Count;
            for (int k = 0; k < sides; k++) { float a = k * Num.Tau / sides; var o = side * MathF.Cos(a) + up * MathF.Sin(a); Add(p + o * r, o, Num.Lerp(tip0, tip1, t), Num.Lerp(sway0, sway1, t), Num.Lerp(open0, 1, t)); }
            if (last >= 0) for (int k = 0; k < sides; k++) { int k1 = (k + 1) % sides; Quad(last + k, first + k, last + k1, first + k1); }
            last = first; if (s < steps) { p += dir * (len / steps); dir = (dir + pull / steps).Normalized(); side = (side - dir * side.Dot(dir)).Normalized(); }
        }
        if (cap) { int top = Add(p + dir * r1 * 0.7f, dir, tip1, sway1); for (int k = 0; k < sides; k++) { ix.Add(last + k); ix.Add(top); ix.Add(last + (k + 1) % sides); } }
        return (p, dir);
    }
    public static ArrayMesh Of(Reef.Kind kind) { var m = new CoralMesh(); var r = new Rng(77u + (uint)kind); switch (kind) { case Reef.Kind.Head: m.Dome(34, 11); break; case Reef.Kind.Rubble: m.Ball(9, 6, new Vector3(0.6f, 0.34f, 0.5f), 0.35f, 3, 0.1f); break; case Reef.Kind.Branch: m.Staghorn(r); break; case Reef.Kind.Table: m.Table(r); break; case Reef.Kind.Brain: m.Ball(24, 13, new Vector3(0.5f, 0.4f, 0.5f), 0.12f, 5, 0.12f); break; case Reef.Kind.Fan: m.Fan(r); break; case Reef.Kind.Sponge: m.Sponge(r); break; case Reef.Kind.Kelp: m.Kelp(r, 46, 3); break; case Reef.Kind.Grass: m.Grass(r, 46, 2); break; default: m.Anemone(r); break; } return m.Done(); }

    /// <summary>The same thing seen from afar: a few flat pieces with the outline and the colours of the near shape.</summary>
    public static ArrayMesh Far(Reef.Kind kind)
    {
        var m = new CoralMesh(); var r = new Rng(77u + (uint)kind); switch (kind)
        {
            case Reef.Kind.Head: m.Dome(13, 4); break; case Reef.Kind.Brain: m.Ball(7, 3, new Vector3(0.5f, 0.4f, 0.5f), 0.12f, 5, 0.12f); break; case Reef.Kind.Rubble: m.Ball(5, 2, new Vector3(0.6f, 0.34f, 0.5f), 0.2f, 3, 0.1f); break;
            case Reef.Kind.Table: m.Disc(9, 0.56f, 0.36f, 0.03f); m.Disc(7, 0.36f, 0.24f, -0.14f); break;
            case Reef.Kind.Kelp: m.Kelp(r, 14, 1); break; case Reef.Kind.Grass: m.Grass(r, 11, 1); break;
            case Reef.Kind.Soft: m.Ball(6, 2, new Vector3(0.24f, 0.36f, 0.24f), 0.1f, 2, 0); break;
            case Reef.Kind.Fan: for (int i = 0; i < 7; i++) { float a = (i - 3) * 0.27f; m.Limb(new Vector3(MathF.Sin(a) * 0.12f, 0.02f, 0), new Vector3(MathF.Sin(a), MathF.Cos(a), 0), Vector3.Zero, 0.72f, 0.03f, 0.022f, 3, 1, 0, 0.4f, 0, 0.3f, 1, false); } break;
            case Reef.Kind.Sponge: for (int i = 0; i < 4; i++) { float a = i * 1.7f, d = i == 0 ? 0 : 0.14f; m.Limb(new Vector3(MathF.Cos(a) * d, -0.03f, MathF.Sin(a) * d), new Vector3(MathF.Cos(a) * 0.25f, 1, MathF.Sin(a) * 0.25f), Vector3.Zero, r.Range(0.35f, 0.75f), 0.05f, 0.065f, 4, 1, 0, 0.6f, 0, 0, 0.5f, false); } break;
            default: for (int i = 0; i < 9; i++) { float a = i * 2.4f, t = 0.25f + 0.09f * i; m.Limb(new Vector3(0, 0, 0), new Vector3(MathF.Cos(a) * t, 1, MathF.Sin(a) * t), new Vector3(0, 0.4f, 0), r.Range(0.38f, 0.56f), 0.065f, 0.045f, 3, 1, 0, 0.6f, 0, 0, 0.35f, false); } break;
        }
        return m.Done();
    }
    /// <summary>A ribbon that starts at p, runs along dir and droops; w: its width across.</summary>
    void Leaf(Vector3 p, Vector3 dir, Vector3 wide, float len, float droop, int steps, float sway0, float sway1, float open0)
    {
        var no = dir.Cross(wide).Normalized(); int last = -1; for (int s = 0; s <= steps; s++) { float t = s / (float)steps, k = steps == 1 ? 1 - 0.75f * t : MathF.Sin(MathF.PI * (0.18f + 0.78f * t)); var c = p + dir * (len * t) + new Vector3(0, -droop * t * t, 0); int a = Add(c - wide * k, no, t, Num.Lerp(sway0, sway1, t), Num.Lerp(open0, 1, t)); Add(c + wide * k, no, t, Num.Lerp(sway0, sway1, t), Num.Lerp(open0, 1, t)); if (last >= 0) Quad(last, a, last + 1, a + 1); last = a; }
    }
    /// <summary>One plant of height 1 (the view stretches it): a thin stem with blades all the way up, thickest at the top.</summary>
    void Kelp(Rng r, int blades, int steps)
    {
        Limb(Vector3.Zero, Vector3.Up, Vector3.Zero, 1, 0.013f, 0.008f, 3, steps == 1 ? 3 : 9, 0, 0, 0, 1, 0.5f, false);
        for (int i = 0; i < blades; i++) { float h = 0.06f + 0.92f * MathF.Pow((i + 0.5f) / blades, 0.8f), a = i * 2.4f + r.Range(-0.4f, 0.4f), len = r.Range(0.5f, 0.95f) * (steps == 1 ? 1.25f : 1); float rise = r.Range(0.02f, 0.09f), tilt = r.Range(-1, 1); var d = new Vector3(MathF.Cos(a), rise, MathF.Sin(a)); Leaf(new Vector3(0, h, 0), d, new Vector3(-d.Z * 0.028f * tilt, 0.0042f, d.X * 0.028f * tilt) * (steps == 1 ? 1.8f : 1), len * 0.8f, rise * r.Range(0.6f, 1.9f), steps, h, h, 0.65f); }
    }
    void Grass(Rng r, int blades, int steps) { for (int i = 0; i < blades; i++) { float a = r.Range(0, Num.Tau), d = 0.7f * MathF.Sqrt(r.Next()), b = r.Range(0, Num.Tau), h = r.Range(0.25f, 0.7f), w = steps == 1 ? 0.017f : 0.0075f; Leaf(new Vector3(MathF.Cos(a) * d, 0, MathF.Sin(a) * d), new Vector3(MathF.Cos(b) * 0.35f, 1, MathF.Sin(b) * 0.35f), new Vector3(-MathF.Sin(b) * w, 0, MathF.Cos(b) * w), h, 0.05f, steps, 0, 0.7f, 0.35f); } }
    void Disc(int around, float rad, float y, float cx) { int c0 = Add(new Vector3(cx, y - 0.02f, 0), Vector3.Up); for (int i = 0; i < around; i++) { float a = i * Num.Tau / around, w = rad * (1 + 0.13f * MathF.Sin(3 * a + rad * 9)); Add(new Vector3(cx + MathF.Cos(a) * w, y + 0.04f, MathF.Sin(a) * w), new Vector3(-MathF.Cos(a) * 0.15f, 1, -MathF.Sin(a) * 0.15f), 0.5f); } for (int i = 0; i < around; i++) { ix.Add(c0); ix.Add(c0 + 1 + i); ix.Add(c0 + 1 + (i + 1) % around); } }

    void Dome(int around, int rings)
    {
        for (int j = 0; j <= rings; j++) for (int i = 0; i < around; i++)
            {
                float t = MathF.Pow(j / (float)rings, 0.62f), a = i * Num.Tau / around, x = MathF.Cos(a) * t, z = MathF.Sin(a) * t; const float e = 0.03f; float w = 1 + t * t * (0.12f * MathF.Sin(3 * a + 1) + 0.08f * MathF.Sin(5 * a) + 0.05f * MathF.Sin(9 * a + 2)), h = Reef.HeadY(x * 0.995f, z * 0.995f);
                Add(new Vector3(x * w, h, z * w), new Vector3(Reef.HeadY((x - e) * 0.97f, z * 0.97f) - Reef.HeadY((x + e) * 0.97f, z * 0.97f), 2 * e, Reef.HeadY(x * 0.97f, (z - e) * 0.97f) - Reef.HeadY(x * 0.97f, (z + e) * 0.97f)), 0, 0, Num.Lerp(1, 0.45f, Num.Smooth(0.85f, 1, t)));
            }
        for (int j = 0; j < rings; j++) for (int i = 0; i < around; i++) { int i1 = (i + 1) % around, a = j * around, b = a + around; Quad(a + i, a + i1, b + i, b + i1); }
    }
    void Ball(int around, int rings, Vector3 size, float rough, float seed, float sink)
    {
        Vector3 At(float a, float b) { var o = new Vector3(MathF.Cos(a) * MathF.Sin(b), MathF.Cos(b), MathF.Sin(a) * MathF.Sin(b)); float k = 1 + rough * (MathF.Sin(o.X * 5 + seed) * MathF.Sin(o.Z * 4.3f - seed) + 0.5f * MathF.Sin(o.X * 9 + o.Y * 8) * MathF.Sin(o.Z * 10 + seed)); return new Vector3(o.X * size.X, o.Y * size.Y, o.Z * size.Z) * k - new Vector3(0, sink * 0.5f, 0); }
        for (int j = 0; j <= rings; j++) for (int i = 0; i < around; i++) { float a = i * Num.Tau / around, b = MathF.Max(0.001f, j * MathF.PI * 0.62f / rings); var p = At(a, b); Add(p, (At(a, b + 0.02f) - p).Cross(At(a + 0.02f, b) - p) * -1, 0, 0, Num.Lerp(1, 0.4f, Num.Smooth(0.6f, 1, j / (float)rings))); }
        for (int j = 0; j < rings; j++) for (int i = 0; i < around; i++) { int i1 = (i + 1) % around, a = j * around, b = a + around; Quad(a + i, a + i1, b + i, b + i1); }
    }
    void Staghorn(Rng r)
    {
        void Grow(Vector3 p, Vector3 d, float len, float rad, int left, float open)
        {
            var (end, dir) = Limb(p, d, new Vector3(0, 0.5f, 0), len, rad, rad * 0.72f, 4, left == 2 ? 2 : 1, left == 0 ? 0.25f : 0, left == 0 ? 1 : 0.12f, 0, 0, open, left == 0); if (left == 0) return;
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + r.Range(-0.6f, 0.6f), t = r.Range(0.35f, 0.75f); var s = dir.Cross(Vector3.Right).Normalized(); var u = dir.Cross(s).Normalized(); Grow(end - dir * r.Range(0, 0.35f) * len, dir + (s * MathF.Cos(a) + u * MathF.Sin(a)) * t, len * r.Range(0.6f, 0.85f), rad * 0.74f, left - 1, Num.Lerp(open, 1, 0.5f)); }
        }
        for (int i = 0; i < 6; i++) { float a = i * 1.05f + r.Range(-0.2f, 0.2f), t = r.Range(0.25f, 0.95f); Grow(new Vector3(0, -0.04f, 0), new Vector3(MathF.Cos(a) * t, 1, MathF.Sin(a) * t), r.Range(0.17f, 0.24f), 0.034f, 2, 0.35f); }
    }
    void Table(Rng r)
    {
        Limb(new Vector3(0, -0.05f, 0), Vector3.Up, Vector3.Zero, 0.36f, 0.1f, 0.06f, 7, 2, 0, 0, 0, 0, 0.4f, false);
        foreach (var (rad, y, cx) in new[] { (0.56f, 0.34f, 0.03f), (0.36f, 0.22f, -0.14f) }) for (int side = 0; side < 2; side++)
            {
                const int A = 26, R = 4; int first = v.Count;
                for (int j = 0; j <= R; j++) for (int i = 0; i < A; i++) { float a = i * Num.Tau / A, t = j / (float)R, w = rad * t * (1 + t * (0.13f * MathF.Sin(3 * a + rad * 9) + 0.09f * MathF.Sin(5 * a) + 0.05f * MathF.Sin(11 * a))); Add(new Vector3(cx + MathF.Cos(a) * w, y + 0.05f * t * t + 0.02f * t * MathF.Sin(4 * a) - (side == 0 ? 0 : 0.03f * (1 - 0.8f * t)), MathF.Sin(a) * w), new Vector3(-MathF.Cos(a) * 0.15f, side == 0 ? 1 : -1, -MathF.Sin(a) * 0.15f), MathF.Pow(t, 9), 0, side == 0 ? 1 : 0.35f); }
                for (int j = 0; j < R; j++) for (int i = 0; i < A; i++) { int i1 = (i + 1) % A, a = first + j * A, b = a + A; if (side == 0) Quad(a + i, a + i1, b + i, b + i1); else Quad(a + i, b + i, a + i1, b + i1); }
            }
    }
    void Fan(Rng r)
    {
        void Grow(Vector3 p, float a, float len, float rad, int left) { var (end, _) = Limb(p, new Vector3(MathF.Sin(a), MathF.Cos(a), r.Range(-0.06f, 0.06f)), Vector3.Zero, len, rad, rad * 0.7f, 3, 1, 0, left == 0 ? 0.5f : 0, p.Y * 0.8f, (p.Y + len * MathF.Cos(a)) * 0.8f, 1, false); if (left == 0) return; for (int i = 0; i < 2; i++) Grow(end, a + (i == 0 ? -1 : 1) * r.Range(0.14f, 0.42f), len * r.Range(0.72f, 0.92f), rad * 0.7f, left - 1); }
        for (int i = 0; i < 3; i++) Grow(new Vector3(0, -0.03f, 0), (i - 1) * 0.42f, 0.24f, 0.022f, 4);
    }
    void Sponge(Rng r) { for (int i = 0; i < 5; i++) { float a = i * 1.7f, d = i == 0 ? 0 : 0.14f, h = r.Range(0.35f, 0.75f), w = r.Range(0.05f, 0.075f); var p = new Vector3(MathF.Cos(a) * d, -0.03f, MathF.Sin(a) * d); var lean = new Vector3(MathF.Cos(a) * 0.25f, 1, MathF.Sin(a) * 0.25f); var (end, dir) = Limb(p, lean, new Vector3(0, 0.3f, 0), h, w * 0.8f, w, 9, 4, 0, 0.45f, 0, 0.03f, 0.5f, false); Limb(end, -dir, Vector3.Zero, h * 0.35f, w * 0.78f, w * 0.5f, 9, 1, 0.2f, 0, 0.03f, 0.03f, 0.1f, false); } }
    void Anemone(Rng r) { Limb(new Vector3(0, -0.03f, 0), Vector3.Up, Vector3.Zero, 0.16f, 0.17f, 0.15f, 9, 1, 0, 0, 0, 0, 0.5f); for (int i = 0; i < 28; i++) { float a = r.Range(0, Num.Tau), d = 0.15f * MathF.Sqrt(r.Next()), t = 0.2f + d * 6; Limb(new Vector3(MathF.Cos(a) * d, 0.12f, MathF.Sin(a) * d), new Vector3(MathF.Cos(a) * t, 1, MathF.Sin(a) * t), new Vector3(MathF.Cos(a) * 0.5f, -0.1f, MathF.Sin(a) * 0.5f), r.Range(0.2f, 0.32f), 0.017f, 0.011f, 3, 2, 0, 1, 0, 0.35f, 0.45f); } }
}
