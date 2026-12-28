using System;
using System.Collections.Generic;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Holds the rows of numbers of all things from recipes (core/Make/Pack.cs) in one float picture of the graphics card, so that one drawing program (shaders/make/all.gdshaderinc) can draw any of them. 16 bytes a point, 1 MB a page.</summary>
public static class Depot
{
    /// <summary>The first places stay empty for good: a thing that found no room points there, and the drawing program finds a part without seams (all.gdshaderinc).</summary>
    const int Empty = 16; const int Side = 256, Page = Side * Side; public const int Pages = 64;
    /// <summary>One thing in the depot. From: its place, -1: not there (yet).</summary>
    public sealed class Goods { public int From = -1, Length; public readonly (int First, int Solid, int Clear)[] Levels = new (int, int, int)[3]; public readonly int[] Triangles = new int[3]; /// <summary>half of its longest side, for the choice of the level</summary>
        public float Half; public string Name; public bool Has(int level) => From >= 0 && Triangles[level] > 0; }
    static readonly float[][] pages = new float[Pages][]; static readonly bool[] news = new bool[Pages]; static Texture2DArray rows; static readonly SortedList<int, int> free = new() { [Empty] = Page * Pages - Empty };   // place and length of the gaps
    static ShaderMaterial solid, clear;
    public static int Room => Page * Pages;
    public static int Used { get { lock (gate) { int n = Page * Pages; foreach (var g in free.Values) n -= g; return n; } } }
    static Image Blank(float[] f) { var b = new byte[Page * 16]; if (f != null) Buffer.BlockCopy(f, 0, b, 0, b.Length); return Image.CreateFromData(Side, Side, false, Image.Format.Rgbaf, b); }
/* the picture has as many pages as are needed, in steps of Step: all 64 are 64 MB on the card, and a match of Free Play fills 12 */
    static readonly int Step = Math.Max(1, (int)Main.ArgF("depot", 16)); static int layers;
    static Texture2DArray Rows { get { if (rows == null) Reserve(1); return rows; } }
    /// <summary>Room for so many pages. While a match loads, by who will make many things (Maker); growing later copies all that is there, some milliseconds.</summary>
    public static void Reserve(int most)
    {
        most = Math.Min(Pages, (most + Step - 1) / Step * Step); if (most <= layers) return; layers = most; var a = new Godot.Collections.Array<Image>(); for (int i = 0; i < layers; i++) { a.Add(Blank(pages[i])); news[i] = false; } rows ??= new Texture2DArray(); rows.CreateFromImages(a);
    }
    static readonly object gate = new();
    /// <summary>For tests (--fulldepot): as after many matches, only so much is left.</summary>
    public static void Fill(int left) { lock (gate) { int n = 0; foreach (var g in free.Values) n = Math.Max(n, g); if (n > left) { int at = 0; foreach (var (a, l) in free) if (l == n) at = a; free.Remove(at); free[at + n - left] = left; for (int g = at / Page; g < Pages; g++) pages[g] ??= new float[Page * 4]; } } }
    /// <summary>Puts a thing in, from any thread; the card gets it with the next Send, which is for the main thread alone. null: no room.</summary>
    public static Goods Add(Packed p, string name = null) { lock (gate) return Put(p, name); }
    static Goods Put(Packed p, string name)
    {
        int n = p.Length; foreach (var (at, room) in free) if (room >= n)
        {
            free.Remove(at); if (room > n) free[at + n] = room - n; for (int k = 0; k < n;) { int i = at + k, g = i / Page, o = i % Page, m = Math.Min(n - k, Page - o); Array.Copy(p.Row, 4 * k, pages[g] ??= new float[Page * 4], 4 * o, 4 * m); news[g] = true; k += m; }
            var r = new Goods { From = at, Length = n, Half = p.Long / 2, Name = name }; Array.Copy(p.Levels, r.Levels, 3); Array.Copy(p.Triangles, r.Triangles, 3); return r;
        }
        return null;
    }
    public static void Drop(Goods g) { lock (gate) Take(g); }
    static void Take(Goods g)
    {
        if (g == null || g.From < 0) return; int at = g.From, n = g.Length; g.From = -1; foreach (var (a, l) in free) { if (a + l == at) { free.Remove(a); at = a; n += l; break; } if (a > at) break; } if (free.TryGetValue(at + n, out int next)) { free.Remove(at + n); n += next; } free[at] = n;
    }
    /// <summary>Hands what is new to the card: at most so many pages now, a megabyte each. True: all of it is there.</summary>
    public static bool Send(int most = Pages) { lock (gate) { int top = 0; for (int i = 0; i < Pages; i++) if (news[i]) top = i + 1; Reserve(top); var t = Rows; for (int i = 0; i < Pages; i++) if (news[i]) { if (most-- <= 0) return false; t.UpdateLayer(Blank(pages[i]), i); news[i] = false; } return true; } }

    /// <summary>What the drawing program knows of each stuff: which kind of surface it has (matter() in all.gdshaderinc), how strong its marks are, its picture, what comes out where it is worn, and what the air makes of it (colour, how much).</summary>
    static (int Kind, float Strength, int Layer, float Often, float Relief, int Under, uint Patina, float Much) Look(string s) => s switch
    {
        "steel" => (1, 1, 3, 0.9f, 0.25f, 1, 0, 0), "zinc" => (1, 0, 3, 0.9f, 0.25f, 0, 0, 0), "aluminium" => (1, 0, 3, 0.9f, 0.2f, 0, 0, 0), "iron" => (2, 0, 3, 0.9f, 0.35f, 1, 0, 0), "paint" => (2, 0, -1, 1, 0, 1, 0, 0),
        "gold" => (1, 0, 3, 0.9f, 0.05f, 0, 0, 0), "silver" => (1, 0, 3, 0.9f, 0.05f, 0, 0x2a2826, 0), "copper" => (1, 0, 3, 0.9f, 0.1f, 0, 0x4fa58c, 1), "brass" => (1, 0, 3, 0.9f, 0.1f, 0, 0x5a4a1c, 0.5f), "bronze" => (1, 0, 3, 0.9f, 0.1f, 0, 0x3f7a66, 0.35f),
        "wood" => (3, 0, 0, 1.35f, 0.8f, 3, 0, 0), "plank" => (4, 0, 0, 1.35f, 0.6f, 2, 0, 0), "cloth" => (5, 0, 1, 3, 0.5f, 0, 0, 0), "wool" => (42, 0, -1, 1, 0, 0, 0, 0), "stone" => (6, 1, 2, 0.8f, 0.8f, 3, 0, 0), "concrete" => (6, 0.4f, 2, 0.8f, 0.8f, 3, 0, 0), "plaster" => (6, 0.12f, 2, 0.8f, 0.6f, 3, 0, 0), "tile" => (37, 0.2f, 2, 0.8f, 0.8f, 3, 0, 0), "nose" => (38, 0, -1, 1, 0, 0, 0, 0), "skin" => (39, 0, -1, 1, 0, 0, 0, 0), "eye" => (36, 0, -1, 1, 0, 0, 0, 0), "soil" => (6, 0.6f, 2, 0.8f, 0.8f, 0, 0, 0),
        "clay" => (17, 0, 2, 0.8f, 0.5f, 3, 0, 0), "china" => (18, 0, -1, 1, 0, 3, 0, 0), "snow" => (23, 0, -1, 1, 0, 0, 0, 0), "sand" => (24, 0, -1, 1, 0, 0, 0, 0), "rubber" => (7, 0, 4, 2.5f, 0.6f, 0, 0, 0), "leather" => (20, 0, 4, 2.5f, 0.5f, 3, 0, 0), "hide" => (46, 0, -1, 1, 0, 0, 0, 0), "chitin" => (47, 0, -1, 1, 0, 0, 0, 0) /* 41 to 47: the sea lane's skins, shaders/make/skins.gdshaderinc */, "plastic" => (31, 0, -1, 1, 0, 0, 0, 0),
        "glass" or "water" => (8, 0, -1, 1, 0, 0, 0, 0), "ice" => (21, 0, -1, 1, 0, 0, 0, 0), "diamond" => (22, 1, -1, 1, 0, 0, 0, 0), "crystal" or "jewel" => (22, 0, -1, 1, 0, 0, 0, 0), "brick" => (9, 1, 2, 0.8f, 0.5f, 3, 0, 0), "fur" => (41, 0, -1, 1, 0, 0, 0, 0), "hair" => (10, 0.5f, -1, 1, 0, 0, 0, 0), "plume" => (44, 0, -1, 1, 0, 0, 0, 0), "feather" => (43, 0, -1, 1, 0, 0, 0, 0), "scale" => (45, 0, -1, 1, 0, 0, 0, 0),
        "bread" => (11, 1, -1, 1, 0, 0, 0, 0), "cake" => (11, 0.4f, -1, 1, 0, 0, 0, 0), "meat" => (27, 0, -1, 1, 0, 0, 0, 0), "cheese" => (28, 0, -1, 1, 0, 0, 0, 0), "chocolate" => (29, 0, -1, 1, 0, 0, 0, 0), "marble" => (12, 1, -1, 1, 0, 3, 0, 0), "rope" => (35, 0.5f, -1, 1, 0, 0, 0, 0), "straw" => (13, 0.5f, -1, 1, 0, 0, 0, 0), "hull" => (33, 0, -1, 1, 0, 1, 0, 0), "lacquer" => (31, 0, -1, 1, 0, 2, 0, 0), "leaf" => (34, 0, -1, 1, 0, 0, 0, 0), "fruit" => (14, 0, -1, 1, 0, 0, 0, 0), "light" => (15, 0, -1, 1, 0, 0, 0, 0),
        "paper" => (16, 0, -1, 1, 0, 0, 0, 0), "card" => (30, 0, 1, 3, 0.1f, 0, 0, 0), "wax" => (32, 0, -1, 1, 0, 0, 0, 0), _ => (0, 0, -1, 1, 0, 0, 0, 0)
    };
    static ShaderMaterial Mat(string shader)
    {
        var all = Stuffs.All; var img = Image.CreateEmpty(all.Length, 3, false, Image.Format.Rgbaf); for (int i = 0; i < all.Length; i++) { var k = Look(all[i].Name); img.SetPixel(i, 0, new Color(all[i].Rough, k.Kind == 2 ? 0 : all[i].Metal, k.Kind, k.Strength)); img.SetPixel(i, 1, new Color(k.Layer, k.Often, k.Relief, k.Under)); var p = Color.Color8((byte)(k.Patina >> 16), (byte)(k.Patina >> 8), (byte)k.Patina).SrgbToLinear(); img.SetPixel(i, 2, new Color(p.R, p.G, p.B, k.Much)); }
        return Surfaces.Mat(shader, ("rows", Rows), ("stuffs", ImageTexture.CreateFromImage(img)), ("stuff_col", GD.Load<TextureLayered>("res://assets/make/stuff_col.webp")), ("stuff_nrm", GD.Load<TextureLayered>("res://assets/make/stuff_nrm.webp")), ("prints", GD.Load<Texture2D>("res://assets/make/prints.webp")));
    }
    static ShaderMaterial plain, plainClear; /// <summary>For ordinary meshes (MakeView).</summary>
    public static ShaderMaterial Plain => plain ??= Mat("make/plain"); public static ShaderMaterial PlainClear => plainClear ??= Mat("make/plain_clear");
    public static ShaderMaterial Solid => solid ??= Mat("make/all"); public static ShaderMaterial Clear => clear ??= Mat("make/clear");
    static ArrayMesh bundle;
    /// <summary>96 triangles without a place: the drawing program knows it.</summary>
    public static ArrayMesh Bundle { get { if (bundle != null) return bundle; int n = Packed.Bundle * 3; var at = new Vector3[n]; for (int i = 0; i < n; i++) at[i] = new(i % 3, i / 3 % 7, i); var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = at; bundle = new ArrayMesh(); bundle.Surface(Godot.Mesh.PrimitiveType.Triangles, a); return bundle; } }
}
