using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Makes plants out of a few numbers: points, normals, colours and corners, without an engine and without knowing what they are for. The same numbers give the same plant on every PC. Limbs grow in sections that wander and strive upward, leaves only sit where a limb ends
/// (the idea of EZ-Tree by Daniel Greenheck, MIT, github.com/dgreenheck/ez-tree, written anew for a few hundred triangles). Metres; the foot stands at 0, 0, 0.
/// Each corner carries four numbers (Extra) for the shader that turns the leaves to the eye:
/// wood: 0 (0.2 a birch's bark, 0.4 raw wood), how far out on its limb 0..1, number of its clump, 0;
/// leaf card: 1 oak or 1.5 small leaves, + 0.01 x number of its clump, half its size, corner u, v (the normal is the way out of the crown);
/// bough: 2, half its width with sign, place along it, slope; spray of a fir: 2.3 + 0.01 x number of its bough, then as a leaf card; heart of a crown: 3, 0, 0, 0.
/// A second four (Along): the way the twig on a card grows (0, 0, 0: the card has none and turns as it likes) and how far out on its limb it hangs.
/// With the number of its clump a shader can push every clump in and out for each tree: one mesh, many shapes.</summary>
public sealed class Plant
{
    public readonly List<V> Points = new(), Normals = new(), Colours = new(); public readonly List<(float X, float Y, float Z, float W)> Extra = new();
    /// <summary>For a step between two levels nobody sees: what becomes of a leaf card or bough before the next rougher mesh takes over. Grow: its width there against here, 0 it is gone; At: at which size on the screen that is (points a metre of the plant), 0: it never changes.</summary>
    public readonly List<(float Grow, float At)> Step = new(); float grow = 1, stepAt; public readonly List<(V Way, float Out)> Along = new(); V way; float hangs;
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
        /// <summary>Side branches on a limb, sprays of leaves on each, how much they hang.</summary>
        public int Sides2 { get; init; } = 6; public int Sprays { get; init; } = 5; public float Weep { get; init; } /// <summary>Length of the side branches and half the size of a spray, against Clump: long and small lets the sky through.</summary>
        public float Spread { get; init; } = 2.1f; public float Leafy { get; init; } = 0.22f;
        public int Speck { get; init; } = 9; public float Tall { get; init; } = 7.3f;
    }
    public static readonly Numbers OakTree = new(5, 1, 5.1f, 0.30f, 0.12f, 0.5f, 7, 1.75f, 0.85f, 1.12f, 0.45f, 0.05f, 210, 84, 1, 0, 0x4d4a44, 0x2c3a22, new uint[] { 0x586b39, 0x4c6133, 0x63743f, 0x465a31 }) { Core = 0 };
    /// <summary>Two more builds of a broadleaf tree for streets and parks: a tall oval one, and one whose limbs rise like a vase. As high as the oak, with the same stem.</summary>
    public static readonly Numbers OvalTree = OakTree with { Seed = 12, Cards = 205, Trunk = 5.9f, Fork = 0.36f, Limbs = 8, Reach = 1.35f, Rise = 1.1f, Clump = 1.0f, Slim = 0.5f, Sides2 = 5, Sprays = 5 }, VaseTree = OakTree with { Seed = 29, Fork = 0.44f, Limbs = 7, Reach = 1.6f, Rise = 1.5f, Clump = 1.05f, Slim = 0.1f };
    /// <summary>Height on the screen, in points, down to which the meshes 0 (Close, detail -1), 1 (Near, detail 0) and 2 (Mid, detail 1) are used.</summary>
    public const float Close = 170, Near = 80, Mid = 24;
    public static readonly Numbers BirchTree = new(3, 1, 3.7f, 0.085f, 0.03f, 0.42f, 8, 0.72f, 0.75f, 0.52f, 0.75f, 0.16f, 130, 48, 1.5f, 0.2f, 0xb4b1a8, 0x4a5a2c, new uint[] { 0x74854a, 0x687c43, 0x808e50 }) { Speck = 7, Tall = 4.3f, Core = 0, Sides = 5, LimbSides = 3, Gnarl = 0.1f, Big = 1.1f, Sides2 = 5, Sprays = 4, Weep = 0.75f, Spread = 1.7f, Leafy = 0.245f };

    const float Tau = 2 * MathF.PI; static float Lerp(float a, float b, float t) => a + (b - a) * t;
    struct Throw { uint s; public Throw(uint x) { s = x; } public float Next() { s = s * 1664525 + 1013904223; return s / 4294967296f; } public float Way() => 2 * Next() - 1; }
    static float Linear(uint c) { float v = c / 255f; return v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f); }
    public static V Hex(uint h) => new(Linear(h >> 16 & 255), Linear(h >> 8 & 255), Linear(h & 255));
    void Add(V p, V n, V c, float a, float b = 0, float d = 0, float e = 0) { Points.Add(p); Normals.Add(n); Colours.Add(c); Extra.Add((a, b, d, e)); Step.Add((grow, stepAt)); Along.Add((way, hangs)); }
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
    /// <summary>Leaves on a twig: its middle, the way it grows, half its size, number of its limb, how far out that limb it hangs.</summary>
    readonly record struct Spray(V P, V Way, float H, int Id, float Out); readonly List<Spray> sprays = new();
    /// <summary>A branch with its side branches; the sprays sit on both sides of each and at its end. a to b: the piece of limb they grow from (o0, o1: how far out its ends are), len: their length, h: half the size of a spray, hang: how much they weep, thick: radius of the wood, 0: none is drawn.</summary>
    void Ramify(ref Throw r, V a, V b, float o0, float o1, int id, int sides, int each, float len, float h, float hang, float thick, V wood, float bark, bool ends = true, float flat = 0.45f)
    {
        var d = Unit(b - a); var x = Unit(V.Cross(d, MathF.Abs(d.Y) > 0.9f ? V.Right : V.Up)); var z = V.Cross(x, d); float turn = r.Next() * Tau;
        for (int i = 0; i < sides + (ends ? 1 : 0); i++)
        {
            bool tip = i == sides; float t = tip ? 1 : Lerp(0.28f, 1, (i + r.Next()) / sides), w = turn + i * 2.39996f; var from = V.Mix(a, b, t); float o = Lerp(o0, o1, t), l = len * (tip ? 1 : Lerp(0.95f, 0.7f, t)) * (0.55f + 0.95f * r.Next() * r.Next() + 0.25f * r.Next());
            var go = tip ? Unit(d + new V(0.25f * r.Way(), 0.2f * r.Next() - 0.3f * hang, 0.25f * r.Way())) : Unit(d * (0.5f + 0.4f * r.Next()) + (x * MathF.Cos(w) + z * MathF.Sin(w)) * 0.95f + new V(0, 0.28f - 0.6f * hang, 0)); if (!tip) go = Unit(go * new V(1, flat, 1)); /* side branches spread level: tiers of leaves with air between them, no balls */ var end = from + go * l;
            if (thick > 0) { hangs = o; Tube(from, end, thick * (1 - 0.4f * t), 0.25f * thick, wood, 3, bark, 0.75f, 0.5f, o, o, id); }
            var side = Unit(V.Cross(go, MathF.Abs(go.Y) > 0.9f ? V.Right : V.Up));
            for (int k = 0; k < each; k++) { bool last = k == each - 1; float u = last ? 1 : 0.3f + 0.62f * (k + 0.5f * r.Next()) / (each - 1); var way = last ? go : go * 0.6f + side * ((k & 1) == 0 ? 0.75f : -0.75f); way = Unit(way + new V(0.25f * r.Way(), 0.12f + 0.16f * r.Way() - 0.9f * hang, 0.25f * r.Way())); float q = h * (0.78f + 0.44f * r.Next()); sprays.Add(new(V.Mix(from, end, u) + way * (q * (last ? 0.55f : 0.8f)), way, q, id, o)); }
        }
    }
    /// <summary>The sprays as cards, the first of them on every level and the fewer the larger. The order goes round the limbs, so that a few still show the whole crown. three: one triangle each, for the pointed ones of a fir.</summary>
    void Foliage(uint seed, V mid, float r, float ry, uint[] greens, int cards, float leaf, int next, float at, bool three = false, float flat = 1)
    {
        var dice = new Throw(seed * 6007 + 11); var l = new List<(Spray S, int Turn, float Rank)>(); foreach (var q in sprays) l.Add((q, 0, dice.Next())); l.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : a.S.P.Y.CompareTo(b.S.P.Y)); var had = new Dictionary<int, int>(); for (int i = 0; i < l.Count; i++) { had.TryGetValue(l[i].S.Id, out int k); had[l[i].S.Id] = k + 1; l[i] = (l[i].S, k, l[i].Rank); }
        l.Sort((a, b) => a.Turn != b.Turn ? a.Turn.CompareTo(b.Turn) : a.Rank.CompareTo(b.Rank)); int n = Math.Min(l.Count, cards); float big = MathF.Sqrt(l.Count / (float)n), wider = next > 0 ? MathF.Sqrt(n / (float)Math.Min(n, next)) : 1;
        // how much hangs over each spray: what lies under others is dark, whatever is on top or at the rim is light, so that a crown has masses and hollows
        var under = new float[n]; for (int i = 0; i < n; i++) { var a = l[i].S.P; float sum = 0; foreach (var o in sprays) { float up = o.P.Y - a.Y, x = o.P.X - a.X, z = o.P.Z - a.Z, dd = x * x + z * z, wide = o.H + 0.25f * MathF.Max(0, up); if (up > 0.05f && dd < 4 * wide * wide) sum += MathF.Exp(-dd / (wide * wide)) * MathF.Exp(-0.45f * up); } under[i] = 1 / (1 + 0.55f * sum); }
        for (int i = 0; i < n; i++)
        {
            var q = l[i].S; var g = Div(q.P - mid, new V(r, ry, r)); float gl = MathF.Max(0.05f, g.Length); var d = Unit(g * (0.9f / gl) * new V(1, flat, 1) + q.Way * (three ? 0.3f : 0.1f) + new V(0, 0.15f, 0)); if (next > 0) { grow = i < next ? wider : 0; stepAt = at; } way = q.Way; hangs = q.Out; float tone = dice.Next();
            float hue = dice.Next(); var k = (three ? Hex(greens[q.Id % greens.Length]) : V.Mix(Hex(greens[q.Id % greens.Length]), Hex(greens[(q.Id + 1 + (int)(hue * 1.99f)) % greens.Length]), 0.6f * hue) * (hue < 0.3f ? new V(0.8f, 0.92f, 1.1f) : hue > 0.72f ? new V(1.28f, 1.1f, 0.72f) : new V(1, 1, 1))) /* three tones in one crown: bluish, plain, young yellowish leaves */ * ((three ? (0.26f + 0.72f * MathF.Min(1, gl * gl)) * (0.74f + 0.26f * Math.Clamp((g.Y + 0.8f) / 1.2f, 0, 1)) : (0.7f + 0.3f * MathF.Min(1, gl)) * (0.46f + 0.68f * under[i])) * (0.9f + 0.1f * tone + 0.1f * dice.Next())); float h = q.H * big, kind = leaf + 0.01f * q.Id;
            if (!three) { Card(q.P, d, h, k, kind); continue; }
            var a = Unit(V.Cross(MathF.Abs(d.Y) > 0.9f ? V.Right : V.Up, d)); var b = V.Cross(d, a); void P(float u, float w) => Add(q.P + (a * u + b * w) * h, d, k, kind, h, u, w); P(-1.3f, -1); P(1.3f, -1); P(0, 1.1f);
        }
        grow = 1; stepAt = 0; way = V.Zero; hangs = 0;
    }
    void Heart(V mid, float r, float ry, V k, int g, int hs)
    {
        V S(int i, int j) { float th = j * (0.5f * Tau) / hs, ph = i % g * Tau / g; return new V(MathF.Sin(th) * MathF.Cos(ph), MathF.Cos(th), MathF.Sin(th) * MathF.Sin(ph)); } void P(V d) => Add(mid + d * new V(r, ry, r), d, k * (0.9f + 0.2f * d.Y), 3);
        for (int j = 0; j < hs; j++) for (int i = 0; i < g; i++) { if (j > 0) { P(S(i, j)); P(S(i + 1, j)); P(S(i, j + 1)); } if (j < hs - 1) { P(S(i + 1, j)); P(S(i + 1, j + 1)); P(S(i, j + 1)); } }
    }
    /// <summary>A broadleaf tree. detail -1: from close by, with all its branches, 0: from near, 1: from afar, 2: a few triangles for the horizon. cards: another number of leaf cards than the recipe says.</summary>
    public static Plant Tree(in Numbers q, int detail, int cards = 0)
    {
        float tall = q.Tall;
        var m = new Plant(); var r = new Throw(q.Seed * 7919 + 17); var wood = Hex(q.Wood); float age = Math.Clamp(q.Age, 0.2f, 1.5f), foot = q.Foot * MathF.Min(1, 0.45f + 0.55f * age);
        const int S = 3; Span<V> stem = stackalloc V[S + 1]; Span<float> thick = stackalloc float[S + 1]; float wx = 0, wz = 0; stem[0] = V.Zero; thick[0] = foot; for (int i = 1; i <= S; i++) { wx += q.Gnarl * r.Way(); wz += q.Gnarl * r.Way(); stem[i] = stem[i - 1] + new V(wx, 1, wz) * (q.Trunk / S); thick[i] = Lerp(foot, q.Tip, i / (float)S); }
        if (detail <= 0) { for (int i = 0; i < S; i++) m.Tube(stem[i], stem[i + 1], thick[i], thick[i + 1], wood, q.Sides, q.Bark); m.Tube(new V(0, -0.05f * foot, 0), stem[1] * (foot * 1.8f / stem[1].Y), foot * 1.65f, foot * 0.98f, wood, q.Sides, q.Bark); } else { int w = detail == 1 ? 4 : 3; m.Tube(stem[0], stem[S], thick[0], thick[S], wood, w, q.Bark); }
        for (int i = 0; i < S; i++) m.Limbs.Add(new(stem[i], stem[i + 1], thick[i], thick[i + 1], 0)); var tufts = m.Tufts; int limbs = Math.Max(3, (int)(q.Limbs * MathF.Min(1, 0.4f + 0.6f * age) + 0.5f)); float turn = r.Next() * Tau; var own = new Throw(q.Seed * 104729 + 5); /* dice of its own: the limbs of a thing that falls and weighs stay where they were */ float half = q.Leafy * q.Clump * q.Big;
        for (int i = 0; i < limbs; i++)
        {
            float t = (i + 0.5f) / limbs, along = q.Fork + (0.97f - q.Fork) * t, a = turn + i * 2.39996f + 0.5f * r.Way(), at = along * S; int s = Math.Min(S - 1, (int)at); var from = V.Mix(stem[s], stem[s + 1], at - s); float len = q.Reach * (1 - q.Slim * t) * (0.8f + 0.4f * r.Next()), up = q.Rise * (0.45f + 1.1f * t);
            var d = Unit(new V(MathF.Cos(a), 0.55f * up, MathF.Sin(a))); var knee = from + d * (0.5f * len); d = Unit(d + new V(0.2f * r.Way(), 0.7f * up + 0.1f, 0.2f * r.Way())); var end = knee + d * (0.62f * len);
            { float r0 = 0.62f * Lerp(thick[s], thick[s + 1], at - s); m.Limbs.Add(new(from, knee, r0, 0.62f * r0, i + 1)); m.Limbs.Add(new(knee, end, 0.62f * r0, 0.2f * r0, i + 1)); }
            if (detail == 0 && q.LimbSides > 0 || detail < 0) { float r0 = 0.62f * Lerp(thick[s], thick[s + 1], at - s), out1 = 0.45f; int ls = detail < 0 ? 4 : q.LimbSides; m.Tube(from, knee, r0, 0.62f * r0, wood, ls, q.Bark, 0.9f, 0.8f, 0, out1, i + 1); m.Tube(knee, end, 0.62f * r0, 0.2f * r0, wood, ls, q.Bark, 0.8f, 0.6f, out1, 1, i + 1); }
            { float cl = q.Clump * (1 - 0.25f * q.Slim * t), w = detail < 0 ? 0.3f * 0.62f * Lerp(thick[s], thick[s + 1], at - s) : 0; m.Ramify(ref own, V.Mix(from, knee, 0.45f), knee, 0.2f, 0.45f, i + 1, 2, q.Sprays, cl * q.Spread * 0.75f, half, q.Weep, w, wood, q.Bark, false); m.Ramify(ref own, knee, end, 0.45f, 1, i + 1, q.Sides2 - 2, q.Sprays, cl * q.Spread, half, q.Weep, w, wood, q.Bark); }
            tufts.Add(new Tuft(end - new V(0, q.Droop, 0), q.Clump * (1 - 0.25f * q.Slim * t) * (0.85f + 0.35f * r.Next()), i + 1));
        }
        m.Ramify(ref own, stem[S] - new V(0, 0.3f * q.Clump, 0), stem[S] + new V(0, 0.45f * q.Clump, 0), 0, 0, 0, q.Sides2, q.Sprays, q.Clump * q.Spread * 0.7f, half, 0.6f * q.Weep, detail < 0 ? 0.45f * q.Tip : 0, wood, q.Bark);
        tufts.Add(new Tuft(stem[S] + new V(0, 0.55f * q.Clump, 0), q.Clump * 0.95f, 0)); float low = 1e9f, high = -1e9f, wide = 0; foreach (var b in tufts) { low = MathF.Min(low, b.P.Y - 0.86f * b.R); high = MathF.Max(high, b.P.Y + 0.86f * b.R); wide = MathF.Max(wide, MathF.Sqrt(b.P.X * b.P.X + b.P.Z * b.P.Z) + b.R); }
        var mid = new V(stem[2].X, 0.5f * (low + high), stem[2].Z); float ry = 0.5f * (high - low); if (q.Core > 0 && detail < 2) m.Heart(mid, wide * q.Core, ry * q.Core, Hex(q.Heart), 5, 3);
        m.Foliage(q.Seed, mid, wide, ry, q.Greens, cards > 0 ? cards : detail < 0 ? 9999 : detail == 0 ? q.Cards : detail == 1 ? q.Far : q.Speck, q.Leaf, next: detail < 0 ? q.Cards : detail == 0 ? q.Far : detail == 1 ? q.Speck : 0, at: At(detail) / tall); return m;
    }
    static float At(int detail) => detail < 0 ? Close : detail == 0 ? Near : Mid;
    static readonly uint[] Hedge = { 0x4c6236, 0x587040, 0x425731 };
    /// <summary>A bush, 1.3 m: clumps on the ground, no stem.</summary>
    public static Plant Bush(int detail)
    {
        var m = new Plant(); var r = new Throw(7 * 6007 + 11); var tufts = new List<Tuft>(); const float R = 0.86f, Y = 0.5f, Ry = 0.62f; for (int i = 0; i < 7; i++) { float u = 0.9f - 1.05f * (i + 0.5f) / 7, a = i * 2.39996f + r.Next() * 0.9f, h = MathF.Sqrt(MathF.Max(0, 1 - u * u)), q = 0.5f + 0.24f * r.Next(); tufts.Add(new Tuft(new V(MathF.Cos(a) * h * R * q, Y + u * Ry * (0.52f + 0.2f * r.Next()), MathF.Sin(a) * h * R * q), R * 0.48f * (0.75f + 0.5f * r.Next()), i)); }
        var own = new Throw(4711); var wood = Hex(0x55493c); foreach (var t in tufts) { var foot = new V(0.12f * t.P.X, 0, 0.12f * t.P.Z); if (detail < 0) { m.hangs = 1; m.Tube(foot, t.P, 0.022f, 0.012f, wood, 3, 0, 0.8f, 0.7f, 0, 1, t.Id); } m.Ramify(ref own, V.Mix(foot, t.P, 0.45f), t.P, 0.45f, 1, t.Id, 4, 4, 0.8f * t.R, 0.165f, 0.2f, detail < 0 ? 0.008f : 0, wood, 0); }
        if (detail < 2) m.Heart(new V(0, Y, 0), R * 0.34f, Ry * 0.31f, Hex(0x35472a), 5, 3); m.Foliage(7, new V(0, 0.42f, 0), R, 0.75f, Hedge, detail < 0 ? 9999 : detail == 0 ? 90 : detail == 1 ? 24 : 7, 1.5f, detail < 0 ? 90 : detail == 0 ? 24 : detail == 1 ? 7 : 0, At(detail) / 1.3f); return m;
    }
    static readonly uint[] Needle = { 0x3f5637, 0x374f36, 0x496039 }; static readonly V[] Fronds = { Hex(0x5f7a34), Hex(0x4f6a2e), Hex(0x72883f) };
    /// <summary>A fir, 10.4 m: whorls of boughs that hang below and rise above, a dark heart, a leader on top.</summary>
    public static Plant Fir(int detail)
    {
        var m = new Plant(); var r = new Throw(911); const float H = 10.3f, y0 = 0.7f; bool close = detail < 0; V wood = Hex(0x54483d);
        m.Tube(V.Zero, new V(0, H - 0.4f, 0), 0.25f, 0.02f, wood, close ? 7 : detail == 0 ? 5 : 3, 0, 1, 0.5f); if (!close) m.Tube(new V(0, y0 + 0.4f, 0), new V(0, H - 0.9f, 0), detail == 0 ? 0.5f : 0.6f, 0.02f, Hex(0x263527), 3, 3, 0.5f, 0.95f);
        // boughs in tiers, each a branch that hangs, lifts its end and carries flat side shoots; from afar the same shoots, fewer and larger
        const int most = 66; for (int i = 0; i < most; i++)
        {
            float t = MathF.Pow((i + 0.5f) / most, 1.2f), y = y0 + (H - y0 - 0.5f) * t, wide = (2.75f * MathF.Pow(1 - t, 0.85f) + 0.16f) * (t < 0.05f ? 0.85f : 1), l = wide * (0.72f + 0.42f * r.Next()), az = i * 2.39996f + 0.6f * r.Next(), s0 = -0.42f + 0.95f * t + 0.12f * r.Way(), bend = 0.2f - 0.08f * t; int id = i + 1;
            V Go(float u) => new(MathF.Sin(az) * l * u, y + l * (s0 * u + bend * u * u), MathF.Cos(az) * l * u); V Way(float u) => Unit(new V(MathF.Sin(az), s0 + 2 * bend * u, MathF.Cos(az))); var side = new V(MathF.Cos(az), 0, -MathF.Sin(az));
            if (close) { m.Tube(Go(0), Go(0.55f), 0.02f + 0.012f * l, 0.012f + 0.006f * l, wood, 3, 0, 0.8f, 0.6f, 0, 0.55f, id); if (l > 0.9f) m.Tube(Go(0.55f), Go(0.95f), 0.012f + 0.006f * l, 0.008f, wood, 3, 0, 0.6f, 0.5f, 0.55f, 0.95f, id); }
            float h = 0.25f + 0.14f * l; int n = Math.Max(2, (int)(l / 0.34f)); m.sprays.Add(new(Go(1) - Way(1) * (0.35f * h), Way(1), h, id, 0.9f));
            for (int k = 0; k < n; k++) { float u = 0.12f + 0.76f * (k + 0.3f * r.Next()) / n; var way = Unit(Way(u) * 0.75f + side * (((k & 1) == 0 ? 0.8f : -0.8f) * (0.8f + 0.4f * r.Next())) + new V(0, -0.22f + 0.2f * r.Way(), 0)); float q = h * (1.12f - 0.35f * u) * (0.85f + 0.3f * r.Next()); m.sprays.Add(new(Go(u) + way * (0.75f * q), way, q, id, u)); }
        }
        m.sprays.Add(new(new V(0, H - 0.3f, 0), V.Up, 0.42f, 0, 0)); int N(int d) => d < 0 ? 9999 : d == 0 ? 180 : d == 1 ? 48 : 14;
        m.Foliage(911, new V(0, 4.2f, 0), 2.7f, 6.4f, Needle, N(detail), 2.3f, detail < 2 ? N(detail + 1) : 0, At(detail) / 10.4f, true, 0.35f); return m;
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
