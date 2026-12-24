using System;
using Godot;

namespace Deepmaw;

/// <summary>The sea seen from very high up: beyond the mesh of the waves (130 km), and from 30 to 70 km of height in place of it, to the other side of the ball, one draw call of 17 000 triangles; only there when an eye is high enough to see that far.</summary>
public partial class FarSea : MeshInstance3D
{
    const float From = 3e3f, To = 0.995f * MathF.PI * Ball.Earth;
    public override void _Ready()
    {
        const int A = 96, R = 90; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float d = From * MathF.Pow(To / From, r / (R - 1f)), th = a * MathF.Tau / A; st.SetNormal(Vector3.Up); st.AddVertex(new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d)); }
        for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; st.AddIndex(o + a); st.AddIndex(p + a); st.AddIndex(p + b); st.AddIndex(o + a); st.AddIndex(p + b); st.AddIndex(o + b); }
        Mesh = st.Commit(); MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/far_sea.gdshader"), RenderPriority = 1 /* over the waves, under the clouds */ }; CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false; CustomAabb = new Aabb(new Vector3(-3e7f, -2e7f, -3e7f), new Vector3(6e7f, 4e7f, 6e7f));
    }
    /// <summary>After Ball.Follow. It lies round the point the ball touches, so its rings stay even; its patterns go by the place on the Earth.</summary>
    public void Follow(float eye, bool warm) { Visible = Ball.K > 0 && MathF.Sqrt(2 * eye / Ball.K) > 90e3f || warm; if (Visible) { Position = new Vector3(Ball.At.X, 0, Ball.At.Y); ((ShaderMaterial)MaterialOverride).SetShaderParameter(Names.Of("cover"), Mathf.SmoothStep(25e3f, 70e3f, eye)); } }
}
