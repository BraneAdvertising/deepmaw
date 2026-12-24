using System;
using Godot;

namespace Deepmaw;

/// <summary>The bolt itself: one draw call, bent in the vertex program, so a new one costs nothing. It is lit by the flash (look_flash) and has no size without it.</summary>
public partial class Bolt : MeshInstance3D
{
    ShaderMaterial mat;
    public override void _Ready()
    {
        const int Stem = 72, Arm = 20, Arms = 6; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); int n = 0; var rnd = new RandomNumberGenerator { Seed = 9 };
        for (int a = 0; a <= Arms; a++)
        {
            int k = a == 0 ? Stem : Arm; var c = new Color(a / 8f, a == 0 ? 0 : rnd.RandfRange(.12f, .7f), 0);
            for (int i = 0; i <= k; i++) for (int s = -1; s <= 1; s += 2) { st.SetColor(c); st.SetUV(new Vector2(s, i / (float)k)); st.AddVertex(new Vector3(s, i, a)); }
            for (int i = 0; i < k; i++) { int o = n + 2 * i; foreach (int j in new[] { 0, 1, 2, 1, 3, 2 }) st.AddIndex(o + j); } n += 2 * (k + 1);
        }
        Mesh = st.Commit(); MaterialOverride = mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/bolt.gdshader") }; CustomAabb = new Aabb(new Vector3(-1e5f, -1e5f, -1e5f), new Vector3(2e5f, 2e5f, 2e5f)); CastShadow = ShadowCastingSetting.Off; TopLevel = true; Visible = false;
    }
    /// <summary>A new one. from: the lens; dir: where; away, high: metres; power 0: hidden in the clouds, only its flash is seen.</summary>
    public void Strike(Vector3 from, Vector2 dir, float away, float high, float power, float dice)
    {
        void S(string n, Variant v) => mat.SetShaderParameter(Names.Of(n), v); S("foot", new Vector3(from.X + dir.X * away, 0, from.Z + dir.Y * away)); S("high", high); S("power", power); S("dice", dice);
    }
    /// <summary>Shown (without size) as long as it rains, so that its program is made while loading.</summary>
    public void Follow(Camera3D cam, float rain) { Visible = rain > .02f && cam != null && cam.GlobalPosition.Y > 0; if (Visible) mat.SetShaderParameter(Names.Of("pixel"), 2 * MathF.Tan(Mathf.DegToRad(cam.Fov) / 2) / GetViewport().GetVisibleRect().Size.Y); }
}
