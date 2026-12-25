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
        { var a = new EyeArm(); a.Step(5, 1, 1, dt); a.Walls(1, dt, true); int n = 0; while (a.Room > 0.6f && n < 600) { a.Step(5, 1, 1, dt); a.Walls(0.55f, dt); n++; } Check("arm: before a wall it is in at once", n < 20, $"{n} pictures"); }
        { var a = new EyeArm(); a.Step(5, 1, 1, dt); for (int i = 0; i < 90; i++) a.Step(5, 1.5f, 1, dt); Check("arm: the player's own zoom obeys", a.Arm > 1.45f * EyeArm.Frame(5), $"{a.Arm / EyeArm.Frame(5):F2} after 1.5 s"); }
    }
}
