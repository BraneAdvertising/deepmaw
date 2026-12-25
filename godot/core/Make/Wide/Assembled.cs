using System;
using System.Collections.Generic;

namespace Making;

public static partial class Wide
{
    /// <summary>A thing as lines of text (Cards/things.txt), without a line of code: each line is a part. The grammar stands at the head of that file.</summary>
    internal static void Assembled(Card c, Bench b)
    {
        uint main = Pick(b, c.Text("colour", "8a623c"), 0); b.Thing.Main = main; foreach (string u in c.Text("use").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) b.Thing.Use |= Enum.Parse<Use>(u, true);
        if (c.Has("from")) { var f = c.Fields("from"); string name = c.Text("from").Split('|')[0].Trim(); Recipes.Into(name, b); var k = f.Numbers("stretch"); new Wish(f.Number("size", 1), k.Length == 3 ? P(k[0], k[1], k[2]) : null, f.Has("stuff") ? f.Text("stuff") : null, c.Has("colour") ? main : null).Plain(b); if (!c.Has("colour")) b.Thing.Main = null; }
        var known = new Dictionary<string, List<Part>>(); foreach (string key in c.Keys)
        {
            string line = c.Text(key); int bar = line.IndexOf('|'); if (bar < 0 || key == "from") continue; var f = c.Fields(key); if (Array.IndexOf(shapes, f.First) < 0) continue; string name = key.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Trim(); string stuff = f.Text("of", "wood"); uint? colour = f.Has("colour") ? Pick(b, f.Text("colour"), main) : Array.IndexOf(dyed, stuff) < 0 ? null : main;
            var made = new List<Part>(); string mirror = f.Text("mirror"); foreach (int mx in mirror.Contains('x') ? Both : new[] { 1 }) foreach (int mz in mirror.Contains('z') ? Both : new[] { 1 })
            {
                var ring = f.Numbers("ring"); var row = f.Numbers("row"); var (shape, pose) = Shaped(f, mx, mz, b); if (f.Has("wall")) shape.Wall = f.Number("wall", 0); int n = ring.Length > 0 ? (int)ring[0] : row.Length > 0 ? (int)row[0] : 1; for (int i = 0; i < n; i++)
                {
                    var to = ring.Length > 0 ? Pose.To(V.Zero, (i * (ring.Length > 1 ? ring[1] : 360f / n)) * Pi / 180) : row.Length > 0 ? Pose.To(P(row[1], row[2], row[3]) * i) : Pose.Origin; var at = to.Then(pose); if (b.Thing.Parts.Count > 0) b.On(Bearer(f.Has("on") && known.TryGetValue(f.Text("on"), out var some) ? some : b.Thing.Parts, shape, at)); var p = b.Put(name, stuff, shape, at, colour is { } q && f.Has("vary") ? Wish.Shade(q, 1 + f.Number("vary", 0) * (b.Dice.Next() - 0.5f) * 2) : colour, f.Has("loose") ? Hold.Loose : f.Has("wheel") ? Hold.Wheel : Hold.Fast); if (p.Stuff.Name == "water") p.Joint = p.Joint with { Strength = MathF.Max(500, p.Joint.Strength) }; made.Add(p);
                    if (f.Has("hinge")) { var h = f.Numbers("hinge"); Bench.Joint(p, Hold.Hinge, P(h[0] * mx, h[1], h[2] * mz), MathF.Abs(h[3]) > 0 ? V.Up : V.Right, 0, h[4] * Pi / 180); } p.Glow = f.Number("glow", 0); p.Clear = f.Has("clear"); p.Noise = f.Number("noise", 0); p.Springs = f.Number("springs", 0); p.Grips = f.Number("grips", 0); p.Slips = f.Number("slips", 0); p.Volt = f.Number("current", 0);
                    if (f.Has("wheel")) b.Thing.Use |= Use.Rolls;
                }
            } known[key] = made;
        }
    }
    /// <summary>The part that is nearest to a new one, box to box: that one holds it, so that nobody has to write it down.</summary>
    static Part Bearer(List<Part> among, Shape shape, Pose at)
    {
        var (half, mid) = shape.Bounds; Part best = among[0]; float least = 1e9f; foreach (var q in among)
        {
            if (q.Stuff.Name == "water" && among.Count > 1) continue;   /* water holds nothing */
            var (h, m) = q.Shape.Bounds; float d = 1e9f; for (int i = 0; i < 27; i++) { V w = q.Pose.Own(at.Place(mid + new V((i % 3 - 1) * half.X, (i / 3 % 3 - 1) * half.Y, (i / 9 - 1) * half.Z))) - m; w = new(MathF.Max(0, MathF.Abs(w.X) - h.X), MathF.Max(0, MathF.Abs(w.Y) - h.Y), MathF.Max(0, MathF.Abs(w.Z) - h.Z)); d = MathF.Min(d, w.Length); }
            V to = at.Own(q.Pose.Place(m)) - mid; d = MathF.Min(d, new V(MathF.Max(0, MathF.Abs(to.X) - half.X), MathF.Max(0, MathF.Abs(to.Y) - half.Y), MathF.Max(0, MathF.Abs(to.Z) - half.Z)).Length); d += 0.01f * to.Length; if (d < least) { least = d; best = q; }
        } return best;
    }
    /// <summary>Stuffs that take the colour of the card when the line names none; steel, glass, rubber and stone keep their own.</summary>
    static readonly string[] dyed = { "wood", "plank", "cloth", "paint", "plastic", "bread", "card", "paper", "leather" };
    /// <summary>What a line of an assembled card may say; a word that is not here is a slip of the pen (the test looks).</summary>
    internal static readonly string[] Said = "of colour vary mirror ring row on wall loose wheel hinge glow clear noise springs grips slips current at yaw tip roll soft sides r line size bevel taper profile squash high from to end closed flat wide thick lies side wave sag bones melt fine".Split(' ');
/// <summary>Reads every assembled card for words the builder does not know; without this a slip would leave a part out silently.</summary>
    static void Proofread() { foreach (var c in Cards.All) if (c.Builder == "assembled") foreach (string key in c.Keys) { string line = c.Text(key); if (!line.Contains('|') || key == "from") continue; var f = c.Fields(key); if (Array.IndexOf(shapes, f.First) < 0) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: there is no shape {f.First}"); if (f.Has("on") && !c.Has(f.Text("on"))) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: there is no part {f.Text("on")}"); bool first = true; foreach (string q in line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) { string w = q.Split(' ')[0]; if (!first && Array.IndexOf(Said, w) < 0) Cards.Faults.Add($"{c.Topic} {c.Line}: {c.Name}, {key}: unknown word {w}"); first = false; } } }
    static readonly string[] shapes = { "box", "turn", "bar", "pipe", "slab", "ball", "soft", "wheel", "sheet" };
    /// <summary>"b8241c/1f5fa8": one of these by chance; "main": the colour of the card, "main*0.8" a shade of it.</summary>
    static uint Pick(Bench b, string s, uint main) { var l = s.Split('/'); string q = l[l.Length == 1 ? 0 : b.Dice.Of(l.Length)].Trim(); if (q.StartsWith("main")) return q.Length > 5 ? Wish.Shade(main, Card.Number(q[5..])) : main; return uint.Parse(q, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture); }
    static (Shape, Pose) Shaped(Fields f, int mx, int mz, Bench b)
    {
        V At(float[] n, int i) => n.Length < i + 3 ? V.Zero : P(n[i] * mx, n[i + 1], n[i + 2] * mz); V at = At(f.Numbers("at"), 0); float D(string k) => f.Number(k, 0) * Pi / 180; bool turned = mx < 0 != mz < 0; var pose = Pose.To(at, turned ? -D("yaw") : D("yaw"), mz < 0 ? -D("tip") : D("tip"), mx < 0 ? -D("roll") : D("roll")); int soft = (int)f.Number("soft", 1), sides = (int)f.Number("sides", 20); float r = f.Number("r", 0.02f);
        V[] Line(bool open) { var n = f.Numbers("line"); var l = new V[n.Length / 3]; for (int i = 0; i < l.Length; i++) l[i] = At(n, i * 3); return soft > 1 && open ? Pipe.Curve(soft, l) : l; }
        switch (f.First)
        {   /* a box and whatever is turned stand on "at", not round it */
            case "box": { var s = f.Numbers("size"); return (new Box(P(s[0], s[1], s[2]), f.Number("bevel", 0.06f * MathF.Min(s[0], MathF.Min(s[1], s[2]))), f.Number("taper", 0), f.Number("taper", 0)), pose.Then(Pose.To(P(0, s[1] / 2, 0)))); }
            case "turn": { var n = f.Numbers("profile"); var l = new (float, float)[n.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = (n[2 * i], n[2 * i + 1]); return (new Turned(soft > 1 ? Soft(soft, l) : l, sides, true, f.Number("squash", 1)), pose); }
            case "ball": { float h = f.Number("high", 1); return (new Turned(Ball(r, Math.Max(6, sides * 7 / 10), h), sides, true, f.Number("squash", 1)), pose.Then(Pose.To(P(0, -r * h, 0)))); }
            case "bar": { V a = At(f.Numbers("from"), 0), e = At(f.Numbers("to"), 0); V half = V.Up * ((e - a).Length / 2); return (new Pipe(new[] { -half, half }, r, (int)f.Number("sides", 10), end: f.Number("end", -1)), Pose.Along(a, e)); /* lies along its own axis, so that its box is tight */ }
            case "pipe": return (new Pipe(Line(!f.Has("closed")), r, (int)f.Number("sides", 10), f.Has("closed"), f.Number("flat", 1), f.Number("end", -1)), Pose.Origin);
            case "wheel": { float w = f.Number("wide", 0.4f * r) / 2; return (new Turned(new[] { (0f, -0.7f * w), (0.6f * r, -0.8f * w), (0.92f * r, -w), (r, -0.5f * w), (r, 0.5f * w), (0.92f * r, w), (0.6f * r, 0.8f * w), (0f, 0.7f * w) }, sides), pose.Then(Pose.To(V.Zero, 0, 0, Pi / 2))); }
            case "slab": { var n = f.Numbers("line"); var l = new (float X, float Y)[n.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = (n[2 * i] * mx, n[2 * i + 1]); if (mx < 0) Array.Reverse(l); float t = f.Number("thick", 0.02f); return (new Slab(soft > 1 ? Loop(soft, l) : l, t, f.Number("bevel", 0.15f * t)), f.Has("lies") ? pose.Then(Pose.To(P(0, t / 2, 0), 0, -Pi / 2)) : f.Has("side") ? pose.Then(Pose.To(V.Zero, -Pi / 2)) : pose); }
            case "sheet": { var n = f.Numbers("size"); var w = f.Numbers("wave"); float a = w.Length > 0 ? w[0] : 0, k = w.Length > 1 ? w[1] : 1, sag = f.Number("sag", 0); return (new Shell(Shell.Grid(24, 10, (u, v) => { float x = (0.5f - u) * n[0]; return P(x, -v * n[1] - sag * 4 * u * (1 - u) * (f.Has("lies") ? 1 : v), a * Sin(u * k * Tau) * (0.4f + 0.6f * v)); }), f.Number("wall", 0.004f)), f.Has("lies") ? pose.Then(Pose.To(P(0, 0, -n[1] / 2), 0, -Pi / 2)) : pose); }
            default: { var n = f.Numbers("bones"); var l = new List<Blob.Bone>(); for (int i = 0; i + 7 < n.Length; i += 8) l.Add(new(At(n, i), At(n, i + 3), n[i + 6], n[i + 7], 0, One, f.Number("melt", 0.5f))); return (new Blob(l, (int)f.Number("fine", 40)), pose); }
        }
    }
}
