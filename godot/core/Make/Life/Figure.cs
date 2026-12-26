using System;

namespace Making.Life;

/// <summary>People, always grown ones: a head with a face, hands, and clothes that are masses of their own over a body nobody needs to draw. By rule, from a few measures and the dice.</summary>
public static class Figure
{
    static V P(float x, float y, float z) => new(x, y, z);
    static readonly V Far = new(9, 9, 9);
    /// <summary>All that lies below (or above) a height is cut off flat.</summary>
    static void Below(Pelt p, float y, float k = 0.003f) => p.Cut(P(0, y - 20, 0), P(0, y - 20.001f, 0), 20, 20, k);
    /// <param name="left">where the hand on the side of +x is</param>
    public static void Grown(Bench b, uint top, V left, V right)
    {
        var d = b.Dice; uint skin = d.Pick(0xd9a688u, 0xc08a66u, 0x8a5a40u, 0x5e3b2au), legs = d.Pick(0x2f3f58u, 0x37373bu, 0x5f523eu, 0x23262eu), shoe = d.Pick(0x2b211cu, 0x4a3324u, 0x1b1b1du), hair = d.Pick(0x1d1511u, 0x3a2618u, 0x6a4526u, 0x8f8a84u); int cut = d.Of(3); float wide = d.Range(0.94f, 1.08f);
        var head = Head(b, skin, hair, d); Hair(b, head, hair, cut, d); Top(b, top, left, right, wide, skin); Hands(b, head, left, right, skin); Legs(b, legs, wide); Shoes(b, shoe);
    }
    static Part Head(Bench b, uint skin, uint hair, Dice d)
    {
        var c = new Pelt.Locks(3500, 850, 260); var p = c.Skin; float jaw = d.Range(0.92f, 1.08f), nose = d.Range(0.9f, 1.12f); uint lip = Coat.Blend(skin, 0xa04a40, 0.30f), blood = Coat.Blend(skin, 0xb8483a, 0.16f), shade = Coat.Shade(skin, 0.72f), dark = Coat.Shade(skin, 0.30f); int[] both = { 1, -1 }; V E(int k) => P(k * 0.0315f, 1.652f, 0.0660f); const float R = 0.0128f;
        p.Group(0.02f); p.Capsule(P(0, 1.686f, -0.026f), P(0, 1.686f, 0.010f), 0.0785f, 0.0735f, 0, skin); p.Group(0.05f); p.Capsule(P(0, 1.635f, 0.022f), P(0, 1.585f, 0.034f), 0.060f, 0.040f * jaw, 0, skin);
        foreach (int k in both) { p.Group(0.03f); p.Capsule(P(k * 0.047f, 1.627f, 0.040f), P(k * 0.034f, 1.622f, 0.060f), 0.021f, 0.018f, 0, skin); p.Group(0.03f); p.Capsule(P(k * 0.047f * jaw, 1.596f, 0.000f), P(k * 0.018f * jaw, 1.554f, 0.058f), 0.022f, 0.019f, 0, skin); }
        p.Group(0.018f); p.Capsule(P(-0.006f, 1.551f, 0.0705f), P(0.006f, 1.551f, 0.0705f), 0.0155f * jaw, 0.0155f * jaw, 0, skin); p.Group(0.022f); p.Capsule(P(-0.036f, 1.674f, 0.0645f), P(0.036f, 1.674f, 0.0645f), 0.0135f, 0.0135f, 0, skin);
        foreach (int k in both) p.Cut(P(k * 0.025f, 1.6530f, 0.0885f), P(k * 0.041f, 1.6525f, 0.0820f), 0.0150f, 0.0145f, 0.010f);
        foreach (int k in both)
        {   // lids: two bows over a ball, the upper one heavier, and the fold above it
            V e = E(k), n = P(k * 0.16f, 0, 1).Unit, u = V.Up, f = V.Cross(u, n).Unit; V Lid(float a, float h) => e + (n * (MathF.Cos(a) * MathF.Cos(h)) + f * MathF.Sin(a) + u * (MathF.Cos(a) * MathF.Sin(h))) * (1.05f * R); foreach (var (h, th) in new[] { (0.66f, 0.25f), (-0.62f, 0.19f) }) { p.Group(0.0035f); for (int i = 0; i < 4; i++) { float a = -1.35f + 0.675f * i, a1 = a + 0.675f, h0 = h * MathF.Max(0.1f, MathF.Cos(a * 1.05f)), h1 = h * MathF.Max(0.1f, MathF.Cos(a1 * 1.05f)); p.Capsule(Lid(a, h0), Lid(a1, h1), th * R, th * R, 0, skin); if (h > 0) p.Paint(Lid(a, h0 - 0.14f), Lid(a1, h1 - 0.14f), 0.17f * R, 0.17f * R, dark); } }
            p.Tone(e + P(0, -0.012f, 0.004f), e + P(k * 0.006f, -0.013f, 0), 0.011f, 0.009f, Coat.Blend(skin, shade, 0.45f)); p.Tone(e + P(0, 0.010f, 0.006f), e + P(k * 0.008f, 0.009f, 0.002f), 0.009f, 0.009f, Coat.Blend(skin, shade, 0.5f)); p.Tone(P(k * 0.046f, 1.612f, 0.066f), P(k * 0.036f, 1.606f, 0.072f), 0.024f, 0.02f, Coat.Blend(skin, blood, 0.5f));
        }
        p.Group(0.012f); p.Capsule(P(0, 1.668f, 0.0755f), P(0, 1.624f, 0.0965f * nose), 0.0072f, 0.0100f * nose, 0, skin); p.Group(0.006f); foreach (int k in both) p.Capsule(P(k * 0.0098f * nose, 1.6185f, 0.0865f), P(k * 0.0105f * nose, 1.6195f, 0.079f), 0.0074f * nose, 0.0065f, 0, skin); foreach (int k in both) { p.Cut(P(k * 0.0058f, 1.6095f, 0.0935f), P(k * 0.0068f, 1.6125f, 0.086f), 0.0030f, 0.0034f, 0.002f); p.Paint(P(k * 0.0058f, 1.6095f, 0.0935f), P(k * 0.0068f, 1.6125f, 0.086f), 0.0036f, 0.0038f, dark); p.Cut(P(k * 0.017f, 1.622f, 0.090f), P(k * 0.028f, 1.598f, 0.083f), 0.0022f, 0.0018f, 0.010f); }
        p.Tone(P(0, 1.626f, 0.104f), P(0, 1.625f, 0.098f), 0.011f, 0.010f, Coat.Blend(skin, blood, 0.6f));
        p.Group(0.012f); p.Capsule(P(-0.011f, 1.590f, 0.068f), P(0.011f, 1.590f, 0.068f), 0.0165f, 0.0165f, 0, skin); foreach (int k in both) { p.Group(0.004f); p.Capsule(P(k * 0.004f, 1.5950f, 0.0850f), P(k * 0.014f, 1.5935f, 0.0825f), 0.0046f, 0.0038f, 0, skin); p.Capsule(P(k * 0.014f, 1.5935f, 0.0825f), P(k * 0.0245f, 1.5895f, 0.0760f), 0.0038f, 0.0022f, 0, skin); p.Group(0.004f); p.Capsule(P(0, 1.5835f, 0.0840f), P(k * 0.013f, 1.5843f, 0.0820f), 0.0058f, 0.0046f, 0, skin); p.Capsule(P(k * 0.013f, 1.5843f, 0.0820f), P(k * 0.0235f, 1.5882f, 0.0760f), 0.0046f, 0.0022f, 0, skin); }
        foreach (int k in both) { V m0 = P(0, 1.5893f, 0.0895f), m1 = P(k * 0.014f, 1.5892f, 0.0862f), m2 = P(k * 0.0262f, 1.5890f, 0.0780f); p.Cut(m0, m1, 0.0016f, 0.0015f, 0.002f); p.Cut(m1, m2, 0.0015f, 0.0012f, 0.002f); p.Tone(P(k * 0.004f, 1.5955f, 0.0885f), P(k * 0.014f, 1.5938f, 0.0855f), 0.0056f, 0.0048f, lip); p.Tone(P(k * 0.014f, 1.5938f, 0.0855f), P(k * 0.0245f, 1.5898f, 0.0780f), 0.0048f, 0.0028f, lip); p.Tone(P(0, 1.5832f, 0.0885f), P(k * 0.013f, 1.5842f, 0.0860f), 0.0066f, 0.0052f, lip); p.Tone(P(k * 0.013f, 1.5842f, 0.0860f), P(k * 0.0235f, 1.5882f, 0.0785f), 0.0052f, 0.0026f, lip); p.Tone(m0, m1, 0.0030f, 0.0028f, Coat.Shade(lip, 0.5f)); p.Tone(m1, m2, 0.0028f, 0.0022f, Coat.Shade(lip, 0.5f)); }
        foreach (int k in both)
        {   // ears: a shell with a rim
            p.Group(0.006f); p.Capsule(P(k * 0.0765f, 1.667f, -0.014f), P(k * 0.0735f, 1.632f, -0.004f), 0.0145f, 0.0085f, 0, skin); p.Cut(P(k * 0.0935f, 1.663f, -0.006f), P(k * 0.0885f, 1.645f, -0.003f), 0.0085f, 0.0065f, 0.004f); p.Tone(P(k * 0.086f, 1.660f, -0.006f), P(k * 0.082f, 1.645f, -0.003f), 0.010f, 0.008f, shade); p.Cut(P(k * 0.060f, 1.63f, 0.012f), P(k * 0.075f, 1.66f, 0.010f), 0.003f, 0.003f, 0.006f);
        }
        p.Group(0.03f); p.Capsule(P(0, 1.60f, -0.022f), P(0, 1.44f, -0.030f), 0.049f, 0.057f, 0, skin); foreach (int k in both) { p.Group(0.02f); p.Capsule(P(k * 0.055f, 1.60f, -0.02f), P(k * 0.014f, 1.462f, 0.016f), 0.011f, 0.011f, 0, skin); } p.Group(0.015f); p.Capsule(P(0, 1.522f, 0.018f), P(0, 1.508f, 0.018f), 0.010f, 0.009f, 0, skin); Below(p, 1.44f); p.Near(P(0, 1.625f, 0.062f), 0.13f, 2.4f); p.Near(P(0, 1.592f, 0.084f), 0.040f, 1.7f); foreach (int k in both) p.Near(E(k) + P(0, 0, 0.010f), 0.028f, 1.5f);
        var part = b.Put("head", "skin", c.Fit(P(-9, 1.44f, -9), Far), Pose.Origin, skin); uint iris = d.Pick(0x4a3018u, 0x3a5a78u, 0x4f6a3cu, 0x2e2018u); b.On(part);
        foreach (int k in both) { V e = E(k), n = P(k * 0.05f, 0, 1).Unit; b.Turn("eye", "eye", e - P(0, R, 0), Ball(R, 9), 14, 0xcfc6bc); V i = e + n * (0.30f * R); b.Turn("iris", "eye", i - P(0, 0.77f * R, 0), Ball(0.77f * R, 8), 12, iris); V q = e + n * (0.74f * R); b.Turn("pupil", "eye", q - P(0, 0.35f * R, 0), Ball(0.35f * R, 6), 8, 0x060505); }
        return part;
    }
    static (float, float)[] Ball(float r, int n) { var l = new (float, float)[n]; for (int i = 0; i < n; i++) l[i] = (i == 0 || i == n - 1 ? 0 : r * MathF.Sin(i * MathF.PI / (n - 1)), r - r * MathF.Cos(i * MathF.PI / (n - 1))); return l; }
    static void Hair(Bench b, Part head, uint tint, int cut, Dice d)
    {
        var c = new Pelt.Locks(700, 240, 110); var p = c.Skin; uint root = Coat.Shade(tint, 0.55f), tip = Coat.Shade(tint, 1.25f); float full = cut == 0 ? 0 : 0.006f; p.Group(0.02f); p.Capsule(P(0, 1.695f, -0.032f), P(0, 1.700f, 0.012f), 0.083f + full, 0.0735f + full, 0, root); if (cut == 2) { p.Group(0.03f); p.Capsule(P(0, 1.65f, -0.055f), P(0, 1.50f, -0.075f), 0.070f, 0.040f, 0, root); foreach (int k in new[] { 1, -1 }) { p.Group(0.02f); p.Capsule(P(k * 0.066f, 1.68f, -0.02f), P(k * 0.070f, 1.50f, -0.035f), 0.022f, 0.016f, 0, root); } }
        p.Cut(P(0, 1.60f, 0.104f), P(0, 1.650f, 0.114f), 0.084f, 0.078f, 0.004f); if (cut < 2) { p.Cut(P(0, 1.535f, -0.02f), P(0, 1.52f, 0.05f), 0.090f, 0.10f, 0.006f); foreach (int k in new[] { 1, -1 }) p.Cut(P(k * 0.095f, 1.650f, 0.002f), P(k * 0.095f, 1.635f, 0.0f), 0.026f, 0.024f, 0.004f); }
        float side = d.Chance(0.5f) ? 1 : -1; V C = P(0, 1.690f, -0.010f); V On(float a, float h, float r) => C + P(MathF.Sin(a) * MathF.Cos(h), MathF.Sin(h), MathF.Cos(a) * MathF.Cos(h) * 1.18f) * r;
        // from the parting over the crown to both sides and back
        for (int i = 0; i < 36; i++)
        {
            float t = i / 35f, s = i % 2 == 0 ? 1 : -1, z = 0.9f - 1.9f * t, from = 0.32f * side, len = cut == 0 ? 0.55f : 0.95f, r = 0.0865f + full + d.Range(-0.001f, 0.003f); V Over(float u) { float a = s * (0.12f + u * 1.30f * len) + from * (1 - u), y = MathF.Cos(a), x = MathF.Sin(a), q = MathF.Sqrt(MathF.Max(0.05f, 1 - z * z * 0.72f)); return C + P(x * q * 0.93f, y * q * 1.0f + (z > 0 ? 0.03f * z : -0.10f * z * z), z * 0.98f - 0.32f * u * (z > 0 ? 1 : 0.4f)) * r; } V[] l = { Over(0), Over(0.35f), Over(0.7f), Over(1) }; if (cut == 2 && z < 0.55f) { l = new[] { Over(0.1f), Over(0.6f), Over(1.05f) + P(s * 0.004f, 0, 0), Over(1.05f) + P(s * d.Range(-0.006f, 0.014f), -d.Range(0.10f, 0.17f), d.Range(-0.012f, 0.004f)) }; }
            V out_ = (l[1] - C).Unit; c.Tuft(l, out_, d.Range(0.0125f, 0.0170f), Coat.Shade(root, d.Range(1.0f, 1.3f)), Coat.Shade(tip, d.Range(0.8f, 1.1f)));
        }
        foreach (int k in new[] { 1, -1 }) for (int i = 0; i < 2; i++) c.Tuft(new[] { P(k * 0.015f, 1.6715f + 0.0018f * i, 0.0885f), P(k * 0.026f, 1.6755f + 0.0012f * i, 0.0865f), P(k * 0.038f, 1.6765f, 0.0806f), P(k * 0.049f, 1.6705f, 0.0695f) }, P(k * 0.25f, 0.1f, 1).Unit, 0.0034f, Coat.Shade(tint, 0.8f), tint);   // brows
        b.On(head); b.Put("hair", "hair", c.Fit(P(-9, 1.40f, -9), Far), Pose.Origin, tint);
    }
    static void Top(Bench b, uint tint, V left, V right, float wide, uint skin)
    {
        var c = new Pelt.Locks(1500, 560, 220); var p = c.Skin; void Bar(float y, float x, float z, float r, float k = 0.05f) { p.Group(k); p.Capsule(P(-x * wide, y, z), P(x * wide, y, z), r, r, 0); } Bar(1.350f, 0.092f, 0.000f, 0.108f); Bar(1.25f, 0.074f, 0.004f, 0.103f); Bar(1.12f, 0.062f, 0.004f, 0.101f); Bar(1.01f, 0.070f, 0.000f, 0.106f); Bar(1.425f, 0.125f, -0.018f, 0.055f); p.Group(0.05f); p.Capsule(P(0, 1.47f, -0.028f), P(0, 1.43f, -0.025f), 0.066f, 0.075f, 0);
        foreach (float z in new[] { 0.107f, -0.107f }) p.Cut(P(-0.17f * wide, 1.002f, z), P(0.17f * wide, 1.002f, z), 0.0025f, 0.0025f, 0.006f); Below(p, 0.965f, 0.022f);   // the hem; the sleeves come after it and are not cut
        foreach (int k in new[] { 1, -1 })
        {
            V h = k > 0 ? left : right, s = P(k * 0.172f * wide, 1.408f, -0.015f), e = V.Mix(s, h, 0.49f) + P(k * 0.035f, 0, -0.045f), w = V.Mix(e, h, 0.93f), f = (h - e).Unit, u = (e - s).Unit; p.Group(0.035f); p.Capsule(s, e, 0.060f, 0.047f, 0); p.Group(0.012f); p.Capsule(e, w, 0.047f, 0.036f, 0); p.Group(0.004f); p.Capsule(w - f * 0.022f, w - f * 0.002f, 0.0375f, 0.0375f, 0);
            p.Cut(h - f * 0.010f, h + f * 0.10f, 0.0285f, 0.06f, 0.003f);   // the cuff is open
            for (int i = 0; i < 4; i++) { float t = i * 0.02f - 0.024f; V q = e + (i < 2 ? u : f) * t, a = V.Cross(f, V.Right).Unit * (V.Cross(f, V.Right).Z < 0 ? -1 : 1); p.Cut(q + a * 0.050f + P(k * 0.03f, 0.012f, 0), q + a * 0.050f - P(k * 0.034f, 0.010f, 0), 0.0045f, 0.0025f, 0.014f); }
            for (int i = 0; i < 3; i++) p.Cut(P(k * (0.128f + 0.006f * i) * wide, 1.345f - 0.030f * i, 0.082f - 0.004f * i), P(k * 0.055f * wide, 1.330f - 0.052f * i, 0.111f), 0.0045f, 0.002f, 0.016f);   // folds that run from the armpit
            for (int i = 0; i < 4; i++) p.Cut(P(k * 0.165f * wide, 1.200f - 0.045f * i, 0.030f - 0.012f * i), P(k * 0.045f * wide, 1.165f - 0.043f * i, 0.110f), 0.0055f, 0.0025f, 0.018f);
        }
        p.Cut(P(0, 1.54f, -0.028f), P(0, 1.470f, -0.004f), 0.064f, 0.056f, 0.004f); p.Group(0.004f); const int N = 12; for (int i = 0; i < N; i++) { V Ring(int j) { float a = j * MathF.Tau / N; return P(0.0625f * MathF.Sin(a), 1.476f - 0.026f * MathF.Cos(a), -0.018f + 0.063f * MathF.Cos(a)); } p.Capsule(Ring(i), Ring(i + 1), 0.0075f, 0.0075f, 0); }   // the collar
        p.Near(P(0, 1.30f, 0.05f), 0.26f, 1.25f); b.On(b.Thing.Parts[0]); b.Put("top", "cloth", c.Fit(-Far, Far), Pose.Origin, tint);
    }
    static void Hands(Bench b, Part on, V left, V right, uint skin)
    {
        foreach (int k in new[] { 1, -1 })
        {
            V h = k > 0 ? left : right, s = P(k * 0.172f, 1.408f, -0.015f), e = V.Mix(s, h, 0.49f) + P(k * 0.035f, 0, -0.045f), f = (h - e).Unit, t = (V.Ahead - f * V.Dot(V.Ahead, f)).Unit, o = V.Cross(f, t).Unit; if (o.X * k < 0) o = -o; V A(float along, float across, float up) => h + f * along + t * across + o * up; var c = new Pelt.Locks(980, 260, 60); var p = c.Skin; uint pale = Coat.Blend(skin, 0xe8c0a8, 0.3f);   // t: to the front, where the thumb is; o: away from the body, the back of the hand
            p.Group(0.01f); p.Capsule(A(-0.05f, 0, 0), A(0.012f, 0, 0), 0.0245f, 0.0215f, 0, skin); for (int i = 0; i < 4; i++) { float x = 0.0275f - 0.0182f * i, l = i == 0 ? 0.92f : i == 1 ? 1 : i == 2 ? 0.94f : 0.76f, r = i == 3 ? 0.0080f : 0.0092f, c0 = 0.10f + 0.06f * i; p.Group(0.012f); p.Capsule(A(0.015f, x * 0.62f, 0.001f), A(0.080f - 0.003f * i, x, 0.003f), 0.0145f, 0.0108f, 0, skin); V k0 = A(0.082f - 0.003f * i, x, 0.004f), k1 = A(0.082f + 0.036f * l, x * 1.03f, 0.003f - 0.030f * c0), k2 = A(0.082f + 0.058f * l, x * 1.0f, -0.004f - 0.075f * c0), k3 = A(0.082f + 0.075f * l, x * 0.97f, -0.010f - 0.11f * c0); p.Group(0.0022f); p.Capsule(k0, k1, 1.08f * r, r, 0, skin); p.Capsule(k1, k2, 1.02f * r, 0.92f * r, 0, skin); p.Capsule(k2, k3, 0.92f * r, 0.80f * r, 0, skin); V nail = k3 + (k3 - k2).Unit * (0.35f * r) + o * (0.72f * r); p.Paint(nail - (k3 - k2) * 0.25f, nail, 0.50f * r, 0.50f * r, pale); }
            p.Group(0.010f); p.Capsule(A(0.010f, 0.010f, -0.004f), A(0.046f, 0.034f, -0.012f), 0.0155f, 0.0120f, 0, skin); p.Group(0.003f); p.Capsule(A(0.046f, 0.034f, -0.012f), A(0.070f, 0.043f, -0.016f), 0.0112f, 0.0098f, 0, skin); p.Capsule(A(0.070f, 0.043f, -0.016f), A(0.090f, 0.045f, -0.018f), 0.0098f, 0.0080f, 0, skin); p.Near(A(0.115f, 0, -0.004f), 0.075f, 1.35f); b.On(b.Thing.Parts[^1]); b.Put(k > 0 ? "left hand" : "right hand", "skin", c.Fit(-Far, Far), Pose.Origin, skin);
        }
    }
    static void Legs(Bench b, uint tint, float wide)
    {
        var c = new Pelt.Locks(1000, 420, 200); var p = c.Skin; p.Group(0.03f); p.Capsule(P(-0.072f * wide, 0.99f, 0), P(0.072f * wide, 0.99f, 0), 0.102f, 0.102f, 0); foreach (int k in new[] { 1, -1 })
        {
            float z = 0.012f * k; V hip = P(k * 0.082f * wide, 0.915f, 0), knee = P(k * 0.098f * wide, 0.505f, 0.012f + z), foot = P(k * 0.104f, 0.085f, -0.018f + 1.6f * z); p.Group(0.05f); p.Capsule(P(k * 0.062f, 0.930f, -0.040f), P(k * 0.070f, 0.880f, -0.036f), 0.083f, 0.078f, 0); p.Group(0.018f); p.Capsule(hip, knee, 0.094f, 0.066f, 0); p.Group(0.02f); p.Capsule(knee, foot, 0.066f, 0.058f, 0); p.Group(0.02f); p.Capsule(V.Mix(knee, foot, 0.30f) - V.Ahead * 0.016f, V.Mix(knee, foot, 0.42f) - V.Ahead * 0.014f, 0.060f, 0.058f, 0);
            for (int i = 0; i < 3; i++) { p.Cut(P(k * 0.165f, 0.560f - 0.034f * i, 0.040f + z), P(k * 0.055f, 0.545f - 0.030f * i, 0.082f + z), 0.0035f, 0.002f, 0.014f); p.Cut(P(k * 0.160f, 0.155f - 0.030f * i, 0.0f + z), P(k * (0.090f - 0.010f * i), 0.145f - 0.024f * i, 0.052f + z), 0.0045f, 0.002f, 0.014f); p.Cut(P(k * 0.150f, 0.540f - 0.028f * i, -0.055f + z), P(k * 0.050f, 0.530f - 0.028f * i, -0.052f + z), 0.0035f, 0.0035f, 0.014f); }
            for (int i = 0; i < 2; i++) p.Cut(P(k * 0.026f, 0.875f - 0.02f * i, 0.092f), P(k * 0.125f, 0.915f - 0.045f * i, 0.088f), 0.0035f, 0.0015f, 0.014f); p.Cut(P(k * 0.170f * wide, 0.955f, 0.028f), P(k * 0.120f * wide, 0.965f, 0.088f), 0.002f, 0.002f, 0.004f);   // creases of the groin, the pocket
        }
        p.Cut(P(0, 0.80f, 0.10f), P(0, 0.955f, 0.106f), 0.002f, 0.002f, 0.005f); Below(p, 0.052f); b.On(b.Thing.Parts.Find(static q => q.Name == "top")); b.Put("trousers", "cloth", c.Fit(P(-9, 0.052f, -9), Far), Pose.Origin, tint);
    }
    static void Shoes(Bench b, uint tint)
    {
        var on = b.Thing.Parts[^1]; foreach (int k in new[] { 1, -1 })
        {
            float z = 0.020f * k; V A(float x, float y, float w) => P(k * (0.106f + x), y, w - 0.012f + z); var c = new Pelt.Locks(360, 130, 50); var p = c.Skin; uint sole = Coat.Blend(tint, 0x8a7a68, 0.35f); p.Group(0.02f); p.Capsule(A(0, 0.052f, -0.045f), A(0.003f, 0.050f, 0.02f), 0.038f, 0.040f, 0, tint); p.Group(0.025f); p.Capsule(A(0.003f, 0.050f, 0.03f), A(0.014f, 0.034f, 0.135f), 0.040f, 0.034f, 0, tint); p.Capsule(A(0.004f, 0.036f, 0.09f), A(0.010f, 0.034f, 0.120f), 0.043f, 0.041f, 0, tint); p.Group(0.012f); p.Capsule(A(0, 0.075f, -0.030f), A(0, 0.105f, -0.026f), 0.036f, 0.036f, 0, tint); p.Group(0.002f);
            foreach (var (a, e, r0, r1) in new[] { (A(0, 0.014f, -0.045f), A(0.004f, 0.014f, 0.03f), 0.0425f, 0.043f), (A(0.004f, 0.014f, 0.03f), A(0.013f, 0.014f, 0.135f), 0.043f, 0.0395f) }) p.Capsule(a, e, r0, r1, 0, sole); p.Cut(A(-0.05f, 0.026f, -0.10f), A(-0.045f, 0.026f, 0.20f), 0.002f, 0.002f, 0.003f); p.Paint(P(0, -20 + 0.021f, 0), P(0, -20.001f + 0.021f, 0), 20, 20, sole); for (int i = 0; i < 4; i++) p.Cut(A(-0.016f, 0.094f - 0.010f * i, 0.030f + 0.017f * i), A(0.024f, 0.094f - 0.010f * i, 0.030f + 0.017f * i), 0.0018f, 0.0018f, 0.003f);
            Below(p, 0, 0.002f); b.On(on); b.Put("shoe", "leather", c.Fit(P(-9, 0, -9), Far), Pose.Origin, tint);
        }
    }
}
