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

/// <summary>Shoals in the two seas beyond the first island (on the web these were whales of 0.3 to 17 km): water full of fish, Size metres to each side, with a few whales of the size of nature in it (One). A mouthful between R 100 and 16,000; the shoal is what is eaten, its whales are for the eye.
/// As with ships and the animals of SeaLife a place follows from the clock and from where the monsters are, so host and guests see the same without a word over the net. What has been eaten is known from World.Food.
/// And the islands with a fire in them (Fires): the rules only say where they are, the picture does the rest (game/Scale/FiresView.cs).</summary>
public sealed class Herds
{
    public const FoodKind Kind = (FoodKind)(SeaLife.First + (int)SeaLife.Kind.Whale);
    /// <summary>A whale is as long as in nature, however large whoever looks at it; metres a shoal drifts in a second at most; whales in each; seconds from one jump of a whale to its next.</summary>
    public const float Least = 14, Most = 28, Drift = 4; public const int Each = 5; public const float Jumps = 420;
    public readonly record struct Whale(float X, float Z, float A, float B, float Turn, float Phase, float Beat, float Size, float Side, float Back, int Food);
    public readonly List<Whale> All = new(); public readonly List<Fire> Fires = new(); public readonly List<Cyclone> Storms = new(); /* the chain of burning cones off the first island: numbers in Isles.Islets, smallest first */ public readonly List<int> Chain = new(); public int Count { get; private set; }
    readonly World w; float[] turnC = Array.Empty<float>(), turnS = Array.Empty<float>(), four = Array.Empty<float>(); bool[] close = Array.Empty<bool>(); bool row;
    public Herds(World world) => w = world;
    /// <summary>Several shoals that keep together: their middle, the half axes of its round, the size of the largest.</summary>
    public void Add(float x, float z, float way, float size, Rng r, bool open)
    {
        Count++; int n = 3 + r.Int(3); float b = way * r.Range(0.55f, 0.9f), turn = r.Range(0, Num.Tau), phase = r.Range(0, Num.Tau), beat = (r.Chance(0.5f) ? 1 : -1) * MathF.Min(0.22f * size, Drift) / way;
        for (int i = 0; i < n; i++)
        {   // the largest swims ahead, the others in two lines behind it
            float s = i == 0 ? size : size * r.Range(0.45f, 0.85f), side = i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * r.Range(0.9f, 1.3f) * size, back = i == 0 ? 0 : (0.9f + 0.9f * ((i - 1) / 2)) * size * r.Range(1.1f, 1.6f);
            All.Add(new Whale(x, z, way, b, turn, phase, beat, s, side, back, open ? w.Food.Add(Kind, x, 0, z, 0, s, 0.12f) : -1));
        }
    }
    public void Storm(float x, float z, float s, Rng r, bool open) { float way = s * r.Range(1.5f, 4), beat = (r.Chance(0.5f) ? 1 : -1) * 0.10f * s / way; Storms.Add(new Cyclone(x, z, way, r.Range(0, Num.Tau), beat, s, open ? w.Food.Add(Cyclone.Kind, x, 0, z, 0, s, 0.05f) : -1)); }
    (float, float) Round(int i, in Whale a, float t) { float u = a.A * MathF.Cos(t), v = a.B * MathF.Sin(t), c = turnC[i], s = turnS[i]; return (a.X + u * c + v * s, a.Z + v * c - u * s); }
    static float Lot(int i, int salt) => ((uint)(i * 73856093 ^ salt * 19349663) * 2654435761u >> 8) / 16777216f;
    (float x, float z, float haste) At(int i, float time)
    {
        if (turnC.Length != All.Count) Ready(); ref readonly var a = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(All)[i]; float t = a.Phase + a.Beat * time; var (x, z) = Round(i, a, t); var (x1, z1) = Round(i, a, t + 0.02f * MathF.Sign(a.Beat)); float dx = x1 - x, dz = z1 - z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-6f; dx /= l; dz /= l; x += dz * a.Side - dx * a.Back; z += -dx * a.Side - dz * a.Back; float haste = 0;
        /* nothing of 25 m gets out of the way of a giant (it was pushed along at the giant's own pace): it takes fright and goes down */
        for (int k = 0; k < w.Monsters.Count; k++) { var m = w.Monsters[k]; if (!m.Alive || m.R < 0.25f * a.Size) continue; float ex = x - m.X, ez = z - m.Z, fear = 4.5f * m.R + 2 * a.Size, d2 = ex * ex + ez * ez; if (d2 < fear * fear) haste = MathF.Max(haste, 1 - MathF.Sqrt(d2) / fear); }
        return (x, z, haste);
    }
    /// <summary>Where shoal i is at this time: place in the surface, the way it drifts, and how much it is frightened (0 calm .. 1).</summary>
    public (float X, float Y, float Z, float Yaw, float Haste) Place(int i, float time)
    {
        var (x, z, h) = At(i, time); var (x1, z1, _) = At(i, time + 1); float dx = x1 - x, dz = z1 - z; return (x, 0, z, dx * dx + dz * dz < 1e-8f ? 0 : MathF.Atan2(dx, dz), h);
    }
    /// <summary>Length of whale k of shoal i in metres.</summary>
    public static float LengthOf(int i, int k) => Num.Lerp(Least, Most, Lot(i * Each + k, 3));
    /// <summary>Whale k of shoal i: its middle, counted from the sea's surface (0), the way it looks (pitch up is positive), is it in a jump, and is there water enough for it here. It swims a round of its own in the shoal, comes up to breathe every minute and a half, and goes down from a giant.
    /// It leaves the water only in a jump, which is a throw with the weight of nature: up, over and in again within five seconds, one in Jumps seconds.</summary>
    public (float X, float Y, float Z, float Yaw, float Pitch, bool Jump, bool Wet) One(int i, int k, float time)
    {
        var p = Place(i, time); int id = i * Each + k; float L = LengthOf(i, k), wide = MathF.Min(0.55f * All[i].Size, 400), way = wide * (0.3f + 0.7f * Lot(id, 11)), turn = (Lot(id, 13) < 0.5f ? -1 : 1) * 3.5f / way, a = Num.Tau * Lot(id, 17) + turn * time, c = MathF.Cos(a), s = MathF.Sin(a);
        float vx = -s * turn * way + Pull(i) * MathF.Sin(p.Yaw), vz = c * turn * way + Pull(i) * MathF.Cos(p.Yaw), v = MathF.Sqrt(vx * vx + vz * vz) + 1e-3f, x = p.X + c * way, z = p.Z + s * way;
        float beat = Num.Tau / 90, u = time * beat + Num.Tau * Lot(id, 19), y = (-0.38f + 0.30f * MathF.Cos(u) - 1.2f * p.Haste) * L, up = -0.30f * L * beat * MathF.Sin(u); bool jump = false;
        const float G = 9.81f; float deep = 0.6f * L, v0 = MathF.Sqrt(2 * G * (deep + 0.38f * L)), air = 2 * v0 / G, t = (time + Lot(id, 7) * Jumps) % Jumps - 5;
        if (p.Haste < 0.05f && t > -5 && t < air + 10)
        {   // down for a run, up and over, and slowly back to its round
            float on = t < 0 ? Num.Smooth(-5, 0, t) : 1 - Num.Smooth(air, air + 10, t), q = Math.Clamp(t, 0, air); y = Num.Lerp(y, -deep + v0 * q - 0.5f * G * q * q, on); if (t > 0 && t < air) { up = v0 - G * q; jump = y > -0.1f * L; v = MathF.Max(v, 0.35f * v0); }
        }
        return (x, y, z, MathF.Atan2(vx, vz), Math.Clamp(MathF.Atan2(up, v), -1.1f, 1.1f), jump, w.Island.HeightAt(x, z) < -0.9f * L);
    }
    float Pull(int i) => MathF.Abs(All[i].Beat) * All[i].A;
    bool left; /// <summary>The Earth is let go: what swims and blows there is no food any more (their numbers lie behind those of the sky, which Skies.Step leaves alone).</summary>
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
        for (int i = 0; i < n; i++) if (close[i] || (tick + i) % 40 == 0) { int e = All[i].Food; if (!f.Alive[e]) continue; var p = Place(i, time); f.Move(e, p.X, 0, p.Z, p.Yaw); }
    }
}
