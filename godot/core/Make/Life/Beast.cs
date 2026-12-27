using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>What a part is there for. A word such as "winged", "huge" or "striped" looks for a role, not for a name, and so works on every animal.</summary>
[Flags] public enum Role { None = 0, /* the body that everything hangs on */ Carries = 1, StandsOn = 2, Sees = 4, Bites = 8, CutsAir = 16, CutsWater = 32, Hears = 64, Grips = 128, Swings = 256, Covers = 512, Head = 1024, Neck = 2048, Steps = 4096 /* a piece of a leg */, Stabs = 8192 /* horn, tusk, claw */ }

public enum Way : byte { /* on legs under the body */ Walk, /* on legs that stand out to the side */ Sprawl, /* on its belly */ Slither, Fly, Swim }

/// <summary>A leg of four pieces: hip, two joints, ankle, and where it stands. All at rest, in the numbers of the animal.</summary>
public sealed class Leg
{
    public int[] Bones; public V[] At; /* five places */ public V Across; /* the way the joints turn about */ public float Side; /* 1 where x is above 0: its left when it looks along z */ public int Pair; /* 0 the last */ public float Off; /* when in the stride it comes down, for a walk */ public float Fold; /* which way the lower joint gives: 1 back, -1 forward */ public bool Sprawl;
    public V Sole => At[4];
    public float Length => (At[1] - At[0]).Length + (At[2] - At[1]).Length + (At[3] - At[2]).Length;
}

/// <summary>Bones that follow one another: neck, tail, trunk of an elephant, wing, snake.</summary>
public sealed class Row { public string Name; public int[] Bones; public Role Role; public float Side; }

/// <summary>A living thing: its parts, which bone each of them is, what it is there for, and the numbers of its gait.</summary>
public sealed class Beast
{
    public Thing Thing; public string Name; public Way Way; public Coat Coat; public readonly List<Leg> Legs = new(); public readonly List<Row> Rows = new();
    /// <summary>For every part: where it turns, the way its neighbour leaves it, over how many metres their skins run into each other (0: stiff), and its role.</summary>
    public readonly List<V> Joint = new(), Out = new(); public readonly List<float> Soft = new(); /* pieces that keep their own shape beside the one skin */ public readonly HashSet<int> Own = new(); public readonly List<Role> Roles = new();
    public float Middle; /* of a swimmer: the height about which it moves */ public int Root; /* the part the others hang on */
    /// <summary>Metres from the hip to the ground.</summary>
    public float Hip { get; internal set; }
    public float Length { get; internal set; } public float Span { get; internal set; }
    // ---- how it moves, all shares of its own measures
    /// <summary>Can it leave the ground: a trot and a gallop beside the walk. An elephant never does.</summary>
    public bool Runs = true; /* fore and hind leg of one side together: 0 the common walk, 1 a pace */ public float Pace; public float Nod = 0.06f, Waddle, Wave = 0.1f, Flex = 0.05f, Lift = 0.1f, FoldMost = 1.2f; public int Pairs; /* a fish beats its tail to the sides, a whale up and down */ public bool Sideways; public float Lighter = 1; /* its weight in flesh as a share of what it weighs: one of gold still moves like its kind */ public float Mass => Thing.Weight * Lighter; /* of a bird: how steeply its body stands, and how far its wing lies out when folded */ public float Lean, Flank; /* has wings and stays on the ground: a hen */ public bool Hen; public bool Angry; /* holds its head low and lashes its tail */
    public V Gape; /* the way the jaw turns about */
    /// <summary>It stands on a board with wheels: the parts that turn, and how large they are.</summary>
    public readonly List<int> Wheels = new(); public float Wheel;
    public Beast(string name) => Name = name;
    /// <summary>After its parts were stretched: the bones follow, and with them the gait.</summary>
    internal void Stretch(V k)
    {
        if (k == new V(1, 1, 1)) return; for (int i = 0; i < Joint.Count; i++) { Joint[i] = Joint[i] * k; Out[i] = (Out[i] * new V(1 / k.X, 1 / k.Y, 1 / k.Z)).Unit; Soft[i] *= MathF.Min(k.X, MathF.Min(k.Y, k.Z)); }
        foreach (var l in Legs) for (int i = 0; i < 5; i++) l.At[i] = l.At[i] * k; foreach (var l in Legs) if (l.Sprawl) l.Across = V.Cross(l.At[3] - l.At[0], V.Up).Unit; Hip *= k.Y; Middle *= k.Y; Length *= k.Z; Span *= k.X; Wheel *= k.Y; if (Thing.Pelt is { } skin) skin.K = skin.K * k;
    }

    /// <summary>For each point of a mesh of this animal at rest: a second bone that moves it, and how much (the first moves the rest).</summary>
    public (int Other, float Share)[] Bind(Mesh m)
    {
        var next = new List<int>[Thing.Parts.Count]; for (int i = 0; i < next.Length; i++) next[i] = new(); for (int i = 0; i < next.Length; i++) if (Soft[i] > 0 && Thing.Parts[i].Parent >= 0) next[Thing.Parts[i].Parent].Add(i);
        var o = new (int, float)[m.At.Count]; for (int k = 0; k < o.Length; k++)
        {
            int p = m.Of[k], who = p; float most = 0; V at = m.At[k]; if (m.Pelted && Thing.Pelt is { } skin && skin.Covers.Contains(p)) { o[k] = skin.Weigh(at, p); continue; } if (Soft[p] > 0 && Thing.Parts[p].Parent >= 0) { float w = 0.5f * (1 - Ease(V.Dot(at - Joint[p], Out[p]) / Soft[p])); if (w > most) { most = w; who = Thing.Parts[p].Parent; } }
            foreach (int c in next[p]) { float w = 0.5f * (1 - Ease(-V.Dot(at - Joint[c], Out[c]) / Soft[c])); if (w > most) { most = w; who = c; } } o[k] = (who, MathF.Min(0.5f, most));
        }
        return o; static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * (2 - x); }
    }
    /// <summary>The mesh as the bones stand now. to has the points of rest and keeps its lists.</summary>
    public static void Bend(Mesh rest, (int Other, float Share)[] bind, Pose[] now, V[] at, V[] normal)
    {
        for (int k = 0; k < at.Length; k++) { var p = now[rest.Of[k]]; V a = p.Place(rest.At[k]), n = p.Way(rest.Normal[k]); var (o, w) = bind[k]; if (w > 0) { var q = now[o]; a = V.Mix(a, q.Place(rest.At[k]), w); n = V.Mix(n, q.Way(rest.Normal[k]), w).Unit; } at[k] = a; normal[k] = n; }
    }
}

/// <summary>Puts a beast together on a bench: rows of slices with bones in them, legs, wings, eyes.</summary>
public sealed class Body
{
    public readonly Bench B; public readonly Beast Beast; /* one skin is laid over all of it (Pelt): where its eyes are and which way they look, the lines of its lips, its nose */ public bool One; public readonly List<(V At, V N, float R)> Looks = new(); public readonly List<(V[] Line, float R)> Lips = new(); public readonly List<int> Noses = new(); public Coat Coat; readonly string stuff; /* how large, and how stout, this one is among its kind */ public float K = 1, Fat = 1; /* metres by which the middle of a swimmer lies over the ground it is put on */ public float Up; public Dice Dice => B.Dice;
    public Body(Bench b, string name, string stuff, Coat coat, Way way) { B = b; Coat = coat; this.stuff = stuff; Beast = new Beast(name) { Thing = b.Thing, Way = way, Coat = coat }; b.Thing.Alive = Beast; b.Thing.Grown = true; }
    int Add(string name, string stuff, Shape s, int parent, V at, V way, float soft, Role role, uint? colour = null, float joint = 0)
    {
        if (parent >= 0) B.On(B.Thing.Parts[parent]); var p = B.Put(name, stuff, s, Pose.Origin, colour ?? Coat.Back, Hold.Fast /* grown together: the Mover bends it, no hinge does */, joint); if (p.Parent >= 0) p.Joint = p.Joint with { At = at, Axis = V.Right }; Beast.Joint.Add(at); Beast.Out.Add(way); Beast.Soft.Add(soft); Beast.Roles.Add(role); return B.Thing.Parts.Count - 1;
    }
    public V P(float x, float y, float z) => new(x * K, (y + Up) * K, z * K);
    /// <summary>Slices from numbers: z and y of the upper edge, z and y of the lower one, half the width.</summary>
    public Ring[] Rows(float x, params float[] n) { var r = new Ring[n.Length / 5]; for (int i = 0; i < r.Length; i++) r[i] = new(P(x, n[i * 5 + 1], n[i * 5]), P(x, n[i * 5 + 3], n[i * 5 + 2]), n[i * 5 + 4] * K * Fat); return r; }
    /// <summary>A round body along a line: radius up, radius down, half width.</summary>
    public static Ring[] Tube(V up, params (V At, float Up, float Down, float Wide)[] p) { var r = new Ring[p.Length]; for (int i = 0; i < p.Length; i++) { V t = (p[Math.Min(p.Length - 1, i + 1)].At - p[Math.Max(0, i - 1)].At).Unit, u = (up - t * V.Dot(up, t)).Unit; r[i] = new(p[i].At + u * p[i].Up, p[i].At - u * p[i].Down, p[i].Wide); } return r; }

    /// <summary>One skin over a row of bones. cuts: the slices where one bone ends and the next begins; root: which piece the others hang on (or it hangs on parent itself).</summary>
    public (Flesh Flesh, int[] Bones) Chain(string name, Ring[] rings, V side, int[] cuts, int parent = -1, int root = 0, Role role = Role.Carries, float end0 = 0, float end1 = 0, int sides = 16, int fine = 3, string of = null, Coat? coat = null, float soft = 1, uint? colour = null, string[] names = null)
    {
        var f = new Flesh(rings, side, sides, fine) { End0 = end0, End1 = end1, Coat = colour == null ? coat ?? Coat : null }; int n = cuts.Length + 1; var bones = new int[n]; int From(int i) => i == 0 ? 0 : cuts[i - 1]; int To(int i) => i == n - 1 ? rings.Length - 1 : cuts[i];
        void One(int i, int up) { bool back = i < root; int at = back ? To(i) : From(i); V way = f.Way(at) * (back ? -1 : 1); float s = up < 0 || i == root ? 0 : soft * 0.45f * MathF.Min((rings[To(i)].Middle - rings[From(i)].Middle).Length, 2.5f * (rings[at].A - rings[at].B).Length); bones[i] = Add(names != null ? names[i] : n == 1 ? name : name + " " + (i + 1), of ?? stuff, f.Piece(From(i), To(i)), up, rings[at].Middle, way, s, role, colour); }
        One(root, parent); for (int i = root + 1; i < n; i++) One(i, bones[i - 1]); for (int i = root - 1; i >= 0; i--) One(i, bones[i + 1]); if (n > 1 || role == Role.Neck) Beast.Rows.Add(new Row { Name = name, Bones = bones, Role = role, Side = MathF.Sign(rings[^1].Middle.X) }); return (f, bones);
    }
    /// <summary>A pair of legs, drawn as an outline from the side: y, z of the front, z of the back, half the width, and how far out from the middle line. at: for the four upper joints the slice and where in it (0 back, 1 front) the bone runs.</summary>
    public void Legs(string name, int parent, float[] n, (int Slice, float To)[] at, float fold, int pair, float off, float ends = 1, int sides = 12, uint? hoof = null, int hoofFrom = 0, Coat? coat = null)
    {
        for (int s = 1; s >= -1; s -= 2)
        {
            var r = new Ring[n.Length / 5]; for (int i = 0; i < r.Length; i++) { float y = n[i * 5] * K, a = n[i * 5 + 1] * K, b = n[i * 5 + 2] * K, x = n[i * 5 + 4] * s * K; r[i] = new(new V(x, y, a), new V(x, y, b), n[i * 5 + 3] * K); }
            var place = new V[5]; for (int i = 0; i < 4; i++) place[i] = r[at[i].Slice].Mid(at[i].To); place[4] = r[^1].Mid(0.45f) with { Y = 0 }; string which = (s > 0 ? "left " : "right ") + name;
            Limb(which, parent, r, new V(s, 0, 0), place, new[] { at[1].Slice, at[2].Slice, at[3].Slice }, V.Right, fold, pair, s, (off + (s > 0 ? 0.5f : 0)) % 1, false, ends, sides, hoof, hoofFrom, coat);
        }
    }
    /// <summary>One leg along a line of places, round in section.</summary>
    public void Stalk(string name, int parent, V[] place, (int Bone, float At, float R)[] thick, int pair, float side, float off, float ends = 1, int sides = 8, float flat = 1)
    {
        V across = V.Cross(place[3] - place[0], V.Up).Unit; var p = new (V, float, float, float)[thick.Length]; var cuts = new int[3]; for (int i = 0; i < p.Length; i++) { var (b, t, r) = thick[i]; p[i] = (V.Mix(place[b], place[Math.Min(4, b + 1)], t), r, r, r * flat); if (t == 0 && b is > 0 and < 4) cuts[b - 1] = i; }
        p[^1].Item1 += new V(0, p[^1].Item2, 0); var rings = new Ring[p.Length]; for (int i = 0; i < p.Length; i++) { V d = (p[Math.Min(p.Length - 1, i + 1)].Item1 - p[Math.Max(0, i - 1)].Item1).Unit, u = V.Cross(d, across).Unit; rings[i] = new(p[i].Item1 + u * p[i].Item2, p[i].Item1 - u * p[i].Item3, p[i].Item4); }
        Limb(name, parent, rings, across, place, cuts, across, 1, pair, side, off, true, ends, sides, null, 0);
    }
    void Limb(string which, int parent, Ring[] r, V side, V[] place, int[] cuts, V across, float fold, int pair, float s, float off, bool sprawl, float ends, int sides, uint? hoof, int hoofFrom, Coat? coat = null)
    {
        /* the top of a leg dips under the skin of the body instead of ending on it */ { V m = r[0].Middle; r[0] = new(V.Mix(m, r[0].A, 0.7f), V.Mix(m, r[0].B, 0.7f), r[0].Wide * 0.35f); }
        var f = new Flesh(r, side, sides, 2) { End0 = 0, End1 = ends, Coat = coat ?? Coat }; string[] piece = { " thigh", " shin", " shank", " foot" }; var b = new int[4]; int from = 0; for (int i = 0; i < 4; i++) { int to = i == 3 ? r.Length - 1 : cuts[i]; bool last = i == 3 && hoof != null; float soft = i == 0 ? 0 : 0.5f * MathF.Min((place[i + 1] - place[i]).Length, (place[i] - place[i - 1]).Length); int hf = last ? hoofFrom : to; b[i] = Add(which + piece[i], stuff, f.Piece(from, hf), i == 0 ? parent : b[i - 1], place[i], i == 0 ? (place[1] - place[0]).Unit : f.Way(from), soft, i == 3 ? Role.StandsOn : Role.Steps); if (last) Add(which + " hoof", "horn", new Flesh(r, side, sides, 2).Piece(hf, to), b[3], place[3], V.Up, 0, Role.StandsOn, hoof); from = to; }
        Beast.Legs.Add(new Leg { Bones = b, At = place, Across = across, Side = s, Pair = pair, Off = off, Fold = fold, Sprawl = sprawl });
    }
    /// <summary>A board on four wheels under all of it, as toys have them. High: how far the feet stand over the ground (in the numbers of the card).</summary>
    public void Board(int on, float half, float wide, float high, float rests)
    {
        float r = high * 0.42f * K, thick = high * 0.3f * K; var p = B.Thing.Parts; B.On(p[on]); void Known(V at, Role role) { while (Beast.Joint.Count < p.Count) { Beast.Joint.Add(at); Beast.Out.Add(V.Up); Beast.Soft.Add(0); Beast.Roles.Add(role); } }
        V foot = P(0, -rests, 0), top = foot + new V(0, -thick / 2, 0); int board = p.Count; B.Box("board", "plank", new V(2 * wide * K, thick, 2 * half * K), top, 0.1f * thick, 0xb23a2a); Known(foot, Role.Covers);
        foreach (float x in new[] { 1f, -1f }) foreach (float z in new[] { 1f, -1f }) { B.On(p[board]); V at = new(x * (wide * K + 0.3f * r), r, z * (half * K - 1.2f * r)); int first = p.Count; B.Wheel("wheel", at, r, 0.5f * r, 0xd8b030); Known(at, Role.None); Beast.Wheels.Add(first); Beast.Wheels.Add(first + 1); } Beast.Wheel = r;
    }
    /// <summary>A stiff part on a bone.</summary>
    public int Fix(string name, string of, Shape shape, int on, V at, Role role, uint? colour = null) => Add(name, of, shape, on, at, V.Up, 0, role, colour);
    /// <summary>A tapering spike or ear along a line.</summary>
    public int Spike(string name, string of, int on, V[] line, float r0, float r1, Role role, uint? colour = null, float flat = 1, V? up = null, float most = -1, int sides = 8)
    {
        if (One && (role & Role.Hears) != 0 && line.Length >= 3)
        {   // an ear under one skin: a soft bow through its places, round at its tip
            const int n = 9; var q = new (V, float, float, float)[n]; for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), s = t * (line.Length - 1); int j = Math.Min((int)s, line.Length - 2); float g = s - j; V a = line[Math.Max(0, j - 1)], b = line[j], c = line[j + 1], e = line[Math.Min(line.Length - 1, j + 2)]; V at = (b * 2 + (c - a) * g + (a * 2 - b * 5 + c * 4 - e) * (g * g) + (b * 3 - a - c * 3 + e) * (g * g * g)) * 0.5f;
                float r = r0 + (r1 - r0) * t + (most < 0 ? 0 : most * 4 * t * (1 - t)), end = t < 0.6f ? 1 : MathF.Sqrt(MathF.Max(0.02f, 1 - (t - 0.6f) * (t - 0.6f) / 0.161f)); if (r1 < 0.35f * r0 && most < 0) end = MathF.Max(end, 0.6f); r *= end; q[i] = (at, r * flat, r * flat, r);
            }
            V w = line[^1] - line[0], o = up ?? (MathF.Abs(w.Unit.Y) > 0.8f ? V.Ahead : V.Up); return Fix(name, of, new Flesh(Tube(o, q), V.Cross(o, w).Unit, 14, 1) { Coat = colour == null ? Coat : null }.Piece(0, n - 1), on, line[0], role, colour);
        }
        var p = new (V, float, float, float)[line.Length]; for (int i = 0; i < p.Length; i++) { float t = i / (float)(p.Length - 1), r = most < 0 ? r0 + (r1 - r0) * t : (r0 + (r1 - r0) * t) + most * 4 * t * (1 - t); p[i] = (line[i], r * flat, r * flat, r); } V d = line[^1] - line[0], u = up ?? (MathF.Abs(d.Unit.Y) > 0.8f ? V.Ahead : V.Up); return Fix(name, of, new Flesh(Tube(u, p), V.Cross(u, d).Unit, One && (role & Role.Hears) != 0 ? 16 : sides, sides < 6 ? 1 : One && (role & Role.Hears) != 0 ? 5 : 2) { Coat = colour == null ? Coat : null }.Piece(0, p.Length - 1), on, line[0], role, colour);
    }
    /// <summary>A pair of eyes in the skin of a head: s along, a round from the top.</summary>
    public void Eyes(Flesh f, int on, float s, float a, float r, uint colour = 0x120d0a, float deep = 0.35f, float lid = 0) { for (int k = 1; k >= -1; k -= 2) { V p = f.At(s, a), n = f.Normal(s, a); if (k * p.X < 0) { p = p with { X = -p.X }; n = n with { X = -n.X }; } var ball = new (float, float)[7]; for (int i = 0; i < 7; i++) ball[i] = (r * MathF.Sin(i * MathF.PI / 6), -r * MathF.Cos(i * MathF.PI / 6)); ball[0].Item1 = ball[6].Item1 = 0; B.On(B.Thing.Parts[on]); if (One) { deep = MathF.Max(deep, 0.72f); if (n.Z > 0) n = (n + new V(0, 0, 0.25f)).Unit; } V at = p - n * (r * deep); if (One) Looks.Add((at, n, r)); B.Put(k > 0 ? "left eye" : "right eye", "eye", new Turned(ball, 10), Pose.To(at), colour); Beast.Joint.Add(at); Beast.Out.Add(V.Up); Beast.Soft.Add(0); Beast.Roles.Add(Role.Sees); if (One) { if ((colour >> 16 & 255) + (colour >> 8 & 255) > 110) { V c = at + n * (0.56f * r); float w = 0.52f * r; Fix("pupil", "eye", new Turned(new[] { (0f, -w), (0.7f * w, -0.7f * w), (w, 0f), (0.7f * w, 0.7f * w), (0f, w) }, 10), B.Thing.Parts.Count - 1, c, Role.None, 0x0a0807); B.Thing.Parts[^1].Pose = Pose.To(c); } continue; } V glint = at + (n * 0.8f + new V(0.15f * k, 0.55f, 0.35f)).Unit * (r * 0.86f); float q = r * 0.27f; Fix("glint", "eye", new Turned(new[] { (0f, -q), (0.87f * q, -0.5f * q), (0.87f * q, 0.5f * q), (0f, q) }, 6), B.Thing.Parts.Count - 1, glint, Role.None, 0xf4f4f0); B.Thing.Parts[^1].Pose = Pose.To(glint);
            if (lid <= 0) continue; int eye = B.Thing.Parts.Count - 2; void Round(string name, V c, float q, uint tint, string of, int on1, int round) { var o = new (float, float)[6]; for (int i = 0; i < 6; i++) o[i] = (i is 0 or 5 ? 0 : q * MathF.Sin(i * MathF.PI / 5), -q * MathF.Cos(i * MathF.PI / 5)); Fix(name, of, new Turned(o, round), on1, c, Role.None, tint); B.Thing.Parts[^1].Pose = Pose.To(c); }
            // a dark rim behind the ball, the lid over it, and a pupil in an eye of a light colour
            uint skin = Coat.Look(p, n, 1, 0, a).Ground; if (!One) Round("eye rim", at - n * (0.3f * r), 1.16f * r, 0x15100d, "hide", on, 10); if (!One) Round("eyelid", at + (V.Up - n * V.Dot(V.Up, n)).Unit * (0.62f * r) - n * (0.28f * r), 1.12f * r, Making.Life.Coat.Shade(skin, 0.42f), stuff, on, 10); if ((colour >> 16 & 255) + (colour >> 8 & 255) > 110) Round("pupil", at + n * (0.6f * r), 0.46f * r, 0x0a0807, "eye", eye, 8); } }
    public Beast Done(int root)
    {
        var parts = B.Thing.Parts; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var p in parts) { lo = V.Least(lo, p.Pose.At + p.Middle - p.Half); hi = V.Most(hi, p.Pose.At + p.Middle + p.Half); } for (int i = 0; i < parts.Count; i++) parts[i].Detail = Beast.Soft[i] == 0 && i != root && (Beast.Roles[i] & Role.Steps) == 0 && parts[i].Half.Length < 0.035f * (hi - lo).Length; /* small beside its own animal, whatever the size of that */
        Beast.Root = root; float h = 0; int pairs = 0; foreach (var l in Beast.Legs) { h += l.At[0].Y; pairs = Math.Max(pairs, l.Pair + 1); } Beast.Hip = Beast.Legs.Count > 0 ? h / Beast.Legs.Count : 0; Beast.Pairs = pairs; Beast.Middle = Up * K; return Beast;
    }
}
