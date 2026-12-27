using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What an adjective asks of a thing, whatever its recipe: another size, material, colour, light. It is applied to the finished parts, so every recipe understands it without a word about it.</summary>
/// <param name="Stretch">along x, y and z, beside Size</param> <param name="Stuff">material of all that is not a tyre, a lamp or a window</param> <param name="Glow">0 to 1</param> <param name="Rust">0 to 1: iron and steel go brown</param>
public sealed partial record Wish(float Size = 1, V? Stretch = null, string Stuff = null, uint? Colour = null, float Glow = 0, float Rust = 0, /* for what lives: "stripes", "spots" */ string Pattern = null, bool Wings = false, bool Wheels = false, bool Angry = false)
{
    /// <summary>Sheets of these are at least so thick (metres), whatever the first material allowed.</summary>
    static float Least(string s) => s switch { "wood" or "plank" => 0.012f, "stone" or "marble" or "concrete" or "brick" => 0.03f, "glass" or "ice" or "clay" or "china" => 0.006f, "gold" or "silver" or "copper" or "brass" or "bronze" => 0.002f, _ => 0.002f };
    static readonly uint[] Toys = { 0xe0221c, 0x1c62d8, 0xf4c414, 0x22a83c, 0xf07818, 0xe83c8c };
    static bool Keeps(string s) => s is "rubber" or "light" or "glass" or "water" or "eye";
    /// <summary>Does one ride it like a horse? What lives, by its card; the rest has a wheel or a seat.</summary>
    internal static bool Drawn(string recipe) => Life.Animals.Knows(recipe);
    /// <param name="moves">it gets bones: nothing may be added to it any more</param>
    internal void Grant(Bench b, bool moves = false)
    {
        var parts = b.Thing.Parts; if (parts.Count == 0) return; uint main = Of(b); main = Plainly(b, main); var t = b.Thing; t.Flies |= Wings; t.Airs |= Airs; t.Mood = Angry ? "angry" : Mood ?? t.Mood; if (Dials is { } d) { t.Danger = d.Danger; t.Courage = d.Courage; t.Speed = d.Speed; t.Strength = d.Strength; } var was = b.Born = KindOf(t); if (moves) { Behave(b, was); return; } int had = parts.Count; if (MadeOf != null) { var o = Recipes.Bare(MadeOf, 3, 0.1f, 0.5f); var big = o.Parts[Largest(o.Parts)]; float most = 0; foreach (var p in o.Parts) if (p.Stuff.Food && p.Half.Length > most) { most = p.Half.Length; big = p; } foreach (var p in parts) if (!Keeps(p.Stuff.Name)) { p.Stuff = big.Stuff; if (p.Shape is Life.Flesh.Cut { Of: { Coat: { } k } f }) f.Coat = k with { Back = big.Colour, Second = Shade(big.Colour, 0.8f), Belly = Mix(big.Colour, 0xffffff, 0.2f) }; else if (Inner(p.Shape) is Blob q) q.Plain = true; p.Colour = Moved(big.Colour, p.Colour, main); } t.Showy = true; } if (Features != null) { b.Thing.Settle = true; Trait(b, t.Alive != null); } Change(b, main); Behave(b, was);
        /* what was fastened to an animal hangs stiff on the bone it is fastened to; one that stands on something, is full of something or has company walks no more */ if (t.Alive is { } a) { if (On != null || Full != null || With != null || Pull != null || Legs) t.Alive = null; else { V k = (Stretch ?? new V(1, 1, 1)) * Size; for (int i = had; i < parts.Count; i++) { V at = parts[i].Joint.At; a.Joint.Add(new V(at.X / k.X, at.Y / k.Y, at.Z / k.Z)); a.Out.Add(V.Up); a.Soft.Add(0); a.Roles.Add(Life.Role.Covers); } } }
    }
    /// <summary>Only size, stretch, stuff and colour, for a card that starts from another thing.</summary>
    internal void Plain(Bench b) => Plainly(b, Of(b));
    uint Plainly(Bench b, uint main)
    {
        var parts = b.Thing.Parts;
        if (Stuff != null)
        {
            b.Thing.Showy = true; uint first = main; var toys = new Dictionary<uint, uint>(); var s = Stuffs.Of(Stuff); bool all = Keeps(parts[Largest(parts)].Stuff.Name); foreach (var p in parts) { if (!all && Keeps(p.Stuff.Name) || p.Stuff.Name == "light") continue; float k = s.Strong / MathF.Max(1, p.Stuff.Strong); p.Joint = p.Joint with { Strength = p.Joint.Strength * k }; bool own = p.Colour == first; string was = p.Stuff.Name; p.Stuff = s; if (p.Shape.Wall > 0) p.Shape.Wall = MathF.Max(p.Shape.Wall, Least(Stuff)); if (Stuff == "rubber") { p.Springs = 0.4f; if (p.Shape.Wall == 0 && MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)) > 0.01f) p.Shape.Wall = 0.12f * MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)); /* a rubber thing is hollow, like a toy */ } if (Stuff is "glass" or "ice" or "crystal" or "diamond") p.Clear = true; if (Stuff is "plastic" && was is "wood" or "fur" or "hide" or "feather" or "plume" or "scale" or "hair" or "horn" or "stone" or "steel" or "iron" or "zinc" or "leaf") { if (!toys.TryGetValue(p.Colour, out uint toy)) toys[p.Colour] = toy = Toys[(int)((b.Thing.Seed + (uint)toys.Count) % (uint)Toys.Length)]; if (p.Shape is Blob q2) q2.Plain = true; if (p.Shape is Life.Flesh.Cut g2) g2.Of.Coat = null; if (own) main = toy; p.Colour = toy; } /* nothing that grew is so loud: a toy */ if (Stuff is "plastic" or "cloth") continue; /* these come in every colour: each part keeps its own */ p.Colour = b.Worn(s.Colour, s); if (!own) p.Colour = Shade(p.Colour, 0.86f); if (p.Shape is Blob q) q.Plain = true; }
            if (Stuff is not ("plastic" or "cloth")) main = b.Worn(s.Colour, s);
        }
        if (Colour is { } c) foreach (var p in parts) { if (p.Shape is Life.Flesh.Cut { Of.Coat: not null }) continue; /* a coat was dressed when it was made (Life/Coat.Dress) */ if (!Kin(p.Colour, main) || p.Stuff.Name is "light" or "glass" && p.Colour != main) continue; if (p.Stuff.Name == "wood") p.Stuff = Stuffs.Of("plank"); p.Colour = Moved(b.Worn(c, p.Stuff), p.Colour, main); }
        if (Rust > 0.6f && Stuff == null) { bool iron = false; foreach (var p in parts) iron |= p.Stuff.Conducts && p.Half.Length > 0.1f * parts[Largest(parts)].Half.Length; if (!iron) foreach (var p in parts) if (!Keeps(p.Stuff.Name)) { p.Stuff = Stuffs.Of("steel"); if (p.Shape.Wall > 0) p.Shape.Wall = MathF.Max(p.Shape.Wall, 0.002f); if (p.Shape is Blob q) q.Plain = true; if (p.Shape is Life.Flesh.Cut g) g.Of.Coat = null; p.Colour = p.Stuff.Colour; } /* a rusty chair is an iron chair */ }
        if (Rust > 0.3f) b.Thing.Rust = Rust;
        if (Rust > 0) foreach (var p in parts) if (p.Stuff.Name is "steel" or "iron" or "zinc" or "paint") p.Colour = Mix(p.Colour, 0x7a3b1c, Rust * (p.Stuff.Name == "paint" ? 0.28f : 0.6f)); else if (p.Stuff.Name is "wood" or "plank") p.Colour = Mix(p.Colour, 0x8a6a50, 0.45f * Rust); /* wood does not rust: it goes grey and brown from its nails */
        if (Glow > 0) foreach (var p in parts) if (Kin(p.Colour, Colour is { } d ? b.Worn(d, p.Stuff) : main) || p.Stuff.Name == "light") { p.Glow = Glow; b.Thing.Use |= Use.Lights; }
        if (Stuff is "fur" or "straw" && b.Thing.Alive == null && !Life.Animals.Knows(b.Thing.Name))
        {   // hair and stalks stand out of it: 1000 to 2000 blades, shared out by surface
            V z = new Body(parts).Size; float big = MathF.Max(z.X, MathF.Max(z.Y, z.Z)), all = 0; bool hair = Stuff == "fur"; float A(Part p) => p.Stuff.Name == Stuff ? p.Half.X * p.Half.Y + p.Half.Y * p.Half.Z + p.Half.Z * p.Half.X : 0; foreach (var p in parts) all += A(p); if (all > 0) foreach (var p in parts) { int n = (int)((hair ? 1900 : 1000) * A(p) / all); if (n > 1) p.Shape = new Tufted(p.Shape, n, (hair ? 0.075f : 0.05f) * big, (hair ? 0.0075f : 0.0035f) * big, hair ? 0.7f : 0.1f, hair ? 0.35f : 0.9f, b.Thing.Seed * 7 + (uint)parts.IndexOf(p)); }
        }
        V way = Stretch ?? new V(1, 1, 1); if (Along && !Life.Animals.Knows(b.Thing.Name)) { V z = new Body(parts).Size; if (z.X > 1.2f * z.Z) way = new(way.Z, way.Y, way.X); /* a sofa is long from side to side, a bus from end to end */ } V all3 = way * Size; if (Colour is { } said) main = b.Worn(said, parts[Largest(parts)].Stuff); if (all3 == new V(1, 1, 1)) return main;
        foreach (var p in parts)
        {   /* wheels stay round: they grow with the height alone, and stand where they belong */
            bool round = p.Joint.Kind == Hold.Wheel || p.Parent >= 0 && parts[p.Parent].Joint.Kind == Hold.Wheel; V k = round ? new V(1, 1, 1) * (Size * Math.Clamp(way.Y, 0.6f, 1.3f)) /* a flat car has wheels all the same */ : all3; p.Shape = new Stretched(p.Shape, k, p.Pose); p.Pose = p.Pose with { At = p.Pose.At * all3 };
            p.Joint = p.Joint with { At = p.Joint.At * all3, Strength = p.Joint.Strength * Size * Size, From = p.Joint.Kind == Hold.Slide ? p.Joint.From * Size : p.Joint.From, To = p.Joint.Kind == Hold.Slide ? p.Joint.To * Size : p.Joint.To }; (p.Half, p.Middle) = p.Shape.Bounds;
        } return main;
    }
    /// <summary>A shade of the same colour: the cushions of a sofa.</summary>
    static bool Kin(uint a, uint b) { if (a == b) return true; float r = 0, s = 0, t = 0; for (int k = 0; k < 24; k += 8) { float x = a >> k & 255, y = b >> k & 255; r += x * y; s += x * x; t += y * y; } return r * r > 0.985f * s * t && s > 0.3f * t && s < 3.2f * t; }
    /// <summary>A new colour, as much lighter or darker as the old one was beside the main one.</summary>
    static uint Moved(uint to, uint old, uint main) { if (old == main) return to; uint o = 0; for (int k = 0; k < 24; k += 8) o |= (uint)Math.Clamp((to >> k & 255) + ((old >> k & 255) - (float)(main >> k & 255)), 0, 255) << k; return o; }
    static int Largest(List<Part> parts) { int who = 0; float most = -1; for (int i = 0; i < parts.Count; i++) { V h = parts[i].Half; float a = h.X * h.Y + h.Y * h.Z + h.Z * h.X; if (a > most) { most = a; who = i; } } return who; }
    /// <summary>The colour by which one would call the thing.</summary>
    static uint Of(Bench b)
    {
        var parts = b.Thing.Parts; if (b.Thing.Main is { } m) { foreach (var p in parts) if (p.Colour == b.Worn(m, p.Stuff)) return p.Colour; } var by = new Dictionary<uint, float>(); uint best = 0; float most = -1; foreach (var p in parts) { if (Keeps(p.Stuff.Name)) continue; V h = p.Half; by.TryGetValue(p.Colour, out float a); a += h.X * h.Y + h.Y * h.Z + h.Z * h.X; by[p.Colour] = a; if (a > most) { most = a; best = p.Colour; } }
        return most < 0 ? parts[Largest(parts)].Colour : best;
    }
    internal static uint Mix(uint a, uint b, float t) { uint M(int s) { float x = a >> s & 255, y = b >> s & 255; return (uint)(x + (y - x) * t) << s; } return M(16) | M(8) | M(0); }
    internal static uint Shade(uint c, float k) => k <= 1 ? Mix(0, c, k) : Mix(c, 0xffffff, MathF.Min(1, k - 1));
}
