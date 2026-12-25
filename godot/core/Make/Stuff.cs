using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What a part is made of. Hard: 0 paper, 1 steel. Strong: how much a joint of it bears, in newtons for each square centimetre. Look: the number a picture knows it by (Stuffs.All).</summary>
/// <param name="Density">kilograms in a cubic metre</param> <param name="Sheet">parts of it are bent from sheet so thick, unless the recipe says otherwise; 0: solid</param>
public sealed record Stuff(string Name, float Density, float Hard, float Strong, bool Burns, bool Conducts, bool Food, uint Colour, float Rough, float Metal, float Sheet = 0) { public int Look { get; internal set; } }

/// <summary>Materials by name.</summary>
public static class Stuffs
{
    public static readonly Stuff[] All =
    {
        //        name        density  hard  strong  burns  conducts food  colour    rough metal
        new("steel",      7850, 0.95f, 9000, false, true,  false, 0x6c7074, 0.42f, 0.9f),
        new("iron",       7200, 0.90f, 6000, false, true,  false, 0x2b2d2f, 0.62f, 0.5f, 0.012f),   // cast hollow, painted dark
        new("zinc",       7600, 0.85f, 7000, false, true,  false, 0x9aa0a4, 0.50f, 0.8f, 0.002f),   // steel in a coat of zinc
        new("aluminium",  2700, 0.60f, 4000, false, true,  false, 0xb4b8bb, 0.38f, 0.9f),
        new("paint",      7850, 0.90f, 8000, false, true,  false, 0xffffff, 0.35f, 0.0f, 0.0015f),   // painted sheet steel: takes the colour of its part
        new("wood",        650, 0.35f,  900, true,  false, false, 0x8a623c, 0.75f, 0.0f),
        new("plank",       600, 0.35f,  800, true,  false, false, 0xffffff, 0.70f, 0.0f),   // painted wood
        new("plastic",     950, 0.25f,  700, true,  false, false, 0xffffff, 0.45f, 0.0f),
        new("rubber",     1150, 0.15f, 1200, true,  false, false, 0x161617, 0.90f, 0.0f),
        new("glass",      2500, 0.55f,  300, false, false, false, 0x6f8288, 0.06f, 0.0f),
        new("concrete",   2350, 0.80f,  400, false, false, false, 0x8c8a84, 0.92f, 0.0f),
        new("stone",      2650, 0.88f,  600, false, false, false, 0x807b72, 0.85f, 0.0f),
        new("cloth",       900, 0.05f,  500, true,  false, false, 0xffffff, 0.95f, 0.0f),
        new("paper",       700, 0.02f,   60, true,  false, false, 0xffffff, 0.90f, 0.0f),
        new("card",        250, 0.05f,  100, true,  false, false, 0xa57a4c, 0.92f, 0.0f),
        new("leaf",        500, 0.05f,  120, true,  false, true,  0x3f6b2a, 0.70f, 0.0f),
        new("fruit",       950, 0.08f,   80, false, false, true,  0xffffff, 0.50f, 0.0f),
        new("soil",       1500, 0.20f,   20, false, false, false, 0x3a2b1f, 0.98f, 0.0f),
        new("light",      1200, 0.20f,  400, false, false, false, 0xfff0d0, 0.30f, 0.0f),   // a lamp or a lit board
        new("water",      1000, 0.00f,    0, false, true,  false, 0x3d5a62, 0.05f, 0.0f),
    };
    static readonly Dictionary<string, Stuff> names = new();
    static Stuffs() { for (int i = 0; i < All.Length; i++) { All[i].Look = i; names[All[i].Name] = All[i]; } }
    /// <summary>By name; a name nobody knows is taken for wood, so that a recipe always gives a thing.</summary>
    public static Stuff Of(string name) => names.TryGetValue(name, out var s) ? s : names["wood"];
    public static bool Known(string name) => names.ContainsKey(name);
}
