using System;

namespace Deepmaw.Core;

/// <summary>A building made of rooms, about 3 m a side, once something has begun to break it (web: js/building.js cells). Whole buildings need none of this: the plan alone draws them.
/// A room is there or it is gone; what the picture shows is worked out from that alone, so every computer in a match sees the same ruin.</summary>
public sealed class House
{
    public const float Room = 3;
    public readonly int Id, Nx, Ny, Nz, Whole; public readonly float X0, Y0, Z0, Cx, Cy, Cz;
    /// <summary>Where the walls and floors run, in metres from the west, lower, north corner: Nx + 1, Ny + 1, Nz + 1 lines. They follow the setbacks of the building's shape.</summary>
    public readonly float[] Xs, Ys, Zs;
    /// <summary>1 where a room has ever been: a house of steps or wings does not fill its box.</summary>
    public readonly byte[] Was;
    public readonly int Shape = -1;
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
        Whole = Count = Nx * Ny * Nz; Cells = new byte[Whole]; Array.Fill(Cells, (byte)1); Was = (byte[])Cells.Clone(); Soot = new byte[Whole]; Burnt = new float[Whole]; Xs = Even(Nx, width); Ys = Even(Ny, height); Zs = Even(Nz, depth);
    }
    static float[] Even(int n, float l) { var a = new float[n + 1]; for (int i = 0; i <= n; i++) a[i] = l * i / n; return a; }
    /// <summary>Lines through the given places, with fields of about one room between them.</summary>
    static float[] Lines(float room, params float[] at) { var l = new System.Collections.Generic.List<float> { at[0] }; for (int i = 1; i < at.Length; i++) { int n = Math.Max(1, (int)MathF.Round((at[i] - at[i - 1]) / room)); for (int k = 1; k <= n; k++) l.Add(at[i - 1] + (at[i] - at[i - 1]) * k / n); } return l.ToArray(); }

    /// <summary>A house of the town as rooms. The shapes are those of game/City/TownShapes.cs.</summary>
    public House(int id, in Building b)
    {
        Id = id; Shape = b.Shape; float w = b.W, d = b.D, h = b.H; const float s = 3.5f; Span = b.Skin >= 10 ? 3 : 4;
        if (Kind.Of(b.Shape) is { } own) { float kx = w / own.W, kz = d / own.D, ky = h / own.H; Xs = Lines(Room, Array.ConvertAll(own.Lines(0), v => v * kx)); Ys = Lines(s, Array.ConvertAll(own.Lines(1), v => v * ky)); Zs = Lines(Room, Array.ConvertAll(own.Lines(2), v => v * kz)); }
        else (Xs, Ys, Zs) = b.Shape switch
        {
            1 => (Lines(Room, 0, 0.12f * w, 0.25f * w, 0.75f * w, 0.88f * w, w), Lines(s, 0, 0.42f * h, 0.8f * h, h), Lines(Room, 0, 0.12f * d, 0.25f * d, 0.75f * d, 0.88f * d, d)),
            2 => (Lines(Room, 0, 0.55f * w, w), Lines(s, 0, 4.4f, 0.72f * h, h), Lines(Room, 0, 0.52f * d, d)),
            3 => (Lines(Room, 0, w), Lines(s, 0, h - 2.6f), Lines(Room, 0, d)),
            4 => (Lines(Room, 0, 0.14f * w, 0.2f * w, 0.8f * w, 0.86f * w, w), Lines(s, 0, 0.94f * h, h), Lines(Room, 0, 0.14f * d, 0.2f * d, 0.8f * d, 0.86f * d, d)),
            _ => (Lines(Room, 0, w), Lines(s, 0, h), Lines(Room, 0, d)),
        };
        Nx = Xs.Length - 1; Ny = Ys.Length - 1; Nz = Zs.Length - 1; Cx = w / Nx; Cy = Ys[Ny] / Ny; Cz = d / Nz; X0 = b.X - w / 2; Y0 = b.Y; Z0 = b.Z - d / 2; int n = Nx * Ny * Nz; Cells = new byte[n]; Soot = new byte[n]; Burnt = new float[n];
        for (int y = 0, k = 0; y < Ny; y++) for (int z = 0; z < Nz; z++) for (int x = 0; x < Nx; x++, k++) if (Within((Xs[x] + Xs[x + 1]) / (2 * w) - 0.5f, (Ys[y] + Ys[y + 1]) / 2, (Zs[z] + Zs[z + 1]) / (2 * d) - 0.5f)) { Cells[k] = 1; Whole++; }
        Count = Whole; Was = (byte[])Cells.Clone(); bool Within(float x, float y, float z) => Kind.Of(Shape) is { } k ? k.Inside(x * k.W, y / h * k.H, z * k.D) : Inside(Shape, x, y, z, h);
    }
    internal static bool Inside(int shape, float x, float y, float z, float h)
    {
        float ax = MathF.Abs(x), az = MathF.Abs(z), v = y / h; return shape switch { 1 => MathF.Max(ax, az) < (v < 0.42f ? 0.5f : v < 0.8f ? 0.38f : 0.25f), 2 => x < 0.05f || y < 4.4f || z < 0.02f && v < 0.72f, 4 => v < 0.94f ? az < 0.36f || ax < 0.36f : MathF.Max(ax, az) < 0.3f, _ => true };
    }
    static int Field(float[] l, float v) { int n = l.Length - 1; if (v < 0) return -1; int i = Math.Min(n - 1, (int)(v / l[n] * n)); while (i > 0 && v < l[i]) i--; while (i < n && v >= l[i + 1]) if (++i == n) return n; return i; }
    House shadow;
    /// <summary>A still picture of the rooms as they are now, for a worker thread; the same object is used again each time.</summary>
    public House Still() { shadow ??= new House(this); Array.Copy(Cells, shadow.Cells, Cells.Length); shadow.Count = Count; shadow.Version = Version; shadow.Blow = Blow; return shadow; }
    House(House h) { Id = h.Id; Nx = h.Nx; Ny = h.Ny; Nz = h.Nz; Whole = h.Whole; Shape = h.Shape; Xs = h.Xs; Ys = h.Ys; Zs = h.Zs; Was = h.Was; X0 = h.X0; Y0 = h.Y0; Z0 = h.Z0; Cx = h.Cx; Cy = h.Cy; Cz = h.Cz; Span = h.Span; Cells = new byte[h.Cells.Length]; }
    public int Layer => Nx * Nz;
    public int At(int x, int y, int z) => (y * Nz + z) * Nx + x;
    public bool Has(int x, int y, int z) => (uint)x < (uint)Nx && (uint)y < (uint)Ny && (uint)z < (uint)Nz && Cells[At(x, y, z)] != 0;
    /// <summary>Between what still stands of its walls: in a room, under a rest of the roof, or with walls left on three sides at that height. For the eye of the camera, which must not stand there though the rooms are open.</summary>
    public bool Within(float x, float y, float z)
    {
        int i = Field(Xs, x - X0), j = Field(Ys, y - Y0), k = Field(Zs, z - Z0); if ((uint)i >= (uint)Nx || (uint)j >= (uint)Ny || (uint)k >= (uint)Nz) return false; for (int q = j; q < Ny; q++) if (Cells[At(i, q, k)] != 0) return true;
        int sides = 0; for (int q = i + 1; q < Nx; q++) if (Cells[At(q, j, k)] != 0) { sides++; break; } for (int q = i - 1; q >= 0; q--) if (Cells[At(q, j, k)] != 0) { sides++; break; } for (int q = k + 1; q < Nz; q++) if (Cells[At(i, j, q)] != 0) { sides++; break; } for (int q = k - 1; q >= 0; q--) if (Cells[At(i, j, q)] != 0) { sides++; break; } return sides > 2;
    }
    public bool Solid(float x, float y, float z) => Has(Field(Xs, x - X0), Field(Ys, y - Y0), Field(Zs, z - Z0));
    /// <summary>The number of the room at this place, or -1.</summary>
    public int RoomAt(float x, float y, float z) { int i = Field(Xs, x - X0), j = Field(Ys, y - Y0), k = Field(Zs, z - Z0); return (uint)i < (uint)Nx && (uint)j < (uint)Ny && (uint)k < (uint)Nz ? At(i, j, k) : -1; }
    public (float X, float Y, float Z) Middle(int k) { int y = k / Layer, r = k - y * Layer; int i = r % Nx, j = r / Nx; return (X0 + (Xs[i] + Xs[i + 1]) / 2, Y0 + (Ys[y] + Ys[y + 1]) / 2, Z0 + (Zs[j] + Zs[j + 1]) / 2); }
    /// <summary>Where the last hit came from; what falls free falls away from it.</summary>
    public float HitX, HitZ;
    /// <summary>Where it was struck first: the side it is pushed from (Breaking.Start, towers).</summary>
    public float PushX = float.NaN, PushZ; public void From(float x, float z) { HitX = x; HitZ = z; if (float.IsNaN(PushX)) { PushX = x; PushZ = z; } }
    /// <summary>Something large ran into it: a storey that has lost some of its rooms gives way round the hole (Statics.Weak), once for each such blow. It follows from the rooms that went in one blow, so an online guest knows it by itself.</summary>
    /* a house of up to three storeys and 150 rooms: who takes four rooms out of it in one step is a giant to it */ public bool Low => Ny <= 3 && Whole <= 150;
    /* taller than one and a half times its longer side, and seven storeys or more: struck at the foot it goes over as a whole (Breaking.Start) */ public bool Tower => Ny >= 7 && Ys[Ny] > 1.5f * MathF.Max(Xs[Nx], Zs[Nz]);
    /* a falling tower has struck it (Breaking.Second) */ public bool Toppled;
    public bool Hard => Blow > 0; /* the rooms of the largest such blow */ public int Blow; public void Calm() => Blow = 0; public void Shaken(int rooms) { if (rooms >= 14 || rooms >= 5 && rooms > 0.15f * Whole || Low && rooms >= 4 && rooms > 0.04f * Whole) Blow = Math.Max(Blow, rooms); }
    /// <summary>Online: the rooms as the host has them.</summary>
    public void Become(int k, bool there) { if (Cells[k] != 0 == there) return; Cells[k] = (byte)(there ? 1 : 0); Count += there ? 1 : -1; Version++; }
    public bool Take(int k) { if (Cells[k] == 0) return false; Cells[k] = 0; Count--; Version++; return true; }

    /// <summary>A number 0..1 that belongs to this room of this house for good.</summary>
    public float Hash(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647 + Id * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }

    /// <summary>With touch: every room the capsule touches, no more and no less. Without: takes every room whose middle lies within r of the line a-b (a point when both are the same); the edge is uneven by about half a room, or a bite would be a clean ball. Writes the rooms into gone, ascending, and returns how many.</summary>
    public int Carve(float ax, float ay, float az, float bx, float by, float bz, float r, Span<int> gone, float heat = 0, float now = 0, bool touch = false)
    {
        float dx = bx - ax, dy = by - ay, dz = bz - az, l2 = dx * dx + dy * dy + dz * dz, il = l2 > 1e-6f ? 1 / l2 : 0, q = r + (touch ? 0 : 0.8f); int n = 0;
        int i0 = Math.Max(0, Field(Xs, MathF.Min(ax, bx) - q - X0)), i1 = Math.Min(Nx - 1, Field(Xs, MathF.Max(ax, bx) + q - X0));
        int j0 = Math.Max(0, Field(Ys, MathF.Min(ay, by) - q - Y0)), j1 = Math.Min(Ny - 1, Field(Ys, MathF.Max(ay, by) + q - Y0));
        int k0 = Math.Max(0, Field(Zs, MathF.Min(az, bz) - q - Z0)), k1 = Math.Min(Nz - 1, Field(Zs, MathF.Max(az, bz) + q - Z0));
        for (int j = j0; j <= j1; j++) for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++)
                {
                    int c = At(i, j, k); if (Cells[c] == 0) continue; if (touch) { if (!Touches(i, j, k, ax, ay, az, dx, dy, dz, r)) continue; if (n == gone.Length) return n; Take(c); gone[n++] = c; continue; } var (px, py, pz) = Middle(c); px -= ax; py -= ay; pz -= az;
                    float t = Num.Clamp01((px * dx + py * dy + pz * dz) * il); px -= dx * t; py -= dy * t; pz -= dz * t;
                    float e = r + (Hash(i, j, k) - 0.5f) * 1.6f; if (px * px + py * py + pz * pz > e * e) continue;
                    if (n == gone.Length) return n; Take(c); gone[n++] = c; if (heat > 0) Burn(i, j, k, heat, now);
                }
        return n;
    }
    /// <summary>Is any point of this room's box nearer than r to the line from a along d? (The square of the distance is a bowl along the line: its lowest place is found by halving.)</summary>
    bool Touches(int i, int j, int k, float ax, float ay, float az, float dx, float dy, float dz, float r)
    {
        ax -= X0; ay -= Y0; az -= Z0; float x0 = Xs[i], x1 = Xs[i + 1], y0 = Ys[j], y1 = Ys[j + 1], z0 = Zs[k], z1 = Zs[k + 1], r2 = r * r, lo = 0, hi = 1, t = 0.5f;
        for (int n = 0; n < 9; n++) { float px = ax + dx * t, py = ay + dy * t, pz = az + dz * t, ex = px - Math.Clamp(px, x0, x1), ey = py - Math.Clamp(py, y0, y1), ez = pz - Math.Clamp(pz, z0, z1); if (ex * ex + ey * ey + ez * ez < r2) return true; float slope = ex * dx + ey * dy + ez * dz; if (slope > 0) hi = t; else if (slope < 0) lo = t; else return false; t = (lo + hi) / 2; }
        return false;
    }
    /// <summary>Pushes a round body out of the rooms that still stand between y0 and y1. True when it moved.</summary>
    public bool Collide(ref float x, ref float z, float radius, float y0, float y1, float step = 0)
    {
        y0 += step;   // what is no higher than a step for this body (Town.FloorAt lets it climb 0.3 of its size) is no wall: a torn quay half a metre above the feet held a monster for minutes
        int j0 = Math.Max(0, Field(Ys, y0 - Y0)), j1 = Math.Min(Ny - 1, Field(Ys, y1 - Y0)); if (y0 > Y0 + Ys[Ny] - 0.3f) return false; bool moved = false;
        for (int pass = 0; pass < 3; pass++)
        {
            int i0 = Math.Max(0, Field(Xs, x - radius - X0)), i1 = Math.Min(Nx - 1, Field(Xs, x + radius - X0)), k0 = Math.Max(0, Field(Zs, z - radius - Z0)), k1 = Math.Min(Nz - 1, Field(Zs, z + radius - Z0)); float deep = 0, mx = 0, mz = 0;
            for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++)
                {
                    bool on = false; for (int j = j0; j <= j1 && !on; j++) on = Cells[At(i, j, k)] != 0; if (!on) continue; float ax = X0 + Xs[i], bx = X0 + Xs[i + 1], az = Z0 + Zs[k], bz = Z0 + Zs[k + 1], ex = x - Math.Clamp(x, ax, bx), ez = z - Math.Clamp(z, az, bz), l = MathF.Sqrt(ex * ex + ez * ez); if (l >= radius) continue;
                    if (l > 1e-4f) { if (radius - l > deep) { deep = radius - l; mx = ex / l * deep; mz = ez / l * deep; } }
                    else { float w = x - ax < bx - x ? ax - x - radius : bx - x + radius, d = z - az < bz - z ? az - z - radius : bz - z + radius; if (MathF.Abs(w) < MathF.Abs(d)) d = 0; else w = 0; float q = MathF.Abs(w + d); if (q > deep) { deep = q; mx = w; mz = d; } }
                }
            if (deep <= 0) break; x += mx; z += mz; moved = true;
        }
        return moved;
    }
    /// <summary>Top of the highest standing room at or below y here, or NaN.</summary>
    public float FloorAt(float x, float z, float y) { int i = Field(Xs, x - X0), k = Field(Zs, z - Z0); if (i < 0 || k < 0 || i >= Nx || k >= Nz) return float.NaN; for (int j = Ny - 1; j >= 0; j--) if (Cells[At(i, j, k)] != 0 && Y0 + Ys[j + 1] <= y + 0.3f) return Y0 + Ys[j + 1]; return float.NaN; }
    void Burn(int x, int y, int z, float heat, float now)
    {
        byte v = (byte)(255 * MathF.Min(1, heat)); int k = At(x, y, z); Soot[k] = Math.Max(Soot[k], v); if (heat > 0.6f) Burnt[k] = now;
        for (int d = 0; d < 6; d++) { int a = x + (d == 0 ? 1 : d == 1 ? -1 : 0), b = y + (d == 2 ? 1 : d == 3 ? -1 : 0), c = z + (d == 4 ? 1 : d == 5 ? -1 : 0); if (Has(a, b, c)) { int q = At(a, b, c); Soot[q] = Math.Max(Soot[q], v); } }
    }
}
