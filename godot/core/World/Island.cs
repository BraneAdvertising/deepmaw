using System;
using System.Threading.Tasks;

namespace Deepmaw.Core;

/// <summary>The shape of the first island: a coast that is not round, a flat city plate 4 m above the sea, hills along the rim, one harbour valley (web: js/world.js coastR, rawHeight).</summary>
public sealed class Island
{
    public const float Sea = 0, Plate = 4;
    public readonly uint Seed;
    /// <summary>The islands around this one (core/Scale/Isles.cs); null: open sea without end.</summary>
    public Isles Beyond;
    public readonly float R0, Half, Cell; public readonly int N;
    public readonly float HarbourAngle;
    public readonly float[] H;
    readonly Noise noise; readonly float ph1, ph2; readonly float[] coast = new float[8193];

    public Island(uint seed, float r0, float cell = 4)
    {
        Seed = seed; R0 = r0; Cell = cell; Half = MathF.Ceiling(r0 * 1.75f / cell) * cell; N = (int)(2 * Half / cell) + 1;
        noise = new Noise(seed); var r = new Rng(seed + 77); ph1 = r.Range(0, Num.Tau); ph2 = r.Range(0, Num.Tau); HarbourAngle = r.Range(0, Num.Tau);
        for (int i = 0; i < coast.Length; i++) coast[i] = CoastRaw(i * Num.Tau / (coast.Length - 1));
        {   /* the trench: a third of the way round from the town's beach, on the side away from the harbour */
            float a = MathF.PI / 4, b = 3 * MathF.PI / 4; TrenchAngle = MathF.Abs(Num.AngDiff(HarbourAngle, a)) > MathF.Abs(Num.AngDiff(HarbourAngle, b)) ? a : b; float d = CoastAt(TrenchAngle) + 330; TrenchX = MathF.Cos(TrenchAngle) * d; TrenchZ = MathF.Sin(TrenchAngle) * d; }
        H = new float[N * N];
        Parallel.For(0, N, j => { for (int i = 0; i < N; i++) H[j * N + i] = Raw(-Half + i * Cell, -Half + j * Cell); });
    }
    float CoastRaw(float th) => R0 * (1 + 0.27f * noise.Fbm(MathF.Cos(th) * 1.25f + 3.1f, MathF.Sin(th) * 1.25f + 7.7f, 3) + 0.09f * MathF.Sin(3 * th + ph1) + 0.05f * MathF.Sin(5 * th + ph2));

    /// <summary>Distance from the middle to the waterline in this direction (atan2(z, x)).</summary>
    public float CoastAt(float th)
    {
        float f = (th / Num.Tau % 1 + 1) % 1 * (coast.Length - 1); int i = Math.Min((int)f, coast.Length - 2);
        return Num.Lerp(coast[i], coast[i + 1], f - i);
    }
    /// <summary>Metres to the waterline: positive on land, negative at sea.</summary>
    public float Inland(float x, float z) => Beyond is { HomeThere: false } ? -1e5f : CoastAt(MathF.Atan2(z, x)) - MathF.Sqrt(x * x + z * z);
    /// <summary>The ground as it would be without the trench.</summary>
    public float Shelf(float x, float z) { float h = HeightAt(x, z); if (h >= 0 || Beyond is { HomeThere: false } || MathF.Abs(x) >= Half || MathF.Abs(z) >= Half) return h; return MathF.Max(h, -SeaDepth(MathF.Max(0, -Inland(x, z)))); }
    /// <summary>1 inside the harbour valley, 0 outside.</summary>
    public float Harbour(float th) => 1 - Num.Smooth(0.14f, 0.3f, MathF.Abs(Num.AngDiff(HarbourAngle, th)));

    /// <summary>A beach that goes in gently, then the shelf, then the drop (web: seaDepth).</summary>
    public static float SeaDepth(float off) => off < 60 ? 0.045f * off + 0.0009f * off * off : 5.94f + 60 * Num.Smooth(60, 420, off) + 0.05f * (off - 60);

    /// <summary>A trench before the coast, where the giants of the deep can come within reach of the beach (core/Combat/Hunters needs 200 to 300 m of water for them; the shelf round it has 60). Its middle, and the direction of it from the middle of the island.</summary>
    public readonly float TrenchAngle, TrenchX, TrenchZ; public const float TrenchDeep = 400, TrenchLong = 340, TrenchWide = 195;
    /// <summary>How much deeper than the shelf the bed lies here.</summary>
    public float Trench(float x, float z, float off)
    {
        float dx = x - TrenchX, dz = z - TrenchZ; if (dx * dx + dz * dz > 1.7f * TrenchLong * TrenchLong || off < 60) return 0; float c = MathF.Cos(TrenchAngle), s = MathF.Sin(TrenchAngle), u = (dx * c + dz * s) / TrenchWide, t = (dz * c - dx * s) / TrenchLong; u += 0.22f * MathF.Sin(2.6f * t + ph1) * (1 - t * t);   /* it winds a little */
        float e = MathF.Sqrt(u * u + t * t) * (1 + 0.22f * noise.Fbm(x * 0.008f + 60, z * 0.008f - 30, 4)); if (e >= 1) return 0; float wall = Num.Smooth(1, 0.32f, e), step = 0.035f * MathF.Sin(wall * 25) * wall * (1 - wall) * 4;   /* ledges in the wall */
        return TrenchDeep * MathF.Max(0, wall + step + 0.05f * wall * noise.Fbm(x * 0.03f, z * 0.03f, 2)) * Num.Smooth(60, 130, off) * Num.Smooth(20, 110, Half - MathF.Max(MathF.Abs(x), MathF.Abs(z)));
    }

    float Raw(float x, float z)
    {
        float d = MathF.Sqrt(x * x + z * z), th = MathF.Atan2(z, x), cr = CoastAt(th), u = cr - d;
        if (u < 0) return -SeaDepth(-u) - Trench(x, z, -u);
        float t = d / cr, hw = Harbour(th), ramp = 90 - 74 * hw;
        float h = Plate * Num.Smooth(0, ramp, u);
        if (u < 90) h += 0.15f * noise.Fbm(x * 0.05f, z * 0.05f, 2) * Num.Smooth(0, 30, u);
        float hm = Num.Smooth(0.62f, 0.92f, t) * Num.Smooth(70, 190, u) * (1 - hw);
        if (hm > 0)
        {
            float ridge = MathF.Abs(noise.Fbm(x * 0.0045f + 40, z * 0.0045f + 40, 4));
            float hill = (0.25f + 1.5f * (0.5f + 0.5f * noise.Fbm(x * 0.006f + 10, z * 0.006f - 20, 3))) * 22;
            h += hm * (hill + ridge * 18 + noise.Fbm(x * 0.04f, z * 0.04f, 3) * 3);
        }
        return h;
    }
    float[] raw;
    /// <summary>The land as it was before anybody built on it; a town begins with this.</summary>
    public void Wild() { if (raw != null) Array.Copy(raw, H, H.Length); }
    /// <summary>Builders level a piece of land (middle, size): flat inside, running into the slope within so many metres. Places that keep says true of stay as they are.</summary>
    public void Level(float x, float z, float w, float d, float to, float run, Func<float, float, bool> keep)
    {
        raw ??= (float[])H.Clone(); int I(float v) => Math.Clamp((int)MathF.Round((v + Half) / Cell), 0, N - 1);
        for (int k = I(z - d / 2 - run); k <= I(z + d / 2 + run); k++) for (int i = I(x - w / 2 - run); i <= I(x + w / 2 + run); i++)
            {
                float px = -Half + i * Cell, pz = -Half + k * Cell, ex = MathF.Max(0, MathF.Abs(px - x) - w / 2 - 0.99f * Cell), ez = MathF.Max(0, MathF.Abs(pz - z) - d / 2 - 0.99f * Cell), far = MathF.Sqrt(ex * ex + ez * ez); if (far >= run || far > 0 && keep(px, pz)) continue; ref float h = ref H[k * N + i]; h = Num.Lerp(to, h, Num.Smooth(0, run, far));
            }
    }
    /// <summary>The height here before anybody built (at the nearest point of the grid).</summary>
    public float Before(float x, float z) { int I(float v) => Math.Clamp((int)MathF.Round((v + Half) / Cell), 0, N - 1); return (raw ?? H)[I(z) * N + I(x)]; }
    /// <summary>Builders grade a strip of land between places that are already level: wherever free says so the ground becomes the smoothest skin between what lies round it, so a step of two metres is spread over the whole strip.</summary>
    public void Grade(Func<float, float, bool> free, int rounds)
    {
        raw ??= (float[])H.Clone(); var at = new System.Collections.Generic.List<int>(); for (int k = 1; k < N - 1; k++) for (int i = 1; i < N - 1; i++) if (free(-Half + i * Cell, -Half + k * Cell)) at.Add(k * N + i);
        var next = new float[at.Count]; for (int n = 0; n < rounds; n++) { for (int j = 0; j < next.Length; j++) { int o = at[j]; next[j] = 0.2f * (H[o] + H[o - 1] + H[o + 1] + H[o - N] + H[o + N]); } for (int j = 0; j < next.Length; j++) H[at[j]] = next[j]; }
    }
    public float HeightAt(float x, float z)
    {
        float fx = (x + Half) / Cell, fz = (z + Half) / Cell;
        if (Beyond != null && (!(fx >= 0 && fz >= 0 && fx < N - 1 && fz < N - 1) || !Beyond.HomeThere)) return Beyond.HeightAt(x, z);
        if (!(fx >= 0 && fz >= 0 && fx < N - 1 && fz < N - 1)) return -SeaDepth(MathF.Max(0, MathF.Sqrt(x * x + z * z) - R0));
        int i = (int)fx, j = (int)fz, k = j * N + i; fx -= i; fz -= j;
        return Num.Lerp(Num.Lerp(H[k], H[k + 1], fx), Num.Lerp(H[k + N], H[k + N + 1], fx), fz);
    }
}
