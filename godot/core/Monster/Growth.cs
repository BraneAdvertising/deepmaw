using System;

namespace Deepmaw.Core;

/// <summary>The laws of size (web: PACE and baseSpeed in js/monster.js). A monster of radius R is 2.3 R tall; its mass is that of a ball of radius R.</summary>
public static class Growth
{
    public const float StartR = 0.1f, RefR = 1.1f;
    public const float EatMax = 1.25f, EatMin = 0.045f;
    public const float Swallow = 1.3f;
    /// <summary>Most a monster can grow per second as a part of its mass, up to R 5.5; above that it falls.</summary>
    public const float RateSmall = 0.042f, RateR = 5.5f, RateExp = 0.8f, StomachMax = 3;
    public const float ModelHeight = 2.3f;

    public static float MassOf(float r) => 4.18879f * r * r * r;
    public static float RadiusOf(float m) => MathF.Cbrt(m / 4.18879f);
    /// <summary>How far distances set for a normal small monster shrink for a hatchling.</summary>
    public static float Small(float r) => r >= RefR ? 1 : MathF.Max(0, r / RefR);
    /// <summary>Metres a second; above 276 m the laws of the next stage take over bit by bit (core/Scale/Ladder.cs).</summary>
    public static float Speed(float r) => r <= 120 ? CitySpeed(r) : Ladder.Metres(speed, r);
    static readonly Func<float, float> speed = CitySpeed; static readonly Func<int, float, float> bonus = StageBonus, cap = StageCap, late = StageLate;
    static float CitySpeed(float r)
    {
        float v = r >= RefR ? 4.6f + 2.2f * MathF.Pow(r, 0.8f) : (4.6f + 2.2f * MathF.Pow(RefR, 0.8f)) * MathF.Pow(r / RefR, 0.7f);
        return MathF.Max(v, 1.25f * r);
    }
    /// <summary>A knock carries a big body as far in its own lengths as a small one, but slowly: 1 up to R 8, twice the time from R 80 on (fight lane; the pace of SizeTime in Combat/Tuning.cs).</summary>
    public static float Inertia(float r) => r <= 8 ? 1 : MathF.Min(2, MathF.Pow(r / 8, 0.3f));
    public static float Gravity(float r) => 34 * MathF.Max(1, r / 20);
    /// <summary>Early meals count more, so the first minutes move on (web: gain).</summary>
    public static float EarlyBonus(float r) => r <= 120 ? StageBonus(0, r) : Ladder.Rate(bonus, r);
    static float StageBonus(int stage, float r) => 1 + 1.4f * (1 - Num.Smooth(1, 6.5f, r));
    public static float RateCap(float r) => r <= 120 ? StageCap(0, r) : Ladder.Rate(cap, r);
    static float StageCap(int stage, float r) => RateSmall * MathF.Min(1, MathF.Pow(RateR / r, RateExp)) * (stage == 0 ? 1 + 3 * Num.Smooth(8, 40, r) : Ladder.Stages[stage].Pace);
    /// <summary>In the city meals count more and more from 18 m up, because houses do not grow with the monster (web: lateK, lateGov of the first tier).</summary>
    public static float LateBonus(float r) => r <= 8 ? 1 : r <= 120 ? StageLate(0, r) : Ladder.Rate(late, r);
    static float StageLate(int stage, float r) => stage == 0 ? 1 + 30 * Num.Smooth(8, 40, r) : 1;
    /// <summary>0 hatchling, 1, 2, 3 full grown: which model is shown.</summary>
    public static int Form(float r) => r < 1.8f ? 0 : r < 6 ? 1 : r < 17 ? 2 : 3;
}
