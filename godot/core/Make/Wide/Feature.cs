using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What is said about one part of the thing: "a pink mane", "two heads", "long legs", "a red roof". Part: the word as Features.Named has it.</summary>
public sealed record Feature(string Part, int Count = 0, uint? Colour = null, float Size = 1, float Long = 1, string Stuff = null)
{
    public override string ToString() { string s = (Size >= 1.8f ? "huge " : Size > 1.2f ? "big " : Size < 0.8f ? "tiny " : "") + (Long > 1.2f ? "long " : Long < 0.8f ? "short " : "") + (Colour is { } c ? Words.ColourName(c) + " " : "") + (Stuff != null ? Stuff + " " : ""); return Count > 1 ? $"{Count} {s}{Part}{(Part.EndsWith('s') || Part is "teeth" or "feet" ? "" : "s")}" : s + Part; }
}

static class Features
{
    /// <summary>The part a word means, and what its pieces are called in the recipes. Things and living things go by the same names.</summary>
    static readonly Dictionary<string, (string Part, string[] Names)> named = Make(("mane", "mane,manes", "mane,forelock"), ("hair", "hair,hairs,hairdo,fringe,ponytail,curls,wig", "hair,mane,forelock"), ("tail", "tail,tails", "tail"), ("nose", "nose,noses,snout", "nose"), ("ears", "ear,ears", "ear"), ("eyes", "eye,eyes", "eye"), ("legs", "leg,legs", "leg,thigh,shin,shank"), ("feet", "foot,feet,paw,paws,hoof,hooves,shoes,shoe,boots,boot,wellies,trainers,socks,slippers", "foot,feet,hoof,shoe,toe"), ("arms", "arm,arms,tentacle,tentacles", "arm,claw"), ("head", "head,heads", "head"), ("neck", "neck", "neck"), ("wings", "wing,wings", "wing"), ("teeth", "tooth,teeth,fang,fangs,tusk,tusks", "tooth,fang,tusk"), ("beak", "beak", "beak"), ("belly", "belly,tummy", "belly"), ("beard", "beard,beards,goatee", "beard"), ("body", "body", "body"), ("wheels", "wheel,wheels,tyres,tires", "wheel,tyre"), ("windows", "window,windows", "window,pane"), ("door", "door,doors", "door"), ("roof", "roof", "roof,row,ridge"), ("walls", "wall,walls", "wall"), ("chimney", "chimney,chimneys", "chimney"), ("lights", "headlight,headlights", "light"), ("seat", "cushion,cushions", "seat,cushion"), ("leaves", "leaf,leaves", "leaves"));
    static Dictionary<string, (string, string[])> Make(params (string Part, string Words, string Names)[] l) { var o = new Dictionary<string, (string, string[])>(); foreach (var (p, w, n) in l) foreach (string q in w.Split(',')) o[q] = (p, n.Split(',')); return o; }
    internal static bool Is(string word) => named.ContainsKey(word);
    internal static string[] Names(string part) { foreach (var (p, n) in named.Values) if (p == part) return n; return Array.Empty<string>(); }
    /// <summary>"Two big red ears". Null: this says something else, or nothing that differs from what it has anyway.</summary>
    internal static Feature Read(List<string> w, Func<string, uint?> colour, Func<string, string> stuff, out string odd)
    {
        odd = null; if (w.Count == 0 || !named.TryGetValue(w[^1], out var to)) return null; int n = 0; uint? c = null; float size = 1, tall = 1; string of = null; for (int i = 0; i < w.Count - 1; i++)
        {
            string q = w[i]; if (q is "a" or "an" or "the" or "its" or "his" or "her" or "really" or "very" or "own" or "some" or "and" or "of" or "pair" or "bright" or "nice" or "pretty" or "extra" or "lots" or "single" or "just" or "only") continue; if (Words.Number(q) is { } k) n = int.TryParse(q, out int more) ? more : k; else if (colour(q) is { } cc) c = cc;
            else if (q is "big" or "large" or "fat" or "floppy" or "bushy" or "thick") size *= 1.5f; else if (q is "huge" or "giant" or "enormous" or "massive") size *= 2; else if (q is "small" or "little" or "tiny" or "thin") size *= 0.6f; else if (q is "long") tall *= 1.7f; else if (q is "short") tall *= 0.6f; else if (to.Part == "eyes" && q is "laser" or "lasers" or "glowing" or "evil" or "fiery" or "burning" or "shining") c = 0xf01808; else if (stuff(q) is { } m) of = m; else if (Words.Plainly(q) || q is "sharp" or "round" or "fluffy" or "curly" or "wooden") { } else if (i == w.Count - 2 && !Words.Adjective(q) && Joined.Tint(q) is { } like) { c = like; if (to.Part == "nose") { size *= 1.4f; tall *= 1.5f; } } else { odd = q; return null; }
        }
        if (w[^1] is "boots" or "boot" or "shoes" or "shoe" or "wellies" or "trainers") { c ??= 0x5a2c14; size *= 1.3f; } else if (w[^1] is "socks" or "slippers") { c ??= 0xd82c2c; size *= 1.15f; }
        return new(to.Part, n, c, size, tall, of);
    }
}

public sealed partial record Wish
{
    public IReadOnlyList<Feature> Features { get; init; }
    internal float Of(string part, bool tall = false) { float k = 1; if (Features != null) foreach (var f in Features) if (f.Part == part) k *= tall ? f.Size * f.Long : f.Size; return k; }
    /// <summary>Can it be shown? One head more on a horse with bones can; a hundred legs cannot. The player is told what cannot (Words).</summary>
    internal static bool Shows(string recipe, Feature f) => !(f.Part is "legs" or "arms" or "feet" or "head" or "neck" or "body" && (recipe is "person" or "monster" or "ghost" or "mermaid" || Cards.Find(recipe)?.Text("is a") == "person")) && Many(recipe, f); internal static bool Pairs(string recipe) => Life.Animals.Knows(recipe) && Cards.Find(recipe) is { } card && card.Has("fore") && card.Has("hind"); static bool Many(string recipe, Feature f) => f.Count <= 1 || f.Part is "legs" or "feet" && f.Count > 4 && f.Count <= Limits.Parts && f.Count % 2 == 0 && Pairs(recipe) || f.Part is "head" && f.Count <= 5 && !(recipe is "dragon" or "monster" or "person" or "ghost" or "mermaid" || Cards.Find(recipe)?.Text("is a") == "person") || f.Count == 2 && f.Part is "ears" or "eyes" or "wings" or "legs" or "feet" && f.Count == 2 || f.Count == 4 && f.Part is "legs" or "feet" or "wheels" && f.Count == 4 || f.Part == "arms" && f.Count <= 8 || f.Part == "tail" && f.Count <= 5;

    void Trait(Bench b, bool lives)
    {
        var parts = b.Thing.Parts; int all = parts.Count; foreach (var f in Features)
        {
            var names = Making.Features.Names(f.Part); var mine = new List<int>(); for (int i = 0; i < all; i++) { string n = parts[i].Name; foreach (string q in names) if (n == q || n.StartsWith(q + " ") || n.EndsWith(" " + q) || n.Contains(" " + q + " ")) { mine.Add(i); break; } } if (f.Part == "eyes") mine.RemoveAll(i => parts[i].Name.Contains("rim") || parts[i].Name.Contains("lid")); if (f.Part == "legs") mine.RemoveAll(i => parts[i].Name.Contains("foot") || parts[i].Name.Contains("hoof")); if (f.Part == "arms") mine.RemoveAll(i => parts[i].Name.Contains("wing"));
            if (mine.Count == 0) { Missing(b, f); continue; }
            uint? c = f.Colour ?? (f.Stuff != null ? Stuffs.Of(f.Stuff).Colour : null); if (c is { } k)
            {   /* a skin that other parts share is copied for these alone */
                var copies = new Dictionary<Life.Flesh, Life.Flesh>(); foreach (int i in mine) { var p = parts[i]; p.Colour = b.Worn(k, p.Stuff); if (f.Stuff != null) p.Stuff = Stuffs.Of(f.Stuff); if (p.Shape is Life.Flesh.Cut cut && cut.Of.Coat is { } coat) { if (!copies.TryGetValue(cut.Of, out var own)) copies[cut.Of] = own = cut.Of.Twin(coat with { Back = k, Second = Shade(k, 0.75f), Belly = Mix(k, 0xffffff, 0.2f), Ends = k }); p.Shape = cut.Dyed(own); } else if (Inner(p.Shape) is Blob q) q.Plain = true; }
            }
            float s = f.Size * f.Long; bool drawn = lives && f.Part is "legs" or "tail" or "neck" or "head" or "feet" or "wings"; if (s != 1 && !drawn) foreach (int i in mine) { var p = parts[i]; V at = p.Parent >= 0 ? p.Pose.Place(p.Middle) : p.Pose.At; var way = f.Long != 1 && f.Size == 1 ? p.Half.X > p.Half.Y && p.Half.X > p.Half.Z ? new V(s, 1, 1) : p.Half.Y > p.Half.Z ? new V(1, s, 1) : new V(1, 1, s) : new V(s, s, s); p.Shape = new Stretched(p.Shape, way, Pose.Origin); var (h, m) = p.Shape.Bounds; V now = p.Pose.Place(m); p.Half = h; p.Middle = m; p.Pose = p.Pose with { At = p.Pose.At + (at - now) }; }
            if (f.Count > 1 && f.Part is "head" or "tail" or "arms" && f.Count > (f.Part == "arms" ? 2 : 1)) Again(b, f, mine, lives);
        }
    }
    /// <summary>Another head beside the first, with all that is on it.</summary>
    void Again(Bench b, Feature f, List<int> mine, bool lives)
    {
        var parts = b.Thing.Parts; if (f.Part == "head") for (int i = 0; i < parts.Count; i++) if (!mine.Contains(i)) for (int k = parts[i].Parent, n = 0; k >= 0 && n < 8; k = parts[k].Parent, n++) if (mine.Contains(k)) { mine.Add(i); break; }
        if (f.Part == "head" && !lives) { var box = new List<Part>(); foreach (int i in mine) box.Add(parts[i]); var h = new Body(box); for (int i = 0; i < parts.Count; i++) if (!mine.Contains(i)) { V c = parts[i].Pose.Place(parts[i].Middle); if (MathF.Abs(c.X - h.Mid.X) < 0.75f * h.Size.X && MathF.Abs(c.Z - h.Mid.Z) < 0.75f * h.Size.Z && c.Y > h.Low.Y && c.Y < h.High.Y + 0.6f * h.Size.Y) mine.Add(i); } mine.Sort(); }
        if (mine.Count > 60) return; var group = new List<Part>(); foreach (int i in mine) group.Add(parts[i]); var body = new Body(group); float wide = 0.95f * body.Size.X; int stands = -1; foreach (int i in mine) if (parts[i].Parent is >= 0 and var k && !mine.Contains(k)) { stands = k; break; } if (stands < 0) stands = 0; int first = mine[0];
        for (int n = 1; n < (f.Part == "arms" ? (f.Count + 1) / 2 : f.Count); n++) { float side = (n + 1) / 2 * (n % 2 == 1 ? 1 : -1); V foot = f.Count % 2 == 0 ? P(0, 0, 0) : V.Zero; var move = f.Part == "arms" ? Pose.To(P(0, -0.3f * n * body.Size.Y, 0.04f * n * body.Size.Y)) : Pose.To(P(side * wide, 0, 0)); var to = new Dictionary<int, int>(); b.On(parts[stands]); foreach (int i in mine) { var p = parts[i]; if (parts.Count >= 250) return; if (to.TryGetValue(p.Parent, out int on)) b.On(parts[on]); else b.On(parts[stands]); var q = b.Put(p.Name, p.Stuff.Name, p.Shape, move.Then(p.Pose), p.Colour); q.Colour = p.Colour; q.Glow = p.Glow; q.Clear = p.Clear; to[i] = parts.Count - 1; } }
    }
    /// <summary>It has none: it gets one. Doors, lamps, horns and the like are made as fittings are.</summary>
    void Missing(Bench b, Feature f)
    {
        var parts = b.Thing.Parts; string gear = f.Part switch { "door" => "door", "lights" => "lamp", "beard" => "moustache", _ => null }; b.On(parts[Largest(parts)]); var body = new Body(parts); if (gear != null) { (this with { Gear = new[] { new Fitting(gear, f.Colour, Math.Max(1, f.Count), f.Size) } }).Fit(b, body, Of(b)); return; }
        var at = new Places(b, body); float k = at.K * f.Size; uint c = f.Colour ?? Of(b); var head = at.Head ?? body; switch (f.Part)
        {
            case "hair" or "mane": { V top = Places.Top(head, 0, at.Head != null ? -0.1f : 0); b.On(at.By(top)); float r = 0.34f * MathF.Min(head.Size.X, head.Size.Z) * f.Size; for (int i = 0; i < 9; i++) { float a = i * 2.4f, q = i == 0 ? 0 : 0.75f * r; b.Put("hair", "wool", new Turned(Wide.Ball(0.62f * r, 12), 12, false, 1), Pose.To(top + P(q * Cos(a), -0.25f * r - 0.3f * q * f.Long, q * Sin(a) - 0.2f * r)), f.Colour ?? 0x6a4020); } break; }
            case "tail": { V q = body.Side(-V.Ahead, body.Mid.X, body.Low.Y + 0.45f * body.Size.Y, 0); b.On(at.By(q)); float l = 0.55f * body.Long * f.Size * f.Long; Tube(b, "tail", "fur", 0.05f * l, c, false, q + P(0, 0, 0.05f * l), q + P(0, 0.1f * l, -0.4f * l), q + P(0, 0.45f * l, -0.7f * l), q + P(0, 0.75f * l, -0.6f * l)); break; }
            case "nose": { V q = body.Side(V.Ahead, head.Mid.X, head.Mid.Y, 0); b.On(at.By(q)); float r = 0.1f * MathF.Min(head.Size.X, head.Size.Y) * f.Size; b.Put("nose", "rubber", new Turned(Wide.Ball(r, 14), 14, false, 1), Pose.To(q + P(0, -r, 0.4f * r)), f.Colour ?? 0xd81c1c); break; }
            case "ears": foreach (int x in new[] { -1, 1 }) { V q = Places.Top(head, 0.3f * x, 0); b.On(at.By(q)); float r = 0.22f * MathF.Min(head.Size.X, head.Size.Z) * f.Size; b.Put("ear", "fur", new Turned(Wide.Ball(r, 12, 1.3f * f.Long), 12, false, 1), Pose.To(q - P(0, 0.4f * r, 0)), c); } break;
            case "arms": { int n = f.Count > 1 ? f.Count : 2; for (int i = 0; i < n; i++) { int x = i % 2 == 0 ? 1 : -1; float y = body.Low.Y + (0.68f - 0.14f * (i / 2)) * body.Size.Y; V q = body.Side(P(x, 0, 0), 0, y, body.Mid.Z); b.On(at.By(q)); float l = 0.42f * body.Long * f.Size * f.Long; var arm = Tube(b, "arm", "rubber", 0.05f * l, f.Colour ?? 0xe8962c, false, q - P(0.05f * l * x, 0, 0), q + P(0.45f * l * x, -0.15f * l, 0.1f * l), q + P(0.8f * l * x, 0.15f * l, 0.35f * l)); b.On(arm); b.Put("hand", "rubber", new Turned(Wide.Ball(0.11f * l, 12), 12, false, 1), Pose.To(q + P(0.84f * l * x, 0.1f * l, 0.37f * l)), f.Colour ?? 0xe8962c); } break; }
            case "eyes": Face(b, body, "friendly"); break; case "wings": Wing(b, body); if (b.Thing.Alive == null) b.Thing.Flies = true; break; case "legs": Limbs(b, body); break; case "wheels": Roll(b, body); break;
            case "teeth": { V q = body.Side(V.Ahead, head.Mid.X, head.Low.Y + 0.32f * head.Size.Y, 0); b.On(at.By(q)); float r = 0.05f * MathF.Min(head.Size.X, head.Size.Y) * f.Size; for (int i = -2; i <= 2; i++) b.Put("tooth", "horn", new Turned(new[] { (0f, 0f), (r, 2.2f * r * f.Long) }, 10), Pose.To(q + P(2.1f * r * i, -1.1f * r, 0)), 0xfbf8f0); break; }
        }
    }
}
