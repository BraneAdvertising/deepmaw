using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body; using Thing = Making.Thing;

/// <summary>What two things did to each other, for the picture, the sound and the tests.</summary>
public enum Met : byte { /* it caught fire */ Lit, /* a fire went out */ Quenched, Melted, /* current met water or a machine */ Shorted, Popped, /* iron flew to a magnet */ Stuck, /* one hunts the other; caught it */ Hunts, Tumbles, Fears, /* went to pieces under it */ Smashed, Squashed, Caged, Slipped, Glued, Tied, Snapped, Eaten, Carried, Jolted, /* thrown off by the monster */ Shaken, /* the cars of the town fly to a magnet */ Drawn, /* the monster shakes the cage it is in */ Rattles, /* and is out of it */ Freed }
public readonly record struct Meeting(float At, Met What, Body By, Body To, V Where);

/// <summary>THINGS AND THINGS: what happens where two made things come near each other. Every rule asks what they are made of, how heavy and hard they are, whether they live, hunt, burn, conduct or stick; none asks for a name. (docs/USES.md)</summary>
public sealed partial class Maker
{
    public readonly List<Meeting> Meetings = new(); void Tell(Met what, Body by, Body to, V at) { if (Meetings.Count < 4000) Meetings.Add(new(World.Time, what, by, to, at)); }
    /// <summary>What counts between things, once worked out for each.</summary>
    public sealed class Traits
    {
        /// <summary>Shares of the weight: iron in it, water, what melts; how quickly it catches fire (0: never).</summary>
        public float Iron, Water, Melts, Tinder, /* how strongly it pulls iron, in metres it reaches */ Pulls; public bool Machine, Flesh, Hunts, Balloon, Hollow, Pricks; public string Melt;
        static readonly HashSet<string> iron = new() { "steel", "iron", "zinc", "paint" }, metal = new() { "steel", "iron", "zinc", "paint", "aluminium", "copper", "brass", "bronze", "silver", "gold" }, dry = new() { "paper", "card", "straw", "leaf", "hair", "cloth" };
        public Traits(Thing t)
        {
            float all = 1e-3f, tin = 0, burns = 0, light = 0; foreach (var p in t.Parts) { float w = p.Weight; string s = p.Stuff.Name; all += w; if (iron.Contains(s)) Iron += w; if (metal.Contains(s)) tin += w; if (s == "water") Water += w; if (s is "ice" or "snow" or "wax" or "chocolate" or "cream") { Melts += w; Melt = s is "ice" or "snow" ? "water puddle" : null; } if (p.Stuff.Burns) burns += w; if (dry.Contains(s)) Tinder += w; if (s == "light") light += w; if (p.Name.Contains("balloon")) Balloon = true; if ((p.Jobs & Job.Cuts) != 0 || p.Name.Contains("spine") || p.Name.Contains("thorn") || p.Name.Contains("needle") || p.Name.Contains("spike")) Pricks = true; }
            Iron /= all; Water /= all; Melts /= all; Tinder = t.Burns ? 0.3f + Tinder / all : 0; tin /= all; Pricks |= t.Sharp > 0.3f; Balloon &= t.Alive == null && t.Weight < 20; if (t.Name.Contains("magnet")) Pulls = Math.Clamp(5 + 1.4f * MathF.Cbrt(t.Weight), 5, 24);
            bool lives = Plan.Somebody(t); Flesh = lives && tin < 0.4f; Machine = tin > 0.3f && !t.Alight && !t.Kindled && (lives || t.Current > 0 || t.Loud > 0.3f || light > 0 || (t.Does & (Can.Spin | Can.Blow)) != 0); Hunts = Flesh && Sense.Hunts(t.Name) && !(t.Mood is "sleeping" or "sleepy" or "friendly" or "scared"); Hollow = Plan.Hollow(t);
        }
    }
    readonly Dictionary<int, Traits> traits = new(); public Traits Of(Body b) { if (!traits.TryGetValue(b.Id, out var t)) traits[b.Id] = t = new Traits(b.Thing); return t; }
    static bool Has(string object_, params string[] any) { if (object_ != null) foreach (string a in any) if (object_.Contains(a)) return true; return false; }
    static bool Wet(Making.Deed d) => d.Verb is Verb.Pour or Verb.Blow or Verb.Give or Verb.Drop or Verb.Touch or Verb.Throw && Has(d.Object, "water", "rain", "snow", "ice"); static bool Hot(Making.Deed d) => d.Verb is Verb.Pour or Verb.Blow or Verb.Give or Verb.Touch && Has(d.Object, "fire", "flame", "lava");

    /// <summary>Made things that go meet the cars of the town.</summary>
    void Traffic() { if (World.Crowd is not { } c) return; c.Clocked(World.Time); foreach (var m in All) { var b = m.Body; if (b.Gone || b.Held || b.Rests || b.Weight < 80 || b.Speed.X * b.Speed.X + b.Speed.Z * b.Speed.Z < 2 || b.Foot > World.Island.HeightAt(b.At.X, b.At.Z) + 1.2f) continue; c.Part(b.At.X, b.At.Z, MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), b.Half.Z, b.Half.X, b.Speed.X, b.Speed.Z); float keep = c.Ram(b.At.X, b.At.Z, MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), b.Half.Z, b.Half.X, b.Speed.X, b.Speed.Z, b.Weight / 1000); if (keep < 1) { b.Speed = new(b.Speed.X * keep, b.Speed.Y, b.Speed.Z * keep); World.Emit(EventKind.Blow, b.At.X, b.At.Y, b.At.Z, 0.4f, -1, -1); } } }
    void Between(float dt)
    {
        if (World.Tick % 2 == 0) Traffic();
        for (int i = 0; i < Ties.Count; i++) Tied(Ties[i], dt); Ties.RemoveAll(static t => t.Gone); foreach (var m in All) if (!m.Body.Gone && !m.Body.Held && Of(m.Body).Pulls > 0) Pull(m, dt); foreach (var k in Things.Knocks) if (k.Other >= 0 && k.Speed > 2.2f) Clash(k);
        foreach (var c in All) if (!c.Body.Gone && !c.Body.Held && c.Body.Age < 6 && Of(c.Body).Hollow && c.Body.Speed.Y < 0.2f) foreach (var o in All) if (o != c && !o.Body.Gone && !o.Body.Held && !o.Body.Piece && Of(o.Body).Flesh && Fits(c.Body, o.Body)) { Seat(o.Body, c.Body, new V(0, 0.05f, 0)); Tell(Met.Caged, c.Body, o.Body, o.Body.Centre); }
        if (World.Tick % 6 != 0) return; const float every = 0.1f; int n = All.Count; for (int i = 0; i < n; i++)
        {
            var a = All[i]; var ab = a.Body; if (ab.Gone) continue; var at = Of(ab); var ad = Doings.Of(ab); ad.Prey = null; float prey = 14; for (int j = 0; j < n; j++)
            {
                var b = All[j]; var bb = b.Body; if (j == i || bb.Gone || ab.On == bb || bb.On == ab) continue; V d = bb.Centre - ab.Centre; float far = d.Length - ab.Reach - bb.Reach; if (far > 12) continue; var bt = Of(bb); float gap = far > 2 ? far : (ab.Nearest(bb.Centre, out bool inA) - bb.Nearest(ab.Centre, out bool inB)).Length; bool touch = far < 0.4f && (gap < 0.25f || Over(ab, bb));
                if (a.Sense.Fire > 0) { if (bt.Water > 0.3f && touch) { Quench(a, bb); if (bb.Weight < 6) bb.Gone = true; } else if (b.Burn <= 0 && b.Sense.Fire <= 0 && bt.Tinder > 0 && !bt.Flesh && gap < 0.25f + 1.4f * MathF.Max(0, bt.Tinder - 0.5f)) { if ((b.warm += every * (0.5f + a.Sense.Fire) * bt.Tinder) > 0.9f) Light(b, ab); } else if (bt.Melts > 0.4f && gap < 0.6f + 1.8f * a.Sense.Fire) Melt(b, ab, every); else if (bt.Flesh && !b.Sense.Fierce && gap < 1.5f + 1.5f * a.Sense.Fire ) Doings.Of(bb).Dread(ab.Centre, 1); if (bt.Balloon && gap < 0.8f) Pop(b, ab); }
                if (bt.Balloon && at.Pricks && touch) Pop(b, ab);
                if (at.Machine && !a.Dead && bt.Water > 0.3f && touch && b.Sense.Fire <= 0) Short(a, bb);
                if (a.Shocks > 0 && at.Flesh == false && bt.Flesh && touch && World.Time - b.jolt > 3) { b.jolt = World.Time; bb.Wake(); bb.Speed += new V(d.X, 0, d.Z).Unit * 2 + new V(0, 4.5f, 0); Doings.Of(bb).Dread(ab.Centre, 3); Tell(Met.Jolted, ab, bb, bb.Centre); }
                if (!bb.Held && !bb.Piece && touch && !a.Body.Piece) { if (a.Sense.Stick > 0.3f && bb.Foot < ab.Top + 0.15f && Over(ab, bb) && bb.Weight < 900) { if (b.glued <= 0) Tell(Met.Glued, ab, bb, bb.Centre); b.glued = 0.3f; } else if (a.Sense.Slip > 0.3f && ab.Rests && bb.Foot < ab.Top + 0.12f && bb.Speed is var v && v.X * v.X + v.Z * v.Z > 0.6f && World.Time - b.slid > 2.5f) { b.slid = World.Time; bb.Wake(); bb.Speed = new(v.X * 1.7f, 1.6f, v.Z * 1.7f); bb.Spin = new V(-v.Z, 3, v.X).Unit * 7; Doings.Of(bb).Off = 1.6f; bb.Grip = 0.15f; Tell(Met.Slipped, ab, bb, bb.Centre); } }
                /* who hunts whom: flesh that hunts goes for flesh that is no heavier, unless it is told or tamed to be good */ if (at.Hunts && bt.Flesh && !ab.Held && !bb.Held && ab.Thing.Name != bb.Thing.Name && bb.Weight < 1.3f * ab.Weight && bb.Weight > 0.0004f * ab.Weight && far < 11 && !(bt.Hunts && bb.Weight > 0.8f * ab.Weight)) { if (far < prey && World.Time > a.sated) { prey = far; ad.Prey = bb; if (World.Time - a.told > 8) { a.told = World.Time; Tell(Met.Hunts, ab, bb, ab.Centre); } } if (far < 7 && b.Body.Thing.Mood is not ("sleeping" or "sleepy")) Doings.Of(bb).Dread(ab.Centre, 0.8f); if (gap < 0.45f && World.Time > a.sated) { a.sated = World.Time + 3.5f; ad.Off = 1; bb.Wake(); bb.Speed = new V(d.X, 0, d.Z).Unit * 4 + new V(0, 4, 0); Doings.Of(bb).Dread(ab.Centre, 4); Tell(Met.Tumbles, ab, bb, bb.Centre); } }
            }
            if (a.Sense.Fire <= 0 || !at.Machine) { }
        }
        foreach (var m in All) { if ((m.glued -= 0.1f) > 0) { m.Body.Speed = new(0, MathF.Min(0, m.Body.Speed.Y), 0); m.Body.Spin = V.Zero; Doings.Of(m.Body).Off = 0.25f; } }
    }
    static bool Over(Body a, Body b) { V d = b.At - a.Centre; float x = MathF.Abs(V.Dot(d, a.Turn.Right)), z = MathF.Abs(V.Dot(d, a.Turn.Ahead)); return x < a.Half.X && z < a.Half.Z && b.Foot < a.Top + 0.2f && b.Top > a.Foot - 0.1f; }
    static bool Fits(Body cage, Body who) { V d = who.Centre - cage.Centre; return MathF.Abs(V.Dot(d, cage.Turn.Right)) < 0.9f * cage.Half.X && MathF.Abs(V.Dot(d, cage.Turn.Ahead)) < 0.9f * cage.Half.Z && who.Half.X < cage.Half.X && who.Half.Z < 1.1f * cage.Half.Z && who.Half.Y < 1.05f * cage.Half.Y && cage.Foot < who.Top + 0.5f + MathF.Max(0, -0.05f * cage.Speed.Y) && cage.Top > who.Foot + 0.3f; }
    /// <summary>From now on it goes where the other goes. at: the place of its foot, in the numbers of the other thing.</summary>
    public static void Seat(Body who, Body on, V at, float turn = 0) { who.On = on; who.Seat = Pose.To(at, turn); who.Held = true; who.Rests = false; who.Speed = who.Spin = V.Zero; }

    void Light(Made m, Body by) { m.Burn = Math.Clamp(8 + 6 * MathF.Cbrt(m.Body.Weight), 9, 45); m.Sense.Fire = Math.Clamp(0.25f * MathF.Cbrt(m.Body.Weight), 0.3f, 1); m.Sense.Bright = MathF.Max(m.Sense.Bright, 0.7f); Tell(Met.Lit, by, m.Body, m.Body.Centre); }
    void Quench(Made m, Body by) { m.Burn = 0; m.Sense.Fire = 0; m.warm = -4; Tell(Met.Quenched, by, m.Body, m.Body.Centre); }
    void Pop(Made m, Body by) { if (m.Body.Gone) return; m.Body.Gone = true; Tell(Met.Popped, by, m.Body, m.Body.Centre); }
    void Short(Made m, Body by) { m.Dead = true; m.Shocks = 0; m.Sense.Loud = m.Sense.Bright = 0; var d = Doings.Of(m.Body); d.Off = 1e6f; m.Body.Wake(); m.Body.Spin += new V(2, 4, 1); World.Emit(EventKind.Charge, m.Body.At.X, m.Body.At.Y, m.Body.At.Z, 0.5f, -1, -1); Tell(Met.Shorted, by, m.Body, m.Body.Centre); }
    void Melt(Made m, Body by, float dt) { var b = m.Body; if (m.warm <= 0) Tell(Met.Melted, by, b, b.Centre); m.warm += dt; b.Grow(1 - 0.14f * dt * 1.6f); if (b.Size > 0.35f) return; b.Gone = true; if (Of(b).Melt is { } s && Recipes.Knows(s)) Take(Things.Put(Recipes.Make(s, Seed), new V(b.At.X, b.Foot + 0.02f, b.At.Z), 0), s).Raw = true; }

    /// <summary>Iron and the magnet go to each other, the lighter one faster; there they stay.</summary>
    void Pull(Made m, float dt)
    {
        var a = m.Body; if (Of(a).Pulls > 9 && World.Tick % 12 == 0 && World.Crowd is { } c && c.Drawn(a.Centre.X, a.Centre.Z, Of(a).Pulls, MathF.Cbrt(a.Weight)) && World.Time - m.told > 3) { m.told = World.Time; Tell(Met.Drawn, a, a, a.Centre); Tells($"The cars fly to {The(m)}"); } float reach = Of(a).Pulls, force = 26 * a.Weight + 900 * MathF.Cbrt(a.Weight); foreach (var o in All)
        {
            var b = o.Body; if (b == a || b.Gone || b.Held || a.On == b || Of(b).Iron < 0.12f || Of(b).Pulls > reach) continue; V d = a.Centre - b.Centre; float l = d.Length, gap = l - 0.6f * (a.Reach + b.Reach); if (gap > reach) continue; if (gap < 0.12f || (a.Nearest(b.Centre, out _) - b.Nearest(a.Centre, out _)).Length < 0.12f)
            {   /* the lighter hangs on the heavier */ var (small, big) = a.Weight < b.Weight ? (a, b) : (b, a); if (small.Weight < 0.7f * big.Weight || small.Thing.Alive == null) { V at = big.Stand.Own(small.Stand.At) * (1 / big.Size); float turn = MathF.Atan2(small.Turn.Ahead.X, small.Turn.Ahead.Z) - MathF.Atan2(big.Turn.Ahead.X, big.Turn.Ahead.Z); Seat(small, big, at, turn); Tell(Met.Stuck, a, b, small.Centre); if (Of(small.Id) is { } hung && Of(big.Id) is { } holds && !small.Piece) Tells($"Clank! {Cap(The(hung))} {Verb1(hung, "sticks")} to {The(holds)}"); if (small == a) return; } continue;
            }
            float f = force * MathF.Min(1, 0.3f + Of(b).Iron) * (1 - 0.75f * gap / reach); V u = d.Unit; float ab = MathF.Min(30, f / b.Weight), aa = MathF.Min(30, f / a.Weight); if (ab > 3) { b.Wake(); b.Grip = 0.12f; b.Speed += u * (ab * dt); } if (aa > 3) { a.Wake(); a.Grip = 0.12f; a.Speed -= u * (aa * dt); }
        }
    }
    /// <summary>One struck another: the weaker goes to pieces, what lives is flat for a moment.</summary>
    void Clash(Knock k)
    {
        if (Of(k.Id) is not { } m || Of(k.Other) is not { } o || m.Body.Gone || o.Body.Gone || m.Body.Held || o.Body.Held) return; var b = m.Body; if (Of(o.Body).Balloon || Of(b).Balloon) return; if (m.Sense.Lives) { if (o.Body.Weight > 1.5f * b.Weight && k.Speed > 3 && World.Time - m.jolt > 2) { m.jolt = World.Time; Doings.Of(b).Off = 1.5f; Doings.Of(b).Dread(o.Body.Centre, 4); Tell(Met.Squashed, o.Body, b, k.At); } return; }
        if (o.Sense.Lives && o.Body.Weight < 200) return; if (Things.Strike(b, k.At, Act.Blow(o.Body.Weight, k.Speed, o.Sense.Hard, m.Sense.Hard) * (o.Body.Weight > 5 * b.Weight ? 1.6f : 1)) > 1) Tell(Met.Smashed, o.Body, b, k.At);
    }

    // ---------------------------------------------------------------- tied together
    public sealed class Tie { public Body A, B; public Thing Line; public float Long, Age; public bool Gone; public V Ends(Body b) => b.Centre with { Y = MathF.Min(b.Top - 0.05f, b.Foot + 0.75f) }; public V From => Ends(A); public V To => Ends(B); }
    public readonly List<Tie> Ties = new();
    bool Goes(Body b) => Doings.Of(b).Nature is var n && (n.Manner == Manner.Wills || Doings.Helm(b) != null);
    void Tied(Tie t, float dt)
    {
        t.Age += dt; if (t.A.Gone || t.B.Gone) { t.Gone = true; return; } V d = t.To - t.From; float l = d.Length; if (l > t.Long) { V u = d * (1 / l); /* who goes by itself drags what is much heavier: this is a cartoon */ bool pa = Goes(t.A), pb = Goes(t.B); float wa = t.A.Held ? 0 : 1 / (pb && !pa ? MathF.Min(t.A.Weight, 1.5f * t.B.Weight) : t.A.Weight), wb = t.B.Held ? 0 : 1 / (pa && !pb ? MathF.Min(t.B.Weight, 1.5f * t.A.Weight) : t.B.Weight); if (pa && !pb) t.B.Grip = MathF.Min(t.B.Grip, 0.25f); if (pb && !pa) t.A.Grip = MathF.Min(t.A.Grip, 0.25f); if (pa != pb && l - t.Long > 0.02f) { var (load, sign) = pa ? (t.B, -1f) : (t.A, 1f); if (!load.Held) { V go = u * (sign * MathF.Min(2.6f * dt, 0.5f * (l - t.Long))); load.Wake(); load.At += go with { Y = 0 }; /* and it turns its nose into the rope */ float yaw = MathF.Atan2(sign * u.X, sign * u.Z) - MathF.Atan2(load.Turn.Ahead.X, load.Turn.Ahead.Z); yaw -= MathF.Tau * MathF.Round(yaw / MathF.Tau); if (load.Turn.Up.Y > 0.7f) load.Spin = load.Spin with { Y = 1.5f * yaw }; } } if (wa + wb > 0) { float apart = V.Dot(t.B.Speed - t.A.Speed, u), j = (apart + MathF.Min(3, 2.5f * (l - t.Long))) / (wa + wb); if (j > 0) { if (j * wa > 0.02f) t.A.Wake(); if (j * wb > 0.02f) t.B.Wake(); t.A.Speed += u * (j * wa); t.B.Speed -= u * (j * wb); } } }
        /* whoever runs into it falls over it, if what it is tied to holds */ foreach (var q in Moods)
        {
            var a = q.Hunter.M; if (q.Off || q.Trapped || !a.Alive || a.Downed > 0 || q.tripped > 0) continue; V p = t.From, e = t.To; float ex = e.X - p.X, ez = e.Z - p.Z, s = Num.Clamp01(((a.X - p.X) * ex + (a.Z - p.Z) * ez) / MathF.Max(1e-3f, ex * ex + ez * ez)), dx = p.X + s * ex - a.X, dz = p.Z + s * ez - a.Z, y = p.Y + s * (e.Y - p.Y); if (dx * dx + dz * dz > 0.36f * a.R * a.R || y > a.Y + 1.2f * a.R || y < a.Y || a.SpeedNow < 2) continue;
            q.tripped = 5; float holds = MathF.Min(1, MathF.Min(t.A.Weight, t.B.Weight) / (60 * a.Mass)), f = Feel(q, Effect.Trip, Of(t.A.Id) ?? All[0], MathF.Min(1.2f, a.SpeedNow / 6) * (0.35f + 0.75f * holds), 0.24f), v = MathF.Max(0.1f, MathF.Sqrt(a.Vx * a.Vx + a.Vz * a.Vz)); if (f > 0.34f) { a.KnockX += 4 * a.Vx / v; a.KnockZ += 4 * a.Vz / v; fight.Topple(a.Id, 0.7f * f, a.Vx / v, a.Vz / v); } else fight.Stagger(a.Id, 0.5f); foreach (var b in new[] { t.A, t.B }) if (!b.Held) { b.Wake(); b.Speed += new V(a.Vx, 0.5f, a.Vz) * MathF.Min(0.8f, 40 * a.Mass / b.Weight); } t.Gone = true; Tell(Met.Snapped, t.A, t.B, new V(a.X, y, a.Z)); return;
        }
    }
    /// <summary>A rope that comes to lie by two things ties them: the coil itself is used up.</summary>
    void Knot(Made m)
    {
        if (m.Body.Age is < 0.5f or > 6 || m.Body.Held || m.Word != "rope" || Ties.Count > 6) return; Body a = null, b = null; float da = 3, db = 9; foreach (var o in All) if (o != m && !o.Body.Gone && !o.Body.Piece && !o.Body.Held && o.Body.Weight > 5) { float d = (o.Body.Nearest(m.Body.Centre, out _) - m.Body.Centre).Length; if (d < da) { b = a; db = da; a = o.Body; da = d; } else if (d < db) { b = o.Body; db = d; } } if (a == null || b == null) return; Bind(a, b, Plan.Line(Plan.Kind(m.Text), Seed)); m.Body.Gone = true;
    }
    public void Bind(Body a, Body b, Thing line) { var t = new Tie { A = a, B = b, Line = line }; t.Long = MathF.Max(1.5f, (t.To - t.From).Length + 0.15f); Ties.Add(t); Tell(Met.Tied, a, b, (t.From + t.To) * 0.5f); }

    // ---------------------------------------------------------------- put over it
    /// <summary>A cage that comes down over the monster holds it, for as long as it is strong.</summary>
    bool Cages(Mood q, Made m)
    {
        var a = q.Hunter.M; var b = m.Body; if (b == q.cage?.Body) return true; if (q.cage != null || !Of(b).Hollow || b.Held || b.Piece || World.Time - m.Eaten < 1 && m.Eaten > 0) return false; float tall = Growth.ModelHeight * a.R; if (MathF.Min(b.Half.X, b.Half.Z) < 0.72f * a.R || 2 * b.Half.Y < 0.5f * tall || Dist(a, b.Centre) > 0.6f * a.R || b.Foot < a.Y + 0.2f * a.R || b.Foot > a.Y + tall) return false;
        q.cage = m; b.Held = true; q.Stuck = 3 + 8 * Feel(q, Effect.Hold, m, 0.4f + 0.6f * m.Sense.Hard, 0.24f); q.at = null; Tell(Met.Caged, b, null, b.Centre); World.Emit(EventKind.Blow, a.X, a.Y, a.Z, a.R, a.Id, a.Id); return true;
    }
    void Caged(Mood q, float dt)
    {
        if (q.cage == null) foreach (var o in All) if (o.Over && !o.Body.Gone && !o.Body.Held && o.Body.Age < 2 && o.Body.Foot > q.Hunter.M.Y + 0.3f * q.Hunter.M.R) { var w = q.Hunter.M; V mid = o.Body.Centre; o.Body.At += new V(Math.Clamp(w.X - mid.X, -9 * dt, 9 * dt), 0, Math.Clamp(w.Z - mid.Z, -9 * dt, 9 * dt)); } /* asked for over it: it comes down on it and not beside */
        if (q.cage is not { } m) return; var a = q.Hunter.M; var b = m.Body; float low = MathF.Max(a.Y, b.Foot - 12 * dt); b.Was = b.At; b.WasTurn = b.Turn; b.Turn = Pose.To(V.Zero, a.Yaw); V c = b.Turn.Way(b.Middle); b.At = new V(a.X - c.X, low + b.Half.Y - c.Y, a.Z - c.Z); b.Speed = V.Zero;
        /* it throws itself against the bars, first now and then, at last without a pause; at each blow the cage tips and jumps */ if (q.Stuck > 0 && !q.Trapped && !b.Gone) { q.rattle += dt; float pause = Math.Clamp(0.45f + 0.28f * q.Stuck, 0.5f, 1.7f), t = q.rattle; if (t > pause) { q.rattle = t = 0; q.side = -q.side; fight.Stagger(a.Id, 0.3f); { /* where it strikes, in the cage's own frame: before it, then round about; each bar gives a little more every time */ float way = 2.4f * m.Bends.Count; m.Bends.Add(new V(MathF.Sin(way), 0.55f + 0.12f * MathF.Sin(1.7f * m.Bends.Count), MathF.Cos(way))); } Tell(Met.Rattles, b, null, b.Centre); World.Emit(EventKind.Blow, a.X, a.Y + a.R, a.Z, 0.5f * a.R, a.Id, a.Id); if (q.Stuck > 2) Tells($"It throws itself against {The(m)}"); } float hit = MathF.Exp(-6 * t) * MathF.Sin(MathF.Min(1, 9 * t) * MathF.PI * 0.5f) * (0.10f + 0.14f / (1 + 0.5f * q.Stuck)); b.Turn = Pose.To(V.Zero, a.Yaw, 0.4f * hit, q.side * hit); if (m.Bends.Count > 0) { V k = m.Bends[^1]; b.At += b.Turn.Way(new V(k.X, 0, k.Z)) * (-1.2f * hit * a.R) + new V(0, b.Half.X * MathF.Sin(hit), 0); /* it goes into the bars */ } return; }
        if (q.Trapped || b.Gone) return; Tell(Met.Freed, b, null, b.Centre); Tells($"It has broken out of {The(m)}"); q.cage = null; b.Held = false; m.Eaten = World.Time; b.Wake(); if (Things.Strike(b, b.Centre, 1e6f, new V(0, 3 * b.Weight, 0)) < 2) b.Gone = true;
    }
}
