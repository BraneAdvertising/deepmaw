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
    public string Name = ""; public float W, D, H; public int[] Skins = Array.Empty<int>(); /* shop fronts along the street */ public bool Shops = true; /* a single one, on a block of its own */ public bool Alone;
    public readonly List<Hull> Blocks = new(); public readonly List<Stand> Stands = new();
    /// <summary>How far steps, columns and canopies reach out before the front.</summary>
    public float Porch { get { float f = 1; foreach (var q in Stands) if (q.Turn == 0 && q.Z > D / 2 - 0.1f) f = MathF.Max(f, q.Z - D / 2 + 1.5f * q.SZ); return MathF.Min(f, 9); } }
    /// <summary>The same house with its front towards -z.</summary>
    internal Kind Turned() { var k = new Kind { Name = Name, W = W, D = D, H = H, Skins = Skins, Shops = Shops, Alone = Alone }; foreach (var b in Blocks) k.Blocks.Add(new(-b.X1, -b.Z1, -b.X0, -b.Z0, b.Y0, b.Y1, b.Rim)); foreach (var s in Stands) k.Stands.Add(s with { X = -s.X, Z = -s.Z, AX = -s.AX, AZ = -s.AZ, Turn = s.Turn + 2 & 3 }); return k; }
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

    /// <summary>The first shapes (0 to 4) are older and stretch to any size: House, Ruin and TownShapes know them by number.</summary>
    public const int First = 5; public static readonly Kind[] All = Make(); public static int Shapes => First + All.Length * 2;
    /// <summary>The kind of a shape number, turned as it stands; null for the first five.</summary>
    public static Kind Of(int shape) => shape < First ? null : turned[shape - First]; static readonly Kind[] turned = Pairs();
    static Kind[] Pairs() { var t = new Kind[All.Length * 2]; for (int i = 0; i < All.Length; i++) { t[2 * i] = All[i]; t[2 * i + 1] = All[i].Turned(); } return t; }
    public static int Shape(string name, bool back = false) { for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return First + 2 * i + (back ? 1 : 0); throw new ArgumentException(name); }
    /// <summary>Skin and seed in one number for the shaders; 32 more: no shops at street level.</summary>
    public static float Paint(in Building b) => b.Skin + b.Seed + (Of(b.Shape) is { Shops: false } ? 32 : 0);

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
            K("mercywing", 52, 32, new[] { 13 }, false, true).Add(-26, -16, 26, 16, 0, 2).At("mercy", 0, 5, 16, 0, 1, 1, 1, true).On("fan", -14, 0, 2).On("fan", -10, 0, 2).On("fan", 16, -6, 2).On("garden", 4, 2, 2).At("steps", 0, 0, 16),
            K("station", 78, 40, new[] { 14 }, false, true).Add(-39, -20, 39, -8, 0, 3).Add(-39, 8, 39, 20, 0, 3).Add(-39, -8, 39, 8, 0, 3, false).Add(-30, 8, -20, 18, 3, 11, false).On("vault", 0, 0, 3, 0, 78, 17, 32, true).On("pyramid", -25, 13, 11, 0, 10, 9, 10, true).At("clock", -25, 33.5f, 18, 0, 1.5f, 1.5f, 1, true).At("clock", -20, 33.5f, 13, 1, 1.5f, 1.5f, 1, true).At("clock", -30, 33.5f, 13, 3, 1.5f, 1.5f, 1, true).At("central", 8, 7.6f, 20, 0, 1.2f, 1.2f, 1, true).At("canopy", 8, 0, 20, 0, 1.6f, 1, 0.7f),
            K("school", 62, 36, new[] { 10 }, false, true).Add(-31, -18, 31, -6, 0, 3).Add(-31, -6, -19, 18, 0, 3).Add(19, -6, 31, 18, 0, 3).Add(-5, -6, 5, -2, 0, 3).Add(-4, -16, 4, -8, 3, 5, false).On("pyramid", 0, -12, 5, 0, 8.4f, 7, 8.4f, true).At("clock", 0, 15.7f, -8, 0, 0.8f, 0.8f, 1).At("school", 0, 8.4f, -2).At("steps", 0, 0, -2, 0, 1.2f).On("fan", -25, 4, 3).On("fan", 25, 0, 3).On("stairs", 14, -12, 3, 1),
            K("opera", 46, 31, new[] { 14 }, false, true).Add(-23, -15.5f, 23, 15.5f, 0, 4).Add(-11, -8.5f, 11, 11.5f, 4, 6, false).On("dome", 0, 1.5f, 6, 0, 21, 17, 21, true).At("pediment", 0, 9.4f, 18.5f, 0, 28, 6, 6.5f, true).At("podium", 0, 0, 18.7f, 0, 30, 0.8f, 6.4f, true).At("steps", 0, 0, 21.9f, 0, 4.2f, 1, 1)
                .At("column", -11.5f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", -7, 1, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", -2.4f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 2.4f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 7, 1, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("column", 11.5f, 0.75f, 19.3f, 0, 1.1f, 1.1f, 1.1f, true).At("opera", 0, 10.6f, 21.9f, 0, 1.1f, 1.1f, 1),
            K("needle", 30, 30, new[] { 12 }, false, true).Add(-15, -15, 15, 15, 0, 2).Add(-5, -5, 5, 5, 2, 38, false).On("saucer", 0, 0, 38, 0, 34, 12, 34, true).On("mast", 0, 0, 38, 0, 1.4f, 2, 1.4f, true).On("garden", -10, 9, 2).On("garden", 10, -9, 2).On("garden", 10, 9, 2),
            K("church", 20, 42, new[] { 14 }, false, true).Add(-10, -21, 10, 11, 0, 4, false).Add(-5, 11, 5, 21, 0, 9, false).On("gable", 0, -5, 4, 1, 32, 9, 20, true).On("spire", 0, 16, 9, 0, 10.6f, 26, 10.6f, true).At("clock", 0, 26, 21, 0, 0.9f, 0.9f, 1, true).At("steps", 0, 0, 21),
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
