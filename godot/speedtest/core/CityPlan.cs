// The plan of the test city: streets, blocks, 6000 buildings, trees. Plain C#, no engine types. Metres; x east, z south, the coast runs along x at z = 0, the city lies north of it (z < 0).
using System;
using System.Collections.Generic;

namespace SpeedTest.Core;

/// <summary>A small, fast random source with a seed, so that every run builds the same city.</summary>
public struct Rng
{
    ulong _s;
    public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; }
    public uint Next() { _s ^= _s << 13; _s ^= _s >> 7; _s ^= _s << 17; return (uint)(_s >> 32); }
    public float F() => Next() * (1f / 4294967296f);
    public float R(float a, float b) => a + (b - a) * F();
    public int I(int n) => (int)(Next() % (uint)n);
}

public struct Building { public float X, Z, W, D, H; public int Shape, Skin; public float Seed; }
public struct Tree { public float X, Z, Size, Turn; }

public sealed class CityPlan
{
    public const float BlockW = 88, BlockD = 56, Street = 16, PitchX = BlockW + Street, PitchZ = BlockD + Street, HalfBoulevard = 22, FirstZ = -96, Walk = 3.2f;
    public const int Cols = 24, Rows = 29, HalfCols = Cols / 2, Count = 6000;
    public readonly List<Building> Buildings = new(Count);
    public readonly List<Tree> Trees = new();
    public readonly bool[] Park = new bool[Cols * Rows];

    /// <summary>West edge of a column of blocks. Columns 0..11 lie west of the boulevard, 12..23 east of it.</summary>
    public static float ColX(int c) => c < HalfCols ? -HalfBoulevard - BlockW - (HalfCols - 1 - c) * PitchX : HalfBoulevard + (c - HalfCols) * PitchX;
    /// <summary>North edge of a row; row 0 is the one at the sea front.</summary>
    public static float RowZ(int r) => FirstZ - BlockD - r * PitchZ;

    public CityPlan(ulong seed = 7)
    {
        var g = new Rng(seed);
        for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) Park[r * Cols + c] = g.F() < 0.05f && r > 0 && c != HalfCols && c != HalfCols - 1;
        // blocks nearest to the middle first, so that the count ends at the edge of the town
        var order = new List<int>(); for (int i = 0; i < Rows * Cols; i++) order.Add(i);
        order.Sort((a, b) => Far(a).CompareTo(Far(b)));
        foreach (int i in order) { if (Park[i]) Green(ref g, i); else if (Buildings.Count < Count) Block(ref g, i); }
        for (float z = FirstZ - 6; z > RowZ(Rows - 1); z -= 13) foreach (float x in new[] { -HalfBoulevard + 5.5f, HalfBoulevard - 5.5f }) { float m = ((FirstZ - z) % PitchZ + PitchZ) % PitchZ; if (m < BlockD - 1) Trees.Add(new Tree { X = x, Z = z, Size = g.R(0.85f, 1.2f), Turn = g.R(0, 6.28f) }); }
        for (int k = 0; k < 170; k++) Trees.Add(new Tree { X = g.R(-1250, 1250), Z = g.R(-84, -70), Size = g.R(0.7f, 1.15f), Turn = g.R(0, 6.28f) });
    }
    static float Far(int i) { int c = i % Cols, r = i / Cols; float x = ColX(c) + BlockW / 2, z = RowZ(r) + BlockD / 2 + 850; return x * x + z * z * 1.2f; }

    void Green(ref Rng g, int i)
    {
        float x = ColX(i % Cols), z = RowZ(i / Cols);
        for (int k = 0; k < 34; k++) Trees.Add(new Tree { X = x + g.R(5, BlockW - 5), Z = z + g.R(5, BlockD - 5), Size = g.R(0.8f, 1.5f), Turn = g.R(0, 6.28f) });
    }
    void Block(ref Rng g, int i)
    {
        float x0 = ColX(i % Cols) + Walk, z0 = RowZ(i / Cols) + Walk, w = BlockW - 2 * Walk, d = BlockD - 2 * Walk, cx = x0 + w / 2, cz = z0 + d / 2;
        float a = MathF.Sqrt(cx * cx * 1.25f + (cz + 760) * (cz + 760)), town = MathF.Exp(-(a * a) / (400 * 400)), mid = MathF.Exp(-(a * a) / (950 * 950));
        // two rows of lots, their backs together; big lots near the middle, narrow ones outside
        for (int side = 0; side < 2; side++)
        {
            float x = x0; while (x < x0 + w - 4 && Buildings.Count < Count)
            {
                float lot = town > 0.45f ? g.R(15, 27) : g.R(11, 19); if (x0 + w - x - lot < 9) lot = x0 + w - x; float dep = d / 2 * (town > 0.45f ? g.R(0.86f, 1) : g.R(0.62f, 0.95f)), u = g.F();
                float h = 6.5f + 9 * g.F() * (0.5f + mid) + mid * 26 * u * u + town * (24 + 150 * MathF.Pow(g.F(), 2.2f)); int floors = Math.Max(2, (int)(h / 3.5f)); h = floors * 3.5f + 0.7f;
                int shape = h > 60 ? (g.F() < 0.45f ? 1 : g.F() < 0.5f ? 4 : 0) : h > 26 ? (g.F() < 0.6f ? 0 : g.F() < 0.6f ? 2 : 1) : h < 12 && mid < 0.62f ? 3 : g.F() < 0.8f ? 0 : 2;
                int skin = shape == 3 ? 10 + g.I(6) : h > 34 ? g.I(10) : g.F() < 0.3f ? g.I(3) : 10 + g.I(6);
                float gap = shape == 3 ? 1.2f : g.F() < 0.8f ? 0.02f : 0.9f;
                Buildings.Add(new Building { X = x + lot / 2, Z = side == 0 ? z0 + d - dep / 2 : z0 + dep / 2, W = lot - gap, D = dep, H = h, Shape = shape, Skin = skin, Seed = g.F() }); x += lot;
            }
        }
    }
    /// <summary>Height of the ground: flat in the town, down the beach into the sea, hills around.</summary>
    public static float Ground(float x, float z)
    {
        if (z > -62) { float t = (z + 62) / 112f; return -5.6f * Smooth(MathF.Min(1, t)) - MathF.Max(0, z - 50) * 0.05f; }
        float dx = MathF.Max(0, MathF.Abs(x) - 1330), dz = MathF.Max(0, -z - 2260), e = MathF.Sqrt(dx * dx + dz * dz); if (e <= 0) return 0;
        float shore = Smooth(Math.Clamp((-z - 62) / 500f, 0, 1)), h = Hills(x, z);
        return Smooth(MathF.Min(1, e / 1500)) * (70 + 330 * h) * shore;
    }
    static float Smooth(float t) => t * t * (3 - 2 * t);
    static float Hills(float x, float z)
    {
        float s = 0, a = 0.5f, f = 1 / 900f; for (int o = 0; o < 5; o++) { s += a * Noise(x * f + o * 17.3f, z * f - o * 9.1f); a *= 0.48f; f *= 2.1f; } return s;
    }
    static float Noise(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float u = Smooth(x - xi), v = Smooth(y - yi);
        static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        float a = H(xi, yi), b = H(xi + 1, yi), c = H(xi, yi + 1), d = H(xi + 1, yi + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
}
