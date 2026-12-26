using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>
/// Moves the parts of a thing each on its own, whatever surface it wears: the program of the surface gets a twin with one line more, in which every point goes along with its part (CUSTOM2.r: the number of the part). One mesh, one drawing, no change in the surface's own file, and nothing it costs while no part moves.
/// The twins are made while the game loads (Twin) and lent out for as long as something moves.
/// </summary>
public static class Moved
{
    public const int Most = 256; const string Uniform = "\nuniform vec4 moved_[768];\n";
    const string Line = "\n{ int k_ = 3 * int(CUSTOM2.r * 255.0 + 0.5); vec4 x_ = moved_[k_], y_ = moved_[k_ + 1], z_ = moved_[k_ + 2]; vec4 p_ = vec4(VERTEX, 1.0); VERTEX = vec3(dot(x_, p_), dot(y_, p_), dot(z_, p_)); vec3 n_ = vec3(dot(x_.xyz, NORMAL), dot(y_.xyz, NORMAL), dot(z_.xyz, NORMAL)); if (dot(n_, n_) > 1e-12) NORMAL = normalize(n_); }\n\t";
    static readonly Dictionary<Material, Stack<ShaderMaterial>> pool = new(); static readonly Dictionary<Shader, Shader> twins = new(); static Shader clear;
    /// <summary>How the numbers of a part are kept: three rows of a matrix.</summary>
    public static void Put(Vector4[] to, int k, in Transform3D t) { to[3 * k] = new(t.Basis.Row0.X, t.Basis.Row0.Y, t.Basis.Row0.Z, t.Origin.X); to[3 * k + 1] = new(t.Basis.Row1.X, t.Basis.Row1.Y, t.Basis.Row1.Z, t.Origin.Y); to[3 * k + 2] = new(t.Basis.Row2.X, t.Basis.Row2.Y, t.Basis.Row2.Z, t.Origin.Z); }
    /// <summary>A program whose includes are found from anywhere: the twin has no place of its own from which a way could start.</summary>
    static string Whole(string code, string path) => System.Text.RegularExpressions.Regex.Replace(code, "#include \"(?!res://)([^\"]+)\"", m => $"#include \"{(path.GetBaseDir() + "/" + m.Groups[1].Value).SimplifyPath()}\"");
    /// <summary>The program with the line in it: before the ground is bent, or else at the end of vertex().</summary>
    public static Shader Twin(Shader s)
    {
        if (twins.TryGetValue(s, out var t)) return t; string c = Whole(s.Code, s.ResourcePath); if (!c.Contains("void vertex()", StringComparison.Ordinal) && !c.Contains("void fragment()", StringComparison.Ordinal)) c = System.Text.RegularExpressions.Regex.Replace(c, "#include \"([^\"]+)\"", m => GD.Load<ShaderInclude>(m.Groups[1].Value) is { } inc && inc.Code.Contains("void fragment()", StringComparison.Ordinal) ? Whole(inc.Code, m.Groups[1].Value) : m.Value); /* the program itself stands in a file it only includes (make/plain) */
        int v = c.IndexOf("void vertex()", StringComparison.Ordinal); if (v < 0) { v = c.IndexOf("void fragment()", StringComparison.Ordinal); c = c[..v] + Uniform + "void vertex() {" + Line + "}\n" + c[v..]; }
        else { /* there may be two, one of them left out by #ifdef: each gets the line, and the numbers stand before both */ int first = c.IndexOf(';', Math.Max(0, c.IndexOf("shader_type", StringComparison.Ordinal))) + 1, modes = c.IndexOf("render_mode", StringComparison.Ordinal); if (modes >= 0) first = Math.Max(first, c.IndexOf(';', modes) + 1); while (v >= 0) { int open = c.IndexOf('{', v), end = open, deep = 0; for (; end < c.Length; end++) { if (c[end] == '{') deep++; else if (c[end] == '}' && --deep == 0) break; } int at = c.IndexOf("VERTEX = bend(", open, end - open, StringComparison.Ordinal); if (at < 0) at = end; c = c[..at] + Line + c[at..]; v = c.IndexOf("void vertex()", end + Line.Length, StringComparison.Ordinal); } c = c[..first] + Uniform + c[first..]; }
        return twins[s] = new Shader { Code = c };
    }
    /// <summary>A twin of a surface; give it back with Return.</summary>
    public static ShaderMaterial Lend(Material m)
    {
        if (pool.TryGetValue(m, out var free) && free.Count > 0) return free.Pop(); var from = m as ShaderMaterial; clear ??= GD.Load<Shader>("res://shaders/fx/clear.gdshader"); var o = new ShaderMaterial { Shader = Twin(from?.Shader ?? clear), RenderPriority = m.RenderPriority };
        if (from != null) foreach (var u in from.Shader.GetShaderUniformList()) { string n = (string)u.AsGodotDictionary()["name"]; var val = from.GetShaderParameter(n); if (val.VariantType != Variant.Type.Nil) o.SetShaderParameter(n, val); } return o;
    }
    public static void Return(Material of, ShaderMaterial twin) { if (!pool.TryGetValue(of, out var free)) pool[of] = free = new(); free.Push(twin); }
    /// <summary>So many twins of a surface now, while there is time.</summary>
    public static void Stock(Material m, int n) { var l = new List<ShaderMaterial>(); for (int i = 0; i < n; i++) l.Add(Lend(m)); foreach (var t in l) Return(m, t); }
    /// <summary>One thing whose parts move.</summary>
    public sealed class One
    {
        readonly MeshInstance3D node; readonly List<(Material Own, ShaderMaterial Twin, Material Before)> worn = new(); readonly Aabb box; public readonly Vector4[] Rows; /* what it wears over it, moved the same way */ public ShaderMaterial Coat; static readonly StringName name = "moved_";
        public One(MeshInstance3D node, int parts, Aabb room)
        {
            this.node = node; box = node.CustomAabb; node.CustomAabb = room; Rows = new Vector4[3 * parts]; for (int i = 0; i < parts; i++) Put(Rows, i, Transform3D.Identity); for (int i = 0; i < node.Mesh.GetSurfaceCount(); i++) { var before = node.GetSurfaceOverrideMaterial(i); var own = before ?? node.Mesh.SurfaceGetMaterial(i); if (own == null) continue; var t = Lend(own); worn.Add((own, t, before)); node.SetSurfaceOverrideMaterial(i, t); }
        }
        public void Show() { foreach (var w in worn) w.Twin.SetShaderParameter(name, Rows); Coat?.SetShaderParameter(name, Rows); }
        /// <summary>Wears its own surface again.</summary>
        public void End() { bool lives = GodotObject.IsInstanceValid(node); if (lives) node.CustomAabb = box; for (int i = 0; i < worn.Count; i++) { if (lives) node.SetSurfaceOverrideMaterial(i, worn[i].Before); Return(worn[i].Own, worn[i].Twin); } worn.Clear(); }
    }
}
