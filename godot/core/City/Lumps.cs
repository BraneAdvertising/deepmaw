using System;
using System.Collections.Generic;
using System.Numerics;

namespace Deepmaw.Core;

/// <summary>A piece of a fallen house as it lies in the pile: which rooms it has, how it is turned, where it comes to rest. Worked out from the fall alone, so every computer has the same ones; the picture draws exactly these.</summary>
public sealed class Lump
{
    /// <summary>From this many rooms on a falling mass breaks into lumps.</summary>
    public const int Least = 14, Most = 12;
    public int[] Rooms = Array.Empty<int>(); /* from the middle of the house's foot */ public Vector3 Mid, Half, Axis; public float Turn;
    /// <summary>At rest: its middle, how wide it lies and how high it stands. CrushedAt: when something heavy trod on it (0: whole).</summary>
    public Vector3 Rest; public float Wide, Top, CrushedAt;

    public static Vector3 Foot(House h) => new(h.X0 + h.Xs[h.Nx] / 2, h.Y0, h.Z0 + h.Zs[h.Nz] / 2);
    static Vector3 Middle(House h, int k, Vector3 foot) { var (x, y, z) = h.Middle(k); return new Vector3(x, y, z) - foot; }

    /// <summary>Every room goes to the nearest of a few seeds, and some of those on the seams are crushed.</summary>
    public static Lump[] Of(House h, Fall f)
    {
        int rooms = f.Rooms.Length; if (rooms < Least) return Array.Empty<Lump>(); int n = Math.Clamp(2 + rooms / 12, 2, f.Tower ? 20 : Most); var foot = Foot(h); var seeds = new Vector3[n]; var lo = new Vector3[n]; var hi = new Vector3[n]; var has = new List<int>[n];
        for (int i = 0; i < n; i++) { seeds[i] = Middle(h, f.Rooms[Math.Min(rooms - 1, (int)((i + h.Hash(f.Id, i, 21)) / n * rooms))], foot); lo[i] = new(1e6f); hi[i] = new(-1e6f); has[i] = new(rooms / n + 8); }
        var half = new Vector3(h.Cx, h.Cy, h.Cz) * 0.5f; foreach (int k in f.Rooms)
        {
            var q = Middle(h, k, foot); int at = 0; float d1 = 1e9f, d2 = 1e9f; for (int i = 0; i < n; i++) { float d = Apart(q, seeds[i]); if (d < d1) { d2 = d1; d1 = d; at = i; } else if (d < d2) d2 = d; }
            if (f.Tower && Rim(h, k) >= 2 && h.Hash(f.Id, k, 26) < 0.55f) continue; /* corners and the edge of the roof break off first */
            if (d2 - d1 < 3.2f && h.Hash(f.Id, k, 22) < 0.45f) continue; has[at].Add(k); lo[at] = Vector3.Min(lo[at], q - half); hi[at] = Vector3.Max(hi[at], q + half);
        }
        var made = new List<Lump>(n); for (int i = 0; i < n; i++) if (has[i].Count > 0) { float w = h.Hash(f.Id, i, 23) * Num.Tau; made.Add(new Lump { Rooms = has[i].ToArray(), Mid = (lo[i] + hi[i]) / 2, Half = (hi[i] - lo[i]) / 2, Axis = Unit(new Vector3(MathF.Cos(w), 0.4f * (h.Hash(f.Id, i, 24) - 0.5f), MathF.Sin(w))), Turn = (0.12f + 0.38f * h.Hash(f.Id, i, 25)) * (f.Tower ? 1.7f : 1) }); }
        return made.ToArray();
    }
    /* Every PC works these out for itself, and small bodies walk round the lumps. The vectors of .NET take the sine of the system and add and multiply in one step where the processor can: another last bit on another PC, and rooms as near to one lump as to the next would change sides. So: + - * / and the core's own sine. */
    static float Apart(Vector3 a, Vector3 b) { float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z; return MathF.Sqrt(x * x + y * y + z * z); }
    static Vector3 Unit(Vector3 v) { float l = MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z); return l > 0 ? new(v.X / l, v.Y / l, v.Z / l) : v; }
    static Vector3 Turned(Vector3 v, Vector3 about, float angle)
    {
        float s = MathF.Sin(angle), c = MathF.Cos(angle), d = (about.X * v.X + about.Y * v.Y + about.Z * v.Z) * (1 - c); return new(v.X * c + (about.Y * v.Z - about.Z * v.Y) * s + about.X * d, v.Y * c + (about.Z * v.X - about.X * v.Z) * s + about.Y * d, v.Z * c + (about.X * v.Y - about.Y * v.X) * s + about.Z * d);
    }
    /// <summary>On how many outer faces of the house a room lies: 2 at an edge, 3 at a corner of the roof.</summary>
    static int Rim(House h, int k) { int x = k % h.Nx, z = k / h.Nx % h.Nz, y = k / (h.Nx * h.Nz); return (x == 0 || x == h.Nx - 1 ? 1 : 0) + (z == 0 || z == h.Nz - 1 ? 1 : 0) + (y == h.Ny - 1 ? 1 : 0); }
    /// <summary>The mass has landed: where each lump comes to rest, half sunk into the pile.</summary>
    public static void Settle(House h, Fall f)
    {
        var foot = Foot(h); var hinge = new Vector3(f.HingeX, f.HingeY, f.HingeZ); var about = Unit(new Vector3(f.DirZ, 0, -f.DirX)); Vector3 Falls(Vector3 v) => Turned(v, about, f.Angle); var down = new Vector3(0, f.Drop, 0);
        Vector3 At(Vector3 p) => hinge + Falls(foot + p - hinge) - down; var heart = At(new Vector3(0, f.MidY - foot.Y, 0));
        foreach (var l in f.Lumps)
        {
            Vector3 Lies(Vector3 v) => Turned(Falls(v), l.Axis, l.Turn); Vector3 ax = Lies(Vector3.UnitX) * l.Half.X, ay = Lies(Vector3.UnitY) * l.Half.Y, az = Lies(Vector3.UnitZ) * l.Half.Z; float e = MathF.Abs(ax.Y) + MathF.Abs(ay.Y) + MathF.Abs(az.Y);
            var at = At(l.Mid); var off = at - heart; l.Rest = new(at.X + off.X * 0.14f, MathF.Max(f.Ground + e * 0.15f, MathF.Min(at.Y, f.Ground + (f.Tower ? MathF.Max(e * 0.18f, (at.Y - f.Ground) * 0.2f) : MathF.Max(e * 0.35f, (at.Y - f.Ground) * 0.3f)))), at.Z + off.Z * 0.14f);
            l.Wide = 0.5f * ((MathF.Abs(ax.X) + MathF.Abs(ay.X) + MathF.Abs(az.X)) + (MathF.Abs(ax.Z) + MathF.Abs(ay.Z) + MathF.Abs(az.Z))) * 0.7f; l.Top = l.Rest.Y + e * 0.75f;
        }
    }
    /// <summary>A small body goes round it; one that is at least half as wide treads it flat. Who is deep inside (it fell on them) may walk out.</summary>
    public bool Push(ref float x, ref float z, float radius, float y0, float y1, float now)
    {
        if (CrushedAt > 0 || y0 > Top - 0.3f) return false; float dx = x - Rest.X, dz = z - Rest.Z, d = MathF.Sqrt(dx * dx + dz * dz), r = Wide + radius; if (d >= r) return false;
        if (radius > 0.5f * Wide) { CrushedAt = MathF.Max(0.001f, now); return false; } if (d < 0.6f * Wide || d < 1e-3f) return false; x = Rest.X + dx / d * r; z = Rest.Z + dz / d * r; return true;
    }
}
