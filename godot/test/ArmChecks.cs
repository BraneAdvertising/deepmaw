using Deepmaw.Core.Play;
using System; using System.Diagnostics; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The eye's distance (core/Play/EyeArm.cs): whatever happens, the world may not rush away from the player.</summary>
static class ArmChecks
{
    public static void Run()
    {
        const float dt = 1 / 60f; foreach (float r0 in new[] { 0.3f, 1.6f, 7, 53, 300, 2e4f, 3e6f })
        {
            // meals as measured in the climb: R grows 8 % in a second, then nothing for three; walls close and let go; a fight asks for more and less; a leap
            var a = new EyeArm(); float r = r0, worst = 0, step = 0, low = 9, high = 0; var last = new float[60]; for (int i = 0; i < 60 * 60; i++)
            {
                float t = i * dt; if (t % 4 < 1) r *= MathF.Exp(0.08f * dt); float more = (t % 11 < 4 ? 1.33f : 0.92f) * (t % 17 is > 6 and < 8 ? 1.4f : 1), free = t % 9 is > 3 and < 4.5f ? 0.58f : 1; a.Step(r, 1, more, dt); a.Walls(free, dt, i == 0);
                if (i >= 60) worst = MathF.Max(worst, a.Full / last[i % 60] - 1); if (i > 0) step = MathF.Max(step, a.Full / last[(i + 59) % 60] - 1); last[i % 60] = a.Full; float k = a.Base / EyeArm.Frame(r); low = MathF.Min(low, k); high = MathF.Max(high, k);
            }
            Check($"arm: R {r0}: the world never rushes away", worst < 0.16f && step < 0.005f, $"{100 * worst:F1} % in a second at most, {100 * step:F2} % in a picture"); Check($"arm: R {r0}: the hero keeps its place in the picture", low > 0.75f && high < 1.02f, $"{low:F2} to {high:F2} of the distance for its size");
        }
        foreach (float pace in new[] { 0.015f, 0.18f })
        {   /* growth as it is above R 40 (docs/FEEDBACK37.md, 7, 10, 13): once and three times the speed, in bursts of a second and a half */
            var a = new EyeArm(); float r = 40, most = 0, back = 0, low = 9, high = 0, top = 0; var last = new float[60]; for (int i = 0; i < 60 * 60; i++) { float t = i * dt; if (t % 4 < 1.5f) r *= MathF.Exp(pace * dt); a.Step(r, 1, 1, dt); a.Walls(1, dt, i == 0); float size = EyeArm.Frame(r) / a.Full; if (i >= 60) most = MathF.Max(most, MathF.Abs(size / last[i % 60] - 1)); last[i % 60] = size; low = MathF.Min(low, size); high = MathF.Max(high, size); top = MathF.Max(top, size); back = MathF.Max(back, top / size - 1); }
            Check($"arm: growing by {100 * pace:F1} % a second in bursts, he stays as large in the picture", most < 0.06f && back < 0.03f && high < 1.12f, $"changes by {100 * most:F1} % in a second at most, {low:F2} to {high:F2}, shrinks again by {100 * back:F1} % at most");
        }
        foreach (float r in new[] { 17f, 100, 7e5f })
        {   // a fight: the framing of the opponent swings between 0.9 and 1.35, knock-downs ask for a close-up of a quarter
            var a = new EyeArm(); float near = 0, far = 0; var last = new float[60]; for (int i = 0; i < 60 * 90; i++) { float t = i * dt; a.Step(r, 1, (t % 5 < 2.5f ? 1.35f : 0.9f) * (t % 13 < 1.5f ? 0.76f : 1), dt); a.Walls(1, dt, i == 0); if (i >= 60) { near = MathF.Max(near, 1 - a.Full / last[i % 60]); far = MathF.Max(far, a.Full / last[i % 60] - 1); } last[i % 60] = a.Full; }
            Check($"arm: R {r}: a fight moves the eye as slowly as growth does", near < 0.035f && far < 0.035f, $"nearer {100 * near:F1} %, farther {100 * far:F1} % in a second");
        }
        { var a = new EyeArm(); a.Step(5, 1, 1, dt); a.Walls(1, dt, true); int n = 0; while (a.Room > 0.6f && n < 600) { a.Step(5, 1, 1, dt); a.Walls(0.55f, dt); n++; } Check("arm: before a wall it is in at once", n < 20, $"{n} pictures"); }
        { var a = new EyeArm(); a.Step(5, 1, 1, dt); for (int i = 0; i < 90; i++) a.Step(5, 1.5f, 1, dt); Check("arm: the player's own zoom obeys", a.Arm > 1.45f * EyeArm.Frame(5), $"{a.Arm / EyeArm.Frame(5):F2} after 1.5 s"); }
    }
}
