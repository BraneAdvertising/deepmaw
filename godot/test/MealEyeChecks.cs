using System; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The eye at a meal (core/Play/MealEye.cs).</summary>
static class MealEyeChecks
{
    public static void Run()
    {
        const float dt = 1 / 60f; (float most, float step, MealEye e, float gone) Meal(float share, float pace = 0, bool may = true, float turn = 0, float free = 1, float behind = 0, float again = 99, float eats = 2.2f, bool kinds = false, float every = 0, int length = 900)
        {
            var e = new MealEye(); float most = 0, step = 0, was = 0, yaw = 1, gone = 0; int n = 0; float since = 9; for (int i = 0; i < length; i++) { float t = i * dt; since += dt; if (i == 60 || t > again && n == 1 || every > 0 && t > 1 + n * every) { n++; since = 0; } yaw += (t > 1.6f && t < 1.8f ? turn : 0) * dt; e.Step(n, kinds ? n : 5, share, free, since < eats, pace, yaw, behind, may, dt); if (MathF.Abs(e.Swing) > MathF.Abs(most)) most = e.Swing; step = MathF.Max(step, MathF.Abs(e.Swing - was)); was = e.Swing; if (was != 0) gone = t; }
            return (most, step / dt, e, gone);
        }
        var (a, v, one, gone) = Meal(0.3f); Check("meal eye: a large meal turns it 45 to 60 degrees, softly, and it goes back", MathF.Abs(a) * 57.3f is > 45 and < 60 && v < 1.7f && one.Swing == 0 && one.Zoom == 1, $"{a * 57.3f:F0} degrees, at most {v * 57.3f:F0} a second");
        { float brief = Meal(0.3f, eats: 0.95f).gone - 1; Check("meal eye: a short meal is no wobble", brief is > 3.2f and < 4, $"{brief:F1} s in all"); } Check("meal eye: to the side the head turns to", Meal(0.3f).most < 0 && Meal(0.3f, free: -1).most > 0, ""); Check("meal eye: not for a crumb, not running, not in a fight, not seen from before", Meal(0.12f).most == 0 && Meal(0.3f, pace: 3).most == 0 && Meal(0.3f, may: false).most == 0 && Meal(0.3f, behind: 2).most == 0, "");
        Check("meal eye: lets go as soon as the player turns the view", Meal(0.3f, turn: 1).gone < gone - 0.7f, $"back after {Meal(0.3f, turn: 1).gone - 1:F1} s instead of {gone - 1:F1}"); Check("meal eye: not twice within some seconds", Meal(0.3f, again: 5).e.Times == 1 && Meal(0.3f, again: 11).e.Times == 2, ""); { float w = MathF.Abs(Meal(0.3f, pace: 1).most) * 57.3f; Check("meal eye: milder while it walks slowly", w is > 25 and < 35, $"{w:F0} degrees"); int all = Meal(0.3f, kinds: true, every: 3, length: 3600).e.Times, alike = Meal(0.3f, every: 3, length: 3600).e.Times; Check("meal eye: a feast of a minute does not tire", all is >= 4 and <= 7 && alike <= 4 /* two, half a minute without, two */, $"{all} times, {alike} of one kind"); }
    }
}
