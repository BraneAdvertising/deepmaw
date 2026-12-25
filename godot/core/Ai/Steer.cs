using System;
namespace Deepmaw.Core.Ai;

/// <summary>Finds the way round a house for somebody who only knows where it wants to go. It feels a body length and a half ahead; if that is blocked it takes the nearest free direction and keeps to that side of the house
/// until the straight way is free again. Works with anything that is an obstacle, without a map. One per walker; no garbage.</summary>
public sealed class Steer
{
    /// <summary>From this size on the chest and the jaws clear the way for the body (City/Breaking.Bite): there is nothing to go round. A giant that dodged houses ran up and down in the town for minutes while the next island lay in sight.</summary>
    public const float Through = 12;
    static readonly float[] Turns = { 0.5f, 0.95f, 1.4f, 1.9f, 2.4f }; float side = 1, turned, until, held; int wait;
    /// <summary>Bends m.In.MoveX and MoveZ. Call after they were set, once a step.</summary>
    public void Bend(World w, Monster m)
    {
        if (w.Obstacles == null || m.Air) return; ref var c = ref m.In; float l = MathF.Sqrt(c.MoveX * c.MoveX + c.MoveZ * c.MoveZ); if (l < 0.1f) { turned = 0; return; } float want = MathF.Atan2(c.MoveX, c.MoveZ);
        if (--wait <= 0)
        {
            wait = 6; float go = m.SpeedNow > 0.2f * m.Speed && MathF.Abs(m.X - m.PrevX) + MathF.Abs(m.Z - m.PrevZ) < 0.15f * m.SpeedNow * World.Dt ? 1 : 0; held = go > 0 ? held + 6 * World.Dt : 0;
            if ((m.R >= Through && w.Breaking != null || Free(w, m, want)) && held < 0.4f) { if (w.Time > until) turned = 0; }
            else
            {
                if (turned == 0) { side = Room(w, m, want, 1) <= Room(w, m, want, -1) ? 1 : -1; } else if (held > 1.2f) { side = -side; held = 0; }
                float best = 0; foreach (float t in Turns) if (Free(w, m, want + side * t)) { best = t; break; } if (best == 0) { side = -side; foreach (float t in Turns) if (Free(w, m, want + side * t)) { best = t; break; } } turned = side * (best == 0 ? 2.6f : best); until = w.Time + 0.5f;
            }
        }
        if (turned == 0) return; c.MoveX = MathF.Sin(want + turned) * l; c.MoveZ = MathF.Cos(want + turned) * l; m.GuardYaw = float.NaN;
    }
    /// <summary>How far it has to turn on this side.</summary>
    static float Room(World w, Monster m, float want, float side) { foreach (float t in Turns) if (Free(w, m, want + side * t)) return t; return 9; }
    static bool Free(World w, Monster m, float yaw)
    {
        float s = MathF.Sin(yaw), c = MathF.Cos(yaw), y0 = m.Y + 0.35f * Growth.Small(m.R), y1 = m.Y + Growth.ModelHeight * m.R; for (int i = 1; i <= 3; i++) { float x = m.X + s * 0.6f * i * m.R, z = m.Z + c * 0.6f * i * m.R, nx = x, nz = z; w.Obstacles.Collide(ref nx, ref nz, 0.5f * m.R, y0, y1); if (MathF.Abs(nx - x) + MathF.Abs(nz - z) > 0.12f * m.R) return false; } return true;
    }
}
