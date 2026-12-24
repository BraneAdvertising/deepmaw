using System.Collections.Generic;

namespace Deepmaw.Core;

public enum UnitKind : byte { Tank, Launcher, Heli, Jet, Patrol }

/// <summary>One machine of the army. The fight (core/Ai) moves it; game/Fx/ArmyView draws it and adds what only the eye needs: recoil, rotors, a wreck that burns.</summary>
public struct Unit
{
    public UnitKind Kind;
    /// <summary>Alive, or a wreck that lies where it fell.</summary>
    public bool Alive, Wreck;
    /// <summary>The place on the ground (aircraft: their middle), yaw 0 = +Z, nose up and bank to the right in radians.</summary>
    public float X, Y, Z, Yaw, Pitch, Roll, PrevX, PrevY, PrevZ, PrevYaw;
    /// <summary>Where the turret or the launcher box points: yaw in the world, rise of the barrel in radians.</summary>
    public float AimYaw, AimRise;
    /// <summary>World.Time of its last shot.</summary>
    public float Fired;
}

/// <summary>A shell or a rocket on its way.</summary>
public struct Shell { public bool Rocket; public float X, Y, Z, Vx, Vy, Vz, PrevX, PrevY, PrevZ; }

/// <summary>The army of one match as plain data. A shot: put a Shell in the list, set the unit's Fired, emit EventKind.Shot at the muzzle; a hit emits EventKind.Boom.</summary>
public sealed class Army
{
    public readonly Unit[] Units = new Unit[96]; public int Count; public readonly List<Shell> Shells = new(64);
    public int Add(UnitKind k, float x, float y, float z, float yaw)
    {
        int i = 0; while (i < Count && (Units[i].Alive || Units[i].Wreck)) i++; if (i >= Units.Length) return -1; if (i == Count) Count++;
        Units[i] = new Unit { Kind = k, Alive = true, X = x, Y = y, Z = z, PrevX = x, PrevY = y, PrevZ = z, Yaw = yaw, PrevYaw = yaw, AimYaw = yaw, Fired = -99 }; return i;
    }

    // Hinges in the frame of the machine, nose +Z (web: MOUNT in js/model_army.js).
    public const float TurretY = 1.5f, TurretZ = -0.15f, GunY = 0.42f, GunZ = 1.35f, GunLength = 4.75f, BoxY = 1.95f, BoxZ = -2.3f, BoxLength = 4.7f;
    /// <summary>Where the shot leaves the barrel or the box of unit i on level ground (web: armyMuzzle in js/army.js).</summary>
    public (float X, float Y, float Z, float Dx, float Dy, float Dz) Muzzle(int i)
    {
        ref var u = ref Units[i]; float s = System.MathF.Sin(u.Yaw), c = System.MathF.Cos(u.Yaw), a = System.MathF.Sin(u.AimYaw), b = System.MathF.Cos(u.AimYaw), up = System.MathF.Sin(u.AimRise), flat = System.MathF.Cos(u.AimRise);
        float hz, hy, g, len; if (u.Kind == UnitKind.Tank) { hz = TurretZ; hy = TurretY + GunY; g = GunZ; len = GunLength; } else if (u.Kind == UnitKind.Launcher) { hz = BoxZ; hy = BoxY; g = 0; len = BoxLength; } else { hz = 0; hy = u.Kind == UnitKind.Patrol ? 1.6f : -0.4f; g = 0; len = 2.5f; }
        return (u.X + s * hz + a * (g + flat * len), u.Y + hy + up * len, u.Z + c * hz + b * (g + flat * len), a * flat, up, b * flat);
    }
}
