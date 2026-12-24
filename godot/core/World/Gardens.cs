using System; using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What grows round the houses at the edge of the town (core/City/Suburb.cs lays out roads, houses and fences): fruit trees, hedges, shrubs, beds of flowers and vegetables, and the trees along the country roads.
/// Trees and bushes go through Town.Plant and can be eaten; beds are only drawn (game/World/PlantsView.cs, Meadow).</summary>
public sealed class Gardens
{
    /// <summary>A bed: middle, half width and half depth along x and z. Rows: vegetables, else flowers.</summary>
    public readonly record struct Bed(float X, float Z, float A, float B, bool Rows);
    public readonly List<Bed> Beds = new(); public int Avenue;
    /// <summary>add: x, z, size as Town.Plant takes it, form (Food.Form).</summary>
    public Gardens(Town t, uint seed, Action<float, float, float, byte> add)
    {
        var r = new Rng(seed ^ 0x6a2d); var near = new int[4]; var edge = t.Edge;
        bool Free(float x, float z, float room) => edge.RoadAt(x, z) > room && t.Near(x, z, room, near) == 0;
        foreach (var l in t.Lots)
        {
            bool turned = (l.Turn & 1) != 0; float w = turned ? l.D : l.W, d = turned ? l.W : l.D;   // u along the street, v towards it
            (float x, float z) At(float u, float v) => l.Turn switch { 0 => (l.X + u, l.Z + v), 1 => (l.X + v, l.Z - u), 2 => (l.X - u, l.Z - v), _ => (l.X - v, l.Z + u) };
            void Grow(float u, float v, float size, byte form, float room) { var (x, z) = At(u, v); if (Free(x, z, room)) add(x, z, size, form); }
            void Dig(float u, float v, float a, float b, bool rows) { for (int k = 0; k < 5; k++) { var (px, pz) = At(u + (k == 4 ? 0 : (k & 1) == 0 ? -a : a), v + (k == 4 ? 0 : (k & 2) == 0 ? -b : b)); if (!Free(px, pz, 0.3f)) return; } var (x, z) = At(u, v); Beds.Add(turned ? new(x, z, b, a, rows) : new(x, z, a, b, rows)); }
            float style = r.Next(), side = r.Chance(0.5f) ? 1 : -1; int trees = style < 0.25f ? 3 : style < 0.75f ? 2 : 1;
            for (int i = 0; i < trees; i++) Grow(r.Range(-0.4f, 0.4f) * w, r.Range(-0.45f, -0.2f) * d, r.Range(0.55f, 0.95f), (byte)(r.Chance(0.35f) ? 3 : 2), 1.6f);
            if (r.Chance(0.45f)) Grow(-side * 0.36f * w, 0.36f * d, r.Range(0.6f, 1.1f), (byte)(r.Chance(0.25f) ? 1 : r.Chance(0.5f) ? 3 : 2), 1.8f);
            if (r.Chance(0.5f)) for (float u = -0.5f * w + 1.1f; u < 0.5f * w - 0.8f; u += 1.15f) Grow(u, -0.5f * d + 1.0f, r.Range(0.31f, 0.36f), 4, 0.5f);   // a hedge inside the fence at the back
            for (int i = 0, n = 2 + r.Int(4); i < n; i++) Grow(side * r.Range(0.1f, 0.46f) * w, r.Range(0.05f, 0.46f) * d, r.Range(0.2f, 0.32f), 4, 0.6f);
            if (r.Chance(0.75f)) Dig(side * r.Range(0.24f, 0.33f) * w, r.Range(0.34f, 0.40f) * d, r.Range(1.6f, 2.6f), 1.2f, false);
            if (r.Chance(0.45f)) Dig(-side * 0.27f * w, -0.33f * d, 2.3f, 1.9f, true); if (r.Chance(0.4f)) Dig(side * 0.3f * w, -0.36f * d, 1.8f, 1.2f, false);
        }
        /* rows along the roads out of town: about every 13 m, on both sides, not in front of houses */
        var row = new List<(float x, float z)>(); float half = t.Island.Half; for (int k = 0; k < 60000 && row.Count < 260; k++)
        {
            float x = r.Range(-0.7f, 0.7f) * half, z = r.Range(-0.7f, 0.7f) * half, q = edge.RoadAt(x, z); if (q < 1.7f || q > 2.3f || t.Paved(x, z) || t.Garden(x, z) || t.Island.Inland(x, z) < 50 || t.Near(x, z, 3, near) > 0) continue;
            bool free = true; foreach (var p in row) if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < 12.5f * 12.5f && MathF.Abs((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) - 60) > 26) { free = false; break; } if (!free) continue; row.Add((x, z)); add(x, z, r.Range(0.95f, 1.2f), (byte)(MathF.Sin(x * 0.011f + z * 0.007f) > 0 ? 3 : 2));
        }
        Avenue = row.Count;
    }
}
