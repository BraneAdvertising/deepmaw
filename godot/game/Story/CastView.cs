using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Draws the people of the story with the figures of the street (game/Street/PeopleSet.cs): bathers, officers, hospital staff, patients, soldiers. What somebody does comes from the rules (Actor); for the others it follows from how fast they go.</summary>
public partial class CastView : Node3D
{
    /// <summary>Kind of person: figures to choose from, and the look of the shader (street/person.gdshader, role); -1: the figure's own clothes.</summary>
    static readonly Dictionary<string, (int[] Figures, int Role, int Room)> Looks = new()
    {
        ["cop"] = (new[] { 12 }, -1, 40), ["doctor"] = (new[] { 7 }, 20, 40), ["nurse"] = (new[] { 8, 1 }, 21, 40), ["surgeon"] = (new[] { 1, 8 }, 22, 12), ["patient"] = (new[] { 4, 5 }, 23, 60), ["guard"] = (new[] { 12 }, 24, 12), ["medic"] = (new[] { 1, 8 }, 25, 24), ["soldier"] = (new[] { 3 }, 26, 80),
    };
    public static bool Draws(string kind) => kind.StartsWith("person") || Looks.ContainsKey(kind); static readonly int[] Bathers = { 1, 5, 8, 9, 10, 11, 4, 9 };
    sealed class Group { public Herd Herd; public int Next, Room; }
    sealed class Seen { public Group G; public int Slot; public float X, Z, Phase, Speed, For, Now, Was, Gone = 1; public int Deed = -1; }
    readonly World w; readonly ShoreLife life; readonly Dictionary<int, Group> groups = new(); readonly Dictionary<int, Seen> seen = new(); readonly Dictionary<int, Actor> parts = new(); readonly Police police; readonly IReadOnlyList<Actor>[] casts; readonly MultiMesh[] held = new MultiMesh[4]; readonly int[] n = new int[4]; public float Fine = 1;
    public CastView() { }
    public CastView(World world, ShoreLife l, Police p, params IReadOnlyList<Actor>[] actors) { w = world; life = l; police = p; casts = actors; }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); void Make(int figure, int role, int room)
        {
            var g = PeopleSet.It.All[figure]; var m = new Mesh[g.Levels.Length]; for (int l = 0; l < m.Length; l++) { m[l] = g.Levels[l]; m[l] = (Mesh)g.Levels[l].Duplicate(); ((ArrayMesh)m[l]).SurfaceSetMaterial(0, Surfaces.Mat("street/person", ("moves", PeopleSet.It.Moves), ("figure", figure), ("rough", l == 2), ("outfit", role < 0 ? figure : role))); }
            groups[Key(figure, role)] = new Group { Room = room, Herd = new Herd(this, $"Cast{g.Name}{role}", all, room, 1.8f, m, new[] { 200f, 40, 3.5f }, new[] { 10, 60, room }, 60) };
        }
        var need = new HashSet<string>(); for (int i = 0; i < life.Count; i++) need.Add(Shore.Of(w.Food.Kind[life.Index(i)]).Name); if (police != null) need.Add("cop"); if (casts.Length > 0 && casts[0] != null && need.Contains("nurse")) need.Add("medic");
        foreach (var (k, (f, role, room)) in Looks) if (need.Contains(k)) foreach (int q in f) if (!groups.ContainsKey(Key(q, role))) Make(q, role, room); foreach (string k in need) if (k.StartsWith("person")) { foreach (int q in Bathers) if (!groups.ContainsKey(Key(q, -1))) Make(q, -1, 260); break; }
        var arms = ShoreView.Models("res://assets/story/army.glb"); var steel = ShoreView.Paint(0.45f); var torch = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.02f, Height = 0.2f, RadialSegments = 8, Rings = 1 };
        for (int i = 0; i < 4; i++) { held[i] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = i == 0 ? arms["pistol"] : i == 1 ? arms["rifle"] : i == 2 ? arms["tube"] : torch, InstanceCount = 90, VisibleInstanceCount = 1 }; held[i].SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), new(0, -50, 0))); AddChild(new MultiMeshInstance3D { Multimesh = held[i], MaterialOverride = i == 3 ? new StandardMaterial3D { AlbedoColor = new(0.05f, 0.05f, 0.055f), Roughness = 0.4f, Metallic = 0.6f } : steel, CustomAabb = all /* no range: it would be measured from the middle of the island; Draw leaves out what is farther than 110 m */ }); }
    }
    static int Key(int figure, int role) => figure * 100 + role + 1;
    Group For(string kind, int food) { uint h = (uint)food * 2654435761u >> 9; return Looks.TryGetValue(kind, out var l) ? groups[Key(l.Figures[h % (uint)l.Figures.Length], l.Role)] : groups[Key(Bathers[h % (uint)Bathers.Length], -1)]; }
    public void Draw(Camera3D cam, float dt, float shadow = 90)
    {
        foreach (var g in groups.Values) g.Herd.Begin(cam, Fine, shadow); Array.Clear(n); parts.Clear(); foreach (var c in casts) if (c != null) foreach (var a in c) if (a.Food >= 0) parts[a.Food] = a; var F = w.Food; var eye = cam.GlobalPosition;
        for (int i = 0; i < life.Count; i++)
        {
            int f = life.Index(i); if (!F.Alive[f]) continue; string kind = Shore.Of(F.Kind[f]).Name; if (!Draws(kind)) continue; float x = F.X[f], z = F.Z[f], dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > 400 * 400) continue;
            if (!seen.TryGetValue(f, out var s)) { var g = For(kind, f); seen[f] = s = new Seen { G = g, Slot = g.Next++ % g.Room, X = x, Z = z, Phase = f * 0.37f % 1 }; }
            float go = MathF.Sqrt((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z)); s.X = x; s.Z = z; if (dt > 1e-4f) s.Speed = Mathf.Lerp(s.Speed, MathF.Min(9, go / dt), 1 - MathF.Exp(-10 * dt)); parts.TryGetValue(f, out var a); bool lie = a?.Lie ?? false; int hold = a?.Hold ?? 0; float recoil = a?.Recoil ?? 0;
            Deed d = a?.Deed ?? (s.Speed < 0.25f ? life.Scare > 0 ? Deed.Stare : Deed.Idle : s.Speed < 2.4f ? Deed.Walk : life.HabitOf(f) == Habit.Walk ? Deed.Panic : Deed.Run); if (a != null && d is Deed.Walk or Deed.Run or Deed.Panic && s.Speed < 0.15f && a != null) d = Deed.Idle;
            if (police != null && kind == "cop" && Officer(f) is { } o) { hold = o.Sees ? 1 : 4; if (o.Duty == Duty.Hunt && s.Speed < 0.6f) d = Deed.Film; }
            bool foot = d is Deed.Walk or Deed.Run or Deed.Panic; s.Phase += go / (d == Deed.Walk ? 1.45f : 2.6f); s.For += dt; if ((int)d != s.Deed) { s.Was = s.Now; s.Gone = s.Deed < 0 ? 1 : 0; s.Deed = (int)d; } s.Gone = MathF.Min(1, s.Gone + 4.5f * dt); float own = f * 0.6180339f % 1, p = foot ? s.Phase : s.For * 0.22f + own; s.Now = (int)d + Math.Clamp(p - MathF.Floor(p), 0, 0.9995f);
            var t = s.G.Herd.One; float yaw = F.Yaw[f], y = F.Y[f] + 0.02f; if (lie) Flat(t, yaw, x, y + 0.1f, z); else Surfaces.Put(t, 0, yaw, 1, x, y, z); t[12] = s.Now; t[13] = s.Was; t[14] = MathF.Max(0.02f, s.Gone * s.Gone * (3 - 2 * s.Gone)); t[15] = own; s.G.Herd.Put(s.Slot, 1);
            if (hold > 0 && !lie && dx * dx + dz * dz < 110 * 110) { int k = hold - 1; if (n[k] < held[k].InstanceCount) held[k].SetInstanceTransform(n[k]++, Hold(k, d == Deed.Film, foot, yaw, new(x, y, z), recoil)); }
        }
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++)   // in the jaws, like the people of the street (Street/CrowdView.cs)
        { ref readonly var e = ref eater.Prey(j); if (!seen.TryGetValue(e.Food, out var s)) continue; var t = s.G.Herd.One; CrowdView.Held(t, e, 1, 0.9f); float own = e.Food * 0.6180339f % 1; t[12] = t[13] = (int)Deed.Fly + (w.Time * 1.9f + own) % 1 * 0.9995f; t[14] = 1; t[15] = own; s.G.Herd.Put(s.Slot, 1); }
        foreach (var g in groups.Values) g.Herd.End(); for (int i = 0; i < 4; i++) held[i].VisibleInstanceCount = n[i];
    }
    Officer Officer(int food) { foreach (var c in police.Fleet) foreach (var o in c.Crew) if (o.Food == food) return o; return null; }
    /// <summary>On the back: what was up looks toward the pillow, what was the front looks up.</summary>
    static void Flat(float[] t, float yaw, float x, float y, float z) { var b = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -MathF.PI / 2); var at = new Vector3(x, y, z) + b * new Vector3(0, -0.86f, 0); t[0] = b.X.X; t[1] = b.Y.X; t[2] = b.Z.X; t[3] = at.X; t[4] = b.X.Y; t[5] = b.Y.Y; t[6] = b.Z.Y; t[7] = at.Y; t[8] = b.X.Z; t[9] = b.Y.Z; t[10] = b.Z.Z; t[11] = at.Z; }
    /// <summary>Where a thing in the hands is: before the eyes while it aims, across the chest or at the side otherwise.</summary>
    static Transform3D Hold(int k, bool aims, bool walks, float yaw, Vector3 feet, float recoil)
    {
        var b = new Basis(Vector3.Up, yaw); Vector3 at; Basis turn = Basis.Identity; if (k == 2) at = new(-0.2f, 1.5f, 0.05f); else if (aims) at = k == 1 ? new(-0.06f, 1.47f, 0.22f - 0.06f * recoil) : new(-0.02f, 1.5f, 0.5f - 0.05f * recoil); else if (k == 1) { at = new(-0.02f, 1.12f, 0.24f); turn = new Basis(Vector3.Up, 1.05f) * new Basis(Vector3.Right, 0.5f); } else if (k == 3) { at = new(-0.24f, 1.15f, 0.34f); turn = new Basis(Vector3.Right, MathF.PI / 2); } else { at = new(-0.27f, walks ? 0.86f : 0.8f, 0.08f); turn = new Basis(Vector3.Right, 1.2f); }
        return new Transform3D(b * turn, feet + b * at);
    }
}
