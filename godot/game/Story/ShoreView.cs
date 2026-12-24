using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Draws the shore's creatures and things (core/Story/Shore.cs): one MultiMesh for each kind, models from assets/story/shore.glb. Only what lives near the camera is moved.</summary>
public partial class ShoreView : Node3D
{
    readonly World w; readonly ShoreLife life; readonly MultiMesh[] mesh = new MultiMesh[Shore.Kinds.Length]; int[] slot; readonly HashSet<int> gone = new(); readonly HashSet<int> raised = new(); double t;
    public ShoreView() { } public ShoreView(World world, ShoreLife l) { w = world; life = l; } bool town => life.Cover != null; readonly int[] used = new int[Shore.Kinds.Length]; int known;
    /// <summary>Every mesh of a glb by its name.</summary>
    public static Dictionary<string, Mesh> Models(string file) { var d = new Dictionary<string, Mesh>(); var s = GD.Load<PackedScene>(file).Instantiate(); void Walk(Node n) { if (n is MeshInstance3D m) d[m.Name.ToString()] = m.Mesh; foreach (var c in n.GetChildren()) Walk(c); } Walk(s); s.Free(); return d; }
    public static StandardMaterial3D Paint(float rough = 0.75f) => new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = rough };
    public override void _Ready()
    {
        var models = Models("res://assets/story/shore.glb"); foreach (var g in new[] { "town", "ward" }) foreach (var (n, m) in Models($"res://assets/story/{g}.glb")) models[n] = m; var dry = Paint(); var wet = Paint(0.35f); var count = new int[mesh.Length]; var F = w.Food; slot = new int[F.Count]; for (int i = 0; i < life.Count; i++) { int f = life.Index(i); slot[f] = count[F.Kind[f] - Shore.First]++; } models["jeep"] = Models("res://assets/army/patrol.glb").Values.First();
        for (int k = 0; k < mesh.Length; k++)
        {
            var kind = Shore.Kinds[k]; if (CastView.Draws(kind.Name)) continue; int spare = !town ? 0 : kind.Name switch { "police" => 64, "cot" or "ambulance" => 12, _ => 0 }; if (count[k] + spare == 0) continue; used[k] = count[k]; mesh[k] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = models[kind.Name], InstanceCount = count[k] + spare, VisibleInstanceCount = count[k] };
            AddChild(new MultiMeshInstance3D { Multimesh = mesh[k], MaterialOverride = kind.Habit is Habit.Swim or Habit.Bob ? wet : dry, VisibilityRangeEnd = kind.Size > 0.6f ? 0 : 60 + 300 * kind.Size, CustomAabb = new Aabb(new Vector3(-2000, -80, -2000), new Vector3(4000, 200, 4000)), CastShadow = kind.Size < 0.2f ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
        }
        for (int i = 0; i < life.Count; i++) { int f = life.Index(i); if (Mine(f)) mesh[F.Kind[f] - Shore.First].SetInstanceColor(slot[f], Tint(Shore.Of(F.Kind[f]), f)); Place(f, 0); } known = life.Count;
    }
    /* the web's tints: white models take one of these, coloured ones a slightly different brightness */
    static readonly Color[] Beach = { new("ff6a4a"), new("4ab8d8"), new("ffd34a"), new("f4f0e4"), new("5ad08a") }, Shell = { new("e8d2b0"), new("d8a890"), new("c8c4bc"), new("a89a88") }, Fur = { new("b07a44"), new("d9a860"), new("3a3230"), new("ece4d8"), new("8a7a6c"), new("c06a34") }, Paints = { new("b03028"), new("2c4a7a"), new("d8d6cc"), new("3a3c40"), new("4a6a50"), new("8a8c90") }, Cloth = { new("e86a5a"), new("5a9ac8"), new("f0d088"), new("f2ece0"), new("7ab88a"), new("e0a0b0"), new("486a9a") };
    static Color Tint(ShoreKind k, int f)
    {
        uint h = (uint)f * 2654435761 >> 7; Color Of(Color[] c) => c[h % (uint)c.Length].SrgbToLinear();
        return k.Name switch { "cap" or "straw" or "bottle" or "flipflop" or "umbrella" or "lounger" or "surfboard" => Of(Beach), "dog" => Of(Fur), "car" or "carS" or "van" => Of(Paints), "taxi" or "police" or "cop" => Colors.White, "periwinkle" or "cockle" or "pebble" => Of(Shell), "person0" or "person1" or "person2" or "person3" or "person4" or "person5" or "personB0" or "personB1" or "personB2" or "personB3" or "personB4" or "personB5" => Of(Cloth).Lerp(Colors.White, 0.35f), _ => new Color(1, 1, 1) * (0.86f + 0.2f * (h % 97) / 97f) };
    }
    /// <summary>Is this one drawn here? People are drawn by CastView.</summary>
    bool Mine(int f) => mesh[w.Food.Kind[f] - Shore.First] != null;
    void Place(int f, float up)
    {
        var F = w.Food; if (!Mine(f)) return; var K = Shore.Of(F.Kind[f]); float s = life.ScaleOf(f), pitch = 0, roll = 0, lift = 0, t = (float)this.t + f * 1.7f; var h = life.HabitOf(f); bool wind = raised.Contains(f);
        if (h == Habit.Swim) roll = 0.12f * MathF.Sin(t * 5); else if (h == Habit.Scuttle) lift = 0.02f * s * MathF.Abs(MathF.Sin(t * 14)); else if (h is Habit.Walk or Habit.Roam) { lift = 0.035f * MathF.Abs(MathF.Sin(t * 5.5f)); roll = 0.03f * MathF.Sin(t * 5.5f); } else if (h == Habit.Drift) { pitch = 0.1f * MathF.Sin(t); roll = 0.1f * MathF.Cos(0.8f * t); }
        if (wind) { pitch = K.Habit == Habit.Roam ? 0.25f : -0.5f; lift += 0.05f * F.Size[f] * MathF.Abs(MathF.Sin(t * 24)); }
        mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromEuler(new Vector3(pitch, F.Yaw[f] - (K.Along ? MathF.PI / 2 : 0), roll)).Scaled(Vector3.One * s), new Vector3(F.X[f], F.Y[f] + lift, F.Z[f])));
    }
    readonly List<int> aside = new();
    /// <summary>While a scene films the hero, parasols, boards and boxes between the lens and it stand aside, and whoever stands right before the lens (but not keep, the one it looks past).</summary>
    public void Clear(Vector3 eye, Monster m, int keep = -1)
    {
        var now = new List<int>(); var F = w.Food; if (m != null)
        {
            float dx = m.X - eye.X, dz = m.Z - eye.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; dx /= l; dz /= l; if (l < 40) for (int i = 0; i < life.Count; i++) { int f = life.Index(i); if (!F.Alive[f] || !Mine(f)) continue; float x = F.X[f] - eye.X, z = F.Z[f] - eye.Z; if (x * x + z * z < 6.5f * F.Size[f] * F.Size[f]) { if (f != keep) now.Add(f); continue; } if (life.HabitOf(f) != Habit.Still || F.Size[f] < 0.45f * m.R) continue; float u = Math.Clamp(x * dx + z * dz, 0, l + 0.4f * m.R), ex = x - dx * u, ez = z - dz * u; if (MathF.Sqrt(ex * ex + ez * ez) < 0.6f * F.Size[f] + 1.1f * m.R) now.Add(f); }
        }
        foreach (int f in aside) if (!now.Contains(f) && F.Alive[f]) Place(f, 0); foreach (int f in now) mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new Vector3(0, -500, 0))); aside.Clear(); aside.AddRange(now);
    }
    public void Draw(Vector3 eye, double dt)
    {
        for (; known < life.Count; known++) { int f = life.Index(known), k = w.Food.Kind[f] - Shore.First; if (f >= slot.Length) Array.Resize(ref slot, f + 256); if (mesh[k] == null) continue; slot[f] = used[k]++ % mesh[k].InstanceCount; mesh[k].VisibleInstanceCount = Math.Min(used[k], mesh[k].InstanceCount); mesh[k].SetInstanceColor(slot[f], Colors.White); Place(f, 0); }   // officers and cruisers that came later
        t += dt; raised.Clear(); foreach (int f in life.Winding) raised.Add(f); var F = w.Food;
        for (int i = 0; i < life.Count; i++)
        {
            int f = life.Index(i); if (!Mine(f)) continue; if (!F.Alive[f]) { if (gone.Add(f)) mesh[F.Kind[f] - Shore.First].SetInstanceTransform(slot[f], new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new Vector3(0, -500, 0))); continue; }
            if (life.HabitOf(f) == Habit.Still && Shore.Of(F.Kind[f]).Name is not ("police" or "ambulance" or "cot")) continue; float dx = F.X[f] - eye.X, dz = F.Z[f] - eye.Z; if (dx * dx + dz * dz < 150 * 150 && !aside.Contains(f)) Place(f, 0);
        }
    }
}
