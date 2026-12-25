using System.Collections.Generic;
using Deepmaw.Core.Modes;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Draws what the person of the maker's mode has made (core/Modes/Maker): the mesh of the recipe where the rules say the thing is, fire on what burns, and a flash of light in which a new one appears.</summary>
public partial class MakerView : Node3D
{
    sealed class One { public MeshInstance3D Mesh; public CpuParticles3D Fire; public float Born; }
    public Maker Maker; readonly Dictionary<Maker.Made, One> shown = new(); readonly List<Maker.Made> gone = new(); ShaderMaterial mat; OmniLight3D glow; Godot.Mesh flame; StandardMaterial3D hot;

    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/street/made.gdshader") }; AddChild(glow = new OmniLight3D { LightColor = new Color(1, 0.5f, 0.2f), OmniRange = 14, LightEnergy = 0 }); hot = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, AlbedoTexture = new GradientTexture2D { Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0), Gradient = new Gradient { Colors = new[] { Colors.White, new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } } }; flame = new QuadMesh { Size = Vector2.One, Material = hot };
    }
    static ArrayMesh Build(Thing t)
    {
        var m = t.Draw(0); int n = m.At.Count; var v = new Vector3[n]; var q = new Vector3[n]; var c = new Color[n]; var u = new Vector2[n]; var w = new Vector2[n]; for (int i = 0; i < n; i++) { var s = Stuffs.All[m.Look[i]]; v[i] = new(m.At[i].X, m.At[i].Y, m.At[i].Z); q[i] = new(m.Normal[i].X, m.Normal[i].Y, m.Normal[i].Z); uint k = m.Colour[i]; c[i] = new Color((k >> 16 & 255) / 255f, (k >> 8 & 255) / 255f, (k & 255) / 255f).SrgbToLinear(); u[i] = new(s.Rough, s.Metal); w[i] = new(s.Name == "light" ? 1.6f : 0, 0); }
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = v; a[(int)Godot.Mesh.ArrayType.Normal] = q; a[(int)Godot.Mesh.ArrayType.Color] = c; a[(int)Godot.Mesh.ArrayType.TexUV] = u; a[(int)Godot.Mesh.ArrayType.TexUV2] = w; a[(int)Godot.Mesh.ArrayType.Index] = m.Index.ToArray(); var r = new ArrayMesh(); r.Surface(Godot.Mesh.PrimitiveType.Triangles, a); return r;
    }
    static Transform3D At(Body b, float t)
    {
        Quaternion Q(Pose p) => new Basis(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z)).Orthonormalized().GetRotationQuaternion(); var turn = new Basis(Q(b.WasTurn).Slerp(Q(b.Turn), t)); var c = new Vector3(b.Was.X + (b.At.X - b.Was.X) * t, b.Was.Y + (b.At.Y - b.Was.Y) * t, b.Was.Z + (b.At.Z - b.Was.Z) * t); var o = b.Thing.Balance; return new Transform3D(turn, c - turn * new Vector3(o.X, o.Y, o.Z));
    }
    public void Draw(float blend, float dt)
    {
        One bright = null; float most = 0; foreach (var m in Maker.All)
        {
            if (!shown.TryGetValue(m, out var o)) { shown[m] = o = new One { Mesh = new MeshInstance3D { Mesh = Build(m.Body.Thing), MaterialOverride = mat }, Born = m.Body.Piece ? 9 : 0 }; AddChild(o.Mesh); }
            o.Born += dt; var at = At(m.Body, blend); float grow = o.Born < 0.22f ? 0.25f + 0.75f * Mathf.SmoothStep(0, 1, o.Born / 0.22f) : 1; o.Mesh.Transform = at * new Transform3D(Basis.FromScale(Vector3.One * grow), Vector3.Zero);
            float fire = m.Burn > 0 ? m.Sense.Fire : 0; if (fire > 0 && o.Fire == null) AddChild(o.Fire = Flames(m.Body, fire)); if (o.Fire != null) { o.Fire.Emitting = fire > 0; var c = m.Body.Centre; o.Fire.Position = new Vector3(c.X, m.Body.Foot + 0.25f, c.Z); if (fire > most) { most = fire; bright = o; } }
        }
        glow.LightEnergy = bright == null ? 0 : 3.2f * most * (Ui.UiSettings.Flashing ? 0.85f + 0.15f * Mathf.Sin(Maker.World.Time * 23) : 1); if (bright != null) glow.Position = bright.Fire.Position + Vector3.Up * 1.2f;
        gone.Clear(); foreach (var m in shown.Keys) if (m.Body.Gone || !Maker.All.Contains(m)) gone.Add(m); foreach (var m in gone) { shown[m].Mesh.QueueFree(); shown[m].Fire?.QueueFree(); shown.Remove(m); }
    }
    CpuParticles3D Flames(Body b, float fire)
    {
        float wide = Mathf.Max(0.25f, 0.8f * Mathf.Min(b.Half.X, 1.2f)); return new CpuParticles3D { Mesh = flame, Amount = 36, Lifetime = 0.8, Preprocess = 0.5, LocalCoords = false, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(wide, 0.1f, wide), Direction = Vector3.Up, Spread = 12, InitialVelocityMin = 1.2f, InitialVelocityMax = 1.6f + 1.4f * fire, Gravity = new Vector3(0, 1.5f, 0), ScaleAmountMin = 0.3f + 0.3f * fire, ScaleAmountMax = 0.5f + 0.6f * fire, ColorRamp = new Gradient { Colors = new[] { new Color(1, 0.75f, 0.3f, 0.7f), new Color(1, 0.3f, 0.05f, 0.45f), new Color(0.25f, 0.05f, 0.02f, 0) }, Offsets = new[] { 0f, 0.45f, 1f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
}
