using System;

namespace Deepmaw.Core.Modes;

/// <summary>What hides a crouching person: the feet of the walls close by, as the monsters' eyes reckon it (Survival.Sees, Prey.Sight look at houses, and with a maker at made things; parked cars, trees and people hide nobody). It says nothing of where a monster is.</summary>
public static class Shelter
{
    /// <summary>How near a wall has to be, how thick a house has to stand behind it (a line of sight is tried every three metres or so: thinner ruins do not hide for certain), and how many ways round are looked at.</summary>
    public const float Reach = 3.5f, Thick = 3.6f; public const int Ways = 64; const float Low = 0.9f, High = 2.2f;
    /// <summary>One piece of a wall's foot. Far: metres from the person; Reach or more: nothing that way. Sure: 0 to 1, less towards the corner of a house, where the way through it is short.</summary>
    public struct Foot { public float X, Z, Far, Sure; public readonly bool There => Far < Reach; }
    /// <summary>Looks round the person; feet has room for Ways, one for each direction. made: solid things that hide however thin they are, or null.</summary>
    public static int Look(Func<float, float, float, bool> solid, Func<float, float, float, bool> made, float x, float y, float z, Foot[] feet)
    {
        int n = 0; for (int i = 0; i < Ways; i++)
        {
            float a = i * Num.Tau / Ways, s = MathF.Sin(a), c = MathF.Cos(a), was = 0, d = 0; ref var f = ref feet[i]; f = new Foot { Far = 1e9f }; bool At(float r, float h) => solid(x + s * r, y + h, z + c * r);
            while (d < Reach && !At(d += 0.25f, Low)) was = d; if (d >= Reach || was == 0 && At(0, Low)) continue; for (int k = 0; k < 5; k++) { float m = (was + d) / 2; if (At(m, Low)) d = m; else was = m; }
            float deep = 0; if (At(d + 0.05f, High)) for (float r = 0.4f; r < Thick + 2 && At(d + r, Low) && At(d + r, High); r += 0.2f) deep = r; bool hides = deep >= Thick; f.Sure = Num.Clamp01((deep - Thick) / 1.6f); if (!hides && made != null) hides = made(x + s * (d + 0.02f), y + Low, z + c * (d + 0.02f)) && (f.Sure = 1) > 0; if (!hides) continue;
            f.X = x + s * d; f.Z = z + c * d; f.Far = d; n++;
        }
        return n;
    }
}
