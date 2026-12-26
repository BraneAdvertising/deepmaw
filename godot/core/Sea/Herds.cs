using System;
using System.Collections.Generic;
using System.Numerics;

namespace Deepmaw.Core;

/// <summary>A mountain that burns: its mouth, and how wide its island is.</summary>
public readonly record struct Fire(float X, float Y, float Z, float Size, int Food, bool Cone = false)
{
    /// <summary>A giant so near stirs it up; one it is only a crumb for does not.</summary>
    public bool Wakes(float x, float z, float r) { if (Size < 0.25f * r) return false; float dx = x - X, dz = z - Z, d = 11 * r + Size; return dx * dx + dz * dz < d * d; }
}

/// <summary>A cyclone that drifts over the second sea (web: t2_cyclone, late_play.js): cloud, to be swallowed by whoever is large enough. Its picture is Wide sizes across to each side.</summary>
public readonly record struct Cyclone(float X, float Z, float Way, float Phase, float Beat, float Size, int Food) { public const float Wide = 5; public const FoodKind Kind = (FoodKind)23; public (float X, float Z) At(float time) => (X + Way * MathF.Cos(Phase + Beat * time), Z + Way * MathF.Sin(Phase + Beat * time)); }

/// <summary>Herds of giant whales in the two seas beyond the first island (web: t1_whale and t2_whale, js/tiers/seas.js), 0.3 to 17 km long: something that moves, takes fright and can be eaten between R 100 and 16,000.
/// As with ships and the animals of SeaLife a place follows from the clock and from where the monsters are, so host and guests see the same without a word over the net. What has been eaten is known from World.Food.
/// And the islands with a fire in them (Fires): the rules only say where they are, the picture does the rest (game/Scale/FiresView.cs).</summary>
public sealed class Herds
{
    public const FoodKind Kind = (FoodKind)(SeaLife.First + (int)SeaLife.Kind.Whale);
    /// <summary>Length of the body in sizes, as for the whales of SeaLife; metres it swims in a second, in sizes.</summary>
    public const float Long = 2.9f, Pace = 0.22f;
    public readonly record struct Whale(float X, float Z, float A, float B, float Turn, float Phase, float Beat, float Size, float Side, float Back, int Food);
    public readonly List<Whale> All = new(); public readonly List<Fire> Fires = new(); public readonly List<Cyclone> Storms = new(); /* the chain of burning cones off the first island: numbers in Isles.Islets, smallest first */ public readonly List<int> Chain = new(); public int Count { get; private set; }
    readonly World w; float[] turnC = Array.Empty<float>(), turnS = Array.Empty<float>(), four = Array.Empty<float>(); bool[] close = Array.Empty<bool>(); bool row;
    public Herds(World world) => w = world;
    /// <summary>One herd: its middle, the half axes of its round, the size of the largest.</summary>
    public void Add(float x, float z, float way, float size, Rng r, bool open)
    {
        Count++; int n = 3 + r.Int(3); float b = way * r.Range(0.55f, 0.9f), turn = r.Range(0, Num.Tau), phase = r.Range(0, Num.Tau), beat = (r.Chance(0.5f) ? 1 : -1) * Pace * size / way;
        for (int i = 0; i < n; i++)
        {   // the largest swims ahead, the others in two lines behind it
            float s = i == 0 ? size : size * r.Range(0.45f, 0.85f), side = i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * r.Range(0.9f, 1.3f) * size, back = i == 0 ? 0 : (0.9f + 0.9f * ((i - 1) / 2)) * size * r.Range(1.1f, 1.6f);
            All.Add(new Whale(x, z, way, b, turn, phase, beat, s, side, back, open ? w.Food.Add(Kind, x, 0, z, 0, s, 0.12f) : -1));
        }
    }
    public void Storm(float x, float z, float s, Rng r, bool open) { float way = s * r.Range(1.5f, 4), beat = (r.Chance(0.5f) ? 1 : -1) * 0.10f * s / way; Storms.Add(new Cyclone(x, z, way, r.Range(0, Num.Tau), beat, s, open ? w.Food.Add(Cyclone.Kind, x, 0, z, 0, s, 0.05f) : -1)); }
    (float, float) Round(int i, in Whale a, float t) { float u = a.A * MathF.Cos(t), v = a.B * MathF.Sin(t), c = turnC[i], s = turnS[i]; return (a.X + u * c + v * s, a.Z + v * c - u * s); }
    static float Lot(int i, int salt) => ((uint)(i * 73856093 ^ salt * 19349663) * 2654435761u >> 8) / 16777216f;
    /// <summary>One jump in every so many seconds: how high, 0 to 1.</summary>
    static float Leap(int i, float time, float every, float lasts) { float t = (time + Lot(i, 7) * every) % every; return t >= lasts ? 0 : 4 * t / lasts * (1 - t / lasts); }
    (float x, float y, float z, float haste) At(int i, float time)
    {
        if (turnC.Length != All.Count) Ready(); ref readonly var a = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(All)[i]; float t = a.Phase + a.Beat * time; var (x, z) = Round(i, a, t); var (x1, z1) = Round(i, a, t + 0.02f * MathF.Sign(a.Beat)); float dx = x1 - x, dz = z1 - z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-6f; dx /= l; dz /= l; x += dz * a.Side - dx * a.Back; z += -dx * a.Side - dz * a.Back; float haste = 0;
        for (int k = 0; k < w.Monsters.Count; k++)
        {
            var m = w.Monsters[k]; if (!m.Alive || m.R < 0.25f * a.Size) continue; float ex = x - m.X, ez = z - m.Z, d = MathF.Sqrt(ex * ex + ez * ez), fear = 4.5f * m.R + 2 * a.Size; if (d >= fear) continue;
            float wind = 0.16f + 0.40f * MathF.Abs(MathF.Sin(0.31f * time + i)), push = MathF.Min(wind * (fear - d), 1.2f * m.R + a.Size), s = 1 / MathF.Sqrt(d * d + 0.5f * m.R * m.R); x += ex * s * push; z += ez * s * push; haste = MathF.Max(haste, 1 - d / fear);   // it flees, but it tires
        }
        float up = MathF.Max(Leap(i, time, 19, 4.2f), Num.Smooth(0.15f, 0.4f, haste) * Leap(i, time, 6.5f, 3.4f)); return (x, (0.01f + 0.04f * MathF.Sin(0.9f * time + i) + 1.35f * up) * a.Size, z, haste);
    }
    /// <summary>Where whale i is at this time: place, the way it looks (pitch up is positive), and how much it hurries (0 calm .. 1).</summary>
    public (float X, float Y, float Z, float Yaw, float Pitch, float Haste) Place(int i, float time)
    {
        var (x, y, z, h) = At(i, time); var (x1, y1, z1, _) = At(i, time + 0.12f); float dx = x1 - x, dy = y1 - y, dz = z1 - z, d = MathF.Sqrt(dx * dx + dz * dz); return (x, y, z, d < 1e-5f ? 0 : MathF.Atan2(dx, dz), Math.Clamp(MathF.Atan2(dy, d + 0.12f * All[i].Size), -0.8f, 0.8f), h);
    }
    bool left; /// <summary>The Earth is let go: what swims and blows there is no food any more (their numbers lie behind those of the sky, which Skies.Step leaves alone; a thousand whales hung in space).</summary>
    public void Leave() { if (left) return; left = true; foreach (var a in All) if (a.Food >= 0) w.Food.Remove(a.Food); foreach (var c in Storms) if (c.Food >= 0) w.Food.Remove(c.Food); foreach (int k in Chain) if (w.Isles?.Islets[k].Food is >= 0 and var f) w.Food.Remove(f); }
    /// <summary>What of each whale never changes, side by side, so that all of them can be asked at once.</summary>
    void Ready()
    {
        int n = All.Count; turnC = new float[n]; turnS = new float[n]; four = new float[n]; close = new bool[n]; row = n > 0 && All[0].Food >= 0; for (int i = 0; i < n; i++) { var a = All[i]; turnC[i] = MathF.Cos(a.Turn); turnS[i] = MathF.Sin(a.Turn); four[i] = 4 * a.Size; row &= a.Food == All[0].Food + i; }
    }
    /// <summary>Called by Isles.Step. Those far from every monster are only moved now and then. (There are a thousand: eight at a time are held against each monster, with the same sums as one by one, so every PC finds the same.)</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    public void Step(float time, long tick)
    {
        if (tick % 6 == 0) foreach (var c in Storms) if (c.Food >= 0 && w.Food.Alive[c.Food]) { var (x, z) = c.At(time); w.Food.Move(c.Food, x, 0, z, 0); }
        int n = All.Count; if (n == 0) return; if (turnC.Length != n) Ready(); if (All[0].Food < 0) return; var f = w.Food; Array.Clear(close);
        for (int k = 0; k < w.Monsters.Count; k++)
        {
            var m = w.Monsters[k]; if (!m.Alive) continue; float nine = 9 * m.R; int i = 0;
            if (row)
            {
                var X = f.X.AsSpan(All[0].Food, n); var Z = f.Z.AsSpan(All[0].Food, n); int W = Vector<float>.Count; var mx = new Vector<float>(m.X); var mz = new Vector<float>(m.Z); var r9 = new Vector<float>(nine);
                for (; i <= n - W; i += W) { var dx = new Vector<float>(X[i..]) - mx; var dz = new Vector<float>(Z[i..]) - mz; var d = r9 + new Vector<float>(four, i); var hit = Vector.LessThan(dx * dx + dz * dz, d * d); if (hit != Vector<int>.Zero) for (int j = 0; j < W; j++) if (hit[j] != 0) close[i + j] = true; }
            }
            for (; i < n; i++) { int e = All[i].Food; float dx = f.X[e] - m.X, dz = f.Z[e] - m.Z, d = nine + four[i]; if (dx * dx + dz * dz < d * d) close[i] = true; }
        }
        for (int i = 0; i < n; i++) if (close[i] || (tick + i) % 40 == 0) { int e = All[i].Food; if (!f.Alive[e]) continue; var p = Place(i, time); f.Move(e, p.X, p.Y, p.Z, p.Yaw); }
    }
}
