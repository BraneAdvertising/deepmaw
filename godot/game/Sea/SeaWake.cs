using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Churned water behind every body that swims, drawn into a square picture round the hero: it bends with the path and fades where it was made. The picture is addressed in world places and wraps round, so nothing slides.</summary>
public sealed class SeaWake
{
    const int S = 256; readonly float[] f = new float[S * S]; readonly byte[] b = new byte[S * S]; readonly ImageTexture tex; readonly Image img; float side; int cx, cz; bool blank = true;
    public Texture2D Texture => tex; public Vector3 At => new(cx * Cell, cz * Cell, side); float Cell => side / S;
    public SeaWake() { img = Image.CreateFromData(S, S, false, Image.Format.R8, b); tex = ImageTexture.CreateFromImage(img); }
    static int W(int i) => i & (S - 1);
    /// <summary>Moves the square with the hero and lets the foam die away. Call before the bodies are drawn in.</summary>
    public void Begin(float x, float z, float r, float dt)
    {
        float want = 48 * MathF.Max(r, 0.4f); if (side == 0 || want > side * 1.6f || want < side * 0.6f) { side = want; Array.Clear(f); cx = Mathf.RoundToInt(x / Cell); cz = Mathf.RoundToInt(z / Cell); }
        int nx = Mathf.RoundToInt(x / Cell), nz = Mathf.RoundToInt(z / Cell);
        if (Math.Abs(nx - cx) >= S || Math.Abs(nz - cz) >= S) { Array.Clear(f); cx = nx; cz = nz; }
        while (cx != nx) { int g = Math.Sign(nx - cx), c = W(g > 0 ? cx + S / 2 : cx - S / 2 - 1); for (int j = 0; j < S; j++) f[j * S + c] = 0; cx += g; }
        while (cz != nz) { int g = Math.Sign(nz - cz), c = W(g > 0 ? cz + S / 2 : cz - S / 2 - 1); Array.Clear(f, c * S, S); cz += g; }
        float k = MathF.Exp(-dt / (3f + 2.2f * MathF.Sqrt(r))); blank = true; for (int i = 0; i < f.Length; i++) { f[i] *= k; if (f[i] > 0.02f) blank = false; }
    }
    public void Body(Monster m)
    {
        if (m.Air || m.Depth < 0.15f * m.R) return; float pace = Num.Smooth(0.03f, 0.45f, m.SpeedNow / MathF.Sqrt(9.81f * m.R)) * Num.Clamp01(m.Depth / m.R); if (pace < 0.02f) return;
        float x = m.X - MathF.Sin(m.Yaw) * 0.9f * m.R, z = m.Z - MathF.Cos(m.Yaw) * 0.9f * m.R, r = 0.62f * m.R; int n = (int)MathF.Ceiling(r / Cell), ix = Mathf.RoundToInt(x / Cell), iz = Mathf.RoundToInt(z / Cell);
        if (Math.Abs(ix - cx) > S / 2 - n - 2 || Math.Abs(iz - cz) > S / 2 - n - 2) return;
        for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++) { float dx = (ix + i) * Cell - x, dz = (iz + j) * Cell - z, d = MathF.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; int q = W(iz + j) * S + W(ix + i); f[q] = MathF.Max(f[q], 0.85f * pace * (1 - d * d)); blank = false; }
    }
    public void End(ShaderMaterial mat) { for (int i = 0; i < f.Length; i++) b[i] = (byte)(f[i] * 255); if (!blank || !done) { img.SetData(S, S, false, Image.Format.R8, b); tex.Update(img); done = blank; } mat.SetShaderParameter("wake_at", At); }
    bool done;
}
