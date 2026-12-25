using System;
using System.Numerics;

namespace Deepmaw.Core.Motion;

/// <summary>A change from one motion to another without a jump and without a frozen cross-fade: what the new one is away from the old, in place and in speed, is carried over and dies away on a critically damped spring ("inertialization"; idea read in Daniel Holden's Spring-It-On and the talks it names, written from scratch). For any body; nothing of this game in it.</summary>
public struct Fade
{
    Vector3 x, v;
    public readonly bool Over => x.LengthSquared() + 1e-3f * v.LengthSquared() < 1e-8f;
    /// <summary>The change happens now: the old motion was at 'was' with the speed 'pace', the new one says 'now' (what was still dying away is in 'was' already).</summary>
    public void Start(Vector3 was, Vector3 pace, Vector3 now, Vector3 nowPace = default) { x = was - now; v = pace - nowPace; }
    /// <summary>What to add to the new motion after dt more seconds; half: the seconds in which half of it is gone.</summary>
    public Vector3 Step(float half, float dt)
    {
        if (Over) { x = v = default; return default; } float y = 1.67835f / MathF.Max(1e-4f, half), e = MathF.Exp(-y * dt); var j = v + x * y; x = (x + j * dt) * e; v = (v - j * (y * dt)) * e; return x;
    }
    /// <summary>A turn as a vector (axis times angle, the short way), so that turns can fade as well, and back.</summary>
    public static Vector3 Turn(Quaternion q) { if (q.W < 0) q = -q; var a = new Vector3(q.X, q.Y, q.Z); float s = a.Length(); return s < 1e-6f ? 2 * a : a * (2 * MathF.Atan2(s, q.W) / s); }
    public static Quaternion Turn(Vector3 r) { float a = r.Length(); return a < 1e-6f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(r / a, a); }
    /// <summary>From one turn towards another, but by no more than 'most' radians.</summary>
    public static Quaternion Towards(Quaternion was, Quaternion to, float most) { var d = Turn(Quaternion.Normalize(to * Quaternion.Conjugate(was))); float a = d.Length(); return a <= most ? to : Quaternion.Normalize(Turn(d * (most / a)) * was); }
}
