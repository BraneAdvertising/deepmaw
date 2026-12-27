using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What carries and stops made things: the ground, roofs and walls of whatever world they are put into.</summary>
public interface IGround
{
    /// <summary>Height of the floor under a point, no higher than a hand's breadth above it.</summary>
    float Floor(float x, float y, float z);
    /// <summary>Pushes a round body out of a wall.</summary>
    void Walls(ref float x, ref float z, float radius, float low, float high);
}

/// <summary>A thing that has weight and a place in the world.</summary>
public sealed class Body
{
    public int Id; public Thing Thing; public float Weight; /* kilograms */
    /// <summary>The centre of its weight, how it is turned about that (only the axes count), and how it moves: metres and radians a second.</summary>
    public V At, Speed, Spin; public Pose Turn = Pose.Origin; /* one step before, for the picture */ public V Was; public Pose WasTurn = Pose.Origin;
    /// <summary>A box round it: half its size, and its middle seen from the centre of weight.</summary>
    public V Half, Middle; /* in somebody's hands: whoever holds it moves it, and it meets nothing */ public bool Held; /* it stands in or on that one, at this place of it, and goes where it goes */ public Body On; public Pose Seat; /* times as large as its thing was made */ public float Size = 1; public bool Rests, Gone, Piece, /* gone because it came apart */ Broke; public float Still, Age, Whole = 1; internal float broke, up; internal bool wheels;
    /// <summary>How little it holds on to the ground: 1 as things do, 0 like ice.</summary>
    public float Grip = 1;
    public float Reach { get; internal set; }
    public V Centre => At + Turn.Way(Middle);
    /// <summary>Where its foot is: the pose in which Thing.Draw belongs. t: 0 one step ago, 1 now.</summary>
    public Pose Stand => Turn with { At = At - Turn.Way(Thing.Balance * Size) };
    /// <summary>Larger or smaller, with its foot where it is.</summary>
    public void Grow(float k) { float foot = Foot; Size *= k; Half *= k; Middle *= k; Reach *= k; Weight *= k * k * k; At += new V(0, foot - Foot, 0); Wake(); }
    /// <summary>Highest and lowest point.</summary>
    public float Top => Centre.Y + Tall; public float Foot => Centre.Y - Tall; float Tall => MathF.Abs(Turn.Right.Y) * Half.X + MathF.Abs(Turn.Up.Y) * Half.Y + MathF.Abs(Turn.Ahead.Y) * Half.Z;
    public V Own(V world) { V d = world - Centre; return new(V.Dot(d, Turn.Right), V.Dot(d, Turn.Up), V.Dot(d, Turn.Ahead)); }
    /// <summary>The nearest point of the box, and whether the given one lies inside.</summary>
    public V Nearest(V p, out bool inside) { V o = Own(p), n = new(Math.Clamp(o.X, -Half.X, Half.X), Math.Clamp(o.Y, -Half.Y, Half.Y), Math.Clamp(o.Z, -Half.Z, Half.Z)); inside = n == o; return Centre + Turn.Way(n); }
    /// <summary>Does the line from a to b pass through the box?</summary>
    public bool Crosses(V a, V b)
    {
        V o = Own(a), e = Own(b); float lo = 0, hi = 1; return Slab(o.X, e.X, Half.X) && Slab(o.Y, e.Y, Half.Y) && Slab(o.Z, e.Z, Half.Z);
        bool Slab(float s, float t, float h) { float d = t - s; if (MathF.Abs(d) < 1e-6f) return MathF.Abs(s) <= h; float u = (-h - s) / d, v = (h - s) / d; if (u > v) (u, v) = (v, u); lo = MathF.Max(lo, u); hi = MathF.Min(hi, v); return lo <= hi; }
    }
    /// <summary>Height of its upper side over a point of the plan, or NaN beside it.</summary>
    public float Above(float x, float z)
    {
        V c = Centre; float dx = x - c.X, dz = z - c.Z; if (dx * dx + dz * dz > Reach * Reach) return float.NaN; float lo = -Reach, hi = Reach; if (!Cut(Turn.Right, Half.X) || !Cut(Turn.Up, Half.Y) || !Cut(Turn.Ahead, Half.Z)) return float.NaN; return c.Y + hi;
        bool Cut(V axis, float h) { float s = axis.X * dx + axis.Z * dz, d = axis.Y; if (MathF.Abs(d) < 1e-5f) return MathF.Abs(s) <= h; float u = (-h - s) / d, v = (h - s) / d; if (u > v) (u, v) = (v, u); lo = MathF.Max(lo, u); hi = MathF.Min(hi, v); return lo <= hi; }
    }
    internal void Ready() => broke = 0;
    public void Wake() { if (Rests) up = 0; Rests = false; Still = 0; }
    /// <summary>A push at a point of the world: newton seconds.</summary>
    public void Push(V at, V push) { Wake(); V r = at - At; Speed += push * (1 / Weight); Spin += Turned(V.Cross(r, push * (1 / Weight))); }
    /// <summary>What a turning push for each kilogram makes of its spin: a box resists by its sides.</summary>
    internal V Turned(V t)
    {
        float x = Half.X * Half.X, y = Half.Y * Half.Y, z = Half.Z * Half.Z, least = 0.01f; float a = V.Dot(t, Turn.Right) * 3 / MathF.Max(least, y + z), b = V.Dot(t, Turn.Up) * 3 / MathF.Max(least, x + z), c = V.Dot(t, Turn.Ahead) * 3 / MathF.Max(least, x + y); return Turn.Right * a + Turn.Up * b + Turn.Ahead * c;
    }
    /// <summary>The same thing in another list of bodies, as it is now: for a PC that works out beforehand where the one it steers will be.</summary>
    internal void Like(Body o) { Id = o.Id; Weight = o.Weight; Half = o.Half; Middle = o.Middle; Reach = o.Reach; Size = o.Size; Grip = o.Grip; Rests = o.Rests; Still = o.Still; Age = o.Age; At = Was = o.At; Speed = o.Speed; Spin = o.Spin; Turn = WasTurn = o.Turn; }
    internal V At_(V r) => Speed + V.Cross(Spin, r);
}

/// <summary>Something met something: how fast (metres a second), where, who. Other: -1 for the ground.</summary>
public readonly record struct Knock(int Id, int Other, V At, float Speed);

/// <summary>All made things of a world and how they move: they fall, tip over, roll on their wheels, stand on one another, come apart where their joints give way. The same on every PC for the same calls in the same order; no dice.</summary>
public sealed class Bodies
{
    public const float Gravity = 13, Slop = 0.01f; const int Rounds = 10; readonly IGround ground; public readonly List<Body> All = new(); public readonly List<Knock> Knocks = new(); int next; /* another PC gives the same numbers */ internal int Next { set => next = value; } /* what came apart, for that PC; kept only if somebody asks for it */ public List<(int Id, int First, V Own, float Force)> Broken; readonly List<Meet> meets = new(); /// <summary>No more than this many; the oldest that lies still goes.</summary>
    public int Most = 48;
    struct Meet { public Body A, B; public V At, Normal; public float Deep, Sum; public int Order; }
    public Bodies(IGround g) { ground = g; }
    public Body Find(int id) { foreach (var b in All) if (b.Id == id) return b; return null; }

    /// <summary>Puts a thing with its foot at a place.</summary>
    public Body Put(Thing t, V foot, float turn, V speed = default)
    {
        var b = new Body { Id = next++, Thing = t, Weight = MathF.Max(0.05f, t.Weight), Half = V.Most(t.Size * 0.5f, new V(0.03f, 0.03f, 0.03f)), Middle = (t.Low + t.High) * 0.5f - t.Balance, Turn = Pose.To(V.Zero, turn), Speed = speed, wheels = (t.Use & Use.Rolls) != 0 }; b.At = foot + b.Turn.Way(t.Balance); b.Reach = b.Half.Length; b.Was = b.At; b.WasTurn = b.Turn; All.Add(b);
        if (All.Count > Most) { Body old = null; foreach (var q in All) if (q != b && (old == null || Worth(q) < Worth(old))) old = q; old.Gone = true; } return b; static float Worth(Body q) => (q.Piece ? 0 : 1e6f) + (q.Rests ? 0 : 1e5f) - q.Age;
    }
    public void Step(float dt)
    {
        Knocks.Clear(); for (int i = All.Count - 1; i >= 0; i--) if (All[i].Gone) All.RemoveAt(i);
        foreach (var b in All)
        {
            b.Was = b.At; b.WasTurn = b.Turn; b.Age += dt; b.broke -= dt; if (b.Rests || b.Held) continue; b.Speed += new V(0, -Gravity * dt, 0); float top = MathF.Max(26, 0.45f * b.Half.Length / dt); if (b.Speed.Length > top) b.Speed *= top / b.Speed.Length; if (b.Spin.Length > 9) b.Spin *= 9 / b.Spin.Length;
            b.At += b.Speed * dt; b.Turn = Spun(b.Turn, b.Spin * dt); V c = b.Centre; float x = c.X, z = c.Z, r = MathF.Min(b.Half.X, b.Half.Z); ground.Walls(ref x, ref z, r, b.Foot + 0.15f, b.Top); float px = x - c.X, pz = z - c.Z, d = MathF.Sqrt(px * px + pz * pz);
            if (d > 1e-5f) { px /= d; pz /= d; b.At += new V(px * d, 0, pz * d); float v = b.Speed.X * px + b.Speed.Z * pz; if (v < 0) { if (v < -2) Knocks.Add(new(b.Id, -1, c - new V(px * r, 0, pz * r), -v)); b.Speed -= new V(px * 1.25f * v, 0, pz * 1.25f * v); } }
        }
        Meets(); for (int i = 0; i < meets.Count; i++) meets[i] = meets[i] with { Order = i }; meets.Sort(static (p, q) => p.At.Y.CompareTo(q.At.Y) is not 0 and int c ? c : p.Order - q.Order);
        for (int k = 0; k < Rounds; k++) for (int i = 0; i < meets.Count; i++) { var m = meets[i]; Solve(ref m, k == 0, k >= Rounds - 3, dt); meets[i] = m; }   /* the last rounds go from the ground up and nobody gives way downwards: a pile does not sag */
        foreach (var b in All)
        {
            if (b.Rests || b.Held) continue; b.Spin *= 1 - 0.6f * dt; b.up += dt; float lull = MathF.Min(0.6f, 0.2f + 0.06f * b.up); /* thin pieces on each other tremble; after some seconds that counts as lying */ bool quiet = b.Speed.Length < lull && b.Spin.Length < 1.5f * lull; b.Still = quiet ? b.Still + dt : 0; if (b.Still > 0.4f) { b.Rests = true; b.Speed = b.Spin = V.Zero; }
        }
        Carried();
    }
    /// <summary>What stands in or on another goes where that one goes (a guest's PC calls this alone).</summary>
    internal void Carried()
    {
        foreach (var b in All) if (b.On is { } o) { if (o.Gone || b.Gone) { b.On = null; b.Held = false; b.Speed = o.Speed; b.Wake(); continue; } var st = o.Stand; b.Speed = o.At_(b.At - o.At); b.Turn = new(o.Turn.Way(b.Seat.Right), o.Turn.Way(b.Seat.Up), o.Turn.Way(b.Seat.Ahead), V.Zero); b.At = st.Place(b.Seat.At * o.Size) + b.Turn.Way(b.Thing.Balance * b.Size); }
    }
    static Pose Spun(Pose p, V w)
    {
        V r = p.Right + V.Cross(w, p.Right), u = p.Up + V.Cross(w, p.Up); u = u.Unit; r = (r - u * V.Dot(r, u)).Unit; return new(r, u, V.Cross(r, u), V.Zero);
    }
    void Meets()
    {
        meets.Clear(); for (int i = 0; i < All.Count; i++)
        {
            var a = All[i]; if (a.Held) continue; if (!a.Rests)
            {
                V lean = Lean(a); for (int k = 0; k < 8; k++) { V p = Corner(a, k); float f = ground.Floor(p.X, p.Y, p.Z); if (p.Y < f + Slop) Add(a, null, p, lean, MathF.Min(0.5f, f - p.Y)); }
            }
            for (int j = i + 1; j < All.Count; j++) { var b = All[j]; if (a.Rests && b.Rests || b.Held) continue; V d = b.Centre - a.Centre; float r = a.Reach + b.Reach; if (d.X * d.X + d.Y * d.Y + d.Z * d.Z < r * r) Pair(a, b, d); }
        }
    }
    static V Corner(Body a, int k) => a.At + a.Turn.Way(a.Middle + new V((k & 1) != 0 ? a.Half.X : -a.Half.X, (k & 2) != 0 ? a.Half.Y : -a.Half.Y, (k & 4) != 0 ? a.Half.Z : -a.Half.Z));
    /// <summary>The way the ground faces under a body; beside a step (kerb, edge of a roof) it counts as level.</summary>
    V Lean(Body a) { V c = a.Centre; const float e = 0.4f; float x = ground.Floor(c.X + e, c.Y, c.Z) - ground.Floor(c.X - e, c.Y, c.Z), z = ground.Floor(c.X, c.Y, c.Z + e) - ground.Floor(c.X, c.Y, c.Z - e); return MathF.Abs(x) > 0.5f || MathF.Abs(z) > 0.5f ? V.Up : new V(-x, 2 * e, -z).Unit; }
    /// <summary>Two boxes: the side with the least overlap decides which way they push each other; the corners of each that lie in the other are where they touch.</summary>
    void Pair(Body a, Body b, V d)
    {
        float least = 1e9f; V n = V.Up; for (int k = 0; k < 6; k++)
        {
            var o = k < 3 ? a : b; V axis = (k % 3) switch { 0 => o.Turn.Right, 1 => o.Turn.Up, _ => o.Turn.Ahead }; float over = Far(a, axis) + Far(b, axis) - MathF.Abs(V.Dot(d, axis)); if (over < -Slop) return; over -= 0.03f * MathF.Abs(axis.Y); /* when in doubt they stand on each other */ if (over < least) { least = over; n = V.Dot(d, axis) > 0 ? -axis : axis; }
        }
        for (int k = 0; k < 8; k++) { Touch(b, a, Corner(a, k)); Touch(a, b, Corner(b, k)); }
        void Touch(Body box, Body other, V p) { V o = box.Own(p); const float edge = 0.02f; if (MathF.Abs(o.X) > box.Half.X + edge || MathF.Abs(o.Y) > box.Half.Y + edge || MathF.Abs(o.Z) > box.Half.Z + edge) return; float side = V.Dot(p - box.Centre, other == a ? n : -n); Add(a, b, p, n, MathF.Min(0.5f, Far(box, n) - side)); }
        static float Far(Body q, V axis) => MathF.Abs(V.Dot(q.Turn.Right, axis)) * q.Half.X + MathF.Abs(V.Dot(q.Turn.Up, axis)) * q.Half.Y + MathF.Abs(V.Dot(q.Turn.Ahead, axis)) * q.Half.Z;
    }
    void Add(Body a, Body b, V at, V n, float deep)
    {
        V v = a.At_(at - a.At) - (b == null ? V.Zero : b.At_(at - b.At)); float into = -V.Dot(v, n); if (into > 1.2f) { Knocks.Add(new(a.Id, b?.Id ?? -1, at, into)); if (b != null) Knocks.Add(new(b.Id, a.Id, at, into)); } if (into > 0.35f) { if (a.Rests) a.Wake(); if (b is { Rests: true }) b.Wake(); }
        meets.Add(new Meet { A = a, B = b, At = at, Normal = n, Deep = deep });
    }
    void Solve(ref Meet m, bool first, bool up, float dt)
    {
        var a = m.A; var b = m.B; V ra = m.At - a.At, rb = b == null ? V.Zero : m.At - b.At; float wa = a.Rests ? 0 : 1 / a.Weight, wb = b == null || b.Rests ? 0 : 1 / b.Weight; if (up && b != null && MathF.Abs(m.Normal.Y) > 0.7f) { if (m.Normal.Y > 0) wb = 0; else wa = 0; } if (wa + wb <= 0) return;
        V v = a.At_(ra) - (b == null ? V.Zero : b.At_(rb)); float into = V.Dot(v, m.Normal), bias = MathF.Min(3, MathF.Max(0, m.Deep - Slop) * 0.2f / dt), back = first && into < -1 ? -0.18f * into : 0; float j = (bias + back - into) / Resist(m.Normal), was = m.Sum; m.Sum = MathF.Max(0, was + j); j = m.Sum - was; Give(m.Normal * j);
        v = a.At_(ra) - (b == null ? V.Zero : b.At_(rb)); V along = v - m.Normal * V.Dot(v, m.Normal); float hold = 0.65f * a.Grip * (b?.Grip ?? 1); if (a.wheels && b == null && a.Turn.Up.Y > 0.8f) { V way = a.Turn.Ahead; Rub(way * V.Dot(along, way), 0.02f, ref m); Rub(along - way * V.Dot(along, way), hold, ref m); } else Rub(along, hold, ref m);
        float Resist(V n) { float k = wa + wb; if (wa > 0) k += wa * V.Dot(V.Cross(a.Turned(V.Cross(ra, n)), ra), n); if (wb > 0) k += wb * V.Dot(V.Cross(b.Turned(V.Cross(rb, n)), rb), n); return k; }
        void Give(V p) { if (wa > 0) { a.Speed += p * wa; a.Spin += a.Turned(V.Cross(ra, p * wa)); } if (wb > 0) { b.Speed -= p * wb; b.Spin -= b.Turned(V.Cross(rb, p * wb)); } }
        void Rub(V slide, float hold, ref Meet q) { float l = slide.Length; if (l < 1e-4f) return; V n = slide * (1 / l); Give(n * -MathF.Min(l / Resist(n), hold * q.Sum / Rounds)); }
    }
    /// <summary>A blow of so many newtons at a point of the world. If joints give way it comes apart: the pieces that are large enough go on by themselves. How many there are now (1: it held).</summary>
    public int Strike(Body b, V at, float force, V push = default)
    {
        V own = at - b.At; if (b.Size != 1) own *= 1 / b.Size; return Shatter(b, b.Turn.Own(own + b.Turn.Way(b.Thing.Balance)), force, push);
    }
    /// <summary>The same with the point in the numbers of the thing.</summary>
    internal int Shatter(Body b, V own, float force, V push)
    {
        if (b.Gone || b.broke > 0 || b.Thing.Parts.Count < 2) return 1; var l = b.Thing.Break(own, force); if (l.Count < 2) return 1; Broken?.Add((b.Id, next, own, force)); b.broke = 0.4f; b.Gone = b.Broke = true; float Of(List<int> p) { float w = 0; foreach (int i in p) w += b.Thing.Parts[i].Weight; return w; } l.Sort((p, q) => Of(q).CompareTo(Of(p)) is not 0 and int c ? c : p[0] - q[0]); int n = 0; var stand = b.Stand;
        foreach (var part in l)
        {
            part.RemoveAll(i => b.Thing.Parts[i].Name.Contains("flame")); if (part.Count == 0) continue; /* a flame is no piece: what it came from is broken */ var t = b.Thing.Take(part); if (t.Weight < 0.3f && t.Size.Length < 0.35f || n >= 8) continue; n++; var q = Put(t, V.Zero, 0); q.Turn = b.Turn; if (b.Size != 1) q.Grow(b.Size); /* what was made smaller falls into smaller pieces */ q.At = stand.Place(b.Size == 1 ? t.Balance : t.Balance * b.Size); q.Was = q.At; q.WasTurn = q.Turn; q.Piece = true; q.broke = 0.8f; V r = q.At - b.At; q.Speed = b.At_(r) + push * (1 / MathF.Max(1, b.Weight)) + r.Unit * 1.2f; q.Spin = b.Spin + new V(r.Z, 0, -r.X);
        }
        return Math.Max(2, n);
    }
}
