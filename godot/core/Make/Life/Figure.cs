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
        var head = Head(b, skin, hair, d); Hair(b, head, hair, cut, d); bool shirt = b.Thing.Name == "person" && d.Chance(0.6f); /* those who are dressed as somebody bring their own buttons */ Top(b, top, left, right, wide, shirt, d); Hands(b, head, left, right, skin); Legs(b, legs, wide); Shoes(b, shoe);
    }
    /// <summary>A calm, friendly head of rounded forms: a well made figure, nobody's portrait. What must be crisp from two metres (mouth, brows, eyes) is a piece of its own and not a colour on the net.</summary>
    static Part Head(Bench b, uint skin, uint hair, Dice d)
    {
        var c = new Pelt.Locks(3000, 800, 260); var p = c.Skin; float jaw = d.Range(0.92f, 1.08f), nose = d.Range(0.88f, 1.12f), full = d.Range(0.94f, 1.06f), glad = d.Range(0.6f, 1.2f); uint blood = Coat.Blend(skin, 0xc8584a, 0.13f), shade = Coat.Shade(skin, 0.80f); uint lid = Coat.Shade(skin, 0.88f), deep = Coat.Shade(skin, 0.91f), lip = Coat.Blend(skin, 0xa03c3a, 0.45f); int[] both = { 1, -1 }; const float R = 0.0158f; V E(int k) => P(k * 0.0325f, 1.648f, 0.0655f);
        p.Group(0.02f); p.Capsule(P(0, 1.686f, -0.026f), P(0, 1.686f, 0.010f), 0.0785f, 0.0745f, 0, skin); p.Group(0.06f); p.Capsule(P(0, 1.640f, 0.016f), P(0, 1.592f, 0.028f), 0.066f * full, 0.050f * jaw, 0, skin);
        foreach (int k in both) { p.Group(0.04f); p.Capsule(P(k * 0.034f, 1.616f, 0.046f), P(k * 0.026f, 1.602f, 0.048f), 0.027f * full, 0.025f * full, 0, skin); }   // round cheeks
        p.Group(0.03f); p.Capsule(P(-0.013f * jaw, 1.562f, 0.054f), P(0.013f * jaw, 1.562f, 0.054f), 0.0215f * jaw, 0.0215f * jaw, 0, skin);
        foreach (int k in both) { p.Group(0.014f); p.Capsule(P(k * 0.015f, 1.6725f, 0.0660f), P(k * 0.050f, 1.6715f, 0.0510f), 0.0125f, 0.0105f, 0, skin); }   // the brow stands out over the eyes
        foreach (int k in both) p.Cut(P(k * 0.028f, 1.650f, 0.0955f), P(k * 0.039f, 1.650f, 0.0905f), 0.0155f, 0.0155f, 0.020f);   // shallow, with soft edges
        foreach (int k in both)
        {   // the lids: one bow over the ball
            V e = E(k), n = P(k * 0.14f, 0, 1).Unit, u = V.Up, f = V.Cross(u, n).Unit; V Lid(float a, float h) => e + (n * (MathF.Cos(a) * MathF.Cos(h)) + f * MathF.Sin(a) + u * (MathF.Cos(a) * MathF.Sin(h))) * (1.02f * R); p.Group(0.004f); for (int i = 0; i < 4; i++) { float a = -1.30f + 0.65f * i, a1 = a + 0.65f, h0 = MathF.Max(0.15f, MathF.Cos(a)), h1 = MathF.Max(0.15f, MathF.Cos(a1)); p.Capsule(Lid(a, 0.56f * h0), Lid(a1, 0.56f * h1), 0.27f * R, 0.27f * R, 0, lid); p.Capsule(Lid(a, -0.66f * h0), Lid(a1, -0.66f * h1), 0.17f * R, 0.17f * R, 0, skin); }   /* and a thinner one below */
            p.Tone(P(k * 0.045f, 1.610f, 0.070f), P(k * 0.038f, 1.606f, 0.074f), 0.022f, 0.02f, blood);
        }
        p.Group(0.016f); p.Capsule(P(0, 1.660f, 0.0770f), P(0, 1.627f, 0.0925f), 0.0066f, 0.0084f * nose, 0, skin); p.Group(0.008f); p.Capsule(P(-0.0025f * nose, 1.622f, 0.0965f), P(0.0025f * nose, 1.622f, 0.0965f), 0.0100f * nose, 0.0100f * nose, 0, skin); foreach (int k in both) { p.Group(0.004f); p.Capsule(P(k * 0.0115f * nose, 1.6195f, 0.0885f), P(k * 0.0125f * nose, 1.6190f, 0.0830f), 0.0066f, 0.0060f, 0, skin); }
        p.Tone(P(0, 1.624f, 0.106f), P(0, 1.623f, 0.102f), 0.010f, 0.009f, blood);
        foreach (int k in both)
        {   // what lies deeper is darker: beside the bridge, over the lid, under the nose, below the cheek
            p.Tone(P(k * 0.0165f, 1.657f, 0.074f), P(k * 0.0440f, 1.6655f, 0.064f), 0.0075f, 0.0060f, deep); p.Tone(P(k * 0.0150f, 1.644f, 0.079f), P(k * 0.0185f, 1.621f, 0.080f), 0.0065f, 0.0060f, Coat.Shade(skin, 0.87f)); p.Tone(P(k * 0.0060f, 1.6120f, 0.098f), P(k * 0.0100f, 1.6120f, 0.090f), 0.0055f, 0.0055f, Coat.Shade(skin, 0.52f)); p.Tone(P(k * 0.060f, 1.606f, 0.040f), P(k * 0.046f, 1.588f, 0.054f), 0.018f, 0.014f, Coat.Shade(skin, 0.93f));
        }
        p.Group(0.012f); p.Capsule(P(-0.009f, 1.5805f, 0.0765f), P(0.009f, 1.5805f, 0.0765f), 0.0066f, 0.0066f, 0, skin); p.Group(0.008f); p.Capsule(P(-0.012f, 1.5945f, 0.0755f), P(0.012f, 1.5945f, 0.0755f), 0.0050f, 0.0050f, 0, skin);   // both lips
        p.Tone(P(-0.013f, 1.5825f, 0.0830f), P(0.013f, 1.5825f, 0.0830f), 0.0065f, 0.0065f, lip); p.Tone(P(-0.013f, 1.5935f, 0.0810f), P(0.013f, 1.5935f, 0.0810f), 0.0050f, 0.0050f, lip); p.Tone(P(-0.011f, 1.5710f, 0.0760f), P(0.011f, 1.5710f, 0.0760f), 0.0060f, 0.0060f, shade); p.Tone(P(-0.03f, 1.540f, 0.040f), P(0.03f, 1.540f, 0.040f), 0.026f, 0.026f, shade);
        foreach (int k in both) { p.Group(0.006f); p.Capsule(P(k * 0.0765f, 1.663f, -0.012f), P(k * 0.0745f, 1.632f, -0.004f), 0.0150f, 0.0090f, 0, skin); p.Cut(P(k * 0.0940f, 1.660f, -0.004f), P(k * 0.0890f, 1.643f, -0.001f), 0.0085f, 0.0065f, 0.005f); p.Tone(P(k * 0.087f, 1.657f, -0.004f), P(k * 0.083f, 1.643f, -0.001f), 0.010f, 0.008f, shade); }
        p.Group(0.035f); p.Capsule(P(0, 1.60f, -0.020f), P(0, 1.44f, -0.028f), 0.047f, 0.056f, 0, skin); Below(p, 1.44f); p.Near(P(0, 1.625f, 0.060f), 0.13f, 2.0f);
        var part = b.Put("head", "skin", c.Fit(P(-9, 1.44f, -9), Far), Pose.Origin, skin); float rise = 1.6785f + d.Range(-0.0015f, 0.002f); V On(float x, float y) { float z = 0.13f; for (int t = 0; t < 40; t++) { float o = p.Deep(P(x, y, z)); if (o < 0.0002f) break; z -= MathF.Max(0.0002f, 0.7f * o); } return P(x, y, z + 0.0013f); }   /* from the front onto the skin, a little proud of it, for the net rounds off what is fine */ uint iris = d.Pick(0x5a3a1cu, 0x3f6688u, 0x55734au, 0x3a2818u); b.On(part);
        foreach (int k in both)
        {
            V e = E(k), n = P(-k * 0.03f, 0.02f, 1).Unit; b.Turn("eye", "eye", e - P(0, R, 0), Ball(R, 10), 16, 0xf0ece4); V i = e + n * (0.30f * R); b.Turn("iris", "eye", i - P(0, 0.765f * R, 0), Ball(0.765f * R, 9), 14, iris); V q = e + n * (0.70f * R); b.Turn("pupil", "eye", q - P(0, 0.40f * R, 0), Ball(0.40f * R, 7), 10, 0x060505); V g = e + n * (1.00f * R) + P(0.24f * R, 0.30f * R, -0.03f * R); b.Turn("glint", "china", g - P(0, 0.12f * R, 0), Ball(0.12f * R, 5), 7, 0xffffff);
            b.Put("brow", "hair", new Pipe(new[] { On(k * 0.016f, rise - 0.0010f), On(k * 0.025f, rise + 0.0025f), On(k * 0.034f, rise + 0.0035f), On(k * 0.042f, rise + 0.0020f), On(k * 0.050f, rise - 0.0025f) }, 0.0032f, 6, end: 0.0014f), Pose.Origin, hair);
        }
        {   // the mouth: one soft line, its corners a little up
            var l = new V[9]; for (int i = 0; i < 9; i++) { float x = (i - 4) / 4f; l[i] = On(0.0215f * x, 1.5885f + 0.0050f * glad * x * x); }
            b.Put("mouth", "skin", new Pipe(l, 0.0015f, 6), Pose.Origin, Coat.Shade(Coat.Blend(skin, 0x7a2c28, 0.55f), 0.70f));
        }
        return part;
    }
    static (float, float)[] Ball(float r, int n) { var l = new (float, float)[n]; for (int i = 0; i < n; i++) l[i] = (i == 0 || i == n - 1 ? 0 : r * MathF.Sin(i * MathF.PI / (n - 1)), r - r * MathF.Cos(i * MathF.PI / (n - 1))); return l; }
    static void Hair(Bench b, Part head, uint tint, int cut, Dice d)
    {
        var c = new Pelt.Locks(1500, 420, 130); var p = c.Skin; uint root = Coat.Shade(tint, 0.85f), tip = Coat.Shade(tint, 1.12f); float full = cut == 0 ? 0 : 0.006f; p.Group(0.02f); p.Capsule(P(0, 1.695f, -0.032f), P(0, 1.700f, 0.012f), 0.083f + full, 0.0735f + full, 0, root); if (cut == 2) { p.Group(0.03f); p.Capsule(P(0, 1.65f, -0.055f), P(0, 1.50f, -0.075f), 0.070f, 0.040f, 0, root); foreach (int k in new[] { 1, -1 }) { p.Group(0.02f); p.Capsule(P(k * 0.066f, 1.68f, -0.02f), P(k * 0.070f, 1.50f, -0.035f), 0.022f, 0.016f, 0, root); } }
        p.Cut(P(0, 1.60f, 0.104f), P(0, 1.650f, 0.114f), 0.084f, 0.078f, 0.004f); if (cut < 2) { p.Cut(P(0, 1.535f, -0.02f), P(0, 1.52f, 0.05f), 0.090f, 0.10f, 0.006f); foreach (int k in new[] { 1, -1 }) p.Cut(P(k * 0.095f, 1.650f, 0.002f), P(k * 0.095f, 1.635f, 0.0f), 0.026f, 0.024f, 0.004f); }
        float side = d.Chance(0.5f) ? 1 : -1; V C = P(0, 1.690f, -0.010f); V On(float a, float h, float r) => C + P(MathF.Sin(a) * MathF.Cos(h), MathF.Sin(h), MathF.Cos(a) * MathF.Cos(h) * 1.18f) * r;
        // from the parting over the crown to both sides and back
        for (int i = 0; i < 22; i++)
        {
            float t = i / 21f, s = i % 2 == 0 ? 1 : -1, z = 0.9f - 1.9f * t, from = 0.32f * side, len = cut == 0 ? 0.55f : 0.95f, r = 0.0865f + full + d.Range(-0.001f, 0.003f); V Over(float u) { float a = s * (0.12f + u * 1.30f * len) + from * (1 - u), y = MathF.Cos(a), x = MathF.Sin(a), q = MathF.Sqrt(MathF.Max(0.05f, 1 - z * z * 0.72f)); return C + P(x * q * 0.93f, y * q * 1.0f + (z > 0 ? 0.03f * z : -0.10f * z * z), z * 0.98f - 0.32f * u * (z > 0 ? 1 : 0.4f)) * r; } V[] l = { Over(0), Over(0.35f), Over(0.7f), Over(1) }; if (cut == 2 && z < 0.55f) { l = new[] { Over(0.1f), Over(0.6f), Over(1.05f) + P(s * 0.004f, 0, 0), Over(1.05f) + P(s * d.Range(-0.006f, 0.014f), -d.Range(0.10f, 0.17f), d.Range(-0.012f, 0.004f)) }; }
            V out_ = (l[1] - C).Unit; c.Tuft(l, out_, d.Range(0.0190f, 0.0240f), Coat.Shade(root, d.Range(1.0f, 1.3f)), Coat.Shade(tip, d.Range(0.8f, 1.1f)));
        }
        b.On(head); b.Put("hair", "hair", c.Fit(P(-9, 1.40f, -9), Far), Pose.Origin, tint);
    }
    static void Top(Bench b, uint tint, V left, V right, float wide, bool shirt, Dice d)
    {
        var c = new Pelt.Locks(1000, 340, 130); var p = c.Skin; var sleeves = new System.Collections.Generic.List<Pelt.Locks>(); void Bar(float y, float x, float z, float r, float k = 0.05f) { p.Group(k); p.Capsule(P(-x * wide, y, z), P(x * wide, y, z), r, r, 0); } Bar(1.350f, 0.092f, 0.000f, 0.108f); Bar(1.25f, 0.074f, 0.004f, 0.103f); Bar(1.12f, 0.056f, 0.004f, 0.100f); Bar(1.01f, 0.070f, 0.000f, 0.106f); Bar(1.405f, 0.108f, -0.014f, 0.056f, 0.06f); p.Group(0.05f); p.Capsule(P(0, 1.47f, -0.028f), P(0, 1.43f, -0.025f), 0.066f, 0.075f, 0); foreach (int k in new[] { 1, -1 }) p.Capsule(P(k * 0.030f, 1.458f, -0.026f), P(k * 0.135f * wide, 1.405f, -0.018f), 0.050f, 0.046f, 0);   /* the slope from the neck to the shoulder */
        Below(p, shirt ? 1.012f : 0.965f, shirt ? 0.010f : 0.022f);   // the hem; the sleeves come after it and are not cut
        foreach (int k in new[] { 1, -1 })
        {
            var sl = new Pelt.Locks(430, 140, 45); var a_ = sl.Skin; sleeves.Add(sl);   /* a sleeve hangs beside the body and never grows into it */
            V h = k > 0 ? left : right, s = P(k * 0.150f * wide, 1.385f, -0.012f), e = V.Mix(s, h, 0.49f) + P(k * 0.030f, 0, -0.040f), w = V.Mix(e, h, 0.93f), f = (h - e).Unit, u = (e - s).Unit; a_.Group(0.035f); a_.Capsule(s, e, 0.060f, 0.047f, 0); a_.Group(0.012f); a_.Capsule(e, w, 0.047f, 0.036f, 0); a_.Group(0.004f); a_.Capsule(w - f * 0.022f, w - f * 0.002f, 0.0375f, 0.0375f, 0);
            a_.Cut(h + f * 1.985f, h + f * 1.986f, 2, 2, 0.004f);   // the cuff ends flat, the hand comes out of it
            for (int i = 0; i < 4; i++) { float t = i * 0.02f - 0.024f; V q = e + (i < 2 ? u : f) * t, a = V.Cross(f, V.Right).Unit * (V.Cross(f, V.Right).Z < 0 ? -1 : 1); a_.Cut(q + a * 0.050f + P(k * 0.03f, 0.012f, 0), q + a * 0.050f - P(k * 0.034f, 0.010f, 0), 0.0045f, 0.0025f, 0.014f); }
            for (int i = 0; i < 3; i++) p.Cut(P(k * (0.128f + 0.006f * i) * wide, 1.345f - 0.030f * i, 0.082f - 0.004f * i), P(k * 0.055f * wide, 1.330f - 0.052f * i, 0.111f), 0.0045f, 0.002f, 0.016f);   // folds that run from the armpit
            for (int i = 0; i < 4; i++) p.Cut(P(k * 0.165f * wide, 1.200f - 0.045f * i, 0.030f - 0.012f * i), P(k * 0.045f * wide, 1.165f - 0.043f * i, 0.110f), 0.0055f, 0.0025f, 0.018f);
        }
        p.Cut(P(0, 1.54f, -0.028f), P(0, 1.470f, -0.004f), 0.064f, 0.056f, 0.004f); p.Group(0.004f); const int N = 12; for (int i = 0; i < N; i++) { V Ring(int j) { float a = j * MathF.Tau / N; return P(0.0625f * MathF.Sin(a), 1.476f - 0.026f * MathF.Cos(a), -0.018f + 0.063f * MathF.Cos(a)); } p.Capsule(Ring(i), Ring(i + 1), 0.0075f, 0.0075f, 0); }   // the collar
        p.Near(P(0, 1.30f, 0.05f), 0.26f, 1.25f); b.On(b.Thing.Parts[0]); var top = b.Put("top", "cloth", c.Fit(-Far, Far), Pose.Origin, tint); if (shirt) Shirt(b, p, top, Coat.Shade(tint, 0.88f), d); foreach (var sl in sleeves) { b.On(top); b.Put("sleeve", "cloth", sl.Fit(-Far, Far), Pose.Origin, tint); }
    }
    /// <summary>From the front onto what has been built.</summary>
    static V Onto(Pelt p, float x, float y, float over = 0) { float z = 0.25f; for (int t = 0; t < 60; t++) { float o = p.Deep(P(x, y, z)); if (o < 0.0002f) break; z -= MathF.Max(0.0002f, 0.7f * o); } return P(x, y, z + over); }
    /// <summary>What makes a shirt of it: the strip with the buttons, the two flaps of the collar, a pocket.</summary>
    static void Shirt(Bench b, Pelt p, Part top, uint tint, Dice d)
    {
        b.On(top); b.Skin("placket", "cloth", 2, 9, (u, v) => Onto(p, (u - 0.5f) * 0.030f, 1.425f - 0.405f * v, 0.0035f), 0.004f, tint); uint pearl = d.Pick(0xe8e4d8u, 0x2c2a28u); for (int i = 0; i < 6; i++) b.Turn("button", "plastic", Onto(p, 0, 1.400f - 0.068f * i, 0.0045f) - V.Up * 0.0056f, Ball(0.0056f, 6), 9, pearl);
        foreach (int k in new[] { 1, -1 }) b.Skin("collar", "cloth", 4, 4, (u, v) => { if (k < 0) u = 1 - u; V neck = V.Mix(P(k * 0.010f, 1.462f, 0.048f), P(k * 0.060f, 1.492f, -0.020f), u), edge = V.Mix(P(k * 0.036f, 1.408f, 0), P(k * 0.086f, 1.462f, 0), u); edge = Onto(p, edge.X, edge.Y, 0.005f); return V.Mix(neck, edge, v) + P(0, 0.010f * MathF.Sin(v * MathF.PI), 0.010f * MathF.Sin(v * MathF.PI)); }, 0.004f, tint);
        if (d.Chance(0.6f)) b.Skin("pocket", "cloth", 3, 3, (u, v) => Onto(p, 0.040f + 0.062f * u, 1.325f - 0.072f * v - 0.008f * v * (1 - MathF.Abs(2 * u - 1)), 0.003f), 0.004f, tint);
    }
    static void Hands(Bench b, Part on, V left, V right, uint skin)
    {
        foreach (int k in new[] { 1, -1 })
        {
            V h = k > 0 ? left : right, s = P(k * 0.150f, 1.385f, -0.012f), e = V.Mix(s, h, 0.49f) + P(k * 0.030f, 0, -0.040f), f = (h - e).Unit, t = (V.Ahead - f * V.Dot(V.Ahead, f)).Unit, o = V.Cross(f, t).Unit; if (o.X * k < 0) o = -o; V A(float along, float across, float up) => h + f * along + t * across + o * up; var c = new Pelt.Locks(980, 260, 60); var p = c.Skin; uint pale = Coat.Blend(skin, 0xe8c0a8, 0.3f);   // t: to the front, where the thumb is; o: away from the body, the back of the hand
            p.Group(0.01f); p.Capsule(A(-0.05f, 0, 0), A(0.012f, 0, 0), 0.0245f, 0.0215f, 0, skin); for (int i = 0; i < 4; i++) { float x = 0.0275f - 0.0182f * i, l = i == 0 ? 0.92f : i == 1 ? 1 : i == 2 ? 0.94f : 0.76f, r = i == 3 ? 0.0080f : 0.0092f, c0 = 0.10f + 0.06f * i; p.Group(0.012f); p.Capsule(A(0.015f, x * 0.62f, 0.001f), A(0.080f - 0.003f * i, x, 0.003f), 0.0145f, 0.0108f, 0, skin); V k0 = A(0.082f - 0.003f * i, x, 0.004f), k1 = A(0.082f + 0.036f * l, x * 1.03f, 0.003f - 0.030f * c0), k2 = A(0.082f + 0.058f * l, x * 1.0f, -0.004f - 0.075f * c0), k3 = A(0.082f + 0.075f * l, x * 0.97f, -0.010f - 0.11f * c0); p.Group(0.0022f); p.Capsule(k0, k1, 1.08f * r, r, 0, skin); p.Capsule(k1, k2, 1.02f * r, 0.92f * r, 0, skin); p.Capsule(k2, k3, 0.92f * r, 0.80f * r, 0, skin); V nail = k3 + (k3 - k2).Unit * (0.35f * r) + o * (0.72f * r); p.Paint(nail - (k3 - k2) * 0.25f, nail, 0.50f * r, 0.50f * r, pale); }
            p.Group(0.010f); p.Capsule(A(0.010f, 0.010f, -0.004f), A(0.046f, 0.034f, -0.012f), 0.0155f, 0.0120f, 0, skin); p.Group(0.003f); p.Capsule(A(0.046f, 0.034f, -0.012f), A(0.070f, 0.043f, -0.016f), 0.0112f, 0.0098f, 0, skin); p.Capsule(A(0.070f, 0.043f, -0.016f), A(0.090f, 0.045f, -0.018f), 0.0098f, 0.0080f, 0, skin); p.Near(A(0.060f, 0, -0.004f), 0.150f, 1.25f); b.On(b.Thing.Parts[^1]); b.Put(k > 0 ? "left hand" : "right hand", "skin", c.Fit(-Far, Far), Pose.Origin, skin);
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
        p.Cut(P(0, 0.80f, 0.10f), P(0, 0.955f, 0.106f), 0.002f, 0.002f, 0.005f); Below(p, 0.052f); b.On(b.Thing.Parts.Find(static q => q.Name == "top")); var t = b.Put("trousers", "cloth", c.Fit(P(-9, 0.052f, -9), Far), Pose.Origin, tint);
        {   // a belt with its buckle, lying on what it holds
            const int n = 18; var l = new V[n + 1]; for (int i = 0; i <= n; i++) { float a = i * MathF.Tau / n; V w = P(MathF.Sin(a), 0, MathF.Cos(a)); float r = 0.26f; for (int q = 0; q < 60; q++) { float o = p.Deep(P(0, 0.990f, 0) + w * r); if (o < 0.0002f) break; r -= MathF.Max(0.0002f, 0.7f * o); } l[i] = P(0, 0.990f, 0) + w * (r + 0.001f); }
            b.On(t); b.Skin("belt", "leather", n, 2, (u, v) => { int i = Math.Min(n, (int)(u * n + 0.5f)); return l[i] + P(0, 0.017f - 0.034f * v, 0); }, 0.005f, 0x2a1c14); V f = l[0]; b.Box("buckle", "brass", P(0.040f, 0.032f, 0.006f), P(0, 0.990f, f.Z + 0.004f), 0.002f);
        }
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
