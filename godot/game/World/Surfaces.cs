using Godot;

namespace Deepmaw;

/// <summary>Shared pictures and materials: every shader is loaded once.</summary>
public static class Surfaces
{
    /// <summary>Layers of photographed surfaces (tools/port/speedtest_assets.py): facades, walls, ground, each _col and _nrm (normal x, normal y, roughness).</summary>
    public static TextureLayered Layers(string name) => GD.Load<TextureLayered>("res://assets/town/" + name + ".webp");
    public static ShaderMaterial Mat(string shader, params (string, Variant)[] with) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/" + shader + ".gdshader") }; foreach (var (k, v) in with) m.SetShaderParameter(k, v); return m; }
    /// <summary>Many copies of a mesh in one draw call; buf: 16 numbers for each (transform by rows, then INSTANCE_CUSTOM).</summary>
    public static MultiMesh Many(Mesh m, int n, float[] buf = null) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = n }; if (buf != null) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); return mm; }
    public static void Put(float[] f, int o, float yaw, float size, float x, float y, float z) { float s = Mathf.Sin(yaw) * size, c = Mathf.Cos(yaw) * size; f[o] = c; f[o + 1] = 0; f[o + 2] = s; f[o + 3] = x; f[o + 4] = 0; f[o + 5] = size; f[o + 6] = 0; f[o + 7] = y; f[o + 8] = -s; f[o + 9] = 0; f[o + 10] = c; f[o + 11] = z; }
}
