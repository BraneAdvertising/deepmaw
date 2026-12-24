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
    public override void _Ready()
    {
        ShaderMaterial mat; if (town == null) { mat = Surfaces.Mat("ground", ("block", Scatter.Block), ("street", Scatter.Street)); } else mat = Surfaces.Mat("city/ground", ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("blocks", Blocks()), ("fields", ImageTexture.CreateFromImage(Image.CreateFromData(Farm.N, Farm.N, false, Image.Format.R8, town.Farm.Parcels))));
        var tex = ImageTexture.CreateFromImage(CoastMap()); mat.SetShaderParameter(Names.Of("coast"), tex); mat.SetShaderParameter(Names.Of("half_size"), I.Half);
        int n = (I.N - 1 + Q - 1) / Q;   // the last squares may be narrower: rounded down, 40 m of sea bed were missing on two sides
        /* each square in up to three versions: all points near, every second from 260 m, every fourth from 900 m; a quite flat one is two triangles from the start and throws no shadow */
        int[] steps = { 1, 2, 4 }; var arrays = new Godot.Collections.Array[n * n * 3]; var flat = new bool[n * n]; var mid = new Vector3[n * n]; float half = Q * I.Cell / 2, corner = half * 1.42f;
        Parallel.For(0, n * n, k => { int i0 = k % n * Q, j0 = k / n * Q; mid[k] = new Vector3(-I.Half + i0 * I.Cell + half, 0, -I.Half + j0 * I.Cell + half); flat[k] = Flat(i0, j0); if (flat[k]) arrays[k * 3] = Square(i0, j0, Q); else for (int v = 0; v < 3; v++) arrays[k * 3 + v] = Square(i0, j0, steps[v]); });
        float[] from = { 0, 260 + corner, 900 + corner, 0 };
        for (int k = 0; k < n * n; k++) for (int v = 0; v < (flat[k] ? 1 : 3); v++)
            {
                var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays[k * 3 + v]); m.SurfaceSetMaterial(0, mat);
                AddChild(new MeshInstance3D { Mesh = m, Position = mid[k], CastShadow = flat[k] || v == 2 ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On, VisibilityRangeBegin = flat[k] ? 0 : from[v], VisibilityRangeEnd = flat[k] ? 0 : from[v + 1] });
            }
    }
    bool Flat(int i0, int j0) { float lo = 1e9f, hi = -1e9f; for (int j = -1; j <= Q + 1; j++) for (int i = -1; i <= Q + 1; i++) { float h = I.HeightAt(-I.Half + (i0 + i) * I.Cell, -I.Half + (j0 + j) * I.Cell); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } return hi - lo < 0.02f; }
    /// <summary>Metres to the waterline, so that the ground knows where beach, streets and hills are.</summary>
    Image CoastMap()
    {
        const int S = 512; var b = new float[S * S]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = I.Inland(-I.Half + (i + 0.5f) * 2 * I.Half / S, -I.Half + (j + 0.5f) * 2 * I.Half / S); });
        var bytes = new byte[b.Length * 4]; System.Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); return Image.CreateFromData(S, S, false, Image.Format.Rf, bytes);
    }
    /// <summary>One square with every step-th point, round its own middle (the last squares are narrower). A skirt hangs from its edge, so that no gap shows where a finer square meets a rougher one.</summary>
    Godot.Collections.Array Square(int i0, int j0, int step)
    {
        int q = Q / step, w = q + 1, edge = 4 * q; var v = new Vector3[w * w + edge]; var nn = new Vector3[w * w + edge]; var ix = new int[q * q * 6 + edge * 6]; float c = I.Cell, half = Q * c / 2;
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                int gi = Math.Min(i0 + i * step, I.N - 1), gj = Math.Min(j0 + j * step, I.N - 1); float x = -I.Half + gi * c, z = -I.Half + gj * c; v[j * w + i] = new Vector3((gi - i0) * c - half, I.HeightAt(x, z), (gj - j0) * c - half);
                nn[j * w + i] = new Vector3(I.HeightAt(x - c, z) - I.HeightAt(x + c, z), 2 * c, I.HeightAt(x, z - c) - I.HeightAt(x, z + c)).Normalized();
            }
        int k = 0; for (int j = 0; j < q; j++) for (int i = 0; i < q; i++) { int a = j * w + i; ix[k++] = a; ix[k++] = a + 1; ix[k++] = a + w; ix[k++] = a + 1; ix[k++] = a + w + 1; ix[k++] = a + w; }
        int Rim(int e) { e %= edge; int s = e / q, r = e % q; return s switch { 0 => r, 1 => r * w + q, 2 => q * w + q - r, _ => (q - r) * w }; }   // round the edge, clockwise from above
        for (int e = 0; e < edge; e++) { int a = Rim(e), b = Rim(e + 1), lowA = w * w + e, lowB = w * w + (e + 1) % edge; v[lowA] = v[a] + Vector3.Down * (0.3f + 0.35f * c * step); nn[lowA] = nn[a]; ix[k++] = a; ix[k++] = lowA; ix[k++] = b; ix[k++] = b; ix[k++] = lowA; ix[k++] = lowB; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nn; arr[(int)Mesh.ArrayType.Index] = ix; return arr;
    }
}
