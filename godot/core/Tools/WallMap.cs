using System;

namespace Deepmaw.Core;

/// <summary>How far each place of the town is from the next house wall, seen from above, up to Reach metres: a picture of one byte for each square. The ground reads from it how dark it is at the foot of a wall (shaders/look/contact.gdshaderinc). A distance and not a shade: read softly between
/// two squares it stays exact along a straight wall, however coarse the picture is.</summary>
public sealed class WallMap
{
    public const float Reach = 6; public readonly int N; public readonly float X, Z, Side; public readonly byte[] Far;
    /// <summary>x, z: the middle; side: metres along one edge; n: squares along it.</summary>
    public WallMap(int n, float x, float z, float side) { N = n; X = x; Z = z; Side = side; Far = new byte[n * n]; Clear(); }
    public void Clear() => Array.Fill(Far, (byte)255);
    /// <summary>A house of this outline. soft: 0 a whole wall .. 1 nothing left of it (a low ruin darkens the ground less).</summary>
    public void Box(float x0, float z0, float x1, float z1, float soft = 0)
    {
        float m = Side / N, ox = X - 0.5f * Side + 0.5f * m, oz = Z - 0.5f * Side + 0.5f * m; int i0 = Math.Max(0, (int)MathF.Ceiling((x0 - Reach - ox) / m)), i1 = Math.Min(N - 1, (int)MathF.Floor((x1 + Reach - ox) / m)), j0 = Math.Max(0, (int)MathF.Ceiling((z0 - Reach - oz) / m)), j1 = Math.Min(N - 1, (int)MathF.Floor((z1 + Reach - oz) / m));
        for (int j = j0; j <= j1; j++)
        {
            float z = oz + j * m, dz = MathF.Max(0, MathF.Max(z0 - z, z - z1)); for (int i = i0; i <= i1; i++)
            { float x = ox + i * m, dx = MathF.Max(0, MathF.Max(x0 - x, x - x1)), d = MathF.Sqrt(dx * dx + dz * dz) / Reach; if (d >= 1) continue; byte b = (byte)(255 * (soft + (1 - soft) * d)); ref byte o = ref Far[j * N + i]; if (b < o) o = b; }
        }
    }
    /// <summary>Metres to the next wall, Reach if it is farther.</summary>
    public float At(float x, float z) { int i = (int)MathF.Floor(((x - X) / Side + 0.5f) * N), j = (int)MathF.Floor(((z - Z) / Side + 0.5f) * N); return i < 0 || j < 0 || i >= N || j >= N ? Reach : Far[j * N + i] / 255f * Reach; }
}
