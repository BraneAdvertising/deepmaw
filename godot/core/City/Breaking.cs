using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Deepmaw.Core;

/// <summary>What the breaking needs to know of the town.</summary>
public interface IHouses
{
    /// <summary>Numbers of the buildings that still stand and lie within r of the point; returns how many were written.</summary>
    int Near(float x, float z, float r, Span<int> found);
    /// <summary>The building as rooms. Called once, when it is first damaged.</summary>
    House Open(int id);
    /// <summary>Opened for nothing: no room of it was hit, it is a whole house again.</summary>
    void Shut(int id) { }
    /// <summary>False only if no room of this untouched house can lie within r of the line a-b: then it need not be opened.</summary>
    bool Reaches(int id, float ax, float ay, float az, float bx, float by, float bz, float r) => true;
    /// <summary>Nothing of it stands any more.</summary>
    void Gone(int id);
    /// <summary>Stands something here that this monster swallows as one mouthful (a block of a far town)?</summary>
    bool Whole(Monster m, float x, float z, float r) => false;
}

/// <summary>Rooms that left a house in one blow, for the picture: dust, glass, the piece in the jaws.</summary>
public enum BlowKind : byte { Bite, Blow, Ray, Fall }
public readonly record struct Blow(int House, BlowKind Kind, float X, float Y, float Z, float Radius, int Rooms, int By);

/// <summary>A part of a house that has lost its hold. It stands for a moment, leans, drops or turns over its hinge, and lands. All of its movement follows from these numbers.</summary>
public sealed class Fall
{
    public int Id, House, By, Lowest, Highest; public int[] Rooms; public float Mass;
    /// <summary>The line it turns about, the way it leans, how far it has turned (radians) and dropped (metres).</summary>
    /* a tower that goes over: how much of its way down it has already struck the neighbours with */ public bool Tower; public int Swept; public float HingeX, HingeY, HingeZ, DirX, DirZ, Angle, Turning, Drop, Falling, Time, Hold, Lean, Accel, FreeAngle, MidX, MidY, MidZ, Tall, Wide, Ground;
    /// <summary>What it breaks into, and when the pile has sunk into the rubble.</summary>
    public Lump[] Lumps = Array.Empty<Lump>(); public float GoneAt = float.MaxValue; public bool Straight, Sinks, Landed, /* only to be seen: a body has these rooms already, it breaks nothing and leaves no food */ Only, /* a body ran it down */ Felled; public float PrevAngle, PrevDrop;
}

/// <summary>Houses that break: bites, blows and rays take rooms, what cannot hold gives notice and comes down, what lands wrecks what it lands on (web: js/destroy.js, js/stress.js, Monster.eatBuildings).
/// Same blows, same ruin on every computer: random numbers come from the house and the count of falls alone.</summary>
public sealed class Breaking : ISystem
{
    /// <summary>What a room weighs, and how much of that feeds: a house is mostly stone (web: CELL_MASS 5.2 x 1.25, BLD_EFF).</summary>
    public const float RoomMass = 6.5f, Feeds = 0.22f;
    /// <summary>From this size on a mouth takes whole rooms (web: CELL_EAT_R).</summary>
    public const float BiteR = 1.92f;
    const int SmallGroup = 14;
    readonly World world; readonly IHouses town;
    public readonly Dictionary<int, House> Houses = new();
    public readonly List<Fall> Falls = new(); public readonly Mounds Mounds = new();
    /// <summary>Piles that lie there with their big lumps: at most Piles, each for LieFor seconds.</summary>
    public readonly List<Fall> Lying = new(); const int Piles = 16; const float LieFor = 150;
    public float GroundAt(float x, float z) => world.Island.HeightAt(x, z);
    /// <summary>Falls that landed and blows since the picture last looked; the picture clears them.</summary>
    public readonly List<Blow> Blows = new(64); public readonly List<Fall> Landed = new(8);
    /// <summary>A house being judged on a worker thread. The verdict is used Delay steps later, never sooner, so that fast and slow computers break the same rooms in the same step.</summary>
    sealed class Verdict { public House House; public int By, Seen, Cut; public bool Go; public long Due; public Task Work; public readonly List<int> Loose = new(), Weak = new(); public Action Run; public Verdict() { Run = () => { var s = Still; Statics.Loose(s, Loose); if (Loose.Count > 0) foreach (int k in Loose) s.Take(k); Cut = Statics.Weak(s, Weak); }; } public House Still; }
    const int Delay = 6;
    readonly List<Verdict> court = new(); readonly Stack<Verdict> idle = new();
    readonly Queue<(int House, int By)> judge = new(); readonly HashSet<int> waiting = new();
    readonly List<(int House, int By, float Time)> strained = new();
    /// <summary>What sags in a house that has been given notice, for the eye: the middle and the lowest floor of the rooms that will go (metres from the corner of the house), how wide they reach, since when and how long.</summary>
    public readonly record struct Sagging(float X, float Y, float Z, float Wide, float Since, float Lasts); public readonly Dictionary<int, Sagging> Sags = new();
    void Sag(House h, List<int> weak, float lasts) { float x = 0, z = 0, y = 1e9f, r = 0; foreach (int k in weak) { var (a, b, c) = h.Middle(k); x += a; z += c; y = MathF.Min(y, b); } x /= weak.Count; z /= weak.Count; foreach (int k in weak) { var (a, _, c) = h.Middle(k); r = MathF.Max(r, (a - x) * (a - x) + (c - z) * (c - z)); } Sags[h.Id] = new(x - h.X0, y - 0.5f * h.Cy - h.Y0, z - h.Z0, MathF.Sqrt(r) + House.Room * 0.6f, world.Time, lasts); }
    /// <summary>How large the one is who did it, 1 if nobody.</summary>
    public float SizeOf(int who) => (uint)who < (uint)world.Monsters.Count ? world.Monsters[who].R : 1;
    public int StrainedCount => strained.Count; /* a house that is about to go, for the cracks and the dust that announce it */ public House Strained(int i) => Houses[strained[i].House];
    readonly int[] near = new int[256], gone = new int[32768]; readonly List<int> rooms = new(4096), group = new(4096); byte[] mark = new byte[4096]; int[] stack = new int[4096];
    int falls; float biteIn; int bites; public double Wrecked, Eaten, Rubble;

    // ---- online (core/Net/TownNet.cs). The host tells every hit that took rooms, with its step (Late: after the judging of that step, by a landing mass, a shell, a tail); a guest strikes the same and
    // works out the rest itself: what hangs free, what gives way, and when.
    public readonly record struct Struck(BlowKind Kind, long Tick, bool Late, float Ax, float Ay, float Az, float Bx, float By, float Bz, float R, int Who, int Most);
    public Action<Struck> Told; /* guest: nobody bites here, and landing masses wreck nothing by themselves */ public bool Follows; long judged = -1; bool landing; /* Late: after the judging of this step */
    /// <summary>Guest: nothing is under way, so steps can be skipped.</summary>
    public bool Still => judge.Count == 0 && court.Count == 0 && strained.Count == 0 && Falls.Count == 0;
    static float Even(float v) => MathF.Round(v * 64) / 64;   // hits lie on a grid of 1.6 cm: what is sent is exactly what was struck

    public Breaking(World w, IHouses t) { world = w; town = t; }

    /// <summary>Takes the rooms within r of the line a-b out of every house there. Returns how many; nothing is paid here.</summary>
    public int Strike(BlowKind kind, float ax, float ay, float az, float bx, float by, float bz, float r, int who, int most = 400)
    {
        ax = Even(ax); ay = Even(ay); az = Even(az); bx = Even(bx); by = Even(by); bz = Even(bz); r = Even(r); float mx = (ax + bx) / 2, mz = (az + bz) / 2, half = MathF.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)) / 2; int n = town.Near(mx, mz, half + r + 1, near), all = 0;
        Array.Sort(near, 0, n);   // the order of the town's lists must not decide who is hit first
        for (int i = 0; i < n && all < most; i++)
        {
            var known = Houses.TryGetValue(near[i], out var h); if (!known) { if (!town.Reaches(near[i], ax, ay, az, bx, by, bz, r)) continue; h = town.Open(near[i]); } if (h == null || h.Count == 0) continue;
            int k = h.Carve(ax, ay, az, bx, by, bz, r, gone.AsSpan(0, Math.Min(gone.Length, most - all)), kind == BlowKind.Ray ? 0.9f : 0, world.Time); if (k == 0) { if (!known) town.Shut(near[i]); continue; }
            if (!known) Houses[near[i]] = h; all += k; Wrecked += k * RoomMass; float sx = 0, sy = 0, sz = 0; for (int q = 0; q < k; q++) { var (x, y, z) = h.Middle(gone[q]); sx += x; sy += y; sz += z; }
            h.From(ax, az); Hit(h, kind, sx / k, sy / k, sz / k, r, k, who); if (kind == BlowKind.Fall && most is TowerTip or TowerFall && k >= 8 && !h.Toppled) { h.Toppled = true; h.Shaken(Math.Max(k, 14)); } if (kind != BlowKind.Ray && k >= Shove) { group.Clear(); for (int q = 0; q < k; q++) group.Add(gone[q]); Shoved(h, who); }
        }
        if (kind == BlowKind.Fall) Heap(ax, az, bx, bz, r, all);
        if (all > 0) Told?.Invoke(new Struck(kind, world.Tick, landing || judged == world.Tick, ax, ay, az, bx, by, bz, r, who, most)); return all;
    }
    /// <summary>The lumps of the piles stop who is small.</summary>
    public bool Push(ref float x, ref float z, float radius, float y0, float y1) { bool moved = false; foreach (var f in Lying) if (world.Time < f.GoneAt) foreach (var l in f.Lumps) moved |= l.Push(ref x, ref z, radius, y0, y1, world.Time); return moved; }
    void Hit(House h, BlowKind kind, float x, float y, float z, float r, int n, int who)
    {
        if (kind is BlowKind.Bite or BlowKind.Blow) h.Shaken(n); /* not what falls on it: one house would bring down the next through the whole town */ if (kind == BlowKind.Bite) Bitten(h.Id, x, y, z, r, n, who); else Show(new Blow(h.Id, kind, x, y, z, r, n, who));
        if (h.Count == 0) town.Gone(h.Id); else if (waiting.Add(h.Id)) judge.Enqueue((h.Id, who));
    }

    /// <summary>A body strikes with many limbs at once: what they take out of one house in one step is one blow for eye and ear.</summary>
    void Bitten(int house, float x, float y, float z, float r, int n, int who)
    {
        for (int i = 0; i < bitten.Count; i++) if (bitten[i].House == house && bitten[i].By == who) { var b = bitten[i]; float t = n / (float)(b.Rooms + n); bitten[i] = b with { X = b.X + (x - b.X) * t, Y = b.Y + (y - b.Y) * t, Z = b.Z + (z - b.Z) * t, Radius = MathF.Max(b.Radius, r), Rooms = b.Rooms + n }; return; }
        bitten.Add(new Blow(house, BlowKind.Bite, x, y, z, r, n, who));
    }
    readonly List<Blow> bitten = new(16); void Show(Blow b) { if (Blows.Count < 512) Blows.Add(b); world.Emit(EventKind.Break, b.X, b.Y, b.Z, MathF.Cbrt(b.Rooms) * House.Room * 0.5f, b.By); }
    void Shown() { if (bitten.Count == 0) return; foreach (var b in bitten) Show(b); bitten.Clear(); }

    public void Step(World w, float dt)
    {
        Shown(); if (w.Isles?.Skies is { Out: true }) return; /* no house is left */ if (!Follows) Dig(); if (!Follows) foreach (var m in w.Monsters) if (m.Alive && m.R >= BiteR && town.Near(m.X, m.Z, Body.Bodies.Reach * m.R + 1, near) > 0) w.Bodies.Of(m, w.Fights?[m.Id]); /* every step, or its feet would not stand where one sees them */ if (!Follows && (biteIn -= dt) <= 0) { biteIn = 0.05f; bites++; for (int i = 0; i < w.Monsters.Count; i++) if (w.Monsters[i].Alive && (w.Monsters[i].R < 10 || (bites + i & 1) == 0)) Bite(w.Monsters[i]); Shown(); /* a big body covers less of its own length in that time: ten times a second is enough, and half the words online */ }
        if (!Follows) Tread(); judged = w.Tick; for (int left = 4; left > 0 && judge.Count > 0; left--) { var (id, by) = judge.Dequeue(); if (InCourt(id)) { judge.Enqueue((id, by)); continue; } waiting.Remove(id); if (Houses[id].Count > 0) Sue(Houses[id], by, false); }
        /* first one whose notice is over: in the queue behind all others half a tower that could not hold stood for 2.7 s when a giant had struck thirty houses. Then one of the others, two if many wait: up to four come in with every step */
        for (int i = 0; i < court.Count; i++) if (court[i].Go && court[i].Due <= w.Tick) { Close(i); break; }
        for (int i = 0, let = court.Count > 10 ? 2 : 1; i < court.Count && let > 0; i++) if (court[i].Due <= w.Tick) { Close(i--); let--; }
        for (int i = strained.Count - 1; i >= 0; i--)
        {
            var s = strained[i]; if ((s.Time -= dt) > 0 || InCourt(s.House)) { strained[i] = s; continue; }
            strained.RemoveAt(i); var h = Houses[s.House]; if (h.Count > 0) Sue(h, s.By, true);
        }
        for (int i = Falls.Count - 1; i >= 0; i--) if (Falls[i].Tower && !Follows) Sweep(Falls[i]);
        foreach (var f in Falls) if (!f.Only && !f.Sinks && !f.Straight && f.Lowest > 0 && (w.Tick + f.Id & 3) == 0 && f.HingeY - f.Drop > f.Ground + 3 && !Rests(f)) { f.Straight = true; f.Time = MathF.Max(f.Time, f.Hold); f.Falling = MathF.Max(f.Falling, 1); }
        for (int i = Falls.Count - 1; i >= 0; i--) if (Move(Falls[i], dt)) { var f = Falls[i]; Falls.RemoveAt(i); landing = true; Land(f); landing = false; }
    }
    /// <summary>From this size on the ground breaks round a foot that comes down. A giant's legs stand so wide apart that whole rows of houses lay unhurt between them: at R 60 it walked over eleven houses of 18 m and not a room was gone.</summary>
    const float Weighty = 14; readonly List<int> trod = new();
    void Tread()
    {
        for (int i = 0; i < world.Monsters.Count; i++)
        {
            var m = world.Monsters[i]; if (trod.Count <= i) trod.Add(m.Steps); if (trod[i] == m.Steps) continue; trod[i] = m.Steps; if (!m.Alive || m.R < Weighty || m.R > 400 || m.Air) continue;
            float k = Num.Smooth(Weighty, 45, m.R), r = m.R * Num.Lerp(0.2f, 0.42f, k), high = m.Y + 0.6f * r; Strike(BlowKind.Fall, m.TrodX, high, m.TrodZ, m.TrodX + (m.X - m.TrodX) * 0.8f * k, high, m.TrodZ + (m.Z - m.TrodZ) * 0.8f * k /* and inwards, to under the body */, r, i, 700);
        }
    }
    void Close(int i) { var v = court[i]; v.Work.Wait(); court.RemoveAt(i); Sentence(v); idle.Push(v); }
    void Again(House h, int by) { if (h.Count > 0 && waiting.Add(h.Id)) judge.Enqueue((h.Id, by)); }

    /// <summary>What one room feeds, by species and size (R 2.5, 5, 8, 14, 30, 60). The body clears a narrower lane than the two balls did that struck before it, a slim one more so than one that walks on its fists:
    /// with these shares a walk of 20 s through the blocks feeds each of them as it did (test/city blocks).</summary>
    static readonly float[][] rich = { new[] { 0.8f, 1, 1.25f, 1.55f, 1.68f, 1.6f }, new[] { 0.7f, 0.75f, 0.85f, 1.24f, 1.76f, 2.7f }, new[] { 0.6f, 0.65f, 0.82f, 1.12f, 1.43f, 1.72f }, new[] { 1, 1.5f, 1.67f, 1.86f, 1.38f, 1.15f } }; static readonly float[] sizes = { 2.5f, 5, 8, 14, 30, 60 };
    static float Rich(Monster m) { var t = rich[(int)m.Species]; int i = 0; while (i < 5 && m.R > sizes[i]) i++; return i == 0 ? t[0] : Num.Lerp(t[i - 1], t[i], Num.Clamp01((m.R - sizes[i - 1]) / (sizes[i] - sizes[i - 1]))); }
    public double Fed;
    void Bite(Monster m)
    {
        if (m.R < BiteR || m.Downed > 0) return; var fight = world.Fights?[m.Id]; if (fight is { Down: > 0 }) return; int n = Press(m, fight, m.Id);
        if (n > 0) { float fed = n * RoomMass * Rich(m); Fed += fed; m.Gain(fed * Feeds, Growth.LateBonus(m.R)); /* as with everything else it eats: without it a monster of 40 m starved among houses */ Eaten += n * RoomMass; }
    }
    /// <summary>Every room that the body touches in the pose one sees goes, for whoever is to blame. Nothing goes before it is touched.</summary>
    public int Press(Monster m, Combat.Fighter fight, int who)
    {
        if (town.Near(m.X, m.Z, Body.Bodies.Reach * m.R + 1, near) == 0 || town.Whole(m, m.X, m.Z, 2.2f * m.R)) return 0; int n = 0, most = (int)(40 + 6 * m.R * m.R); float sole = m.Y + 0.02f * m.R + 0.05f;   // the floor it stands on is not in its way
        var limbs = world.Bodies.Of(m, fight); var before = fight is { Sweeping: true } ? world.Bodies.Before(m) : default;
        for (int i = 0; i < limbs.Length && n < most; i++)
        {
            ref readonly var l = ref limbs[i]; int parts = 1; float r = l.R; System.Numerics.Vector3 a = l.A, b = l.B; if (before.Length > 0) { if (l.Part == Combat.Part.Tail) r += 0.04f * m.R; /* fins and hair stand out of it */ a = before[i].A; b = before[i].B; parts = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(MathF.Max((l.A - a).LengthSquared(), (l.B - b).LengthSquared())) / (1.2f * r)), 1, 16); }   /* a tail or an arm that is swung: its whole way since the last step, no gaps */
            float low = sole + r; for (int k = 1; k <= parts && n < most; k++) { float t = k / (float)parts; var p = parts == 1 ? l.A : System.Numerics.Vector3.Lerp(a, l.A, t); var q = parts == 1 ? l.B : System.Numerics.Vector3.Lerp(b, l.B, t); n += Touch(p.X, MathF.Max(p.Y, low), p.Z, q.X, MathF.Max(q.Y, low), q.Z, r, most - n); }
        }
        for (int i = 0; i < holes; i++) { var o = hole[i]; o.Rooms.Sort(); int x = (int)MathF.Round(o.X - o.House.X0), z = (int)MathF.Round(o.Z - o.House.Z0); Take(o.House, x, z, o.Rooms, who); ToldTaken?.Invoke(world.Tick, landing || judged == world.Tick, o.House.Id, x, z, o.Rooms, who); }
        holes = 0; return n;
    }
    /// <summary>What a body took out of one house in one step: the limb that took the most tells which way the rest falls.</summary>
    sealed class Hole { public House House; public readonly List<int> Rooms = new(64); public float X, Z; public int Most; }
    readonly List<Hole> hole = new(); int holes;
    /// <summary>Host: the rooms a body took, once for each house (ascending). A guest gives them to Taken. (Each limb told by itself was too much for the line.)</summary>
    public Action<long, bool, int, int, int, List<int>, int> ToldTaken;
    int Touch(float ax, float ay, float az, float bx, float by, float bz, float r, int most)
    {
        float mx = (ax + bx) / 2, mz = (az + bz) / 2, half = MathF.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)) / 2; int n = town.Near(mx, mz, half + r + 0.1f, near), all = 0; Array.Sort(near, 0, n);
        for (int i = 0; i < n && all < most; i++)
        {
            int id = near[i]; bool known = Houses.TryGetValue(id, out var h); if (!known) { if (!town.Reaches(id, ax, ay, az, bx, by, bz, r)) continue; h = town.Open(id); } if (h == null || h.Count == 0) continue;
            int k = h.Carve(ax, ay, az, bx, by, bz, r, gone.AsSpan(0, Math.Min(gone.Length, most - all)), touch: true); if (k == 0) { if (!known) town.Shut(id); continue; }
            Houses[id] = h; all += k; Hole o = null; for (int q = 0; q < holes; q++) if (hole[q].House == h) o = hole[q]; if (o == null) { if (holes == hole.Count) hole.Add(new Hole()); o = hole[holes++]; o.House = h; o.Rooms.Clear(); o.Most = 0; }
            float sx = 0, sz = 0; for (int q = 0; q < k; q++) { var (x, _, z) = h.Middle(gone[q]); sx += x; sz += z; o.Rooms.Add(gone[q]); }
            if (k > o.Most) { o.Most = k; float ex = bx - ax, ez = bz - az, l2 = ex * ex + ez * ez, t = l2 > 1e-6f ? Num.Clamp01(((sx / k - ax) * ex + (sz / k - az) * ez) / l2) : 0; o.X = ax + ex * t; o.Z = az + ez * t; }
        }
        return all;
    }
    /// <summary>Guest: the rooms that a body took out of a house on the host.</summary>
    public void Taken(int id, int x, int z, List<int> took, int who)
    {
        if (!Houses.TryGetValue(id, out var h)) { h = town.Open(id); if (h == null) return; Houses[id] = h; }
        for (int i = took.Count - 1; i >= 0; i--) if ((uint)took[i] >= (uint)h.Cells.Length || !h.Take(took[i])) took.RemoveAt(i); if (took.Count > 0) Take(h, x, z, took, who);
    }
    void Take(House h, int x0, int z0 /* where the limb was, whole metres from the corner of the house */, List<int> took, int who)
    {
        int k = took.Count; Wrecked += k * RoomMass; float sx = 0, sy = 0, sz = 0; foreach (int q in took) { var (x, y, z) = h.Middle(q); sx += x; sy += y; sz += z; } { float mx = Even(sx / k), mz = Even(sz / k); float much = Even(k * Mounds.PerRoom * Left); Mounds.Add(mx, mz, mx, mz, Even(MathF.Max(6, Mounds.Foot(much))), much); if (!Follows) Crumbs += much; } /* what a body breaks out of a house lies there too: until then only what fell left rubble */ h.From(h.X0 + x0, h.Z0 + z0); Hit(h, BlowKind.Bite, sx / k, sy / k, sz / k, MathF.Cbrt(k) * House.Room * 0.6f, k, who); if (k >= Shove) { group.Clear(); group.AddRange(took); Shoved(h, who); }
    }

    /// <summary>A large body does not eat what it runs into in one go, it breaks it loose (web: js/breakup.js, loose): from Shove rooms on what one step takes out of a house is seen to fall as well. For the eye, the ear and the dust only.</summary>
    void Shoved(House h, int who)
    {
        int now = 0; foreach (var f in Falls) if (f.Only) now++; if (now < Shoves && group.Count >= Shove + now /* the more there are, the larger: a street of small houses would take the places of the tower */) Start(h, who, true, true);
    }
    /// <summary>The share of a room's rubble that stays where a body broke the room out.</summary>
    const float Left = 0.45f;
    /// <summary>Cubic metres of it so far, for the tests.</summary>
    public double Crumbs { get; private set; }
    const int Shove = 5, Shoves = 36; int shoved;

    bool InCourt(int id) { foreach (var v in court) if (v.House.Id == id) return true; return false; }
    /// <summary>Asks what cannot hold. go: the notice is over, what is weak comes down at once.</summary>
    void Sue(House h, int by, bool go)
    {
        var v = idle.Count > 0 ? idle.Pop() : new Verdict(); v.House = h; v.Still = h.Still(); v.By = by; v.Go = go; v.Seen = h.Version; v.Due = world.Tick + Delay; v.Work = Task.Run(v.Run); court.Add(v);
    }
    void Sentence(Verdict v)
    {
        var h = v.House; bool changed = h.Version != v.Seen; if (Those(h, v.Loose)) Release(h, v.By, false);
        if (v.Go) { if (Those(h, v.Weak)) Release(h, v.By, v.Cut >= 0); h.Calm(); Again(h, v.By); return; }
        if (v.Weak.Count > 0 && h.Count > 0) { bool told = false; foreach (var s in strained) told |= s.House == h.Id; if (!told) { float lasts = h.Hard ? Statics.Buckle(v.Weak.Count) : Statics.Notice(v.Weak.Count); strained.Add((h.Id, v.By, lasts)); Sag(h, v.Weak, lasts); } }
        if (changed) Again(h, v.By);
    }
    /// <summary>Those of the rooms that are still there, into the working list.</summary>
    bool Those(House h, List<int> from) { rooms.Clear(); foreach (int k in from) if (h.Cells[k] != 0) rooms.Add(k); return rooms.Count > 0; }

    /// <summary>The rooms in the list leave the house, each connected group as one falling mass.</summary>
    void Release(House h, int by, bool crushed)
    {
        int n = h.Cells.Length, L = h.Layer; if (mark.Length < n) { mark = new byte[n]; stack = new int[n]; }
        int total = rooms.Count; for (int i = 0; i < total; i++) mark[rooms[i]] = 1;
        for (int i = 0; i < total; i++)
        {
            int k0 = rooms[i]; if (mark[k0] != 1) continue; group.Clear(); int sp = 0; stack[sp++] = k0; mark[k0] = 2;
            while (sp > 0) { int k = stack[--sp], r = k % L, x = r % h.Nx, z = r / h.Nx; group.Add(k); if (x > 0) Go(k - 1); if (x < h.Nx - 1) Go(k + 1); if (z > 0) Go(k - h.Nx); if (z < h.Nz - 1) Go(k + h.Nx); if (k >= L) Go(k - L); if (k + L < n) Go(k + L); void Go(int j) { if (mark[j] == 1) { mark[j] = 2; stack[sp++] = j; } } }
            Start(h, by, crushed && group.Count * 2 > total);
        }
        for (int i = 0; i < total; i++) mark[rooms[i]] = 0; for (int i = 0; i < total; i++) h.Take(rooms[i]); Wrecked += total * RoomMass; if (h.Count == 0) town.Gone(h.Id);
    }

    void Start(House h, int by, bool crushed, bool only = false)
    {
        group.Sort(); int n = group.Count, L = h.Layer, held = 0; float mx = 0, my = 0, mz = 0, cx = 0, cy = 0, cz = 0; int lo = group[0] / L, hi = group[n - 1] / L;
        foreach (int k in group)
        {
            var (x, y, z) = h.Middle(k); mx += x; my += y; mz += z; int r = k % L, i = r % h.Nx, j = r / h.Nx; if (only) continue;
            if (i > 0 && Holds(k - 1) || i < h.Nx - 1 && Holds(k + 1) || j > 0 && Holds(k - h.Nx) || j < h.Nz - 1 && Holds(k + h.Nx) || k >= L && Holds(k - L)) { cx += x; cy += y; cz += z; held++; }
        }
        bool Holds(int j) => h.Cells[j] != 0 && mark[j] == 0;
        mx /= n; my /= n; mz /= n; var f = new Fall { Only = only, Id = only ? -1 - shoved++ : falls++, House = h.Id, By = by, Rooms = group.ToArray(), Felled = h.Hard && !only && !h.Toppled /* who pushed the first tower is fed by that one */, Lowest = lo, Highest = hi, Mass = n * RoomMass, MidX = mx, MidY = my, MidZ = mz, Tall = (hi - lo + 1) * h.Cy }; f.Wide = MathF.Sqrt(n / (float)(hi - lo + 1)) * h.Cx;
        float dx = 0, dz = 0; if (held > 0) { cx /= held; cy /= held; cz /= held; dx = mx - cx; dz = mz - cz; } else if (by >= 0) { dx = mx - h.HitX; dz = mz - h.HitZ; }   // away from the last hit, not from the monster: online a guest sees the monster a little elsewhere, but strikes at the same point
        float d = MathF.Sqrt(dx * dx + dz * dz); bool flat = held > 0 && d < 0.3f * f.Wide;
        if (!only && n >= 60 && f.Tall >= 21 && f.Tall >= 1.4f * f.Wide)
        {   // a tower goes the way it was pushed: away from where it was struck. Struck in its middle, it goes to the side on which its foot has lost the most
            f.Tower = true; flat = false; dx = h.X0 + h.Xs[h.Nx] / 2 - h.PushX; dz = h.Z0 + h.Zs[h.Nz] / 2 - h.PushZ; if (float.IsNaN(dx) || dx * dx + dz * dz < 0.06f * f.Wide * f.Wide) { float ox = 0, oz = 0; int lost = 0; for (int k = lo * L, e = Math.Min(h.Cells.Length, (lo + 2) * L); k < e; k++) if (h.Was[k] != 0 && h.Cells[k] == 0 && mark[k] == 0) { var (x, _, z) = h.Middle(k); ox += x; oz += z; lost++; } if (lost > 0) { dx = ox / lost - mx; dz = oz / lost - mz; } }
            d = MathF.Sqrt(dx * dx + dz * dz);
        } /* a floor between walls comes down flat, it does not swing on a hinge */ if (d < 0.35f && h.Hard && by >= 0) { dx = mx - h.HitX; dz = mz - h.HitZ; d = MathF.Sqrt(dx * dx + dz * dz); } if (d < 0.35f) { float a = h.Hash(f.Id, n, 7) * Num.Tau; dx = MathF.Cos(a); dz = MathF.Sin(a); d = 1; } f.DirX = dx /= d; f.DirZ = dz /= d;
        if (held > 0 && !f.Tower) { f.HingeX = cx; f.HingeY = cy - h.Cy * 0.5f; f.HingeZ = cz; }
        else { float far = 0; foreach (int k in group) { var (x, _, z) = h.Middle(k); far = MathF.Max(far, (x - mx) * dx + (z - mz) * dz); } f.HingeX = mx + dx * (far + h.Cx * 0.5f); f.HingeZ = mz + dz * (far + h.Cz * 0.5f); f.HingeY = h.Y0 + lo * h.Cy; }
        float T = 1.7f + 0.9f * MathF.Sqrt(f.Tall / 10); f.Accel = 3.2f / (T * T); f.Straight = held == 0 || crushed || flat; f.Turning = crushed ? 0.2f : held > 0 ? 0.05f : 0.12f; f.Lean = 0.064f; f.Hold = Math.Clamp(0.22f + 0.0016f * n, 0.24f, 0.5f);
        if (f.Tower) { f.Straight = held == 0 && lo > 0; f.Turning = 0.06f; f.Lean = 0.11f; f.Hold = f.Straight ? 0.3f : Math.Clamp(0.5f + 0.006f * f.Tall, 0.6f, 1.1f); f.Accel *= 0.85f; }   // it leans first, for up to a second
        f.FreeAngle = f.Tower ? 1.35f : Math.Clamp(0.35f + f.Tall / f.Wide * 0.9f, 0.35f, 1.3f); f.Sinks = !f.Tower && (held == 0 && !only && n >= 60 && f.Tall > 0.9f * f.Wide && h.Hash(f.Id, n, 3) < 0.6f || h.Hard && crushed && !only && (n >= SmallGroup && f.Tall < 1.4f * f.Wide /* a low house has no way to topple: its floors come down on each other */)); f.Ground = world.Island.HeightAt(mx, mz); if (f.Sinks) f.HingeY = h.Y0 + lo * h.Cy; if (only) { f.Hold = 0.02f; f.Sinks = true; f.Turning = Math.Clamp(9 / f.Tall, 0.15f, 0.9f); f.HingeY = h.Y0 + lo * h.Cy; } if (n < SmallGroup) { f.Hold = 0; f.Straight = true; f.Turning = 0.6f; }
        if (!f.Sinks && !only) f.Lumps = Lump.Of(h, f); /* what sinks into itself is one crushed heap (shaders/city/ruin.gdshader) */ Falls.Add(f);
    }

    /// <summary>A tower on its way down strikes the houses it falls on, its top first; the rest of its length does when it lands (Land).</summary>
    /// <summary>A tower that falls on another house can bring that down as well, but the second one nobody else: one link, or the whole town went over like dominoes. Told to guests by how many rooms the blow may take at most.</summary>
    const int TowerTip = 221, TowerFall = 361; bool Second(Fall f) => Houses[f.House].Toppled;
    void Sweep(Fall f)
    {
        if (f.Swept >= 3 || f.Angle < 0.6f + 0.3f * f.Swept) return; f.Swept++; float s = MathF.Sin(f.Angle), c = MathF.Cos(f.Angle), a = 0.55f * f.Tall, b = f.Tall, y = f.HingeY - f.Drop, r = Math.Clamp(0.35f * f.Wide, 3, 12); landing = true;
        Strike(BlowKind.Fall, f.HingeX + f.DirX * s * a, y + c * a, f.HingeZ + f.DirZ * s * a, f.HingeX + f.DirX * s * b, y + c * b, f.HingeZ + f.DirZ * s * b, r, f.By, Second(f) ? 220 : TowerTip); landing = false;
    }
    /// <summary>Whether anything of its house still touches a mass from below or from the side. It turned on, twenty metres up, for three seconds after the stump it had tipped off was gone: from then on it drops as it turns.</summary>
    public bool Rests(Fall f)
    {
        var h = Houses[f.House]; if (h.Count == 0) return false; var c = h.Cells; int L = h.Layer, nx = h.Nx, nz = h.Nz;
        foreach (int k in f.Rooms) { int q = k % L, x = q % nx, z = q / nx; if (k >= L && c[k - L] != 0 || x > 0 && c[k - 1] != 0 || x < nx - 1 && c[k + 1] != 0 || z > 0 && c[k - nx] != 0 || z < nz - 1 && c[k + nx] != 0) return true; } return false;
    }
    /// <summary>True when it has landed.</summary>
    static bool Move(Fall f, float dt)
    {
        f.PrevAngle = f.Angle; f.PrevDrop = f.Drop; f.Time += dt; if (f.Time < f.Hold) { float u = f.Time / f.Hold; f.Angle = (f.Sinks ? 0.02f : f.Lean) * u * u; return false; }
        if (f.Sinks) { if (f.Only) f.Angle = MathF.Min(0.9f, f.Angle + f.Turning * dt); /* pushed over as it comes down */ f.Falling += 15 * dt; f.Drop += f.Falling * dt; return f.Drop > f.Tall * 0.85f + (f.HingeY - f.Ground); }
        f.Turning += f.Accel * (0.28f + MathF.Sin(MathF.Min(f.Angle, 1.5f))) * dt; f.Angle += f.Turning * dt; float room = f.HingeY - f.Ground;
        if (f.Straight) { f.Falling += 26 * dt; f.Drop += f.Falling * dt; if (f.Drop > room) { f.Drop = MathF.Max(0, room); f.Falling = 0; } }
        // the far top corner of the mass: down when it reaches the street
        float top = f.HingeY - f.Drop + f.Tall * MathF.Cos(f.Angle) - f.Wide * MathF.Sin(f.Angle); return f.Angle > 1.45f || f.Time > 12 || f.Straight && f.Drop >= room && f.Angle > f.FreeAngle || !f.Straight && f.Angle > 0.2f && top <= f.Ground + 1;
    }

    void Land(Fall f)
    {
        if (f.Only) { f.Landed = true; if (Landed.Count < 512) Landed.Add(f); f.GoneAt = world.Time + 9; return; }
        // a mass that toppled strikes along its whole length, one that sank or dropped only where it stood
        f.Landed = true; if (Landed.Count < 512) Landed.Add(f); f.GoneAt = world.Time + LieFor; if (f.Lumps.Length > 0) { Lump.Settle(Houses[f.House], f); Lying.RemoveAll(q => world.Time > q.GoneAt); if (Lying.Count >= Piles) { Lying[0].GoneAt = world.Time; Lying.RemoveAt(0); } Lying.Add(f); } float lies = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall, r = Math.Clamp(f.Wide * 0.5f, 3, 18), x0 = f.HingeX + f.DirX * lies * 0.3f, z0 = f.HingeZ + f.DirZ * lies * 0.3f, x1 = f.HingeX + f.DirX * lies * 0.95f, z1 = f.HingeZ + f.DirZ * lies * 0.95f, x = (x0 + x1) / 2, z = (z0 + z1) / 2, g = world.Island.HeightAt(x, z);
        if (f.Sinks) { x0 = x1 = x = f.MidX; z0 = z1 = z = f.MidZ; r = Math.Clamp(f.Wide * 0.7f, 3, 22); }
        bool paid = f.Felled && f.By >= 0; /* the heap is the same on every computer, the meal the host's */ if (paid && !Follows && f.By < world.Monsters.Count && world.Monsters[f.By].Alive) { var m = world.Monsters[f.By]; float fed = Share * f.Rooms.Length * RoomMass * Rich(m); Fed += fed; Eaten += Share * f.Rooms.Length * RoomMass; m.Gain(fed * Feeds, Growth.LateBonus(m.R)); }
        Heap(x0, z0, x1, z1, r, f.Rooms.Length, paid ? 1 - Share : 1); if (Follows) return;   // the ground is the same on every computer; what the landing wrecks is told by the host and heaped in Strike
        if (f.Rooms.Length >= SmallGroup) Strike(BlowKind.Fall, x0, g + MathF.Min(r * 0.8f, 8), z0, x1, g + MathF.Min(r * 0.8f, 8), z1, r, f.By, f.Tower && !Second(f) ? TowerFall : 360);
    }
    /// <summary>Rubble: every tenth room or so is a piece with a small mound of its own, along the line where the mass came down. All of its mass can be eaten, and who eats a piece takes its mound away with it. Every computer makes the same mounds; the food is the host's.</summary>
    /// <summary>Who runs a house down gets this much of what falls at once, the heap has the rest (web: Destruction.finish).</summary>
    const float Share = 0.15f;
    void Heap(float x0, float z0, float x1, float z1, float r, int rooms, float feeds = 1)
    {
        if (rooms <= 0) return; int n = feeds < 1 ? Math.Clamp(rooms / 24, 1, 20) /* what a large body ran down lies in larger pieces: small ones are crumbs to it, and each is a word online */ : Math.Clamp(rooms / 10, 1, 40); float each = rooms * RoomMass / n, size = Growth.RadiusOf(each * 0.5f), part = Even(rooms * Mounds.PerRoom * feeds / n), wide = Even(MathF.Max(Math.Clamp(r * 0.68f, 4, 13), Mounds.Foot(part))); var g = new Rng(unchecked((uint)((int)(Even(x0) * 64) * 73856093 ^ (int)(Even(z1) * 64) * 19349663 ^ rooms * 83492791))); if (!Follows) Rubble += rooms * RoomMass * feeds;
        for (int i = 0; i < n; i++)
        {
            float a = g.Next() * Num.Tau, d = MathF.Sqrt(g.Next()) * r * 0.85f /* a heap, not a carpet */, u = g.Next(), x = Even(x0 + (x1 - x0) * u + MathF.Cos(a) * d), z = Even(z0 + (z1 - z0) * u + MathF.Sin(a) * d); Mounds.Add(x, z, x, z, wide, part); if (Follows) continue;
            int e = world.Food.Add(FoodKind.Debris, x, world.Island.HeightAt(x, z), z, a, size); world.Food.Mass[e] = each * Feeds * feeds; pieces.Add((e, x, z, wide, part));
        }
    }
    readonly List<(int Food, float X, float Z, float R, float Volume)> pieces = new();
    /// <summary>Host: told when a piece of rubble is gone, with the step in which its mound goes.</summary>
    public Action<long, float, float, float, float> ToldDug;
    void Dig() { for (int i = pieces.Count - 1; i >= 0; i--) { var p = pieces[i]; if (world.Food.Alive[p.Food]) continue; pieces[i] = pieces[^1]; pieces.RemoveAt(pieces.Count - 1); Mounds.Take(p.X, p.Z, p.R, p.Volume); ToldDug?.Invoke(world.Tick, p.X, p.Z, p.R, p.Volume); } }
}
