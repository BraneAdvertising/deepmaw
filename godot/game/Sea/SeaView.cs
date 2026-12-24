using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the sea: rings round the camera, fine near it and wide at the horizon, moved by shaders/sea/sea.gdshader.</summary>
public partial class SeaView : MeshInstance3D
{
    readonly Island island; readonly Core.Sea sea; ShaderMaterial mat;
    public SeaView() { }
    public SeaView(Island i, Core.Sea s) { island = i; sea = s; }
    public override void _Ready()
    {
        Mesh = Rings(); CastShadow = ShadowCastingSetting.Off; ExtraCullMargin = 100; mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/sea.gdshader") }; MaterialOverride = mat;
        const int S = 1024; var b = new float[S * S]; float h = island.Half; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = island.Inland(-h + (i + 0.5f) * 2 * h / S, -h + (j + 0.5f) * 2 * h / S); });
        var bytes = new byte[b.Length * 4]; Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); mat.SetShaderParameter("coast", ImageTexture.CreateFromImage(Image.CreateFromData(S, S, false, Image.Format.Rf, bytes))); mat.SetShaderParameter("half_size", h);
        mat.SetShaderParameter("ripples", SeaTiles.Ripples()); mat.SetShaderParameter("foam_tile", SeaTiles.Foam());
        var w = new Vector4[Core.Sea.Count]; var t = new Vector2[Core.Sea.Count]; for (int i = 0; i < w.Length; i++) { w[i] = new Vector4(sea.Dx[i], sea.Dz[i], sea.K[i], sea.A[i]); t[i] = new Vector2(sea.W[i], sea.P[i]); } mat.SetShaderParameter("waves", w); mat.SetShaderParameter("wave_t", t);
    }
    public void Follow(Vector3 eye, float time) { Position = new Vector3(Mathf.Snapped(eye.X, 0.5f), 0, Mathf.Snapped(eye.Z, 0.5f)); mat.SetShaderParameter("time", time); }
    static ArrayMesh Rings()
    {
        const int A = 512, R = 230; var v = new Vector3[A * R + 1]; float grow = MathF.Pow(14000 / 0.5f, 1f / (R - 1)); var ix = new int[A * 3 + (R - 1) * A * 6]; int q = 0; v[A * R] = Vector3.Zero;
        for (int r = 0; r < R; r++) { float d = 0.5f * MathF.Pow(grow, r); for (int a = 0; a < A; a++) { float th = (a + 0.5f * (r & 1)) * Num.Tau / A; v[r * A + a] = new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d); } }
        for (int a = 0; a < A; a++) { ix[q++] = A * R; ix[q++] = a; ix[q++] = (a + 1) % A; }
        for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, n = o + A; ix[q++] = o + a; ix[q++] = n + a; ix[q++] = n + b; ix[q++] = o + a; ix[q++] = n + b; ix[q++] = o + b; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
