using System; using System.Collections.Generic; using System.Threading.Tasks;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>Two charts of the shallows round the islands of the first two seas, for shaders/look/banks.gdshaderinc: each island stands on a bank, and a low ridge runs from each to its nearest larger neighbour, so that a scatter of islands reads as groups and chains. Made once while the game loads; only a picture.</summary>
public static class Banks
{
    const int N1 = 1024, N2 = 1024;
    public static void Make(Isles isles)
    {
        var one = Task.Run(() => Chart(isles, 1, N1, 48e3f)); var two = Task.Run(() => Chart(isles, 2, N2, 1e6f)); Task.WaitAll(one, two);
        Set("look_bank1", one.Result, N1); Set("look_bank2", two.Result, N2); RenderingServer.GlobalShaderParameterSet(Names.Of("look_bank"), 1f);
    }
    static ImageTexture t1, t2;   // the engine keeps only the number of a picture
    static void Set(string name, byte[] b, int n) { var t = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.R8, b)); if (name == "look_bank1") t1 = t; else t2 = t; RenderingServer.GlobalShaderParameterSet(Names.Of(name), t); }
    public static byte[] Chart(Isles isles, int sea, int n, float half)
    {
        var all = new List<(float x, float z, float s)>(); foreach (var o in isles.All) if (Sea(o.Unit) == sea) all.Add((o.X, o.Z, 1.15f * o.R0)); foreach (var q in isles.Islets) if (Sea(q.Unit) == sea) all.Add((q.X, q.Z, q.Size));
        var f = new float[n * n]; float cell = 2 * half / n; var to = new int[all.Count];
        void Spot(float x, float z, float r, float much)
        {
            r = MathF.Max(r, 1.5f * cell); int i0 = Math.Max(0, (int)((x - r + half) / cell)), i1 = Math.Min(n - 1, (int)((x + r + half) / cell) + 1), j0 = Math.Max(0, (int)((z - r + half) / cell)), j1 = Math.Min(n - 1, (int)((z + r + half) / cell) + 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float dx = (i + 0.5f) * cell - half - x, dz = (j + 0.5f) * cell - half - z, k = 1 - (dx * dx + dz * dz) / (r * r); if (k > 0) f[j * n + i] = MathF.Max(f[j * n + i], much * k) + 0.18f * much * k * k; }
        }
        Parallel.For(0, all.Count, i => { to[i] = -1; float best = 1e30f; var a = all[i]; for (int k = 0; k < all.Count; k++) { var b = all[k]; if (b.s <= a.s) continue; float dx = b.x - a.x, dz = b.z - a.z, d = MathF.Sqrt(dx * dx + dz * dz) - b.s - a.s; if (d < best && d < 5 * a.s + 1.2f * b.s) { best = d; to[i] = k; } } });
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i]; float big = Num.Smooth(0.8f, 3.2f, a.s / (sea == 1 ? 85 : 85 * 21)); Spot(a.x, a.z, 2.5f * a.s, 0.16f + 0.72f * big); /* a crumb alone has none; many together do */ if (to[i] < 0) continue; var b = all[to[i]]; float dx = b.x - a.x, dz = b.z - a.z, d = MathF.Sqrt(dx * dx + dz * dz), bow = (i % 2 == 0 ? 1 : -1) * 0.16f, r = MathF.Max(0.9f * a.s, 2 * cell); int m = (int)(d / (0.5f * r)) + 1;
            for (int k = 1; k < m; k++) { float t = (float)k / m, off = 4 * t * (1 - t) * bow; Spot(a.x + dx * t - dz * off, a.z + dz * t + dx * off, r, 0.26f + 0.18f * big); }   // in a slight arc
        }
        var o8 = new byte[n * n]; for (int i = 0; i < o8.Length; i++) o8[i] = (byte)(255 * Num.Clamp01(f[i])); return o8;
    }
    static int Sea(float unit) => unit < 1.5f ? 1 : unit < 100 ? 2 : 3;
}
