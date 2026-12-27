using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Numbers by chance that are the same on every PC for the same seed.</summary>
public sealed class Dice
{
    uint s; public Dice(uint seed) => s = seed * 2654435761u ^ 0x9E3779B9u;
    public float Next() { s += 0x6D2B79F5; uint t = s; t = (t ^ (t >> 15)) * (t | 1); t ^= t + (t ^ (t >> 7)) * (t | 61); return ((t ^ (t >> 14)) >> 8) * (1f / 16777216); }
    public float Range(float a, float b) => a + (b - a) * Next();
    /// <summary>0 to n - 1.</summary>
    public int Of(int n) => Math.Min(n - 1, (int)(Next() * n));
    public T Pick<T>(params T[] from) => from[Of(from.Length)];
    public bool Chance(float p) => Next() < p;
}

/// <summary>How a part holds on to the one that carries it.</summary>
public enum Hold : byte { /* welded, screwed, glued */ Fast, /* turns about an axis between two ends: door, lid, arm */ Hinge, /* turns for ever: wheel */ Wheel, /* runs along an axis: drawer */ Slide, /* only lies or stands there */ Loose }

/// <summary>A joint: where and how a part is held, and how much it bears.</summary>
/// <param name="At">in the numbers of the whole thing</param> <param name="Axis">about which it turns or along which it runs</param> <param name="From">radians or metres</param> <param name="Strength">newtons until it breaks</param>
public readonly record struct Joint(Hold Kind, V At, V Axis, float From, float To, float Strength);

/// <summary>One part of a thing: a shape of one material, in its place, held by another part.</summary>
public sealed class Part
{
    public string Name; public Stuff Stuff; public Shape Shape; public Pose Pose; public uint Colour; public int Mark; /* what is written on it, 0: nothing */ public int Parent = -1; public Joint Joint; public float Weight; /* kilograms */ public float Bulk; /* cubic metres of water it pushes aside, its hollows shut */ public V Half, Middle; /* a box round it, in its own pose */ public float Glow; /* 1: shines like a lamp */ public bool Lit; /* burns from the first moment: a flame */ public float Noise, Volt, Springs, Grips, Slips, Sharp, Dense = 1; /* 0 to 1: what it says, the current it gives, how it throws one back, how it entangles */ public bool Clear; /* one sees through it: the glass of a jar; a window of a car is not worth it */ public bool Detail; /* too small to be seen from across the street */ public Job Jobs; /* what it is for (Jobs.cs) */ internal bool Said; /* the recipe itself said so */ public Part Copy() => (Part)MemberwiseClone();
}

/// <summary>What a thing can be used for, beside being looked at.</summary>
[Flags] public enum Use { None = 0, Sit = 1, Opens = 2, Rolls = 4, Holds = 8, Lights = 16, Eat = 32, Climb = 64, Ride = 128 }

/// <summary>What comes out of a recipe: parts, and everything that follows from them. The meshes are made when they are asked for.</summary>
public sealed class Thing
{
    public string Name; public uint Seed; public readonly List<Part> Parts = new(); public Use Use; /// <summary>Its bones, legs and gait, if it lives (Life/Beast.cs).</summary>
    public Life.Beast Alive;
    /// <summary>A living body: its points carry the pattern of the coat, and its pieces share their rims; both would be lost if points were taken away as from other things.</summary>
    bool Shaped => Grown || Parts.Exists(static p => p.Shape is Life.Pelt.Locks); /* its shapes count their triangles themselves */
    /// <summary>Its near picture takes longer than a moment: show the far one first.</summary>
    public bool Slow => Pelt != null || Shaped && !Grown;
    public bool Grown; /// <summary>One closed skin over its bones, instead of the single pieces (Life/Pelt.cs).</summary>
    public Life.Pelt Pelt;
    /// <summary>The colour by which one would call it, if the recipe names it; otherwise that of its largest part. A wish for another colour changes this one.</summary>
    public uint? Main; /// <summary>Set it down on the ground once it is made, however low or high the recipe put it.</summary>
    public bool Settle; /// <summary>Somebody asked for its stuff by name (a marble bear): the picture then draws the marks of the stuff large.</summary>
    public bool Showy; /// <summary>0 to 1: asked for as rusty.</summary>
    public float Rust;
    /// <summary>Kilograms, all parts together.</summary>
    public float Weight { get; private set; }
    /// <summary>0 paper, 1 steel: the mean by surface, what teeth meet.</summary>
    public float Hard { get; private set; }
    /// <summary>More than half of it (by volume) burns; it swims with its hollows shut; somebody can live on it; it leads a current from top to foot.</summary>
    public bool Burns { get; private set; } public bool Floats { get; private set; } public bool Food { get; private set; } public bool Conducts { get; private set; }
    /// <summary>All 0 to 1, and all from parts and stuffs, never from the name. Slip and Stick: what a foot meets on its surface. Bright and Loud: how far it draws somebody. Spring: how it throws back who falls on it. Current: that it gives (Conducts: that it leads). Alight: it is on fire by itself.</summary>
    public float Slip { get; private set; } public float Stick { get; private set; } public float Bright { get; private set; } public float Loud { get; private set; } public float Spring { get; private set; } public float Current { get; private set; } /// <summary>It pricks who treads on it.</summary>
    public float Sharp { get; private set; } /// <summary>Asked for by a word: it has wings; "angry", "friendly", "sleeping" or null. What follows is the game's.</summary>
    public Airy Airs { get; internal set; } public float Poison { get; internal set; } /// <summary>-1 to 1, what a word asked for; 0: like others of its kind.</summary>
    public float Danger { get; internal set; } public float Courage { get; internal set; } public float Speed { get; internal set; } public float Strength { get; internal set; }
    /// <summary>It burns from the first moment, and nothing of that is in its mesh: whoever draws it calls Fx.Set(node, State.Burning, ...).</summary>
    /* who is in charge, and what it does by itself because a word said so (core/Things/Nature.cs) */ public Rein Rein; public Can Does; /* "for three", "with one seat"; 0: as many as there is room for. Nobody can take the helm: it goes by itself */ public int Seats; public bool Driverless; /* what the words told it to do, in their order (Deed.cs) */ public List<Deed> Deeds; /* it is about to go off in a cloud of confetti */ public bool Bursts { get; internal set; } /* "singing", "talking", "dancing" ...: what one hears and sees of it */ public string Acts { get; internal set; } public bool Kindled { get; internal set; } public bool Flies { get; internal set; } public string Mood { get; internal set; } public bool Alight { get; private set; }
    /// <summary>The corners of a box round all of it, and the centre of its weight.</summary>
    public V Low { get; private set; } public V High { get; private set; } public V Balance { get; private set; }
    public V Size => High - Low; /// <summary>A price for whoever makes it: a little for the thing itself, more for size and for what a joint of it bears. A flower 1, a chair 3, a car about 20, a house some 100.</summary>
    public int Price => Math.Max(1, (int)MathF.Round(1 + 2.4f * MathF.Pow(MathF.Max(0.001f, Size.X * Size.Y + Size.Y * Size.Z + Size.X * Size.Z), 0.75f) * (0.5f + Hard) + 0.12f * MathF.Pow(Weight, 0.45f)));

    /// <summary>Where something can be fastened to it: a hat, wings, a load.</summary>
    public Socket Socket(Side side) => Jobs.Place(this, side);
    /// <summary>The picture at one of three levels. only: that part alone.</summary>
    public Mesh Draw(int level, int only = -1)
    {
        /* the limits of the workshop: 4,000 triangles in the middle, 1,200 far away. What is too much for the reducer (many small parts) goes by size */
        float least = level == 1 ? 0.008f : 0.03f; var m = Drawn(level, only, least); if (level > 0 && only < 0 && !Shaped) for (int i = 0; i < 5 && m.Triangles > (level == 1 ? 4000 : 1200); i++) m = Drawn(level, only, least *= 1.6f); return m;
    }
    /// <param name="plain">it has so many parts that the small ones are drawn as from afar</param>
    Mesh Drawn(int level, int only, float least, bool plain = false)
    {
        var m = new Mesh(); var starts = new List<int>(); int locks = 0; var skin = only < 0 && Pelt != null && Pelt.Fits(this) ? Pelt : null; for (int i = 0; i < Parts.Count; i++) { var p = Parts[i]; if (only >= 0 && i != only || level == 2 && p.Detail || skin != null && skin.Covers.Contains(i)) continue; if (Grown && level > 0 && p.Name == "lock" && locks++ % (level == 1 ? 2 : 5) > 0) continue; /* of a mane every second lock, far away every fifth */ if (level > 0 && Parts.Count > 12 && !(Grown && level == 2) /* an animal has said itself what is small: Detail, never a leg */ && p.Half.Length < least * Size.Length) continue; /* smaller than a point of the picture there */ int from = m.At.Count; starts.Add(m.Index.Count); m.Begin(p.Pose, p.Colour, p.Stuff.Look, p.Mark, i); p.Shape.Draw(m, plain && level < 2 && (p.Shape is Many || p.Half.Length < 0.12f * Size.Length) ? level + 1 : level);
            int l = p.Half.X >= p.Half.Y && p.Half.X >= p.Half.Z ? 0 : p.Half.Y >= p.Half.Z ? 1 : 2; float shift = i * 0.377f + Seed * 0.173f, other = i * 0.219f; shift -= MathF.Floor(shift); static float Axis(V v, int k) => k == 0 ? v.X : k == 1 ? v.Y : v.Z;   // the fibre runs along the longest side
            for (int k = from; k < m.At.Count; k++) { V a = p.Pose.Own(m.At[k]), n = m.Normal[k]; n = new(MathF.Abs(V.Dot(n, p.Pose.Right)), MathF.Abs(V.Dot(n, p.Pose.Up)), MathF.Abs(V.Dot(n, p.Pose.Ahead))); int x = (l + 1) % 3, y = (l + 2) % 3; bool end = Axis(n, l) > Axis(n, x) && Axis(n, l) > Axis(n, y); m.Grain.Add(end ? (Axis(a, x) * 0.15f + shift, Axis(a, y) + other) : (Axis(a, l) + shift, (Axis(n, x) > Axis(n, y) ? Axis(a, y) : Axis(a, x)) + other)); }
        }
        if (skin != null) { starts.Add(m.Index.Count); skin.Draw(m, this, level, Math.Max(level == 0 ? 4000 : level == 1 ? 900 : 260, (level == 0 ? 11500 : level == 1 ? 3150 : 1150) - m.Triangles)); while (m.Grain.Count < m.At.Count) m.Grain.Add((0, 0)); }
        int most = Shaped ? level == 0 ? 11900 : level == 1 ? 3200 : 1200 : level == 0 ? 9000 : level == 1 ? 1600 : 800, all = m.Triangles; if (all <= most || Grown && level == 0) return m; if (all > 1.7f * most && !plain && (Parts.Count > 40 || Parts.Exists(static p => p.Shape is Many))) return Drawn(level, only, least, true); int small = 0; if (Shaped) for (int k = 0; k < starts.Count; k++) { int n = (k + 1 < starts.Count ? starts[k + 1] : m.Index.Count) - starts[k]; if (n < 3 * 60) small += n / 3; } /* they stay as they are: the others give for them */ float share = MathF.Max(0.1f, (most - small) / (float)Math.Max(1, all - small)), off = Size.Length * (level == 0 ? 0.004f : level == 1 ? 0.012f : 0.04f);   // whoever made too much: the heavy parts give up what one does not see
        for (int k = starts.Count - 1; k >= 0; k--) { int first = starts[k], n = (k + 1 < starts.Count ? starts[k + 1] : m.Index.Count) - first; if (n < 3 * 60) continue; var tail = m.Index.GetRange(first + n, m.Index.Count - first - n); m.Index.RemoveRange(first + n, tail.Count); Lighter.Reduce(m, first, Math.Max(40, (int)(n / 3 * share)), off); m.Index.AddRange(tail); }
        return m.Swept();
    }
    /// <summary>How it falls apart under a blow that is just hard enough: for each part the number of its piece (0: the heaviest), and the middle of each piece.</summary>
    public (int[] Of, V[] Middle) Pieces(int least = 5)
    {
        List<List<int>> p = null; for (float f = 100; f < 1e8f; f *= 2) { p = Break(Balance, f); if (p.Count >= Math.Min(least, (Parts.Count + 1) / 2 + 1)) break; }
        float W(List<int> l) { float w = 0; foreach (int i in l) w += Parts[i].Weight; return w; } int big = 0; for (int i = 1; i < p.Count; i++) if (W(p[i]) > W(p[big])) big = i; (p[0], p[big]) = (p[big], p[0]);
        var of = new int[Parts.Count]; var mid = new V[p.Count]; for (int k = 0; k < p.Count; k++) { V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (int i in p[k]) { of[i] = k; V c = Parts[i].Pose.Place(Parts[i].Middle); lo = V.Least(lo, c); hi = V.Most(hi, c); } mid[k] = (lo + hi) * 0.5f; } return (of, mid);
    }
    /// <summary>What a body meets: one box for each part that is large enough to matter.</summary>
    public IEnumerable<(Pose Pose, V Half, int Part)> Solid(float least = 0.04f) { for (int i = 0; i < Parts.Count; i++) { var p = Parts[i]; if (p.Half.Length < least) continue; yield return (p.Pose with { At = p.Pose.Place(p.Middle) }, p.Half, i); } }

    /// <summary>What falls apart when a blow of so many newtons meets it at a place (its own numbers): the pieces, each a list of part numbers. A blow weakens with the distance; a joint that bears less than what reaches it gives way.</summary>
    public List<List<int>> Break(V at, float force)
    {
        var top = new int[Parts.Count]; for (int i = 0; i < top.Length; i++) top[i] = i; int Root(int i) { while (top[i] != i) i = top[i]; return i; }
        float wide = MathF.Max(0.2f, 0.35f * Size.Length); for (int i = 0; i < Parts.Count; i++) { var p = Parts[i]; if (p.Parent < 0) continue; float d = (p.Joint.At - at).Length / wide, comes = force / (1 + d * d); if (p.Joint.Kind != Hold.Loose && comes < p.Joint.Strength) top[Root(i)] = Root(p.Parent); }
        var by = new SortedDictionary<int, List<int>>(); for (int i = 0; i < top.Length; i++) { int r = Root(i); if (!by.TryGetValue(r, out var l)) by[r] = l = new(); l.Add(i); } return new(by.Values);
    }

    /// <summary>Some of its parts as a thing of their own, in the same place: what is left after a blow (Break).</summary>
    public Thing Take(List<int> parts)
    {
        var t = new Thing { Name = Name, Seed = Seed, Filling = Filling, Use = Use & (Use.Eat | Use.Climb) }; foreach (int i in parts) { var p = Parts[i]; int up = p.Parent < 0 ? -1 : parts.IndexOf(p.Parent); var q = p.Copy(); q.Parent = up < 0 && t.Parts.Count > 0 ? 0 : up; t.Parts.Add(q); } t.Finish(); return t;
    }

    /// <summary>What share of the drawn weight is there (Filling.cs).</summary>
    internal float Filling = 1;
    internal void Finish()
    {
        double slip = 0, stick = 0, shine = 0, w = 0, hard = 0, area = 0, all = 0, burns = 0, bulk = 0, food = 0; V sum = V.Zero, lo = new(1e9f, 1e9f, 1e9f), hi = -lo; bool leads = false; float ground = 1e9f; foreach (var p in Parts)
        {
            var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); (p.Shape is Tufted tuft ? tuft.Inner : p.Shape).Draw(m, p.Shape is Blob ? 1 : 0); /* soft bodies are dear to draw, and as heavy with fewer triangles */ var (v, s) = m.Measure(); v = MathF.Max(0, v); float skin = MathF.Abs(p.Shape.Wall); if (p.Shape is Shell or Leaves) { s *= 0.5f; v = s * skin; } float stuff = skin > 0 ? MathF.Min(p.Shape is Shell or Leaves ? 1e9f : v, s * skin) : v;
            p.Weight = stuff * p.Stuff.Density * Filling; if (skin == 0 && p.Stuff.Name is "cloth" or "wool" or "leather" && !Life.Animals.Knows(Name) && p.Shape is not (Shell or Leaves) && MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)) > 0.02f) p.Weight = MathF.Min(p.Weight, v * 45 + s * 0.0015f * p.Stuff.Density); /* a cushion: a cover and mostly air */ p.Weight *= p.Dense; w += p.Weight; area += s; hard += s * p.Stuff.Hard; slip += s * MathF.Max(p.Slips, Stuffs.Slip(p.Stuff)); Sharp = MathF.Max(Sharp, p.Sharp); stick += s * MathF.Max(p.Grips, Stuffs.Stick(p.Stuff)); shine += s * MathF.Max(p.Lit ? 4 : p.Glow, p.Stuff.Name == "light" ? 0.15f : 0); Loud = MathF.Max(Loud, p.Noise * Math.Clamp(0.55f + 0.45f * MathF.Log2(1 + p.Half.Length / 0.12f) / 1.6f, 0.2f, 1)); Current = MathF.Max(Current, p.Volt); Spring = MathF.Max(Spring, p.Springs); Alight |= p.Lit; all += stuff; p.Bulk = MathF.Max(v, stuff); bulk += p.Bulk; if (p.Stuff.Burns) burns += stuff; if (p.Stuff.Food) food += p.Weight; (p.Half, p.Middle) = p.Shape.Bounds;
            var pose = p.Pose; if (Settle) foreach (var q in m.At) ground = MathF.Min(ground, pose.At.Y + pose.Right.Y * q.X + pose.Up.Y * q.Y + pose.Ahead.Y * q.Z); sum += pose.Place(p.Middle) * p.Weight; for (int k = 0; k < 8; k++) { V c = pose.Place(p.Middle + new V((k & 1) != 0 ? p.Half.X : -p.Half.X, (k & 2) != 0 ? p.Half.Y : -p.Half.Y, (k & 4) != 0 ? p.Half.Z : -p.Half.Z)); lo = V.Least(lo, c); hi = V.Most(hi, c); }
            if (p.Stuff.Conducts && p.Half.Length > 0.3f) leads = true;
        }
        if (Settle && ground < 1e8f) { V down = new(0, -ground, 0); foreach (var p in Parts) { p.Pose = p.Pose with { At = p.Pose.At + down }; p.Joint = p.Joint with { At = p.Joint.At + down }; } lo = new(lo.X, 0, lo.Z); hi += down; sum += down * (float)w; }
        Slip = (float)(slip / Math.Max(1e-9, area)); Stick = (float)(stick / Math.Max(1e-9, area)); Bright = 1 - MathF.Exp(-1.6f * MathF.Sqrt((float)shine)); Weight = (float)w; Hard = (float)(hard / Math.Max(1e-9, area)); Burns = burns > 0.5 * all; Floats = w < 1000 * bulk; Food = food > 0.3 * w; Conducts = leads; Low = lo; High = hi; Balance = w > 0 ? sum * (float)(1 / w) : V.Zero; if (Food) Use |= Use.Eat; Jobs.Find(this);
    }
}

/// <summary>What a recipe works with: dice, age, style, and a word for each maker. A part is put at a place of the whole thing (metres; the foot of the thing at 0) and held by the part named last with On, or by the first.</summary>
public sealed class Bench
{
    public readonly Thing Thing; public readonly Dice Dice;
    /// <summary>0 new, 1 worn out.</summary>
    public readonly float Age;
    /// <summary>One family has one style: 0 plain and square, 1 round and with ornaments. A whole street can share it.</summary>
    public readonly float Style;
    /// <summary>What was asked for beside the thing itself; most of it is granted when the parts are done, a coat asks for it before.</summary>
    public Wish Wish; /* what sort of thing it was before a wish added feathers or wheels */ internal Kind Born;
    int on; public Bench(string name, uint seed, float age, float style) { Thing = new Thing { Name = name, Seed = seed }; Dice = new Dice(seed); Age = age; Style = style; }

    /// <summary>What follows is held by this part.</summary>
    public Bench On(Part p) { on = Thing.Parts.IndexOf(p); return this; }
    /// <summary>Joins a part to the one that is its Parent.</summary>
    internal void Hang(Part p, Hold hold, float joint = 0)
    {
        var q = Thing.Parts[p.Parent]; V o = p.Pose.Place(p.Middle), own = q.Pose.Own(o), near = new(Math.Clamp(own.X, q.Middle.X - q.Half.X, q.Middle.X + q.Half.X), Math.Clamp(own.Y, q.Middle.Y - q.Half.Y, q.Middle.Y + q.Half.Y), Math.Clamp(own.Z, q.Middle.Z - q.Half.Z, q.Middle.Z + q.Half.Z)); V at = q.Pose.Place(near);
        float a = p.Half.X, b = p.Half.Y, c = p.Half.Z, least = MathF.Min(a, MathF.Min(b, c)), mid = MathF.Max(MathF.Min(a, b), MathF.Min(MathF.Max(a, b), c)), area = joint > 0 ? joint : MathF.Max(0.5f, 4e4f * least * mid * 0.15f); float strength = area * MathF.Min(p.Stuff.Strong, q.Stuff.Strong) * (1 - 0.6f * Age) * (hold == Hold.Loose ? 0 : 1); p.Joint = hold is Hold.Hinge or Hold.Slide ? p.Joint with { Strength = strength } : new(hold, at, p.Pose.Up, 0, 0, strength);
    }
    /// <summary>Any shape. joint: the area that holds it, in square centimetres (0: as large as fits its size).</summary>
    public Part Put(string name, string stuff, Shape shape, Pose pose, uint? colour = null, Hold hold = Hold.Fast, float joint = 0, int mark = 0)
    {
        var s = Stuffs.Of(stuff); if (s.Strong <= 0) hold = Hold.Loose; if (shape.Wall == 0 && s.Sheet > 0) shape.Wall = s.Sheet; var (half, middle) = shape.Bounds; uint tint = Worn(colour ?? s.Colour, s); var p = new Part { Name = name, Stuff = s, Shape = shape, Pose = pose, Colour = tint, Mark = mark, Parent = Thing.Parts.Count == 0 ? -1 : on, Half = half, Middle = middle };
        if (p.Parent >= 0) Hang(p, hold, joint);
        p.Detail = half.Length < 0.09f; Thing.Parts.Add(p); if (Thing.Parts.Count == 1) on = 0; return p;
    }
    public Part Box(string name, string stuff, V size, V at, float bevel = 0.008f, uint? colour = null, float turn = 0, float tip = 0, float roll = 0, int mark = 0, float wall = 0, float taper = 0) => Put(name, stuff, new Box(size, bevel, taper, taper) { Wall = wall }, Pose.To(at, turn, tip, roll), colour, mark: mark);
    public Part Turn(string name, string stuff, V at, (float R, float Y)[] profile, int sides = 20, uint? colour = null, float wall = 0, float turn = 0, float tip = 0, float roll = 0, float squash = 1) => Put(name, stuff, new Turned(profile, sides, true, squash) { Wall = wall }, Pose.To(at, turn, tip, roll), colour);
    /// <summary>A round bar from one point to another.</summary>
    public Part Bar(string name, string stuff, V from, V to, float radius, uint? colour = null, int sides = 10, float wall = 0) => Put(name, stuff, new Pipe(new[] { from, to }, radius, sides) { Wall = wall }, Pose.Origin, colour);
    public Part Pipe(string name, string stuff, V[] path, float radius, uint? colour = null, int sides = 10, bool ring = false, float flat = 1, float wall = 0.003f) => Put(name, stuff, new Pipe(path, radius, sides, ring, flat) { Wall = wall, Laid = stuff == "rope" }, Pose.Origin, colour);
    public Part Skin(string name, string stuff, int across, int along, Func<float, float, V> rule, float thick, uint? colour = null, bool edges = false, int mark = 0) => Put(name, stuff, new Shell(Shell.Grid(across, along, rule), thick, edges), Pose.Origin, colour, mark: mark);
    public Part Green(string name, V at, V half, int count, float blade, uint colour, float stand = 0.3f) => Put(name, "leaf", new Leaves(half, count, blade, Thing.Seed * 31 + (uint)Thing.Parts.Count, stand), Pose.To(at), colour);
    /// <summary>A wheel that turns about x.</summary>
    public Part Wheel(string name, V at, float radius, float width, uint rim = 0x8a8f93)
    {
        float r = radius, w = width / 2; var p = Put(name, "rubber", new Turned(new[] { (0.62f * r, -w * 0.74f), (0.7f * r, -0.93f * w), (0.82f * r, -w), (0.93f * r, -0.9f * w), (r, -0.6f * w), (r, 0.6f * w), (0.93f * r, 0.9f * w), (0.82f * r, w), (0.7f * r, 0.93f * w), (0.62f * r, w * 0.74f), (0.62f * r, -w * 0.74f) }, r > 0.15f ? 26 : 20), Pose.To(at, 0, 0, MathF.PI / 2), 0x18181a, Hold.Wheel, 4); int was = on; On(p); Put(name + " rim", "aluminium", new Turned(new[] { (0, -0.74f * w), (0.15f * r, -0.72f * w), (0.17f * r, -0.56f * w), (0.42f * r, -0.5f * w), (0.55f * r, -0.8f * w), (0.62f * r, -0.88f * w), (0.65f * r, -0.8f * w), (0.65f * r, 0.8f * w), (0.62f * r, 0.88f * w), (0.55f * r, 0.8f * w), (0.42f * r, 0.5f * w), (0.17f * r, 0.56f * w), (0.15f * r, 0.72f * w), (0, 0.74f * w) }, r > 0.15f ? 20 : 14), Pose.To(at, 0, 0, MathF.PI / 2), rim); if (r > 0.22f && Thing.Parts.FindAll(static q => q.Joint.Kind == Hold.Wheel).Count <= 8) /* a train has too many of them */
        {   // the holes in the disc and the nuts round the hub, seen from both sides
            var hole = new List<(Pose, float)>(); var nut = new List<(Pose, float)>(); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7; hole.Add((Pose.To(new V(s * 0.53f * w, 0.35f * r * MathF.Cos(a), 0.35f * r * MathF.Sin(a)), 0, -a, 0), 1)); } for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5; nut.Add((Pose.To(new V(s * 0.57f * w, 0.125f * r * MathF.Cos(a), 0.125f * r * MathF.Sin(a)), 0, -a, 0), 1)); } }
            Put(name + " holes", "plastic", new Many(new Box(new V(0.05f * w, 0.17f * r, 0.06f * r), 0), hole, 1, 4), Pose.To(at), 0x222426); Put(name + " nuts", "steel", new Many(new Box(new V(0.3f * w, 0.03f * r, 0.03f * r), 0), nut, 2, 10), Pose.To(at), 0x5a5d60);
        }
        on = was; Thing.Use |= Use.Rolls; return p;
    }
    /// <summary>Another recipe as a piece of this one, standing there for itself: chairs round a table, bicycles in a rack.</summary>
    public void Set(string recipe, uint seed, V at, float turn = 0)
    {
        var o = Recipes.Bare(recipe, seed, Age, Style); var pose = Pose.To(at, turn); int first = Thing.Parts.Count; foreach (var p in o.Parts) { p.Pose = pose.Then(p.Pose); p.Joint = p.Joint with { At = pose.Place(p.Joint.At), Axis = pose.Way(p.Joint.Axis) }; if (p.Parent >= 0) p.Parent += first; else if (first > 0) { p.Parent = 0; p.Joint = new(Hold.Loose, at, V.Up, 0, 0, 0); } Thing.Parts.Add(p); } Thing.Use |= o.Use;
    }
    /// <summary>What a part is for, where the guess of Jobs.cs would be wrong.</summary>
    public static void Does(Part p, Job job) { p.Jobs = job; p.Said = true; }
    /// <summary>The way a part can move: for a hinge the angle it opens to.</summary>
    public static void Joint(Part p, Hold kind, V at, V axis, float from, float to) => p.Joint = p.Joint with { Kind = kind, At = at, Axis = axis, From = from, To = to };
    /// <summary>With age colours fade and darken.</summary>
    internal uint Worn(uint c, Stuff s) { float k = Age * (s.Metal > 0 ? 0.35f : 0.45f); float r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, l = 0.3f * r + 0.55f * g + 0.15f * b, dirt = 0.82f * l; uint M(float v, float d) => (uint)Math.Clamp(v + (d - v) * k, 0, 255); return M(r, dirt + 10) << 16 | M(g, dirt + 3) << 8 | M(b, dirt - 6); }
}

/// <summary>Recipes by name. The same name, seed, age and style give the same thing on every PC.</summary>
public static class Recipes
{
    static readonly SortedDictionary<string, Action<Bench>> all = new(StringComparer.Ordinal); public static IEnumerable<string> Names => all.Keys;
    public static void Add(string name, Action<Bench> recipe) => all[name] = recipe;
    public static bool Knows(string name) => all.ContainsKey(name);
    public static Thing Make(string name, uint seed, float age = 0.2f, float style = 0.5f, Wish wish = null) { var t = Bare(name, seed, age, style, wish); if (wish != null && t.Alive == null) t.Settle = true; /* asked for by a word: it stands on the ground */ if (wish is { Seats: > 0 }) t.Seats = wish.Seats; t.Finish(); return t; }
    /// <summary>The parts of another recipe, on this bench.</summary>
    internal static void Into(string name, Bench b) => all[name](b);
    internal static Thing Bare(string name, uint seed, float age, float style, Wish wish = null) { var b = new Bench(name, seed, age, style) { Wish = wish }; all[name](b); if (wish?.Stuff == null) b.Thing.Filling = Fillings.Of(name); wish?.Grant(b); if (wish != null) b.Thing.Alive?.Stretch((wish.Stretch ?? new V(1, 1, 1)) * wish.Size); return b.Thing; }
}
