using System;

namespace Deepmaw.Core;

/// <summary>How much stands round a place, as a picture of heights seen from above: for a shader that wants to know how much sky a point sees (shaders/look/sky_share.gdshaderinc). Knows only boxes and the height of the ground.
/// Two numbers for each square: metres of building over the ground (a box that covers half the square counts half), and the height of the ground. Blurred by the reader (mip levels).</summary>
public sealed class SkyShareMap
{
    public readonly int N; public readonly float X, Z, Side; readonly float[] over; readonly float[] ground; public readonly byte[] Halves;
    /// <summary>x, z: the middle; side: metres along one edge; n: squares along it.</summary>
    public SkyShareMap(int n, float x, float z, float side, Func<float, float, float> heightAt)
    {
        N = n; X = x; Z = z; Side = side; over = new float[n * n]; ground = new float[n * n]; Halves = new byte[n * n * 4]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) ground[j * n + i] = MathF.Max(0, heightAt(x + ((i + 0.5f) / n - 0.5f) * side, z + ((j + 0.5f) / n - 0.5f) * side));
    }
    public void Clear() => Array.Clear(over);
    public void Box(float x0, float z0, float x1, float z1, float high)
    {
        float k = N / Side, a = (x0 - X) * k + N * 0.5f, b = (x1 - X) * k + N * 0.5f, c = (z0 - Z) * k + N * 0.5f, d = (z1 - Z) * k + N * 0.5f; int i0 = Math.Max(0, (int)MathF.Floor(a)), i1 = Math.Min(N - 1, (int)MathF.Floor(b)), j0 = Math.Max(0, (int)MathF.Floor(c)), j1 = Math.Min(N - 1, (int)MathF.Floor(d));
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float w = (MathF.Min(b, i + 1) - MathF.Max(a, i)) * (MathF.Min(d, j + 1) - MathF.Max(c, j)); if (w > 0) over[j * N + i] += w * high; }
    }
    public float Over(int i, int j) => over[j * N + i];
    /// <summary>How much sky a place in the open sees, 0..1: the mean height of what stands within reach metres, over the head of whoever stands at y.</summary>
    public float Share(float x, float y, float z, float reach = 26)
    {
        float k = N / Side; int i = (int)MathF.Floor((x - X) * k + N * 0.5f), j = (int)MathF.Floor((z - Z) * k + N * 0.5f), r = Math.Max(1, (int)(reach * k)); if (i < r || j < r || i >= N - r || j >= N - r) return 1; float sum = 0; int n = 0; for (int b = j - r; b <= j + r; b++) for (int a = i - r; a <= i + r; a++) { sum += over[b * N + a]; n++; }
        return MathF.Exp(-MathF.Max(0, sum / n - MathF.Max(0, y - ground[j * N + i])) / reach);
    }
    /// <summary>Does a house stand between this place and the sun? 0 in the sun .. 1 in the shade: asked at five points of a body of radius r, so that it comes softly as the body walks into it.</summary>
    public float Shaded(float x, float y, float z, float r, float sx, float sy, float sz)
    {
        float flat = MathF.Sqrt(sx * sx + sz * sz), k = N / Side; if (sy <= 0.02f || flat < 0.05f) return 0; float dx = sx / flat, dz = sz / flat, rise = sy / flat; int hit = 0;
        for (int q = 0; q < 5; q++)
        {
            float px = x + (q == 1 ? r : q == 2 ? -r : 0), pz = z + (q == 3 ? r : q == 4 ? -r : 0); for (float s = 3; s < 260; s += 3)
            { int i = (int)MathF.Floor((px + dx * s - X) * k + N * 0.5f), j = (int)MathF.Floor((pz + dz * s - Z) * k + N * 0.5f); if (i < 0 || j < 0 || i >= N || j >= N) break; if (over[j * N + i] > 2 && ground[j * N + i] + over[j * N + i] > y + s * rise) { hit++; break; } }
        }
        return hit / 5f;
    }
    /// <summary>The same for something small, asked once and with longer steps: for hundreds of things in each picture.</summary>
    public bool Dark(float x, float y, float z, float sx, float sy, float sz)
    {
        float flat = MathF.Sqrt(sx * sx + sz * sz), k = N / Side; if (sy <= 0.02f || flat < 0.05f) return false; float dx = sx / flat * k, dz = sz / flat * k, rise = sy / flat, a = (x - X) * k + N * 0.5f, b = (z - Z) * k + N * 0.5f;
        for (float s = 4; s < 200; s += 5) { int i = (int)MathF.Floor(a + dx * s), j = (int)MathF.Floor(b + dz * s); if (i < 0 || j < 0 || i >= N || j >= N) return false; float o = over[j * N + i]; if (o > 2 && ground[j * N + i] + o > y + s * rise) return true; } return false;
    }
    /// <summary>Writes Halves: two numbers of 16 bits for each square, for the card.</summary>
    public void Pack() { for (int k = 0; k < over.Length; k++) { BitConverter.TryWriteBytes(Halves.AsSpan(k * 4), (Half)over[k]); BitConverter.TryWriteBytes(Halves.AsSpan(k * 4 + 2), (Half)ground[k]); } }
}
