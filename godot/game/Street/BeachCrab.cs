using System;
using Deepmaw.SeaModels;
using Godot;

namespace Deepmaw;

/// <summary>The crab of the beach out of assets/sea_life/snow_crab, brought to half width 1 with its feet on 0, for Herd.</summary>
public static class BeachCrab
{
    static ArrayMesh[] made; static ShaderMaterial mat;
    /// <summary>Another small thing of the beach (starfish, shell), three stages, half as wide as 1, with the model's own surface.</summary>
    public static Mesh[] Still(string name)
    {
        var g = SeaAnimal.Scene(name).Instantiate<Node3D>(); var l = SeaAnimal.Levels(g); var box = l[0].Mesh.GetAabb(); float k = 2 / MathF.Max(box.Size.X, box.Size.Z); var mid = box.Position + box.Size / 2; var r = new Mesh[3]; for (int i = 0; i < 3; i++)
        {
            var from = (ArrayMesh)l[Math.Min(i, l.Length - 1)].Mesh; var a = from.SurfaceGetArrays(0); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); for (int q = 0; q < v.Length; q++) v[q] = new Vector3(v[q].X - mid.X, v[q].Y - box.Position.Y, v[q].Z - mid.Z) * k; a[(int)Mesh.ArrayType.Vertex] = v; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, a); m.SurfaceSetMaterial(0, l[0].Mesh.SurfaceGetMaterial(0)); r[i] = m;
        }
        g.Free(); return r;
    }
    /// <param name="far">0 to 2: the stages of the model</param>
    public static ArrayMesh Of(int far)
    {
        if (made == null)
        {
            var g = SeaAnimal.Scene("snow_crab").Instantiate<Node3D>(); var l = SeaAnimal.Levels(g); var box = l[0].Mesh.GetAabb(); float k = 2 / MathF.Max(box.Size.X, box.Size.Z); bool across = box.Size.X >= box.Size.Z; var mid = box.Position + box.Size / 2; var b = (BaseMaterial3D)l[0].Mesh.SurfaceGetMaterial(0);
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/street/crab.gdshader") }; mat.SetShaderParameter("albedo_tex", b.AlbedoTexture); mat.SetShaderParameter("normal_tex", b.NormalTexture); made = new ArrayMesh[3];
            for (int i = 0; i < 3; i++)
            {
                var a = ((ArrayMesh)l[i].Mesh).SurfaceGetArrays(0); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var n = a[(int)Mesh.ArrayType.Normal].AsVector3Array(); for (int q = 0; q < v.Length; q++) { var p = new Vector3(v[q].X - mid.X, v[q].Y - box.Position.Y, v[q].Z - mid.Z) * k; v[q] = across ? p : new Vector3(p.Z, p.Y, -p.X); if (!across) n[q] = new Vector3(n[q].Z, n[q].Y, -n[q].X); }
                a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Normal] = n; a[(int)Mesh.ArrayType.Tangent] = default; var st = new ArrayMesh(); st.Surface(Mesh.PrimitiveType.Triangles, a); var t = new SurfaceTool(); t.CreateFrom(st, 0); t.GenerateTangents(); made[i] = t.Commit(); made[i].SurfaceSetMaterial(0, mat);
            }
            g.Free();
        }
        return made[far];
    }
}
