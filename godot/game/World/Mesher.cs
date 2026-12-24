using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>Collects triangles with one extra colour of four floats (CUSTOM0) that the shaders read.</summary>
public sealed class Mesher
{
    readonly List<Vector3> _v = new(), _n = new(); readonly List<float> _c = new(); readonly List<Vector2> _uv = new(), _uv2 = new(); readonly List<int> _i = new(); public bool Uvs;
    public int Tris => _i.Count / 3;
    public int Vert(Vector3 p, Vector3 n, float a, float b, float c, float d, Vector2 uv = default, Vector2 uv2 = default) { _v.Add(p); _n.Add(n); _c.Add(a); _c.Add(b); _c.Add(c); _c.Add(d); _uv.Add(uv); _uv2.Add(uv2); return _v.Count - 1; }
    public void Tri(int a, int b, int c) { _i.Add(a); _i.Add(b); _i.Add(c); }
    /// <summary>Corner points in order round the face as seen from outside (clockwise, as the engine wants them).</summary>
    public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
    public ArrayMesh Done(Material m)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); a[(int)Mesh.ArrayType.Normal] = _n.ToArray(); a[(int)Mesh.ArrayType.Custom0] = _c.ToArray(); a[(int)Mesh.ArrayType.Index] = _i.ToArray();
        if (Uvs) { a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray(); }
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, m); return mesh;
    }
}

