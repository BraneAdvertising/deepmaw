using System;
using System.Collections.Generic;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Holds the rows of numbers of all things from recipes (core/Make/Pack.cs) in one float picture of the graphics card, so that one drawing program (shaders/make/all.gdshaderinc) can draw any of them. 16 bytes a point, 1 MB a page.</summary>
public static class Depot
{
    const int Side = 256, Page = Side * Side; public const int Pages = 64;
    /// <summary>One thing in the depot. From: its place, -1: not there (yet).</summary>
    public sealed class Goods { public int From = -1, Length; public readonly (int First, int Solid, int Clear)[] Levels = new (int, int, int)[3]; public readonly int[] Triangles = new int[3]; /// <summary>half of its longest side, for the choice of the level</summary>
        public float Half; public string Name; public bool Has(int level) => From >= 0 && Triangles[level] > 0; }
    static readonly float[][] pages = new float[Pages][]; static readonly bool[] news = new bool[Pages]; static Texture2DArray rows; static readonly SortedList<int, int> free = new() { [1] = Page * Pages - 1 };   // place and length of the gaps; place 0 stays empty
    static ShaderMaterial solid, clear;
    public static int Used { get { int n = Page * Pages; foreach (var g in free.Values) n -= g; return n; } }
    static Image Blank(float[] f) { var b = new byte[Page * 16]; if (f != null) Buffer.BlockCopy(f, 0, b, 0, b.Length); return Image.CreateFromData(Side, Side, false, Image.Format.Rgbaf, b); }
    static Texture2DArray Rows { get { if (rows != null) return rows; var a = new Godot.Collections.Array<Image>(); for (int i = 0; i < Pages; i++) a.Add(Blank(null)); rows = new Texture2DArray(); rows.CreateFromImages(a); return rows; } }
    /// <summary>Puts a thing in, main thread; the card gets it with the next Send. null: no room.</summary>
    public static Goods Add(Packed p, string name = null)
    {
        int n = p.Length; foreach (var (at, room) in free) if (room >= n)
        {
            free.Remove(at); if (room > n) free[at + n] = room - n; for (int k = 0; k < n;) { int i = at + k, g = i / Page, o = i % Page, m = Math.Min(n - k, Page - o); Array.Copy(p.Row, 4 * k, pages[g] ??= new float[Page * 4], 4 * o, 4 * m); news[g] = true; k += m; }
            var r = new Goods { From = at, Length = n, Half = p.Long / 2, Name = name }; Array.Copy(p.Levels, r.Levels, 3); Array.Copy(p.Triangles, r.Triangles, 3); return r;
        }
        return null;
    }
    public static void Drop(Goods g)
    {
        if (g == null || g.From < 0) return; int at = g.From, n = g.Length; g.From = -1; foreach (var (a, l) in free) { if (a + l == at) { free.Remove(a); at = a; n += l; break; } if (a > at) break; } if (free.TryGetValue(at + n, out int next)) { free.Remove(at + n); n += next; } free[at] = n;
    }
    /// <summary>Hands what is new to the card: at most so many pages now, a megabyte each. True: all of it is there.</summary>
    public static bool Send(int most = Pages) { var t = Rows; for (int i = 0; i < Pages; i++) if (news[i]) { if (most-- <= 0) return false; t.UpdateLayer(Blank(pages[i]), i); news[i] = false; } return true; }

    /// <summary>What the drawing program knows of each stuff: how it shines, which kind of surface it has, what comes out where it is worn.</summary>
    static (int Kind, float Strength, int Layer, float Often, float Relief, int Under) Look(string s) => s switch
    {
        "steel" => (1, 0, 3, 0.9f, 0.25f, 1), "zinc" => (1, 0, 3, 0.9f, 0.25f, 0), "aluminium" => (1, 0, 3, 0.9f, 0.2f, 0), "iron" => (2, 0, 3, 0.9f, 0.35f, 1), "paint" => (2, 0, -1, 1, 0, 1), "gold" or "silver" or "copper" or "brass" or "bronze" => (1, 0, 3, 0.9f, 0.1f, 0),
        "wood" => (3, 0, 0, 1.35f, 0.8f, 3), "plank" => (4, 0, 0, 1.35f, 0.6f, 2), "cloth" => (5, 0, 1, 3, 0.5f, 0), "concrete" or "stone" or "plaster" or "tile" or "clay" or "soil" or "snow" => (6, 0, 2, 0.8f, s == "snow" ? 0.2f : 0.8f, 3), "rubber" or "leather" => (7, 0, 4, 2.5f, 0.6f, 0), "plastic" => (7, 0, 4, 2.5f, 0.12f, 3),
        "glass" or "china" or "ice" or "water" or "jewel" or "eye" => (8, 0, -1, 1, 0, 0), "brick" => (9, 1, 2, 0.8f, 0.5f, 3), "fur" => (21, 0, -1, 1, 0, 0), "wool" => (22, 0, -1, 1, 0, 0), "feather" => (23, 0, -1, 1, 0, 0), "plume" => (24, 0, -1, 1, 0, 0), "scale" => (25, 0, -1, 1, 0, 0), "hide" => (26, 0, -1, 1, 0, 0), "chitin" => (27, 0, -1, 1, 0, 0), /* shaders/make/skins.gdshaderinc */ "hair" => (10, 0.5f, -1, 1, 0, 0), "bread" or "meat" => (11, 0.4f, -1, 1, 0, 0), "cake" => (11, 0.25f, -1, 1, 0, 0), "marble" => (12, 0.35f, -1, 1, 0, 3), "straw" or "rope" => (13, 0.5f, -1, 1, 0, 0), "leaf" or "fruit" => (14, 0, -1, 1, 0, 0), "light" => (15, 0, -1, 1, 0, 0), "paper" or "card" => (16, 0, 1, 3, 0.1f, 0), _ => (0, 0, -1, 1, 0, 0)
    };
    static ShaderMaterial Mat(string shader)
    {
        var all = Stuffs.All; var img = Image.CreateEmpty(all.Length, 2, false, Image.Format.Rgbaf); for (int i = 0; i < all.Length; i++) { var k = Look(all[i].Name); img.SetPixel(i, 0, new Color(all[i].Rough, k.Kind == 2 ? 0 : all[i].Metal, k.Kind, k.Strength)); img.SetPixel(i, 1, new Color(k.Layer, k.Often, k.Relief, k.Under)); }
        return Surfaces.Mat(shader, ("rows", Rows), ("stuffs", ImageTexture.CreateFromImage(img)), ("stuff_col", GD.Load<TextureLayered>("res://assets/make/stuff_col.webp")), ("stuff_nrm", GD.Load<TextureLayered>("res://assets/make/stuff_nrm.webp")), ("prints", GD.Load<Texture2D>("res://assets/make/prints.webp")));
    }
    public static ShaderMaterial Solid => solid ??= Mat("make/all"); public static ShaderMaterial Clear => clear ??= Mat("make/clear");
    static ArrayMesh bundle;
    /// <summary>96 triangles without a place: the drawing program knows it.</summary>
    public static ArrayMesh Bundle { get { if (bundle != null) return bundle; int n = Packed.Bundle * 3; var at = new Vector3[n]; for (int i = 0; i < n; i++) at[i] = new(i % 3, i / 3 % 7, i); var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = at; bundle = new ArrayMesh(); bundle.Surface(Godot.Mesh.PrimitiveType.Triangles, a); return bundle; } }
}
