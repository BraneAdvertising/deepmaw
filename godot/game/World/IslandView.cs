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
        ShaderMaterial mat; if (town == null) { mat = Surfaces.Mat("ground", ("block", Scatter.Block), ("street", Scatter.Street)); } else mat = Surfaces.Mat("city/ground", ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("blocks", Blocks()), ("fields", ImageTexture.CreateFromImage(Image.CreateFromData(Farm.N, Farm.N, false, Image.Format.R8, town.Farm.Parcels))), ("lanes", ImageTexture.CreateFromImage(Image.CreateFromData(Suburb.S, Suburb.S, false, Image.Format.Rg8, town.Edge.Map()))));
        var tex = ImageTexture.CreateFromImage(CoastMap()); mat.SetShaderParameter(Names.Of("coast"), tex); mat.SetShaderParameter(Names.Of("half_size"), I.Half);
        int n = (I.N - 1 + Q - 1) / Q;   // the last squares may be narrower: rounded down, 40 m of sea bed were missing on two sides
        var made = new ArrayMesh[n * n]; var arrays = new Godot.Collections.Array[n * n];
        Parallel.For(0, n * n, k => arrays[k] = Square(k % n * Q, k / n * Q));
        for (int k = 0; k < n * n; k++) { var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays[k]); m.SurfaceSetMaterial(0, mat); AddChild(new MeshInstance3D { Mesh = m }); }
    }
    /// <summary>Metres to the waterline, so that the ground knows where beach, streets and hills are.</summary>
    Image CoastMap()
    {
        const int S = 512; var b = new float[S * S]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = I.Inland(-I.Half + (i + 0.5f) * 2 * I.Half / S, -I.Half + (j + 0.5f) * 2 * I.Half / S); });
        var bytes = new byte[b.Length * 4]; System.Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); return Image.CreateFromData(S, S, false, Image.Format.Rf, bytes);
    }
    Godot.Collections.Array Square(int i0, int j0)
    {
        int w = Q + 1; var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var ix = new int[Q * Q * 6]; float c = I.Cell;
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                float x = -I.Half + Math.Min(i0 + i, I.N - 1) * c, z = -I.Half + Math.Min(j0 + j, I.N - 1) * c; v[j * w + i] = new Vector3(x, I.HeightAt(x, z), z);
                nn[j * w + i] = new Vector3(I.HeightAt(x - c, z) - I.HeightAt(x + c, z), 2 * c, I.HeightAt(x, z - c) - I.HeightAt(x, z + c)).Normalized();
            }
        for (int j = 0, k = 0; j < Q; j++) for (int i = 0; i < Q; i++) { int a = j * w + i; ix[k++] = a; ix[k++] = a + 1; ix[k++] = a + w; ix[k++] = a + 1; ix[k++] = a + w + 1; ix[k++] = a + w; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nn; arr[(int)Mesh.ArrayType.Index] = ix; return arr;
    }
}
