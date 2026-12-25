using System;
using System.Numerics;

namespace Deepmaw.Core.Motion;

/// <summary>Where a foot has to come down: numbers for any body on legs, nothing of this game in it. After the idea of the capture point (a foot stands well where the body will come to rest over it); written from scratch.</summary>
public static class Footing
{
    /// <summary>How quickly a body brakes: the rate of a speed that dies away as exp(-rate t), read off two speeds that follow each other. 0: it does not brake.</summary>
    public static float Braking(float before, float now, float dt) => before < 1e-4f || now >= before || dt <= 0 ? 0 : MathF.Min(40, MathF.Log(before / MathF.Max(1e-5f * before, now)) / dt);
    /// <summary>The seconds at today's speed that a braking body still goes within the next t seconds: t itself without braking, never more than 1 / rate.</summary>
    public static float Coasts(float rate, float t) => rate * t < 1e-3f ? t : (1 - MathF.Exp(-rate * t)) / rate;
    /// <summary>How far a joint has to come straight down until a limb of that length reaches from it to its foot. from: joint less foot, Y up. Where the foot is farther aside than the limb is long: as far as the two can be at one height.</summary>
    public static float Drop(Vector3 from, float length) { float flat = from.X * from.X + from.Z * from.Z, high = MathF.Sqrt(MathF.Max(0, length * length - flat)); return MathF.Max(0, from.Y - high); }
}
