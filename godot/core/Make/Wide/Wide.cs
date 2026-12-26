using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Things of every day by family: one maker each for seats, tables, cupboards, vessels, cars, boats, houses, beasts, birds, fish and so on, and many names for each with other numbers. Metres, foot at 0, front towards +z. Sizes are those of the real things, as far as they are known from memory.</summary>
public static partial class Wide
{
    const float Pi = MathF.PI, Tau = MathF.Tau; static float Sin(float a) => MathF.Sin(a); static float Cos(float a) => MathF.Cos(a); static V P(float x, float y, float z) => new(x, y, z); static float Mix(float a, float b, float t) => a + (b - a) * t;
    const uint White = 0xeeebe2, Black = 0x1b1c1e, Red = 0xb8241c, Yellow = 0xe8b01c, Orange = 0xe0701c, Blue = 0x1f5a9c, Green = 0x2f7a3c, Grey = 0x8b8f92, Dark = 0x3a3c3f, Steel = 0xa9adb0, Brass = 0xc09a48, Lamp = 0xfff0cc, Pink = 0xe58fa0, Brown = 0x6b4428, Cream = 0xefe3c4;
    static readonly uint[] Woods = { 0x8a623c, 0x6d4a2c, 0x9c7a50, 0x7a4f2e }, Cloths = { 0x8c2f2a, 0x2f4f78, 0x3f6a4c, 0x8a7a5c, 0x5a4a6c, 0xb0793a }, Paints = { 0xb3261e, 0x1f5fa8, 0x2c7a3f, 0xe0a417, 0xe9e6dd, 0x2a2c2f }; static readonly int[] Both = { -1, 1 };
    static bool there; static readonly object Gate = new();
    /// <summary>Puts all of them among the recipes. May be asked more than once.</summary>
    public static void Fill() { lock (Gate) { if (there) return; Furniture(); Vessels(); Vehicles(); Boats(); Buildings(); Beasts(); Birds(); Swimmers(); Foods(); Tools(); Music(); Machines(); Odds(); Useful(); Cards.Builder("assembled", (c, b) => { Assembled(c, b); b.Thing.Settle = true; }); Cards.LoadOwn("things"); Cards.LoadOwn("household"); Cards.LoadOwn("places"); Cards.LoadOwn("wishes"); Cards.LoadOwn("more"); Cards.LoadOwn("often"); Proofread(); there = true; } }
    static void Add(string name, Action<Bench> r) => Recipes.Add(name, b => { r(b); b.Thing.Settle = true; });

    // ---- small helps
    /// <summary>A box by its lowest and its highest corner.</summary>
    static Part Block(Bench b, string name, string stuff, V lo, V hi, uint? c = null, float bevel = 0.008f, float wall = 0) => b.Box(name, stuff, hi - lo, (lo + hi) * 0.5f, bevel, c, wall: wall);
    static (float, float)[] Disc(float r, float h, float edge) => new[] { (r - edge, 0f), (r, edge), (r, h - edge), (r - edge, h) };
    internal static (float, float)[] Ball(float r, int n = 12, float high = 1) { var o = new (float, float)[n + 1]; for (int i = 0; i <= n; i++) o[i] = (r * Sin(i * Pi / n), r * high * (1 - Cos(i * Pi / n))); o[0].Item1 = o[n].Item1 = 0; return o; }
    /// <summary>A soft line through the corners of a profile.</summary>
    static (float, float)[] Soft(int steps, params (float R, float Y)[] p) { var v = new V[p.Length]; for (int i = 0; i < p.Length; i++) v[i] = new(p[i].R, p[i].Y, 0); var c = Making.Pipe.Curve(steps, v); var o = new (float, float)[c.Length]; for (int i = 0; i < c.Length; i++) o[i] = (MathF.Max(0, c[i].X), c[i].Y); return o; }
    /// <summary>An outline seen from the side: x of it runs to the front, y up; so thick across.</summary>
    static Part Side(Bench b, string name, string stuff, IList<(float, float)> line, float thick, V at, uint? c = null, float bevel = 0.004f, float roll = 0) => b.Put(name, stuff, new Slab(line, thick, bevel), Pose.To(at, -Pi / 2, 0, roll), c);
    /// <summary>An outline that lies flat: x to the right, y of it to the back.</summary>
    static Part Flat(Bench b, string name, string stuff, IList<(float, float)> line, float thick, V at, uint? c = null, float bevel = 0.004f, float turn = 0) => b.Put(name, stuff, new Slab(line, thick, bevel), Pose.To(at, turn, -Pi / 2), c);
    static Part Upright(Bench b, string name, string stuff, IList<(float, float)> line, float thick, V at, uint? c = null, float bevel = 0.004f, float turn = 0, float tip = 0, float roll = 0) => b.Put(name, stuff, new Slab(line, thick, bevel), Pose.To(at, turn, tip, roll), c);
    /// <summary>A soft outline through points, closed.</summary>
    internal static List<(float, float)> Loop(int steps, params (float X, float Y)[] p) { int n = p.Length; var o = new List<(float, float)>(); for (int i = 0; i < n; i++) { var a = p[(i + n - 1) % n]; var b = p[i]; var c = p[(i + 1) % n]; var d = p[(i + 2) % n]; for (int k = 0; k < steps; k++) { float t = k / (float)steps, u = t * t, w = u * t; float M(float e, float f, float g, float h) => f * (1 - 2.5f * u + 1.5f * w) + e * (-0.5f * t + u - 0.5f * w) + g * (0.5f * t + 2 * u - 1.5f * w) + h * (-0.5f * u + 0.5f * w); o.Add((M(a.X, b.X, c.X, d.X), M(a.Y, b.Y, c.Y, d.Y))); } } return o; }
    static List<(float, float)> Arc(float x, float y, float r, float from, float to, int n) { var o = new List<(float, float)>(); for (int i = 0; i <= n; i++) { float a = Mix(from, to, i / (float)n); o.Add((x + r * Cos(a), y + r * Sin(a))); } return o; }
    internal static List<(float, float)> Star(int n, float R, float r, float turn = 0) { var o = new List<(float, float)>(); for (int i = 0; i < 2 * n; i++) { float a = turn + Pi / 2 + i * Pi / n, k = i % 2 == 0 ? R : r; o.Add((k * Cos(a), k * Sin(a))); } return o; }
    /// <summary>A round thing that stands across: its axis from left to right (turned about z) or to the front.</summary>
    static Part Across(Bench b, string name, string stuff, V at, (float, float)[] profile, uint? c = null, int sides = 20, float wall = 0) => b.Turn(name, stuff, at, profile, sides, c, wall, roll: Pi / 2);
    static Part Facing(Bench b, string name, string stuff, V at, (float, float)[] profile, uint? c = null, int sides = 20, float wall = 0) => b.Turn(name, stuff, at, profile, sides, c, wall, tip: Pi / 2);
    /// <summary>Two shades of a colour, a little by chance.</summary>
    static uint About(Bench b, uint c, float by = 0.08f) => Wish.Mix(Wish.Shade(c, 1 - by * b.Dice.Next()), 0xffffff, by * 0.4f * b.Dice.Next());
    static Part Loosely(Part p) { p.Joint = p.Joint with { Kind = Hold.Loose, Strength = 0 }; return p; }
}
