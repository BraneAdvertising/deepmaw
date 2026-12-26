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
        new("steel",      7850, 0.95f, 9000, false, true,  false, 0x86878a, 0.42f, 0.9f),
        new("iron",       7200, 0.90f, 6000, false, true,  false, 0x2b2d2f, 0.62f, 0.5f, 0.012f),   // cast hollow, painted dark
        new("zinc",       7600, 0.85f, 7000, false, true,  false, 0x9aa0a4, 0.50f, 0.8f, 0.002f),   // steel in a coat of zinc
        new("aluminium",  2700, 0.60f, 4000, false, true,  false, 0xb4b8bb, 0.38f, 0.9f),
        new("paint",      7850, 0.90f, 8000, false, true,  false, 0xffffff, 0.35f, 0.0f, 0.0015f),   // painted sheet steel: takes the colour of its part
        new("wood",        650, 0.35f,  900, true,  false, false, 0x8a623c, 0.75f, 0.0f),
        new("plank",       600, 0.35f,  800, true,  false, false, 0xffffff, 0.70f, 0.0f),   // painted wood
        new("plastic",     950, 0.25f,  700, true,  false, false, 0xffffff, 0.45f, 0.0f),
        new("rubber",     1150, 0.15f, 1200, true,  false, false, 0x202024, 0.90f, 0.0f),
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
        new("water",      1000, 0.00f,    0, false, true,  false, 0x3d5a62, 0.16f, 0.0f),
        // living things: with flesh, bone and lungs beneath, so that a body of it weighs what the animal weighs
        new("fur",         980, 0.10f,  260, true,  false, true,  0x7a5a3c, 0.90f, 0.0f),
        new("hide",       1000, 0.18f,  320, false, false, true,  0x8a8078, 0.80f, 0.0f),
        new("scale",      1020, 0.30f,  340, false, false, true,  0x5a5a3c, 0.55f, 0.0f),
        new("feather",     135, 0.06f,  160, true,  false, true,  0x4a3a2c, 0.85f, 0.0f),   // of one that flies: most of what one sees is air
        new("plume",       730, 0.08f,  220, true,  false, true,  0x1c1f25, 0.70f, 0.0f),   // short and close, of one that swims
        new("chitin",     1080, 0.30f,  200, false, false, true,  0x2c2420, 0.40f, 0.0f),
        new("horn",       1300, 0.55f,  900, false, false, false, 0x2c2824, 0.50f, 0.0f),   // hooves, claws, beaks, teeth, tusks
        new("hair",        300, 0.04f,  120, true,  false, false, 0x1c1612, 0.85f, 0.0f),   // manes, tufts
        new("eye",        1050, 0.05f,   60, false, false, false, 0x0c0a08, 0.08f, 0.0f),
        // for things from words (Wide); appended, so that the numbers above stay
        new("gold",      19300, 0.70f, 3000, false, true,  false, 0xf0c470, 0.18f, 1.0f),
        new("silver",    10500, 0.70f, 3500, false, true,  false, 0xdfe3e8, 0.20f, 1.0f),
        new("copper",     8960, 0.75f, 4000, false, true,  false, 0xd2683a, 0.30f, 1.0f),
        new("brass",      8500, 0.80f, 5000, false, true,  false, 0xc4a670, 0.24f, 1.0f),
        new("bronze",     8800, 0.85f, 5500, false, true,  false, 0x6e4a26, 0.40f, 0.9f),
        new("marble",     2700, 0.85f,  600, false, false, false, 0xe4e1da, 0.18f, 0.0f),
        new("brick",      1800, 0.75f,  250, false, false, false, 0x9a4f38, 0.90f, 0.0f),
        new("plaster",    1300, 0.55f,  200, false, false, false, 0xe6dfd0, 0.92f, 0.0f),
        new("tile",       2000, 0.70f,  300, false, false, false, 0x9c4a30, 0.75f, 0.0f),   // of a roof
        new("clay",       2000, 0.60f,  250, false, false, false, 0xa9623f, 0.80f, 0.0f, 0.007f),
        new("china",      2400, 0.70f,  300, false, false, false, 0xf0eee8, 0.12f, 0.0f, 0.004f),
        new("leather",     860, 0.12f,  900, true,  false, false, 0x6b3f26, 0.55f, 0.0f),
        new("wool",        300, 0.04f,  200, true,  false, false, 0xe8e2d4, 1.00f, 0.0f),
        new("straw",       120, 0.05f,   60, true,  false, false, 0xd6bf7e, 1.00f, 0.0f),
        new("ice",         917, 0.35f,  150, false, false, false, 0xb8dcea, 0.08f, 0.0f),
        new("snow",        350, 0.05f,   20, false, false, false, 0xf2f5f8, 0.95f, 0.0f),
        new("wax",         900, 0.10f,  100, true,  false, false, 0xf0e6cc, 0.50f, 0.0f),
        new("rope",       1100, 0.10f, 2500, true,  false, false, 0xb59a68, 0.95f, 0.0f),
        new("bread",       270, 0.05f,   20, true,  false, true,  0xc58a48, 0.85f, 0.0f),
        new("cake",        420, 0.03f,   10, true,  false, true,  0xe8c88a, 0.90f, 0.0f),
        new("cheese",     1080, 0.08f,   60, false, false, true,  0xf0bc3c, 0.45f, 0.0f),
        new("meat",       1050, 0.08f,   90, false, false, true,  0x8a4a30, 0.60f, 0.0f),
        new("chocolate",  1300, 0.20f,  120, true,  false, true,  0x4a2816, 0.35f, 0.0f),
        new("cream",       600, 0.01f,    5, false, false, true,  0xf6efe0, 0.55f, 0.0f),
        new("crystal",    2650, 0.70f,  400, false, false, false, 0xdcecff, 0.03f, 0.0f),
        new("diamond",    3500, 1.00f, 6000, false, false, false, 0xf4faff, 0.02f, 0.0f),
        new("sand",       1600, 0.20f,   15, false, false, false, 0xd8b878, 1.00f, 0.0f),
        new("jewel",      3500, 1.00f, 5000, false, false, false, 0xc02040, 0.03f, 0.0f),
        new("soap",        950, 0.08f,   60, false, false, false, 0xf0c8d0, 0.25f, 0.0f),
        new("oil",         900, 0.00f,    0, true,  false, false, 0x14120f, 0.04f, 0.0f),
        new("honey",      1420, 0.01f,   10, false, false, true,  0xd88a18, 0.05f, 0.0f),
        new("glue",       1100, 0.02f,  400, false, false, false, 0xf2eedc, 0.10f, 0.0f),
        new("peel",        900, 0.03f,   25, false, false, true,  0xe8c028, 0.45f, 0.0f),
        new("hull",       2700, 0.60f, 4000, false, true,  false, 0xffffff, 0.35f, 0.0f, 0.0015f),   // painted sheets riveted to one another: aircraft, trucks, ships
        new("lacquer",     650, 0.35f,  900, true,  false, false, 0x0c0b0b, 0.16f, 0.0f),   // wood under many coats: pianos
        new("nose",       1000, 0.12f,  260, false, false, true,  0x17120f, 0.20f, 0.0f),   // wet and grained
        new("skin",       1010, 0.10f,  300, false, false, true,  0xc89070, 0.55f, 0.0f),   // of people
    };
    static readonly Dictionary<string, Stuff> names = new();
    /// <summary>0 to 1: how badly a foot finds hold on it; how fast it holds a foot.</summary>
    public static float Slip(Stuff s) => s.Name switch { "soap" or "oil" => 1, "peel" => 0.95f, "ice" => 0.9f, "water" => 0.35f, "snow" => 0.3f, "wax" => 0.3f, "fruit" or "cream" or "jewel" => 0.2f, "glass" or "china" or "tile" => 0.1f, _ => 0 };
    public static float Stick(Stuff s) => s.Name switch { "glue" => 1, "honey" => 0.85f, "chocolate" or "cream" or "cheese" => 0.12f, "cake" => 0.08f, _ => 0 };
    static Stuffs() { for (int i = 0; i < All.Length; i++) { All[i].Look = i; names[All[i].Name] = All[i]; } }
    /// <summary>By name; a name nobody knows is taken for wood, so that a recipe always gives a thing.</summary>
    public static Stuff Of(string name) => names.TryGetValue(name, out var s) ? s : names["wood"];
    public static bool Known(string name) => names.ContainsKey(name);
}
