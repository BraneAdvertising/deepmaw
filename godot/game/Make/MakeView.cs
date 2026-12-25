using System.Collections.Generic;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Meshes of core/Make as meshes of the engine, one material for all of them (shaders/make/thing.gdshader).</summary>
public static class MakeView
{
    static ShaderMaterial skin; static StandardMaterial3D clear;
    static readonly Dictionary<string, (int Pattern, float Strength)> Look = new() { ["wood"] = (1, 0.5f), ["plank"] = (1, 0.16f), ["brick"] = (2, 1), ["concrete"] = (3, 0.35f), ["stone"] = (3, 0.55f), ["plaster"] = (3, 0.16f), ["tile"] = (3, 0.35f), ["soil"] = (3, 0.6f), ["clay"] = (3, 0.2f), ["snow"] = (3, 0.08f), ["fur"] = (4, 0.5f), ["wool"] = (4, 0.35f), ["feather"] = (4, 0.22f), ["cloth"] = (5, 0.12f), ["card"] = (3, 0.12f), ["leather"] = (3, 0.25f), ["hide"] = (3, 0.3f), ["scale"] = (3, 0.14f), ["horn"] = (3, 0.14f), ["bread"] = (6, 0.4f), ["cake"] = (6, 0.25f), ["meat"] = (6, 0.4f), ["marble"] = (7, 0.4f), ["straw"] = (8, 0.6f), ["rope"] = (8, 0.4f), ["leaf"] = (3, 0.3f), ["iron"] = (3, 0.18f) };
    /// <summary>Make it once while loading, so that no shader is built in the middle of a game.</summary>
    public static ShaderMaterial Skin()
    {
        if (skin != null) return skin; var img = Image.CreateEmpty(Stuffs.All.Length, 1, false, Image.Format.Rgbaf); for (int i = 0; i < Stuffs.All.Length; i++) { var s = Stuffs.All[i]; var (p, k) = Look.GetValueOrDefault(s.Name, (0, 0)); img.SetPixel(i, 0, new Color(s.Rough, s.Metal, p / 16f, k)); }
        skin = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/make/thing.gdshader") }; skin.SetShaderParameter("stuffs", ImageTexture.CreateFromImage(img)); return skin;
    }
    public static StandardMaterial3D Clear() => clear ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    /// <param name="only">these parts; null: all</param> <param name="from">taken from every point: the middle of a piece</param>
    public static ArrayMesh Of(Making.Thing t, int level, float age = 0, float char_ = 0, HashSet<int> only = null, V from = default)
    {
        var m = t.Draw(level); int n = m.At.Count; var map = new int[n]; int k = 0; for (int i = 0; i < n; i++) map[i] = only == null || only.Contains(m.Part[i]) ? k++ : -1; if (k == 0) return null; var at = new Vector3[k]; var no = new Vector3[k]; var co = new Color[k]; var c0 = new float[4 * k]; var c1 = new float[4 * k]; float size = System.MathF.Max(0.02f, t.Size.Length) / 1.5f; size = Mathf.Pow(size, 0.8f);
        for (int i = 0; i < n; i++) { int j = map[i]; if (j < 0) continue; V p = m.At[i] - from, q = m.Normal[i]; at[j] = new(p.X, p.Y, p.Z); no[j] = new(q.X, q.Y, q.Z); uint c = m.Colour[i]; co[j] = new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, t.Parts[m.Part[i]].Clear ? 0.34f : t.Parts[m.Part[i]].Glow); c0[4 * j] = m.Look[i]; c0[4 * j + 1] = m.At[i].X; c0[4 * j + 2] = m.At[i].Y; c0[4 * j + 3] = m.At[i].Z; c1[4 * j] = age; c1[4 * j + 1] = char_; c1[4 * j + 2] = size; }
        var ix = new List<int>(m.Index.Count); var glass = new List<int>(); for (int i = 0; i < m.Index.Count; i += 3) if (map[m.Index[i]] >= 0) { var to = t.Parts[m.Part[m.Index[i]]].Clear ? glass : ix; to.Add(map[m.Index[i]]); to.Add(map[m.Index[i + 1]]); to.Add(map[m.Index[i + 2]]); } var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = at; a[(int)Godot.Mesh.ArrayType.Normal] = no; a[(int)Godot.Mesh.ArrayType.Color] = co; a[(int)Godot.Mesh.ArrayType.Custom0] = c0; a[(int)Godot.Mesh.ArrayType.Custom1] = c1; 
        long full = (long)Godot.Mesh.ArrayCustomFormat.RgbaFloat; var format = (Godot.Mesh.ArrayFormat)(full << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift | full << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift); var r = new ArrayMesh(); foreach (var (list, clear) in new[] { (ix, false), (glass, true) }) { if (list.Count == 0) continue; a[(int)Godot.Mesh.ArrayType.Index] = list.ToArray(); r.Surface(Godot.Mesh.PrimitiveType.Triangles, a, null, null, format); r.SurfaceSetMaterial(r.GetSurfaceCount() - 1, clear ? Clear() : Skin()); } return r;
    }
}
