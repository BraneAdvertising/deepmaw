using System;
using Godot;

namespace Deepmaw;

/// <summary>The shadows of the clouds on sea and land from some height on, and the clouds themselves below whoever has grown above them: one draw call.</summary>
public partial class Deck : MeshInstance3D
{
    const float Top = 1200, Thick = 300; ShaderMaterial mat; public float Stand = 20; Vector2 drift; float faint = -1;
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/deck.gdshader"), RenderPriority = 20 /* after the sea, which is drawn among the see-through things too */ }; mat.SetShaderParameter(Names.Of("thick"), Thick); Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 24, SubdivideDepth = 24 }; MaterialOverride = mat; CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false; ExtraCullMargin = 16000;
    }
    /// <param name="warm">draw it though nobody is up there: its program is made while loading</param>
    public void Follow(Camera3D cam, LookWeather w, Tone t, Vector3 sun, float dt, bool warm)
    {
        drift += SkyDome.Wind * (SkyDome.Speed * 1000 * dt); if (cam == null) { Visible = false; return; } float y = cam.GlobalPosition.Y, share = Mathf.Lerp(0.48f, 1.15f, Mathf.SmoothStep(0, .75f, w.Dark));
        float on = Mathf.SmoothStep(35, 200, y) * (1 - t.Night) * (1 - Mathf.SmoothStep(.1f, .6f, w.Dark)) * .62f * Mathf.SmoothStep(.03f, .2f, sun.Y); if (MathF.Abs(on - faint) > .002f || on > 0) { faint = on; var off = drift - new Vector2(sun.X, sun.Z) / MathF.Max(sun.Y, .2f) * Top; RenderingServer.GlobalShaderParameterSet(Names.Of("look_shade"), new Vector4(off.X, off.Y, on, share)); }
        float show = Mathf.SmoothStep(Top + 30, Top + 400, y); Visible = show > .004f || warm; if (!Visible) return;
        float reach = cam.Far * .95f; Position = new Vector3(cam.GlobalPosition.X, warm && show < .004f ? cam.GlobalPosition.Y - 5 : Top, cam.GlobalPosition.Z); Scale = new Vector3(reach, 1, reach);
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); S("drift", drift); S("share", share); S("amount", MathF.Max(show, warm ? .01f : 0)); S("lit", t.Lit); S("shade", t.Shade); S("sun", sun); S("near", Stand);
    }
}
