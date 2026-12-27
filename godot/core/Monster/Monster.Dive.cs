using System;

namespace Deepmaw.Core;

/// <summary>Under water (web: js/swim.js, simpler). Dive held: down, at the latest to the bed; let go: up again by itself; jump held: up fast, and out of the water if it has gathered way. Air is no limit.
/// All of it follows from Y, Vy, Air, Depth and Sunk, so an online guest that knows those can guess it ahead.</summary>
public sealed partial class Monster
{
    /// <summary>Metres its place lies under that of a floating body; 0 afloat, on foot, in the air.</summary>
    public float Sunk;
    /// <summary>All of it is under water, spines too: nobody on land sees it.</summary>
    public bool Hidden => Sunk > 1.2f * R;
    /// <summary>Hidden from someone at this place, whose own size counts: close by it is seen all the same.</summary>
    public bool Unseen(float x, float z, float near) => Hidden && (x - X) * (x - X) + (z - Z) * (z - Z) > (3 * R + near) * (3 * R + near);
    public bool Unseen(Monster by) => Unseen(by.X, by.Z, 4 * by.R);
    float Leap => MathF.Sqrt(2 * Growth.Gravity(R) * (0.9f * R + 0.5f * Growth.Small(R)));
    /// <summary>How fast it leaves the water when it comes up from the deep with all it has (web: bTune in js/swim.js): the feet rise 2.7 R, somewhat less for the largest.</summary>
    float Breach => MathF.Sqrt(2 * Growth.Gravity(R) * R * (2.7f - 0.5f * Math.Clamp(MathF.Log10(MathF.Max(1, R / 8)), 0, 2)));
    /// <summary>0..1: it has burst out of the deep, and how hard, until it is back in the water. For pose, camera and sound.</summary>
    public float Burst;
    float crash;   // how hard it came down on the water in this step, in leaps

    /// <summary>In space the two keys steer up and down. Letting go brings the monster back to the plane of the planets.</summary>
    void Drift(Skies sky, float dt)
    {
        float target = RootedFor > 0 || Downed > 0 ? 0 : In.Down ? -3 * R : In.Jump ? 3 * R : 0;
        float pace = 0.8f * Growth.Speed(R);
        float speed = Math.Clamp(1.6f * (MathF.Max(target, sky.Surface(X, Z)) - Y), -pace, pace);
        Vy = Num.Damp(Vy, speed, 4, dt);
        Y += Vy * dt;
        SpacePose();
    }

    // The ground disappears as soon as the sky opens, before the next movement step.
    internal void SpacePose()
    {
        Air = false;
        Burst = Sunk = crash = 0;
        Depth = 1.3f * R; // Keep the swimming pose and suppress footfalls.
    }

    /// <summary>One step of a body that is under water or on its way there. top: where it floats, bed: where it stands.</summary>
    void Dive(World w, float top, float bed, float dt)
    {
        bool can = RootedFor <= 0 && Downed <= 0, down = In.Down && can, up = In.Jump && can && !down; float pace = Growth.Speed(R) * MoveK, to = down ? -0.5f * pace : up ? 1.1f * Breach : 0.4f * pace;
        Vy = Num.Damp(Vy, to, (up ? 1.15f : 2.4f) / (1 + 0.02f * MathF.Min(R, 60)), dt); Y += Vy * dt; if (Y < bed) { Y = bed; Vy = MathF.Max(0, Vy); }
        if (Y < top || Vy <= 0) return;
        if (up && Vy > 0.4f * Leap) { float k = Num.Smooth(0.3f, 0.75f, Vy / Breach); Air = true; Vy = MathF.Max(MathF.Max(MathF.Min(1.6f * Vy, Breach), 1.18f * Leap), k * Breach); Burst = k; KnockX += MathF.Sin(Yaw) * 1.6f * R * k; KnockZ += MathF.Cos(Yaw) * 1.6f * R * k; w.Emit(EventKind.Splash, X, Y, Z, (1.3f + 0.8f * k) * R, Id); } else { Y = top; Vy = 0; }
    }
    /// <summary>Whoever falls back from a high leap throws up a wave that shoves the others in the water. Only where the match is worked out.</summary>
    void Shove(World w)
    {
        if (crash <= 0) return; float far = 3.5f * R, hard = MathF.Min(1.6f, crash); crash = 0;
        foreach (var o in w.Monsters)
        {
            if (o == this || !o.Alive || o.Depth < 0.3f * o.R || o.Air) continue; float dx = o.X - X, dz = o.Z - Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (d > far + o.R) continue;
            float k = 6 * R * hard * (1 - d / (far + o.R)) * MathF.Min(1, Mass / o.Mass) / Growth.Inertia(o.R); o.KnockX += dx / d * k; o.KnockZ += dz / d * k;
        }
    }
}
