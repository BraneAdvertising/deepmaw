using System.Collections.Generic;
using System.Linq;
using Making;
using Godot;

namespace Deepmaw;

/// <summary>The plants of core/Make/Plant.cs as meshes of the engine, built once at the start. The four numbers of each corner go to shaders/plants/plant.gdshader in CUSTOM0.</summary>
public sealed class PlantMeshes
{
    readonly Plant p; PlantMeshes(Plant q) { p = q; }
    public int Triangles => p.Triangles;
    public ArrayMesh Mesh()
    {
        int all = p.Points.Count; var at = new Dictionary<(V, V, V, (float, float, float, float), (float, float), (V, float)), int>(all); var ix = new int[all]; var keep = new List<int>(all);
        for (int i = 0; i < all; i++) { var key = (p.Points[i], p.Normals[i], p.Colours[i], p.Extra[i], p.Step[i], p.Along[i]); if (!at.TryGetValue(key, out int j)) { at[key] = j = keep.Count; keep.Add(i); } ix[i] = j; }
        static Vector3 At(V v) => new(v.X, v.Y, v.Z);
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = keep.Select(i => At(p.Points[i])).ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = keep.Select(i => At(p.Normals[i])).ToArray(); a[(int)Godot.Mesh.ArrayType.Color] = keep.Select(i => new Color(p.Colours[i].X, p.Colours[i].Y, p.Colours[i].Z)).ToArray();
        a[(int)Godot.Mesh.ArrayType.Custom0] = keep.SelectMany(i => new[] { p.Extra[i].X, p.Extra[i].Y, p.Extra[i].Z, p.Extra[i].W }).ToArray(); a[(int)Godot.Mesh.ArrayType.TexUV] = keep.Select(i => new Vector2(p.Step[i].Grow, p.Step[i].At)).ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = ix;
        a[(int)Godot.Mesh.ArrayType.Custom1] = keep.SelectMany(i => new[] { p.Along[i].Way.X, p.Along[i].Way.Y, p.Along[i].Way.Z, p.Along[i].Out }).ToArray(); var m = new ArrayMesh(); m.Surface(Godot.Mesh.PrimitiveType.Triangles, a, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift | (long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift)); return m;
    }
    /// <summary>A plant of a dozen to thirty triangles for where it is lower than about a dozen points of the picture. 0 fir, 1 oak, 2 birch, 3 bush, 4 palm.</summary>
    public static PlantMeshes Speck(int kind) => new(kind switch { 1 => Plant.Tree(Plant.OakTree, 2), 2 => Plant.Tree(Plant.BirchTree, 2), 3 => Plant.Bush(2), 4 => Plant.Palm(2), _ => Plant.Fir(2) });
    /// <summary>With all branches, for those right before the camera; numbers as in Speck.</summary>
    public static PlantMeshes Close(int kind) => new(kind switch { 1 => Plant.Tree(Plant.OakTree, -1), 2 => Plant.Tree(Plant.BirchTree, -1), 3 => Plant.Bush(-1), _ => Plant.Fir(-1) });
    public static PlantMeshes Shade(int kind) => kind switch { 1 => new(Plant.Tree(Plant.OakTree, 1, 40)), 2 => new(Plant.Tree(Plant.BirchTree, 1, 26)), _ => null };
    public static PlantMeshes Fir(bool far) => new(Plant.Fir(far ? 1 : 0));
    public static PlantMeshes Oak(bool far) => new(Plant.Tree(Plant.OakTree, far ? 1 : 0));
    public static PlantMeshes Birch(bool far) => new(Plant.Tree(Plant.BirchTree, far ? 1 : 0));
    public static PlantMeshes Bush(bool far) => new(Plant.Bush(far ? 1 : 0));
    public static PlantMeshes Palm() => new(Plant.Palm(0));
    public static PlantMeshes Stump() => new(Plant.Stump());
}
