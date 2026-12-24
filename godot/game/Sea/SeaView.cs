using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the sea: rings round the camera, fine near it and wide at the horizon, moved by shaders/sea/sea.gdshader.</summary>
public partial class SeaView : MeshInstance3D
{
    readonly Island island; readonly Core.Sea sea; ShaderMaterial mat; SeaWake wake;
    public SeaView() { }
    public SeaView(Island i, Core.Sea s) { island = i; sea = s; }
    public override void _Ready()
    {
        Mesh = Rings(); CastShadow = ShadowCastingSetting.Off; ExtraCullMargin = 100; mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/sea.gdshader") }; MaterialOverride = mat;
        const int S = 1024; var b = new float[S * S]; float h = island.Half; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = island.Inland(-h + (i + 0.5f) * 2 * h / S, -h + (j + 0.5f) * 2 * h / S); });
        var bytes = new byte[b.Length * 4]; Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); mat.SetShaderParameter("coast", ImageTexture.CreateFromImage(Image.CreateFromData(S, S, false, Image.Format.Rf, bytes))); mat.SetShaderParameter("half_size", h);
        wake = new SeaWake(); mat.SetShaderParameter("wake", wake.Texture); mat.SetShaderParameter("ripples", SeaTiles.Ripples()); mat.SetShaderParameter("foam_tile", SeaTiles.Foam());
        Waves();
    }
    /// <summary>The island is gone (core/Scale): no coast, no breakers.</summary>
    public void NoCoast() { var i = Image.CreateEmpty(1, 1, false, Image.Format.Rf); i.SetPixel(0, 0, new Color(-1e5f, 0, 0)); mat.SetShaderParameter("coast", ImageTexture.CreateFromImage(i)); }
    float gale = -1; readonly Vector4[] w = new Vector4[Core.Sea.Count]; readonly Vector2[] pt = new Vector2[Core.Sea.Count];
    void Waves() { gale = sea.Gale; for (int i = 0; i < w.Length; i++) { w[i] = new Vector4(sea.Dx[i], sea.Dz[i], sea.K[i], sea.A[i]); pt[i] = new Vector2(sea.W[i], sea.P[i]); } mat.SetShaderParameter("waves", w); mat.SetShaderParameter("wave_t", pt); mat.SetShaderParameter("gale", gale); }
    public void Follow(Vector3 eye, float time) { if (sea.Gale != gale) Waves(); Position = new Vector3(Mathf.Snapped(eye.X, 0.5f), 0, Mathf.Snapped(eye.Z, 0.5f)); mat.SetShaderParameter("time", time); mat.SetShaderParameter("eye_wet", eye.Y < sea.Height(eye.X, eye.Z, time) + 0.05f); RenderingServer.GlobalShaderParameterSet("sea_time", time); RenderingServer.GlobalShaderParameterSet("sea_gale", sea.Gale); /* the wet sand follows the same waves */ }
    /// <summary>The body that stirs the water: foam where it breaks the surface and two arms of a wake; behind it and behind all others churned water. dt 0: time stands still.</summary>
    public void Body(Monster m, System.Collections.Generic.List<Monster> all, float dt) { wake.Begin(m.X, m.Z, m.R, dt); if (all == null) wake.Body(m); else foreach (var o in all) if (o.Alive) wake.Body(o); wake.Arms(dt); wake.End(mat); bool afloat = m.Depth > 0.15f * m.R && !m.Air; float k = afloat ? Num.Clamp01(m.Depth / m.R) : 0; mat.SetShaderParameter("body", new Vector4(m.X, m.Z, m.R, k)); mat.SetShaderParameter("body_go", new Vector3(MathF.Sin(m.Yaw), MathF.Cos(m.Yaw), m.SpeedNow)); }
    /// <summary>Lays foam on the water: a round patch of radius r, ragged, that dies away like a wake.</summary>
    public void Foam(float x, float z, float r, float strength) => wake.Patch(x, z, r, strength);
    /// <summary>For pictures that play ahead without drawing: the wakes go on, every sixth step, so that they are as old as the swim.</summary>
    public void Ahead(World world, Monster m) { if (world.Tick % 6 != 0) return; wake.Begin(m.X, m.Z, m.R, 6 * World.Dt); foreach (var o in world.Monsters) if (o.Alive) wake.Body(o); wake.Arms(6 * World.Dt); }
    /// <summary>A small picture of heights drawn by the card with the same uniforms, for the check against core.</summary>
    public ShaderMaterial Probe(Vector4 area) { var p = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/probe.gdshader") }; foreach (var n in new[] { "coast", "half_size", "time", "waves", "wave_t", "gale" }) p.SetShaderParameter(n, mat.GetShaderParameter(n)); p.SetShaderParameter("area", area); return p; }
    static ArrayMesh Rings()
    {
        const int A = 448; var ring = new System.Collections.Generic.List<float>(); for (float d = 0.5f; d < 130000; d *= d is > 5 and < 90 ? 1.013f : 1.05f) ring.Add(d); int R = ring.Count; /* finest where the breakers stand */ var v = new Vector3[A * R + 1]; var ix = new int[A * 3 + (R - 1) * A * 6]; int q = 0; v[A * R] = Vector3.Zero;
        for (int r = 0; r < R; r++) { float d = ring[r]; for (int a = 0; a < A; a++) { float th = (a + 0.5f * (r & 1)) * Num.Tau / A; v[r * A + a] = new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d); } }
        for (int a = 0; a < A; a++) { ix[q++] = A * R; ix[q++] = a; ix[q++] = (a + 1) % A; }
        for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, n = o + A; ix[q++] = o + a; ix[q++] = n + a; ix[q++] = n + b; ix[q++] = o + a; ix[q++] = n + b; ix[q++] = o + b; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
