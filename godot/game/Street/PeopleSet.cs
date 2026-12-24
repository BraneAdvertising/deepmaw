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
    public readonly Figure[] All; public readonly Texture2DArray Moves; public static PeopleSet It => it ??= new PeopleSet(); static PeopleSet it;

    PeopleSet()
    {
        using var f = new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/street/people.bin"))); if (Encoding.ASCII.GetString(f.ReadBytes(4)) != "DMP1") throw new InvalidDataException("people.bin"); int n = f.ReadInt32(), levels = f.ReadInt32(); All = new Figure[n]; Moves = Pictures(n);
        for (int i = 0; i < n; i++)
        {
            var g = All[i] = new Figure { Name = Encoding.ASCII.GetString(f.ReadBytes(f.ReadInt32())), Height = f.ReadSingle(), Walk = f.ReadSingle(), Run = f.ReadSingle(), Levels = new Mesh[levels] };
            for (int l = 0; l < levels; l++) { int v = f.ReadInt32(), t = f.ReadInt32(); var m = Read(f, v, t); m.SurfaceSetMaterial(0, Surfaces.Mat("street/person", ("moves", Moves), ("figure", i), ("rough", l == 2))); g.Levels[l] = m; }
        }
    }
    static T[] Take<T>(BinaryReader f, int n) where T : struct { var b = f.ReadBytes(n * System.Runtime.InteropServices.Marshal.SizeOf<T>()); return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, T>(b).ToArray(); }
    static ArrayMesh Read(BinaryReader f, int v, int t)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = Take<Vector3>(f, v); a[(int)Mesh.ArrayType.Normal] = Take<Vector3>(f, v); var c = f.ReadBytes(v * 4); var col = new Color[v]; for (int i = 0; i < v; i++) col[i] = Color.Color8(c[4 * i], c[4 * i + 1], c[4 * i + 2], c[4 * i + 3]);
        a[(int)Mesh.ArrayType.Color] = col; a[(int)Mesh.ArrayType.Custom0] = f.ReadBytes(v * 4); a[(int)Mesh.ArrayType.Custom1] = f.ReadBytes(v * 4); a[(int)Mesh.ArrayType.Index] = Take<int>(f, t * 3);
        var m = new ArrayMesh(); long k = (long)Mesh.ArrayCustomFormat.Rgba8Unorm; m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((k << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (k << (int)Mesh.ArrayFormat.FormatCustom1Shift))); m.CustomAabb = new Aabb(new(-1.2f, -0.2f, -1.2f), new(2.4f, 2.6f, 2.4f)); return m;
    }
    static Texture2DArray Pictures(int figures)
    {
        var b = Godot.FileAccess.GetFileAsBytes("res://assets/street/people_moves.bin"); int one = b.Length / figures, w = 17 * 3, h = one / (w * 8); var l = new Godot.Collections.Array<Image>(); for (int i = 0; i < figures; i++) l.Add(Image.CreateFromData(w, h, false, Image.Format.Rgbah, b.AsSpan(i * one, one).ToArray())); var t = new Texture2DArray(); t.CreateFromImages(l); return t;
    }
    /// <summary>The figures that stand for all far away, and for whom each stands.</summary>
    public static readonly int[] Stand = { 8, 5, 11 }; public static int Group(int figure) => figure is 5 or 6 ? 1 : figure is 10 or 11 ? 2 : 0;
    /// <summary>Which figure a person is: two in twenty-five are children.</summary>
    public static int Of(int i) { uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; int k = (int)(h % 100); return k < 8 ? 10 + (k & 1) : (int)(h / 100 % 10); }
}
