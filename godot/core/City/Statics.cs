using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What is left of a house has to carry itself (web: js/stress.js, Building.findUnsupported). Two questions: which rooms hang free, and which still touch the rest but cannot hold.
/// The answers depend on the rooms alone, no random numbers. Every thread has its own scratch memory, so houses can be judged side by side.</summary>
public static class Statics
{
    const byte Far = 250; const float Hung = 0.4f, Gives = 0.13f; const int Round = 3, Crushed = 4;
    [ThreadStatic] static byte[] dist; [ThreadStatic] static int[] stack;

    static void Room(int n) { if (dist == null || dist.Length < n) { dist = new byte[n * 2]; stack = new int[n * 2]; } }

    /// <summary>Rooms with no way to the ground through other rooms.</summary>
    public static void Loose(House h, List<int> outRooms)
    {
        outRooms.Clear(); int n = h.Cells.Length, L = h.Layer, nx = h.Nx, sp = 0; Room(n); var seen = dist; Array.Clear(seen, 0, n); var c = h.Cells;
        for (int k = 0; k < L; k++) if (c[k] != 0) { seen[k] = 1; stack[sp++] = k; }
        while (sp > 0)
        {
            int k = stack[--sp], r = k % L, x = r % nx, z = r / nx;
            if (x > 0) Try(k - 1); if (x < nx - 1) Try(k + 1); if (z > 0) Try(k - nx); if (z < h.Nz - 1) Try(k + nx); if (k >= L) Try(k - L); if (k + L < n) Try(k + L);
        }
        for (int k = 0; k < n; k++) if (c[k] != 0 && seen[k] == 0) outRooms.Add(k);
        void Try(int j) { if (c[j] != 0 && seen[j] == 0) { seen[j] = 1; stack[sp++] = j; } }
    }

    /// <summary>How many rooms sideways every room is from one that stands on the ground; straight up costs nothing, hanging from above costs two.</summary>
    static void Reach(House h)
    {
        int n = h.Cells.Length, L = h.Layer; Room(n); var d = dist; var c = h.Cells; Array.Fill(d, Far, 0, n);
        for (int y = 0; y < h.Ny; y++) { for (int k = y * L, e = k + L; k < e; k++) if (c[k] != 0) { if (y == 0) d[k] = 0; else if (c[k - L] != 0) d[k] = d[k - L]; } Side(h, d, y); }
        for (int y = h.Ny - 2; y >= 0; y--) { bool ch = false; for (int k = y * L, e = k + L; k < e; k++) if (c[k] != 0 && c[k + L] != 0 && d[k + L] + 2 < d[k]) { d[k] = (byte)(d[k + L] + 2); ch = true; } if (ch) Side(h, d, y); }
    }
    static void Side(House h, byte[] d, int y)
    {
        var c = h.Cells; int nx = h.Nx, nz = h.Nz, L = h.Layer;
        for (bool ch = true; ch;)
        {
            ch = false;
            for (int z = 0, k = y * L; z < nz; z++) for (int x = 0; x < nx; x++, k++) { if (c[k] == 0) continue; int v = d[k]; if (x > 0 && c[k - 1] != 0) v = Math.Min(v, d[k - 1] + 1); if (z > 0 && c[k - nx] != 0) v = Math.Min(v, d[k - nx] + 1); if (v < d[k]) { d[k] = (byte)v; ch = true; } }
            for (int z = nz - 1, k = y * L + L - 1; z >= 0; z--) for (int x = nx - 1; x >= 0; x--, k--) { if (c[k] == 0) continue; int v = d[k]; if (x < nx - 1 && c[k + 1] != 0) v = Math.Min(v, d[k + 1] + 1); if (z < nz - 1 && c[k + nx] != 0) v = Math.Min(v, d[k + nx] + 1); if (v < d[k]) { d[k] = (byte)v; ch = true; } }
        }
    }

    /// <summary>Rooms that cannot hold: they reach out too far, or stand on a storey that is too thin for them, or hang with their middle outside what carries them.
    /// Returns the lowest floor of what comes down because the storey under it gave way, or -1 when only overhangs break off (or nothing does).</summary>
    public static int Weak(House h, List<int> outRooms)
    {
        outRooms.Clear(); if (h.Count == 0 || h.Count == h.Whole) return -1; 
        if (h.Hard)   // the lowest storey that lost an eighth to the blow gives way round the hole, with all that stands on it there: a small house comes down whole, a long one loses that wing; what is below stays
        {
            int L0 = h.Layer, round = Round + h.Blow / 25 /* a giant's kick shakes the whole house */, w = h.Nx, nh = h.Nz; Room(h.Cells.Length); for (int y = 0; y < h.Ny; y++)
            {
                int was = 0, lost = 0, y0 = y * L0; for (int k = 0; k < L0; k++) if (h.Was[y0 + k] != 0) { was++; if (h.Cells[y0 + k] == 0) lost++; } if (was == 0 || lost < Gives * was) continue; int from = y <= Crushed || 3 * y <= h.Ny ? 0 : y0; /* what little stands under it is crushed by what comes down; a tower struck high up keeps its stump */
                var near = dist; for (int k = 0; k < L0; k++) near[k] = h.Was[y0 + k] != 0 && h.Cells[y0 + k] == 0 ? (byte)0 : Far;
                for (int z = 0, k = 0; z < nh; z++) for (int x = 0; x < w; x++, k++) { if (x > 0) near[k] = (byte)Math.Min(near[k], near[k - 1] + 1); if (z > 0) near[k] = (byte)Math.Min(near[k], near[k - w] + 1); }
                for (int z = nh - 1, k = L0 - 1; z >= 0; z--) for (int x = w - 1; x >= 0; x--, k--) { if (x < w - 1) near[k] = (byte)Math.Min(near[k], near[k + 1] + 1); if (z < nh - 1) near[k] = (byte)Math.Min(near[k], near[k + w] + 1); }
                for (int k = from; k < h.Cells.Length; k++) if (h.Cells[k] != 0 && near[k % L0] <= round) outRooms.Add(k); if (outRooms.Count > 0) return from / L0; break;
            }
        }
        Reach(h);
        var d = dist; var c = h.Cells; int L = h.Layer, nx = h.Nx, cut = -1; double above = 0, sx = 0, sz = 0;
        for (int y = h.Ny - 1; y >= 0; y--)
        {
            int a = 0, x0 = int.MaxValue, x1 = -1, z0 = int.MaxValue, z1 = -1; double ax = 0, az = 0;
            for (int k = y * L, e = k + L; k < e; k++) if (c[k] != 0 && d[k] <= h.Span) { int r = k - y * L, x = r % nx, z = r / nx; a++; ax += x; az += z; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); z0 = Math.Min(z0, z); z1 = Math.Max(z1, z); }
            if (above > 8 && a > 0)
            {
                double mx = sx / above, mz = sz / above;   // 0.9: a storey stands up to nearly a room outside its own edge
                if (above / a > Math.Max(8, 4.2 * (h.Ny - 1 - y)) || mx < x0 - 0.9 || mx > x1 + 0.9 || mz < z0 - 0.9 || mz > z1 + 0.9) { cut = y + 1; above = sx = sz = 0; }
            }
            above += a; sx += ax; sz += az;
        }
        // a floor may reach out, but not most of a house: where a body has gone through under it and more than Hung of all rooms have no wall straight under them any more, those come down (a tunnel of R 5 left houses standing on their two sides for good)
        int over = 0, all = 0; for (int k = L; k < c.Length; k++) if (c[k] != 0) { all++; if (d[k] > 0 && c[k % L] == 0 && h.Was[k % L] != 0) over++; } bool hangs = over > 8 && over > Hung * all;
        for (int k = 0; k < c.Length; k++) if (c[k] != 0 && (d[k] > h.Span || cut >= 0 && k >= cut * L || hangs && d[k] > 0 && k >= L && c[k % L] == 0 && h.Was[k % L] != 0)) outRooms.Add(k);
        return hangs && cut < 0 ? 1 : cut;
    }

    /// <summary>Seconds a house of which n rooms are about to go gives notice before it falls: the bigger, the longer.</summary>
    public static float Notice(int n) => n < 60 ? 0.2f + 0.03f * MathF.Sqrt(n) /* loose ends: nothing hangs for more than half a second */ : MathF.Min(0.43f + 0.06f * (MathF.Sqrt(n) - 7.7f), 1.2f);
    /// <summary>The same for one that something large ran into: it buckles at once.</summary>
    public static float Buckle(int n) => Math.Clamp(0.15f + 0.012f * MathF.Sqrt(n), 0.2f, 0.5f);   // the lead, Dec 25: nothing hangs longer than about a second and a half
}
