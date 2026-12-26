using System; using Deepmaw.Core; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The ground under a person's feet when a monster walks (core/Play/Quake.cs).</summary>
static class QuakeChecks
{
    public static void Run()
    {
        var R = new float[] { 2, 6, 14 }; var D = new float[] { 20, 60, 200, 600 }; Console.WriteLine("      R    " + string.Join("", Array.ConvertAll(D, d => $"{d,8} m             ")));
        foreach (float r in R) Console.WriteLine($"  {r,5}  " + string.Join("", Array.ConvertAll(D, d => $"{Quake.Strength(r, d),6:F3}' {Quake.Swings(r, d),4:F1}/s {Quake.Lasts(r, d),4:F2}s +{Quake.Arrives(r, d, 6, 0.35f),4:F2}s |")) + "   (degrees, swings a second, how long, arrives after)");
        bool falls = true, grows = true; float jump = 0; for (float r = 1.3f; r < 60; r *= 1.1f) for (float d = 1; d < 2000; d *= 1.05f) { falls &= Quake.Strength(r, d * 1.05f) < Quake.Strength(r, d); grows &= Quake.Strength(r * 1.1f, d) > Quake.Strength(r, d); jump = MathF.Max(jump, Quake.Strength(r, d) / Quake.Strength(r, d * 1.05f)); }
        Check("quake: nearer and bigger is always stronger, and never jumps", falls && grows && jump < 1.1f, $"at most {jump:F3} times for 5 % nearer"); Check("quake: small ones are not felt", Quake.Strength(1.2f, 5) == 0 && Quake.Strength(1, 1) == 0, "");
        Check("quake: far, next street and here are three things", R[2] > 0 && Quake.Strength(14, 20) > 1.8f * Quake.Strength(14, 60) && Quake.Strength(14, 60) > 2 * Quake.Strength(14, 200) && Quake.Strength(14, 200) > 2 * Quake.Strength(14, 600), $"{Quake.Strength(14, 20):F2} {Quake.Strength(14, 60):F2} {Quake.Strength(14, 200):F3} {Quake.Strength(14, 600):F3}");
        Check("quake: a small one near is not a giant far away", Quake.Swings(2, 20) > 2 * Quake.Swings(14, 200) && Quake.Lasts(14, 200) > 3 * Quake.Lasts(2, 20), $"{Quake.Swings(2, 20):F1} against {Quake.Swings(14, 200):F1} swings a second");
        Console.WriteLine("  how plainly things tell of it: " + string.Join("  ", Array.ConvertAll(R, r => $"R {r}: " + string.Join(" ", Array.ConvertAll(D, d => $"{Quake.Tells(r, d):F2}"))))); Check("quake: a puddle tells of what nobody feels, and small ones are left to the ear", Quake.Tells(14, 600) > 0.2f && Quake.Tells(6, 200) > 0.3f && Quake.Tells(2, 600) == 0 && Quake.Tells(1.2f, 5) == 0, "");
        { int told = 0; float first = 0; var e = new Quake(); e.Arrived += (_, _, _, _) => { told++; }; e.Step(14, 600, 6, 0.35f, 1); for (int i = 0; i < 120; i++) { e.Tick(1 / 60f, 0); if (told > 0 && first == 0) first = i / 60f; } Check("quake: each step tells once, when it arrives", told == 1 && MathF.Abs(first - Quake.Arrives(14, 600, 6, 0.35f)) < 0.04f, $"{told} after {first:F2} s"); }
        var q = new Quake(); float most = 0, step = 0, was = 0; for (int i = 0; i < 1200; i++) { if (i % 9 == 0) for (int k = 0; k < 3; k++) q.Step(40, 5, 6, 1, i % 2 * 2 - 1); q.Tick(1 / 60f, 1); most = MathF.Max(most, MathF.Sqrt(q.Pitch * q.Pitch + q.Roll * q.Roll)); step = MathF.Max(step, MathF.Abs(q.Pitch - was)); was = q.Pitch; }
        Check("quake: three giants on one's toes stay within 1.1 degrees", most <= Quake.Most * 1.001f && most > 0.5f * Quake.Most, $"{most * 57.3f:F2} degrees, {step * 57.3f:F2} from one picture to the next"); q.Tick(1 / 60f, 0); Check("quake: the switch takes it from the picture, not from the ground", q.Pitch == 0 && q.Down == 0 && q.Felt > 0.3f, $"{q.Felt:F2}");
    }
}
