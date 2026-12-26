using System;

namespace Deepmaw.Core.Sound;

/// <summary>What a person on foot hears of a monster. They get no dot, no arrow and no distance: the ear has to tell far, next street and here, and large from small. So this law counts in metres, not in arms: how loud says size and distance together, how dull, how late and what rattles says the distance alone (the pitch of the step says the size, SoundBank).
/// far, from 150 m: only a dull thud and its echo from the town. next street, 30 to 150 m: the body of the step, and the windows beside one rattle. here: everything, stone and pavement.</summary>
public static class Afoot
{
    /// <summary>Below this size it is an animal among others.</summary>
    public const float From = 0.8f;
    /// <summary>0..1 of what it is beside the foot. It carries further the larger it is: a step of R 2 is lost some 200 m away, one of R 14 beyond 1 km.</summary>
    public static float Gain(float r, float metres) { float d = MathF.Max(0, metres) / (13 * MathF.Pow(MathF.Max(0.1f, r) / 6, 0.85f)); return MathF.Pow(1 + d * d, -0.4f) * (1 - Num.Smooth(110, 170, d)); }
    /// <summary>Hz: walls and air take the top. By the way alone, the same for every size.</summary>
    public static float Dull(float metres) => metres <= 18 ? 20000 : Math.Clamp(20000 * MathF.Pow(18 / metres, 1.75f), 240, 20000);
    /// <summary>Windows and tins beside the ear, 0..1: not far away, and not where the step itself drowns them.</summary>
    public static float Rattle(float r, float metres) => Num.Smooth(1.6f, 8, r) * Num.Smooth(14, 40, metres) * (1 - Num.Smooth(90, 170, metres));
    /// <summary>The answer of the streets, 0..1 of the step, and the seconds until it comes.</summary>
    public static float Echo(float metres) => 0.62f * Num.Smooth(60, 240, metres); public static float EchoAfter(float metres) => 0.22f + 0.5f * Num.Clamp01(metres / 600);
    /// <summary>Seconds until it is heard: sound lags in every mode by the size of what makes it (SoundView.Play); the ground shakes under the feet at the same moment (core/Play/Quake.cs, Arrives).</summary>
    public static float Late(float r, float metres, float arm, float of) => MathF.Min(1.2f, Lag(r, metres, arm, of) * (0.6f + 4.5f * Hearing.Of(r)));
    static float Lag(float r, float metres, float arm, float of) => Math.Clamp(0.035f * (metres / (MathF.Max(0.1f, arm) * MathF.Sqrt(Math.Clamp(r / of, 1, 1000))) - 4), 0, 0.45f);
    /// <summary>In words, for tests: 0 here, 1 next street, 2 far.</summary>
    public static int Zone(float metres) => metres < 30 ? 0 : metres < 150 ? 1 : 2;
    public static Heard Hear(in Heard was, float r, float metres, float arm, float of) => new(MathF.Max(was.Gain * MathF.Min(1, Dull(metres) / 2500), Gain(r, metres)), Dull(metres), Lag(r, metres, arm, of), was.Far);
}

/// <summary>The fear of one who is hunted, 0..1. It jumps when one is seen, builds with the time in sight, full after some twelve seconds, and falls away over some eight when the sight is lost. metres counts only for the hunter, who sees its prey anyway; a person is never told by the music how near the monster is: pass Unknown.</summary>
public struct Fear
{
    public const float Unknown = 40, Peace = 20; bool met; public float Now { get; private set; } /* seconds seen without a break, and since then */ public float Seen { get; private set; } public float Lost { get; private set; }
    /// <summary>In the picture in which one is seen: 2 after twenty seconds of peace (or for the first time), the strings jump in; 1 after less, a soft swell; after a blink nothing. Otherwise 0.</summary>
    public int Step(float dt, bool seen, float metres)
    {
        float near = 1 - Num.Smooth(8, 90, metres); if (seen) { int begins = Seen > 0 ? 0 : !met || Lost >= Peace ? 2 : Lost > 2.5f ? 1 : 0; met = true; Seen += dt; Lost = 0; float top = 0.55f + 0.45f * MathF.Max(near, Num.Clamp01(Seen / 14)); Now = MathF.Min(MathF.Max(Now, 0.30f + 0.15f * near), top) ; Now = MathF.Min(top, Now + dt * (0.045f + 0.16f * near)); return begins; }
        Seen = 0; Lost += dt; if (Lost > 0.8f) Now = MathF.Max(0, Now - dt / 8); return 0;
    }
}
