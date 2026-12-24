using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Draws the shore's creatures and things (core/Story/Shore.cs): one MultiMesh for each kind, models from assets/story/shore.glb, in their place where there is something better: beach.glb (tools/port/shore_assets.py) and the animals of assets/sea_life. Only what lives near the camera is moved.</summary>
public partial class ShoreView : Node3D
{
    readonly World w; readonly ShoreLife life; readonly MultiMesh[] mesh = new MultiMesh[Shore.Kinds.Length]; int[] slot; readonly HashSet<int> gone = new(); readonly HashSet<int> raised = new(); double t; float step;
    public ShoreView() { } public ShoreView(World world, ShoreLife l) { w = world; life = l; } bool town => life.Cover != null; readonly int[] used = new int[Shore.Kinds.Length]; int known;
    /// <summary>Every mesh of a glb by its name.</summary>
    public static Dictionary<string, Mesh> Models(string file) { var d = new Dictionary<string, Mesh>(); var s = GD.Load<PackedScene>(file).Instantiate(); void Walk(Node n) { if (n is MeshInstance3D m) d[m.Name.ToString()] = m.Mesh; foreach (var c in n.GetChildren()) Walk(c); } Walk(s); s.Free(); return d; }
    public static StandardMaterial3D Paint(float rough = 0.75f) => new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = rough };
    /* Real animals and things for the web's shapes. Sea: a model of the sea life lane (assets/sea_life), how far its tail beats, how fast. */
    static readonly Dictionary<string, (string Model, float Swim, float Beat)> Sea = new() { ["shrimp"] = ("spiny_lobster", 0, 0), ["minnow"] = ("sardine", 0.10f, 17), ["sardine"] = ("sardine", 0.10f, 14), ["tang"] = ("blue_tang", 0.07f, 9), ["fish"] = ("snapper", 0.08f, 9), ["fish2"] = ("yellowtail", 0.09f, 8), ["tuna"] = ("trevally", 0.08f, 6), ["crab"] = ("snow_crab", 0, 0), ["seastar"] = ("bat_star", 0, 0) };
    static readonly string[] Scans = { "barrel", "bin", "crate", "bucket", "can", "bottle" };
    readonly Transform3D[] fix = new Transform3D[Shore.Kinds.Length];
    /// <summary>The mesh and what it is painted with; fix turns the model into the size and place of the web's.</summary>
    (Mesh, Material) Dress(string kind, int k, Dictionary<string, Mesh> old, Dictionary<string, Mesh> beach)
    {
        fix[k] = Transform3D.Identity; ShaderMaterial Scan(Texture2D c, Texture2D n, params (string, Variant)[] more) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/scan.gdshader") }; m.SetShaderParameter("col", c); m.SetShaderParameter("nrm", n); foreach (var (a, v) in more) m.SetShaderParameter(a, v); return m; }
        if (Sea.TryGetValue(kind, out var q))
        {
            var g = SeaModels.SeaAnimal.Scene(q.Model).Instantiate<Node3D>(); var l = SeaModels.SeaAnimal.Levels(g)[1]; var mesh = l.Mesh; var b = (BaseMaterial3D)mesh.SurfaceGetMaterial(0); g.QueueFree(); Aabb a = mesh.GetAabb(), o = old[kind].GetAabb(); bool lies = q.Swim == 0; float s = lies ? MathF.Max(o.Size.X, o.Size.Z) / MathF.Max(a.Size.X, a.Size.Z) : o.Size.Z / a.Size.Z; var mid = a.GetCenter(); var to = o.GetCenter(); if (lies) { mid.Y = a.Position.Y; to.Y = 0; }
            var turn = new Basis(Vector3.Up, kind == "crab" ? MathF.PI / 2 : MathF.PI).Scaled(Vector3.One * s); /* these models look to -z, the crab to the side */ fix[k] = new Transform3D(turn, to - turn * mid); return (mesh, Scan(b.AlbedoTexture, b.NormalTexture, ("packed", false), ("swim", q.Swim), ("beat", q.Beat), ("len", a.Size.Z)));
        }
        if (Array.IndexOf(Scans, kind) >= 0) return (beach[kind], Scan(GD.Load<Texture2D>($"res://assets/story/beach/{kind}_col.webp"), GD.Load<Texture2D>($"res://assets/story/beach/{kind}_nrm.webp")));
        var p = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/beach.gdshader") }; if (beach.TryGetValue(kind, out var own)) { p.SetShaderParameter("dog", kind == "dog"); return (own, p); } p.SetShaderParameter("plain", true); return (old[kind], p);
    }
    /// <summary>What an instance hands to its shader: the tint, and how bright or where in its step. Street things take a colour as before.</summary>
    void Paint(int f) { int k = w.Food.Kind[f] - Shore.First; if (mesh[k] == null) return; var K = Shore.Of(w.Food.Kind[f]); var c = Tint(K, f); if (!mesh[k].UseCustomData) { mesh[k].SetInstanceColor(slot[f], c); return; } bool scan = Sea.ContainsKey(K.Name) || Array.IndexOf(Scans, K.Name) >= 0; mesh[k].SetInstanceCustomData(slot[f], new Color(c.R, c.G, c.B, scan ? 0.85f + 0.3f * (f * 0.618f % 1) : 0)); }
    readonly Dictionary<int, (float X, float Z, float Phase, float Amp)> gait = new();
    /// <summary>The legs go as far as the dog does.</summary>
    void Trot(int f, float dt) { var F = w.Food; if (!gait.TryGetValue(f, out var g)) g = (F.X[f], F.Z[f], f * 0.37f % 1, 0); float go = MathF.Sqrt((F.X[f] - g.X) * (F.X[f] - g.X) + (F.Z[f] - g.Z) * (F.Z[f] - g.Z)); if (go > 2) go = 0; float s = life.ScaleOf(f), v = dt > 1e-5f ? go / dt : 0; g.Phase = (g.Phase + go / (0.62f * s)) % 1; g.Amp = Mathf.Lerp(g.Amp, Math.Clamp(v / 1.6f, 0, 1.15f), 1 - MathF.Exp(-10 * dt)); gait[f] = (F.X[f], F.Z[f], g.Phase, g.Amp); var c = Tint(Shore.Of(F.Kind[f]), f); mesh[F.Kind[f] - Shore.First].SetInstanceCustomData(slot[f], new Color(c.R, c.G, c.B, MathF.Round(g.Amp * 8) + 0.99f * g.Phase)); }
    public override void _Ready()
    {
        var models = Models("res://assets/story/shore.glb"); var sand = new HashSet<string>(models.Keys); var beach = Models("res://assets/story/beach.glb"); foreach (var g in new[] { "town", "ward" }) foreach (var (n, m) in Models($"res://assets/story/{g}.glb")) models[n] = m; var dry = Paint(); var count = new int[mesh.Length]; var F = w.Food; slot = new int[F.Count]; for (int i = 0; i < life.Count; i++) { int f = life.Index(i); slot[f] = count[F.Kind[f] - Shore.First]++; } models["jeep"] = Models("res://assets/army/patrol.glb").Values.First();
        for (int k = 0; k < mesh.Length; k++)
        {
            var kind = Shore.Kinds[k]; if (CastView.Draws(kind.Name)) continue; int spare = !town ? 0 : kind.Name switch { "police" => 64, "cot" or "ambulance" => 12, _ => 0 }; if (count[k] + spare == 0) continue; used[k] = count[k]; bool shore = sand.Contains(kind.Name) || beach.ContainsKey(kind.Name); fix[k] = Transform3D.Identity; Mesh body = models.GetValueOrDefault(kind.Name); Material skin = dry; if (shore) (body, skin) = Dress(kind.Name, k, models, beach); if (kind.Name == "jeep") skin = Surfaces.Mat("fx/army", ("noise", new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 8, Frequency = 0.03f, FractalOctaves = 5 } })); /* its wheels and glass are painted there */ mesh[k] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = !shore, UseCustomData = shore, Mesh = body, InstanceCount = count[k] + spare, VisibleInstanceCount = count[k] };
            AddChild(new MultiMeshInstance3D { Multimesh = mesh[k], MaterialOverride = skin, /* no VisibilityRangeEnd: the engine measures it from the middle of the box, which is the middle of the island: crabs, shells and bottles on the beach were never drawn */ CustomAabb = new Aabb(new Vector3(-2000, -80, -2000), new Vector3(4000, 200, 4000)), CastShadow = kind.Size < 0.2f ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
        }
        for (int i = 0; i < life.Count; i++) { int f = life.Index(i); if (Mine(f)) Paint(f); Place(f, 0); } known = life.Count;
    }
    /* the web's tints: white models take one of these, coloured ones a slightly different brightness */
    static readonly Color[] Beach = { new("ff6a4a"), new("4ab8d8"), new("ffd34a"), new("f4f0e4"), new("5ad08a") }, Shell = { new("e8d2b0"), new("d8a890"), new("c8c4bc"), new("a89a88") }, Fur = { new("9c7650"), new("c9a875"), new("3a3230"), new("e4dccf"), new("8a7a6c"), new("8f6040") }, Paints = { new("b03028"), new("2c4a7a"), new("d8d6cc"), new("3a3c40"), new("4a6a50"), new("8a8c90") }, Cloth = { new("e86a5a"), new("5a9ac8"), new("f0d088"), new("f2ece0"), new("7ab88a"), new("e0a0b0"), new("486a9a") };
    static Color Tint(ShoreKind k, int f)
    {
        uint h = (uint)f * 2654435761 >> 7; Color Of(Color[] c) => c[h % (uint)c.Length].SrgbToLinear();
        return k.Name switch { "trawler" or "yacht" or "ferry" => Colors.White, "cap" or "straw" or "bottle" or "flipflop" or "umbrella" or "lounger" or "surfboard" => Of(Beach), "dog" => Of(Fur), "car" or "carS" or "van" => Of(Paints), "taxi" or "police" or "cop" => Colors.White, "periwinkle" or "cockle" or "pebble" => Of(Shell), "person0" or "person1" or "person2" or "person3" or "person4" or "person5" or "personB0" or "personB1" or "personB2" or "personB3" or "personB4" or "personB5" => Of(Cloth).Lerp(Colors.White, 0.35f), _ => new Color(1, 1, 1) * (0.86f + 0.2f * (h % 97) / 97f) };
    }
    /// <summary>Is this one drawn here? People are drawn by CastView.</summary>
    bool Mine(int f) => mesh[w.Food.Kind[f] - Shore.First] != null;
    void Place(int f, float up)
    {
        var F = w.Food; if (!Mine(f)) return; var K = Shore.Of(F.Kind[f]); float s = life.ScaleOf(f), pitch = 0, roll = 0, lift = 0, t = (float)this.t + f * 1.7f; var h = life.HabitOf(f); bool wind = raised.Contains(f);
        if (h == Habit.Swim) roll = 0.12f * MathF.Sin(t * 5); else if (h == Habit.Scuttle) lift = 0.02f * s * MathF.Abs(MathF.Sin(t * 14)); else if (h is Habit.Walk) { lift = 0.035f * MathF.Abs(MathF.Sin(t * 5.5f)); roll = 0.03f * MathF.Sin(t * 5.5f); } else if (h == Habit.Sail) { /* it lies on the waves: bow and stern, port and starboard */ float l = 0.9f * F.Size[f], q = 0.35f * F.Size[f], sn = MathF.Sin(F.Yaw[f]), cs = MathF.Cos(F.Yaw[f]), at = w.Time; float H(float a, float b) => w.Sea.Height(F.X[f] + sn * a + cs * b, F.Z[f] + cs * a - sn * b, at); pitch = -0.7f * MathF.Atan2(H(l, 0) - H(-l, 0), 2 * l); roll = 0.6f * MathF.Atan2(H(0, q) - H(0, -q), 2 * q) + 0.03f * MathF.Sin(t * 0.7f); } else if (h == Habit.Drift) { pitch = 0.1f * MathF.Sin(t); roll = 0.1f * MathF.Cos(0.8f * t); }
        if (wind) { pitch = K.Habit == Habit.Roam ? 0.25f : -0.5f; lift += 0.05f * F.Size[f] * MathF.Abs(MathF.Sin(t * 24)); }
        mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromEuler(new Vector3(pitch, F.Yaw[f] - (K.Along ? MathF.PI / 2 : 0), roll)).Scaled(Vector3.One * s), new Vector3(F.X[f], F.Y[f] + lift, F.Z[f])) * fix[F.Kind[f] - Shore.First]); if (K.Name == "dog") Trot(f, step);
    }
    /// <summary>Each of these once, all of one size, in rows (BeachDemo).</summary>
    public static void Row(Node3D to, string[] names, float turn)
    {
        var v = new ShoreView(); var old = Models("res://assets/story/shore.glb"); var beach = Models("res://assets/story/beach.glb"); int c = (int)MathF.Ceiling(MathF.Sqrt(names.Length * 1.8f)), i = 0; foreach (string n in names) { int k = Shore.IndexOf(n); var (m, skin) = v.Dress(n, k, old, beach); var K = Shore.Kinds[k]; var box = old[n].GetAabb().Size; float s = 0.8f / MathF.Max(box.X, MathF.Max(box.Y, box.Z)); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = 1 }; var q = Tint(K, i * 31 + 5); mm.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * s), new Vector3((i % c - (c - 1) / 2f) * 1.1f, K.Habit == Habit.Swim ? 0.3f : 0, (i / c - (names.Length / c) / 2f) * 1.3f)) * v.fix[k]); mm.SetInstanceCustomData(0, new Color(q.R, q.G, q.B, Sea.ContainsKey(n) || Array.IndexOf(Scans, n) >= 0 ? 1 : n == "dog" ? 6.2f : 0)); to.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = skin }); i++; } v.Free();
    }
    readonly List<int> aside = new();
    /// <summary>While a scene films the hero, parasols, boards and boxes between the lens and it stand aside, and whoever stands right before the lens (but not keep, the one it looks past).</summary>
    public void Clear(Vector3 eye, Monster m, int keep = -1)
    {
        var now = new List<int>(); var F = w.Food; if (m != null)
        {
            float dx = m.X - eye.X, dz = m.Z - eye.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; dx /= l; dz /= l; if (l < 40) for (int i = 0; i < Math.Min(known, life.Count); i++) /* who came since the last picture has no place yet */ { int f = life.Index(i); if (!F.Alive[f] || !Mine(f)) continue; float x = F.X[f] - eye.X, z = F.Z[f] - eye.Z; if (x * x + z * z < 6.5f * F.Size[f] * F.Size[f]) { if (f != keep) now.Add(f); continue; } if (life.HabitOf(f) != Habit.Still || F.Size[f] < 0.45f * m.R) continue; float u = Math.Clamp(x * dx + z * dz, 0, l + 0.4f * m.R), ex = x - dx * u, ez = z - dz * u; if (MathF.Sqrt(ex * ex + ez * ez) < 0.6f * F.Size[f] + 1.1f * m.R) now.Add(f); }
        }
        foreach (int f in aside) if (!now.Contains(f) && F.Alive[f]) Place(f, 0); foreach (int f in now) mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new Vector3(0, -500, 0))); aside.Clear(); aside.AddRange(now);
    }
    public void Draw(Vector3 eye, double dt)
    {
        for (; known < life.Count; known++) { int f = life.Index(known), k = w.Food.Kind[f] - Shore.First; if (f >= slot.Length) Array.Resize(ref slot, f + 256); if (mesh[k] == null) continue; slot[f] = used[k]++ % mesh[k].InstanceCount; mesh[k].VisibleInstanceCount = Math.Min(used[k], mesh[k].InstanceCount); if (mesh[k].UseColors) mesh[k].SetInstanceColor(slot[f], Colors.White); Place(f, 0); }   // officers and cruisers that came later
        step = (float)dt; t += dt; raised.Clear(); foreach (int f in life.Winding) raised.Add(f); var F = w.Food;
        for (int i = 0; i < life.Count; i++)
        {
            int f = life.Index(i); if (!Mine(f)) continue; if (!F.Alive[f]) { if (gone.Add(f)) mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new Vector3(0, -500, 0))); continue; }
            if (life.HabitOf(f) == Habit.Still && Shore.Of(F.Kind[f]).Name is not ("police" or "ambulance" or "cot")) continue; float dx = F.X[f] - eye.X, dz = F.Z[f] - eye.Z; if (dx * dx + dz * dz < (life.HabitOf(f) == Habit.Sail ? 1600 * 1600 : 150 * 150) && !aside.Contains(f)) Place(f, 0);
        }
    }
}
