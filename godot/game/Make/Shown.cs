using System.Linq;
using System;
using Godot;

namespace Deepmaw;

/// <summary>The bridge from things made by recipe (core/Make, which knows no engine) to meshes of the engine. The numbers are worked out on any thread (Work); only Build touches the engine.</summary>
public static class Shown
{
    /// <summary>One mesh as plain arrays, ready to be handed over.</summary>
    public sealed class Raw { public Vector3[] At, Normal; public Color[] Colour; public Vector2[] Grain, Print; public byte[] Kind, Part; public float[] Piece; public int[] Index; }
    /// <summary>All three levels of a thing. CUSTOM0: material, mark, piece, age; CUSTOM1: middle of its piece, and how light the piece is (0 to 1). CUSTOM2: number of the part, for the states (Fx/FxStates.cs).</summary>
    public static Raw[] Work(Making.Thing t, float age)
    {
        var (of, mid) = t.Pieces(); var heavy = new float[mid.Length]; for (int i = 0; i < of.Length; i++) heavy[of[i]] += t.Parts[i].Weight; var r = new Raw[3]; for (int l = 0; l < 3; l++)
        {
            var m = t.Draw(l).Baked(); int n = m.At.Count; var a = r[l] = new Raw { At = new Vector3[n], Normal = new Vector3[n], Colour = new Color[n], Grain = new Vector2[n], Print = new Vector2[n], Kind = new byte[n * 4], Part = new byte[n * 4], Piece = new float[n * 4], Index = m.Index.ToArray() };
            for (int i = 0; i < n; i++)
            {
                var p = m.At[i]; var q = m.Normal[i]; uint c = m.Colour[i]; int part = m.Of[i], k = of[part]; var g = mid[k]; a.At[i] = new(p.X, p.Y, p.Z); a.Normal[i] = new(q.X, q.Y, q.Z); a.Colour[i] = Color.Color8((byte)(c >> 16), (byte)(c >> 8), (byte)c); a.Grain[i] = new(m.Grain[i].U, m.Grain[i].V); a.Print[i] = new(m.Print[i].U, m.Print[i].V);
                a.Part[4 * i] = m.Part[i]; a.Kind[4 * i] = m.Look[i]; a.Kind[4 * i + 1] = m.Mark[i]; a.Kind[4 * i + 2] = (byte)Math.Min(255, k); a.Kind[4 * i + 3] = (byte)(255 * age); a.Piece[4 * i] = g.X; a.Piece[4 * i + 1] = g.Y; a.Piece[4 * i + 2] = g.Z; a.Piece[4 * i + 3] = 1 / (1 + 0.1f * heavy[k]);
            }
        }
        return r;
    }
    /// <summary>One mesh as it is, for the pieces of a broken thing (Fx/FxParts.cs): CUSTOM2 has the number of the piece, then that of the part.</summary>
    public static Raw Plain(Making.Mesh m, float age)
    {
        int n = m.At.Count; var a = new Raw { At = new Vector3[n], Normal = new Vector3[n], Colour = new Color[n], Grain = new Vector2[n], Print = new Vector2[n], Kind = new byte[n * 4], Part = new byte[n * 4], Piece = new float[n * 4], Index = m.Index.ToArray() };
        for (int i = 0; i < n; i++) { var p = m.At[i]; var q = m.Normal[i]; uint c = m.Colour[i]; a.At[i] = new(p.X, p.Y, p.Z); a.Normal[i] = new(q.X, q.Y, q.Z); a.Colour[i] = Color.Color8((byte)(c >> 16), (byte)(c >> 8), (byte)c); a.Grain[i] = new(m.Grain[i].U, m.Grain[i].V); a.Print[i] = new(m.Print[i].U, m.Print[i].V); a.Part[4 * i] = m.Part[i]; a.Part[4 * i + 1] = (byte)Math.Min(255, m.Of[i]); a.Kind[4 * i] = m.Look[i]; a.Kind[4 * i + 1] = m.Mark[i]; a.Kind[4 * i + 3] = (byte)(255 * age); } return a;
    }
    public static ArrayMesh Build(Raw r, Material mat)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = r.At; a[(int)Mesh.ArrayType.Normal] = r.Normal; a[(int)Mesh.ArrayType.Color] = r.Colour; a[(int)Mesh.ArrayType.TexUV] = r.Grain; a[(int)Mesh.ArrayType.TexUV2] = r.Print; a[(int)Mesh.ArrayType.Custom0] = r.Kind; a[(int)Mesh.ArrayType.Custom1] = r.Piece; a[(int)Mesh.ArrayType.Custom2] = r.Part; a[(int)Mesh.ArrayType.Index] = r.Index;
        long k0 = (long)Mesh.ArrayCustomFormat.Rgba8Unorm, k1 = (long)Mesh.ArrayCustomFormat.RgbaFloat; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((k0 << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (k1 << (int)Mesh.ArrayFormat.FormatCustom1Shift) | (k0 << (int)Mesh.ArrayFormat.FormatCustom2Shift))); m.SurfaceSetMaterial(0, mat); return m;
    }
    static ShaderMaterial skin;
    /// <summary>One material for everything that comes out of a recipe.</summary>
    public static ShaderMaterial Skin => skin ??= Surfaces.Mat("make/stuff", ("stuff_col", GD.Load<TextureLayered>("res://assets/make/stuff_col.webp")), ("stuff_nrm", GD.Load<TextureLayered>("res://assets/make/stuff_nrm.webp")), ("prints", GD.Load<Texture2D>("res://assets/make/prints.webp")));
}
