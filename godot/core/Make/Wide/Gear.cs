using System;
using System.Collections.Generic;

namespace Making;

/// <summary>A part asked for by name: "with a red saddle and two wheels".</summary>
public readonly record struct Fitting(string What, uint? Colour, int Count, float Size);

/// <summary>"With saddle and reins", "on a leash", "with a captain on top", "pulled by two hens": real parts, each at its place on any thing, named so that Jobs knows what they are for. What it then does with them is not decided here.</summary>
public sealed partial record Wish
{
    /// <summary>"For three", "with five seats": Thing.Seats. 0: not said.</summary>
    public int Seats { get; init; }
    public IReadOnlyList<Fitting> Gear { get; init; } /// <summary>Who or what is on top of it: a rider, a captain, a trampoline on deck.</summary>
    public Phrase Rider { get; init; } /// <summary>What it is harnessed behind.</summary>
    public Phrase Pull { get; init; }
    public bool Has(string gear) { if (Gear != null) foreach (var g in Gear) if (g.What == gear) return true; return false; }
    static float Between(float a, float b, float t) => a + (b - a) * t;
    const uint Hide = 0x7a4220, Dark = 0x2a2624, Metal = 0xb8bcc0;

    /// <summary>What the fittings go by: the whole of it, its trunk, its head and neck if it has any, and where one sits.</summary>
    sealed class Places
    {
        public Body All, Trunk, Head; public V Neck, NeckWay; public bool Lives; public V Seat; public float K; public int Trunks, Heads; List<Part> own;
        public Places(Bench b, Body body)
        {
            var parts = b.Thing.Parts; own = new(parts); All = body; K = Math.Clamp(0.42f * body.Long, 0.02f, 1.1f);   /* a person's measure; smaller on what is small */ var trunk = new List<Part>(); var head = new List<Part>(); Trunks = Largest(parts); Heads = -1; float front = -1e9f; var alive = b.Thing.Alive;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i]; if (alive is { } a && i < a.Roles.Count && (a.Roles[i] & Life.Role.Carries) != 0 && !p.Name.Contains("tail") && !p.Name.Contains("mane")) trunk.Add(p);
                if (p.Name.Contains("head") && !p.Name.Contains("light") && !p.Name.Contains("lamp") && !p.Name.Contains("board") || p.Name.Contains("skull")) { head.Add(p); float z = p.Pose.Place(p.Middle).Z; if (z > front) { front = z; Heads = i; } }
            }
            Lives = alive != null || b.Born == Kind.Living; if (trunk.Count == 0 && Lives) trunk.Add(parts[Trunks]); Trunk = trunk.Count > 0 ? new Body(trunk) : body; if (Lives && Heads >= 0) { Head = new Body(new List<Part> { parts[Heads] }); if (Head.Mid.Z < Trunk.Mid.Z && Head.Mid.Y < Trunk.Mid.Y) Head = null; } else Heads = -1;
            if (Head != null) { V from = P(Trunk.Mid.X, Trunk.Mid.Y + 0.15f * Trunk.Size.Y, Trunk.High.Z - 0.2f * Trunk.Size.Z), to = Head.Mid; Neck = V.Mix(from, to, 0.42f); NeckWay = (to - from).Unit; }
            Seat = Top(Trunk, 0.02f, -0.02f);
        }
        /// <summary>From above onto it: so far from the middle, in shares of its size. The flattest of some places beside it.</summary>
        public static V Top(Body o, float x, float z)
        {
            V best = P(o.Mid.X + x * o.Size.X, o.High.Y, o.Mid.Z + z * o.Size.Z); float least = 1e9f; for (int i = -3; i <= 3; i++) for (int j = -1; j <= 1; j++) { float px = o.Mid.X + (x + 0.09f * j) * o.Size.X, pz = o.Mid.Z + (z + 0.055f * i) * o.Size.Z; if (o.Hit(P(px, o.High.Y + 1, pz), -V.Up) is not { } h) continue; float bad = MathF.Abs(i) * 0.05f + MathF.Abs(j) * 0.09f + (o.High.Y - h.Y) / MathF.Max(1e-4f, o.Size.Y); if (bad < least) { least = bad; best = h; } } return best;
        }
        /// <summary>The own part nearest to a place: that one bears what is put there.</summary>
        public Part By(V at) { Part best = own[0]; float least = 1e9f; foreach (var p in own) { if (p.Joint.Kind is Hold.Loose or Hold.Wheel && p != own[0]) continue; V w = p.Pose.Own(at) - p.Middle; w = new(MathF.Max(0, MathF.Abs(w.X) - p.Half.X), MathF.Max(0, MathF.Abs(w.Y) - p.Half.Y), MathF.Max(0, MathF.Abs(w.Z) - p.Half.Z)); float d = w.Length - 0.02f * p.Half.Length; if (d < least) { least = d; best = p; } } return best; }
    }
    /// <summary>A strap round a body, in the plane across "way" through a place.</summary>
    static V[] Girth(Body o, V at, V way, float off)
    {
        V a = V.Cross(MathF.Abs(way.Y) > 0.9f ? V.Ahead : V.Up, way).Unit, c = V.Cross(way, a).Unit; const int n = 18; var l = new List<V>(); float far = 2 * o.Long; for (int i = 0; i < n; i++) { float t = i * Tau / n; V d = a * Cos(t) + c * Sin(t); if (o.Hit(at + d * far, -d) is { } h && V.Dot(h - at, d) > 0) l.Add(h + d * off); } return l.Count >= 5 ? l.ToArray() : null;
    }
    static Part Tube(Bench b, string name, string stuff, float r, uint c, bool closed, params V[] line) => b.Put(name, stuff, new Pipe(closed ? line : Pipe.Curve(4, line), r, 8, closed), Pose.Origin, c);

    void Fit(Bench b, Body body, uint main)
    {
        var at = new Places(b, body); var parts = b.Thing.Parts; float k = at.K; bool sits = false; V seat = at.Seat; int had = parts.Count;
        /* first what one sits on: the rest goes by it */
        foreach (var g in Gear) if (g.What is "saddle" or "seat") { float s = k * g.Size; b.On(at.By(seat)); if (g.What == "saddle") Saddle(b, at, s, g.Colour ?? Hide); else Chair(b, seat, s, g.Colour ?? 0xb8302a); b.Thing.Use |= Use.Sit | Use.Ride; sits = true; }
        foreach (var g in Gear)
        {
            float s = k * g.Size; uint? c = g.Colour; V top = Places.Top(body, 0, 0); switch (g.What)
            {
                case "reins": Reins(b, at, s, c ?? 0x3a2418, sits); break;
                case "harness": { b.On(at.By(at.Trunk.Mid)); foreach (float z in new[] { 0.2f, -0.18f }) if (Girth(at.Trunk, P(at.Trunk.Mid.X, at.Trunk.Mid.Y, at.Trunk.Mid.Z + z * at.Trunk.Size.Z), V.Ahead, 0.01f * s) is { } l) Tube(b, "harness", "leather", 0.035f * s, c ?? 0xc8301c, true, l); V grip = Places.Top(at.Trunk, 0, 0.02f); var h = Tube(b, "harness handle", "leather", 0.032f * s, c ?? 0xc8301c, false, grip + P(0, -0.02f * s, 0.24f * s), grip + P(0, 0.2f * s, 0.16f * s), grip + P(0, 0.2f * s, -0.16f * s), grip + P(0, -0.02f * s, -0.24f * s)); Bench.Does(h, Job.Held); break; }
                case "leash": Leash(b, at, s, c ?? 0xc8301c); break;
                case "controls": if (b.Born != Kind.Vehicle) Steer(b, at, seat, s, c ?? Dark, sits); break;   /* a train has its own */
                case "steering wheel": Steer(b, at, seat, s, c ?? Dark, sits); break;
                case "handle": for (int i = 0; i < Math.Min(g.Count, 2); i++) { V q = g.Count > 1 ? Places.Top(body, i == 0 ? -0.3f : 0.3f, 0) : sits ? Places.Top(at.Trunk, 0, 0.3f) : top; b.On(at.By(q)); float w = 0.3f * s; var p = Tube(b, "handle", c == null ? "steel" : "paint", 0.035f * s, c ?? Metal, false, q + P(-w, -0.05f * s, 0), q + P(-w, 0.3f * s, 0), q + P(0, 0.38f * s, 0), q + P(w, 0.3f * s, 0), q + P(w, -0.05f * s, 0)); Bench.Does(p, Job.Held); } break;
                case "switch": Switch(b, body, at, s, c ?? 0xe8e0d0); break;
                case "propeller": Propeller(b, body, at, s, c ?? 0xc8301c, g.Count); break;
                case "balloon": Balloons(b, body, at, c, g.Count > 1 ? Math.Min(g.Count, 9) : g.Size > 2 ? 1 : 3, g.Size); break;
                case "sail": Sail(b, body, at, c ?? 0xf6f0e0, g.Size); break;
                case "rope": Hang(b, body, at, s, c ?? 0xc8a468, false); break;
                case "rope ladder": Hang(b, body, at, s, c ?? 0xc8a468, true); break;
                case "door": Gate(b, body, at, c ?? 0x7a3f1c); break;
                case "engine": Engine(b, body, at, c ?? 0x5a5f66); break;
                case "rocket engine": Boost(b, body, 1); break;
                case "lamp": foreach (int x in new[] { -1, 1 }) { V q = body.Side(V.Ahead, body.Mid.X + x * 0.27f * body.Size.X, body.Low.Y + 0.55f * body.Size.Y, 0); b.On(at.By(q)); float r = 0.15f * s; b.Put("headlight rim", "steel", new Turned(new[] { (0.55f * r, -0.9f * r), (r, 0), (1.05f * r, 0.35f * r), (0.95f * r, 0.35f * r) }, 20), Pose.To(q, 0, Pi / 2), Metal); b.Put("headlight", "light", new Turned(new[] { (0.95f * r, 0.2f * r), (0.6f * r, 0.42f * r), (0f, 0.5f * r) }, 20), Pose.To(q, 0, Pi / 2), c ?? 0xfff0b0).Glow = 1; } b.Thing.Use |= Use.Lights; break;
                case "flag": { V q = Places.Top(body, 0, -0.3f); b.On(at.By(q)); float h = 1.5f * s; var m = b.Bar("pole", "wood", q - P(0, 0.06f * s, 0), q + P(0, h, 0), 0.025f * s, 0x8a623c, 8); b.On(m); var f = b.Skin("flag", "cloth", 10, 4, (u, v) => q + P(0.09f * s * Sin(u * 6), h - 0.03f * s - 0.55f * s * v, -0.9f * s * u - 0.02f * s), 0.008f * s, c ?? 0xd02818); break; }
                case "basket": { V q = body.Side(V.Ahead, body.Mid.X, body.Low.Y + 0.66f * body.Size.Y, 0); b.On(at.By(q)); float r = 0.32f * s; b.Turn("basket", "straw", q + P(0, -0.55f * r, 0.95f * r), new[] { (0.7f * r, 0f), (r, 1.1f * r), (1.05f * r, 1.2f * r), (0.93f * r, 1.2f * r), (0.62f * r, 0.08f * r), (0f, 0.08f * r) }, 20, c ?? 0xc89a50); b.Thing.Use |= Use.Holds; break; }
                case "bell": { V q = body.Side(V.Ahead, body.Mid.X, body.Low.Y + 0.6f * body.Size.Y, 0); if (at.Head != null) q = at.Neck - P(0, 0.5f * at.Head.Size.Y, 0); b.On(at.By(q)); float r = 0.16f * s; if (at.Head != null && Girth(body, at.Neck, at.NeckWay, 0.01f * s) is { } l) Tube(b, "collar", "leather", 0.03f * s, 0xb8241c, true, l); var p = b.Turn("bell", "brass", q + P(0, -1.6f * r, 0.6f * r), new[] { (r, 0f), (0.8f * r, 0.4f * r), (0.55f * r, 1.2f * r), (0f, 1.5f * r) }, 20, c ?? 0xd8a838); p.Noise = 0.8f; break; }
                case "sunglasses": Shades(b, body, at, c ?? 0x141416); break;
                case "antlers": foreach (int x in new[] { -1, 1 }) { V q; if (at.Head is { } h) { q = h.Hit(P(h.Mid.X + x * 0.22f * h.Size.X, h.High.Y + 1, h.Mid.Z - 0.1f * h.Size.Z), -V.Up) ?? P(h.Mid.X, h.High.Y, h.Mid.Z); b.On(b.Thing.Parts[at.Heads]); } else { q = Places.Top(body, x * 0.3f, -0.4f); b.On(at.By(q)); } float a = (at.Head != null ? 1.3f * at.Head.Size.Y : 0.35f * body.Long) * g.Size; uint e = c ?? 0xc8a878; var stem = Tube(b, "antler", "horn", 0.045f * a, e, false, q - P(0, 0.05f * a, 0), q + P(x * 0.25f * a, 0.35f * a, -0.08f * a), q + P(x * 0.5f * a, 0.65f * a, 0), q + P(x * 0.45f * a, a, 0.12f * a)); b.On(stem); foreach (var (u, w) in new[] { (0.35f, 0.25f), (0.62f, 0.5f), (0.8f, 0.52f) }) b.Put("antler", "horn", new Pipe(new[] { q + P(x * w * a, u * a, -0.02f * a), q + P(x * (w + 0.12f) * a, (u + 0.24f) * a, 0.14f * a) }, 0.03f * a, 7, end: 0.008f * a), Pose.Origin, e); } break;
                case "moustache": { var eyes = Eyed(parts); V q; float a; if (eyes.Count >= 2) { V l = parts[eyes[0]].Pose.Place(parts[eyes[0]].Middle), r = parts[eyes[1]].Pose.Place(parts[eyes[1]].Middle); a = MathF.Max(0.7f * MathF.Abs(l.X - r.X), 0.08f * body.Long); q = body.Side(V.Ahead, 0.5f * (l.X + r.X), 0.5f * (l.Y + r.Y) - 0.6f * a, 0); } else { a = 0.2f * MathF.Min(body.Size.X, body.Size.Y); q = body.Side(V.Ahead, body.Mid.X, body.Low.Y + 0.5f * body.Size.Y, 0); } b.On(at.By(q)); foreach (int x in new[] { -1, 1 }) b.Put("moustache", "hair", new Pipe(Pipe.Curve(4, P(0, 0.05f * a, 0.05f * a), P(x * 0.4f * a, 0.1f * a, 0.1f * a), P(x * 0.8f * a, -0.12f * a, 0.03f * a), P(x * 1.1f * a, 0.12f * a, 0)), 0.17f * a, 10, end: 0.02f * a), Pose.To(q), c ?? 0x3a2214); break; }
                case "oars": foreach (int x in new[] { -1, 1 }) { V q = body.Side(P(x, 0, 0), body.Mid.X, body.Low.Y + 0.75f * body.Size.Y, body.Mid.Z); b.On(at.By(q)); float a = 1.6f * s; V u = P(x * 0.8f, -0.55f, 0.2f).Unit; var o = b.Bar("oar", "wood", q - u * (0.5f * a), q + u * a, 0.035f * s, c ?? 0xb8864c, 8); Bench.Does(o, Job.Flies); b.On(o); b.Put("oar blade", "wood", new Slab(Wide.Loop(3, (-0.09f * a, 0f), (0.09f * a, 0f), (0.12f * a, 0.38f * a), (-0.12f * a, 0.38f * a)), 0.03f * s, 0.008f * s), Pose.Along(q + u * a, q + u * (1.38f * a)) with { At = q + u * a }, c ?? 0xb8864c); } break;
                case "remote": Remote(b, body, at, c ?? 0x26282c); break;
            }
        }
        b.On(parts[at.Trunks]); for (int i = had; i < parts.Count; i++) parts[i].Detail = false;
    }

    void Saddle(Bench b, Places at, float k, uint c)
    {
        V q = at.Seat; if (!at.Lives) k *= Math.Clamp(1.1f * MathF.Min(at.All.Size.X, at.All.Size.Z) / MathF.Max(1e-3f, k), 0.55f, 1); float w = MathF.Min(0.3f * k, 0.6f * at.Trunk.Size.X + 0.08f * k); /* a girth first: it bears the rest */ if (Girth(at.Trunk, P(at.Trunk.Mid.X, at.Trunk.Mid.Y, q.Z), V.Ahead, 0.012f * k) is { } l) Tube(b, "girth", "leather", 0.03f * k, 0x4a2a14, true, l);
        if (at.Lives) { var cloth = b.Skin("saddle cloth", "cloth", 12, 6, (u, v) => { float a = (u - 0.5f) * 2, x = a * 1.5f * w, z = q.Z + (v - 0.5f) * 0.85f * k; V down = at.Trunk.Hit(P(q.X + x, at.Trunk.High.Y + 1, z), -V.Up) ?? P(q.X + x, q.Y - MathF.Abs(a) * MathF.Abs(a) * 0.35f * k, z); return down with { Y = MathF.Max(down.Y, q.Y - 0.55f * k) + 0.02f * k }; }, 0.012f * k, 0x2f4f8a); b.On(cloth); }
        var s = b.Put("saddle", "leather", new Blob(new[] { new Blob.Bone(P(0, 0.09f * k, 0.12f * k), P(0, 0.09f * k, -0.14f * k), 0.13f * k, 0.17f * k, 0, P(1.25f, 0.55f, 1), 0.6f), new Blob.Bone(P(-0.1f * k, 0.2f * k, -0.29f * k), P(0.1f * k, 0.2f * k, -0.29f * k), 0.075f * k, 0.075f * k, 0, P(1, 1.2f, 0.7f), 0.8f), new Blob.Bone(P(0, 0.14f * k, 0.24f * k), P(0, 0.29f * k, 0.3f * k), 0.06f * k, 0.04f * k, 0, P(1, 1, 1), 0.7f) }, 34), Pose.To(q + P(0, 0.02f * k, 0)), c); Bench.Does(s, Job.Seat); b.On(s);
        foreach (int x in new[] { -1, 1 }) { V top = q + P(x * w * 0.75f, 0.06f * k, 0.03f * k), low = q + P(x * (MathF.Max(0.5f * at.Trunk.Size.X, w) + 0.07f * k), -0.5f * k, 0.05f * k); low = low with { Y = MathF.Max(low.Y, at.All.Low.Y + 0.1f * k) }; b.Bar("stirrup strap", "leather", top, low, 0.017f * k, c, 6); var r = Tube(b, "stirrup", "steel", 0.014f * k, Metal, true, low, low + P(0, -0.07f * k, 0.07f * k), low + P(0, -0.15f * k, 0.07f * k), low + P(0, -0.15f * k, -0.07f * k), low + P(0, -0.07f * k, -0.07f * k)); }
    }
    static void Chair(Bench b, V q, float k, uint c)
    {
        var foot = b.Bar("seat post", "steel", q - P(0, 0.08f * k, 0), q + P(0, 0.14f * k, 0), 0.09f * k, Metal, 12); b.On(foot); var s = b.Box("seat", "leather", P(0.5f * k, 0.12f * k, 0.48f * k), q + P(0, 0.2f * k, 0), 0.04f * k, c); Bench.Does(s, Job.Seat); b.On(s); b.Box("seat back", "leather", P(0.5f * k, 0.6f * k, 0.11f * k), q + P(0, 0.52f * k, -0.25f * k), 0.04f * k, c, tip: -0.12f);
    }
    void Reins(Bench b, Places at, float k, uint c, bool sits)
    {
        V hand = at.Seat + P(0, 0.42f * k, sits ? 0.42f * k : 0.2f * k), l, r; if (at.Head is { } h)
        {   // a band round the nose, and from its two sides back to the hands
            V nose = P(h.Mid.X, h.Mid.Y - 0.1f * h.Size.Y, h.Mid.Z + 0.2f * h.Size.Z); b.On(b.Thing.Parts[at.Heads]); if (Girth(h, nose, V.Ahead, 0.01f * k) is { } g) { var band = Tube(b, "bridle", "leather", 0.022f * k, c, true, g); b.On(band); } V q = nose + P(0, 0.12f * h.Size.Y, -0.25f * h.Size.Z); if (Girth(h, q, P(0, -0.45f, 1).Unit, 0.01f * k) is { } g2) Tube(b, "bridle", "leather", 0.022f * k, c, true, g2); l = h.Side(P(-1, 0, 0), h.Mid.X, nose.Y, nose.Z); r = h.Side(P(1, 0, 0), h.Mid.X, nose.Y, nose.Z);
        }
        else if (at.Lives) { float y = at.Trunk.Low.Y + 0.62f * at.Trunk.Size.Y; l = at.Trunk.Side(P(-1, 0, 0), at.Trunk.Mid.X, y, at.Trunk.Mid.Z + 0.2f * at.Trunk.Size.Z); r = at.Trunk.Side(P(1, 0, 0), at.Trunk.Mid.X, y, at.Trunk.Mid.Z + 0.2f * at.Trunk.Size.Z); }
        else { float y = at.All.Low.Y + 0.7f * at.All.Size.Y, x = 0.32f * at.All.Size.X; if (at.All.Size.Y > 2 * at.All.Size.Z) y = MathF.Max(y, at.Seat.Y - 0.3f * at.All.Size.Y); l = at.All.Side(V.Ahead, at.All.Mid.X - x, y, 0); r = at.All.Side(V.Ahead, at.All.Mid.X + x, y, 0); foreach (V q in new[] { l, r }) { b.On(at.By(q)); b.Put("ring", "brass", new Pipe(new[] { P(0.05f * k, 0, 0), P(0, 0.05f * k, 0), P(-0.05f * k, 0, 0), P(0, -0.05f * k, 0) }, 0.014f * k, 8, true), Pose.To(q + P(0, 0, 0.01f * k)), 0xd0a040); } hand = hand with { Z = MathF.Min(hand.Z, MathF.Max(l.Z, at.Seat.Z) + 0.35f * k) }; }
        b.On(at.By(V.Mix(l, r, 0.5f))); V sag(V a, float t) => V.Mix(a, hand, t) - P(0, 0.12f * k * Sin(Pi * t), 0); float side = 0.09f * k; float wide = 0.4f * MathF.Abs(r.X - l.X); var p = Tube(b, "reins", "leather", 0.022f * k, c, false, l, sag(l, 0.35f) + P(-0.25f * wide, 0, 0), sag(l, 0.75f), hand + P(-side, 0, 0), hand + P(0, 0.02f * k, -0.12f * k), hand + P(side, 0, 0), sag(r, 0.75f), sag(r, 0.35f) + P(0.25f * wide, 0, 0), r); Bench.Does(p, Job.Held);
    }
    void Leash(Bench b, Places at, float k, uint c)
    {
        V from; float low = at.All.Low.Y; if (at.Head != null) { b.On(at.By(at.Neck)); var near = at.All; if (Girth(near, at.Neck, at.NeckWay, 0.012f * k) is { } g) { var ring = Tube(b, "collar", "leather", 0.04f * k, c, true, g); b.On(ring); int best = 0; for (int i = 1; i < g.Length; i++) if (g[i].X + 0.3f * g[i].Z - 0.2f * g[i].Y > g[best].X + 0.3f * g[best].Z - 0.2f * g[best].Y) best = i; from = g[best]; } else from = at.Neck; }
        else { from = at.All.Side(V.Ahead, at.All.Mid.X, low + 0.4f * at.All.Size.Y, 0); b.On(at.By(from)); b.Put("ring", "steel", new Pipe(new[] { P(0.06f * k, 0, 0), P(0, 0.06f * k, 0), P(-0.06f * k, 0, 0), P(0, -0.06f * k, 0) }, 0.016f * k, 8, true), Pose.To(from), Metal); }
        float y = low + 0.03f * k, x = MathF.Max(from.X, at.All.High.X) + 0.25f * k; V end = P(x + 0.55f * k, y, from.Z + 0.45f * k); var p = Tube(b, "leash", "leather", 0.024f * k, c, false, from, V.Mix(from, P(x, y, from.Z), 0.5f) + P(0.15f * k, -0.05f * k, 0.05f * k), P(x, y, from.Z + 0.12f * k), P(x + 0.25f * k, y, from.Z + 0.32f * k), end); b.On(p); var loop = Tube(b, "leash handle", "leather", 0.026f * k, c, true, end, end + P(0.14f * k, 0, 0.02f * k), end + P(0.24f * k, 0, 0.13f * k), end + P(0.16f * k, 0, 0.23f * k), end + P(0.02f * k, 0, 0.16f * k)); Bench.Does(loop, Job.Held); Bench.Does(p, Job.Held);
    }
    static void Steer(Bench b, Places at, V seat, float k, uint c, bool sits)
    {
        V foot = sits ? (at.Trunk.Hit(P(seat.X, at.Trunk.High.Y + 1, seat.Z + 0.5f * k), -V.Up) ?? seat + P(0, -0.1f * k, 0.3f * k)) : Places.Top(at.All, 0, 0.3f), hub = P(foot.X, MathF.Max(foot.Y, sits ? seat.Y : foot.Y) + 0.55f * k, foot.Z - 0.12f * k); b.On(at.By(foot)); var post = b.Bar("steering column", "steel", foot - P(0, 0.05f * k, 0), hub, 0.035f * k, Metal, 10); b.On(post); V up = (hub - foot).Unit; up = (up + P(0, 0.2f, -0.6f)).Unit; V x = V.Right, z = V.Cross(x, up).Unit; var pose = new Pose(x, up, z, hub); var ring = new V[16]; for (int i = 0; i < 16; i++) { float a = i * Tau / 16; ring[i] = P(0.25f * k * Cos(a), 0, 0.25f * k * Sin(a)); }
        var w = b.Put("steering wheel", "plastic", new Pipe(ring, 0.032f * k, 10, true), pose, c); Bench.Does(w, Job.Held); b.On(w); b.Put("steering hub", "plastic", new Turned(new[] { (0.07f * k, -0.03f * k), (0.07f * k, 0.02f * k), (0f, 0.03f * k) }, 16), pose, c); for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + Pi / 2; b.Put("steering spoke", "steel", new Pipe(new[] { V.Zero, P(0.24f * k * Cos(a), 0, 0.24f * k * Sin(a)) }, 0.018f * k, 6), pose, Metal); }
    }
    void Switch(Bench b, Body body, Places at, float k, uint c)
    {
        k = MathF.Min(k, 0.7f) * 1.25f; float y = body.Low.Y + MathF.Min(1.2f, 0.55f * body.Size.Y); V q = body.Side(V.Ahead, body.Mid.X + 0.16f * body.Size.X, y, 0); b.On(at.By(q)); var box = b.Box("switch box", "plastic", P(0.24f * k, 0.36f * k, 0.12f * k), q + P(0, 0, 0.03f * k), 0.02f * k, c); b.On(box); var s = b.Bar("switch lever", "steel", q + P(0, -0.03f * k, 0.08f * k), q + P(0, 0.13f * k, 0.24f * k), 0.022f * k, Metal, 8); b.On(s); Bench.Does(s, Job.Held); var knob = b.Put("switch knob", "plastic", new Turned(Wide.Ball(0.045f * k), 14), Pose.To(q + P(0, 0.09f * k, 0.25f * k)), 0xe02018); Bench.Does(knob, Job.Held); b.On(box); b.Put("switch light", "light", new Turned(Wide.Ball(0.025f * k), 12), Pose.To(q + P(0.07f * k, 0.09f * k, 0.09f * k)), 0x40e050).Glow = 0.8f;
    }
    void Propeller(Bench b, Body body, Places at, float k, uint c, int n)
    {
        bool front = Wings || (b.Thing.Use & Use.Ride) != 0 && b.Born == Kind.Vehicle; float r = Math.Clamp(0.34f * MathF.Max(body.Size.X, front ? body.Size.Y : body.Size.Z), 0.18f * body.Long, 0.42f * body.Long); for (int i = 0; i < Math.Clamp(n, 1, 4); i++)
        {
            float off = n > 1 ? (i / (n - 1f) - 0.5f) * 0.8f : 0; V q = front ? body.Side(V.Ahead, body.Mid.X + off * body.Size.X, body.Low.Y + 0.55f * body.Size.Y, 0) : Places.Top(body, off, 0), way = front ? V.Ahead : V.Up; b.On(at.By(q)); float l = front ? 0.12f * r : 0.45f * r; var shaft = b.Bar("propeller shaft", "steel", q - way * (0.1f * r), q + way * l, 0.06f * r, Metal, 10); b.On(shaft); var pose = front ? Pose.To(q + way * l, 0, Pi / 2) : Pose.To(q + way * l);
            var hub = b.Put("propeller hub", "paint", new Turned(new[] { (0.13f * r, -0.08f * r), (0.13f * r, 0.05f * r), (0f, 0.18f * r) }, 16), pose, 0xf0c020, Hold.Wheel); hub.Joint = hub.Joint with { Axis = way }; b.On(hub); for (int j = 0; j < 3; j++) { var turn = pose.Then(Pose.To(V.Zero, j * Tau / 3)); var blade = b.Put("propeller", "paint", new Slab(new[] { (0.06f * r, -0.05f * r), (0.5f * r, -0.13f * r), (0.95f * r, -0.1f * r), (r, 0f), (0.95f * r, 0.08f * r), (0.5f * r, 0.1f * r), (0.06f * r, 0.05f * r) }, 0.03f * r, 0.008f * r), turn.Then(Pose.To(V.Zero, 0, Pi / 2 + 0.3f)), c); Bench.Does(blade, Job.Flies); }
        }
    }
    void Balloons(Bench b, Body body, Places at, uint? c, int n, float size)
    {
        V q = Places.Top(body, 0, 0); b.On(at.By(q)); float r = (n == 1 ? 0.3f : 0.19f) * body.Long * MathF.Min(size, 1.6f); uint[] all = { 0xe02a20, 0xf4c414, 0x2a70d8, 0x28a848, 0xe858a0, 0xf07818 }; for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f, d = n == 1 ? 0 : 0.95f * r * MathF.Sqrt(i + 0.35f); V m = q + P(d * Cos(a), 2.7f * r - 0.28f * d + (n > 1 ? 0.5f * r * (i % 2) : 0), d * Sin(a)); var s = b.Put("balloon string", "rope", new Pipe(Pipe.Curve(3, q, V.Mix(q, m, 0.5f) + P(0.05f * r, -0.1f * r, 0), m - P(0, 1.12f * r, 0)), 0.02f * r, 5), Pose.Origin, 0xe8e4d8); b.On(s); var p = b.Put("balloon", "rubber", new Turned(new[] { (0f, -1.16f * r), (0.09f * r, -1.17f * r), (0.04f * r, -1.08f * r), (0.42f * r, -0.82f * r), (0.82f * r, -0.36f * r), (r, 0.15f * r), (0.88f * r, 0.62f * r), (0.52f * r, 0.95f * r), (0f, 1.06f * r) }, 24), Pose.To(m), c ?? all[(i + (int)(b.Thing.Seed % 6)) % 6]); p.Shape.Wall = 0.0006f; Bench.Does(p, Job.Flies); b.On(at.By(q));
        }
    }
    void Sail(Bench b, Body body, Places at, uint c, float size)
    {
        V q = Places.Top(body, 0, 0.05f); float h = 1.15f * body.Long * MathF.Min(size, 1.8f), w = 0.72f * h, r = 0.022f * h; b.On(at.By(q)); var mast = b.Bar("mast", "wood", q - P(0, 0.06f * h, 0), q + P(0, h, 0), r, 0x8a5a30, 10); b.On(mast); foreach (float y in new[] { 0.94f, 0.3f }) b.Bar("yard", "wood", q + P(-0.54f * w, y * h, 0.5f * r), q + P(0.54f * w, y * h, 0.5f * r), 0.7f * r, 0x8a5a30, 8);
        var s = b.Skin("sail", "cloth", 12, 10, (u, v) => q + P((u - 0.5f) * w * (0.92f + 0.08f * v), Between(0.92f, 0.31f, v) * h, 1.6f * r + 0.2f * h * Sin(Pi * v) * MathF.Sqrt(MathF.Max(0, Sin(Pi * u)))), 0.004f * h, c); Bench.Does(s, Job.Flies);
    }
    void Hang(Bench b, Body body, Places at, float k, uint c, bool rungs)
    {
        /* from the upper edge of a side down to the ground, so that one can seize it */ V q = body.Side(P(1, 0, 0), body.Mid.X, body.Low.Y + 0.78f * body.Size.Y, body.Mid.Z); float drop = rungs ? MathF.Max(q.Y - body.Low.Y, 1.2f * k) : q.Y - body.Low.Y; b.On(at.By(q)); if (!rungs)
        {
            float y = body.Low.Y + 0.035f * k; V a = q + P(0.12f * k, 0, 0); var line = new List<V> { q - P(0.05f * k, 0, 0), a, P(a.X + 0.05f * k, Between(q.Y, y, 0.6f), a.Z + 0.03f * k), P(a.X + 0.12f * k, y, a.Z) }; for (int i = 1; i <= 14; i++) { float t = i * 0.75f, r = (0.3f - 0.012f * i) * k; line.Add(P(a.X + 0.42f * k - r * Cos(t), y + 0.004f * k * i, a.Z + r * Sin(t))); } b.Put("ring", "steel", new Pipe(new[] { P(0, 0.07f * k, 0), P(0, 0, 0.07f * k), P(0, -0.07f * k, 0), P(0, 0, -0.07f * k) }, 0.02f * k, 8, true), Pose.To(q + P(0.03f * k, 0, 0)), Metal); var p = b.Put("rope", "rope", new Pipe(Pipe.Curve(3, line.ToArray()), 0.032f * k, 8), Pose.Origin, c); Bench.Does(p, Job.Held); return;
        }
        float x = q.X + 0.07f * k, foot = q.Y - drop; Part held = null; foreach (int z in new[] { -1, 1 }) { V a = P(x, q.Y, q.Z + z * 0.2f * k); var p = Tube(b, "ladder rope", "rope", 0.022f * k, c, false, a - P(0.12f * k, 0, 0), a, V.Mix(a, a with { Y = foot }, 0.5f) + P(0.03f * k, 0, 0), a with { Y = foot }); Bench.Does(p, Job.Held); held ??= p; } b.On(held); int n = Math.Clamp((int)(drop / (0.3f * k)), 2, 16); for (int i = 0; i < n; i++) { float y = foot + (i + 0.5f) * drop / n; var p = b.Bar("ladder rung", "wood", P(x + 0.01f * k, y, q.Z - 0.23f * k), P(x + 0.01f * k, y, q.Z + 0.23f * k), 0.026f * k, 0x9a6a38, 8); Bench.Does(p, Job.Held); } b.Thing.Use |= Use.Climb;
    }
    void Gate(Bench b, Body body, Places at, uint c)
    {
        float h = Math.Clamp(0.62f * body.Size.Y, 0.1f * body.Long, 2.05f), w = MathF.Min(0.46f * h, 0.8f * body.Size.X); V q = body.Side(V.Ahead, body.Mid.X, body.Low.Y + 0.5f * h, 0); float y0 = body.Low.Y + 0.02f * h, z = q.Z + 0.02f * h; b.On(at.By(q)); var f = b.Put("door frame", "wood", new Pipe(new[] { P(-0.55f * w, 0, 0), P(-0.55f * w, 1.03f * h, 0), P(0.55f * w, 1.03f * h, 0), P(0.55f * w, 0, 0) }, 0.05f * w, 6), Pose.To(P(q.X, y0, z)), 0xf0e8d8); b.On(f); b.Box("doorway", "paint", P(1.04f * w, h, 0.012f * h), P(q.X, y0 + 0.5f * h, z), 0, 0x14100c); var d = b.Box("door", "wood", P(w, 0.98f * h, 0.035f * h), P(q.X, y0 + 0.5f * h, z + 0.03f * h), 0.01f * h, c); Bench.Joint(d, Hold.Hinge, P(q.X - 0.5f * w, y0 + 0.5f * h, z + 0.02f * h), V.Up, 0, -1.8f); b.On(d); for (int i = 0; i < 2; i++) b.Box("door panel", "wood", P(0.66f * w, 0.36f * h, 0.012f * h), P(q.X, y0 + (0.27f + 0.45f * i) * h, z + 0.05f * h), 0.006f * h, Shade(c, 0.8f)); var k = b.Put("door handle", "brass", new Turned(Wide.Ball(0.028f * h), 14), Pose.To(P(q.X + 0.38f * w, y0 + 0.44f * h, z + 0.055f * h)), 0xd8a838); Bench.Does(k, Job.Held); b.Thing.Use |= Use.Opens | Use.Holds;
    }
    void Engine(Bench b, Body body, Places at, uint c)
    {
        float k = Math.Clamp(0.2f * body.Long, 0.02f, 1.6f); V q = body.Side(-V.Ahead, body.Mid.X, body.Low.Y + 0.42f * body.Size.Y, 0), m = q + P(0, 0, -0.42f * k); b.On(at.By(q)); var e = b.Box("engine", "iron", P(1.1f * k, 0.75f * k, 0.9f * k), m, 0.05f * k, c); e.Noise = MathF.Max(e.Noise, 0.8f); b.On(e); foreach (int x in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { V a = m + P(x * 0.2f * k, 0.36f * k + j * 0.09f * k, (i - 1) * 0.28f * k); b.Put("cylinder", "aluminium", new Turned(new[] { (0.12f * k, 0f), (0.13f * k, 0.02f * k), (0.13f * k, 0.05f * k), (0.1f * k, 0.06f * k), (0.1f * k, 0.09f * k) }, 12), Pose.To(a), Metal); } var p = Tube(b, "exhaust", "steel", 0.075f * k, 0x8a8e92, false, m + P(x * 0.5f * k, 0.1f * k, 0), m + P(x * 0.75f * k, 0.1f * k, -0.1f * k), m + P(x * 0.8f * k, 0.55f * k, -0.45f * k), m + P(x * 0.8f * k, 1.05f * k, -0.75f * k)); }
        { V o = m + P(0, 0.02f * k, -0.46f * k); b.Put("fan ring", "steel", new Turned(new[] { (0.36f * k, 0f), (0.36f * k, 0.06f * k), (0.31f * k, 0.06f * k), (0.31f * k, 0.01f * k), (0f, 0.01f * k) }, 24), Pose.To(o, 0, -Pi / 2), 0x26282c); for (int i = 0; i < 3; i++) b.Box("fan blade", "steel", P(0.58f * k, 0.09f * k, 0.03f * k), o + P(0, 0, -0.035f * k), 0.005f * k, Metal, roll: i * Pi / 3); }
    }
    void Shades(Bench b, Body body, Places at, uint c)
    {
        var parts = b.Thing.Parts; var eyes = Eyed(parts); V l, r; float s; if (eyes.Count >= 2) { V e = parts[eyes[0]].Pose.Place(parts[eyes[0]].Middle), f = parts[eyes[1]].Pose.Place(parts[eyes[1]].Middle); if (e.X > f.X) (e, f) = (f, e); s = MathF.Max(0.55f * (f.X - e.X), 1.6f * parts[eyes[0]].Half.Length); float z = MathF.Max(e.Z, f.Z) + 0.35f * s; l = P(e.X, e.Y, z); r = P(f.X, f.Y, z); b.On(parts[eyes[0]].Parent >= 0 ? parts[parts[eyes[0]].Parent] : parts[0]); }
        else { s = 0.2f * MathF.Min(body.Size.X, body.Size.Y); float y = body.Low.Y + 0.7f * body.Size.Y; V q = body.Side(V.Ahead, body.Mid.X, y, 0); l = q + P(-0.95f * s, 0, 0.12f * s); r = q + P(0.95f * s, 0, 0.12f * s); b.On(at.By(q)); }
        s *= 1.25f; foreach (V q in new[] { l, r }) for (int rim = 0; rim < 2; rim++) { float was = s; if (rim == 0) s *= 1.22f; b.Put(rim == 0 ? "sunglasses rim" : "sunglasses", "plastic", new Slab(Wide.Loop(3, (-0.85f * s, 0.5f * s), (-0.7f * s, -0.35f * s), (0f, -0.65f * s), (0.7f * s, -0.35f * s), (0.85f * s, 0.5f * s), (0f, 0.55f * s)), 0.12f * s, 0.03f * s), Pose.To(q + P(0, 0, rim * 0.07f * s)), rim == 0 ? 0xf0a818 : c); s = was; } b.Bar("sunglasses bridge", "plastic", l + P(0.6f * s, 0.32f * s, 0), r + P(-0.6f * s, 0.32f * s, 0), 0.09f * s, 0xf0a818, 8); foreach (int x in new[] { -1, 1 }) { V q = x < 0 ? l : r; b.Bar("sunglasses arm", "plastic", q + P(x * 0.8f * s, 0.36f * s, 0), q + P(x * 0.95f * s, 0.4f * s, -1.7f * s), 0.06f * s, 0xf0a818, 6); }
    }
    /// <summary>An aerial on the thing, and beside it the box with two sticks that belongs in the hand.</summary>
    void Remote(Bench b, Body body, Places at, uint c)
    {
        V q = Places.Top(body, 0.1f, -0.3f); float h = 0.5f * body.Long; b.On(at.By(q)); var a = b.Bar("aerial", "steel", q - P(0, 0.03f * h, 0), q + P(0.05f * h, h, -0.12f * h), 0.012f * h, Metal, 6); b.On(a); b.Put("aerial tip", "light", new Turned(Wide.Ball(0.045f * h), 12), Pose.To(q + P(0.05f * h, h, -0.12f * h)), 0xff3020).Glow = 0.9f;
        b.On(b.Thing.Parts[0]); float k = Math.Clamp(0.5f * body.Long, 0.05f, 0.75f); V m = P(body.High.X + 0.55f * k, body.Low.Y + 0.09f * k, body.High.Z - 0.2f * body.Size.Z); var box = b.Box("remote control", "plastic", P(0.62f * k, 0.18f * k, 0.36f * k), m, 0.05f * k, c); box.Joint = box.Joint with { Kind = Hold.Loose, Strength = 0 }; Bench.Does(box, Job.Held); b.On(box); foreach (int x in new[] { -1, 1 }) { V s = m + P(x * 0.18f * k, 0.09f * k, 0); b.Bar("remote stick", "steel", s, s + P(0, 0.12f * k, 0.02f * k), 0.018f * k, Metal, 6); b.Put("remote knob", "plastic", new Turned(Wide.Ball(0.04f * k), 12), Pose.To(s + P(0, 0.09f * k, 0.02f * k)), x < 0 ? 0xe02018u : 0x2060d8u); } b.Bar("remote aerial", "steel", m + P(0, 0.05f * k, -0.16f * k), m + P(0, 0.6f * k, -0.3f * k), 0.012f * k, Metal, 6);
    }

    /// <summary>Somebody or something on top of it, where one would sit.</summary>
    void Mount(Bench b, Body body)
    {
        var parts = b.Thing.Parts; var at = new Places(b, body); int n = parts.Count; var got = Include(b, Rider, V.Zero, 0, 1); float most = 0.75f * MathF.Max(body.Size.X, body.Size.Z), big = MathF.Max(got.Size.X, got.Size.Z), k = 1; bool person = KindOf(Recipes.Bare(Rider.Recipe, 1, 0.1f, 0.5f)) == Kind.Living;
        if (big > most || person && got.Size.Y < 0.18f * body.Size.Y) { k = big > most ? most / big : MathF.Min(3, 0.18f * body.Size.Y / got.Size.Y); parts.RemoveRange(n, parts.Count - n); got = Include(b, Rider, V.Zero, 0, k); }
        V q = at.Seat; if (Has("seat")) q += P(0, 0.24f * at.K, 0); else if (Has("saddle")) q += P(0, 0.14f * at.K, 0); Raise(parts, P(q.X - got.Mid.X, q.Y - got.Low.Y - 0.02f * got.Size.Y, q.Z - got.Mid.Z), n); int bear = parts.IndexOf(at.By(q)); if (parts.Count > n) { parts[n].Parent = bear; parts[n].Joint = parts[n].Joint with { At = q }; }
    }
    /// <summary>One, two or three in front, each with two lines to the thing.</summary>
    void Harnessed(Bench b, Body body)
    {
        var parts = b.Thing.Parts; var one = new Body(Recipes.Bare(Pull.Recipe, 1, Pull.Age, Pull.Style, Pull.Wish).Parts); int n = Math.Clamp(Pull.Count, 1, 4); float tall = body.Size.Y, k = Math.Clamp(1, 0.32f * tall / MathF.Max(1e-3f, one.Size.Y), 1.35f * MathF.Max(tall, 0.5f * body.Size.Z) / MathF.Max(1e-3f, one.Size.Y)) /* neither ants nor towers before the cart */, gap = 0.16f * body.Size.Z + 0.25f * one.Size.Z * k, wide = one.Size.X * k * 1.25f, front = body.High.Z + gap; int row = n > 2 ? 2 : n;
        for (int i = 0; i < n && parts.Count < 235; i++)
        {
            int first = parts.Count; var got = Include(b, Pull with { Wish = Pull.Wish with { On = null, Full = null, With = null, Pull = null } }, V.Zero, 0, k); int col = i % row, line = i / row; bool lone = i == n - 1 && col == 0; float x = body.Mid.X + (row == 1 || lone ? 0 : (col - 0.5f) * wide), z = front + line * (one.Size.Z * k * 1.1f); V by = P(x - got.Mid.X, body.Low.Y - got.Low.Y, z - got.Low.Z); Raise(parts, by, first); var its = new Body(parts.GetRange(first, parts.Count - first)); V from = body.Side(V.Ahead, Math.Clamp(x, body.Low.X + 0.2f * body.Size.X, body.High.X - 0.2f * body.Size.X), body.Low.Y + 0.4f * MathF.Min(body.Size.Y, 1.6f * its.Size.Y), 0); float r = 0.009f * MathF.Max(body.Long, its.Long);
            b.On(parts[0]); foreach (int e in new[] { -1, 1 }) { V to = its.Side(P(e, 0, 0), its.Mid.X, its.Low.Y + 0.55f * its.Size.Y, its.Mid.Z + 0.15f * its.Size.Z); Tube(b, "trace", "leather", r, 0x4a2a14, false, from + P(e * 0.06f * body.Size.X, 0, -0.01f * body.Long), P(to.X, V.Mix(from, to, 0.5f).Y - 1.5f * r, its.Low.Z), to); } if (Girth(its, P(its.Mid.X, its.Low.Y + 0.55f * its.Size.Y, its.Mid.Z + 0.15f * its.Size.Z), V.Ahead, 0.3f * r) is { } g) Tube(b, "harness", "leather", 1.3f * r, 0x4a2a14, true, g);
        }
    }
}
