using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the ground of the island in squares.</summary>
public partial class IslandView : Node3D
{
    readonly Island I; readonly Town town; const int Q = 64;
    public IslandView() { }
    public IslandView(Island island, Town t = null) { I = island; town = t; }
    Texture2D Blocks() { var img = Image.CreateEmpty(Town.Cols, Town.Rows, false, Image.Format.R8); if (town != null) for (int r = 0; r < Town.Rows; r++) for (int c = 0; c < Town.Cols; c++) img.SetPixel(c, r, new Color(town.At(c, r) * 0.5f, 0, 0)); return ImageTexture.CreateFromImage(img); }
    ShaderMaterial ground; void Road() => ground?.SetShaderParameter(Names.Of("road"), Quality.Now.Road); public override void _ExitTree() => Quality.Changed -= Road;
    public override void _Ready()
    {
        ShaderMaterial mat; if (town == null) { mat = Surfaces.Mat("ground", ("block", Scatter.Block), ("street", Scatter.Street)); } else mat = Surfaces.Mat("city/ground", ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("blocks", Blocks()), ("fields", ImageTexture.CreateFromImage(Image.CreateFromData(Farm.N, Farm.N, false, Image.Format.R8, town.Farm.Map()))), ("lanes", ImageTexture.CreateFromImage(Image.CreateFromData(Suburb.S, Suburb.S, false, Image.Format.Rg8, town.Edge.Map()))));
        var tex = ImageTexture.CreateFromImage(CoastMap()); mat.SetShaderParameter(Names.Of("coast"), tex); mat.SetShaderParameter(Names.Of("half_size"), I.Half); ground = mat; Quality.Changed += Road; Road();
        int n = (I.N - 1 + Q - 1) / Q;   // the last squares may be narrower: rounded down, 40 m of sea bed were missing on two sides
        var arrays = new Godot.Collections.Array[n * n]; var rougher = new Godot.Collections.Dictionary[n * n];
        var dark = new Godot.Collections.Array[n * n]; Parallel.For(0, n * n, k => arrays[k] = Square(k % n * Q, k / n * Q, out rougher[k], out dark[k]));
        for (int k = 0; k < n * n; k++) { var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arrays[k], null, rougher[k]); m.SurfaceSetMaterial(0, mat); AddChild(new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Shadows(dark, n, mat);
    }
    /// <summary>What throws the shadow of the ground, four squares together: every mesh is up to four draw calls.</summary>
    void Shadows(Godot.Collections.Array[] dark, int n, Material mat)
    {
        for (int b = 0; b < n; b += 2) for (int a = 0; a < n; a += 2)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var nn = new System.Collections.Generic.List<Vector3>(); var ix = new System.Collections.Generic.List<int>();
            for (int j = b; j < Math.Min(n, b + 2); j++) for (int i = a; i < Math.Min(n, a + 2); i++) { if (dark[j * n + i] is not { } d) continue; int from = v.Count; v.AddRange((Vector3[])d[(int)Mesh.ArrayType.Vertex]); nn.AddRange((Vector3[])d[(int)Mesh.ArrayType.Normal]); foreach (int q in (int[])d[(int)Mesh.ArrayType.Index]) ix.Add(from + q); }
            if (ix.Count == 0) continue; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = nn.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray();
            var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr); m.SurfaceSetMaterial(0, mat); AddChild(new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
        }
    }
    /// <summary>Metres to the waterline, so that the ground knows where beach, streets and hills are.</summary>
    Image CoastMap()
    {
        const int S = 512; var b = new float[S * S]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = I.Inland(-I.Half + (i + 0.5f) * 2 * I.Half / S, -I.Half + (j + 0.5f) * 2 * I.Half / S); });
        var bytes = new byte[b.Length * 4]; System.Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); return Image.CreateFromData(S, S, false, Image.Format.Rf, bytes);
    }
    const float Apron = 2.5f;
    /// <summary>One square of the ground with rougher versions of itself: every second, fourth ... point, given to the engine with the metres by which each is wrong at most; it takes them by what that makes on the screen. A flat square is two triangles
    /// at any distance. Neighbours of different roughness do not meet exactly, so every square has an apron that hangs down all round.</summary>
    /* dark: what throws its shadow. Flat ground and the bed of the sea throw none; the rest takes the roughest version that is wrong by 1.2 m at most (steep ground: every second point), each point laid as much lower as it stands above the true ground near it, so that the ground never lies in its own shadow (from above the town
       the shadow of the ground was 336,000 triangles in the four rings, more than all houses, people and trees). */
    Godot.Collections.Array Square(int i0, int j0, out Godot.Collections.Dictionary rougher, out Godot.Collections.Array dark)
    {
        const int w = Q + 1; int n = w * w; var v = new Vector3[n + 4 * w]; var nn = new Vector3[n + 4 * w]; float c = I.Cell;
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                float x = -I.Half + Math.Min(i0 + i, I.N - 1) * c, z = -I.Half + Math.Min(j0 + j, I.N - 1) * c; v[j * w + i] = new Vector3(x, I.HeightAt(x, z), z);
                nn[j * w + i] = new Vector3(I.HeightAt(x - c, z) - I.HeightAt(x + c, z), 2 * c, I.HeightAt(x, z - c) - I.HeightAt(x, z + c)).Normalized();
            }
        int Edge(int e, int k) => e switch { 0 => k, 1 => k * w + Q, 2 => Q * w + Q - k, _ => (Q - k) * w };   // round the square: north, east, south, west
        for (int e = 0; e < 4; e++) for (int k = 0; k < w; k++) { int a = Edge(e, k), o = n + e * w + k; v[o] = v[a] + Vector3.Down * Apron; nn[o] = nn[a]; }
        int[] With(int s)
        {
            var ix = new int[(Q / s * (Q / s) + 4 * (Q / s)) * 6]; int k = 0;
            for (int j = 0; j < Q; j += s) for (int i = 0; i < Q; i += s) { int a = j * w + i, u = s * w; ix[k++] = a; ix[k++] = a + s; ix[k++] = a + u; ix[k++] = a + s; ix[k++] = a + u + s; ix[k++] = a + u; }
            for (int e = 0; e < 4; e++) for (int q = 0; q < Q; q += s) { int a = Edge(e, q), b = Edge(e, q + s), d = n + e * w + q; ix[k++] = a; ix[k++] = d; ix[k++] = b; ix[k++] = b; ix[k++] = d; ix[k++] = d + s; } return ix;
        }
        int coarse = 2; rougher = new(); float last = 0; for (int s = 2; s <= Q; s *= 2)
        {
            float worst = 0; for (int j = 0; j < Q; j++) for (int i = 0; i < Q; i++)
            {
                int i1 = i / s * s, j1 = j / s * s; float fx = (float)(i - i1) / s, fz = (float)(j - j1) / s; float A = v[j1 * w + i1].Y, B = v[j1 * w + i1 + s].Y, C = v[(j1 + s) * w + i1].Y, D = v[(j1 + s) * w + i1 + s].Y, y = fx + fz <= 1 ? A + fx * (B - A) + fz * (C - A) : D + (1 - fx) * (C - D) + (1 - fz) * (B - D);
                worst = MathF.Max(worst, MathF.Abs(y - v[j * w + i].Y));
            }
            last = MathF.Max(last * 1.01f, MathF.Max(worst, 0.0004f * s)); rougher[last] = With(s); if (worst <= 1.2f) coarse = s; if (worst > 12) break;
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nn; arr[(int)Mesh.ArrayType.Index] = With(1);
        float lo = 1e9f, hi = -1e9f; for (int k = 0; k < n; k++) { lo = MathF.Min(lo, v[k].Y); hi = MathF.Max(hi, v[k].Y); } if (hi < -2 || hi - lo < 0.5f) { dark = null; return arr; }
        int d1 = Q / coarse + 1; var low = new float[d1 * d1]; for (int j = 0; j < Q; j++) for (int i = 0; i < Q; i++) { int p = i / coarse, q = j / coarse, i1 = p * coarse, j1 = q * coarse; float fx = (float)(i - i1) / coarse, fz = (float)(j - j1) / coarse, A = v[j1 * w + i1].Y, B = v[j1 * w + i1 + coarse].Y, C = v[(j1 + coarse) * w + i1].Y, D = v[(j1 + coarse) * w + i1 + coarse].Y, over = (fx + fz <= 1 ? A + fx * (B - A) + fz * (C - A) : D + (1 - fx) * (C - D) + (1 - fz) * (B - D)) - v[j * w + i].Y; foreach (int k in stackalloc[] { q * d1 + p, q * d1 + p + 1, (q + 1) * d1 + p, (q + 1) * d1 + p + 1 }) low[k] = MathF.Max(low[k], over); }
         var dv = new Vector3[d1 * d1]; var dn = new Vector3[d1 * d1]; var di = new int[(d1 - 1) * (d1 - 1) * 6]; int at = 0; for (int j = 0; j < d1; j++) for (int i = 0; i < d1; i++) { int a = j * d1 + i; dv[a] = v[j * coarse * w + i * coarse] + Vector3.Down * low[a]; dn[a] = nn[j * coarse * w + i * coarse]; if (i + 1 < d1 && j + 1 < d1) { di[at++] = a; di[at++] = a + 1; di[at++] = a + d1; di[at++] = a + 1; di[at++] = a + d1 + 1; di[at++] = a + d1; } }
        dark = new(); dark.Resize((int)Mesh.ArrayType.Max); dark[(int)Mesh.ArrayType.Vertex] = dv; dark[(int)Mesh.ArrayType.Normal] = dn; dark[(int)Mesh.ArrayType.Index] = di; return arr;
    }
}
