using System;

namespace Deepmaw.Core.Play;

/// <summary>The eye at a meal, without the engine (game/Camera/ChaseCamera.cs draws from it): from behind, what a monster has in its jaws is hidden by its own head. For a meal that is large for it the eye goes softly round to the side to which it turns its head (Mover.Free), nearer, the mouth in the middle, and back after the swallow; milder while it walks slowly.
/// Only the picture: the player's own angle, by which he walks, stays as it is.</summary>
public sealed class MealEye
{
    /// <summary>How far round, how much nearer, standing and walking slowly; from which share of the monster's size a meal counts (a car at R 8, a person at R 1.5, not a person at R 8), up to which one is drawn in the jaws; seconds from its end until the next one may do so (about 9 from one to the next).</summary>
    public const float Round = 0.92f, Near = 0.33f, Walking = 0.52f, NearWalking = 0.12f, Least = 0.17f, Most = 1.3f, Pause = 6; const float There = 0.9f, Back = 2, Slow = 1.4f, Stands = 0.35f, Still = 0.12f;
    /// <summary>Radians to add to the way the eye looks; share of the distance.</summary>
    public float Swing => -side * Num.Lerp(Walking, Round, bold) * Ease(k); public float Zoom => 1 - Num.Lerp(NearWalking, Near, bold) * Ease(k); /* how far the mouth is to be in the middle, 0 to 1 */ public float Middle => bold * Ease(k); public bool Out => left > 0; public int Times { get; private set; }
    const float Longest = 3.5f, After = 0.2f, Stay = 1.7f /* DEEPMAW swallows in a second: there and back at once was a wobble */; float k, bold, stood, left, rest, fresh, turned = 9, was = float.NaN; int meals = -1, side = 1, last = -1, same; static float Ease(float t) => t * t * (3 - 2 * t);
    public void Cut() { k = left = rest = fresh = 0; was = float.NaN; meals = -1; turned = 9; }
    /// <param name="count">Monster.Meals</param><param name="kind">what it was: the same is not shown three times in a row</param><param name="share">size of the last meal in R</param><param name="free">the side of the head that shows, 1 its left, -1 its right</param><param name="dining">the body still has it in hand or mouth (Mover.Dining)</param><param name="pace">R a second</param><param name="yaw">the player's own angle</param><param name="behind">radians between it and the way the monster looks</param><param name="may">nothing else has the eye: no fight, no rival near, no story, no calm setting</param>
    public void Step(int count, int kind, float share, float free, bool dining, float pace, float yaw, float behind, bool may, float dt)
    {
        float by = float.IsNaN(was) ? 0 : MathF.Abs(Num.AngDiff(was, yaw)); was = yaw; turned = by > Still * dt ? 0 : turned + dt; bool calm = may && pace < Slow && turned > 0.4f; if (meals >= 0 && count != meals && share is >= Least and <= Most) fresh = 0.3f; else fresh -= dt; meals = count; rest -= dt; if (rest < -30) same = 0; /* after a long while it may be seen again */
        if (left > 0) { left -= dt; stood += dt; if (!dining) left = MathF.Min(left, MathF.Max(After, Stay - stood)); if (!calm) left = 0; if (left <= 0) rest = Pause; }
        else if (fresh > 0 && dining && calm && rest <= 0 && k <= 0 && MathF.Abs(behind) < 1 && (kind != last || same < 2)) { same = kind == last ? same + 1 : 1; last = kind; bold = pace < Stands ? 1 : 0; side = free < 0 ? -1 : 1; left = Longest; stood = 0; Times++; }
        if (pace > Stands && k > 0) bold = MathF.Max(0, bold - dt / 1.2f); k = Math.Clamp(k + (left > 0 ? dt / There : -dt / Back), 0, 1);
    }
}
