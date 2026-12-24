using System;

namespace Deepmaw.Core.Sound;

/// <summary>What reaches the ear of a sound made somewhere: 0..1, how dull it is, how late it comes, and how far away it seems in yardsticks.</summary>
public readonly record struct Heard(float Gain, float Cutoff, float Delay, float Far);

/// <summary>One law of distance and one of size for every sound (web: js/audio.js att, bigOf). The yardstick is the arm of the chase camera, so a fight two arms away
/// sounds the same to a hatchling and to a titan.</summary>
public static class Hearing
{
    /// <summary>0 a hatchling of 20 cm .. 0.75 a titan at the end of the city .. 1 an eater of stars. Every sound is chosen by it.</summary>
    public static float Big(float r, int stage = 0)
    {
        if (!(r > 0)) r = 1;
        if (stage <= 0) return 0.75f * Num.Clamp01(MathF.Log(r / 0.1f) / MathF.Log(1200));
        return 0.75f + 0.25f * Num.Clamp01((stage - 1 + Num.Clamp01(MathF.Log(r / 1.4f) / MathF.Log(30 / 1.4f))) / 5);
    }
    /// <summary>The same for a radius in metres: beyond the city the ladder says in which measure it counts (core/Scale/Ladder.cs).</summary>
    public static float Of(float r) { int i = Ladder.StageOf(r); return i == 0 ? Big(r) : Big(r / Ladder.Stages[i].Unit, i); }
    const float Sharp = 12, Fall = 1.57f, Air = 0.065f, End = 18;
    /// <summary>arm: the yardstick in metres; carry: 1 for a footstep, 2 to 3 for what carries further, 4 and more for blasts and air raid sirens, which keep a longer law.</summary>
    public static Heard At(float distance, float arm, float carry = 1, float sourceR = 0, float heroR = 0)
    {
        carry = Math.Clamp(carry, 0.5f, 6); bool huge = carry >= 4; float near = huge ? 1.2f : 1, end = huge ? 30 : End;
        float k = MathF.Pow(carry, huge ? 0.35f : 0.12f) * (sourceR > 0 && heroR > 0 ? MathF.Sqrt(Math.Clamp(sourceR / heroR, 1, 1000)) : 1), u = distance / (MathF.Max(1e-5f, arm) * k);
        if (!(u < end)) return new Heard(0, 300, 0, u);
        float g = huge ? MathF.Pow(1 + MathF.Pow(u / near, 6), -1.7f / 6) : MathF.Pow(1 + MathF.Pow(u, Sharp), -Fall / Sharp) * MathF.Exp(-Air * MathF.Max(0, u - 1));
        g *= 1 - Num.Smooth(0.6f * end, end, u);
        return new Heard(g, u <= near ? 20000 : Math.Clamp(20000 * MathF.Pow(near / u, 1.4f), 300, 20000), Math.Clamp(0.035f * (u - 4), 0, 0.45f), u);
    }
}
