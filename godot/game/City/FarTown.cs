using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Blocks of houses for the towns on the far islands, in the outlines of the first town's kinds (core/City/Kinds.cs): one light mesh for a whole block, in a box of 1 x 1 x 1 round its middle, like the plain box it stands for.
/// shaders/scale/block.gdshader draws floors and windows on it; the colour of a point is multiplied by that of the block.</summary>
public static class FarTown
{
    sealed class M { public readonly List<Vector3> P = new(), N = new(); public readonly List<Color> C = new(); public readonly List<int> I = new(); }
    /// <summary>Low rows (0, 1), middling blocks (2, 3), towers: stepped with a spire (4), twins (5), slanted beside a slab (6); 7: a crowd of plain towers for the cities of the next sea.</summary>
    public const int Count = 8;
    public static int Pick(float tall, int no) => tall < 36 ? no % 2 : tall < 85 ? 2 + no % 2 : 4 + no % 3;
    public static ArrayMesh[] Make(Material mat) { var a = new ArrayMesh[Count]; for (int i = 0; i < Count; i++) a[i] = One(i, mat); return a; }

    static readonly Color Tile = new(0.95f, 0.5f, 0.36f), Slate = new(0.5f, 0.52f, 0.58f), Copper = new(0.42f, 0.78f, 0.66f);
    static Color Wall(Rng g) { float v = g.Range(0.66f, 1); return g.Chance(0.3f) ? new Color(v, v * 0.72f, v * 0.6f) : new Color(v, v * g.Range(0.92f, 1), v * g.Range(0.84f, 1)); }
    static void Face(M m, Color c, params Vector3[] q) { var n = (q[2] - q[0]).Cross(q[1] - q[0]).Normalized(); int a = m.P.Count; foreach (var v in q) { m.P.Add(new(v.X, v.Y - 0.5f, v.Z)); m.N.Add(n); m.C.Add(c); } for (int i = 2; i < q.Length; i++) { m.I.Add(a); m.I.Add(a + i - 1); m.I.Add(a + i); } }
    /// <summary>Four walls and a flat roof.</summary>
    static void Box(M m, float x0, float z0, float x1, float z1, float y0, float y1, Color c, bool roof = true)
    {
        Vector3 V(float x, float y, float z) => new(x, y, z); Face(m, c, V(x0, y0, z1), V(x0, y1, z1), V(x1, y1, z1), V(x1, y0, z1)); Face(m, c, V(x1, y0, z0), V(x1, y1, z0), V(x0, y1, z0), V(x0, y0, z0)); Face(m, c, V(x1, y0, z1), V(x1, y1, z1), V(x1, y1, z0), V(x1, y0, z0)); Face(m, c, V(x0, y0, z0), V(x0, y1, z0), V(x0, y1, z1), V(x0, y0, z1));
        if (roof) Face(m, c, V(x0, y1, z1), V(x0, y1, z0), V(x1, y1, z0), V(x1, y1, z1));
    }
    /// <summary>A pitched roof, its ridge along x or z.</summary>
    static void Gable(M m, float x0, float z0, float x1, float z1, float y0, float y1, bool alongX, Color c, Color wall)
    {
        float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2; Vector3 A = new(x0, y0, z0), B = new(x1, y0, z0), D = new(x1, y0, z1), E = new(x0, y0, z1), r0 = alongX ? new(x0, y1, mz) : new(mx, y1, z0), r1 = alongX ? new(x1, y1, mz) : new(mx, y1, z1);
        if (alongX) { Face(m, c, E, r0, r1, D); Face(m, c, B, r1, r0, A); Face(m, wall, A, r0, E); Face(m, wall, D, r1, B); } else { Face(m, c, A, r0, r1, E); Face(m, c, D, r1, r0, B); Face(m, wall, B, r0, A); Face(m, wall, E, r1, D); }
    }
    static void Peak(M m, float x, float z, float r, float y0, float y1, Color c) { Vector3 t = new(x, y1, z), A = new(x - r, y0, z - r), B = new(x + r, y0, z - r), D = new(x + r, y0, z + r), E = new(x - r, y0, z + r); Face(m, c, E, t, D); Face(m, c, D, t, B); Face(m, c, B, t, A); Face(m, c, A, t, E); }
    static ArrayMesh One(int kind, Material mat)
    {
        var m = new M(); var g = new Rng((uint)(kind * 31 + 5)); switch (kind)
        {
            case 0: case 1:   // two rows back to back, a yard between them
                for (int side = 0; side < 2; side++) { float x = -0.5f; while (x < 0.46f) { float w = MathF.Min(g.Range(0.2f, 0.34f), 0.5f - x), d = g.Range(0.3f, 0.44f), z0 = side == 0 ? -0.5f : 0.5f - d, z1 = z0 + d, h = g.Range(0.42f, 0.8f); if (0.5f - x - w < 0.1f) w = 0.5f - x; var c = Wall(g); bool pitched = g.Chance(0.6f); Box(m, x, z0, x + w, z1, 0, h, c, !pitched); if (pitched) Gable(m, x, z0, x + w, z1, h, h + g.Range(0.14f, 0.2f), g.Chance(0.6f), g.Chance(0.6f) ? Tile : Slate, c); else if (g.Chance(0.5f)) Box(m, x + w * 0.4f, z0 + d * 0.3f, x + w * 0.7f, z0 + d * 0.6f, h, h + 0.1f, Slate); x += w; } }
                break;
            case 2: { var c = Wall(g); Box(m, -0.5f, 0.02f, 0.04f, 0.5f, 0, 0.62f, c); Box(m, -0.5f, 0.2f, -0.2f, 0.5f, 0.62f, 0.86f, c); Peak(m, -0.35f, 0.35f, 0.15f, 0.86f, 1, Copper); Box(m, 0.04f, 0.1f, 0.5f, 0.5f, 0, 0.5f, Wall(g)); Box(m, -0.5f, -0.5f, -0.1f, -0.06f, 0, 0.42f, Wall(g)); Box(m, -0.1f, -0.5f, 0.22f, -0.08f, 0, 0.74f, Wall(g)); c = Wall(g); Box(m, 0.22f, -0.5f, 0.5f, -0.04f, 0, 0.36f, c, false); Gable(m, 0.22f, -0.5f, 0.5f, -0.04f, 0.36f, 0.47f, false, Tile, c); break; }
            case 3: { var c = Wall(g); Box(m, -0.5f, -0.5f, 0.5f, -0.1f, 0, 0.44f, c); Box(m, -0.5f, -0.1f, 0, 0.5f, 0, 0.7f, Wall(g)); c = Wall(g); Box(m, 0.02f, 0.02f, 0.5f, 0.5f, 0, 0.4f, c); Box(m, 0.02f, 0.02f, 0.5f, 0.36f, 0.4f, 0.72f, c); Box(m, 0.02f, 0.02f, 0.5f, 0.2f, 0.72f, 1, c); Box(m, 0.1f, -0.42f, 0.24f, -0.24f, 0.44f, 0.58f, Slate); break; }
            case 4: { var c = Wall(g); Box(m, -0.4f, -0.4f, 0.4f, 0.4f, 0, 0.4f, c); Box(m, -0.29f, -0.29f, 0.29f, 0.29f, 0.4f, 0.66f, c); Box(m, -0.18f, -0.18f, 0.18f, 0.18f, 0.66f, 0.82f, c); Box(m, -0.1f, -0.1f, 0.1f, 0.1f, 0.82f, 0.88f, c, false); Peak(m, 0, 0, 0.1f, 0.88f, 1.08f, Copper); Box(m, -0.5f, 0.4f, 0.2f, 0.5f, 0, 0.14f, Wall(g)); break; }
            case 5: { var c = Wall(g); Box(m, -0.5f, -0.45f, 0.5f, 0.45f, 0, 0.1f, Wall(g)); Box(m, -0.42f, -0.28f, -0.06f, 0.28f, 0.1f, 1, c); Box(m, 0.08f, -0.28f, 0.44f, 0.28f, 0.1f, 0.84f, c); Peak(m, -0.24f, 0, 0.02f, 1, 1.14f, Slate); break; }
            case 6: { var c = Wall(g); Box(m, -0.46f, -0.3f, 0.04f, 0.3f, 0, 0.8f, c, false); Vector3 V(float x, float y, float z) => new(x, y, z); Face(m, Slate, V(-0.46f, 0.8f, 0.3f), V(-0.46f, 0.98f, -0.3f), V(0.04f, 0.98f, -0.3f), V(0.04f, 0.8f, 0.3f)); Face(m, c, V(0.04f, 0.8f, -0.3f), V(0.04f, 0.98f, -0.3f), V(-0.46f, 0.98f, -0.3f), V(-0.46f, 0.8f, -0.3f)); Face(m, c, V(0.04f, 0.8f, 0.3f), V(0.04f, 0.98f, -0.3f), V(0.04f, 0.8f, -0.3f)); Face(m, c, V(-0.46f, 0.8f, -0.3f), V(-0.46f, 0.98f, -0.3f), V(-0.46f, 0.8f, 0.3f)); Box(m, 0.1f, -0.46f, 0.5f, 0.46f, 0, 0.34f, Wall(g)); Box(m, 0.16f, -0.3f, 0.44f, 0.1f, 0.34f, 0.5f, Wall(g)); break; }
            default: { Box(m, -0.5f, -0.5f, -0.06f, 0.04f, 0, 1, Wall(g)); Box(m, 0.02f, -0.42f, 0.5f, -0.02f, 0, 0.66f, Wall(g)); Box(m, -0.4f, 0.12f, 0.06f, 0.5f, 0, 0.52f, Wall(g)); Box(m, 0.14f, 0.08f, 0.48f, 0.46f, 0, 0.8f, Wall(g)); break; }
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = m.P.ToArray(); a[(int)Mesh.ArrayType.Normal] = m.N.ToArray(); a[(int)Mesh.ArrayType.Color] = m.C.ToArray(); a[(int)Mesh.ArrayType.Index] = m.I.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); mesh.SurfaceSetMaterial(0, mat); return mesh;
    }
}
