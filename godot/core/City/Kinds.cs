using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>A solid part of a house: metres from the middle of its foot, the front towards +z. Rim: its roof has a low wall round it.</summary>
public readonly record struct Hull(float X0, float Z0, float X1, float Z1, float Y0, float Y1, bool Rim = true);
/// <summary>A part of the kit that stands on or hangs from the house. Turn: quarter turns from +z to +x. It belongs to one room (AX, AY, AZ lies in it) and goes with it. Far: seen from afar too.</summary>
public readonly record struct Stand(int Part, float X, float Y, float Z, int Turn, float SX, float SY, float SZ, float AX, float AY, float AZ, bool Far);

/// <summary>One kind of house, told once: its rooms (House), its ruin and its picture (Ruin, game/City/TownShapes) and what it hides (TownView) all follow from this. A building may be a little wider or deeper than its kind, never higher.</summary>
public sealed class Kind
{
    public string Name = ""; public float W, D, H; public int[] Skins = Array.Empty<int>(); /* shop fronts along the street */ public bool Shops = true; /* a single one, on a block of its own */ public bool Alone; /* a wall without windows */ public bool Blank; /* stands at the edge of the town: core/City/Suburb.cs */ public bool Edge; /* the garden */ public float LotW, LotD; /* its fences, high or low, as runs along x (even turns) or z: they are things of the street (Furniture.cs), not of the house, and break panel by panel */ public readonly List<(bool High, float X, float Z, int Turn, float Len)> Fences = new();
    public readonly List<Hull> Blocks = new(); public readonly List<Stand> Stands = new();
    /// <summary>How far steps, columns and canopies reach out before the front.</summary>
    public float Porch { get { float f = 1; foreach (var q in Stands) if (q.Turn == 0 && q.Z > D / 2 - 0.1f) f = MathF.Max(f, q.Z - D / 2 + 1.5f * q.SZ); return MathF.Min(f, 9); } }
    /// <summary>The same house turned by quarters: 0 looks to +z, 1 to +x, 2 to -z, 3 to -x.</summary>
    internal Kind Turned(int t)
    {
        if (t == 0) return this; var k = new Kind { Name = Name, W = (t & 1) == 0 ? W : D, D = (t & 1) == 0 ? D : W, H = H, Skins = Skins, Shops = Shops, Alone = Alone, Blank = Blank, Edge = Edge };
        (float x, float z) R(float x, float z) => t switch { 1 => (z, -x), 2 => (-x, -z), _ => (-z, x) };
        foreach (var b in Blocks) { var (ax, az) = R(b.X0, b.Z0); var (bx, bz) = R(b.X1, b.Z1); k.Blocks.Add(new(MathF.Min(ax, bx), MathF.Min(az, bz), MathF.Max(ax, bx), MathF.Max(az, bz), b.Y0, b.Y1, b.Rim)); }
        foreach (var s in Stands) { var (x, z) = R(s.X, s.Z); var (ax, az) = R(s.AX, s.AZ); k.Stands.Add(s with { X = x, Z = z, AX = ax, AZ = az, Turn = s.Turn + t & 3 }); } foreach (var q in Fences) { var (x, z) = R(q.X, q.Z); k.Fences.Add((q.High, x, z, q.Turn + t & 3, q.Len)); } return k;
    }
    public bool Inside(float x, float y, float z) { foreach (var b in Blocks) if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1 && y > b.Y0 && y < b.Y1) return true; return false; }
    /// <summary>Has the roof at this height here a rim?</summary>
    public bool Rim(float x, float y, float z) { foreach (var b in Blocks) if (!b.Rim && x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1 && MathF.Abs(y - b.Y1) < 0.1f) return false; return true; }
    /// <summary>All the places where a wall or roof begins, along one axis, from 0 up.</summary>
    internal float[] Lines(int axis) { var l = new SortedSet<float>(); foreach (var b in Blocks) { l.Add(axis == 0 ? b.X0 + W / 2 : axis == 1 ? b.Y0 : b.Z0 + D / 2); l.Add(axis == 0 ? b.X1 + W / 2 : axis == 1 ? b.Y1 : b.Z1 + D / 2); } var a = new List<float>(); foreach (float v in l) if (a.Count == 0 || v - a[^1] > 0.05f) a.Add(v); return a.ToArray(); }

    // ---- building one
    static float F(int floors) => floors * 3.5f + 0.7f;
    Kind Add(float x0, float z0, float x1, float z1, int from, int to, bool rim = true) { Blocks.Add(new(x0, z0, x1, z1, from == 0 ? 0 : F(from), F(to), rim)); H = MathF.Max(H, F(to)); return this; }
    Kind On(string part, float x, float z, int floor, int turn = 0, float sx = 1, float sy = 1, float sz = 1, bool far = false) { float y = F(floor); Stands.Add(new(Kit.Find(part), x, y - (sx == 1 ? 0.3f : 0), z, turn, sx, sy, sz, x, y - 1, z, far)); return this; }
    /// <summary>On a wall whose outside looks the way of turn.</summary>
    Kind At(string part, float x, float y, float z, int turn = 0, float sx = 1, float sy = 1, float sz = 1, bool far = false) { float ox = turn == 1 ? 1 : turn == 3 ? -1 : 0, oz = turn == 0 ? 1 : turn == 2 ? -1 : 0; Stands.Add(new(Kit.Find(part), x, y, z, turn, sx, sy, sz, x - ox, y + 0.4f, z - oz, far)); return this; }
    Kind Each(int from, int to, Action<Kind, float> f) { for (int i = from; i <= to; i++) f(this, i * 3.5f); return this; }

    static Kind Home(string n, float w, float d, int[] skins, bool shops = false) => new() { Name = n, W = w, D = d, Skins = skins, Shops = shops, Alone = true, Edge = true }; static Kind Works(string n, float w, float d, int[] skins) => new() { Name = n, W = w, D = d, Skins = skins, Shops = false, Alone = true, Blank = true, Edge = true };
    /// <summary>Beside the house, on the ground; it goes when the nearest room does.</summary>
    Kind Out(string part, float x, float z, int turn, float y = 0) { Stands.Add(new(Kit.Find(part), x, y, z, turn, 1, 1, 1, Math.Clamp(x, 1 - W / 2, W / 2 - 1), 1, Math.Clamp(z, 1 - D / 2, D / 2 - 1), part.StartsWith("box"))); return this; }
    /// <summary>A fence round the lot, open at the drive; the house stands 8 m behind the street side. White in front, boards at the sides and behind.</summary>
    static Kind Yard(Kind k, float w, float d) { k.LotW = w; k.LotD = d; float f = k.D / 2 + 8, b = f - d, x = w / 2; void Run(string part, float px, float pz, int turn, float len) => k.Fences.Add((part == "boards", px, pz, turn, len)); Run("fence", -x + (w - 6) / 4, f, 0, (w - 6) / 2); Run("fence", -x + (w - 6) * 0.75f, f, 0, (w - 6) / 2); Run("boards", -x / 2, b, 0, x); Run("boards", x / 2, b, 0, x); foreach (int s in new[] { -1, 1 }) { Run("fence", s * x, f - 4, 1, 8); Run("boards", s * x, f - 8 - (d - 8) / 4, 1, (d - 8) / 2); Run("boards", s * x, b + (d - 8) / 4, 1, (d - 8) / 2); } return k; }
    /// <summary>The first shapes (0 to 4) are older and stretch to any size: House, Ruin and TownShapes know them by number.</summary>
    public const int First = 5; public static readonly Kind[] All = Make(); public static int Shapes => First + All.Length * 4;
    /// <summary>The kind of a shape number, turned as it stands; null for the first five.</summary>
    public static Kind Of(int shape) => shape < First ? null : turned[shape - First]; static readonly Kind[] turned = Pairs();
    static Kind[] Pairs() { var t = new Kind[All.Length * 4]; for (int i = 0; i < t.Length; i++) t[i] = All[i >> 2].Turned(i & 3); return t; }
    public static int Shape(string name, int turn = 0) { for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return First + 4 * i + turn; throw new ArgumentException(name); }
    /// <summary>How many quarters a building is turned; the older shapes are not.</summary>
    public static int Turn(int shape) => shape < First ? 0 : shape - First & 3; /// <summary>The shape as it is drawn: one mesh for all four turns.</summary>
    public static int Straight(int shape) => shape - Turn(shape);
    /// <summary>Skin and seed in one number for the shaders; 32 more: no shops at street level.</summary>
    public static float Paint(in Building b) => b.Skin + b.Seed + (Of(b.Shape) is { } k ? (k.Shops ? 0 : 32) + (k.Blank ? 64 : 0) : 0);

    static Kind[] Make()
    {
        int[] brick = { 10, 11, 14, 15 }, glass = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, pale = { 12, 13, 14 }; Kind K(string n, float w, float d, int[] skins, bool shops = true, bool alone = false) => new() { Name = n, W = w, D = d, Skins = skins, Shops = shops, Alone = alone };
        return new[]
        {
            // ---- in the rows of the blocks
            K("tank", 18, 18, brick).Add(-9, -9, 9, 9, 0, 7).On("tank", 3.5f, -3, 7, far: true).On("stairs", -4, -3.5f, 7, far: true).On("fan", -3, 4, 7).Each(1, 6, (k, y) => k.At("escape", -3.5f, y, 9)),
            K("corner", 21, 21, brick).Add(-10.5f, -10.5f, 10.5f, 10.5f, 0, 8).Add(1.5f, 1.5f, 10.5f, 10.5f, 8, 11, false).On("dome", 6, 6, 11, 0, 9.6f, 9, 9.6f, true).On("stairs", -5, -5, 8).On("fan", -5, 4, 8).At("awning", -5, 3.3f, 10.5f).At("awning", 0, 3.3f, 10.5f),
            K("deco", 26, 24, new[] { 14, 12, 15 }).Add(-13, -12, 13, 12, 0, 13).Add(-9.5f, -8.5f, 9.5f, 8.5f, 13, 23).Add(-6, -6, 6, 6, 23, 30).Add(-3.5f, -3.5f, 3.5f, 3.5f, 30, 33, false).On("spire", 0, 0, 33, 0, 7.6f, 26, 7.6f, true).On("fan", -11, 9, 13).On("fan", 11, -9, 13),
            K("flats", 17, 15, pale).Add(-8.5f, -7.5f, 8.5f, 7.5f, 0, 10).Each(2, 9, (k, y) => k.At("loggia", 0, y, 7.5f, 0, 14.5f, 1, 1, true)).On("stairs", 3, -2, 10, 1, far: true).On("fan", -4, 0, 10).On("fan", -4, 3.4f, 10),
            K("court", 26, 23, brick).Add(-13, -11.5f, 13, -2.5f, 0, 8).Add(-13, -2.5f, -4.5f, 11.5f, 0, 8).Add(4.5f, -2.5f, 13, 11.5f, 0, 6).On("tank", -8, -7, 8, far: true).On("garden", 8.7f, 5, 6).On("stairs", 3, -7, 8, 1).Each(2, 7, (k, y) => k.At("balcony", 0, y, -2.5f)).Each(2, 7, (k, y) => k.At("balcony", -8.7f, y, 11.5f)).Each(2, 5, (k, y) => k.At("balcony", 8.7f, y, 11.5f)),
            K("twins", 26, 22, glass).Add(-13, -11, 13, 11, 0, 3).Add(-12, -8, -2.5f, 8, 3, 26).Add(2.5f, -8, 12, 8, 3, 22).On("mast", -7.2f, -3, 26, far: true).On("fan", -7, 4, 26).On("fan", 7, -4, 22).On("fan", 7, 3, 22).On("garden", 0, 8.4f, 3),
            K("wedge", 20, 20, glass).Add(-10, -10, 10, 10, 0, 23, false).On("wedge", 0, 0, 23, 0, 20, 13, 20, true),
            K("hotel", 24, 16, pale).Add(-12, -8, 12, 8, 0, 13).On("hotel", 0, 4.5f, 13, far: true).On("tank", -8, -3.5f, 13, far: true).On("fan", 5, -4, 13).At("blade", 9.5f, 12, 8, 0, far: true).At("awning", -4, 3.3f, 8).At("awning", 0, 3.3f, 8).At("awning", 4, 3.3f, 8),
            K("terrace", 21, 24, new[] { 13, 12, 0, 1, 2 }).Add(-10.5f, -12, 10.5f, 12, 0, 4).Add(-10.5f, -12, 10.5f, 7, 4, 7).Add(-10.5f, -12, 10.5f, 2, 7, 10).Add(-10.5f, -12, 10.5f, -4, 10, 13).On("garden", -5.5f, 9.4f, 4).On("garden", 5, 9.4f, 4).On("garden", 0, 4.4f, 7).On("garden", -5, -1, 10).On("garden", 5.5f, -1, 10).On("stairs", 4, -8, 13, 1, far: true),
            K("mansard", 19, 15, new[] { 14, 13, 10 }).Add(-9.5f, -7.5f, 9.5f, 7.5f, 0, 5, false).On("mansard", 0, 0, 5, 0, 19, 4.2f, 15, true).Each(1, 4, (k, y) => k.At("balcony", 0, y, 7.5f)).At("awning", -6, 3.3f, 7.5f).At("awning", 6, 3.3f, 7.5f),
            K("boards", 20, 18, brick).Add(-10, -9, 10, 9, 0, 4).On("billboard", 0, 5.5f, 4, far: true).At("blade", -7.5f, 5, 9, far: true).On("fan", 5, -4, 4).On("fan", 1, -4, 4),
            // ---- one of each, on a block of its own
            K("mercytower", 44, 11, new[] { 13 }, false, true).Add(-22, -5.5f, 22, 5.5f, 0, 8, true).On("pad", 13, 0, 8, far: true).On("stairs", -8, -1, 8, 1, far: true).On("fan", -16, 1, 8).At("mercy", -8, 25.4f, 5.5f, 0, 1.25f, 1.25f, 1, true).At("canopy", 26, 0, 30.5f, 1), /* the bay of the ambulances, at the short side of the wing */
            K("mercywing", 52, 32, new[] { 13 }, false, true).Add(-26, -16, 26, 16, 0, 2).At("mercy", 0, 5, 16, 0, 1, 1, 1, true).On("fan", -14, 0, 2).On("fan", -10, 0, 2).On("fan", 16, -6, 2).On("garden", 4, 2, 2).At("steps", 0, 0, 16).At("door", 0, 0.45f, 16, 0, 2, 1.1f, 1),
            K("station", 78, 40, new[] { 14 }, false, true).Add(-39, -20, 39, -8, 0, 3).Add(-39, 8, 39, 20, 0, 3).Add(-39, -8, 39, 8, 0, 3, false).Add(-30, 8, -20, 18, 3, 11, false).On("vault", 0, 0, 3, 0, 78, 17, 32, true).On("pyramid", -25, 13, 11, 0, 10, 9, 10, true).At("clock", -25, 33.5f, 18, 0, 1.5f, 1.5f, 1, true).At("clock", -20, 33.5f, 13, 1, 1.5f, 1.5f, 1, true).At("clock", -30, 33.5f, 13, 3, 1.5f, 1.5f, 1, true).At("central", 8, 7.6f, 20, 0, 1.2f, 1.2f, 1, true).At("canopy", 8, 0, 20, 0, 1.6f, 1, 0.7f).At("door", 6, 0, 20, 0, 2, 1.2f, 1).At("door", 10, 0, 20, 0, 2, 1.2f, 1),
            K("school", 62, 36, new[] { 10 }, false, true).Add(-31, -18, 31, -6, 0, 3).Add(-31, -6, -19, 18, 0, 3).Add(19, -6, 31, 18, 0, 3).Add(-5, -6, 5, -2, 0, 3).Add(-4, -16, 4, -8, 3, 5, false).On("pyramid", 0, -12, 5, 0, 8.4f, 7, 8.4f, true).At("clock", 0, 15.7f, -8, 0, 0.8f, 0.8f, 1).At("school", 0, 8.4f, -2).At("steps", 0, 0, -2, 0, 1.2f).At("door", 0, 0.45f, -2, 0, 2, 1.1f, 1).On("fan", -25, 4, 3).On("fan", 25, 0, 3).On("stairs", 14, -12, 3, 1),
            K("opera", 46, 31, new[] { 14 }, false, true).Add(-23, -15.5f, 23, 15.5f, 0, 4).Add(-11, -8.5f, 11, 11.5f, 4, 6, false).On("dome", 0, 1.5f, 6, 0, 21, 17, 21, true).At("pediment", 0, 9.4f, 18.5f, 0, 28, 6, 6.5f, true).At("podium", 0, 0, 18.7f, 0, 30, 0.8f, 6.4f, true).At("steps", 0, 0, 21.9f, 0, 4.2f, 1, 1)
                .At("column", -11.5f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", -7, 1, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", -2.4f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 2.4f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 7, 1, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 11.5f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("opera", 0, 10.6f, 21.9f, 0, 1.1f, 1.1f, 1),
            K("needle", 30, 30, new[] { 12 }, false, true).Add(-15, -15, 15, 15, 0, 2).Add(-5, -5, 5, 5, 2, 38, false).On("saucer", 0, 0, 38, 0, 34, 12, 34, true).On("mast", 0, 0, 38, 0, 1.4f, 2, 1.4f, true).On("garden", -10, 9, 2).On("garden", 10, -9, 2).On("garden", 10, 9, 2),
            // ---- the edge of the town: lots of about 20 x 28 m, the house 8 m behind the fence
            Yard(Home("cottage", 11, 9, brick).Add(-5.5f, -4.5f, 5.5f, 4.5f, 0, 1, false).On("tiled", 0, 0, 1, 0, 11, 4.2f, 9, true).On("chimney", 3, -1.2f, 1, 0, 1.01f, 3, 1.01f).At("door", -1.5f, 0, 4.5f), 20, 28).Out("shed", 5.5f, -13.5f, 3).Out("swing", -4, -11, 0).Out("car_a", 7.6f, 7, 0),
            Yard(Home("bungalow", 17, 9, pale).Add(-8.5f, -4.5f, 3.5f, 4.5f, 0, 1, false).Add(3.5f, -4.5f, 8.5f, 4.5f, 0, 1).On("dark", -2.5f, 0, 1, 0, 12, 3, 9, true).At("door", -3, 0, 4.5f).At("gate", 6, 0, 4.5f), 22, 28).Out("pool", -3, -11.5f, 0).Out("car_b", 6, 9, 0),
            Yard(Home("villa", 13, 11, new[] { 12, 14, 13, 10 }).Add(-6.5f, -5.5f, 6.5f, 5.5f, 0, 2, false).On("hip", 0, 0, 2, 0, 13, 3.6f, 11, true).On("chimney", 4, 1, 2, 0, 1.01f, 2.4f, 1.01f).At("porch", 0, 0, 5.5f, 0, 9, 1, 1, true).At("door", 0, 0.2f, 5.5f), 22, 30).Out("pool", 3, -12.5f, 0).Out("shed", -7, -14, 1).Out("car_c", 8.8f, 6, 0),
            Yard(Home("double", 18, 10, brick).Add(-9, -5, 9, 5, 0, 2, false).On("dark", 0, 0, 2, 0, 18, 4, 10, true).On("chimney", -4, 1.5f, 2, 0, 1.01f, 2.2f, 1.01f).On("chimney", 4, 1.5f, 2, 0, 1.01f, 2.2f, 1.01f).At("door", -5, 0, 5).At("door", 5, 0, 5), 22, 28).Out("shed", -8, -12, 1).Out("shed", 8, -12, 3).Out("swing", 1, -10, 0),
            Yard(Home("steep", 9, 12, new[] { 13, 12, 14 }).Add(-4.5f, -6, 4.5f, 6, 0, 2, false).On("tiled", 0, 0, 2, 1, 12, 6, 9, true).At("door", 0, 0, 6).At("balcony", 0, 4.4f, 6), 18, 30).Out("glasshouse", 5, -13, 0).Out("car_b", 6.4f, 6, 0),
            Home("farmhouse", 14, 10, new[] { 13, 14, 10 }).Add(-7, -5, 7, 5, 0, 2, false).On("tiled", 0, 0, 2, 0, 14, 4.8f, 10, true).On("chimney", -5, 0.5f, 2, 0, 1.01f, 2.8f, 1.01f).At("porch", 0, 0, 5, 0, 13, 1, 1, true).At("door", 0, 0.2f, 5).Out("glasshouse", -13, -4, 0).Out("car_c", 10, 3, 0),
            Works("barn", 14, 22, new[] { 10 }).Add(-7, -11, 7, 11, 0, 2, false).On("barnroof", 0, 0, 2, 1, 22, 6, 14, true).At("barndoor", 0, 0, 11, 0, 1.2f, 1.3f, 1, true).At("barndoor", 7, 0, 0, 1),
            Works("silo", 5, 5, new[] { 12 }).Add(-2.5f, -2.5f, 2.5f, 2.5f, 0, 3, false).At("silo", 0, 0, 2, 0, 7.4f, 13.5f, 7.4f, true),
            Works("watertower", 5, 5, new[] { 12 }).Add(-2.5f, -2.5f, 2.5f, 2.5f, 0, 6, false).On("bigtank", 0, 0, 6, 0, 1.01f, 1, 1.01f, true),
            Home("petrol", 16, 8, pale, true).Add(-8, -4, 8, 4, 0, 1).At("pumps", 0, 0, 13, 0, 1, 1, 1, true).At("price", -11, 0, 16, 0, 1, 1, 1, true).Out("car_a", -2.4f, 13, 1).Out("car_b", 6.6f, 13.2f, 1),
            Works("warehouse", 42, 22, new[] { 12, 13, 10 }).Add(-21, -11, 21, 11, 0, 2, false).On("barnroof", -14, 0, 2, 1, 22, 3.4f, 14, true).On("barnroof", 0, 0, 2, 1, 22, 3.4f, 14, true).On("barnroof", 14, 0, 2, 1, 22, 3.4f, 14, true).At("hangar", -14, 0, 11).At("hangar", 0, 0, 11).At("hangar", 14, 0, 11),
            Works("quay", 30, 24, new[] { 12 }).Add(-15, -12, 15, 12, 0, 2, false).Out("bollards", -8, 11.6f, 0, 7).Out("bollards", 8, 11.6f, 0, 7).Out("bollards", 0, 11.6f, 0, 7),
            Works("crane", 9, 11, new[] { 12 }).Add(-4.5f, -5.5f, 4.5f, 5.5f, 0, 1).At("crane", 0, 0, 0, 0, 1, 1, 1, true),
            Works("boxes", 24, 4.8f, new[] { 12 }).Add(-12, -2.4f, 12, 2.4f, 0, 1, false).Out("box_a", -6.2f, 1.25f, 0).Out("box_b", 6.2f, 1.25f, 0).Out("box_c", -6.2f, -1.25f, 0).Out("box_a", 6.2f, -1.25f, 0).Out("box_d", -6, 1.25f, 0, 2.59f).Out("box_c", 6.3f, -1.25f, 0, 2.59f).Out("box_b", -6.3f, -1.25f, 0, 2.59f).Out("box_a", 6.1f, 1.25f, 0, 2.59f),
            K("church", 20, 42, new[] { 14 }, false, true).Add(-10, -21, 10, 11, 0, 4, false).Add(-5, 11, 5, 21, 0, 9, false).On("gable", 0, -5, 4, 1, 32, 9, 20, true).On("spire", 0, 16, 9, 0, 10.6f, 26, 10.6f, true).At("clock", 0, 26, 21, 0, 0.9f, 0.9f, 1, true).At("steps", 0, 0, 21).At("door", 0, 0.45f, 21, 0, 2, 1.1f, 1),
            Works("monument", 5, 5, new[] { 14 }).Add(-2.5f, -2.5f, 2.5f, 2.5f, 0, 3, false).On("pyramid", 0, 0, 3, 0, 5, 5, 5, true).At("podium", 0, 0, 0, 0, 11, 0.8f, 11, true), /* in the middle of a square of a far town */
        };
    }
}

/// <summary>The parts made in Blender (tools/port/city_kit.py): points and triangles, each triangle with a colour of the kit's own.</summary>
public sealed class Kit
{
    public string Name = ""; public float[] Points = Array.Empty<float>(); public ushort[] Corners = Array.Empty<ushort>(); public byte[] Colour = Array.Empty<byte>(); static Kit[] all;
    public static Kit[] All => all ??= Array.ConvertAll(KitData.All, Read); public static int Find(string name) { for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return i; throw new ArgumentException("no part " + name); }
    static Kit Read((string Name, string Data) q)
    {
        var b = Convert.FromBase64String(q.Data); float big = BitConverter.ToSingle(b, 0); int n = BitConverter.ToUInt16(b, 4), t = BitConverter.ToUInt16(b, 6), at = 8; var k = new Kit { Name = q.Name, Points = new float[n * 3], Corners = new ushort[t * 3], Colour = new byte[t] };
        for (int i = 0; i < n * 3; i++, at += 2) k.Points[i] = BitConverter.ToInt16(b, at) / 32767f * big; for (int i = 0; i < t; i++, at += 7) { for (int c = 0; c < 3; c++) k.Corners[i * 3 + c] = BitConverter.ToUInt16(b, at + c * 2); k.Colour[i] = b[at + 6]; } return k;
    }
}
