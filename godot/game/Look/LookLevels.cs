using System;

namespace Deepmaw;

/// <summary>What a quality level costs. High is meant for a GTX 1660 SUPER at 1640 x 923.</summary>
public record LookLevel(string Name, int Dome, float ShadowReach, bool Ao, bool Bounce, bool Mirror, int MirrorSteps, bool Volume, bool Taa, float Scale, int Drops, int Lights);

/// <summary>All quality levels, in one place.</summary>
public static class LookLevels
{
    public static readonly LookLevel Low = new("low", 512, 220, false, false, false, 0, false, false, 0.67f, 1500, 0);
    public static readonly LookLevel Medium = new("medium", 768, 400, true, false, false, 0, false, false, 0.77f, 4000, 12);
    public static readonly LookLevel High = new("high", 1024, 700, true, false, true, 40, false, true, 1, 9000, 32);
    public static readonly LookLevel Ultra = new("ultra", 1536, 1100, true, true, true, 64, true, true, 1, 14000, 64);
    public static readonly LookLevel[] All = { Low, Medium, High, Ultra };
    public static LookLevel Named(string n) => Array.Find(All, l => l.Name == n) ?? High;
}
