using System;

namespace Deepmaw.Core;

/// <summary>A building made of rooms, about 3 m a side, once something has begun to break it (web: js/building.js cells). Whole buildings need none of this: the plan alone draws them.
/// A room is there or it is gone; what the picture shows is worked out from that alone, so every computer in a match sees the same ruin.</summary>
public sealed class House
{
    public const float Room = 3;
    public readonly int Id, Nx, Ny, Nz, Whole; public readonly float X0, Y0, Z0, Cx, Cy, Cz;
    public readonly byte[] Cells;
    /// <summary>Soot per room, 0..255; it stays with rooms that are gone, so the edge of a burnt hole is the blackest place.</summary>
    public readonly byte[] Soot;
    /// <summary>When the ray burnt a room away (seconds of match time), 0 for never: its edges glow and cool.</summary>
    public readonly float[] Burnt;
    public int Count { get; private set; }
    /// <summary>Grows with every change: a picture that carries an older number is out of date.</summary>
    public int Version { get; private set; }
    /// <summary>How far a floor may reach out past the last wall under it, in rooms: 3 for brick and wood, 4 for concrete and steel.</summary>
    public readonly int Span;

    public House(int id, float x, float y, float z, float width, float depth, float height, int span = 4)
    {
        Id = id; Nx = Math.Max(1, (int)MathF.Round(width / Room)); Nz = Math.Max(1, (int)MathF.Round(depth / Room)); Ny = Math.Max(1, (int)MathF.Round(height / Room));
        Cx = width / Nx; Cy = height / Ny; Cz = depth / Nz; X0 = x - width / 2; Y0 = y; Z0 = z - depth / 2; Span = span;
        Whole = Count = Nx * Ny * Nz; Cells = new byte[Whole]; Array.Fill(Cells, (byte)1); Soot = new byte[Whole]; Burnt = new float[Whole];
    }
    House shadow;
    /// <summary>A still picture of the rooms as they are now, for a worker thread; the same object is used again each time.</summary>
    public House Still() { shadow ??= new House(this); Array.Copy(Cells, shadow.Cells, Whole); shadow.Count = Count; shadow.Version = Version; return shadow; }
    House(House h) { Id = h.Id; Nx = h.Nx; Ny = h.Ny; Nz = h.Nz; Whole = h.Whole; X0 = h.X0; Y0 = h.Y0; Z0 = h.Z0; Cx = h.Cx; Cy = h.Cy; Cz = h.Cz; Span = h.Span; Cells = new byte[Whole]; }
    public int Layer => Nx * Nz;
    public int At(int x, int y, int z) => (y * Nz + z) * Nx + x;
    public bool Has(int x, int y, int z) => (uint)x < (uint)Nx && (uint)y < (uint)Ny && (uint)z < (uint)Nz && Cells[At(x, y, z)] != 0;
    public bool Solid(float x, float y, float z) => Has((int)MathF.Floor((x - X0) / Cx), (int)MathF.Floor((y - Y0) / Cy), (int)MathF.Floor((z - Z0) / Cz));
    public (float X, float Y, float Z) Middle(int k) { int y = k / Layer, r = k - y * Layer; return (X0 + (r % Nx + 0.5f) * Cx, Y0 + (y + 0.5f) * Cy, Z0 + (r / Nx + 0.5f) * Cz); }
    public bool Take(int k) { if (Cells[k] == 0) return false; Cells[k] = 0; Count--; Version++; return true; }

    /// <summary>A number 0..1 that belongs to this room of this house for good.</summary>
    public float Hash(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647 + Id * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }

    /// <summary>Takes every room whose middle lies within r of the line a-b (a point when both are the same); the edge is uneven by about half a room, or a bite would be a clean ball. Writes the rooms into gone, ascending, and returns how many.</summary>
    public int Carve(float ax, float ay, float az, float bx, float by, float bz, float r, Span<int> gone, float heat = 0, float now = 0)
    {
        float dx = bx - ax, dy = by - ay, dz = bz - az, l2 = dx * dx + dy * dy + dz * dz, il = l2 > 1e-6f ? 1 / l2 : 0, q = r + 0.8f; int n = 0;
        int i0 = Math.Max(0, (int)MathF.Floor((MathF.Min(ax, bx) - q - X0) / Cx)), i1 = Math.Min(Nx - 1, (int)MathF.Floor((MathF.Max(ax, bx) + q - X0) / Cx));
        int j0 = Math.Max(0, (int)MathF.Floor((MathF.Min(ay, by) - q - Y0) / Cy)), j1 = Math.Min(Ny - 1, (int)MathF.Floor((MathF.Max(ay, by) + q - Y0) / Cy));
        int k0 = Math.Max(0, (int)MathF.Floor((MathF.Min(az, bz) - q - Z0) / Cz)), k1 = Math.Min(Nz - 1, (int)MathF.Floor((MathF.Max(az, bz) + q - Z0) / Cz));
        for (int j = j0; j <= j1; j++) for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++)
                {
                    int c = At(i, j, k); if (Cells[c] == 0) continue; var (px, py, pz) = Middle(c); px -= ax; py -= ay; pz -= az;
                    float t = Num.Clamp01((px * dx + py * dy + pz * dz) * il); px -= dx * t; py -= dy * t; pz -= dz * t;
                    float e = r + (Hash(i, j, k) - 0.5f) * 1.6f; if (px * px + py * py + pz * pz > e * e) continue;
                    if (n == gone.Length) return n; Take(c); gone[n++] = c; if (heat > 0) Burn(i, j, k, heat, now);
                }
        return n;
    }
    void Burn(int x, int y, int z, float heat, float now)
    {
        byte v = (byte)(255 * MathF.Min(1, heat)); int k = At(x, y, z); Soot[k] = Math.Max(Soot[k], v); if (heat > 0.6f) Burnt[k] = now;
        for (int d = 0; d < 6; d++) { int a = x + (d == 0 ? 1 : d == 1 ? -1 : 0), b = y + (d == 2 ? 1 : d == 3 ? -1 : 0), c = z + (d == 4 ? 1 : d == 5 ? -1 : 0); if (Has(a, b, c)) { int q = At(a, b, c); Soot[q] = Math.Max(Soot[q], v); } }
    }
}
