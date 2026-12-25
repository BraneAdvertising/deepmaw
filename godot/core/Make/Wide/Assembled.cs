using System;
using System.Collections.Generic;

namespace Making;

public static partial class Wide
{
    /// <summary>A thing as lines of text (Cards/things.txt), without a line of code: each line is a part. The grammar stands at the head of that file.</summary>
    internal static void Assembled(Card c, Bench b)
    {
        uint main = Pick(b, c.Text("colour", "8a623c"), 0); b.Thing.Main = main; b.Thing.Use |= Uses(c);
        if (c.Has("from")) { var f = c.Fields("from"); string name = c.Text("from").Split('|')[0].Trim(); Recipes.Into(name, b); var k = f.Numbers("stretch"); new Wish(f.Number("size", 1), k.Length == 3 ? P(k[0], k[1], k[2]) : null, f.Has("stuff") ? f.Text("stuff") : null, c.Has("colour") ? main : null).Plain(b); if (!c.Has("colour")) b.Thing.Main = null; }
        if (c.Has("start"))
        {
            var f = c.Fields("start"); Makers[f.First](f, b, c.Has("colour") ? main : null); if (c.Has("colour")) b.Thing.Main = main; else main = b.Thing.Main ?? main; b.Thing.Use |= Uses(c);
        }
        var known = new Dictionary<string, List<Part>>(); var asked = new Dictionary<Part, string>(); int old = c.Has("from") ? b.Thing.Parts.Count : 1; foreach (string key in c.Keys)
        {
            string line = c.Text(key); int bar = line.IndexOf('|'); if (bar < 0 || key is "from" or "start") continue; var f = c.Fields(key); if (Array.IndexOf(shapes, f.First) < 0) continue; string name = key.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Trim(); string stuff = f.Text("of", "wood"); uint? colour = f.Has("colour") ? Pick(b, f.Text("colour"), main) : Array.IndexOf(dyed, stuff) < 0 ? null : main;
            var made = new List<Part>(); string mirror = f.Text("mirror"); foreach (int mx in mirror.Contains('x') ? Both : new[] { 1 }) foreach (int mz in mirror.Contains('z') ? Both : new[] { 1 })
            {
                var ring = f.Numbers("ring"); var row = f.Numbers("row"); var (shape, pose) = Shaped(f, mx, mz, b); if (f.Has("wall")) shape.Wall = f.Number("wall", 0); int n = ring.Length > 0 ? (int)ring[0] : row.Length > 0 ? (int)row[0] : 1; for (int i = 0; i < n; i++)
                {
                    var to = ring.Length > 0 ? Pose.To(V.Zero, (i * (ring.Length > 1 ? ring[1] : 360f / n)) * Pi / 180) : row.Length > 0 ? Pose.To(P(row[1], row[2], row[3]) * i) : Pose.Origin; var at = to.Then(pose); var p = b.Put(name, stuff, shape, at, colour is { } q && f.Has("vary") ? Wish.Shade(q, 1 + f.Number("vary", 0) * (b.Dice.Next() - 0.5f) * 2) : colour, f.Has("loose") ? Hold.Loose : f.Has("wheel") ? Hold.Wheel : Hold.Fast); if (f.Has("on")) asked[p] = f.Text("on"); made.Add(p);
                    if (f.Has("hinge")) { var h = f.Numbers("hinge"); Bench.Joint(p, Hold.Hinge, P(h[0] * mx, h[1], h[2] * mz), MathF.Abs(h[3]) > 0 ? V.Up : V.Right, 0, h[4] * Pi / 180); } p.Glow = f.Number("glow", 0); p.Clear = f.Has("clear"); p.Noise = f.Number("noise", 0); p.Springs = f.Number("springs", 0); p.Grips = f.Number("grips", 0); p.Slips = f.Number("slips", 0); p.Volt = f.Number("current", 0);
                    if (f.Has("wheel")) b.Thing.Use |= Use.Rolls;
                }
            } known[key] = made;
        }
        Bear(b, old, asked, known);
    }
    /// <summary>Who holds whom, when all parts are there: from the first one on, always the part that is nearest to what hangs already, box to box; so nobody has to write it down, and the order of the lines does not matter. "on" on a card names the holder.</summary>
    static void Bear(Bench b, int old, Dictionary<Part, string> asked, Dictionary<string, List<Part>> known)
    {
        var all = b.Thing.Parts; int n = all.Count; if (n < 2) return; var cost = new float[n]; var by = new int[n]; var order = new List<int>(n); var there = new bool[n]; Array.Fill(cost, 1e9f); int next = 0; var only = new HashSet<Part>[n]; var far = new float[n * n];
        for (int i = 0; i < n; i++) if (asked.TryGetValue(all[i], out string who)) { only[i] = new(known.TryGetValue(who, out var l) ? l : all.FindAll(q => q.Name == who)); only[i].Remove(all[i]); } else if (i > 0 && i < old) only[i] = new() { all[all[i].Parent] };
        while (next >= 0)
        {
            there[next] = true; order.Add(next); var h = all[next]; float dear = h.Stuff.Name == "water" ? 1e4f : h.Joint.Kind == Hold.Loose && next > 0 ? 1e3f : h.Joint.Kind == Hold.Wheel ? 0.05f : 0;   /* water and what only lies there hold nothing, unless there is no other */
            for (int j = 0; j < n; j++) if (j != next) { float d = Gap(h, all[j]) + dear + (only[j] is { Count: > 0 } o && !o.Contains(h) ? 1e5f : 0); far[next * n + j] = d; if (!there[j] && d < cost[j]) { cost[j] = d; by[j] = next; } }
            next = -1; for (int j = 0; j < n; j++) if (!there[j] && (next < 0 || cost[j] < cost[next])) next = j;
        }
        /* a second look: what was hung early may have a nearer holder that came later; never one of those that hang on it */
        bool Hangs(int i, int on) { for (int k = i; k != 0; k = by[k]) if (k == on) return true; return false; } bool moved = false; foreach (int j in order) if (j != 0) { int best = by[j]; for (int i = 0; i < n; i++) if (i != j && far[i * n + j] < far[best * n + j] - 1e-4f && !Hangs(i, j)) best = i; moved |= best != by[j]; by[j] = best; }
        if (moved) { var done = new bool[n]; var again = new List<int>(n) { order[0] }; done[order[0]] = true; void Down(int i) { if (done[i]) return; Down(by[i]); done[i] = true; again.Add(i); } foreach (int i in order) Down(i); order = again; }
        var place = new int[n]; var sorted = new List<Part>(n); foreach (int i in order) { place[i] = sorted.Count; sorted.Add(all[i]); } var was = new Part[n]; for (int i = 0; i < n; i++) was[i] = all[i].Parent >= 0 ? all[all[i].Parent] : null;
        all.Clear(); all.AddRange(sorted); foreach (int i in order) { var p = sorted[place[i]]; if (i == 0) { p.Parent = -1; continue; } p.Parent = place[by[i]]; if (was[i] == null || all[p.Parent] != was[i]) b.Hang(p, p.Joint.Kind); if (p.Stuff.Name == "water") p.Joint = p.Joint with { Strength = MathF.Max(500, p.Joint.Strength) }; }
    }
    /// <summary>How far two parts are from one another, by the boxes round them: the nearest point of one, of the other, to and fro, which comes to rest for boxes. A hundredth of the way between their middles decides among those that touch.</summary>
    static float Gap(Part a, Part b)
    {
        static V In(Part p, V w) { V o = p.Pose.Own(w) - p.Middle; return p.Pose.Place(p.Middle + new V(Math.Clamp(o.X, -p.Half.X, p.Half.X), Math.Clamp(o.Y, -p.Half.Y, p.Half.Y), Math.Clamp(o.Z, -p.Half.Z, p.Half.Z))); }
        V ma = a.Pose.Place(a.Middle), mb = b.Pose.Place(b.Middle), x = In(a, mb), y = In(b, x); for (int k = 0; k < 12; k++) { V z = In(a, y); if ((z - x).Length < 1e-5f) break; x = z; y = In(b, x); } return (x - y).Length + 0.01f * (ma - mb).Length;
    }
    /// <summary>Stuffs that take the colour of the card when the line names none; steel, glass, rubber and stone keep their own.</summary>
    static readonly string[] dyed = { "wood", "plank", "cloth", "paint", "plastic", "bread", "card", "paper", "leather" };
    /// <summary>What a line of an assembled card may say; a word that is not here is a slip of the pen (the test looks).</summary>
    internal static readonly string[] Said = "of colour vary mirror ring row on wall loose wheel hinge glow clear noise springs grips slips current at yaw tip roll soft sides r line size bevel taper profile hollow open squash high from to end closed flat wide thick lies side wave sag bones melt fine".Split(' ');
/// <summary>Reads every assembled card for words the builder does not know; without this a slip would leave a part out silently.</summary>
    static void Proofread() { foreach (var c in Cards.All) if (c.Builder == "assembled") foreach (string key in c.Keys) { string line = c.Text(key); if (key == "start" && !Makers.ContainsKey(c.Fields(key).First)) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}: there is no maker {c.Fields(key).First}"); if (!line.Contains('|') || key is "from" or "start") continue; var f = c.Fields(key); if (Array.IndexOf(shapes, f.First) < 0) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: there is no shape {f.First}"); if (f.Has("on") && !c.Has(f.Text("on")) && !c.Has("start") && !c.Has("from")) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: there is no part {f.Text("on")}"); if (f.Has("of") && Stuffs.Of(f.Text("of")).Name != f.Text("of")) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: there is no stuff {f.Text("of")}"); bool first = true; foreach (string q in line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) { string w = q.Split(' ')[0]; if (!first && Array.IndexOf(Said, w) < 0) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: unknown word {w}"); first = false; } } }
    static Use Uses(Card c) { Use o = 0; foreach (string u in c.Text("use").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) o |= Enum.Parse<Use>(u, true); return o; }
    /// <summary>What a card may start with: a whole seat, table, cupboard, bed, bottle or car by its measures; its other lines are put to it.</summary>
    static readonly Dictionary<string, Action<Fields, Bench, uint?>> Makers = new()
    {
        ["seat"] = (f, b, c) => Sitting(b, new(f.Number("wide", 0.43f), f.Number("deep", 0.42f), f.Number("high", 0.46f), f.Number("back", 0), f.Number("arms", 0), f.Number("pad", 0), (int)f.Number("places", 1), c)),
        ["table"] = (f, b, c) => Board(b, f.Number("wide", 1.6f), f.Number("deep", f.Number("wide", 0.85f)), f.Number("high", 0.75f), f.Has("round"), f.Number("thick", 0.032f), c),
        ["cupboard"] = (f, b, c) => Case(b, f.Number("wide", 0.95f), f.Number("high", 1.1f), f.Number("deep", 0.45f), (int)f.Number("doors", 0), (int)f.Number("drawers", 0), (int)f.Number("boards", 0), c, f.Number("foot", 0.07f)),
        ["bed"] = (f, b, c) => Sleeping(b, f.Number("wide", 0.95f), f.Number("long", 2.02f), c),
        ["bottle"] = (f, b, c) => Bottle(b, f.Text("of", "glass"), f.Number("r", 0.036f), f.Number("high", 0.27f), f.Number("shoulder", 0.55f), f.Number("neck", 0.013f), c ?? 0x3f7a55, f.Colour("cork", 0xc8302a), f.Colour("label", 0)),
        ["car"] = (f, b, c) =>
        {   /* the measures of a saloon, where the card says nothing else */
            var a = f.Numbers("screen"); var e = f.Numbers("rear"); var w = f.Numbers("axles"); var q = Saloon; Whole(b, q with { L = f.Number("long", q.L), W = f.Number("wide", q.W), Belt = f.Number("belt", q.Belt), Roof = f.Number("high", q.Roof), Wheel = f.Number("wheels", q.Wheel), Front = w.Length > 1 ? w[0] : q.Front, Back = w.Length > 1 ? w[1] : q.Back, Nose = f.Number("nose", q.Nose), Tail = f.Number("tail", q.Tail), Screen0 = a.Length > 1 ? a[0] : q.Screen0, Screen1 = a.Length > 1 ? a[1] : q.Screen1, Rear1 = e.Length > 1 ? e[1] : q.Rear1, Rear0 = e.Length > 1 ? e[0] : q.Rear0, Floor = f.Number("floor", q.Floor) }, c ?? Lack(b), (int)f.Number("posts", 1), f.Has("doors") ? f.Numbers("doors") : new[] { 0.72f, -0.22f, -1.02f }, f.Has("round"));
        },
    };
    static readonly string[] shapes = { "box", "turn", "bar", "pipe", "slab", "ball", "soft", "wheel", "sheet" };
    /// <summary>"b8241c/1f5fa8": one of these by chance; "main": the colour of the card, "main*0.8" a shade of it.</summary>
    static uint Pick(Bench b, string s, uint main) { var l = s.Split('/'); string q = l[l.Length == 1 ? 0 : b.Dice.Of(l.Length)].Trim(); if (q.StartsWith("main")) return q.Length > 5 ? Wish.Shade(main, Card.Number(q[5..])) : main; return uint.Parse(q, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture); }
    /// <summary>A vessel from its outside: the same line back within, so thick; open: a hole below as well, like a funnel.</summary>
    static (float, float)[] Inside((float X, float Y)[] l, float t, bool open)
    {
        int n = l.Length; var o = new List<(float, float)>(); foreach (var q in l) o.Add(q); for (int i = n - 1; i >= 0; i--) { float y = i == n - 1 || open && i == 0 ? l[i].Y : MathF.Max(l[i].Y, l[0].Y + (open ? 0 : t)), r = MathF.Max(0, l[i].X - t); o.Add((r, y)); } o.Add(open ? l[0] : (0, l[0].Y + t)); return o.ToArray();
    }
    static float Narrow((float X, float Y)[] l) { float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var (x, y) in l) { x0 = MathF.Min(x0, x); x1 = MathF.Max(x1, x); y0 = MathF.Min(y0, y); y1 = MathF.Max(y1, y); } return MathF.Min(x1 - x0, y1 - y0); }
    static (Shape, Pose) Shaped(Fields f, int mx, int mz, Bench b)
    {
        V At(float[] n, int i) => n.Length < i + 3 ? V.Zero : P(n[i] * mx, n[i + 1], n[i + 2] * mz); V at = At(f.Numbers("at"), 0); float D(string k) => f.Number(k, 0) * Pi / 180; bool turned = mx < 0 != mz < 0; var pose = Pose.To(at, turned ? -D("yaw") : D("yaw"), mz < 0 ? -D("tip") : D("tip"), mx < 0 ? -D("roll") : D("roll")); int soft = (int)f.Number("soft", 1), sides = (int)f.Number("sides", 20); float r = f.Number("r", 0.02f);
        V[] Line(bool open) { var n = f.Numbers("line"); var l = new V[n.Length / 3]; for (int i = 0; i < l.Length; i++) l[i] = At(n, i * 3); return soft > 1 && open ? Pipe.Curve(soft, l) : l; }
        switch (f.First)
        {   /* a box and whatever is turned stand on "at", not round it */
            case "box": { var s = f.Numbers("size"); return (new Box(P(s[0], s[1], s[2]), f.Number("bevel", 0.06f * MathF.Min(s[0], MathF.Min(s[1], s[2]))), f.Number("taper", 0), f.Number("taper", 0)), pose.Then(Pose.To(P(0, s[1] / 2, 0)))); }
            case "turn": { var n = f.Numbers("profile"); var l = new (float, float)[n.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = (n[2 * i], n[2 * i + 1]); if (soft > 1) l = Soft(soft, l); if (f.Has("hollow")) l = Inside(l, f.Number("hollow", 0.004f), f.Has("open")); return (new Turned(l, sides, true, f.Number("squash", 1)), pose); }
            case "ball": { float h = f.Number("high", 1); return (new Turned(Ball(r, Math.Max(6, sides * 7 / 10), h), sides, true, f.Number("squash", 1)), pose.Then(Pose.To(P(0, -r * h, 0)))); }
            case "bar": { V a = At(f.Numbers("from"), 0), e = At(f.Numbers("to"), 0); V half = V.Up * ((e - a).Length / 2); return (new Pipe(new[] { -half, half }, r, (int)f.Number("sides", 10), end: f.Number("end", -1)), Pose.Along(a, e)); /* lies along its own axis, so that its box is tight */ }
            case "pipe": return (new Pipe(Line(!f.Has("closed")), r, (int)f.Number("sides", 10), f.Has("closed"), f.Number("flat", 1), f.Number("end", -1)), Pose.Origin);
            case "wheel": { float w = f.Number("wide", 0.4f * r) / 2; return (new Turned(new[] { (0f, -0.7f * w), (0.6f * r, -0.8f * w), (0.92f * r, -w), (r, -0.5f * w), (r, 0.5f * w), (0.92f * r, w), (0.6f * r, 0.8f * w), (0f, 0.7f * w) }, sides), pose.Then(Pose.To(V.Zero, 0, 0, Pi / 2))); }
            case "slab": { var n = f.Numbers("line"); var l = new (float X, float Y)[n.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = (n[2 * i] * mx, n[2 * i + 1]); if (mx < 0) Array.Reverse(l); float t = f.Number("thick", 0.02f); return (new Slab(soft > 1 ? Loop(soft, l) : l, t, f.Number("bevel", MathF.Min(0.15f * t, 0.05f * Narrow(l)))), f.Has("lies") ? pose.Then(Pose.To(P(0, t / 2, 0), 0, -Pi / 2)) : f.Has("side") ? pose.Then(Pose.To(V.Zero, -Pi / 2)) : pose); }
            case "sheet": { var n = f.Numbers("size"); var w = f.Numbers("wave"); float a = w.Length > 0 ? w[0] : 0, k = w.Length > 1 ? w[1] : 1, sag = f.Number("sag", 0); return (new Shell(Shell.Grid(24, 10, (u, v) => { float x = (0.5f - u) * n[0]; return P(x, -v * n[1] - sag * 4 * u * (1 - u) * (f.Has("lies") ? 1 : v), a * Sin(u * k * Tau) * (0.4f + 0.6f * v)); }), f.Number("wall", 0.004f)), f.Has("lies") ? pose.Then(Pose.To(P(0, 0, -n[1] / 2), 0, -Pi / 2)) : pose); }
            default: { var n = f.Numbers("bones"); var l = new List<Blob.Bone>(); for (int i = 0; i + 7 < n.Length; i += 8) l.Add(new(At(n, i), At(n, i + 3), n[i + 6], n[i + 7], 0, One, f.Number("melt", 0.5f))); return (new Blob(l, (int)f.Number("fine", 40)), pose); }
        }
    }
}
