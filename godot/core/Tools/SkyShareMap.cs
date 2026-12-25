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
    /// <summary>Writes Halves: two numbers of 16 bits for each square, for the card.</summary>
    public void Pack() { for (int k = 0; k < over.Length; k++) { BitConverter.TryWriteBytes(Halves.AsSpan(k * 4), (Half)over[k]); BitConverter.TryWriteBytes(Halves.AsSpan(k * 4 + 2), (Half)ground[k]); } }
}
