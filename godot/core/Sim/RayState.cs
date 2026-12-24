namespace Deepmaw.Core;

/// <summary>What the heat ray meets at its end.</summary>
public enum RayHit : byte { None, Ground, Wall, Body, Sea }

/// <summary>
/// The heat ray of one monster as it stands in this step. Written by the fight (core/Combat) every step while the monster breathes, On = false otherwise; read by game/Fx, which draws the light,
/// the fire at its end, the burnt trail and the steam. The drawn radius follows from R and Level (Radius), so that rules and picture agree (web: beamR and THICK in js/moves.js).
/// </summary>
public struct RayState
{
    public bool On; public int Level; public RayHit Hit;
    /// <summary>The mouth, the direction (length 1), the way to the end in metres, and the way out of the surface it stands on.</summary>
    public float X, Y, Z, Dx, Dy, Dz, Length, Nx, Ny, Nz;
    /// <summary>Drawn radius in metres at levels 1 to 3: the third nearly fills the open mouth.</summary>
    public static float Radius(float r, int level) => 0.25f * r * (level >= 3 ? 2.4f : level == 2 ? 1.6f : 1);
}
