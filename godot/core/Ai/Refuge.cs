using System;

namespace Deepmaw.Core.Ai;

/// <summary>A hurt rival that knows the game runs into the sea and dives, if deep water is near; under water nobody on land sees it. The others just run away from their foe. One per rival; no garbage.
/// Hiding behind houses while running was tried and left out: with somebody as fast 60 m behind it was out of sight for a tenth of the time and lost its lead on the way round.</summary>
public sealed class Refuge
{
    /// <summary>From this Skill.Aggression on (Hard, Brutal) it thinks of the sea.</summary>
    public const float Knows = 0.65f;
    float x, z, look; bool found;
    /// <summary>Out of its foe's sight now.</summary>
    public bool Covered { get; private set; }
    /// <summary>False: no deep water near, run as ever. Otherwise the feet and the dive are set.</summary>
    public bool Go(World w, Monster m, Monster foe, float dt)
    {
        if ((look -= dt) <= 0) { look = 0.5f; found = Water(w, m, foe); Covered = m.Unseen(foe); }
        if (!found) return false; float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); m.In.Run = true; m.In.Down = m.Depth > 1.27f * m.R; if (d < 0.6f * m.R) { m.In.MoveX = m.In.MoveZ = 0; return true; } m.In.MoveX = dx / d; m.In.MoveZ = dz / d; return true;
    }
    public void Forget() { found = Covered = false; look = 0; }
    /// <summary>Straight out to where it can dive, if that is not into the arms of the foe.</summary>
    bool Water(World w, Monster m, Monster foe)
    {
        if (w.Island.Inland(m.X, m.Z) > 7 * m.R + 40) return false; float r = MathF.Sqrt(m.X * m.X + m.Z * m.Z) + 1e-3f, ux = m.X / r, uz = m.Z / r, bx = foe.X - m.X, bz = foe.Z - m.Z; if (ux * bx + uz * bz > 0.35f * MathF.Sqrt(bx * bx + bz * bz) && m.Depth < 1.27f * m.R) return false;
        for (int k = 0; k <= 10; k++) { float o = k * (1.5f * m.R + 8), tx = m.X + ux * o, tz = m.Z + uz * o; if (w.Island.HeightAt(tx, tz) > -2.9f * m.R) continue; x = tx + ux * 3 * m.R; z = tz + uz * 3 * m.R; return true; } return false;
    }
}
