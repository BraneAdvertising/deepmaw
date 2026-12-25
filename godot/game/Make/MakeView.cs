using System.Collections.Generic;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Meshes of core/Make as meshes of the engine, one material for all of them (shaders/make/thing.gdshader).</summary>
public static class MakeView
{
    static ShaderMaterial skin; static StandardMaterial3D clear;
    static readonly Dictionary<string, (int Pattern, float Strength)> Look = new() { ["wood"] = (1, 0.5f), ["plank"] = (1, 0.16f), ["brick"] = (2, 1), ["concrete"] = (3, 0.35f), ["stone"] = (3, 0.55f), ["plaster"] = (3, 0.16f), ["tile"] = (3, 0.35f), ["soil"] = (3, 0.6f), ["clay"] = (3, 0.2f), ["snow"] = (3, 0.08f), ["fur"] = (9, 0), ["wool"] = (10, 0), ["feather"] = (11, 0), ["plume"] = (12, 0), ["scale"] = (13, 0), ["hide"] = (14, 0), ["chitin"] = (15, 0) /* 9 and on: skins.gdshaderinc */, ["hair"] = (4, 0.5f), ["cloth"] = (5, 0.12f), ["card"] = (3, 0.12f), ["leather"] = (3, 0.25f), ["horn"] = (3, 0.14f), ["bread"] = (6, 0.4f), ["cake"] = (6, 0.25f), ["meat"] = (6, 0.4f), ["marble"] = (7, 0.4f), ["straw"] = (8, 0.6f), ["rope"] = (8, 0.4f), ["leaf"] = (3, 0.3f), ["iron"] = (3, 0.18f) };
    /// <summary>Make it once while loading, so that no shader is built in the middle of a game.</summary>
    public static ShaderMaterial Skin()
    {
        if (skin != null) return skin; var img = Image.CreateEmpty(Stuffs.All.Length, 1, false, Image.Format.Rgbaf); for (int i = 0; i < Stuffs.All.Length; i++) { var s = Stuffs.All[i]; var (p, k) = Look.GetValueOrDefault(s.Name, (0, 0)); img.SetPixel(i, 0, new Color(s.Rough, s.Metal, p / 16f, k)); }
        skin = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/make/thing.gdshader") }; skin.SetShaderParameter("stuffs", ImageTexture.CreateFromImage(img)); return skin;
    }
    public static StandardMaterial3D Clear() => clear ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    /// <summary>A mesh as plain arrays: worked out on any thread, handed over in the picture.</summary>
    public sealed class Raw { public Vector3[] At, Normal; public Color[] Colour; public float[] C0, C1; public Vector2[] Coat; public byte[] Part; public int[] Solid, Glass; /* of a living thing that shall move: four a point */ public int[] Bones; public float[] Weights; }
    /// <param name="only">these parts; null: all</param> <param name="from">taken from every point: the middle of a piece</param> <param name="fire">blackens what has burnt</param>
    public static ArrayMesh Of(Making.Thing t, int level, float age = 0, float char_ = 0, HashSet<int> only = null, V from = default, Fire fire = null) => Build(Work(t, level, age, char_, only, from, fire));
    public static Raw Work(Making.Thing t, int level, float age = 0, float char_ = 0, HashSet<int> only = null, V from = default, Fire fire = null, bool bones = false)
    {
        var m = t.Draw(level); int n = m.At.Count; var map = new int[n]; int k = 0; for (int i = 0; i < n; i++) map[i] = only == null || only.Contains(m.Of[i]) ? k++ : -1; if (k == 0) return null; var r = new Raw { At = new Vector3[k], Normal = new Vector3[k], Colour = new Color[k], C0 = new float[4 * k], C1 = new float[4 * k], Coat = new Vector2[k], Part = new byte[4 * k] }; float size = Mathf.Pow(System.MathF.Max(0.02f, t.Size.Length) / 1.5f, 0.8f);
        for (int i = 0; i < n; i++) { int j = map[i]; if (j < 0) continue; int part = m.Of[i]; V p = m.At[i] - from, q = m.Normal[i]; r.At[j] = new(p.X, p.Y, p.Z); r.Normal[j] = new(q.X, q.Y, q.Z); uint c = m.Colour[i]; r.Colour[j] = new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, t.Parts[part].Clear ? 0.34f : t.Parts[part].Glow); r.Part[4 * j] = (byte)System.Math.Min(part, 255); r.C0[4 * j] = m.Look[i]; r.C0[4 * j + 1] = m.At[i].X; r.C0[4 * j + 2] = m.At[i].Y; r.C0[4 * j + 3] = m.At[i].Z; r.C1[4 * j] = age; r.C1[4 * j + 1] = fire != null ? System.MathF.Min(1, 1.6f * fire.Burnt(part)) : char_; r.C1[4 * j + 2] = size; r.Coat[j] = m.Mark[i] == 0 ? new(m.Print[i].U, m.Print[i].V) : new(-1, -1); }
        if (bones && only == null && t.Alive is { } beast) { var bind = beast.Bind(m); r.Bones = new int[4 * n]; r.Weights = new float[4 * n]; for (int i = 0; i < n; i++) { r.Bones[4 * i] = m.Of[i]; r.Bones[4 * i + 1] = bind[i].Other; r.Weights[4 * i] = 1 - bind[i].Share; r.Weights[4 * i + 1] = bind[i].Share; } }
        var ix = new List<int>(m.Index.Count); var glass = new List<int>(); for (int i = 0; i < m.Index.Count; i += 3) if (map[m.Index[i]] >= 0) { var to = t.Parts[m.Of[m.Index[i]]].Clear ? glass : ix; to.Add(map[m.Index[i]]); to.Add(map[m.Index[i + 1]]); to.Add(map[m.Index[i + 2]]); } r.Solid = ix.ToArray(); r.Glass = glass.ToArray(); return r;
    }
    /// <summary>A mesh broken into so many shards by which of some places each face lies nearest to; each with its own middle.</summary>
    public static System.Collections.Generic.List<(Raw, Vector3 Middle, Vector3 Half)> Shards(Raw r, int n, uint seed)
    {
        var o = new List<(Raw, Vector3, Vector3)>(); var all = new List<(int[] Tri, bool Glass)>(); foreach (var (list, glass) in new[] { (r.Solid, false), (r.Glass, true) }) for (int i = 0; i < list.Length; i += 3) all.Add((new[] { list[i], list[i + 1], list[i + 2] }, glass)); if (all.Count == 0) return o; var g = new Dice(seed); var at = new Vector3[n]; for (int i = 0; i < n; i++) at[i] = r.At[all[g.Of(all.Count)].Tri[0]]; var by = new List<(int[] Tri, bool Glass)>[n]; for (int i = 0; i < n; i++) by[i] = new(); foreach (var t in all) { var c = (r.At[t.Tri[0]] + r.At[t.Tri[1]] + r.At[t.Tri[2]]) / 3; int who = 0; float least = 1e9f; for (int i = 0; i < n; i++) { float d = c.DistanceSquaredTo(at[i]); if (d < least) { least = d; who = i; } } by[who].Add(t); }
        foreach (var l in by) { if (l.Count == 0) continue; Vector3 lo = new(1e9f, 1e9f, 1e9f), hi = -lo; var a = new List<int>(); var b = new List<int>(); foreach (var (t, glass) in l) foreach (int i in t) { lo = lo.Min(r.At[i]); hi = hi.Max(r.At[i]); (glass ? b : a).Add(i); } o.Add((new Raw { At = r.At, Normal = r.Normal, Colour = r.Colour, C0 = r.C0, C1 = r.C1, Coat = r.Coat, Part = r.Part, Solid = a.ToArray(), Glass = b.ToArray() }, (lo + hi) / 2, (hi - lo) / 2)); } return o;
    }
    public static ArrayMesh Build(Raw r)
    {
        if (r == null) return null; var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = r.At; a[(int)Godot.Mesh.ArrayType.Normal] = r.Normal; a[(int)Godot.Mesh.ArrayType.Color] = r.Colour; a[(int)Godot.Mesh.ArrayType.Custom0] = r.C0; a[(int)Godot.Mesh.ArrayType.Custom1] = r.C1; a[(int)Godot.Mesh.ArrayType.TexUV] = r.Coat; /* the pattern of a coat, or -1 */ a[(int)Godot.Mesh.ArrayType.Custom2] = r.Part; /* for the coat of Fx/FxStates.cs */ long full = (long)Godot.Mesh.ArrayCustomFormat.RgbaFloat; var format = (Godot.Mesh.ArrayFormat)(full << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift | full << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift | (long)Godot.Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Godot.Mesh.ArrayFormat.FormatCustom2Shift);
        if (r.Bones != null) { a[(int)Godot.Mesh.ArrayType.Bones] = r.Bones; a[(int)Godot.Mesh.ArrayType.Weights] = r.Weights; } var o = new ArrayMesh(); foreach (var (list, clear) in new[] { (r.Solid, false), (r.Glass, true) }) { if (list.Length == 0) continue; a[(int)Godot.Mesh.ArrayType.Index] = list; o.Surface(Godot.Mesh.PrimitiveType.Triangles, a, null, null, format); o.SurfaceSetMaterial(o.GetSurfaceCount() - 1, clear ? Clear() : Skin()); } return o;
    }
}
