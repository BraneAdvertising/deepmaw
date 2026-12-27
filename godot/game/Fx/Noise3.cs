using System; using System.Threading.Tasks; using Godot;
namespace Deepmaw;

/// <summary>One small block of noise that repeats on all sides, for everything that is marched (shaders/fx/cloud3.gdshaderinc): red round billows (three sizes of cells, turned inside out), green smooth hills. Made once while loading.</summary>
public static class Noise3
{
    const int S = 64; static ImageTexture3D made; public static ImageTexture3D Tex => made ??= Make();
    static float H(int x, int y, int z, int k) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + k * 1103515245); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; } }
    static int M(int a, int n) => ((a % n) + n) % n;
    static float Cells(float x, float y, float z, int n, int k)
    {
        x *= n; y *= n; z *= n; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), l = (int)MathF.Floor(z); float best = 9;
        for (int c = -1; c <= 1; c++) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int p = M(i + a, n), q = M(j + b, n), r = M(l + c, n); float dx = i + a + H(p, q, r, k) - x, dy = j + b + H(p, q, r, k + 1) - y, dz = l + c + H(p, q, r, k + 2) - z; best = MathF.Min(best, dx * dx + dy * dy + dz * dz); }
        return 1 - MathF.Min(1, MathF.Sqrt(best));
    }
    static float Hills(float x, float y, float z, int n, int k)
    {
        x *= n; y *= n; z *= n; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), l = (int)MathF.Floor(z); float u = x - i, v = y - j, w = z - l; u = u * u * u * (u * (6 * u - 15) + 10); v = v * v * v * (v * (6 * v - 15) + 10); w = w * w * w * (w * (6 * w - 15) + 10); float s = 0;
        for (int c = 0; c < 2; c++) for (int b = 0; b < 2; b++) for (int a = 0; a < 2; a++) s += H(M(i + a, n), M(j + b, n), M(l + c, n), k) * (a == 0 ? 1 - u : u) * (b == 0 ? 1 - v : v) * (c == 0 ? 1 - w : w); return s;
    }
    static ImageTexture3D Make()
    {
        var all = new byte[S][]; Parallel.For(0, S, z => { var d = new byte[S * S * 2]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float a = (x + 0.5f) / S, b = (y + 0.5f) / S, c = (z + 0.5f) / S, r = 0.62f * Cells(a, b, c, 5, 1) + 0.27f * Cells(a, b, c, 10, 11) + 0.11f * Cells(a, b, c, 20, 23), g = 0.55f * Hills(a, b, c, 4, 31) + 0.30f * Hills(a, b, c, 8, 37) + 0.15f * Hills(a, b, c, 16, 41); int o = 2 * (y * S + x); d[o] = (byte)(255 * Math.Clamp((r - 0.22f) / 0.56f, 0, 1)); d[o + 1] = (byte)(255 * Math.Clamp((g - 0.5f) * 1.7f + 0.5f, 0, 1)); } all[z] = d; });
        var l = new Godot.Collections.Array<Image>(); foreach (var d in all) l.Add(Image.CreateFromData(S, S, false, Image.Format.Rg8, d)); var t = new ImageTexture3D(); t.Create(Image.Format.Rg8, S, S, S, false, l); GC.KeepAlive(l); return t;
    }
}
