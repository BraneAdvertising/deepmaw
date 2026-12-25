using System;
namespace Deepmaw.Core.Combat;

/// <summary>Where the heat ray begins and where it has to point, so that it ends under the middle of the picture (web: js/aim.js playerAim). Rules, picture, net and pilots all ask here.</summary>
public static class RayAim
{
    /// <summary>How far neck and chest follow, up and down.</summary>
    public const float Up = 1.4f, Down = -1.15f;
    /// <summary>It reaches this many times its full strength's length, ever weaker (Brawl.Ray).</summary>
    public const float Far = 4;
    // the joint about which the mouth swings, ahead of the body's middle and up, and the way from there to the mouth, in radii: fitted to the picture (`godot/test -- mouth`)
    static readonly float[] Ahead = { -0.25f, 0.37f, 0.70f, -0.62f }, High = { 1.62f, 1.78f, 1.63f, 1.60f }, Long = { 1.15f, 0.65f, 0.73f, 1.19f };
    public static void Mouth(Species sp, float mx, float my, float mz, float r, float body, float yaw, float pitch, out float x, out float y, out float z)
    {
        int i = (int)sp & 3; float h = Long[i] * MathF.Cos(pitch) * r, q = Ahead[i] * r; x = mx + MathF.Sin(body) * q + MathF.Sin(yaw) * h; y = my + (High[i] + Long[i] * MathF.Sin(pitch)) * r; z = mz + MathF.Cos(body) * q + MathF.Cos(yaw) * h;
    }
    public static void Mouth(Monster m, float yaw, float pitch, out float x, out float y, out float z) => Mouth(m.Species, m.X, m.Y, m.Z, m.R, m.Yaw, yaw, pitch, out x, out y, out z);
    /// <summary>The pitch that leads from the mouth through a point so far from the body's middle, straight ahead: the mouth lies on the line from the joint.</summary>
    public static float Pitch(Monster m, float away, float y) { int i = (int)m.Species & 3; return Math.Clamp(MathF.Atan2(y - m.Y - High[i] * m.R, MathF.Max(0.05f * m.R, away - Ahead[i] * m.R)), Down, Up); }
    /// <summary>What lies under the middle of the picture, and the aim of the mouth that ends there. A flyer close to the middle draws the aim to itself, softly: the nearer, the more.</summary>
    public static void At(World w, Brawl b, Monster m, float ex, float ey, float ez, float yaw, float up, out float aimYaw, out float aimPitch)
    {
        float cp = MathF.Cos(up), dx = MathF.Sin(yaw) * cp, dy = MathF.Sin(up), dz = MathF.Cos(yaw) * cp, r = m.R; Mouth(m, yaw, Math.Clamp(up, Down, Up), out float x, out float y, out float z);
        float t0 = MathF.Max(0, (x - ex) * dx + (y - ey) * dy + (z - ez) * dz + 0.6f * r), far = Far * Tuning.RayLength(r, Math.Clamp(m.Powers.Level(Power.Ray), 1, 3)), t = t0 + b.Sight(m, ex + dx * t0, ey + dy * t0, ez + dz * t0, dx, dy, dz, far);
        Turn(m, yaw, ex + dx * t, ey + dy * t, ez + dz * t, out aimYaw, out aimPitch); if (w?.Troops is not { } a) return; float best = 0, vx = 0, vy = 0, vz = 0;
        foreach (var v in a.Units)
        {
            if (!v.Live || !v.Flies || v.Falling >= 0) continue; float size = Army.SizeOf(v.Kind), qx = v.X - ex, qy = v.Y + 0.4f * size - ey, qz = v.Z - ez, along = qx * dx + qy * dy + qz * dz; if (along < 0.3f * r || along > t0 + far || along > t + 2 * size) continue;
            float off = MathF.Sqrt(MathF.Max(0, qx * qx + qy * qy + qz * qz - along * along)) / along, on = 0.7f * size / along, k = 1 - Num.Smooth(on, on + 0.09f, off); if (k > best) { best = k; vx = v.X; vy = v.Y + 0.4f * size; vz = v.Z; }
        }
        if (best <= 0) return; Turn(m, yaw, vx, vy, vz, out float y2, out float p2); aimYaw += Num.AngDiff(aimYaw, y2) * best; aimPitch += (p2 - aimPitch) * best;
    }
    static void Turn(Monster m, float yaw, float x, float y, float z, out float aimYaw, out float aimPitch)
    {
        float q = Ahead[(int)m.Species & 3] * m.R, dx = x - m.X - MathF.Sin(m.Yaw) * q, dz = z - m.Z - MathF.Cos(m.Yaw) * q, d = MathF.Sqrt(dx * dx + dz * dz); aimYaw = yaw + Num.AngDiff(yaw, MathF.Atan2(dx, dz)) * Num.Smooth(0.3f * m.R, 1.3f * m.R, d) /* right above or below it there is no direction: it keeps that of the eye */; aimPitch = Pitch(m, d + q, y);
    }
}
