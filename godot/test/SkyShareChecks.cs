using System;
using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>The map of what stands round a place (core/Tools/SkyShareMap.cs): volume kept, half covered squares count half, the way back from 16 bits.</summary>
public static class SkyShareChecks
{
    public static void Run()
    {
        var m = new SkyShareMap(64, 100, -50, 640, (x, z) => x > 100 ? 5 : -3); m.Box(100, -50, 125, -30, 40); double sum = 0; for (int j = 0; j < 64; j++) for (int i = 0; i < 64; i++) sum += m.Over(i, j) * 100;
        T.Check("sky map: a house of 25 x 20 x 40 m keeps its volume", Math.Abs(sum - 20000) < 1, $"{sum:F0} m3"); T.Check("sky map: a square half covered counts half", Math.Abs(m.Over(34, 32) - 20) < 0.01f && Math.Abs(m.Over(33, 33) - 40) < 0.01f, $"{m.Over(34, 32)} and {m.Over(33, 33)}");
        m.Pack(); int k = (32 * 64 + 40) * 4, s = (32 * 64 + 10) * 4; float up = (float)BitConverter.ToHalf(m.Halves, k + 2), sea = (float)BitConverter.ToHalf(m.Halves, s + 2); T.Check("sky map: ground in 16 bits, the bed of the sea counts as its surface", up == 5 && sea == 0, $"{up} and {sea}");
        var c = new SkyShareMap(128, 0, 0, 640, (x, z) => 0); for (int z = -200; z < 200; z += 40) { c.Box(-40, z, -12, z + 40, 40); c.Box(12, z, 40, z + 40, 40); } float street = c.Share(0, 2, 0), roof = c.Share(0, 45, 0), field = c.Share(250, 2, 0); T.Check("sky map: a street between houses of 40 m sees little sky, over the roofs and in the field all of it", street is > 0.2f and < 0.55f && roof > 0.99f && field > 0.99f, $"{street:F2}, {roof:F2}, {field:F2}");
        m.Box(-1e4f, -1e4f, 1e4f, 1e4f, 1); T.Check("sky map: a box larger than the map", Math.Abs(m.Over(0, 0) - 1) < 0.01f && Math.Abs(m.Over(63, 63) - 1) < 0.01f, ""); m.Clear(); T.Check("sky map: empty again", m.Over(33, 33) == 0, "");
    }
}
