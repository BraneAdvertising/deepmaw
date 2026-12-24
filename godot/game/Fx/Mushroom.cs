using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// The Atomic blast after its first flash (web: js/nuke.js, the same phases): a ball of fire that rises and rolls over into a cap, a stem drawn up from the ground, a skirt of dust, a white ring round the column.
/// Nothing is simulated: every puff has its place at every moment. The cap is a ring that turns over as it grows (up the middle, out over the top, down the rim). All sizes are parts of the radius r of the blast,
/// so it looks the same at every size; a bigger one is slower.
/// </summary>
public sealed class Mushroom
{
    const int Cap = 72, Crown = 20, Stem = 40, Skirt = 84, White = 26;
    Vector3 at; float r, t, slow, seed; bool sea; public bool Alive { get; private set; } public float Age => t;
    public float Length => 17 * slow;
    public void Start(Vector3 p, float radius, bool water, float dice) { at = p; r = radius; sea = water; seed = dice * 100; t = 0; slow = Math.Clamp(MathF.Sqrt(radius / 110), 0.55f, 1.8f); Alive = true; }

    static float Frac(float x) => x - MathF.Floor(x);
    float D(int i, int k) => Frac(MathF.Sin(i * 127.1f + k * 311.7f + seed) * 43758.547f);
    static float Ease(float t, float k) => 1 - MathF.Exp(-MathF.Max(0, t) * k);

    void Put(Puffs to, float x, float y, float z, float s, float turn, Color c, float a, float heat, Pic pic, float frame, float lit = 0)
    {
        if (a < 0.01f && heat < 0.01f) return; float ground = at.Y; y = MathF.Max(y, ground + 0.25f * s);
        to.Now(new Puff { X = x, Y = y, Z = z, Life = 1, S0 = s, S1 = s, Turn = turn, R = c.R, G = c.G, B = c.B, A = a, Heat = heat, Pic = pic, Start = frame, FadeOut = 1, Lit = lit, Soft = 0.7f * s });
    }
    public void Draw(Puffs to, float dt, Vector3 wind)
    {
        if (!Alive) return; t += dt; float u = t / slow; if (u > 17) { Alive = false; return; }
        float gone = 1 - Num.Smooth(10, 17, u), h = r * (0.10f + 1.28f * Ease(u, 0.21f)), a = r * (0.05f + 0.40f * Ease(u, 0.30f)), b = r * (0.13f + 0.15f * Ease(u, 0.28f)), hot = MathF.Exp(-0.42f * u), roll = 1.5f * u / (1 + 0.10f * u), dx = wind.X * t * 0.9f, dz = wind.Z * t * 0.9f;
        var dust = sea ? new Color(0.80f, 0.82f, 0.84f) : new Color(0.40f, 0.355f, 0.31f); var soot = dust * (sea ? 0.8f : 0.5f);
        for (int i = 0; i < Cap; i++)
        {
            float f = i * 2.39996f + 0.25f * D(i, 1), q = i * 2.7f + D(i, 2) + roll, cq = MathF.Cos(q), sq = MathF.Sin(q), d = a + b * 0.8f * cq * (0.85f + 0.3f * D(i, 3)), under = 0.5f - 0.5f * sq, s = b * (0.74f + 0.42f * D(i, 4));
            var c = soot.Lerp(dust, 0.35f + 0.65f * Num.Clamp01(0.5f + 0.5f * sq)); float heat = hot * (0.35f + 0.9f * under + 0.6f * Num.Clamp01(-cq));   // the fire is inside and underneath
            Put(to, at.X + MathF.Cos(f) * d + dx, at.Y + h + 0.78f * b * sq, at.Z + MathF.Sin(f) * d + dz, s, f + 0.12f * t * (D(i, 5) - 0.5f), c, 0.95f * gone, 6 * heat, i % 3 == 0 ? Pic.Rough : Pic.Blast, i % 3 == 0 ? 2 + 1.5f * u + 2 * D(i, 6) : 2.5f + 1.25f * u + 2 * D(i, 6), 1.6f * hot);
        }
        for (int i = 0; i < Crown; i++) { float f = i * 2.39996f, d = a * 0.85f * MathF.Sqrt((i + 0.5f) / Crown), s = b * (0.75f + 0.3f * D(i, 11)); Put(to, at.X + MathF.Cos(f) * d + dx, at.Y + h + b * (0.62f - 0.25f * d / a), at.Z + MathF.Sin(f) * d + dz, s, f, dust * (0.85f + 0.25f * D(i, 12)), 0.95f * gone, 5 * hot * hot, i % 2 == 0 ? Pic.Rough : Pic.Blast, 2 + 1.35f * u + 2 * D(i, 13), hot); }
        float risen = Num.Smooth(0.35f, 2.2f, u); for (int i = 0; i < Stem && risen > 0; i++)
        {
            float k = Frac((i + D(i, 21)) / Stem + 0.075f * u), f = i * 2.39996f + 0.5f * u, wide = r * (0.055f + 0.16f * MathF.Pow(1 - k, 4) + 0.06f * k * k), s = r * (0.10f + 0.075f * (1 - k) + 0.05f * k) * (0.75f + 0.6f * D(i, 25)), lean = k * k;
            Put(to, at.X + MathF.Cos(f) * wide * 0.7f + dx * lean, at.Y + k * h, at.Z + MathF.Sin(f) * wide * 0.7f + dz * lean, s, f, soot.Lerp(dust, 0.4f + 0.5f * D(i, 22)), 0.95f * risen * gone * Num.Smooth(0, 0.06f, k), u < 5 ? 0.9f * hot * k * k : 0, D(i, 23) < 0.35f && u < 5 ? Pic.Rough : Pic.Billow, u < 5 && D(i, 23) < 0.35f ? 3 + 1.5f * u : 4 * t + 32 * D(i, 24), 1.4f * hot * k);
        }
        float skirt = Num.Smooth(0.05f, 0.35f, u) * (1 - Num.Smooth(6, 12.5f, u)); for (int i = 0; i < Skirt && skirt > 0; i++)
        {
            float f = (i + 0.7f * D(i, 31)) * Num.Tau / Skirt, d = r * (0.16f + (0.70f + 0.42f * D(i, 32)) * Ease(u, 0.62f)), s = r * (0.07f + 0.17f * Ease(u, 0.4f)) * (0.55f + 0.75f * D(i, 33));   /* large and small ones side by side: a wall, not a row of balls */
            Put(to, at.X + MathF.Cos(f) * d, at.Y + s * (0.25f + 0.35f * D(i, 34)), at.Z + MathF.Sin(f) * d, s, f * 3, dust * (0.9f + 0.3f * D(i, 35)), (i % 3 == 0 ? 0.85f : 0.6f) * skirt, 0, i % 3 == 0 ? Pic.Billow : Pic.Wisp, 5 * t + 32 * D(i, 36), 0.5f * hot);
        }
        float mist = Num.Smooth(0.5f, 1.1f, u) * (1 - Num.Smooth(1.8f, 4.2f, u)); for (int i = 0; i < White && mist > 0; i++) { float f = i * Num.Tau / White, d = r * (0.30f + 0.17f * u); Put(to, at.X + MathF.Cos(f) * d, at.Y + 0.55f * h, at.Z + MathF.Sin(f) * d, r * 0.085f, f, new Color(0.92f, 0.95f, 1), 0.38f * mist, 0, Pic.Wisp, 32 * D(i, 41)); }
    }
}
