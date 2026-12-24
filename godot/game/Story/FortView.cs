using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Fort Calder (core/Story/Fort.cs): the concrete with its runway, the fence that falls where somebody walks through it, the buildings (assets/story/fort.glb) and what is left of them, and Hangar 9 with its doors, its lamp and its sign.</summary>
public partial class FortView : Node3D
{
    sealed class Built { public Structure S; public Node3D Root; public MeshInstance3D Body, Dish; public bool Fell; public float Smoke; }
    readonly World w; readonly Fort f; readonly Fx fx; readonly List<Built> built = new(); MultiMesh fence, net; readonly MeshInstance3D[] door = new MeshInstance3D[2]; readonly OmniLight3D[] lamp = new OmniLight3D[2]; readonly List<(MeshInstance3D Bulb, float Beat)> bulbs = new(); ShaderMaterial paint, burnt; OmniLight3D inside; Node3D nine; bool quenched; float t; readonly RandomNumberGenerator rnd = new() { Seed = 6 };
    public FortView() { } public FortView(World world, Fort fort, Fx effects) { w = world; f = fort; fx = effects; }
    float Ground(float x, float z) => MathF.Max(0, w.Island.HeightAt(x, z));
    public override void _Ready()
    {
        var models = ShoreView.Models("res://assets/story/fort.glb"); paint = Surfaces.Mat("story/works", ("burnt", 0f)); burnt = Surfaces.Mat("story/works", ("burnt", 1f)); Pad(); var red = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = new(1, 0.1f, 0.06f), EmissionEnergyMultiplier = 5 };
        foreach (var s in f.Works_)
        {
            var b = new Built { S = s, Root = new Node3D { Position = new(s.X, s.Y, s.Z), Rotation = new(0, s.Yaw, 0) }, Fell = s.Down }; AddChild(b.Root); b.Root.Visible = !s.Down; b.Root.AddChild(b.Body = new MeshInstance3D { Mesh = models[s.Name], MaterialOverride = paint }); built.Add(b); void Bulb(float x, float y, float z, float r) { var m = new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 10, Rings = 5 }, Position = new(x, y, z), MaterialOverride = red, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; b.Root.AddChild(m); bulbs.Add((m, x + z)); }
            if (s.Kind == Works.Radar) { b.Root.AddChild(b.Dish = new MeshInstance3D { Mesh = models["radar_dish"], MaterialOverride = paint, Position = new(0, 23.2f, 0) }); Bulb(0, 23, 0, 0.35f); } if (s.Kind == Works.Tower) Bulb(2, 25.2f, 2, 0.3f); if (s.Kind == Works.Watch) { var l = new SpotLight3D { Position = new(1.1f, 9.5f, 1.8f), Rotation = new(-0.5f, MathF.PI, 0), SpotRange = 60, SpotAngle = 20, LightEnergy = 4, LightColor = new(1, 0.95f, 0.82f) }; b.Root.AddChild(l); }
            if (s.Kind != Works.Hangar9) continue; nine = b.Root; for (int i = 0; i < 2; i++) { int side = i * 2 - 1; b.Root.AddChild(door[i] = new MeshInstance3D { Mesh = models["hangar9_door"], MaterialOverride = paint, Position = new(side * 18, 0, 36.2f), Scale = new(side < 0 ? 1 : -1, 1, 1) }); var no = Sign("9", 0.11f, new(0.72f, 0.62f, 0.32f)); no.Position = new(0, 44, 1); if (side > 0) no.Scale = new(-1, 1, 1); door[i].AddChild(no); Bulb(side * 38, 65, 36.2f, 0.9f); b.Root.AddChild(lamp[i] = new OmniLight3D { Position = new(side * 36, 62, 42), OmniRange = 60, LightColor = new(1, 0.12f, 0.07f), LightEnergy = 0 }); }
            var name = Sign("HANGAR 9", 0.05f, new(0.8f, 0.7f, 0.38f)); name.Position = new(0, 71, 35.9f); b.Root.AddChild(name); b.Root.AddChild(inside = new OmniLight3D { Position = new(0, 40, 0), OmniRange = 75, LightColor = new(1, 0.45f, 0.3f), LightEnergy = 0 });
        }
        fence = Many(models["fence"], paint); net = Many(new QuadMesh { Size = new(8, 2.9f), CenterOffset = new(4, 1.55f, 0) }, new StandardMaterial3D { AlbedoTexture = Wire(), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, Uv1Scale = new(16, 6, 1), Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.3f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Metallic = 0.4f, Roughness = 0.5f }); for (int i = 0; i < f.Fence.Count; i++) Post(i, 0);
        MultiMesh Many(Mesh m, Material mat) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = f.Fence.Count }; AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CustomAabb = new Aabb(new(f.Bx - 160, -20, f.Bz - 160), new(320, 80, 320)) }); return mm; }
    }
    static Label3D Sign(string s, float pixel, Color c) => new() { Text = s, Font = Ui.UiStyle.Font(900), FontSize = 160, PixelSize = pixel, OutlineSize = 0, Modulate = c, Shaded = true, DoubleSided = false };
    static ImageTexture Wire() { const int n = 32; var im = Image.CreateEmpty(n, n, true, Image.Format.Rgba8); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int a = (x + y) % n, b = (x - y + n) % n; bool on = a < 3 || b < 3; im.SetPixel(x, y, new Color(0.55f, 0.58f, 0.57f, on ? 1 : 0)); } im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im); }
    void Post(int i, float lean) { var (x, z, yaw) = f.Fence[i]; var at = new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, lean), new(x, Ground(x, z), z)); fence.SetInstanceTransform(i, at); net.SetInstanceTransform(i, at); }
    /// <summary>Concrete slabs that follow the ground, painted with a runway, taxi lines, a road from the gate and two landing places.</summary>
    void Pad()
    {
        var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.Triangles); const float cell = 4; int nu = (int)(2 * f.HalfU / cell), nv = (int)(2 * f.HalfV / cell); for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { float u = -f.HalfU + 2 * f.HalfU * i / nu, v = -f.HalfV + 2 * f.HalfV * j / nv; var (x, z) = f.At(u, v); float e = 1.5f, gx = Ground(x + e, z) - Ground(x - e, z), gz = Ground(x, z + e) - Ground(x, z - e); s.SetNormal(new Vector3(-gx, 2 * e, -gz).Normalized()); s.SetUV(new(u / f.HalfU * 116, v / f.HalfV * 116)); s.AddVertex(new(x, Ground(x, z) + 0.17f, z)); }
        bool turned = f.At(1, 0).X - f.Bx is var ux && f.At(0, 1).Z - f.Bz is var fz && ux * fz - (f.At(0, 1).X - f.Bx) * (f.At(1, 0).Z - f.Bz) > 0; for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = j * (nu + 1) + i; int[] q = turned ? new[] { k, k + 1, k + nu + 1, k + 1, k + nu + 2, k + nu + 1 } : new[] { k, k + nu + 1, k + 1, k + 1, k + nu + 1, k + nu + 2 }; foreach (int o in q) s.AddIndex(o); }
        AddChild(new MeshInstance3D { Mesh = s.Commit(), MaterialOverride = Surfaces.Mat("story/pad"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    /// <summary>Hangar 9 is left out of the picture while it stands between the lens and the hero.</summary>
    public void Draw(Vector3 eye, Vector3 hero, float size, bool scene, float dt)
    {
        t += dt; foreach (var (b, beat) in bulbs) b.Visible = (t * 1.2f + beat * 0.13f) % 1 < 0.55f; float alarm = f.Doors > 0 && f.Doors < 1 || scene && f.Revealed ? MathF.Max(0, MathF.Sin(5 * t)) : 0; foreach (var l in lamp) l.LightEnergy = 14 * alarm; inside.LightEnergy = 3 * f.Doors; for (int i = 0; i < 2; i++) { int side = i * 2 - 1; float u = f.Doors; door[i].Position = new(side * (18 + 37 * u * u * (3 - 2 * u)), 0, 36.2f); }
        if (f.Doors > 0 && !quenched) { quenched = true; var q = f.Nine; fx?.Quench(new(q.X + 35 * MathF.Sin(q.Yaw), q.Y + 42, q.Z + 35 * MathF.Cos(q.Yaw)), 44); } nine.Visible = scene || !Between(eye, hero + Vector3.Up * 1.25f * size);
        foreach (var b in built)
        {
            var s = b.S; if (b.Dish != null) b.Dish.Rotation = new(s.Down ? 0.9f : 0, b.Dish.Rotation.Y + (s.Down ? 0 : 1.2f * dt), 0); if (!s.Down) continue; if (!b.Fell) { b.Fell = true; b.Body.MaterialOverride = burnt; if (b.Dish != null) b.Dish.MaterialOverride = burnt; foreach (var c in b.Root.GetChildren()) if (c is Light3D l) l.Visible = false; fx?.Fire(new(s.X, s.Y + 0.15f * s.High, s.Z), 1.2f + 0.16f * s.R, s.Kind == Works.Fuel ? 60 : 35); fx?.Curtain(new(s.X, s.Y, s.Z), s.R, 0.4f * s.High, Vector3.Zero); }
            float k = Math.Clamp((w.Time - s.DownAt) * 0.7f, 0, 1); k *= k * (3 - 2 * k); b.Root.Scale = new(1, 1 - 0.76f * k, 1); b.Root.Rotation = new(0, s.Yaw, s.Tilt * k);
        }
        for (int i = 0; i < f.FenceDown.Length; i++) if (f.FenceDown[i] >= 0 && w.Time - f.FenceDown[i] < 1) Post(i, MathF.Min(1.45f, 3.5f * (w.Time - f.FenceDown[i])));
    }
    bool Between(Vector3 a, Vector3 b) { var s = f.Nine; float c = MathF.Cos(s.Yaw), n = MathF.Sin(s.Yaw); for (int i = 0; i <= 10; i++) { var p = a.Lerp(b, i * 0.09f); float x = p.X - s.X, z = p.Z - s.Z; if (p.Y < s.Y + 75 && MathF.Abs(x * c - z * n) < 41 && MathF.Abs(x * n + z * c) < 37) return true; } return false; }
}
