using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>How an animal goes, out of its size and its speed alone. Animals of all sizes move alike at the same number v*v / (g * leg) (Alexander and Jayes, 1983); so a horse ten times as high steps slowly and heavily without a further word.</summary>
public static class Gait
{
    public const float G = 9.81f;
    public static float Froude(float speed, float hip) => speed * speed / (G * hip);
    /// <summary>Metres from one print of a foot to its next.</summary>
    public static float Stride(float speed, float hip) => hip * 2.3f * MathF.Pow(MathF.Max(0.01f, Froude(speed, hip)), 0.3f);
    /// <summary>The share of a stride for which a foot is down. Fitted to horses: 0.65 at a walk, 0.43 at a trot, 0.22 at a gallop.</summary>
    public static float Duty(float speed, float hip) { float f = MathF.Max(0.01f, Froude(speed, hip)); return Math.Clamp(0.46f * MathF.Pow(f, f < 1 ? -0.22f : -0.32f), 0.18f, 0.75f); }
    /// <summary>0 at a walk to 1 at a trot, and 1 at a trot to 2 at a gallop.</summary>
    public static float Kind(float speed, float hip) { float f = Froude(speed, hip); return S(0.42f, 0.62f, f) + S(2.2f, 3.0f, f); static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); } }
    /// <summary>When a leg of a four-legged animal comes down, as a share of the stride: hind left first.</summary>
    public static float Falls(bool fore, bool right, float kind, float pace)
    {
        float walk = (fore ? 0.25f - 0.14f * pace : 0) + (right ? 0.5f : 0), trot = fore ? right ? 1 : 0.5f : right ? 0.5f : 0, run = fore ? right ? 0.57f : 0.45f : right ? 0.12f : 0; return kind <= 1 ? walk + (trot - walk) * kind : trot + (run - trot) * (kind - 1);
    }
    /// <summary>Beats of a wing in a second: mass, span, area (Pennycuick, 1996, in air).</summary>
    public static float Flap(float mass, float span, float area) => MathF.Pow(mass, 0.375f) * MathF.Sqrt(G) * MathF.Pow(span, -23 / 24f) * MathF.Pow(area, -1 / 3f) * MathF.Pow(1.225f, -0.375f);
    /// <summary>Strokes of a tail in a second: all that swim well sweep a fifth of their length and keep speed to sweep in one proportion (a Strouhal number of 0.3).</summary>
    public static float Stroke(float speed, float length) => 0.3f * speed / (0.2f * length);
    /// <summary>What it does when nothing hurries it, metres in a second.</summary>
    public static float Cruise(Beast b) => b.Way switch { Way.Fly when b.Hen => MathF.Sqrt(0.2f * G * b.Hip), Way.Walk => MathF.Sqrt(0.2f * G * b.Hip), Way.Sprawl => MathF.Sqrt(0.1f * G * b.Hip), Way.Slither => 0.1f * MathF.Sqrt(G * b.Length), Way.Swim => 0.55f * MathF.Sqrt(b.Length), _ => MathF.Sqrt(2 * b.Mass * G / (1.225f * 0.8f * MathF.Max(1e-4f, Area(b)))) };
    /// <summary>In a hurry: a gallop, a trot for what cannot gallop, a fast walk for what never runs.</summary>
    public static float Hurry(Beast b) => b.Way switch { Way.Fly when b.Hen => MathF.Sqrt(1.2f * G * b.Hip), Way.Walk => MathF.Sqrt((b.Runs ? b.Pairs > 1 ? 6 : 1.5f : b.Pairs > 1 ? 0.9f : 0.35f) * G * b.Hip), Way.Sprawl => MathF.Sqrt(0.6f * G * b.Hip), _ => 1.8f * Cruise(b) };
    public static float Area(Beast b) => 0.14f * b.Span * b.Span;
}

/// <summary>What it does while it stands. None: it only breathes and sways its tail.</summary>
public enum Doing : byte { None, /* turns its head here and there */ Look, /* head down to the ground */ Eat, /* on its belly, legs folded */ Lie }

/// <summary>Moves one beast over a ground: feet that stay where they stood until they lift, a body that follows its feet. No chance and no engine in it; one step makes no new objects.</summary>
public sealed class Mover
{
    /// <summary>A flyer, or whoever got wings, goes up when this is set (and comes down when it is not); one that is made for the air does so by its speed.</summary>
    public bool Aloft;
    /// <summary>What it is to do; it goes over into it by itself, and gets up before it walks.</summary>
    public Doing Does; float looks, eats, lies; readonly float belly, stoop, bow; /* how far a neck must bend for the mouth to reach the ground */
    /// <summary>Away from a place: how to steer, at the pace of Gait.Hurry.</summary>
    public float Flee(float x, float z) { float away = MathF.Atan2(X - x, Z - z) - Heading; away -= MathF.Tau * MathF.Round(away / MathF.Tau); return Math.Clamp(3 * away, -1.6f, 1.6f); }
    /// <summary>Looks one way for a while, then another: no two times alike, the same on every PC.</summary>
    static float Gaze(float t) { float i = MathF.Floor(t), f = Math.Clamp((t - i) * 4, 0, 1); static float At(float n) { float s = MathF.Sin(n * 12.9898f + 4.1f) * 437.585f; return 2 * (s - MathF.Floor(s)) - 1; } return At(i - 1) + (At(i) - At(i - 1)) * Ease(f); }
    /// <summary>Head and neck of one who looks about or eats.</summary>
    void Rest(float dt)
    {
        var b = Beast; float pace = MathF.Sqrt(Gait.G / MathF.Max(0.05f, b.Hip)), step = MathF.Min(1, dt * 0.9f * pace), go = Speed > 0 ? 0 : 1; looks += ((Does == Doing.Look ? go : 0) - looks) * step; eats += ((Does == Doing.Eat ? go : 0) - eats) * step; float lie = Does == Doing.Lie ? go : 0; lies += Math.Clamp(lie - lies, -0.45f * dt * pace, 0.45f * dt * pace); if (looks < 1e-3f && eats < 1e-3f && lies <= 0) return;
        foreach (var r in b.Rows) if (r.Role == Role.Neck) { int n = r.Bones.Length; if (b.Rows.Exists(static q => q.Role == Role.Grips)) foreach (int j in r.Bones) tip[j] -= stoop * eats / MathF.Max(1, r.Bones.Length - 1) * (j == r.Bones[^1] ? -0.32f : 1) - 0.12f * eats; /* who has a trunk eats with it */ float to = 0.75f * looks * Gaze(Time * 0.16f * pace), up = -0.10f * looks * MathF.Abs(Gaze(Time * 0.16f * pace + 40)), peck = b.Way == Way.Fly || b.Pairs == 1 ? 0.5f + 0.5f * MathF.Max(0, Wave(Time * 0.5f * pace)) : 1; for (int i = 0; i < n; i++) { int j = r.Bones[i]; bool head = i == n - 1 && n > 1; turn[j] += to / n * (head ? 1.4f : 1); tip[j] += head ? -0.32f * stoop * eats * peck + 0.05f * eats * Wave(Time * 0.45f * pace) + up : stoop * eats * peck / MathF.Max(1, n - 1); } }
    }
    float turned;
    /// <summary>On its board: nothing steps, the wheels turn as far as it went.</summary>
    void Roll(float went, Func<float, float, float> ground, V ahead)
    {
        var b = Beast; set = true; turned += went / b.Wheel; if (turned > MathF.Tau) turned -= MathF.Tau; float l = 0.4f * MathF.Max(b.Thing.Size.Z, b.Wheel * 4), f = ground(X + ahead.X * l, Z + ahead.Z * l), k = ground(X - ahead.X * l, Z - ahead.Z * l); Height = (f + k) / 2; tipped = -MathF.Atan((f - k) / (2 * l)); rolled = 0; var stand = Pose.To(new V(X, Height, Z), Heading, tipped, 0);
        var parts = b.Thing.Parts; for (int i = 0; i < Now.Length; i++) { int p = parts[i].Parent; Now[i] = p < 0 ? stand : Now[p]; } foreach (int w in b.Wheels) Now[w] = Now[w].Then(About(b.Joint[w], 0, turned, 0));
    }
    struct Foot { public V Spot, From; public bool Down; public float Clock; }
    public readonly Beast Beast; public readonly Pose[] Now; /* for every part: from its place at rest to its place in the world */ readonly Foot[] feet; readonly float[] turn, tip, roll, aside; readonly int[] legOf; readonly bool[] free;
    public float X, Z, Heading, Speed, Height; public float Time { get; private set; } public float Phase { get; private set; } public float Deep; /* a swimmer's or flyer's own height */
    public bool Flying { get; private set; } float tipped, rolled, low, high, /* how far the hips stoop behind and in front */ beat, fold = 1; readonly V[] trail = new V[512]; int trails; float trod; readonly float front, back; bool set;
    public const float Every = 0.02f; // of its length: how closely a snake remembers its way
    public Mover(Beast b)
    {
        Beast = b; int n = b.Thing.Parts.Count; Now = new Pose[n]; turn = new float[n]; tip = new float[n]; roll = new float[n]; aside = new float[n]; legOf = new int[n]; free = new bool[n]; Array.Fill(legOf, -1); feet = new Foot[b.Legs.Count]; for (int i = 0; i < feet.Length; i++) legOf[b.Legs[i].Bones[0]] = i; front = -1e9f; back = 1e9f; foreach (var l in b.Legs) { front = MathF.Max(front, l.At[0].Z); back = MathF.Min(back, l.At[0].Z); }
        foreach (var l in b.Legs) for (int i = 1; i < 4; i++) free[l.Bones[i]] = true;
        belly = 1e9f; for (int i = 0; i < n; i++) if ((b.Roles[i] & Role.Carries) != 0) { var p = b.Thing.Parts[i]; belly = MathF.Min(belly, p.Pose.At.Y + p.Middle.Y - p.Half.Y); } belly = MathF.Max(0, belly - 0.02f * b.Hip); foreach (var r in b.Rows) if (r.Role == Role.Neck && r.Bones.Length > 0) { var h = b.Thing.Parts[r.Bones[^1]]; V foot = b.Joint[r.Bones[0]], head = b.Joint[r.Bones[^1]]; float neck = (head - foot).Length, reach = foot.Y - 0.25f * h.Half.Length, now = MathF.Asin(Math.Clamp((head.Y - foot.Y) / MathF.Max(1e-4f, neck), -1, 1)), want = -MathF.Asin(Math.Clamp((reach - 1.1f * h.Half.Y) / MathF.Max(1e-4f, neck), 0, 0.97f)); stoop = Math.Clamp(now - want, 0, 2.3f); bow = b.Pairs == 2 && b.Way == Way.Walk && !b.Rows.Exists(static q => q.Role == Role.Grips) ? Math.Clamp(reach - 0.6f * h.Half.Y - 1.1f * neck, 0, 0.22f * b.Hip) : 0; /* and the forelegs give, when the neck alone is too short */ }
    }
    static float Ease(float t) => t * t * (3 - 2 * t);
    static float Wave(float turns) => MathF.Sin(turns * MathF.Tau);
    static Pose About(V at, float turn, float tip, float roll) { var p = Pose.To(V.Zero, turn, tip, roll); return p with { At = at - p.Way(at) }; }
    /// <summary>The body tips about its hips, not about the ground beneath it.</summary>
    Pose Base { get { var p = Pose.To(new V(X, Height, Z), Heading, tipped, rolled); if (Beast.Middle != 0) return p with { At = p.At - p.Way(new V(0, Beast.Middle, 0)) }; float h = Beast.Legs.Count > 0 ? Beast.Hip : 0, back = MathF.Sin(tipped) * h; return p with { At = p.At + new V(-MathF.Sin(Heading) * back, h * (1 - MathF.Cos(tipped)), -MathF.Cos(Heading) * back) }; } }
    /// <summary>Where a foot stands, and whether it bears.</summary>
    public (V At, bool Down) FootOf(int i) => (feet[i].Spot, feet[i].Down);

    public void Step(float dt, float speed, float steer, Func<float, float, float> ground)
    {
        Time += dt; Speed = speed; Heading += steer * dt; V ahead = new(MathF.Sin(Heading), 0, MathF.Cos(Heading)); if (!set) Begin(ground, ahead); X += ahead.X * speed * dt; Z += ahead.Z * speed * dt;
        Array.Clear(turn); Array.Clear(tip); Array.Clear(roll); Array.Clear(aside); var b = Beast; if (b.Wheel > 0) { Roll(speed * dt, ground, ahead); return; } if (b.Way == Way.Slither) { Crawl(speed * dt, ahead, ground); return; }
        Flying = b.Way == Way.Fly && !b.Hen && speed > 0.35f * Gait.Cruise(b) || Aloft && b.Span > 0; if (b.Way == Way.Swim || Flying) { Glide(dt, speed, steer); Hang(false, 0, 0, ground); return; } if (b.Span > 0) Folded();
        float h = MathF.Max(1e-4f, b.Hip), kind = b.Pairs == 2 && b.Runs ? Gait.Kind(speed, h) : 0, stride = Gait.Stride(speed, h), duty = Gait.Duty(speed, h); if (!b.Runs) duty = MathF.Max(0.55f, duty);
        bool still = speed < 0.02f * MathF.Sqrt(Gait.G * h); if (still) { duty = 0.7f; if (Astray(ahead)) Phase += dt * 0.35f * MathF.Sqrt(Gait.G / h); } else Phase += speed * dt / stride; if (Phase >= 4096) Phase -= 4096;
        float period = still ? 1 : stride / speed, go = still ? 0 : MathF.Min(1, speed / (0.25f * MathF.Sqrt(Gait.G * h))); Limbs(kind, go, steer); Rest(dt);
        // the body follows the ground under its hips
        float want, lean = 0, long_ = front - back; if (long_ > 0.2f * h) { float f = ground(X + ahead.X * front, Z + ahead.Z * front), k = ground(X + ahead.X * back, Z + ahead.Z * back); want = k + (f - k) * (-back / long_); lean = -MathF.Atan((f - k) / long_); } else want = ground(X, Z);
        float quick = 1 - MathF.Exp(-dt * 5 * MathF.Sqrt(Gait.G / h) * 0.6f); if (!set) quick = 1; float swing = kind > 1 ? kind - 1 : 0, bob = go * h * (0.012f * MathF.Cos(MathF.Tau * (2 * Phase + 0.25f)) * MathF.Max(0, 1 - kind) + 0.035f * (kind > 1 ? 2 - kind : kind) * MathF.Cos(MathF.Tau * (2 * Phase - 0.25f - duty * 0.0f)) + 0.05f * swing * Wave(Phase + 0.1f));
        Height += (want - Height) * quick; tipped += (lean + 0.09f * swing * Wave(Phase + 0.3f) - tipped) * MathF.Max(quick, swing * 0.5f); rolled = b.Waddle * go * Wave(Phase - 0.02f + duty * 0.5f - 0.25f + 0.25f); set = true;
        V side = new(ahead.Z, 0, -ahead.X); float sway = b.Waddle * go * 0.35f * h * -Wave(Phase + duty * 0.5f - 0.02f);
        // feet: down, or on the way to where the hip will be
        for (int i = 0; i < feet.Length; i++)
        {
            var l = b.Legs[i]; ref var q = ref feet[i]; bool fore = l.Pair == b.Pairs - 1, right = l.Side > 0; float off = b.Pairs == 2 && b.Way == Way.Walk ? Gait.Falls(fore, right, kind, b.Pace) : l.Off, p = Phase - off; p -= MathF.Floor(p); if (still && p >= duty && q.Down && !Off(i, ahead)) p = duty * 0.99f; V home = new(X + side.X * l.Sole.X + ahead.X * l.Sole.Z, 0, Z + side.Z * l.Sole.X + ahead.Z * l.Sole.Z);
            if (p < duty) { if (!q.Down) { q.Spot = Land(home + ahead * (speed * period * MathF.Max(0, duty * 0.5f - p)), ground); q.Down = true; } q.Clock = p / duty; }
            else { if (q.Down) { q.From = q.Spot; q.Down = false; } float t = (p - duty) / (1 - duty); q.Clock = t; V to = Land(home + ahead * (speed * period * ((1 - p) + duty * 0.5f)), ground); float e = Ease(t); V at = V.Mix(q.From, to, e); float up = b.Lift * h * (1 + 0.8f * kind) * 4 * t * (1 - t) * (1.2f - 0.4f * t), floor = ground(at.X, at.Z); q.Spot = at with { Y = MathF.Max(at.Y, floor) + up }; }
        }
        if (lies > 0) for (int i = 0; i < feet.Length; i++) { var l = b.Legs[i]; V s = l.Sole; s += new V(0.10f * h * l.Side, 0, (b.Pairs == 2 && l.Pair == 1 ? 0.10f : 0.24f) * h) * lies; feet[i].Spot = Land(new V(X + side.X * s.X + ahead.X * s.Z, 0, Z + side.Z * s.X + ahead.Z * s.Z), ground); feet[i].Down = true; feet[i].Clock = 0; }
        // the hips stoop until every foot that stands, or soon will, is in reach; then they rise again
        float rise = MathF.Exp(-dt * 3 * MathF.Sqrt(1 / MathF.Max(0.02f, h))); low *= rise; high *= rise; float level = tipped; bob -= belly * Ease(lies); high = MathF.Max(high, bow * eats); for (int pass = 0; pass < 3; pass++)
        {
            float mean = long_ > 0.2f * h ? low + (high - low) * (-back / long_) : low; tipped = level + (long_ > 0.2f * h ? MathF.Atan((high - low) / long_) : 0); Hang(true, bob - mean, sway, ground); if (pass == 2) break; float needLow = 0, needHigh = 0; for (int i = 0; i < feet.Length; i++) { var l = b.Legs[i]; float w = feet[i].Down ? 1 : Ease(Math.Clamp(feet[i].Clock * 2 - 1, 0, 1)); if (w <= 0) continue; float n = Short(l, Now[b.Thing.Parts[l.Bones[0]].Parent].Place(l.At[0]), Sole(i, ground).Place(l.At[3])) * w; if (long_ > 0.2f * h && l.At[0].Z > (front + back) / 2) needHigh = MathF.Max(needHigh, n); else needLow = MathF.Max(needLow, n); } if (needLow < 1e-4f * h && needHigh < 1e-4f * h) break; low = MathF.Min(0.45f * h, low + needLow); high = MathF.Min(0.45f * h, high + needHigh);
        }
        tipped = level;
    }
    /// <summary>By how much a hip must come down for its foot to reach.</summary>
    static float Short(Leg l, V hip, V ankle) { float r = 0.985f * l.Length; V d = hip - ankle; float flat = d.X * d.X + d.Z * d.Z, high = MathF.Sqrt(MathF.Max(0.05f * r * r, r * r - flat)); return d.Y - high; }
    static V Land(V p, Func<float, float, float> ground) => p with { Y = ground(p.X, p.Z) };
    float pace, idle, lift; Func<float, float, float> flat; float floor;
    /// <summary>For one whose place somebody else decides (a body of the physics, another computer): it is there now and looks that way, on ground of this height; the legs find the steps that go with it. After a leap it stands anew.</summary>
    public void Follow(float dt, V at, float heading)
    {
        if (dt <= 0) return; flat ??= (x, z) => floor; float way = heading - Heading; way -= MathF.Tau * MathF.Round(way / MathF.Tau); V ahead = new(MathF.Sin(heading), 0, MathF.Cos(heading)); float dx = at.X - X, dz = at.Z - Z, far = MathF.Sqrt(dx * dx + dz * dz), v = (dx * ahead.X + dz * ahead.Z) / dt; if (!set || far > 0.5f * Beast.Length + 2 * Gait.Hurry(Beast) * dt || MathF.Abs(at.Y - floor) > Beast.Length) { set = false; v = far = way = pace = 0; Heading = heading; }
        float least = 0.03f * MathF.Sqrt(Gait.G * MathF.Max(0.05f, Beast.Hip)); pace += (MathF.Max(0, v) - pace) * (1 - MathF.Exp(-10 * dt)); if (pace < least) pace = v < least ? 0 : pace; floor = at.Y; idle = pace > 0 ? 0 : idle + dt; Does = idle > 1.5f ? Doing.Look : Doing.None;
        lift += ((Beast.Way == Way.Fly && !Beast.Hen && pace > 0.35f * Gait.Cruise(Beast) ? 0.6f * Beast.Span : 0) - lift) * MathF.Min(1, 2.5f * dt); Deep = floor + Beast.Middle + lift; float turn = way / dt; V to = new(MathF.Sin(Heading + way), 0, MathF.Cos(Heading + way)); X = at.X - to.X * pace * dt; Z = at.Z - to.Z * pace * dt; Step(dt, pace, turn, flat);
    }
    void Begin(Func<float, float, float> ground, V ahead)
    {
        Height = ground(X, Z); for (int i = 0; i < feet.Length; i++) { V s = Beast.Legs[i].Sole; feet[i] = new Foot { Down = true, Spot = Land(new V(X + ahead.Z * s.X + ahead.X * s.Z, 0, Z - ahead.X * s.X + ahead.Z * s.Z), ground) }; feet[i].From = feet[i].Spot; }
        for (int i = 0; i < trail.Length; i++) trail[i] = new V(X, 0, Z) - ahead * (i * Every * Beast.Length); trails = 0;
    }
    bool Astray(V ahead) { for (int i = 0; i < feet.Length; i++) if (!feet[i].Down || Off(i, ahead)) return true; return false; }
    bool Off(int i, V ahead) { V s = Beast.Legs[i].Sole; float dx = feet[i].Spot.X - (X + ahead.Z * s.X + ahead.X * s.Z), dz = feet[i].Spot.Z - (Z - ahead.X * s.X + ahead.Z * s.Z); return dx * dx + dz * dz > 0.006f * Beast.Hip * Beast.Hip; }

    /// <summary>What neck, back and tail do while the legs go.</summary>
    void Limbs(float kind, float go, float steer)
    {
        var b = Beast; if (b.Angry) foreach (var r in b.Rows) if (r.Role == Role.Neck) { for (int i = 0; i < r.Bones.Length; i++) tip[r.Bones[i]] += i == r.Bones.Length - 1 ? -0.12f : 0.3f / MathF.Max(1, r.Bones.Length - 1); } else if (r.Role == Role.Swings && r.Bones.Length > 1) foreach (int i in r.Bones) turn[i] += 0.16f * Wave(Time * 1.1f); float run = MathF.Max(0, kind - 1), slow = MathF.Sqrt(Gait.G / MathF.Max(0.02f, b.Hip)); foreach (var r in b.Rows)
        {
            int n = r.Bones.Length; if (r.Role == Role.Neck) { for (int i = 0; i < n; i++) { bool head = i == n - 1; tip[r.Bones[i]] += head ? -0.7f * Nod() : Nod() / MathF.Max(1, n - 1); turn[r.Bones[i]] += Math.Clamp(steer * 0.35f, -0.5f, 0.5f) / n + 0.05f * Wave(Time * 0.07f * slow) * (1 - go); if (b.Way == Way.Sprawl) turn[r.Bones[i]] -= b.Wave * go * Wave(Phase); } float Nod() => go * b.Nod * Wave(2 * Phase + 0.15f) * (1 - 0.5f * run) + 0.12f * run * Wave(Phase + 0.1f); }
            else if (r.Role == Role.Swings) for (int i = 0; i < n; i++) { float k = (i + 1) / (float)n; if (b.Way == Way.Sprawl) turn[r.Bones[i]] += b.Wave * 1.6f * go * Wave(Phase - 0.13f * i - 0.2f); else { turn[r.Bones[i]] += k * (0.10f * Wave(Phase - 0.12f * i) * go + 0.16f * Wave(Time * 0.11f * slow - 0.1f * i) * (1 - 0.6f * go)); tip[r.Bones[i]] += run * (i == 0 ? 0.5f : 0.12f) + 0.04f * go * Wave(2 * Phase - 0.1f * i); } }
            else if (r.Role == Role.Grips) for (int i = 0; i < n; i++) { tip[r.Bones[i]] += eats * (i > n / 2 ? -0.42f * (0.5f + 0.5f * Wave(Time * 0.12f * slow)) : 0) + 0.07f * go * Wave(Phase * 2 - 0.12f * i) + 0.05f * Wave(Time * 0.09f * slow - 0.15f * i); roll[r.Bones[i]] += 0.05f * Wave(Phase - 0.1f * i) * go; }
            else if (r.Role == Role.Carries) for (int i = 0; i < n; i++) { int j = r.Bones[i], d = Array.IndexOf(r.Bones, b.Root); if (i == d || i > d && b.Way != Way.Sprawl) continue; int s = i < d ? -1 : 1; tip[j] += run * b.Flex * s * Wave(Phase + 0.05f); if (b.Way == Way.Sprawl) turn[j] += b.Wave * go * s * Wave(Phase); else turn[j] += 0.03f * go * s * Wave(Phase) * (1 - run); }
            else if (r.Role == Role.Hears) for (int i = 0; i < n; i++) turn[r.Bones[i]] += r.Side * 0.22f * MathF.Max(0, Wave(Time * 0.10f * slow + 0.1f * r.Side));
            else if (r.Role == Role.CutsWater) for (int i = 0; i < n; i++) roll[r.Bones[i]] += r.Side * 0.08f * (1 + Wave(Phase * 2)) * go;
        }
    }
    void Folded()
    {
        if (Beast.Way != Way.Fly) { float beat = 0.06f * Wave(Time * 0.35f * MathF.Sqrt(Gait.G / MathF.Max(0.02f, Beast.Hip + 0.3f * Beast.Span)) * 0.6f); foreach (var r in Beast.Rows) if (r.Role == Role.CutsAir) for (int i = 0; i < r.Bones.Length; i++) { roll[r.Bones[i]] += r.Side * (i == 0 ? 0.75f + beat : i == 1 ? -0.25f + beat : -0.1f); turn[r.Bones[i]] += r.Side * (i == 0 ? 0.35f : i == 1 ? -0.1f : 0.35f); } return; }
        Tucked();
    }
    /// <summary>A bird's wing laid together against its flank: the whole wing back along the body, drawn together to its length (Hang), the tip over the root of the tail.</summary>
    void Tucked() { fold = 1; foreach (var r in Beast.Rows) if (r.Role == Role.CutsAir) for (int i = 0; i < r.Bones.Length; i++) { int j = r.Bones[i]; if (i == 0) { tip[j] = MathF.PI / 2 - Beast.Lean; roll[j] = -r.Side * MathF.PI / 2; aside[j] = r.Side * Beast.Flank; } else turn[j] = -0.3f * r.Side; /* the tip bends down with the back */ } }
    void Glide(float dt, float speed, float steer)
    {
        var b = Beast; V none = V.Zero; Height = Deep; set = true; if (b.Way == Way.Swim)
        {
            Phase += dt * Gait.Stroke(speed, b.Length); tipped = b.Sideways ? 0 : 0.03f * Wave(Phase + 0.1f); rolled += (-steer * 0.6f - rolled) * MathF.Min(1, dt); foreach (var r in b.Rows) for (int i = 0; i < r.Bones.Length; i++) { int j = r.Bones[i], n = r.Bones.Length; if (r.Role is Role.Swings or Role.Carries) { int d = r.Role == Role.Carries ? Array.IndexOf(r.Bones, b.Root) : -1; if (i == d) continue; int k = r.Role == Role.Carries ? Math.Abs(i - d) : i + 1; float a = b.Wave * (i > d && d >= 0 ? -0.3f : 0.4f + 0.35f * k); if (b.Sideways) turn[j] += (d >= 0 && i < d ? -1 : 1) * a * Wave(Phase - 0.11f * k); else tip[j] += a * Wave(Phase - 0.11f * k); turn[j] += Math.Clamp(-steer * 0.4f, -0.2f, 0.2f); } else if (r.Role == Role.Grips) { tip[j] += 0.10f * Wave(Phase * 1.0f - 0.12f * i + 0.37f * r.Bones[0]); turn[j] += 0.10f * Wave(Phase * 0.7f - 0.15f * i + 0.21f * r.Bones[0]); } else if (r.Role == Role.CutsWater) { roll[j] += r.Side * (0.12f * Wave(Phase * 0.5f - 0.1f * i) - 0.15f); } } return;
        }
        // beats for a while, then holds the wings out
        float f = Gait.Flap(b.Mass, b.Span, Gait.Area(b)), glide = Time * f / 9; glide -= MathF.Floor(glide); float work = glide < 0.62f ? 1 : 0; beat += (work - beat) * MathF.Min(1, dt * f * 1.5f); if (work > 0 || beat > 0.05f) Phase += dt * f; fold += (0 - fold) * MathF.Min(1, dt * 4); rolled += (-Math.Clamp(steer * speed / Gait.G, -1, 1) - rolled) * MathF.Min(1, dt * 2); tipped = 0.02f * beat * Wave(Phase); Height += -0.05f * b.Span * beat * Wave(Phase - 0.02f) * 0.5f;
        foreach (var r in b.Rows) for (int i = 0; i < r.Bones.Length; i++) { int j = r.Bones[i]; if (r.Role == Role.CutsAir) { float down = Wave(Phase - 0.09f * i); roll[j] += r.Side * (i == 0 ? 0.16f + 0.52f * beat * down : 0.02f + 0.30f * beat * down - (i == 1 ? 0.10f * beat : 0)); tip[j] += 0.12f * beat * Wave(Phase + 0.25f) * (i == 0 ? 1 : 0.5f); turn[j] += fold * 0.6f * r.Side * (i == 1 ? -1.5f : 1) + r.Side * (i == 2 ? 0.25f * beat * MathF.Max(0, -down) : 0); } else if (r.Role == Role.Swings) { roll[j] += 0.2f * steer; tip[j] += 0.03f * Wave(Time * 0.7f); } else if (r.Role == Role.Neck) tip[j] += 0.0f; }
        foreach (var l in b.Legs) { tip[l.Bones[0]] = 1.0f; tip[l.Bones[1]] = -0.1f; tip[l.Bones[2]] = 0.5f; tip[l.Bones[3]] = 0.9f; }
    }
    /// <summary>Hangs every part on the one that carries it; the legs reach from hip to foot.</summary>
    void Hang(bool legs, float up, float sway, Func<float, float, float> ground)
    {
        var b = Beast; var parts = b.Thing.Parts; var stand = Base; V side = stand.Right; for (int i = 0; i < Now.Length; i++)
        {
            if (legs && free[i]) continue; int parent = parts[i].Parent; if (parent < 0) { Now[i] = stand with { At = stand.At + new V(side.X * sway, up, side.Z * sway) }; continue; }
            Now[i] = turn[i] == 0 && tip[i] == 0 && roll[i] == 0 ? Now[parent] : Now[parent].Then(About(b.Joint[i], turn[i], tip[i], roll[i])); if (aside[i] != 0) { var w = Now[i]; float half = MathF.Max(1e-4f, 0.5f * b.Span), side1 = MathF.Sign(aside[i]), shut = MathF.Min(1, 0.6f * b.Length / half); V back = w.Right * side1, inward = Now[parent].Right * -side1; V joint = w.Place(b.Joint[i]) + Now[parent].Right * (aside[i] - side1 * 0.18f * MathF.Abs(b.Flank)) - Now[parent].Up * (0.8f * MathF.Abs(b.Flank)) - back * (0.1f * b.Length); w = w with { Right = (back + inward * 0.06f).Unit * (side1 * shut), Ahead = w.Ahead * 0.5f }; /* its feathers slide over one another: shorter, and half as broad */ Now[i] = w with { At = joint - w.Way(b.Joint[i]) }; } if (legs && legOf[i] >= 0) Reach(legOf[i], Now[parent], stand, ground);
        }
    }
    void Reach(int k, Pose hip, Pose stand, Func<float, float, float> ground)
    {
        var l = Beast.Legs[k]; ref var q = ref feet[k]; float h = Beast.Hip; V a = hip.Place(l.At[0]); var foot = Sole(k, ground); V d = foot.Place(l.At[3]);
        V r0 = l.At[1] - l.At[0], r1 = l.At[2] - l.At[1], r2 = l.At[3] - l.At[2]; float n0 = r0.Length, n1 = r1.Length, n2 = r2.Length; V to = d - a; float far = MathF.Max(1e-5f, to.Length); V way = to * (1 / far), across = l.Sprawl ? V.Cross(way, V.Up).Unit : stand.Way(l.Across); across = (across - way * V.Dot(across, way)).Unit; if (l.Sprawl && V.Dot(across, stand.Way(l.Across)) < 0) across = -across;
        // the lower joint gives while the foot swings, or stretches when the way is long
        V u1 = r1.Unit, u2 = r2.Unit; float rest = MathF.Atan2(V.Dot(V.Cross(u1, u2), l.Across), V.Dot(u1, u2)), give = lies > 0 && !l.Sprawl ? 2.45f * Ease(lies) : q.Down ? 0 : Beast.FoldMost * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, q.Clock * 1.08f))), 1.3f) * MathF.Min(1, Speed / (0.45f * MathF.Sqrt(Gait.G * h)) + 0.25f), fold = rest + l.Fold * give; float Reachs(float f) => MathF.Sqrt(MathF.Max(1e-12f, n1 * n1 + n2 * n2 + 2 * n1 * n2 * MathF.Cos(f)));
        float low = Reachs(fold), want = far / 0.999f - n0; if (low < want) { float c = (want * want - n1 * n1 - n2 * n2) / (2 * n1 * n2); fold = c >= 1 ? 0 : MathF.CopySign(MathF.Acos(Math.Clamp(c, -1, 1)), fold); low = Reachs(fold); }
        if (far > 0.999f * (n0 + low)) { far = 0.999f * (n0 + low); d = a + way * far; foot = foot with { At = d - foot.Way(l.At[3]) }; }
        V chord = l.At[3] - l.At[0]; float bend = V.Dot(V.Cross(chord, r0), l.Across) >= 0 ? 1 : -1; V j1 = a + Corner(way, across, n0, low, far, bend) , rest1 = d - j1; float lf = MathF.Max(1e-5f, rest1.Length); V j2 = j1 + Corner(rest1 * (1 / lf), across, n1, n2, lf, fold >= 0 ? -1 : 1);
        Now[l.Bones[0]] = Set(l.At[0], r0, l.Across, a, j1 - a, across); Now[l.Bones[1]] = Set(l.At[1], r1, l.Across, j1, j2 - j1, across); Now[l.Bones[2]] = Set(l.At[2], r2, l.Across, j2, d - j2, across); Now[l.Bones[3]] = foot;
    }
    /// <summary>The foot: flat on the slope, the heel up before it leaves, the toe hanging behind while it swings.</summary>
    Pose Sole(int k, Func<float, float, float> ground)
    {
        var l = Beast.Legs[k]; ref var q = ref feet[k]; float h = Beast.Hip, fx = MathF.Sin(Heading), fz = MathF.Cos(Heading), e = 0.08f * h, slope = q.Down ? (ground(q.Spot.X + fx * e, q.Spot.Z + fz * e) - ground(q.Spot.X - fx * e, q.Spot.Z - fz * e)) / (2 * e) : 0, brisk = MathF.Min(1, Speed / (0.4f * MathF.Sqrt(Gait.G * h)));
        float flip = l.Sprawl ? 0 : q.Down ? 0.55f * MathF.Max(0, (q.Clock - 0.7f) / 0.3f) * brisk : MathF.Max(0, 1 - q.Clock * 1.25f) * (0.55f + 1.3f * q.Clock) * brisk - 0.12f * MathF.Max(0, q.Clock - 0.8f) * 5;
        var foot = Pose.To(V.Zero, Heading, flip - MathF.Atan(Math.Clamp(slope, -1, 1))); return foot with { At = q.Spot - foot.Way(l.At[4]) };
    }
    /// <summary>The first side of a triangle whose third side is known.</summary>
    internal static V Corner(V way, V across, float first, float second, float far, float side) { float c = Math.Clamp((first * first + far * far - second * second) / (2 * first * far), -1, 1), s = MathF.Sqrt(1 - c * c); return way * (c * first) + V.Cross(across, way) * (s * first * side); }
    internal static Pose Set(V at, V along, V across, V to, V nowAlong, V nowAcross)
    {
        V a = along.Unit, c = (across - a * V.Dot(across, a)).Unit, e = V.Cross(a, c), a2 = nowAlong.Unit, c2 = (nowAcross - a2 * V.Dot(nowAcross, a2)).Unit, e2 = V.Cross(a2, c2); V T(V v) => a2 * V.Dot(v, a) + c2 * V.Dot(v, c) + e2 * V.Dot(v, e); var p = new Pose(T(V.Right), T(V.Up), T(V.Ahead), V.Zero); return p with { At = to - p.Way(at) };
    }
    /// <summary>A snake at rest: laid in rings, the tail outside, the neck up in a bow and the head looking out over it.</summary>
    public void Coil()
    {
        var b = Beast; var bones = b.Rows[0].Bones; int n = bones.Length; float l = b.Length, thick = b.Thing.Size.Y; Array.Clear(aside); V Spot(float s)
        {   // s: 0 the tip of the tail, 1 the nose
            float r0 = 0.088f * l, lay = MathF.Min(s, 0.80f), turns = 0, done = 0; const int k = 60; float r = r0; for (int i = 0; i < k; i++) { float d = lay * l / k; r = r0 * (1 - 0.10f * turns); turns += d / (MathF.Tau * r); done += d; } float a = turns * MathF.Tau; V p = new(MathF.Cos(a) * r, 0.62f * thick * MathF.Max(0, turns - 0.9f), MathF.Sin(a) * r); if (s <= 0.80f) return p;
            float u = (s - 0.80f) / 0.20f, up = 0.75f * MathF.Sin(MathF.Min(1, u * 1.25f) * MathF.PI / 2); V way = new(-MathF.Sin(a), 0, MathF.Cos(a)), to = new V(0, 0, 0.35f * r0) - p * 0.55f; return p + way * (0.05f * l * MathF.Sin(MathF.Min(1, u * 1.6f) * MathF.PI / 2)) + to * (u * u * (3 - 2 * u)) + new V(0, 0.115f * l * up, 0) + V.Ahead * (0.07f * l * MathF.Max(0, u - 0.62f) / 0.38f);
        }
        V last = Spot(1); for (int i = n - 1; i >= 0; i--) { int j = bones[i]; V p = Spot((b.Joint[j].Z + 0.5f * l) / l), d = last - p, side = V.Cross(V.Up, d).Unit; Now[j] = Set(b.Joint[j] with { Y = 0 }, V.Ahead, V.Right, p, d, side); last = p; } for (int i = 0; i < Now.Length; i++) if (Array.IndexOf(bones, i) < 0) Now[i] = Now[b.Thing.Parts[i].Parent];
    }
    /// <summary>A snake goes where its head went: every part of it follows the same winding line, which lies still on the ground.</summary>
    void Crawl(float went, V ahead, Func<float, float, float> ground)
    {
        var b = Beast; set = true; Phase += went; trod += went; float step = Every * b.Length; while (trod >= step) { trod -= step; trails = (trails + trail.Length - 1) % trail.Length; trail[trails] = new V(X, 0, Z) - ahead * trod; }
        float wave = 0.42f * b.Length, wide = b.Wave * b.Length, k = MathF.Tau / wave, pull = 1 / MathF.Sqrt(1 + 0.5f * wide * wide * k * k); var bones = b.Rows[0].Bones; int n = bones.Length; float nose = b.Length; V last = V.Zero; for (int i = n; i >= 0; i--)
        {
            float z = i == n ? nose : b.Joint[bones[i]].Z + b.Length * 0.5f, behind = (nose - z) * pull; V p = Line(behind, i >= n - 1 ? 0.012f * b.Length * (i == n ? 1.6f : 1) : 0); if (i < n) { int j = bones[i]; V d = last - p, side = V.Cross(V.Up, d).Unit; Now[j] = Set(b.Joint[j] with { Y = 0 }, V.Ahead, V.Right, p, d, side); } last = p;
        }
        for (int i = 0; i < Now.Length; i++) if (Array.IndexOf(bones, i) < 0) Now[i] = Now[b.Thing.Parts[i].Parent];
        V Line(float behind, float up) { V p = Trail(behind), q = Trail(behind + 0.5f * step), d = (p - q).Unit; float quiet = Math.Clamp(behind / (0.25f * b.Length), 0.35f, 1), off = wide * quiet * MathF.Sin(k * (Phase - behind)); p += new V(d.Z, 0, -d.X) * off; return p with { Y = ground(p.X, p.Z) + up }; }
        V Trail(float behind) { if (behind <= trod) return new V(X, 0, Z) - ahead * behind; float t = (behind - trod) / step; int i = (int)t; t -= i; V p = trail[(trails + Math.Min(i, trail.Length - 1)) % trail.Length], q = trail[(trails + Math.Min(i + 1, trail.Length - 1)) % trail.Length]; return V.Mix(p, q, t); }
    }
}
