using System;
using Godot;

namespace Deepmaw;

/// <summary>The shadows of the clouds on sea and land from some height on, and the clouds themselves below whoever has grown above them: one draw call.</summary>
public partial class Deck : MeshInstance3D
{
    /// <summary>The Earth is swallowed (game/Scale): no clouds.</summary>
    public static bool Off;
    const float Foot = 850; float was = -1, small = -1; public int Steps = 24; ShaderMaterial mat; public float Stand = 20; Vector2 drift; float faint = -1;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/deck.gdshader"), RenderPriority = 20 /* after the sea, which is drawn among the see-through things too */ }; Mesh = Rings(); MaterialOverride = mat; CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false; ExtraCullMargin = 16000;
    }
    /// <summary>A disc of radius 1 in rings that grow outwards, so that it can lie on the ball.</summary>
    static ArrayMesh Rings()
    {
        const int A = 72, R = 40; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetNormal(Vector3.Up); st.AddVertex(Vector3.Zero);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float d = MathF.Pow(10, -3f * (1 - r / (R - 1f))), th = a * MathF.Tau / A; st.SetNormal(Vector3.Up); st.AddVertex(new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d)); }
        for (int a = 0; a < A; a++) { int b = (a + 1) % A; st.AddIndex(0); st.AddIndex(1 + a); st.AddIndex(1 + b); for (int r = 0; r + 1 < R; r++) { int o = 1 + r * A, p = o + A; st.AddIndex(o + a); st.AddIndex(p + a); st.AddIndex(p + b); st.AddIndex(o + a); st.AddIndex(p + b); st.AddIndex(o + b); } } return st.Commit();
    }
    /// <summary>How high the towers reach over the foot of the clouds: they grow with whoever looks down on them, slowly enough that nobody sees it, 9 km at most.</summary>
    static float Tall(float eye) => Mathf.Clamp(0.22f * (eye - Foot), 500, 9000);
    /// <param name="y">height of the eye without its shaking (ChaseCamera.Steady)</param>
    /// <param name="warm">draw it though nobody is up there: its program is made while loading</param>
    public void Follow(Camera3D cam, float y, LookWeather w, Tone t, Vector3 sun, float dt, bool warm)
    {
        drift += SkyDome.Wind * (SkyDome.Speed * 1000 * dt); if (cam == null) { Visible = false; return; } y = Ball.High(y); float share = Mathf.Lerp(0.46f, 1.15f, Mathf.SmoothStep(0, .75f, w.Dark)), thick = Tall(y), top = Foot + thick;
        float on = Mathf.SmoothStep(22, 85, y) * (1 - t.Night) * (1 - Mathf.SmoothStep(.1f, .6f, w.Dark)) * Mathf.Lerp(.85f, .62f, Mathf.SmoothStep(200, 900, y)) * Mathf.SmoothStep(.03f, .2f, sun.Y); if (on > 0 || on != faint) { faint = on; var off = drift - new Vector2(sun.X, sun.Z) / MathF.Max(sun.Y, .2f) * (Foot + .25f * thick); RenderingServer.GlobalShaderParameterSet(Names.Of("look_shade"), new Vector4(off.X, off.Y, on, share)); }
        float little = 1 - Mathf.SmoothStep(260, 700, y); if (little != small) RenderingServer.GlobalShaderParameterSet(Names.Of("look_small"), small = little);
        float wide = Mathf.SmoothStep(1500, 14000, y) + Mathf.SmoothStep(20e3f, 160e3f, y); if (wide != was) RenderingServer.GlobalShaderParameterSet(Names.Of("look_wide"), was = wide);
        float show = Mathf.SmoothStep(top + 100, top + 900, y); if (Off) show = 0; Visible = show > .004f || warm; if (!Visible) return;
        float reach = MathF.Min(cam.Far * .95f, 2e7f /* to the other side of the Earth */), k = Mathf.SmoothStep(.9f, 1, Ball.Space); /* seen from space it is drawn from the ball's own top */ Position = new Vector3(Mathf.Lerp(cam.GlobalPosition.X, Ball.At.X, k), warm && show < .004f ? cam.GlobalPosition.Y - 5 : top, Mathf.Lerp(cam.GlobalPosition.Z, Ball.At.Y, k)); Scale = new Vector3(reach, 1, reach); float edge = Ball.K > 0 ? MathF.Sqrt(2 * y / Ball.K) : reach;
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); S("drift", drift); S("thick", thick); S("steps", Steps); S("fine", Main.ArgF("fine", Steps < 16 ? 1 : .65f)); S("amount", MathF.Max(show, warm ? .01f : 0)); S("lit", t.Lit); S("shade", t.Shade); S("air", t.Hor * .45f + t.Away * .55f); S("sun", sun); S("near", Stand); S("reach", edge);
    }
}
