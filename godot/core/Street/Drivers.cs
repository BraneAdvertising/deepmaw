using System;

namespace Deepmaw.Core;

/// <summary>What drivers do when a monster stands before them (Crowd.Drive asks twenty times a second): more than half turn round in the road and race off, others leave the car where it is with its doors open and run.</summary>
public sealed partial class Crowd
{
    /// <summary>Left by its driver, doors open.</summary>
    public bool[] Left = Array.Empty<bool>(); float[] hurry = Array.Empty<float>(), lonely = Array.Empty<float>(), jam = Array.Empty<float>(), stand = Array.Empty<float>();
    /// <summary>Counted for the tests.</summary>
    public int TurnedRound { get; private set; } public int Abandoned { get; private set; }
    /// <summary>along: metres to the monster ahead, side: beside the lane. True: it has turned or been left.</summary>
    bool Startle(int i, Monster m, float along, float side, float d)
    {
        if (along < 3 || along > 22 + 7 * m.R || side > 8 + 3 * m.R || hurry[i] > 0) return false; bool calls = CarKind[i] is 7 or 8 or 9; float q = Dice(i, 90);
        if (!calls && q > 0.58f && along < 14 + 4 * m.R) { Left[i] = true; lonely[i] = 0; wish[i] = 0; Abandoned++; return true; }
        if (q <= 0.58f || calls) { bool ax = alongX[i]; float at = s[i]; if (!Road(ax, lane[i], at - d * (Half(CarKind[i]) + 9)) || !Gap(i, ax, at, d, Half(CarKind[i]))) return false; lane[i] = back; cd[i] = (sbyte)-cd[i]; hurry[i] = 9; TurnedRound++; return true; } return false;
    }
    sbyte[] turnWay = Array.Empty<sbyte>(), turnFrom = Array.Empty<sbyte>(); float[] turnAt = Array.Empty<float>();
    /// <summary>Cars that took another street at a crossing, for the tests.</summary>
    public int Corners { get; private set; } public byte[] Turns = Array.Empty<byte>(); /* each car's own count, so that the host tells its guests of a turn first of all */
    /// <summary>Before a crossing: with rubble on the road beyond it, or no room there for a good while, a driver looks into the cross street and takes it if it is free.</summary>
    void Elsewhere(World w, int i, bool ax, float at, float d, float mid, float wide, float half)
    {
        if (turnWay[i] != 0 || town.World?.Breaking is not { Mounds.Changes: > 0 } || (w.Tick / Think + i) % 10 != 0) return; bool shut = jam[i] > 8; for (float a = wide + 2; a <= 84 && !shut; a += 4) { float q = mid + d * a; shut = Rubble(ax ? q : lane[i], ax ? lane[i] : q) > 0.5f; } if (!shut) return;
        int first = Dice(i, 93 + (int)(w.Tick / 600 % 7)) < 0.5f ? -1 : 1; for (int k = 0; k < 2; k++)
        {
            int n = k == 0 ? first : -first; float ln = mid + (ax ? -n * (MathF.Abs(mid) < 1 ? 3 : 2.6f) : n * 2.6f), from = lane[i]; if (!Road(!ax, ln, from + n * 30)) continue; bool free = true;
            for (float a = 8; a <= 72 && free; a += 4) { float q = from + n * a; free = Rubble(ax ? ln : q, ax ? q : ln) <= 0.5f; } if (!free || Full(i, !ax, from, n, ln, 0, 2 * half + 16, 2)) continue; turnWay[i] = (sbyte)n; turnFrom[i] = (sbyte)d; turnAt[i] = ln; return;
        }
    }
    /// <summary>In the middle of the crossing it turns into the lane it has chosen. True: it has.</summary>
    bool Corner(int i)
    {
        if (cd[i] != turnFrom[i]) { turnWay[i] = 0; return false; } if ((turnAt[i] - s[i]) * cd[i] > 0.4f) return false; bool ax = alongX[i]; float was = s[i], half = Half(CarKind[i]); if (Full(i, !ax, laneNow[i], turnWay[i], turnAt[i], -half - 4, half + 3, 99)) { turnWay[i] = 0; return false; } /* somebody is there: straight on, and round before the heap */ s[i] = laneNow[i]; laneNow[i] = was; lane[i] = turnAt[i]; alongX[i] = !ax; cd[i] = turnWay[i]; turnWay[i] = 0; jam[i] = 0; Corners++; Turns[i]++; Put(i); return true;
    }
    /// <summary>A car without a driver rolls out and stands. When no monster has been within 160 m for half a minute somebody drives it away.</summary>
    void Leave(World w, int i, float dt)
    {
        float v = MathF.Max(0, Cv[i] - 9 * dt); if (Cv[i] > 0) { Cv[i] = v; s[i] += cd[i] * v * dt; Put(i); } else if (((w.Tick + i) & 31) == 0) { lonely[i] += 32 * dt; foreach (var m in w.Monsters) if (m.Alive && (m.X - Cx[i]) * (m.X - Cx[i]) + (m.Z - Cz[i]) * (m.Z - Cz[i]) < 160 * 160) { lonely[i] = 0; break; } if (lonely[i] > 30) Left[i] = false; }
    }
}
