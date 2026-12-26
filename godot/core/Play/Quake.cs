using System;
using Deepmaw.Core.Sound;

namespace Deepmaw.Core.Play;

/// <summary>What a person on foot feels of a monster's steps in the ground: one law for every mode on foot, without the engine. How strong says how near and how big, how slow and how long says how big alone, and it comes with the sound of the same step (Hearing).
/// Small and bounded, for the eye only: whoever draws adds Down, Pitch and Roll to the picture and leaves the aim alone.</summary>
public sealed class Quake
{
    /// <summary>The most the eye may tilt, radians (1.1 degrees), however many giants tread at once.</summary>
    public const float Most = 0.0192f;
    /// <summary>How hard the ground jumps, degrees of tilt at the height of the push. r: size of the monster, d: metres to its foot. Nothing below R 1.2, all of it from R 2 on.</summary>
    public static float Strength(float r, float d) { float x = 4 * MathF.Pow(r / 14, 1.25f) * MathF.Pow(1 + MathF.Max(0, d) / 25, -1.75f) * Num.Smooth(1.2f, 2, r); return 1.5f * x / (x + 1.4f); }
    /// <summary>Swings a second and seconds until it has died down to a third: short and light for a small one, low and long for a giant; far away the quick part is lost.</summary>
    public static float Swings(float r, float d) => Math.Clamp(9 * MathF.Pow(2 / r, 0.6f), 1.8f, 9) * (1 - 0.3f * Num.Smooth(60, 500, d));
    public static float Lasts(float r, float d) => Math.Clamp(0.10f * MathF.Pow(r / 2, 0.65f), 0.08f, 0.9f) * (1 + 0.5f * Num.Smooth(60, 500, d));
    /// <summary>Seconds after the step in which the push arrives: the delay with which the same step is heard (game/Audio/SoundView.cs, Play). arm: the yardstick of the ear on foot, of: the size it hears with.</summary>
    public static float Arrives(float r, float d, float arm, float of) { float u = d / (MathF.Max(0.1f, arm) * MathF.Sqrt(Math.Clamp(r / of, 1, 1000))); return MathF.Min(1.2f, Math.Clamp(0.035f * (u - 4), 0, 0.45f) * (0.6f + 4.5f * Hearing.Of(r))); }

    struct Push { public float At, Hard, Turn, Fade, Side; } readonly Push[] all = new Push[24]; int next; float now;
    /// <summary>Metres the eye goes down, radians it nods and rolls.</summary>
    public float Down { get; private set; } public float Pitch { get; private set; } public float Roll { get; private set; }
    /// <summary>0..1: how hard the ground trembles now, without its swings: for puddles, leaves, windows and dust near the person. Not lowered by the player's switch.</summary>
    public float Felt { get; private set; }
    /// <summary>A foot came down so far away. side: -1 or 1, which way it rolls.</summary>
    public void Step(float r, float d, float arm, float of, float side)
    {
        float hard = Strength(r, d); if (hard < 0.004f) return; ref var p = ref all[next]; next = (next + 1) % all.Length; p = new Push { At = now + Arrives(r, d, arm, of), Hard = hard, Turn = Swings(r, d) * Num.Tau, Fade = 1 / Lasts(r, d), Side = side < 0 ? -1 : 1 };
    }
    public void Clear() { Array.Clear(all); Down = Pitch = Roll = Felt = 0; }
    /// <param name="much">the player's switch, 0..1</param>
    public void Tick(float dt, float much)
    {
        now += dt; float nod = 0, roll = 0, felt = 0; foreach (ref var p in all.AsSpan())
        {
            float t = now - p.At; if (p.Hard <= 0 || t < 0) continue; float left = MathF.Exp(-t * p.Fade); if (left < 0.01f) { p.Hard = 0; continue; }
            float rise = 1 - MathF.Exp(-t * p.Turn), a = p.Hard * left * rise; nod += a * MathF.Sin(t * p.Turn); roll += a * p.Side * MathF.Sin(t * p.Turn * 0.8f); felt += p.Hard * left;
        }
        float k = Num.Clamp01(much) * Num.Tau / 360, big = MathF.Sqrt(nod * nod + 0.16f * roll * roll) * k, cut = big > Most ? Most / big : 1; Pitch = nod * k * cut; Roll = 0.4f * roll * k * cut; Down = 1.6f * Pitch; Felt = Num.Clamp01(felt / 1.1f);
    }
}
