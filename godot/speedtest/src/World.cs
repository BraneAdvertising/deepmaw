// Builds the scene of the test and draws the crowd each picture: sky, sun, air, ground, sea, 6000 houses in pieces of 300 m, trees, people, cars, the giant.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using SpeedTest.Core;

namespace SpeedTest;

public sealed partial class World : Node3D
{
    public Godot.Environment Env; public DirectionalLight3D Sun; public Giant Giant; public Crowd Crowd; public CityPlan Plan; public GpuParticles3D Dust; public float Shake;
    readonly List<GeometryInstance3D> _near = new(), _far = new(), _treeNear = new(), _treeFar = new(); MeshInstance3D _sea; MultiMesh _people; readonly MultiMesh[] _cars = new MultiMesh[3]; float[] _pb; readonly float[][] _cb = new float[3][]; readonly int[] _cn = new int[3]; readonly int[] _slot; float _seen = 400; public int Triangles; public const int People = 3000, Cars = 600;
    readonly float[] _flat = new float[Cars];

    public World() { Crowd = new Crowd(People, Cars); _slot = new int[Cars]; }
    static TextureLayered Tex(string n) => GD.Load<TextureLayered>("res://assets/" + n + ".jpg");
    static ShaderMaterial Mat(string n, params (string, Variant)[] p) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/" + n + ".gdshader") }; foreach (var (k, v) in p) m.SetShaderParameter(k, v); return m; }

    /// <summary>The build in steps, so that the loading bar can move: each yields what it has done.</summary>
    public IEnumerable<string> Build()
    {
        Sky(); yield return "sky";
        Plan = new CityPlan(); yield return "plan";
        var gc = Tex("ground_col"); var gn = Tex("ground_nrm"); var img = Image.CreateEmpty(CityPlan.Cols, CityPlan.Rows, false, Image.Format.R8); for (int r = 0; r < CityPlan.Rows; r++) for (int c = 0; c < CityPlan.Cols; c++) img.SetPixel(c, r, Plan.Park[r * CityPlan.Cols + c] ? Colors.White : Colors.Black);
        var gm = Mat("ground", ("ground_col", gc), ("ground_nrm", gn), ("parks", ImageTexture.CreateFromImage(img))); foreach (var m in Shapes.Ground(gm)) AddChild(new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); yield return "ground";
        Houses(gc, gn); yield return "houses"; Occluders(); yield return "occluders"; Trees(); yield return "trees"; Sea(); yield return "sea"; Movers(); yield return "crowd";
        Giant = new Giant { Position = new Vector3(0, 0, -330) }; AddChild(Giant); Giant.Hit += p => { Shake = 1; Dust.GlobalPosition = p + new Vector3(0, 0.3f, 0); Dust.Restart(); }; DustPuff(); yield return "giant";
    }
    void Sky()
    {
        var pano = GD.Load<Texture2D>("res://assets/sky.hdr"); Env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new PanoramaSkyMaterial { Panorama = pano, EnergyMultiplier = 0.95f }, RadianceSize = Sky_.Size256, ProcessMode = Sky_.Quality }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.85f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.12f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogLightColor = new Color(0.62f, 0.73f, 0.86f), FogLightEnergy = 0.95f, FogDensity = 0.00013f, FogAerialPerspective = 0.35f, FogSkyAffect = 0, FogSunScatter = 0.12f,
            SsaoRadius = 2.2f, SsaoIntensity = 1.7f, SsaoPower = 1.4f, SsilRadius = 6, SsilIntensity = 0.8f, SsrMaxSteps = 40, GlowIntensity = 0.55f, GlowBloom = 0.02f, GlowHdrThreshold = 1.4f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            VolumetricFogDensity = 0.0005f, VolumetricFogAlbedo = new Color(0.9f, 0.94f, 1), VolumetricFogLength = 700, VolumetricFogDetailSpread = 2.2f, VolumetricFogAnisotropy = 0.55f, VolumetricFogSkyAffect = 0, AdjustmentEnabled = true, AdjustmentContrast = 1.12f, AdjustmentSaturation = 1.12f };
        AddChild(new WorldEnvironment { Environment = Env });
        // the sun where the picture of the sky has it: 0.5947 round, 0.2334 down
        float a = 0.5947f * Mathf.Tau, p = 0.2334f * Mathf.Pi; var to = new Vector3(Mathf.Sin(a) * Mathf.Sin(p), Mathf.Cos(p), -Mathf.Cos(a) * Mathf.Sin(p)); Sun = new DirectionalLight3D { LightColor = new Color(1, 0.93f, 0.82f), LightEnergy = 2.6f, ShadowEnabled = true, LightAngularDistance = 0.5f, ShadowBias = 0.06f, ShadowNormalBias = 1.6f, DirectionalShadowFadeStart = 0.85f }; AddChild(Sun); Sun.LookAtFromPosition(to * 100, Vector3.Zero);
    }
    static class Sky_ { public const Sky.RadianceSizeEnum Size256 = Godot.Sky.RadianceSizeEnum.Size256; public const Sky.ProcessModeEnum Quality = Godot.Sky.ProcessModeEnum.Quality; }

    const float Piece = 300; static (int, int) At(float x, float z) => ((int)Mathf.Floor(x / Piece), (int)Mathf.Floor(z / Piece));
    static Dictionary<K, List<T>> Group<T, K>(IEnumerable<T> all, Func<T, K> key) { var d = new Dictionary<K, List<T>>(); foreach (var t in all) { var k = key(t); if (!d.TryGetValue(k, out var l)) d[k] = l = new(); l.Add(t); } return d; }
    void Houses(TextureLayered gc, TextureLayered gn)
    {
        var mat = Mat("building", ("facade_col", Tex("facades_col")), ("facade_nrm", Tex("facades_nrm")), ("wall_col", Tex("walls_col")), ("wall_nrm", Tex("walls_nrm")), ("ground_col", gc), ("ground_nrm", gn)); var near = new ArrayMesh[Shapes.Houses]; var far = new ArrayMesh[Shapes.Houses]; for (int i = 0; i < near.Length; i++) { near[i] = Shapes.House(i, true, mat); far[i] = Shapes.House(i, false, mat); }
        foreach (var (k, l) in Group(Plan.Buildings, b => (At(b.X, b.Z), b.Shape)))
        {
            var ((cx, cz), shape) = k; var mid = new Vector3((cx + 0.5f) * Piece, 0, (cz + 0.5f) * Piece); var buf = new float[l.Count * 16]; float top = 0; for (int i = 0; i < l.Count; i++) { var b = l[i]; int o = i * 16; buf[o] = buf[o + 5] = buf[o + 10] = 1; buf[o + 3] = b.X - mid.X; buf[o + 11] = b.Z - mid.Z; buf[o + 12] = b.W; buf[o + 13] = b.D; buf[o + 14] = b.H; buf[o + 15] = b.Skin + Mathf.Clamp(b.Seed, 0.001f, 0.999f); top = Mathf.Max(top, b.H); }
            foreach (bool n in new[] { true, false }) { var mm = Many(n ? near[shape] : far[shape], l.Count, buf); var node = new MultiMeshInstance3D { Multimesh = mm, Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 20, -1, -Piece / 2 - 20), new(Piece + 40, top + 8, Piece + 40)) }; AddChild(node); (n ? _near : _far).Add(node); }
        }
    }
    static MultiMesh Many(Mesh m, int n, float[] buf = null) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = n }; if (buf != null) RenderingServer.MultimeshSetBuffer(mm.GetRid(), buf); return mm; }
    /// <summary>What hides other things: one plain box for each house over 9 m, in pieces.</summary>
    void Occluders()
    {
        foreach (var (_, l) in Group(Plan.Buildings, b => At(b.X, b.Z)))
        {
            var v = new List<Vector3>(); var ix = new List<int>(); foreach (var b in l) { if (b.H < 9 || b.Shape == 2) continue; float s = b.Shape == 1 ? 0.99f : b.Shape == 4 ? 0.7f : 0.98f, h = b.Shape == 1 ? b.H * 0.42f : b.Shape == 3 ? b.H - 3 : b.H * 0.93f, w = b.W * s / 2, d = b.D * s / 2; int k = v.Count; for (int i = 0; i < 8; i++) v.Add(new(b.X + ((i & 1) != 0 ? w : -w), (i & 2) != 0 ? h : 0, b.Z + ((i & 4) != 0 ? d : -d))); foreach (int i in new[] { 0, 2, 3, 0, 3, 1, 5, 7, 6, 5, 6, 4, 4, 6, 2, 4, 2, 0, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3 }) ix.Add(k + i); }
            if (v.Count == 0) continue; var o = new ArrayOccluder3D(); o.SetArrays(v.ToArray(), ix.ToArray()); AddChild(new OccluderInstance3D { Occluder = o });
        }
    }
    void Trees()
    {
        var mat = Mat("tree", ("leaves", GD.Load<Texture2D>("res://assets/leaves.png"))); Mesh near = Shapes.Tree(true, mat), far = Shapes.Tree(false, mat);
        foreach (var (k, l) in Group(Plan.Trees, t => At(t.X, t.Z))) { var mid = new Vector3((k.Item1 + 0.5f) * Piece, 0, (k.Item2 + 0.5f) * Piece); var buf = new float[l.Count * 16]; for (int i = 0; i < l.Count; i++) { var t = l[i]; var b = new Basis(Vector3.Up, t.Turn).Scaled(Vector3.One * t.Size * 1.15f); Put(buf, i * 16, b, new Vector3(t.X - mid.X, 0, t.Z - mid.Z)); } foreach (bool n in new[] { true, false }) { var node = new MultiMeshInstance3D { Multimesh = Many(n ? near : far, l.Count, buf), Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 8, -1, -Piece / 2 - 8), new(Piece + 16, 14, Piece + 16)) }; AddChild(node); (n ? _treeNear : _treeFar).Add(node); } }
    }
    static void Put(float[] f, int o, Basis b, Vector3 p) { f[o] = b.X.X; f[o + 1] = b.Y.X; f[o + 2] = b.Z.X; f[o + 3] = p.X; f[o + 4] = b.X.Y; f[o + 5] = b.Y.Y; f[o + 6] = b.Z.Y; f[o + 7] = p.Y; f[o + 8] = b.X.Z; f[o + 9] = b.Y.Z; f[o + 10] = b.Z.Z; f[o + 11] = p.Z; }
    static Texture2D Noise(bool normal, float freq, FastNoiseLite.NoiseTypeEnum type, float bump = 6)
    {
        var n = new FastNoiseLite { NoiseType = type, Frequency = freq, FractalOctaves = 4, Seed = 3 }; var img = n.GetSeamlessImage(512, 512); if (normal) { img.Convert(Image.Format.Rgba8); img.BumpMapToNormalMap(bump); } img.GenerateMipmaps(normal); return ImageTexture.CreateFromImage(img);
    }
    void Sea()
    {
        var mat = Mat("sea", ("ripples", Noise(true, 0.012f, FastNoiseLite.NoiseTypeEnum.SimplexSmooth)), ("foam", Noise(false, 0.022f, FastNoiseLite.NoiseTypeEnum.Cellular))); _sea = new MeshInstance3D { Mesh = Shapes.Sea(mat), Position = new(0, -1.6f, 200), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-9000, -4, -9000), new(18000, 8, 18000)) }; AddChild(_sea);
    }
    void Movers()
    {
        var all = new Aabb(new(-900, -2, -1300), new(1800, 12, 1300)); _people = Many(Shapes.Person(Mat("person")), People); _pb = new float[People * 16]; AddChild(new MultiMeshInstance3D { Multimesh = _people, CustomAabb = all });
        for (int k = 0; k < 3; k++) { _cars[k] = Many(Shapes.Car(k, Mat("car")), Cars); _cb[k] = new float[Cars * 16]; AddChild(new MultiMeshInstance3D { Multimesh = _cars[k], CustomAabb = all }); }
    }
    void DustPuff()
    {
        var ramp = new Gradient { Offsets = new[] { 0f, 0.15f, 1 }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.34f), new Color(1, 1, 1, 0) } }; var soft = new GradientTexture2D { Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Gradient = new Gradient { Offsets = new[] { 0f, 0.6f, 1 }, Colors = new[] { new Color(1, 1, 1, 0.9f), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) } } };
        var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring, EmissionRingRadius = 5, EmissionRingInnerRadius = 2, EmissionRingHeight = 0.5f, EmissionRingAxis = Vector3.Up, Direction = Vector3.Up, Spread = 40, InitialVelocityMin = 1, InitialVelocityMax = 4, RadialVelocityMin = 3, RadialVelocityMax = 8, Gravity = new(0, -0.7f, 0), DampingMin = 2, DampingMax = 4, ScaleMin = 4, ScaleMax = 9, AngleMin = 0, AngleMax = 360, ColorRamp = new GradientTexture1D { Gradient = ramp }, Color = new(0.68f, 0.63f, 0.56f) };
        var dm = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = soft, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, ProximityFadeEnabled = true, ProximityFadeDistance = 2, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled };
        Dust = new GpuParticles3D { Amount = 90, Lifetime = 2.6, OneShot = true, Explosiveness = 0.95f, Emitting = false, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Material = dm }, VisibilityAabb = new Aabb(new(-30, -2, -30), new(60, 25, 60)) }; AddChild(Dust);
    }
    /// <summary>How far the fine versions reach. The coarse ones begin where the fine ones end.</summary>
    public void Range(float near, float people, float trees)
    {
        foreach (var n in _near) n.VisibilityRangeEnd = near + 212; foreach (var n in _far) n.VisibilityRangeBegin = near + 212; foreach (var n in _treeNear) n.VisibilityRangeEnd = trees * 0.35f + 212; foreach (var n in _treeFar) { n.VisibilityRangeBegin = trees * 0.35f + 212; n.VisibilityRangeEnd = trees * 2.2f + 212; } _seen = people;
    }
    /// <summary>Hands the crowd to the card, f of the way between its last two steps. People too far to be seen are left out.</summary>
    public void Draw(float f, Vector3 cam, float dt)
    {
        var c = Crowd; int n = 0; float far = _seen * _seen; for (int i = 0; i < People; i++)
        {
            float x = c.Px[i] + (c.X[i] - c.Px[i]) * f, z = c.Pz[i] + (c.Z[i] - c.Pz[i]) * f, dx = x - cam.X, dz = z - cam.Z; if (dx * dx + dz * dz > far) continue; float s = Mathf.Sin(c.Yaw[i]), q = Mathf.Cos(c.Yaw[i]), vx = c.X[i] - c.Px[i], vz = c.Z[i] - c.Pz[i]; int o = n++ * 16; _pb[o] = q; _pb[o + 2] = s; _pb[o + 3] = x; _pb[o + 5] = 1; _pb[o + 7] = 0.02f; _pb[o + 8] = -s; _pb[o + 10] = q; _pb[o + 11] = z; _pb[o + 12] = c.Phase[i]; _pb[o + 13] = Mathf.Sqrt(vx * vx + vz * vz) * 60; _pb[o + 14] = i * 0.6180339f % 1;
        }
        RenderingServer.MultimeshSetBuffer(_people.GetRid(), _pb); _people.VisibleInstanceCount = n; Array.Clear(_cn); for (int i = 0; i < Cars; i++)
        {
            int k = c.Kind[i], o = _cn[k]++ * 16; var b = _cb[k]; float x = c.Cpx[i] + (c.Cx[i] - c.Cpx[i]) * f, z = c.Cpz[i] + (c.Cz[i] - c.Cpz[i]) * f, s = Mathf.Sin(c.Cyaw[i]), q = Mathf.Cos(c.Cyaw[i]); b[o] = q; b[o + 2] = s; b[o + 3] = x; b[o + 5] = 1; b[o + 7] = 0.02f; b[o + 8] = -s; b[o + 10] = q; b[o + 11] = z; b[o + 12] = i * 0.7548776f % 1; b[o + 13] = c.Flat[i]; b[o + 14] = c.Cv[i] < 0.3f ? 1 : 0;
        }
        for (int k = 0; k < 3; k++) { RenderingServer.MultimeshSetBuffer(_cars[k].GetRid(), _cb[k]); _cars[k].VisibleInstanceCount = _cn[k]; }
        _sea.Position = new(Mathf.Round(cam.X / 8) * 8, -1.6f, Mathf.Max(60, Mathf.Round(cam.Z / 8) * 8)); Shake = Mathf.Max(0, Shake - dt * 1.6f);
    }
}
