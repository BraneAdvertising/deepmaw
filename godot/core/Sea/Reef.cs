using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Where the reefs of the island stand (web: js/sealife.js reefHead). A patch reef: heads of dead coral rock crowded with living corals, rubble round the foot, bare rippled sand between them.
/// Plain lists, made once from the seed; the view draws them, the rules may eat from them.</summary>
public sealed class Reef
{
    public enum Kind : byte { Head, Rubble, Branch, Table, Brain, Fan, Sponge, Soft, Kelp, Grass }
    public const int Kinds = 10;
    /// <summary>One piece: place, turn, size in metres, height share (kelp: height in metres), a number 0..1 for its colour, and the rock head it belongs to (-1: none).</summary>
    public readonly record struct Piece(Kind Kind, float X, float Y, float Z, float Yaw, float Size, float Tall, float Tint, int Head = -1)
    {
        /// <summary>How tall it stands over its foot, in metres.</summary>
        public float High => Kind == Kind.Kelp ? Tall : Size * Tall;
    }
    public readonly List<Piece> Pieces = new();
    /// <summary>The rock heads, known at once; what grows on them only after Dress.</summary>
    public readonly record struct Rock(float X, float Y, float Z, float Yaw, float Size, float Tall, float Tint);
    public readonly List<Rock> Rocks = new(); readonly List<Rng> dice = new(); readonly Island isle; readonly uint seed; readonly Noise noise; float all;
    public int Heads => Rocks.Count;
    /// <summary>A head in World.Food (0 to 15 the basic kinds, 16 to 20 core/Scale, 32 and up core/Story). It is worth little for its size: mostly stone.</summary>
    public const FoodKind Coral = (FoodKind)24; public const float Worth = 0.012f;
    /// <summary>Number of the first head in Food; -1: they are not food in this world.</summary>
    public int First { get; private set; } = -1;
    /// <summary>Makes the heads food. Host and guests must do it at the same place of their set-up, so that the list is the same.</summary>
    public void Enter(Food f) { First = f.Count; foreach (var k in Rocks) { float s = MathF.Max(k.Size, Reach(-k.Y)); f.Add(Coral, k.X, k.Y, k.Z, k.Yaw, s, Worth * Growth.MassOf(k.Size) / Growth.MassOf(s)); } }
    /// <summary>The size a thing at this depth must count as, so that whoever is big enough to eat it also reaches down to it: a swimmer floats, and its jaws come 2 R below its feet (Monster.Eat). Without it a small swimmer stands over a head for ever.</summary>
    public static float Reach(float depth) => (depth + 1) / (3.25f / Growth.EatMax + 1);
    const float Spacing = 6.6f, From = 3.6f, To = 24;

    /// <summary>Uneven, about -1..1, the same shape for every head.</summary>
    static float Lump(float x, float z, float k, float s) => 0.55f * MathF.Sin(k * x + 1.7f * s + 1.3f * MathF.Sin(k * 0.8f * z + s)) * MathF.Sin(k * 1.1f * z + s) + 0.45f * MathF.Sin(2.3f * s + MathF.Sin(k * 1.6f * x)) * MathF.Sin(k * 1.7f * x + k * 1.3f * z - s);
    /// <summary>Height of a head of radius 1 at (x, z): steep at the rim, uneven on top; the rim goes deep into the sand, because the bed slopes.</summary>
    public static float HeadY(float x, float z)
    {
        float r = x * x + z * z; if (r >= 1) return -0.42f;
        return MathF.Pow(1 - r, 0.42f) * (0.34f + 0.15f * Lump(x, z, 3.1f, 4) + 0.05f * Lump(x, z, 8.3f, 1)) - 0.42f * MathF.Pow(r, 3.5f);
    }
    static readonly (Kind kind, float share, float small, float big)[] Mix =
        { (Kind.Branch, 5, 0.45f, 1.25f), (Kind.Table, 2.0f, 0.45f, 1.35f), (Kind.Brain, 3.2f, 0.35f, 1.2f), (Kind.Fan, 1.3f, 0.6f, 1.2f), (Kind.Soft, 3.2f, 0.35f, 0.8f), (Kind.Sponge, 1.2f, 0.4f, 0.9f) };

    public Reef(Island island, uint number)
    {
        isle = island; seed = number; noise = new Noise(seed + 977); foreach (var m in Mix) all += m.share; int n = (int)(isle.Half / Spacing);
        for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++)
            {
                var r = new Rng((uint)(seed * 31 + (i + 4096) * 73856093 + (j + 4096) * 19349663)); if (r.Chance(0.14f)) continue;
                float x = (i + r.Range(0.15f, 0.85f)) * Spacing, z = (j + r.Range(0.15f, 0.85f)) * Spacing, y = isle.HeightAt(x, z); if (y > -From || y < -To) continue;
                if (isle.Harbour(MathF.Atan2(z, x)) > 0.2f || noise.Fbm(x / 70 + 11, z / 70 - 4, 3) < -0.06f) continue;   // reefs come in patches, none in the harbour
                float big = MathF.Min(1.3f + 2.1f * MathF.Pow(r.Next(), 1.5f), (-y - 1.4f) / 1.1f), yaw = r.Range(0, Num.Tau), tall = r.Range(0.75f, 1.35f); if (big < 0.7f) continue;
                Rocks.Add(new Rock(x, y, z, yaw, big, tall, r.Next())); dice.Add(r);
            }
    }
    /// <summary>Everything that grows: slow (a third of a second), touches nothing else, so another thread may do it. Once.</summary>
    public Reef Dress() { lock (dice) { if (Pieces.Count == 0) { for (int i = 0; i < Rocks.Count; i++) Head(i); Weeds(); } } return this; }
    /// <summary>What grows in the sand where no reef stands: kelp in woods that reach almost to the surface, sea grass in meadows in the shallows.</summary>
    void Weeds()
    {
        foreach (var (kind, space, from, to) in new[] { (Kind.Kelp, 2.3f, 5f, 22f), (Kind.Grass, 1.05f, 2.6f, 10f) })
        {
            int n = (int)(isle.Half / space); for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++)
                {
                    var r = new Rng((uint)(seed * 31 + (int)kind * 7907 + (i + 4096) * 73856093 + (j + 4096) * 19349663)); if (r.Chance(0.2f)) continue; float x = (i + r.Next()) * space, z = (j + r.Next()) * space, y = isle.HeightAt(x, z); if (y > -from || y < -to || isle.Harbour(MathF.Atan2(z, x)) > 0.2f) continue;
                    if (noise.Fbm(x / 70 + 11, z / 70 - 4, 3) > -0.10f) continue; float patch = kind == Kind.Kelp ? noise.Fbm(x / 60 - 13, z / 60 + 2, 3) - 0.12f : noise.Fbm(x / 30 + 5, z / 30 + 9, 3); if (patch < 0.12f * r.Next()) continue;   // the woods thin out at their edge
                    Pieces.Add(kind == Kind.Kelp ? new Piece(kind, x, y - 0.05f, z, r.Range(0, Num.Tau), r.Range(0.8f, 1.25f), MathF.Min(14, (-y - 0.7f) * r.Range(0.6f, 0.97f)), r.Next()) : new Piece(kind, x, y - 0.03f, z, r.Range(0, Num.Tau), r.Range(0.8f, 1.5f), r.Range(0.7f, 1.2f), r.Next()));
                }
        }
    }
    void Head(int id)
    {
        var k0 = Rocks[id]; var r = dice[id]; float x = k0.X, y = k0.Y, z = k0.Z, big = k0.Size, tall = k0.Tall, c = MathF.Cos(k0.Yaw), s = MathF.Sin(k0.Yaw);
        Pieces.Add(new Piece(Kind.Head, x, y, z, k0.Yaw, big, tall, k0.Tint, id)); int n = (int)(8 + 4.6f * big * big);
        for (int i = 0; i < n; i++)
        {   // a spiral with some disorder: they crowd, but none stands in another
            float d = 0.93f * MathF.Sqrt((i + 0.6f) / n), a = i * 2.39996f + 0.5f * r.Next(), hx = MathF.Cos(a) * d, hz = MathF.Sin(a) * d, q = r.Next() * all; var m = Mix[0]; foreach (var k in Mix) { q -= k.share; if (q <= 0) { m = k; break; } }
            Pieces.Add(new Piece(m.kind, x + (hx * c + hz * s) * big, y + HeadY(hx, hz) * tall * big - 0.05f, z + (hz * c - hx * s) * big, r.Range(0, Num.Tau), Num.Lerp(m.small, m.big, MathF.Pow(r.Next(), 1.4f)), r.Range(0.8f, 1.15f), r.Next(), id));
        }
        for (int i = 0; i < 7; i++) { float a = r.Range(0, Num.Tau), d = big * r.Range(0.95f, 1.6f), px = x + MathF.Cos(a) * d, pz = z + MathF.Sin(a) * d, u = r.Next(); Pieces.Add(new Piece(Kind.Rubble, px, isle.HeightAt(px, pz) + 0.02f, pz, r.Range(0, Num.Tau), 0.12f + 0.4f * u * u, 1, r.Next(), id)); }
    }
}
