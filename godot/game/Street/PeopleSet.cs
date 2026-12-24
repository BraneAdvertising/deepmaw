using System;
using System.IO;
using System.Text;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The figures of the street as tools/port/people.py wrote them: meshes in three levels of detail whose points know their bones, and all movements in one picture (a layer for each figure, three points for each bone, a row for each moment).</summary>
public sealed class PeopleSet
{
    public const int Frames = 32, Civilians = 12, Police = 12, Fire = 13;
    public sealed class Figure { public string Name; public float Height, Walk, Run; public Mesh[] Levels; }
    /// <summary>Bodies of about a hundred triangles, one for each of Stand: for everybody far away and for the shadows.</summary>
    public readonly Mesh[] Dots = new Mesh[3];
    public readonly Figure[] All; public readonly Texture2DArray Moves; public static PeopleSet It => it ??= new PeopleSet(); static PeopleSet it;

    PeopleSet()
    {
        using var f = new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/street/people.bin"))); if (Encoding.ASCII.GetString(f.ReadBytes(4)) != "DMP1") throw new InvalidDataException("people.bin"); int n = f.ReadInt32(), levels = f.ReadInt32(); All = new Figure[n]; Moves = Pictures(n);
        for (int i = 0; i < n; i++)
        {
            var g = All[i] = new Figure { Name = Encoding.ASCII.GetString(f.ReadBytes(f.ReadInt32())), Height = f.ReadSingle(), Walk = f.ReadSingle(), Run = f.ReadSingle(), Levels = new Mesh[levels] };
            for (int l = 0; l < levels; l++) { int v = f.ReadInt32(), t = f.ReadInt32(); var m = Read(f, v, t); m.SurfaceSetMaterial(0, Surfaces.Mat("street/person", ("moves", Moves), ("figure", i), ("rough", l == 2))); g.Levels[l] = m; if (l == levels - 1 && Array.IndexOf(Stand, i) is >= 0 and var k) { Dots[k] = Rough(m, 0.17f); Dots[k].SurfaceSetMaterial(0, m.SurfaceGetMaterial(0)); } }
        }
    }
    static T[] Take<T>(BinaryReader f, int n) where T : struct { var b = f.ReadBytes(n * System.Runtime.InteropServices.Marshal.SizeOf<T>()); return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, T>(b).ToArray(); }
    static ArrayMesh Read(BinaryReader f, int v, int t)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = Take<Vector3>(f, v); a[(int)Mesh.ArrayType.Normal] = Take<Vector3>(f, v); var c = f.ReadBytes(v * 4); var col = new Color[v]; for (int i = 0; i < v; i++) col[i] = Color.Color8(c[4 * i], c[4 * i + 1], c[4 * i + 2], c[4 * i + 3]);
        a[(int)Mesh.ArrayType.Color] = col; a[(int)Mesh.ArrayType.Custom0] = f.ReadBytes(v * 4); a[(int)Mesh.ArrayType.Custom1] = f.ReadBytes(v * 4); a[(int)Mesh.ArrayType.Index] = Take<int>(f, t * 3);
        var m = new ArrayMesh(); long k = (long)Mesh.ArrayCustomFormat.Rgba8Unorm; m.Surface(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((k << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (k << (int)Mesh.ArrayFormat.FormatCustom1Shift))); m.CustomAabb = new Aabb(new(-1.2f, -0.2f, -1.2f), new(2.4f, 2.6f, 2.4f)); return m;
    }
    /// <summary>Points that share a cell of so many metres (and a bone) become one.</summary>
    static ArrayMesh Rough(ArrayMesh m, float cell)
    {
        var a = m.SurfaceGetArrays(0); var p = (Vector3[])a[(int)Mesh.ArrayType.Vertex]; var bone = (byte[])a[(int)Mesh.ArrayType.Custom0]; var ix = (int[])a[(int)Mesh.ArrayType.Index]; var first = new System.Collections.Generic.Dictionary<(int, int, int, int), int>(); var to = new int[p.Length];
        for (int i = 0; i < p.Length; i++) { var k = (Mathf.RoundToInt(p[i].X / cell), Mathf.RoundToInt(p[i].Y / (cell * 1.5f)), Mathf.RoundToInt(p[i].Z / cell), (int)bone[i * 4]); if (!first.TryGetValue(k, out to[i])) first[k] = to[i] = i; }
        var o = new System.Collections.Generic.List<int>(); var had = new System.Collections.Generic.HashSet<(int, int, int)>(); for (int t = 0; t < ix.Length; t += 3) { int x = to[ix[t]], y = to[ix[t + 1]], z = to[ix[t + 2]]; if (x == y || y == z || x == z) continue; int lo = Math.Min(x, Math.Min(y, z)), hi = Math.Max(x, Math.Max(y, z)); if (!had.Add((lo, x + y + z - lo - hi, hi))) continue; o.Add(x); o.Add(y); o.Add(z); }
        a[(int)Mesh.ArrayType.Index] = o.ToArray(); var r = new ArrayMesh(); long f = (long)Mesh.ArrayCustomFormat.Rgba8Unorm; r.Surface(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((f << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (f << (int)Mesh.ArrayFormat.FormatCustom1Shift))); r.CustomAabb = m.CustomAabb; GD.Print($"READY people: far body {o.Count / 3} triangles"); return r;
    }
    static Texture2DArray Pictures(int figures)
    {
        var b = Godot.FileAccess.GetFileAsBytes("res://assets/street/people_moves.bin"); int one = b.Length / figures, w = 17 * 3, h = one / (w * 8); var l = new Godot.Collections.Array<Image>(); for (int i = 0; i < figures; i++) l.Add(Image.CreateFromData(w, h, false, Image.Format.Rgbah, b.AsSpan(i * one, one).ToArray())); var t = new Texture2DArray(); t.CreateFromImages(l); return t;
    }
    /// <summary>The figures that stand for all far away, and for whom each stands.</summary>
    public static readonly int[] Stand = { 8, 5, 11 }; public static int Group(int figure) => figure is 5 or 6 ? 1 : figure is 10 or 11 ? 2 : 0;
    /// <summary>Which figure a person is, 0 to 9. Everybody in the game is grown up: whoever can be eaten, trampled or hurt is never a child (figures 10 and 11 are a second coat and a second office dress).</summary>
    public static int Of(int i) { uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (int)(h / 100 % 10); }
}
