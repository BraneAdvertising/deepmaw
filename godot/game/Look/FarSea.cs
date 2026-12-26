using System;
using Godot;

namespace Deepmaw;

/// <summary>The sea seen from very high up: beyond the mesh of the waves (130 km), and from 30 to 70 km of height in place of it, to the other side of the ball, one draw call of 17 000 triangles; only there when an eye is high enough to see that far.</summary>
public partial class FarSea : MeshInstance3D
{
    MeshInstance3D solid; /* the same without seeing through, once it hides everything: only then it takes the shadow of whoever stands on it */
    const float From = 3e3f, To = 0.995f * MathF.PI * Ball.Earth;
    public override void _Ready()
    {
        const int A = 96, R = 90; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float d = From * MathF.Pow(To / From, r / (R - 1f)), th = a * MathF.Tau / A; st.SetNormal(Vector3.Up); st.AddVertex(new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d)); }
        for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; st.AddIndex(o + a); st.AddIndex(p + a); st.AddIndex(p + b); st.AddIndex(o + a); st.AddIndex(p + b); st.AddIndex(o + b); }
        Mesh = st.Commit(); MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/far_sea.gdshader"), RenderPriority = 1 /* over the waves, under the clouds */ }; CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false; AddChild(solid = new MeshInstance3D { Mesh = Mesh, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/far_sea_solid.gdshader") }, CastShadow = ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-3e7f, -2e7f, -3e7f), new Vector3(6e7f, 4e7f, 6e7f)), Visible = false }); CustomAabb = new Aabb(new Vector3(-3e7f, -2e7f, -3e7f), new Vector3(6e7f, 4e7f, 6e7f));
    }
    /// <summary>It is drawn; it hides the waves altogether, so that they need not be drawn.</summary>
    public static bool Seen { get; private set; } public static bool Over { get; private set; } static bool Sees(float eye) => !Deck.Off /* the Earth is swallowed */ && Ball.K > 0 && MathF.Sqrt(2 * eye / Ball.K) > 90e3f;
    /// <summary>After Ball.Follow. It lies round the point the ball touches, so its rings stay even; its patterns go by the place on the Earth.</summary>
    public override void _ExitTree() => Seen = Over = false;
    public void Follow(float eye, Vector3 sun, bool warm) { Seen = FarSea.Sees(eye); Over = Seen && eye > 72e3f; Visible = Seen || warm; solid.Visible = Over || warm; Transparency = Over && !warm ? 1 : 0; if (Visible) { Position = new Vector3(Ball.At.X, 0, Ball.At.Y); foreach (var m in new[] { (ShaderMaterial)MaterialOverride, (ShaderMaterial)solid.MaterialOverride }) { m.SetShaderParameter(Names.Of("cover"), Mathf.SmoothStep(25e3f, 70e3f, eye)); m.SetShaderParameter(Names.Of("sun"), sun); m.SetShaderParameter(Names.Of("lift"), MathF.Max(.40f * Mathf.SmoothStep(40e3f, 90e3f, eye) /* the shadow of a giant is blue from the sky, not a black hole */, 1.5f * Mathf.SmoothStep(1.5e6f, 6e6f, eye))); } } }
}
