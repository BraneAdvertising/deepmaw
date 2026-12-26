using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Makes plants out of a few numbers: points, normals, colours and corners, without an engine and without knowing what they are for. The same numbers give the same plant on every PC. Limbs grow in sections that wander and strive upward, leaves only sit where a limb ends
/// (the idea of EZ-Tree by Daniel Greenheck, MIT, github.com/dgreenheck/ez-tree, written anew for a few hundred triangles). Metres; the foot stands at 0, 0, 0.
/// Each corner carries four numbers (Extra) for the shader that turns the leaves to the eye:
/// wood: 0 (0.2 a birch's bark, 0.4 raw wood), how far out on its limb 0..1, number of its clump, 0;
/// leaf card: 1 oak or 1.5 small leaves, + 0.01 x number of its clump, half its size, corner u, v (the normal is the way out of the crown);
/// bough: 2, half its width with sign, place along it, slope; heart of a crown: 3, 0, 0, 0.
/// With the number of its clump a shader can push every clump in and out for each tree: one mesh, many shapes.</summary>
public sealed class Plant
{
    public readonly List<V> Points = new(), Normals = new(), Colours = new(); public readonly List<(float X, float Y, float Z, float W)> Extra = new();
    /// <summary>For a step between two levels nobody sees: what becomes of a leaf card or bough before the next rougher mesh takes over. Grow: its width there against here, 0 it is gone; At: at which size on the screen that is (points a metre of the plant), 0: it never changes.</summary>
    public readonly List<(float Grow, float At)> Step = new(); float grow = 1, stepAt;
    public int Triangles => Points.Count / 3;

    /// <summary>What a broadleaf tree is made of. Seed: its dice. Age: 1 grown; a young one has a thinner stem and fewer limbs, the size is the caller's. Trunk: height up to which the stem goes, Foot and Tip its radii; Fork: from which share of the stem limbs grow; Reach: how far they go, Rise: how steeply; Clump: size of the leaves at a limb's end;
    /// Slim: 1 round, below 1 the limbs get shorter towards the top; Droop: how far the clumps hang below the limb's end; Cards and Far: leaf cards from near and from afar; Leaf: 1 oak, 1.5 small.</summary>
    public readonly record struct Numbers(uint Seed, float Age, float Trunk, float Foot, float Tip, float Fork, int Limbs, float Reach, float Rise, float Clump, float Slim, float Droop, int Cards, int Far, float Leaf, float Bark, uint Wood, uint Heart, uint[] Greens)
    {
        /// <summary>Radius of the dark heart that fills the crown, as a share of Reach; 0: none.</summary>
        public float Core { get; init; } = 0.42f; /// <summary>Size of a leaf card against what covers the crown once.</summary>
        public float Big { get; init; } = 1; /// <summary>Sides of the stem and of a limb from near.</summary>
        public int Sides { get; init; } = 6; public int LimbSides { get; init; } = 3; /// <summary>How crooked the stem is.</summary>
        public float Gnarl { get; init; } = 0.12f; /// <summary>Leaf cards of the roughest level, and the height by which the levels are chosen.</summary>
        public int Speck { get; init; } = 9; public float Tall { get; init; } = 7.3f;
    }
    public static readonly Numbers OakTree = new(5, 1, 5.1f, 0.30f, 0.12f, 0.5f, 7, 1.75f, 0.85f, 1.12f, 0.45f, 0.05f, 103, 48, 1, 0, 0x4d4a44, 0x2c3a22, new uint[] { 0x586b39, 0x4c6133, 0x63743f, 0x465a31 }) { Core = 0 };
    /// <summary>Height on the screen, in points, at which the first and the second rougher mesh take over.</summary>
    public const float Near = 80, Mid = 24;
    public static readonly Numbers BirchTree = new(3, 1, 3.7f, 0.085f, 0.03f, 0.42f, 8, 0.72f, 0.75f, 0.52f, 0.75f, 0.16f, 70, 30, 1.5f, 0.2f, 0xb4b1a8, 0x4a5a2c, new uint[] { 0x74854a, 0x687c43, 0x808e50 }) { Speck = 7, Tall = 4.3f, Core = 0, Sides = 5, LimbSides = 0, Gnarl = 0.1f, Big = 1.1f };

    const float Tau = 2 * MathF.PI; static float Lerp(float a, float b, float t) => a + (b - a) * t;
    struct Throw { uint s; public Throw(uint x) { s = x; } public float Next() { s = s * 1664525 + 1013904223; return s / 4294967296f; } public float Way() => 2 * Next() - 1; }
    static float Linear(uint c) { float v = c / 255f; return v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f); }
    public static V Hex(uint h) => new(Linear(h >> 16 & 255), Linear(h >> 8 & 255), Linear(h & 255));
    void Add(V p, V n, V c, float a, float b = 0, float d = 0, float e = 0) { Points.Add(p); Normals.Add(n); Colours.Add(c); Extra.Add((a, b, d, e)); Step.Add((grow, stepAt)); }
    static V Unit(V v) => v.Unit; static V Div(V a, V b) => new(a.X / b.X, a.Y / b.Y, a.Z / b.Z);

    /// <summary>A pipe along a way: from a to b, with a radius and a shade at each end; o0, o1: how far out on limb number id its ends are.</summary>
    void Tube(V a, V b, float r0, float r1, V k, int seg, float kind = 0, float s0 = 1, float s1 = 1, float o0 = 0, float o1 = 0, int id = 0)
    {
        var d = Unit(b - a); var x = Unit(V.Cross(d, MathF.Abs(d.Y) > 0.9f ? V.Right : V.Up)); var z = V.Cross(x, d);
        for (int i = 0; i < seg; i++) { float p = i * Tau / seg, q = (i + 1) % seg * Tau / seg; V u = x * MathF.Cos(p) + z * MathF.Sin(p), w = x * MathF.Cos(q) + z * MathF.Sin(q), k0 = k * s0, k1 = k * s1; Add(a + u * r0, u, k0, kind, o0, id); Add(b + u * r1, u, k1, kind, o1, id); Add(b + w * r1, w, k1, kind, o1, id); Add(a + u * r0, u, k0, kind, o0, id); Add(b + w * r1, w, k1, kind, o1, id); Add(a + w * r0, w, k0, kind, o0, id); }
    }
    void Bough(float az, float y, float L, float s0, float k, float w, V col, float sh, int segs, float r0 = 0.05f, float ny = 0.5f)
    {
        float dx = MathF.Sin(az), dz = MathF.Cos(az); var nn = Unit(new V(dx, ny, dz));
        void P(float t, float e, float q) { float r = r0 + L * t, h = y + L * (s0 * t + k * t * t), hw = w * q; Add(new V(dx * r - dz * hw * e, h, dz * r + dx * hw * e), nn, col * (sh * (0.5f + 0.62f * t)), 2, hw * e, t, s0 + 2 * k * t); }
        if (segs == 1) { P(0, -1, 1.12f); P(0, 1, 1.12f); P(1.08f, 1, 1e-4f); } else { P(0, -1, 1); P(0, 1, 1); P(0.5f, 1, 1); P(0, -1, 1); P(0.5f, 1, 1); P(0.5f, -1, 1); P(0.5f, -1, 1); P(0.5f, 1, 1); P(1.08f, 1, 1e-4f); }
    }
    void Card(V p, V d, float h, V k, float kind)
    {
        var a = Unit(V.Cross(MathF.Abs(d.Y) > 0.9f ? V.Right : V.Up, d)); var b = V.Cross(d, a); void P(float u, float w) => Add(p + (a * u + b * w) * h, d, k, kind, h, u, w); P(-1, -1); P(1, -1); P(1, 1); P(-1, -1); P(1, 1); P(-1, 1);
    }
    /// <summary>A clump of leaves: its middle, its radius and its number.</summary>
    public readonly record struct Tuft(V P, float R, int Id);
    /// <summary>A piece of a limb: from, to, the radii there, and the number of the clump it carries.</summary>
    public readonly record struct Limb(V From, V To, float R0, float R1, int Id);
    /// <summary>What the plant is built of, for whoever wants its parts and not its picture (Recipes below).</summary>
    public readonly List<Limb> Limbs = new(); public List<Tuft> Tufts = new();
    /// <summary>Leaf cards over the outside of the clumps: the same places from near and from afar, fewer and larger ones there. mid, r, ry: middle and radii of the whole crown, for its light and dark.</summary>
    void Leaves(List<Tuft> all, V mid, float r, float ry, uint seed, uint[] greens, int cards, float big, float leaf, float flat = 0.86f, int next = 0, float at = 0)
    {
        var dice = new Throw(seed * 6007 + 11); var l = new List<(V p, V d, V g, float gl, int c)>(); var sq = new V(1, flat, 1);
        foreach (var b in all) for (int i = 0; i < 46; i++)
            {
                float uy = 1 - 2 * (i + 0.5f) / 46, a = i * 2.39996f + b.P.X, h = MathF.Sqrt(1 - uy * uy); var d = new V(MathF.Cos(a) * h, uy, MathF.Sin(a) * h); var p = b.P + d * (b.R * (0.62f + 0.5f * dice.Next())) * sq; bool hid = false; foreach (var e in all) if (e.Id != b.Id && Div(p - e.P, sq).Length < e.R * 0.7f) { hid = true; break; }
                var g = Div(p - mid, new V(r, ry, r)); float gl = g.Length; if (!hid && gl >= 0.42f) l.Add((p, d, g, gl, b.Id));
            }
        for (int i = l.Count - 1; i > 0; i--) { int j = (int)(dice.Next() * (i + 1)); (l[i], l[j]) = (l[j], l[i]); }
        int n = Math.Min(l.Count, cards); float h0 = big * r * 2.1f / MathF.Sqrt(n), wider = next > 0 ? MathF.Sqrt(n / (float)Math.Min(n, next)) : 1;
        for (int i = 0; i < n; i++) { var (p, d, g, gl, id) = l[i]; if (next > 0) { grow = i < next ? wider : 0; stepAt = at; } Card(p, Unit(d * 0.45f + g * (0.55f / gl) + new V(0, 0.12f, 0)), h0 * (0.74f + 0.5f * dice.Next()), Hex(greens[id % greens.Length]) * ((0.36f + 0.5f * MathF.Min(1, gl * gl) + 0.12f * MathF.Max(0, 0.5f + 0.5f * g.Y) /* dark towards the inside of the crown */) * (0.58f + 0.42f * Math.Clamp((d.Y + 0.75f) / 1.25f, 0, 1)) /* every clump dark below, or the crown is one pale ball */ * (0.86f + 0.28f * dice.Next())), leaf + 0.01f * id); }
        grow = 1; stepAt = 0;
    }
    void Heart(V mid, float r, float ry, V k, int g, int hs)
    {
        V S(int i, int j) { float th = j * (0.5f * Tau) / hs, ph = i % g * Tau / g; return new V(MathF.Sin(th) * MathF.Cos(ph), MathF.Cos(th), MathF.Sin(th) * MathF.Sin(ph)); } void P(V d) => Add(mid + d * new V(r, ry, r), d, k * (0.9f + 0.2f * d.Y), 3);
        for (int j = 0; j < hs; j++) for (int i = 0; i < g; i++) { if (j > 0) { P(S(i, j)); P(S(i + 1, j)); P(S(i, j + 1)); } if (j < hs - 1) { P(S(i + 1, j)); P(S(i + 1, j + 1)); P(S(i, j + 1)); } }
    }
    /// <summary>A broadleaf tree. detail 0: from near, 1: from afar, 2: a few triangles for the horizon. cards: another number of leaf cards than the recipe says.</summary>
    public static Plant Tree(in Numbers q, int detail, int cards = 0)
    {
        float tall = q.Tall;
        var m = new Plant(); var r = new Throw(q.Seed * 7919 + 17); var wood = Hex(q.Wood); float age = Math.Clamp(q.Age, 0.2f, 1.5f), foot = q.Foot * MathF.Min(1, 0.45f + 0.55f * age);
        const int S = 3; Span<V> stem = stackalloc V[S + 1]; Span<float> thick = stackalloc float[S + 1]; float wx = 0, wz = 0; stem[0] = V.Zero; thick[0] = foot; for (int i = 1; i <= S; i++) { wx += q.Gnarl * r.Way(); wz += q.Gnarl * r.Way(); stem[i] = stem[i - 1] + new V(wx, 1, wz) * (q.Trunk / S); thick[i] = Lerp(foot, q.Tip, i / (float)S); }
        if (detail == 0) { for (int i = 0; i < S; i++) m.Tube(stem[i], stem[i + 1], thick[i], thick[i + 1], wood, q.Sides, q.Bark); m.Tube(new V(0, -0.05f * foot, 0), stem[1] * (foot * 1.8f / stem[1].Y), foot * 1.65f, foot * 0.98f, wood, q.Sides, q.Bark); } else { int w = detail == 1 ? 4 : 3; m.Tube(stem[0], stem[S], thick[0], thick[S], wood, w, q.Bark); }
        for (int i = 0; i < S; i++) m.Limbs.Add(new(stem[i], stem[i + 1], thick[i], thick[i + 1], 0)); var tufts = m.Tufts; int limbs = Math.Max(3, (int)(q.Limbs * MathF.Min(1, 0.4f + 0.6f * age) + 0.5f)); float turn = r.Next() * Tau;
        for (int i = 0; i < limbs; i++)
        {
            float t = (i + 0.5f) / limbs, along = q.Fork + (0.97f - q.Fork) * t, a = turn + i * 2.39996f + 0.5f * r.Way(), at = along * S; int s = Math.Min(S - 1, (int)at); var from = V.Mix(stem[s], stem[s + 1], at - s); float len = q.Reach * (1 - q.Slim * t) * (0.8f + 0.4f * r.Next()), up = q.Rise * (0.45f + 1.1f * t);
            var d = Unit(new V(MathF.Cos(a), 0.55f * up, MathF.Sin(a))); var knee = from + d * (0.5f * len); d = Unit(d + new V(0.2f * r.Way(), 0.7f * up + 0.1f, 0.2f * r.Way())); var end = knee + d * (0.62f * len);
            { float r0 = 0.62f * Lerp(thick[s], thick[s + 1], at - s); m.Limbs.Add(new(from, knee, r0, 0.62f * r0, i + 1)); m.Limbs.Add(new(knee, end, 0.62f * r0, 0.2f * r0, i + 1)); }
            if (detail == 0 && q.LimbSides > 0) { float r0 = 0.62f * Lerp(thick[s], thick[s + 1], at - s), out1 = 0.45f; m.Tube(from, knee, r0, 0.62f * r0, wood, q.LimbSides, q.Bark, 0.9f, 0.8f, 0, out1, i + 1); m.Tube(knee, end, 0.62f * r0, 0.2f * r0, wood, q.LimbSides, q.Bark, 0.8f, 0.6f, out1, 1, i + 1); }
            tufts.Add(new Tuft(end - new V(0, q.Droop, 0), q.Clump * (1 - 0.25f * q.Slim * t) * (0.85f + 0.35f * r.Next()), i + 1));
        }
        tufts.Add(new Tuft(stem[S] + new V(0, 0.55f * q.Clump, 0), q.Clump * 0.95f, 0)); float low = 1e9f, high = -1e9f, wide = 0; foreach (var b in tufts) { low = MathF.Min(low, b.P.Y - 0.86f * b.R); high = MathF.Max(high, b.P.Y + 0.86f * b.R); wide = MathF.Max(wide, MathF.Sqrt(b.P.X * b.P.X + b.P.Z * b.P.Z) + b.R); }
        var mid = new V(stem[2].X, 0.5f * (low + high), stem[2].Z); float ry = 0.5f * (high - low); if (q.Core > 0 && detail < 2) m.Heart(mid, wide * q.Core, ry * q.Core, Hex(q.Heart), 5, 3);
        m.Leaves(tufts, mid, wide, ry, q.Seed, q.Greens, cards > 0 ? cards : detail == 0 ? q.Cards : q.Far, q.Big, q.Leaf, next: detail == 0 ? q.Far : detail == 1 ? q.Speck : 0, at: (detail == 0 ? Near : Mid) / tall); return m;
    }
    static readonly uint[] Hedge = { 0x4c6236, 0x587040, 0x425731 };
    /// <summary>A bush, 1.3 m: clumps on the ground, no stem.</summary>
    public static Plant Bush(int detail)
    {
        var m = new Plant(); var r = new Throw(7 * 6007 + 11); var tufts = new List<Tuft>(); const float R = 0.86f, Y = 0.5f, Ry = 0.62f; for (int i = 0; i < 7; i++) { float u = 0.9f - 1.05f * (i + 0.5f) / 7, a = i * 2.39996f + r.Next() * 0.9f, h = MathF.Sqrt(MathF.Max(0, 1 - u * u)), q = 0.5f + 0.24f * r.Next(); tufts.Add(new Tuft(new V(MathF.Cos(a) * h * R * q, Y + u * Ry * (0.52f + 0.2f * r.Next()), MathF.Sin(a) * h * R * q), R * 0.48f * (0.75f + 0.5f * r.Next()), i)); }
        if (detail < 2) m.Heart(new V(0, Y, 0), R * 0.34f, Ry * 0.31f, Hex(0x35472a), 5, 3); m.Leaves(tufts, new V(0, Y, 0), R, Ry, 7, Hedge, detail == 0 ? 62 : detail == 1 ? 18 : 7, 0.95f, 1.5f, next: detail == 0 ? 18 : detail == 1 ? 7 : 0, at: (detail == 0 ? Near : Mid) / 1.3f); return m;
    }
    static readonly V[] Needles = { Hex(0x3c5236), Hex(0x334a34), Hex(0x465c38) }, Fronds = { Hex(0x5f7a34), Hex(0x4f6a2e), Hex(0x72883f) };
    /// <summary>A fir, 10.4 m: whorls of boughs that hang below and rise above, a dark heart, a leader on top.</summary>
    public static Plant Fir(int detail)
    {
        var m = new Plant(); var r = new Throw(911); var g = Needles; if (detail > 1) { m.Tube(V.Zero, new V(0, 9.8f, 0), 0.95f, 0.02f, Hex(0x2b3d2c), 3, 3, 0.6f, 1); for (int i = 0; i < 5; i++) { float t = i / 5f, y = 1.4f + 8 * MathF.Pow(t, 0.9f), wide = 2.6f * MathF.Pow(1 - t * 0.9f, 0.86f); for (int k = 0; k < 4; k++) m.Bough(i * 2.39996f + k * Tau / 4, y, wide, -0.55f + t, 0.25f, MathF.Min(wide * 0.8f, 1.7f), g[(i + k) % 3], 0.78f + 0.4f * t, 1, 0.05f, 0.5f); } return m; }
        const float H = 10.3f, y0 = 0.9f; bool far = detail == 1; m.Tube(V.Zero, new V(0, H - 0.4f, 0), 0.25f, 0.02f, Hex(0x54483d), far ? 3 : 5, 0, 1, 0.5f); m.Tube(new V(0, y0, 0), new V(0, H - 0.9f, 0), far ? 0.6f : 0.5f, 0.02f, Hex(0x263527), 3, 3, 0.5f, 0.95f);   // the dark inside, in both: where only the rough one had it, a bare brown stem came out as he walked up
        // many narrow boughs of one triangle each, in whorls that lie in one another's gaps: three triangles a bough made few broad ones, like the teeth of a leaf
        const int most = 180; for (int i = 0; i < most; i++)
        {
            float t = MathF.Pow((i + 0.5f) / most, 1.35f), y = y0 + (H - y0 - 0.35f) * t, wide = (2.75f * MathF.Pow(1 - t, 0.8f) + 0.12f) * (t < 0.05f ? 0.8f : 1), tier = 0.5f + 0.5f * MathF.Cos(t * 15 * Tau), l = wide * (0.66f + 0.3f * tier + 0.26f * r.Next()), q = r.Next();   // tiers: long boughs and short ones between them
            bool stays = i % 4 == 1; float a = i * 2.39996f + 0.5f * r.Next(), lift = 0.12f * (r.Next() - 0.5f), tone = r.Next(), light = r.Next(), up = r.Next(), broad = MathF.Min(l * 0.28f, 0.72f) + 0.05f; if (far && !stays) continue; if (!far) { m.grow = stays ? 1.75f : 0; m.stepAt = Near / 10.4f; }
            m.Bough(a, y + lift, l, -0.5f + 0.95f * t + 0.22f * (q - 0.5f), 0.16f - 0.06f * t, far ? 1.75f * broad : broad, g[(int)(tone * 2.99f)], (0.62f + 0.3f * tier + 0.3f * t) * (0.8f + 0.4f * light), 1, 0.03f, 0.3f + 0.35f * up);
        }
        m.grow = 1; m.stepAt = 0;
        m.Bough(0.4f, H - 1, 0.13f, 8.4f, 0, 0.17f, g[2], 1.1f, 1, 0.01f, 1.2f); return m;
    }
    /// <summary>A palm, 8 m: a stem, a head of hanging fronds.</summary>
    public static Plant Palm(int detail)
    {
        var m = new Plant(); var r = new Throw(77); m.Tube(V.Zero, new V(0, 7, 0), 0.24f, detail > 1 ? 0.15f : 0.13f, Hex(0x7a6a52), detail > 1 ? 3 : 5);
        if (detail > 1) for (int i = 0; i < 7; i++) m.Bough(i * 2.39996f, 6.9f, 2.9f, 0.7f - 0.14f * i, -0.62f, 0.95f, Fronds[i % 3], 1.05f, 1, 0.02f, 1.1f); else for (int i = 0; i < 13; i++) m.Bough(i * 2.39996f, 6.9f, 2.7f + 0.7f * r.Next(), 0.75f - 0.075f * i, -0.62f, 0.62f, Fronds[i % 3], 0.95f + 0.2f * r.Next(), 2, 0.02f, 1.1f); return m;
    }
    /// <summary>What is left standing of a stem that broke 1 m above the ground, 1 m thick: bark outside, pale splinters that end at different heights, torn wood inside.</summary>
    public static Plant Stump(uint seed = 1)
    {
        var m = new Plant(); var r = new Throw(seed * 131 + 7); const int N = 8; V bark = Hex(0x5a544a), raw = Hex(0xc9a874), deep = Hex(0x8f6e45); Span<float> top = stackalloc float[N]; for (int i = 0; i < N; i++) top[i] = (i & 1) == 0 ? 0.95f + 0.45f * r.Next() : 0.62f + 0.2f * r.Next();
        V At(int i, float rad, float y) { float a = i % N * Tau / N; return new V(MathF.Cos(a) * rad, y, MathF.Sin(a) * rad); }
        for (int i = 0; i < N; i++)
        {
            int j = (i + 1) % N; V ni = At(i, 1, 0), nj = At(j, 1, 0), a0 = At(i, 0.82f, -0.1f), b0 = At(j, 0.82f, -0.1f), a1 = At(i, 0.5f, top[i]), b1 = At(j, 0.5f, top[j]), c = new V(0.06f, 0.5f, -0.04f);
            m.Add(a0, ni, bark, 0); m.Add(a1, ni, bark, 0); m.Add(b1, nj, bark, 0); m.Add(a0, ni, bark, 0); m.Add(b1, nj, bark, 0); m.Add(b0, nj, bark, 0); V n = Unit(new V(-ni.X - nj.X, 1.2f, -ni.Z - nj.Z)); m.Add(a1, n, raw, 0.4f); m.Add(c, n, deep, 0.4f); m.Add(b1, n, raw, 0.4f);
        }
        return m;
    }

    /// <summary>A broadleaf tree as a thing of parts: what it weighs, that it burns and floats, and where it breaks. (The picture for a shader that turns leaves to the eye is Tree above; Thing.Draw gives a plain one.)</summary>
    public static void Grow(Bench b, in Numbers grown)
    {
        var p = Tree(grown with { Seed = b.Thing.Seed, Age = 0.3f + 0.7f * b.Age }, 0, 1); var by = new Dictionary<int, Part>(); Part last = null; int n = 0;
        foreach (var l in p.Limbs) { if (last != null) b.On(l.Id == 0 ? last : by.TryGetValue(l.Id, out var own) ? own : by[0]); var part = b.Bar(l.Id == 0 ? "stem " + n++ : "limb " + l.Id, "wood", l.From, l.To, 0.5f * (l.R0 + l.R1), grown.Wood, l.Id == 0 ? 8 : 5); by[l.Id] = part; if (l.Id == 0) last = part; }
        foreach (var t in p.Tufts) { b.On(by.TryGetValue(t.Id, out var limb) ? limb : by[0]); b.Green("leaves " + t.Id, t.P, new V(t.R, 0.86f * t.R, t.R), 60, 0.16f, grown.Greens[t.Id % grown.Greens.Length]); }
    }
    /// <summary>The words for them.</summary>
    public static void AddRecipes() { Recipes.Add("oak", b => Grow(b, OakTree)); Recipes.Add("birch", b => Grow(b, BirchTree)); }
}
