using System;

namespace Deepmaw.Core;

/// <summary>What drivers do when a monster stands before them (Crowd.Drive asks twenty times a second): more than half turn round in the road and race off, others leave the car where it is with its doors open and run.</summary>
public sealed partial class Crowd
{
    /// <summary>Left by its driver, doors open.</summary>
    public bool[] Left = Array.Empty<bool>(); float[] hurry = Array.Empty<float>(), lonely = Array.Empty<float>();
    /// <summary>Counted for the tests.</summary>
    public int TurnedRound { get; private set; } public int Abandoned { get; private set; }
    /// <summary>Into the lane on the other side, the other way.</summary>
    void About(int i) { bool ax = alongX[i]; cd[i] = (sbyte)-cd[i]; float c = ax ? MathF.Round(lane[i] / Town.PitchZ) * Town.PitchZ : StreetX(lane[i]); lane[i] = 2 * c - lane[i]; }
    /// <summary>along: metres to the monster ahead, side: beside the lane. True: it has turned or been left.</summary>
    bool Startle(int i, Monster m, float along, float side, float d)
    {
        if (along < 3 || along > 22 + 7 * m.R || side > 8 + 3 * m.R || hurry[i] > 0) return false; bool calls = CarKind[i] is 7 or 8 or 9; float q = Dice(i, 90);
        if (!calls && q > 0.58f && along < 14 + 4 * m.R) { Left[i] = true; lonely[i] = 0; wish[i] = 0; Abandoned++; return true; }
        if (q <= 0.58f || calls) { bool ax = alongX[i]; float at = s[i]; if (!Road(ax, lane[i], at - d * (Half(CarKind[i]) + 9))) return false; About(i); hurry[i] = 9; TurnedRound++; return true; } return false;
    }
    /// <summary>A car without a driver rolls out and stands. When no monster has been within 160 m for half a minute somebody drives it away.</summary>
    void Leave(World w, int i, float dt)
    {
        float v = MathF.Max(0, Cv[i] - 9 * dt); if (Cv[i] > 0) { Cv[i] = v; s[i] += cd[i] * v * dt; Put(i); } else if (((w.Tick + i) & 31) == 0) { lonely[i] += 32 * dt; foreach (var m in w.Monsters) if (m.Alive && (m.X - Cx[i]) * (m.X - Cx[i]) + (m.Z - Cz[i]) * (m.Z - Cz[i]) < 160 * 160) { lonely[i] = 0; break; } if (lonely[i] > 30) Left[i] = false; }
    }
}
