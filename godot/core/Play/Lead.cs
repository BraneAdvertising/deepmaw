using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Play;

/// <summary>
/// Where to go: a place with much food for one's size, told when growth stands still, or the nearest thing a goal asks for. It only looks; nothing in the world depends on it, so it may run on one computer of an online match and not on the other.
/// </summary>
public sealed class Lead
{
    /// <summary>There is a place worth telling.</summary>
    public bool On { get; private set; } public float X { get; private set; } public float Z { get; private set; }
    /// <summary>Growth counts as standing still when the mass has grown by less than this share in Window seconds.</summary>
    public const float Slow = 0.1f, Window = 20;
    readonly float[] past = new float[(int)Window]; int seconds; float next, since, had; Dictionary<long, (float mass, float x, float z)> cells = new();
    public void Reset() { On = false; seconds = 0; next = 0; }

    /// <summary>Once a step or once a picture; it works once a second.</summary>
    public void Step(World w, Monster m)
    {
        if (w.Time < next) return; if (!m.Alive) { Reset(); next = w.Time + 1; return; }
        /* a slow picture may cover several seconds: each of them counts */
        float all = m.Mass + m.Stomach, was = all; if (next <= 0) next = w.Time; for (int i = 0; i < 2 * past.Length && next <= w.Time; i++, next++) { was = past[seconds % past.Length]; past[seconds++ % past.Length] = all; } if (next <= w.Time) next = w.Time + 1;
        if (On)
        {
            /* there, or fed on the way: the sign has done its work. Every ten seconds it looks again, the place may be empty by now */
            float dx = X - m.X, dz = Z - m.Z, near = 5 * m.R + 12; if (dx * dx + dz * dz < near * near || all > 1.25f * had) { On = false; seconds = 0; return; }
            if (w.Time - since > 10) { since = w.Time; On = Find(w, m, out float x, out float z); if (On) { X = x; Z = z; } } return;
        }
        if (seconds <= past.Length || all > (1 + Slow) * was) return;
        if (Find(w, m, out float fx, out float fz)) { On = true; X = fx; Z = fz; had = all; since = w.Time; } else seconds = 0;
    }

    /// <summary>The place that feeds best for the way there: food within reach of the jaws and, for who can bite houses, the houses. False: nothing worth a walk.</summary>
    public bool Find(World w, Monster m, out float x, out float z)
    {
        x = z = 0; cells.Clear(); var f = w.Food; float cell = MathF.Max(40, 7 * m.R), least = MathF.Max(0.1f, Growth.EatMin) * m.R;
        void Put(float px, float pz, float mass) { long k = (long)MathF.Floor(px / cell) << 32 ^ (uint)(int)MathF.Floor(pz / cell); cells.TryGetValue(k, out var c); cells[k] = (c.mass + mass, c.x + px * mass, c.z + pz * mass); }
        for (int i = 0; i < f.Count; i++) if (f.Alive[i] && f.Size[i] < 0.97f * m.MaxFood && f.Size[i] > least && f.Y[i] > -1.5f * m.R) Put(f.X[i], f.Z[i], f.Mass[i]);
        if (w.Town != null && m.R >= Breaking.BiteR) for (int i = 0; i < w.Town.Buildings.Count; i++)
            {
                var b = w.Town.Buildings[i]; if (b.H <= 0 || i >= w.Town.Here && (b.Down > 0 || w.Town.Mouthful(i, m.MaxFood))) continue; float rooms = w.Breaking != null && w.Breaking.Houses.TryGetValue(i, out var h) ? h.Count : b.W * b.D * b.H / (House.Room * House.Room * House.Room); Put(b.X, b.Z, 0.5f * rooms * Breaking.RoomMass * Breaking.Feeds);   /* half: a house is work */
            }
        /* a body takes in only so much at one place, and the way costs time */
        float best = 0, full = 0.6f * m.Mass, floor = 0.06f * m.Mass; foreach (var c in cells.Values)
        {
            if (c.mass < floor) continue; float cx = c.x / c.mass, cz = c.z / c.mass, dx = cx - m.X, dz = cz - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 5 * m.R + 12) continue; float v = MathF.Min(full, c.mass) / (d + 20 * m.R + 30);
            if (v > best) { best = v; x = cx; z = cz; }
        }
        return best > 0;
    }

    /// <summary>What lies within a few steps, for the lessons: something to eat, and something a little too big for it.</summary>
    public static (bool Food, bool Big) Around(World w, Monster m)
    {
        Span<int> near = stackalloc int[128]; int n = w.Food.Near(m.X, m.Z, 9 * m.R + 2, near, 0.12f * m.R); bool food = false, big = false; for (int i = 0; i < n; i++) { float s = w.Food.Size[near[i]]; if (s < 0.97f * m.MaxFood) food = true; else if (s < 3 * m.MaxFood) big = true; } return (food, big);
    }

    /// <summary>The nearest thing that counts and fits into the jaws.</summary>
    public static bool Nearest(World w, Monster m, Func<int, bool> wanted, out float x, out float z)
    {
        x = z = 0; var f = w.Food; float best = 1e18f; for (int i = 0; i < f.Count; i++)
        {
            if (!f.Alive[i] || f.Size[i] > 0.97f * m.MaxFood) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, d = dx * dx + dz * dz; if (d < best && wanted(f.Kind[i])) { best = d; x = f.X[i]; z = f.Z[i]; }
        }
        return best < 1e18f;
    }
}
