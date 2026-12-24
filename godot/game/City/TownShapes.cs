using System;
using System.Collections.Generic;
using Godot;
using Rng = Deepmaw.Core.Rng;

namespace Deepmaw;

/// <summary>The meshes of the houses: unit size, stretched to each house by shaders/city/house.gdshader. near: with ledges, rims and roof gear.</summary>
public static class TownShapes
{
    // ---------------------------------------------------------------- houses: unit size, corners moved by metres
    const float Wall = 0, Flat = 1, Trim = 2, Metal = 3, Pitched = 4;
    /// <summary>A box from a to b (parts of the house: x, y, z) with its corners moved by oa and ob (metres). bottom: also the face below.</summary>
    static void Box(Mesher m, Vector3 a, Vector3 oa, Vector3 b, Vector3 ob, float side, float top, bool bottom = false)
    {
        void Face(Vector3 n, float kind, params (int x, int y, int z)[] c) { int s = 0; for (int i = 0; i < 4; i++) { var (x, y, z) = c[i]; int k = m.Vert(new(x > 0 ? b.X : a.X, y > 0 ? b.Y : a.Y, z > 0 ? b.Z : a.Z), n, x > 0 ? ob.X : oa.X, y > 0 ? ob.Y : oa.Y, z > 0 ? ob.Z : oa.Z, kind); if (i == 0) s = k; } m.Quad(s, s + 1, s + 2, s + 3); }
        Face(Vector3.Back, side, (0, 0, 1), (0, 1, 1), (1, 1, 1), (1, 0, 1)); Face(Vector3.Forward, side, (1, 0, 0), (1, 1, 0), (0, 1, 0), (0, 0, 0));
        Face(Vector3.Right, side, (1, 0, 1), (1, 1, 1), (1, 1, 0), (1, 0, 0)); Face(Vector3.Left, side, (0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1));
        if (top >= 0) Face(Vector3.Up, top, (0, 1, 1), (0, 1, 0), (1, 1, 0), (1, 1, 1)); if (bottom) Face(Vector3.Down, side, (0, 0, 0), (0, 0, 1), (1, 0, 1), (1, 0, 0));
    }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>A storey block with its roof, rim and ledge; x0..x1, z0..z1 and y0..y1 are parts of the house.</summary>
    static void Tower(Mesher m, float x0, float z0, float x1, float z1, float y0, float y1, bool near, int gear, Rng g)
    {
        Box(m, V(x0, y0, z0), V(0, 0, 0), V(x1, y1, z1), V(0, 0, 0), Wall, near ? -1 : Flat); if (!near) return;
        const float r = 0.35f, h = 0.95f; Vector3 lo = V(x0, y1, z0), hi = V(x1, y1, z1);
        Box(m, lo, V(0.05f, -0.3f, 0.05f), hi, V(-0.05f, 0, -0.05f), Flat, Flat);
        // the rim of the roof: four bars, standing out a little
        Box(m, V(x0, y1, z1), V(-0.15f, -0.25f, -r), V(x1, y1, z1), V(0.15f, h, 0.15f), Trim, Trim, true); Box(m, V(x0, y1, z0), V(-0.15f, -0.25f, -0.15f), V(x1, y1, z0), V(0.15f, h, r), Trim, Trim, true);
        Box(m, V(x0, y1, z0), V(-0.15f, -0.25f, r), V(x0, y1, z1), V(r, h, -r), Trim, Trim, true); Box(m, V(x1, y1, z0), V(-r, -0.25f, r), V(x1, y1, z1), V(0.15f, h, -r), Trim, Trim, true);
        for (int i = 0; i < gear; i++)
        {
            float x = Mathf.Lerp(x0, x1, g.Range(0.25f, 0.75f)), z = Mathf.Lerp(z0, z1, g.Range(0.28f, 0.72f)), w = g.Range(0.7f, 2.2f), d = g.Range(0.7f, 1.8f), k = g.Range(0.9f, 2.4f); Box(m, V(x, y1, z), V(-w, 0, -d), V(x, y1, z), V(w, k, d), i == 0 ? Trim : Metal, Metal); if (i == 0) Box(m, V(x, y1, z), V(-w * 0.4f, k, -d * 0.4f), V(x, y1, z), V(-w * 0.4f + 0.12f, k + 4.5f, -d * 0.4f + 0.12f), Metal, Metal);
        }
    }
    public static ArrayMesh House(int shape, bool near, Material mat)
    {
        if (Core.Kind.Of(shape) is { } kind) return Own(kind, shape, near, mat); var m = new Mesher(); var g = new Rng((uint)(shape * 7 + 3)); const float e = 0.5f;
        switch (shape)
        {
            case 0: Tower(m, -e, -e, e, e, 0, 1, near, 5, g); if (near) { Ledge(m, -e, -e, e, e, 4.1f); } break;
            case 1: Tower(m, -e, -e, e, e, 0, 0.42f, near, 1, g); Tower(m, -0.38f, -0.38f, 0.38f, 0.38f, 0.42f, 0.8f, near, 0, g); Tower(m, -0.25f, -0.25f, 0.25f, 0.25f, 0.8f, 1, near, 3, g); if (near) Ledge(m, -e, -e, e, e, 4.1f); break;
            case 2: Tower(m, -e, -e, 0.05f, e, 0, 1, near, 3, g); Tower(m, 0.05f, -e, e, 0.02f, 0, 0.72f, near, 3, g); if (near) Box(m, V(0.05f, 0, 0.02f), V(0, 0, 0), V(e, 0, e), V(0, 4.4f, 0), Trim, Flat); break;
            case 3:   // a pitched roof over the wider side
                Box(m, V(-e, 0, -e), default, V(e, 1, e), V(0, -2.6f, 0), Wall, -1);
                foreach (int s in new[] { 1, -1 }) { var n = V(0, 0.92f, s * 0.4f).Normalized(); int k = m.Vert(V(-e, 1, s * e), n, -0.35f, -2.9f, s * 0.6f, Pitched); m.Vert(V(-e, 1, 0), n, -0.35f, 0.9f, 0, Pitched); m.Vert(V(e, 1, 0), n, 0.35f, 0.9f, 0, Pitched); m.Vert(V(e, 1, s * e), n, 0.35f, -2.9f, s * 0.6f, Pitched); if (s > 0) m.Quad(k, k + 1, k + 2, k + 3); else m.Quad(k + 3, k + 2, k + 1, k); }
                foreach (int s in new[] { 1, -1 }) { int k = m.Vert(V(s * e, 1, -e), V(s, 0, 0), 0, -2.6f, 0, Trim); m.Vert(V(s * e, 1, 0), V(s, 0, 0), 0, 0.8f, 0, Trim); m.Vert(V(s * e, 1, e), V(s, 0, 0), 0, -2.6f, 0, Trim); if (s < 0) m.Tri(k, k + 1, k + 2); else m.Tri(k + 2, k + 1, k); }
                if (near) { Box(m, V(0.2f, 1, 0.12f), V(-0.4f, -1.4f, -0.4f), V(0.2f, 1, 0.12f), V(0.4f, 1.9f, 0.4f), Trim, Trim); Box(m, V(-0.12f, 0, e), V(-0.9f, 0, 0), V(-0.12f, 0, e), V(0.9f, 0.35f, 1.1f), Trim, Trim); }
                break;
            default:  // tall, with cut corners and a crown
                Tower(m, -0.5f, -0.36f, 0.5f, 0.36f, 0, 0.94f, near, 0, g); Tower(m, -0.36f, -0.5f, 0.36f, 0.5f, 0, 0.94f, near, 0, g); Tower(m, -0.3f, -0.3f, 0.3f, 0.3f, 0.94f, 1, near, 4, g);
                if (near) for (int i = -2; i <= 2; i++) foreach (int s in new[] { 1, -1 }) Box(m, V(i * 0.15f, 0, s * 0.5f), V(-0.22f, 4.4f, s > 0 ? 0 : -0.5f), V(i * 0.15f, 0.94f, s * 0.5f), V(0.22f, 1.2f, s > 0 ? 0.5f : 0), Trim, Trim); break;
        }
        return m.Done(mat);
    }
    /// <summary>A kind of core/City/Kinds.cs. Near: the untouched ruin itself, so that nothing changes at the first bite. Far: its blocks and the parts that make its outline.</summary>
    static ArrayMesh Own(Core.Kind k, int shape, bool near, Material mat)
    {
        var m = new Mesher(); Vector3 size = new(k.W, k.H, k.D);
        if (near)
        {
            var r = new Core.RuinMesh(); var h = new Core.House(0, new Core.Building { W = k.W, D = k.D, H = k.H, Shape = shape, Skin = k.Skins[0], Seed = 0.5f }); new Core.Ruin().Build(h, h.Cells, r);
            for (int i = 0; i < r.Points; i++) { var f = (Core.Face)(int)r.Data[i * 4]; float what = f switch { Core.Face.Front => Wall, Core.Face.Roof => Flat, Core.Face.Metal => Metal, Core.Face.Slope => Pitched, Core.Face.Kit => Kit + r.Data[i * 4 + 3] * 0.99f, _ => Trim }; m.Vert(new Vector3(r.Pos[i * 3], r.Pos[i * 3 + 1], r.Pos[i * 3 + 2]) / size, new(r.Nor[i * 3], r.Nor[i * 3 + 1], r.Nor[i * 3 + 2]), 0, 0, 0, what); }
            for (int i = 0; i < r.Corners; i += 3) m.Tri(r.Index[i], r.Index[i + 1], r.Index[i + 2]); return m.Done(mat);
        }
        foreach (var b in k.Blocks) Box(m, V(b.X0 / k.W, b.Y0 / k.H, b.Z0 / k.D), default, V(b.X1 / k.W, b.Y1 / k.H, b.Z1 / k.D), default, Wall, Flat);
        foreach (var s in k.Stands) if (s.Far) Core.Ruin.Emit(s, 1, 1, (x, y, z, nx, ny, nz, c) => m.Vert(new Vector3(x, y, z) / size, new(nx, ny, nz), 0, 0, 0, Kit + (c + 0.5f) / 32 * 0.99f), m.Tri); return m.Done(mat);
    }
    const float Kit = 5;
    static void Ledge(Mesher m, float x0, float z0, float x1, float z1, float y)
    {
        Box(m, V(x0, 0, z1), V(-0.35f, y - 0.2f, 0), V(x1, 0, z1), V(0.35f, y + 0.12f, 0.35f), Trim, Trim, true); Box(m, V(x0, 0, z0), V(-0.35f, y - 0.2f, -0.35f), V(x1, 0, z0), V(0.35f, y + 0.12f, 0), Trim, Trim, true);
        Box(m, V(x0, 0, z0), V(-0.35f, y - 0.2f, 0), V(x0, 0, z1), V(0, y + 0.12f, 0), Trim, Trim, true); Box(m, V(x1, 0, z0), V(0, y - 0.2f, 0), V(x1, 0, z1), V(0.35f, y + 0.12f, 0), Trim, Trim, true);
    }
}
