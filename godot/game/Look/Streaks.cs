using Godot;

namespace Deepmaw;

/// <summary>The cards on which lamps stand mirrored in a wet street (shaders/look/streak.gdshader): a second surface of the mesh that already lies on the road for each lamp or car, so no further list has to be kept.</summary>
public static class Streaks
{
    /// <summary>ground: the pool of light that lies there already. lights: where one hangs, its colour, and the way it shines (up: all round).</summary>
    public static ArrayMesh With(PlaneMesh ground, float power, params (Vector3 at, Color c, Vector3 way)[] lights)
    {
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ground.GetMeshArrays()); m.SurfaceSetMaterial(0, ground.Material); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (at, c, way) in lights) foreach (var uv in new[] { new Vector2(0, 0), new(1, 0), new(1, 1), new(0, 0), new(1, 1), new(0, 1) }) { st.SetColor(c); st.SetNormal(way); st.SetUV(uv); st.AddVertex(at); }
        st.Commit(m); var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/streak.gdshader"), RenderPriority = 1 }; mat.SetShaderParameter(Names.Of("power"), power); m.SurfaceSetMaterial(1, mat); return m;
    }
}
