using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>The ground plan of a far town: squares of 66 m, on whose borders the streets run, one road down to the beach, and a harbour there. All places are metres from the middle of the island.
/// The shader of the islands paints it (shaders/scale/isle.gdshader), the trees keep to the parks, and Streets is the same as a list for whoever walks or drives there.</summary>
public sealed class FarPlan
{
    public const float Pitch = 66, Road = 4, Walk = 6.4f; public const byte Empty = 0, Houses = 1, Park = 2, Square = 3;
    /// <summary>Cell (i, k) has its middle at i * Pitch - R0, k * Pitch - R0.</summary>
    public readonly int N; public readonly float R0; public readonly byte[] Cells;
    /// <summary>A piece of street from one crossing to the next, or the road to the beach. Half: metres from its middle line to the kerb.</summary>
    public readonly record struct Street(float X0, float Z0, float X1, float Z1, float Half);
    public readonly List<Street> Streets = new();
    /// <summary>The road to the beach and the paved ground of the harbour (middle, half sizes); Port false: no coast fits.</summary>
    public bool Port; public float RoadX0, RoadZ0, RoadX1, RoadZ1, YardX, YardZ, YardW, YardD; public readonly List<(string Kind, float X, float Z, int Turn, float Y)> Harbour = new();
    /// <summary>Ships that lie at the quays or before them: place, the way the bow points, length.</summary>
    public readonly List<(float X, float Z, float Yaw, float Length)> Moored = new();
    public byte At(int i, int k) => i < 0 || k < 0 || i >= N || k >= N ? Empty : Cells[k * N + i];
    public byte Of(float x, float z) => At((int)MathF.Floor((x + R0) / Pitch + 0.5f), (int)MathF.Floor((z + R0) / Pitch + 0.5f));

    /// <summary>height: of the ground at a place, metres from the middle.</summary>
    internal FarPlan(Isle o, Func<float, float, float> height)
    {
        R0 = o.R0; N = (int)(2 * R0 / Pitch) + 1; Cells = new byte[N * N]; float M(int i) => i * Pitch - R0;
        foreach (var b in o.Blocks) { int i = (int)MathF.Round((b.X - o.X + R0) / Pitch), k = (int)MathF.Round((b.Z - o.Z + R0) / Pitch); if (i >= 0 && k >= 0 && i < N && k < N) Cells[k * N + i] = Houses; }
        // gaps among the houses become parks and squares
        var add = new List<(int at, byte what)>(); for (int k = 0; k < N; k++) for (int i = 0; i < N; i++)
            {
                if (At(i, k) != Empty) continue; int by = (At(i - 1, k) == Houses ? 1 : 0) + (At(i + 1, k) == Houses ? 1 : 0) + (At(i, k - 1) == Houses ? 1 : 0) + (At(i, k + 1) == Houses ? 1 : 0); if (by < 2) continue; float x = M(i), z = M(k); bool ok = true;
                for (int c = 0; c < 5 && ok; c++) { float px = x + (c == 0 ? 0 : (c & 1) == 0 ? 30 : -30), pz = z + (c == 0 ? 0 : (c & 2) == 0 ? 30 : -30); ok = o.Inland(px, pz) > 34 && height(px, pz) < 17; } if (ok) add.Add((k * N + i, (i * 7 + k * 13) % 3 == 0 ? Square : Park));
            }
        foreach (var (at, what) in add) Cells[at] = what;
        for (int k = 0; k <= N; k++) for (int i = 0; i <= N; i++)
            {
                float x = M(i) - Pitch / 2, z = M(k) - Pitch / 2; if (Dry(x, z, x + Pitch, z) && (At(i, k) | At(i, k - 1)) != 0) Streets.Add(new(x, z, x + Pitch, z, Road)); if (Dry(x, z, x, z + Pitch) && (At(i, k) | At(i - 1, k)) != 0) Streets.Add(new(x, z, x, z + Pitch, Road));
            }
        bool Dry(float ax, float az, float bx, float bz) => o.Inland(ax, az) > 14 && o.Inland(bx, bz) > 14 && MathF.Abs(height(ax, az) - height(bx, bz)) < 16;
        Beach(o, height);
    }
    /// <summary>Looks along every street line for the place where the town comes nearest to a straight coast.</summary>
    void Beach(Isle o, Func<float, float, float> height)
    {
        float best = 90; for (int side = 0; side < 4; side++) for (int i = 1; i < N; i++)
            {
                bool ax = side < 2; int s = (side & 1) == 0 ? 1 : -1; float line = i * Pitch - R0 - Pitch / 2, last = float.MinValue; for (int k = 0; k < N; k++) { int c = s > 0 ? N - 1 - k : k; if ((ax ? At(c, i) | At(c, i - 1) : At(i, c) | At(i - 1, c)) != 0) { last = s * (c * Pitch - R0) + Pitch / 2; break; } }
                if (last < -1e9f) continue; float Shore(float t) { for (float q = last - 30; q < 1.5f * R0; q += 2) if (o.Inland(ax ? s * q : t, ax ? t : s * q) < 0) return q; return 1e9f; }
                float edge = Shore(line), low = edge, high = edge; for (int k = -3; k <= 3; k++) { float e = Shore(line + k * 15); low = MathF.Min(low, e); high = MathF.Max(high, e); } if (edge - last is < 26 or > 260 || high - low > 40) continue;
                float steep = 0; for (float q = last; q < edge - 8; q += 8) steep = MathF.Max(steep, MathF.Abs(height(ax ? s * q : line, ax ? line : s * q) - height(ax ? s * (q + 8) : line, ax ? line : s * (q + 8)))); if (steep > 3) continue; float bad = (high - low) * 1.5f + (edge - last) * 0.12f + steep * 4; if (bad >= best) continue; best = bad;
                Port = true; (float, float) P(float outward, float along) => ax ? (s * outward, line + along) : (line + along, s * outward); int turn = ax ? s > 0 ? 1 : 3 : s > 0 ? 0 : 2; Harbour.Clear(); float quay = (edge + low) / 2;
                (RoadX0, RoadZ0) = P(last - 2, 0); (RoadX1, RoadZ1) = P(quay - 2, 0); float deep = MathF.Min(34, MathF.Max(16, (quay - last) * 0.6f)); (YardX, YardZ) = P(quay - deep / 2, 0); (YardW, YardD) = ax ? (deep / 2, 46f) : (46f, deep / 2);
                for (int k = -1; k <= 1; k++) { var (x, z) = P(quay + 9, k * 30); Harbour.Add(("quay", x, z, turn, -5)); if (k == 1) { (x, z) = P(quay + 13, k * 30 - 8); Harbour.Add(("crane", x, z, turn, 2.7f)); } }
                Moored.Clear(); float along = ax ? 0 : MathF.PI / 2; void Ship(float outward, float at, float yaw, float length) { var (x, z) = P(quay + outward, at); if (o.Inland(x, z) < -14) Moored.Add((x, z, yaw, length)); }
                Ship(25.5f, -20, along, 52); Ship(24, 27, along + MathF.PI, 36); Ship(150, 70, along + 0.7f, 90);
                for (int k = -1; k <= 1; k += 2) if (deep > 20) { var (x, z) = P(quay - 14, k * 24); Harbour.Add(("boxes", x, z, turn, float.NaN)); }
            }
        if (Port) Streets.Add(new(RoadX0, RoadZ0, RoadX1, RoadZ1, 3.6f));
    }
}
