using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>
/// The Earth is a ball in the picture (game/Look/Ball.cs, shaders/look/ball.gdshaderinc) and flat in the rules. From a body a tenth of its size on that shows: on a flat ground the feet stood 0.1 R above the ball, a tail 1 R,
/// and a whole rival three lengths away 0.7 R and more. This ground falls away as the ball does, and Place puts the body on it.
/// Far from the hero a body stands upright on the ball where it is (Over 1). Close to the hero it shares the hero's level (Over 0), or jaws and hands that hold each other in the rules would part in the picture; then only its legs reach down.
/// </summary>
public sealed class RoundGround : IGround
{
    public IGround Flat; float k, x0, z0, low, atX, atZ, bend, held, bodyX, bodyZ;
    public float Over { get; private set; } /// <summary>Is the ball small enough to matter for a body of this size?</summary>
    public bool Rolls => k > 0;
    /// <summary>bend: 1 / radius of the ball as drawn, which touches the ground at (atX, atZ), under the hero; held: 1 on the Earth, 0 in space; x, z, r: the body.</summary>
    public void Set(float bend, float held, float atX, float atZ, float x, float z, float r)
    {
        this.bend = bend; this.held = held; this.atX = atX; this.atZ = atZ; bodyX = x; bodyZ = z; float dx = x - atX, dz = z - atZ, d = MathF.Sqrt(dx * dx + dz * dz), b = bend * held; Over = Num.Smooth(1.6f, 3.2f, d / r);
        k = b * r < 0.002f ? 0 : b; low = 0.5f * k * d * d * Over * (1 - Over); x0 = Num.Lerp(atX, x, Over); z0 = Num.Lerp(atZ, z, Over);
    }
    public float HeightAt(float x, float z, float y) { float g = Flat.HeightAt(x, z, y); if (k <= 0) return g; float dx = x - x0, dz = z - z0; return g - low - 0.5f * k * (dx * dx + dz * dz); }
    /// <summary>Where a point p of the body, set down flat, is drawn, and how the body leans: all of it turns round the point where the monster stands.</summary>
    public (Vector3 at, Quaternion lean) Place(Vector3 p)
    {
        float on = Over * held, dx = bodyX - atX, dz = bodyZ - atZ, d = MathF.Sqrt(dx * dx + dz * dz); if (bend <= 0 || on <= 0 || d < 1e-3f) return (p, Quaternion.Identity);
        float a = MathF.Min(d * bend, MathF.PI), s = MathF.Sin(a), h = MathF.Sin(a / 2), way = s / bend / d; var foot = new Vector3(bodyX, 0, bodyZ); var q = new Vector3(atX + dx * way, -2 * h * h / bend, atZ + dz * way);
        float half = 0.5f * on * a, sh = MathF.Sin(half); var lean = new Quaternion(dz / d * sh, 0, -dx / d * sh, MathF.Cos(half)); return (Vector3.Lerp(foot, q, on) + Vector3.Transform(p - foot, lean), lean);
    }
}
