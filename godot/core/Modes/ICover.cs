using System;

namespace Deepmaw.Core.Modes;

/// <summary>What the modes ask of the city: does something solid stand between two points, and is a spot free. The city lane's buildings implement it.</summary>
public interface ICover
{
    bool Blocks(float ax, float ay, float az, float bx, float by, float bz);
    bool Solid(float x, float y, float z);
    /// <summary>The house nearest to a point: its middle and half width. False when there is none within reach.</summary>
    bool House(float x, float z, float reach, out float hx, out float hz, out float half);
}

/// <summary>STAND-IN: one square house in the middle of every block of Scatter's street grid, 9 to 30 m high.</summary>
public sealed class BlockTown : ICover
{
    public const float Block = Scatter.Block, Half = 21; readonly Island island;
    public BlockTown(Island i) { island = i; }
    static float Mid(float v) => (MathF.Floor(v / Block) + 0.5f) * Block;
    /// <summary>Roof height above the sea, or -1 where the block is empty.</summary>
    public float Roof(float x, float z)
    {
        float mx = Mid(x), mz = Mid(z); if (island.Inland(mx, mz) < 60) return -1; uint h = (uint)((int)(mx * 7.3f) * 73856093) ^ (uint)((int)(mz * 5.1f) * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return h % 7 == 0 ? -1 : island.HeightAt(mx, mz) + 9 + h % 22;
    }
    public bool Solid(float x, float y, float z) => MathF.Abs(x - Mid(x)) < Half && MathF.Abs(z - Mid(z)) < Half && y < Roof(x, z);
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz)
    {
        float dx = bx - ax, dy = by - ay, dz = bz - az, l = MathF.Sqrt(dx * dx + dz * dz); int n = Math.Max(1, (int)(l / 3));
        for (int i = 1; i < n; i++) { float u = i / (float)n; if (Solid(ax + dx * u, ay + dy * u, az + dz * u)) return true; }
        return false;
    }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half)
    {
        hx = hz = 0; half = Half; float best = reach; bool ok = false;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float mx = Mid(x + i * Block), mz = Mid(z + j * Block), d = MathF.Sqrt((mx - x) * (mx - x) + (mz - z) * (mz - z)); if (d < best && Roof(mx, mz) > 0) { best = d; hx = mx; hz = mz; ok = true; } }
        return ok;
    }
}
