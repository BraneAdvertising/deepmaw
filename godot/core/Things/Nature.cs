using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What a thing does if nobody touches it (docs/USES.md). Lies: nothing. Does: goes on by itself, without a goal. Wills: wants something. Waits: made to be worked by somebody.</summary>
public enum Manner : byte { Lies, Does, Wills, Waits }

/// <summary>What a thing can do. By itself if its Manner is Does or Wills, for somebody if it Waits or is held.</summary>
[Flags] public enum Can { None = 0, Fly = 1, Roll = 2, Walk = 4, Swim = 8, Hop = 16, Spin = 32, Glide = 64 /* held over the head it lets one down slowly */, Blow = 128 }

/// <summary>What hands a thing over to somebody: one stays on it; one steers it; it comes along; it goes on and off; it means well. Wild: none of that holds.</summary>
[Flags] public enum Rein { None = 0, Seat = 1, Steer = 2, Leash = 4, Switch = 8, Tame = 16, Wild = 32 }

/// <summary>What a body can do to a thing at a place of it.</summary>
public enum Grasp : byte { Hang, Stand, Sit, Enter, Take, /* on the back, flying: At is where the feet are */ Wear }

/// <param name="At">in the numbers of the thing (Thing.Draw): where the hands are if one hangs, otherwise the feet or the seat</param>
public readonly record struct Place(Grasp How, V At, int Part, Post Post = Post.Along, /* one sits on a floor: no room for legs to hang down */ bool Flat = false);

/// <summary>What a thing is by itself, from its parts and the words before it, never from its name.</summary>
public sealed partial class Nature
{
    public Manner Manner; public Can Can; public Rein Rein; /// <summary>Kilograms its wings, rotors and balloons carry, itself included; metres a second it goes; a "mood" word or null.</summary>
    public float Lift, Pace; public string Mood; public bool Flaps; public readonly List<Place> Holds = new();
    public bool Steered => (Rein & Rein.Wild) == 0 && (Rein & (Rein.Steer | Rein.Tame)) != 0 || Manner == Manner.Waits;

    /// <summary>What one person can lift and carry.</summary>
    public const float Hands = 25;

    /// <summary>TO PUT ON (docs/USES.md): two shoulder straps, one on each side, on something no larger than a back. Whoever takes it up wears it and has the wings, the balloons or the jets of it. The straps are before it (+z).</summary>
    public static bool Straps(Thing t) => Straps(t, out _);
    static bool Straps(Thing t, out float top)
    {
        top = -1e9f; if (t.Alive != null) return false; bool left = false, right = false; float low = 1e9f, z = 0, mid = 0, w = 0; foreach (var p in t.Parts) { V c = p.Pose.Place(p.Middle); if (p.Name == "strap") { var (lo, hi) = Jobs.Span(p); low = MathF.Min(low, lo); top = MathF.Max(top, hi); left |= c.X < -0.03f; right |= c.X > 0.03f; z += c.Z * 0.5f; } else if ((p.Jobs & Job.Flies) == 0 && p.Name is not ("feather" or "wing arm")) { float m = p.Half.X * p.Half.Y * p.Half.Z; mid += m * c.Z; w += m; } }
        return left && right && w > 0 && top - low < 1.2f && z > mid / w;
    }
    /// <summary>It is worn on the back.</summary>
    public bool Worn; /// <summary>Where the feet of whoever wears it are, in the numbers of the thing.</summary>
    public V Feet;

    /// <summary>What a wing that beats is made of. One of metal or wood stands still, and engine or rotor carry the thing: a plane that flapped was the owner's note on version 14.</summary>
    static bool Soft(string s) => s is "feather" or "plume" or "fur" or "hair" or "skin" or "hide" or "scale" or "chitin" or "cloth" or "wool" or "leather" or "paper" or "card";
    public static Nature Of(Thing t)
    {
        const Can held = Can.Glide | Can.Blow; /* for whoever has it in the hand: nothing it does by itself */ var n = new Nature { Mood = t.Mood, Rein = t.Rein, Can = t.Does }; var kind = Wish.KindOf(t); bool lives = t.Alive != null; if (kind == Kind.Vehicle) n.Can |= (t.Use & Use.Rolls) != 0 || t.Parts.Exists(static p => p.Joint.Kind == Making.Hold.Wheel) ? Can.Roll : t.Floats ? Can.Swim : Can.None;
        float span = 0, air = 0, disc = 0; foreach (var p in t.Parts) if ((p.Jobs & Job.Flies) != 0)
        {
            V c = p.Pose.Place(p.Middle); float x = MathF.Abs(p.Pose.Right.X) * p.Half.X + MathF.Abs(p.Pose.Up.X) * p.Half.Y + MathF.Abs(p.Pose.Ahead.X) * p.Half.Z; if (p.Name.Contains("wing")) { span = MathF.Max(span, MathF.Abs(c.X) + x); n.Flaps |= t.Flies && (lives || Soft(p.Stuff.Name)); } else if (p.Name.Contains("rotor") || p.Name.Contains("propeller")) disc = MathF.Max(disc, 2 * p.Half.Length);
        }
        n.Flaps |= t.Flies && t.Parts.Exists(static p => p.Name == "wing arm"); /* what carries the feathers */
        foreach (var p in t.Parts) if (p.Name.Contains("balloon")) air += 8 * p.Half.X * p.Half.Y * p.Half.Z; if (t.Flies && span < 0.1f) span = 0.6f * t.Size.Length; span *= 2;
        n.Lift = (t.Flies ? 5.5f * span * span : 0) + 14 * disc * disc + 70 * air; if (n.Lift > 0 && (t.Flies || disc > 0 || n.Lift > t.Weight)) n.Can |= Can.Fly; n.Worn = t.Weight <= Hands && Straps(t, out _); if (n.Worn) { Straps(t, out float top); n.Feet = new V(0, top - 1.46f, 0.2f); } if (n.Worn && (n.Can & Can.Fly) != 0) { /* made to carry whoever has it on: one person, no more */ n.Can &= ~Can.Roll; n.Lift = MathF.Max(n.Lift, 1.35f * (t.Weight + 70)); }
        if (lives) { n.Can |= t.Alive.Way == Life.Way.Swim ? Can.Swim : t.Alive.Way == Life.Way.Fly ? Can.Fly | Can.Walk : Can.Walk; n.Pace = Life.Gait.Hurry(t.Alive) * (1 + 0.6f * t.Speed); if (t.Alive.Way == Life.Way.Fly) n.Lift = MathF.Max(n.Lift, 1.6f * t.Weight); } else n.Pace = (n.Can & Can.Roll) != 0 ? Math.Clamp(5 + 1.6f * MathF.Pow(t.Weight, 0.25f), 6, 16) * (1 + 0.5f * t.Speed) : (1.6f + MathF.Sqrt(t.Size.Length)) * (1 + 0.5f * t.Speed);
        /* the words come first, then what it is */
        bool wild = (n.Rein & Rein.Wild) != 0, given = !wild && (n.Rein & (Rein.Steer | Rein.Tame | Rein.Leash | Rein.Switch)) != 0; bool will = lives || wild || t.Mood is not (null or "" or "sleeping" or "sleepy"); if (will && !lives && (n.Can & (Can.Fly | Can.Roll | Can.Walk)) == 0) n.Can |= Can.Hop;   // a toaster with a temper has no feet
        n.Manner = t.Mood is "sleeping" or "sleepy" ? Manner.Lies : will && !((n.Rein & Rein.Steer) != 0 && !wild) ? Manner.Wills : given ? Manner.Waits : kind == Kind.Vehicle && !t.Flies && (t.Does & ~held) == Can.None ? Manner.Waits : (n.Can & (Can.Fly | Can.Hop | Can.Spin)) != 0 || (t.Does & ~held) != Can.None ? Manner.Does : Manner.Lies;
        if (t.Driverless) { n.Manner = Manner.Does; n.Rein &= ~(Rein.Steer | Rein.Tame); } n.Backs = !lives && (n.Can & Can.Roll) != 0 && (n.Can & (Can.Walk | Can.Fly | Can.Hop)) == 0; n.Grasps(t); n.Seats(t); return n;
    }

    /// <summary>Where a body can hold on, stand, sit, go in. A thing with none of them can still be pushed.</summary>
    void Grasps(Thing t)
    {
        for (int i = 0; i < t.Parts.Count && Holds.Count < 24; i++)
        {
            var p = t.Parts[i]; V c = p.Pose.Place(p.Middle); var (lo, hi) = Jobs.Span(p); float wide = 2 * MathF.Min(p.Half.X, p.Half.Z);
            if ((p.Jobs & Job.Seat) != 0 && p.Name != "rung" && wide > 0.12f && hi < t.High.Y + 0.01f) Holds.Add(new(Grasp.Sit, c with { Y = hi }, i)); else if (p.Name is "rung" or "step" || (p.Jobs & Job.Held) != 0 && p.Half.Length > 0.05f) Holds.Add(new(Grasp.Hang, c with { Y = lo }, i));
            if ((p.Jobs & Job.Holds) != 0 && wide > 0.45f && hi - lo > 0.25f) Holds.Add(new(Grasp.Enter, c with { Y = lo + 0.05f }, i)); else if (wide > 0.35f && p.Half.X * p.Half.Z > 0.05f && hi > t.High.Y - 0.25f * t.Size.Y && p.Pose.Up.Y > 0.9f && (p.Jobs & Job.Flies) == 0) Holds.Add(new(Grasp.Stand, c with { Y = hi }, i));
        }
        if ((t.Use & Use.Ride) != 0 && !Holds.Exists(static h => h.How is Grasp.Sit or Grasp.Enter)) Holds.Add(new(Grasp.Enter, new V(t.Balance.X, t.Low.Y + 0.3f * t.Size.Y, t.Balance.Z), 0));
        bool low = false; foreach (var h in Holds) low |= h.How == Grasp.Hang; if (!low && t.Size.Length > 0.5f) { V m = (t.Low + t.High) * 0.5f; Holds.Add(new(Grasp.Hang, m with { Y = t.Low.Y + 0.1f * t.Size.Y }, 0)); }   // anything that is large enough has an edge
        if (t.Weight <= Hands) { var g = Jobs.Place(t, Side.Grip); Holds.Add(new(Grasp.Take, g.Is ? g.At : t.Balance, g.Is ? g.Part : 0)); }
    }
}

/// <summary>What a thing with a will asks about.</summary>
public enum Whom : byte { Maker, Foe, Food }

/// <summary>What the doings of things need to know of the world, beside the ground.</summary>
public interface IScene
{
    /// <summary>Height of the water over a point; NaN where there is none.</summary>
    float Water(float x, float z);
    /// <summary>The nearest of a kind for this thing, if there is one near enough to matter.</summary>
    bool Near(Body from, Whom whom, out V at, out float size);
    /// <summary>Is it night?</summary>
    bool Dark => false;
}

/// <summary>Somebody who hangs on a thing, stands or sits on it, is in it, or has it in the hands.</summary>
public sealed class Rider
{
    public int Who, /* the number of the place in Nature.Places */ Place; public float Weight; public Body On; public Place Hold; /* what they ask of it, -1 to 1 */ public float Ahead, Turn, Up; public bool Steers;
    /// <summary>Where they are now, and how fast that place goes (they keep it when they let go).</summary>
    public V At { get { V p = On.Stand.Place(Hold.At * On.Size); return Hold.How == Grasp.Hang ? p - new V(0, 1.9f, 0) : p; } } public V Speed => On.Speed + V.Cross(On.Spin, On.Stand.Place(Hold.At) - On.At);
}

/// <summary>What a thing is about.</summary>
public sealed class Ongoing { public Body Body; public Nature Nature; public float Breath = 40 /* seconds it can still fly with all it has */, Beat /* turns of its wings, for the picture and the sound */, Next, Yaw, Share /* what it can lift by what it must */; public bool On = true, Strains; internal float Backs, Wedged; public Whom? After; /* which of its deeds it is doing in this step, a bit for each; and how long a touch still works on it */ public ulong Acts; internal float Touch; /* it is stunned, wet through or stuck: seconds in which it does nothing */ public float Off, Fear; internal V dread; /* whom it hunts now; whom it walks behind */ public Body Prey, Behind; public void Dread(V of, float t) { dread = of; Fear = MathF.Max(Fear, t); } }

/// <summary>Things live: they rise, roll, hop, go after somebody, carry whoever holds on, obey whoever holds the reins. Call Step before Bodies.Step. The same on every PC for the same calls; no dice.</summary>
public sealed partial class Doings
{
    readonly Bodies bodies; readonly IGround ground; readonly IScene scene; public readonly Dictionary<int, Ongoing> All = new(); public readonly List<Rider> Riders = new(); readonly List<int> gone = new();
    public Doings(Bodies b, IGround g, IScene s) { bodies = b; ground = g; scene = s; }
    public Ongoing Of(Body b) { if (!All.TryGetValue(b.Id, out var d)) All[b.Id] = d = new Ongoing { Body = b, Nature = Nature.Of(b.Thing), Yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z) }; return d; }

    /// <summary>The place of a thing that hands at a point can reach, the nearest of its kind; also on a thing that is just leaving.</summary>
    public bool Reach(V hands, float far, out Body on, out Place hold, Predicate<Grasp> may = null)
    {
        on = null; hold = default; float best = far * far; foreach (var b in bodies.All) { if (b.Gone || (b.Centre - hands).Length > b.Reach + far) continue; var st = b.Stand; foreach (var h in Of(b).Nature.Holds) { if (may != null && !may(h.How)) continue; V d = st.Place(h.At) - hands; float l = V.Dot(d, d); if (l < best) { best = l; on = b; hold = h; } } } return on != null;
    }
    /// <summary>Whoever has the place at the helm of a thing that can be steered steers it; a made one that sits there drives about by itself (Drives).</summary>
    public void Helms(Rider r) { var n = Of(r.On).Nature; r.Steers = n.Steered && r.Place >= 0 && r.Place == n.Helm && !r.On.Thing.Driverless; }
    public Rider Take(int who, float weight, Body on, Place hold) { Drop(who, hold.How == Grasp.Take); var l = Of(on).Nature.Places; int k = l.FindIndex(p => p.How == hold.How && (p.At - hold.At).Length < 1e-3f); var na = Of(on).Nature; if (hold.How != Grasp.Take && na.Helm == 0 && na.Steered && At(on, 0) == null && (k < 0 || l[k].How == l[0].How && Aboard(on) == 0)) k = 0; /* the first one gets the helm, whatever it took hold of */ var r = new Rider { Who = who, Weight = weight, On = on, Hold = hold, Place = k }; Helms(r); Riders.Add(r); on.Wake(); return r; }
    /// <summary>Lets go; gives the speed they leave with.</summary>
    public V Let(int who) => Drop(who, Riding(who) == null);
    public V Release(int who) => Drop(who, true);
    public Rider Find(int who) => Riding(who) ?? Holding(who);

    public void Step(float dt)
    {
        Out.Clear();         for (int i = Riders.Count - 1; i >= 0; i--) if (Riders[i].On.Gone || Riders[i].Who < 0 && bodies.Find(-1 - Riders[i].Who) is not { Gone: false }) { var r = Riders[i]; Riders.RemoveAt(i); if (r.Who < 0 && bodies.Find(-1 - r.Who) is { } b) { b.On = null; b.Held = false; b.Wake(); } } for (int i = 0, n = bodies.All.Count; i < n && i < bodies.All.Count; i++) if (bodies.All[i] is { Gone: false, Piece: false } b) Live(Of(b), dt); /* one that breaks here adds its pieces */ gone.Clear(); foreach (var (id, d) in All) if (d.Body.Gone) gone.Add(id); foreach (int id in gone) All.Remove(id);
    }

    /// <summary>One alone, for a PC that works out beforehand where the one it steers will be.</summary>
    internal void One(Body b, float dt) { Out.Clear(); Live(Of(b), dt); }
    void Live(Ongoing d, float dt)
    {
        var b = d.Body; var n = d.Nature; if (b.Age < 0.6f) return; float load = 0; Rider hand = null; Hours(d, dt); if ((d.Off -= dt) > 0) { d.Acts = 0; return; } d.Fear -= dt; if (b.Held && b.On != null) { Does(d, dt, out _, out _, out _); d.After = null; return; } foreach (var r in Riders) if (r.On == b) { if (r.Hold.How == Grasp.Take) { if (n.Worn) d.Breath = MathF.Min(40, d.Breath + 4 * dt); return; } /* it is in somebody's hands, or on the back */ load += r.Weight; r.Steers = n.Steered && r.Place == n.Helm && !b.Thing.Driverless; if (r.Steers) { hand = r; if (r.Who < 0) Drives(r, dt); } }
        if ((n.Can & Can.Glide) != 0 && b.Speed.Y < -2.2f && b.Half.X > 0.8f) { b.Speed = new(b.Speed.X * 0.98f, -2.2f, b.Speed.Z * 0.98f); b.Spin = Upright(3); } /* a parachute, with or without somebody under it */
        float ahead = 0, turn = 0, up = 0; bool goes = false; d.After = null;
        if (hand == null && d.Fear > 0 && n.Manner == Manner.Wills && (n.Can & (Can.Walk | Can.Hop | Can.Roll | Can.Fly)) != 0) { goes = Toward(b.At * 2 - d.dread, 0, out ahead, out turn); up = 0.6f; }
        else if (hand == null && Does(d, dt, out ahead, out turn, out up)) goes = true;   /* what the words told it to do comes before what it would do (Deeds.cs) */
        else if (hand == null && d.Behind is { Gone: false } lead) { goes = Toward(lead.At, 0.55f * (lead.Half.Z + b.Half.Z) + 0.35f, out ahead, out turn); if ((n.Can & (Can.Fly | Can.Roll | Can.Walk)) == 0) n.Can |= Can.Hop; if (!goes && (n.Can & Can.Walk) != 0) b.Grip = 1; }
        else if (hand == null && d.Prey is { Gone: false } prey && n.Manner == Manner.Wills) goes = Toward(prey.At, 0, out ahead, out turn);
        else if (n.Manner == Manner.Waits || hand != null && n.Steered) { if (hand == null) { if ((n.Rein & Rein.Leash) == 0 || !scene.Near(b, Whom.Maker, out V m, out _)) { if (n.Manner == Manner.Waits) { d.Share = 0; if ((n.Can & Can.Fly) != 0 && n.Lift > b.Weight && b.Age > 1 && b.Foot > ground.Floor(b.At.X, b.Foot + 0.3f, b.At.Z) + 0.3f) { /* nobody at the helm: it glides down, or rolls out */ d.Yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z); d.Beat += 0.8f * dt; Fly(-1.4f, 0.4f * n.Pace, 0); } else if ((n.Can & Can.Roll) != 0 && !b.Rests && b.Foot < ground.Floor(b.At.X, b.Foot + 0.3f, b.At.Z) + 0.12f) { float k = MathF.Max(0, 1 - 0.55f * dt); b.Speed = new(b.Speed.X * k, b.Speed.Y, b.Speed.Z * k); if (b.Speed.Length < 0.8f) b.Speed = new(0, b.Speed.Y, 0); } return; } } else { d.After = Whom.Maker; goes = Toward(m, 2.5f, out ahead, out turn); } } else { ahead = hand.Ahead; turn = hand.Turn; up = hand.Up; goes = true;
            if (n.Backs) { /* wedged against a wall: it backs off by itself, the nose swinging to where it is wanted, and tries again */ if (d.Backs > 0) { d.Backs -= dt; ahead = -0.4f; if (turn == 0) turn = 1.2f; } else if (MathF.Abs(ahead) > 0.25f && b.Speed.Length < 0.5f && b.Age > 1) { if ((d.Wedged += dt) > 0.7f) { d.Wedged = 0; if (ahead > 0) d.Backs = 1.3f; } } else d.Wedged = 0; } } }
        else if (n.Manner == Manner.Wills) goes = Will(out ahead, out turn, out up);
        else if (n.Manner == Manner.Does) { goes = d.On; ahead = 0.35f; turn = 0.25f; up = 1; }
        if (!goes) { if ((n.Can & Can.Walk) != 0) { b.Grip = 1; if (b.Turn.Up.Y < 0.94f && b.Age > 0.8f && b.Speed.Length < 3) { /* who has legs gets up again */ b.Wake(); b.Spin = Upright(5); if (b.Turn.Up.Y < 0.3f && b.Foot < ground.Floor(b.At.X, b.Foot + 0.3f, b.At.Z) + 0.1f) b.Speed += new V(0, 1.6f, 0); } } return; } V at = b.Centre; float floor = ground.Floor(at.X, b.Foot + 0.3f, at.Z), over = b.Foot - floor; bool stands = over < 0.12f; float all = b.Weight + load;

        if ((n.Can & Can.Fly) != 0 && n.Lift > 0 && !(b.Thing.Alive != null && load <= 0 && n.Manner == Manner.Wills && d.After == null))
        {   // wings carry so much and no more; what is too heavy strains, hops and sinks
            d.Share = n.Lift / all; float tired = Math.Clamp(d.Breath / 6, 0, 1), share = d.Share * tired; d.Strains = share < 1; d.Beat += dt * Math.Clamp(1.1f * MathF.Pow(all, 1 / 6f) / MathF.Max(0.25f, MathF.Sqrt(n.Lift / 100)) * (d.Strains ? 1.7f : 1), 0.8f, 6); if (over > 0.5f && load > 0) d.Breath -= dt; else if (stands) d.Breath = MathF.Min(40, d.Breath + 4 * dt); b.Wake();
            if (share >= 1) { float climb = hand != null ? n.Worn && over > 45 && up > 0 ? 0 : 3 * up : (load > 0 ? MathF.Min(3.2f, 1.7f + 0.9f * (share - 1)) : MathF.Min(1.3f, 0.35f + 0.3f * (share - 1))) * (over > (load > 0 ? 45 : 5 + 1.5f * b.Half.Length) ? 0 : 1) /* what nobody holds stays where one can see it */; Fly(climb, ahead * (hand != null ? MathF.Max(8.5f, 1.4f * n.Pace) : MathF.Max(2, n.Pace)), turn); /* wings are quicker than legs */ } else if (stands && (d.Next -= dt) <= 0) { d.Next = 0.9f; b.Speed += new V(0, 5.5f * share, 0); } else if (!stands) { Fly(-0.6f - 3 * (1 - share), ahead * MathF.Max(2, n.Pace), turn); } return;
        }
        float water = scene.Water(at.X, at.Z); if ((n.Can & Can.Swim) != 0 && !float.IsNaN(water) && b.Foot < water) { Drive(ahead * n.Pace * 0.7f * Burden(b, load), 0.8f); return; }
        if (!stands) return; if ((n.Can & (Can.Roll | Can.Walk)) != 0) { Drive(ahead * n.Pace * Burden(b, load), (n.Can & Can.Walk) != 0 ? 5 : 2); return; }
        if ((n.Can & Can.Hop) != 0 && (d.Next -= dt) <= 0) { float high = Math.Clamp(3.6f / MathF.Pow(MathF.Max(1, all), 0.12f), 1.4f, 4); d.Next = 0.55f + 0.1f * high; d.Yaw += turn * 0.8f; b.Wake(); b.Speed = new(MathF.Sin(d.Yaw) * ahead * n.Pace, high, MathF.Cos(d.Yaw) * ahead * n.Pace); b.Turn = Pose.To(V.Zero, d.Yaw); b.Spin = V.Zero; }
        else if ((n.Can & Can.Spin) != 0) { b.Wake(); b.Spin = b.Spin with { Y = 5 }; }

        void Fly(float climb, float fast, float steer)
        {
            d.Yaw += steer * dt; float k = MathF.Min(1, 2 * dt); V want = new(MathF.Sin(d.Yaw) * fast, climb + 0.25f * MathF.Sin(MathF.Tau * d.Beat), MathF.Cos(d.Yaw) * fast); b.Speed += (want - b.Speed) * k + new V(0, Bodies.Gravity * dt, 0); b.Spin = Upright(4);
        }
        void Drive(float fast, float grip)
        {
            float yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), now = MathF.Sqrt(b.Speed.X * b.Speed.X + b.Speed.Z * b.Speed.Z); yaw += turn * ((n.Can & Can.Walk) != 0 ? 2.6f : 1.6f) * dt * MathF.Min(1, now / 2 + (n.Can.HasFlag(Can.Walk) ? 1 : 0)); d.Yaw = yaw; if (MathF.Abs(ahead) > 0.01f) b.Wake(); if (b.Rests) return; if ((n.Can & Can.Walk) != 0) b.Grip = 0.1f; /* feet hold when they want to */ float k = MathF.Min(1, grip * dt); b.Speed = new(b.Speed.X + (MathF.Sin(yaw) * fast - b.Speed.X) * k, b.Speed.Y, b.Speed.Z + (MathF.Cos(yaw) * fast - b.Speed.Z) * k); b.Spin = (n.Can & Can.Walk) != 0 ? Upright(6) : b.Spin with { Y = Upright(6).Y }; /* legs keep one upright, wheels do not */
        }
        V Upright(float hard) { V u = b.Turn.Up; float yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), off = d.Yaw - yaw; off -= MathF.Tau * MathF.Round(off / MathF.Tau); return new(-hard * u.Z, hard * off, hard * u.X); }
        bool Toward(V to, float near, out float a, out float t) { float dx = to.X - b.At.X, dz = to.Z - b.At.Z, yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), off = MathF.Atan2(dx, dz) - yaw; off -= MathF.Tau * MathF.Round(off / MathF.Tau); t = Math.Clamp(2 * off, -2, 2); float far = MathF.Sqrt(dx * dx + dz * dz) - near; a = far <= 0 ? 0 : Math.Clamp(far / (0.6f * MathF.Max(1, n.Pace)), 0.15f, MathF.Abs(off) > 1 ? 0.2f : 1); return a > 0; }
        bool Will(out float a, out float t, out float u)
        {   // the tame goes with its maker and against the foe; the wild and the angry go for whoever is nearest; the shy runs from all
            a = t = 0; u = 0.4f; bool tame = (n.Rein & Rein.Tame) != 0 && (n.Rein & Rein.Wild) == 0, foe = scene.Near(b, Whom.Foe, out V f, out float fs), own = scene.Near(b, Whom.Maker, out V o, out float os); bool shy = n.Mood is "scared" or "shy" or "afraid" || b.Thing.Courage < -0.35f, cross = n.Mood is "angry" || b.Thing.Danger > 0.25f || (n.Rein & Rein.Wild) != 0;
            if (shy) { bool f1 = foe && (!own || (f - b.At).Length < (o - b.At).Length); if (!foe && !own) return false; V from = f1 ? f : o; if ((from - b.At).Length > 25) return false; Toward(b.At * 2 - from, 0, out a, out t); return true; }
            if (cross && !tame) { if (!foe && !own) return false; bool him = own && (!foe || (o - b.At).Length < 0.6f * (f - b.At).Length); d.After = him ? Whom.Maker : Whom.Foe; return Toward(him ? o : f, 0.6f + (him ? os : fs) + b.Half.Z, out a, out t); }
            if (tame) { if (foe && cross) { d.After = Whom.Foe; return Toward(f, fs + b.Half.Z, out a, out t); } if (own) { d.After = Whom.Maker; return Toward(o, 3 + b.Half.Z, out a, out t); } return false; }
            if (b.Thing.Alive != null && scene.Near(b, Whom.Food, out V e, out _)) { d.After = Whom.Food; if (!Toward(e, 0.5f + b.Half.Z, out a, out t)) return false; a *= 0.4f; return true; }
            float s = MathF.Sin(0.21f * b.Age + b.Id); if (s < 0.1f) return false; a = 0.3f; t = 0.5f * MathF.Sin(0.37f * b.Age + 2 * b.Id); return true;   // it looks about
        }
    }
}
