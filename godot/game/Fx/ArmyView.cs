using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>Draws the army (core/Combat/Army.cs): one draw call for each part and distance, whatever the number of machines. Adds what the rules do not need: recoil, dust under the tracks, rotors, rocket tails,
/// and what is left of a machine: it blows up, throws its turret, burns and stays as a wreck. Models: tools/port/army_glb.js.</summary>
public partial class ArmyView : Node3D
{
    sealed class Batch
    {
        public MultiMesh Mm; readonly MultiMeshInstance3D node; float[] buf; int n; readonly int first;
        public Batch(Node3D parent, Mesh mesh, Material mat, int room, bool shadow)
        {
            first = room; buf = new float[room * 16]; Mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = room, VisibleInstanceCount = 0 };
            parent.AddChild(node = new MultiMeshInstance3D { Multimesh = Mm, MaterialOverride = mat, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-3000, -100, -3000), new Vector3(6000, 1500, 6000)) });
        }
        public void Add(in Transform3D t, float a = 0, float b = 0, float c = 0)
        {
            if (n >= first) return; int o = n++ * 16; var q = t.Basis; buf[o] = q.X.X; buf[o + 1] = q.Y.X; buf[o + 2] = q.Z.X; buf[o + 3] = t.Origin.X; buf[o + 4] = q.X.Y; buf[o + 5] = q.Y.Y; buf[o + 6] = q.Z.Y; buf[o + 7] = t.Origin.Y; buf[o + 8] = q.X.Z; buf[o + 9] = q.Y.Z; buf[o + 10] = q.Z.Z; buf[o + 11] = t.Origin.Z; buf[o + 12] = a; buf[o + 13] = b; buf[o + 14] = c; buf[o + 15] = 0;
        }
        public void Send() { if (n > 0) RenderingServer.MultimeshSetBuffer(Mm.GetRid(), buf); if (n > 0 || Mm.VisibleInstanceCount > 0) Mm.VisibleInstanceCount = n; node.Visible = n > 0; /* the engine draws an empty MultiMesh once: 80 calls without an army */ n = 0; }
    }
    struct Seen { public float Dust; public Vector3 At; }
    /// <summary>What is left of a machine. The rules keep it as Debris in World.Food until somebody eats it.</summary>
    struct Rest { public Unit Kind; public Transform3D Body; public float Hot, No; public int Food; public bool Loose; public Vector3 Tp, Tv, Axis; public float Ta, Ts; }

    readonly World w; readonly Fx fx; readonly Seen[] seen = new Seen[64]; readonly Vector3[] tails = new Vector3[128]; readonly List<Rest> rests = new(32); readonly int[] close = new int[32]; readonly Dictionary<string, Batch> b = new(); readonly RandomNumberGenerator rnd = new() { Seed = 3 }; float spin;
    /// <summary>Metres from the eye at which the plain models take over.</summary>
    public float Near = 150;
    static readonly string[] Parts = { "tank_hull", "tank_turret", "tank_gun", "sam_truck", "sam_box", "heli", "jet", "patrol" };
    public ArmyView() { }
    public ArmyView(World world, Fx effects) { w = world; fx = effects; }

    internal static Mesh Take(string name) { var s = GD.Load<PackedScene>($"res://assets/army/{name}.glb").Instantiate(); Mesh m = null; void Look(Node n) { if (n is MeshInstance3D q) m = q.Mesh; foreach (var c in n.GetChildren()) Look(c); } Look(s); s.Free(); return m; }
    public override void _Ready()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/army.gdshader") }; mat.SetShaderParameter(Names.Of("noise"), new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 8, Frequency = 0.03f, FractalOctaves = 5 } });
        int room = 32; foreach (var p in Parts) { b[p] = new Batch(this, Take(p), mat, room, true); b[p + "_far"] = new Batch(this, Take(p + "_far"), mat, room, false); if (p is not ("jet" or "patrol")) b["wreck_" + p] = new Batch(this, Take("wreck_" + p), mat, room, true); }
        b["rocket"] = new Batch(this, Take("rocket"), mat, 128, false); b["rotor"] = new Batch(this, new PlaneMesh { Size = new Vector2(2, 2) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/rotor.gdshader") }, room, false);
        foreach (var q in b.Values) q.Add(new Transform3D(Basis.FromScale(Vector3.One * 0.001f), new Vector3(0, -50, 0))); foreach (var q in b.Values) q.Send();   // each is drawn once while the game loads
    }
    static Transform3D At(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
    static Transform3D Turn(float yaw, float rise, Vector3 at) => new(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -rise), at);

    // Hinges in the frame of the machine, nose +Z (web: MOUNT in js/model_army.js).
    const float TurretY = 1.5f, TurretZ = -0.15f, GunY = 0.42f, GunZ = 1.35f, BoxY = 1.95f, BoxZ = -2.3f;
    /// <summary>Wrecks begin here: a blast, a fire, the turret flies off.</summary>
    public void Apply(List<SimEvent> events, Core.Combat.Army a)
    {
        if (a != null) foreach (var e in events) if (e.Kind == EventKind.Wreck && e.Actor >= 0 && e.Actor < a.Units.Length)
        {
            var v = a.Units[e.Actor]; var p = new Vector3(e.X, e.Y, e.Z); float g = fx.Ground(p.X, p.Z), no = e.Actor * 0.7f + e.X; bool eaten = v.Flies && v.Falling < 0; if (eaten) { if (e.Target >= 0 && e.Target < w.Monsters.Count && w.Monsters[e.Target] is var by && by.Ate.Food == Core.Combat.Army.EatenFlyer(e.Actor) && by.Ate.Size / by.R is >= 0.06f and <= 1.3f) fx.Crumbs(by, p, 1.4f, FoodKind.Tank); else fx.Boom(p, 1.6f); continue; }   // held and chewed, if it is not a crumb
            bool big = v.Kind != Unit.Patrol, sea = w.Island.HeightAt(p.X, p.Z) < 0; fx.Boom(p + new Vector3(0, 1.4f, 0), big ? 3.4f : 2.2f); if (sea) { fx.Water?.Invoke(p.X, p.Z, 3, 1); continue; }
            fx.Fire(new Vector3(p.X, MathF.Max(p.Y, g) + 1.1f, p.Z), big ? 1.7f : 1.1f, 45); if (p.Y > g + 2) continue;   // it hangs in a house: the city's rubble takes it
            var r = new Rest { Kind = v.Kind, Body = new Transform3D(new Basis(Vector3.Up, v.Yaw), new Vector3(p.X, g, p.Z)), Hot = 1, No = no, Food = -1 }; int n = w.Food.Near(p.X, p.Z, 1, close); for (int i = 0; i < n; i++) if ((FoodKind)w.Food.Kind[close[i]] == FoodKind.Debris) r.Food = close[i];
            if (v.Kind == Unit.Tank) { r.Loose = true; r.Tp = r.Body * new Vector3(0, TurretY, 0); float q = rnd.Randf() * 6.28f; r.Tv = new Vector3(MathF.Cos(q) * 2.6f, rnd.RandfRange(8, 11), MathF.Sin(q) * 2.6f); r.Axis = new Vector3(MathF.Sin(q), 0.2f, -MathF.Cos(q)).Normalized(); r.Ts = rnd.RandfRange(2.2f, 3.4f); }
            if (rests.Count >= 32) rests.RemoveAt(0); rests.Add(r);
        }
    }

    readonly Dictionary<int, (Unit Kind, float Turret, float Gun, float No)> known = new(); readonly float[] hold = new float[16];
    void Body(Unit kind, in Transform3D body, float turret, float gun, float kick, string far, float no, int i)
    {
        switch (kind)
        {
            case Unit.Tank:
                var hull = body * new Transform3D(new Basis(new Vector3(MathF.Cos(turret), 0, -MathF.Sin(turret)), -0.035f * kick), Vector3.Zero); b["tank_hull" + far].Add(hull, 0, 0, no); var tur = hull * Turn(turret, 0, new Vector3(0, TurretY, TurretZ)); b["tank_turret" + far].Add(tur, 0, 0, no);
                b["tank_gun" + far].Add(tur * Turn(0, gun, new Vector3(0, GunY, GunZ)) * At(0, 0, -0.45f * kick), 0, 0, no); break;
            case Unit.Launcher: b["sam_truck" + far].Add(body, 0, 0, no); b["sam_box" + far].Add(body * Turn(turret, gun, new Vector3(0, BoxY, BoxZ)), 0, 0, no); break;
            case Unit.Gunship: case Unit.Eye: b["heli" + far].Add(body, 0, 0, no); if (i >= 0) /* in the jaws it has stopped */ b["rotor"].Add(body * new Transform3D(Basis.FromScale(new Vector3(6.3f, 1, 6.3f)), new Vector3(0, 3.88f, -0.05f)), spin + i); break;
            case Unit.Jet: b["jet" + far].Add(body, 0, 0, no); break;
            case Unit.Patrol: b["patrol" + far].Add(body * Turn(-Num.Tau / 4, 0, Vector3.Zero), 0, 0, no); break;
        }
    }
    public void Draw(Core.Combat.Army a, Camera3D eye, float blend, float dt)
    {
        spin = (spin + 34 * dt) % Num.Tau; var e = eye.GlobalPosition;
        for (int i = rests.Count - 1; i >= 0; i--) { var r = rests[i]; if (r.Food >= 0 && !w.Food.Alive[r.Food]) { rests.RemoveAt(i); continue; } Remains(ref r, dt); rests[i] = r; }
        if (a != null) for (int i = 0; i < a.Units.Length && i < seen.Length; i++)
        {
            var u = a.Units[i]; ref var s = ref seen[i]; if (!u.Live) { s = default; continue; }
            var p = new Vector3(Num.Lerp(u.PrevX, u.X, blend), Num.Lerp(u.PrevY, u.Y, blend), Num.Lerp(u.PrevZ, u.Z, blend)); float kick = u.Recoil * u.Recoil; bool near = p.DistanceTo(e) < Near; string far = near ? "" : "_far"; float no = i * 0.7f;
            var body = new Transform3D(new Basis(Vector3.Up, u.Yaw) * new Basis(Vector3.Right, u.Kind == Unit.Gunship || u.Kind == Unit.Eye ? MathF.Min(0.22f, 0.008f * u.Speed) : 0) * new Basis(Vector3.Back, -u.Roll), p);
            Body(u.Kind, body, u.Turret, u.Gun, kick, far, no, i); if (u.Food >= 0 || u.Flies) known[u.Flies ? Core.Combat.Army.EatenFlyer(i) : u.Food] = (u.Kind, u.Turret, u.Gun, no);
            if (u.Kind is Unit.Gunship or Unit.Eye) { float up = p.Y - fx.Ground(p.X, p.Z); if (near && up < 26 && (s.Dust -= dt) < 0) { s.Dust = 0.16f; fx.Wash(p, 1 - up / 26); } }
            if (u.Falling >= 0) { if (s.At.DistanceTo(p) > 1.6f) { fx.Trail(p + new Vector3(0, 2, 0), 1.5f); s.At = p; } }
            else if (!u.Flies && near && u.Speed > 1.5f && (s.Dust -= dt) < 0) { s.Dust = 0.22f; for (int k = -1; k <= 1; k += 2) fx.TrackDust(body * new Vector3((u.Kind == Unit.Patrol ? 0.8f : 1.4f) * k, 0.3f, u.Kind == Unit.Patrol ? -2 : -3.2f), MathF.Min(1, u.Speed / 10)); }
        }
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++)   // in the jaws or the hands (Street/CrowdView.cs does the same with cars)
        {
            ref readonly var e1 = ref eater.Prey(j); if ((FoodKind)e1.Kind is not (FoodKind.Tank or FoodKind.Police) || !known.TryGetValue(e1.Food, out var k)) continue; CrowdView.Held(hold, e1, 1, k.Kind == Unit.Patrol ? 0.75f : k.Kind is Unit.Gunship or Unit.Eye or Unit.Jet ? 1.9f : 1.3f);
            Body(k.Kind, new Transform3D(new Basis(new Vector3(hold[0], hold[4], hold[8]), new Vector3(hold[1], hold[5], hold[9]), new Vector3(hold[2], hold[6], hold[10])), new Vector3(hold[3], hold[7], hold[11])), k.Turret, k.Gun, 0, "", k.No, -1);
        }
        if (a != null) for (int i = 0; i < a.Shots.Length && i < tails.Length; i++)
        {
            ref var q = ref a.Shots[i]; if (!q.Live) { tails[i] = new Vector3(1e9f, 0, 0); continue; } var p = new Vector3(Num.Lerp(q.PrevX, q.X, blend), Num.Lerp(q.PrevY, q.Y, blend), Num.Lerp(q.PrevZ, q.Z, blend)); var v = new Vector3(q.Vx, q.Vy, q.Vz);
            if (!q.Rocket) { fx.Shot(p, v, MathF.Max(0.012f, dt * 1.01f), 0.09f); continue; }
            b["rocket"].Add(Turn(MathF.Atan2(v.X, v.Z), MathF.Atan2(v.Y, MathF.Sqrt(v.X * v.X + v.Z * v.Z)), p)); if (tails[i].DistanceTo(p) > 1.4f) { var l = tails[i].DistanceTo(p) < 12 ? tails[i] : p; int m = Math.Max(1, (int)(l.DistanceTo(p) / 1.4f)); for (int k = 1; k <= m; k++) fx.Trail(l.Lerp(p, k / (float)m) - v.Normalized() * 1.2f, 0.95f); tails[i] = p; }
        }
        foreach (var q in b.Values) q.Send();
    }
    void Remains(ref Rest s, float dt)
    {
        s.Hot = MathF.Max(0.02f, s.Hot * MathF.Exp(-0.3f * dt)); float no = s.No;
        switch (s.Kind)
        {
            case Unit.Tank:
                b["wreck_tank_hull"].Add(s.Body, 0, s.Hot, no); float g = fx.Ground(s.Tp.X, s.Tp.Z) + 0.35f;
                if (s.Tv != Vector3.Zero) { s.Tv.Y -= 9.8f * dt; s.Tp += s.Tv * dt; s.Ta += s.Ts * dt; if (s.Tp.Y < g && s.Tv.Y < 0) { s.Tp.Y = g; s.Tv = Vector3.Zero; s.Ta = MathF.Round(s.Ta / MathF.PI) * MathF.PI + 0.22f; if (((int)MathF.Round((s.Ta - 0.22f) / MathF.PI) & 1) == 1) s.Tp.Y += 0.75f; fx.TrackDust(s.Tp, 1); } }
                var t = new Transform3D(new Basis(s.Axis, s.Ta) * new Basis(Vector3.Up, no * 3), s.Tp); b["wreck_tank_turret"].Add(t, 0, s.Hot, no); b["wreck_tank_gun"].Add(t * Turn(0, -0.05f, new Vector3(0, GunY, GunZ)), 0, s.Hot, no); break;
            case Unit.Launcher: b["wreck_sam_truck"].Add(s.Body, 0, s.Hot, no); b["wreck_sam_box"].Add(s.Body * Turn(0.3f, 0.12f, new Vector3(0, BoxY, BoxZ)), 0, s.Hot, no); break;
            case Unit.Gunship: case Unit.Eye: b["wreck_heli"].Add(s.Body * new Transform3D(new Basis(Vector3.Back, 0.35f), new Vector3(0, -0.7f, 0)), 0, s.Hot, no); break;
            case Unit.Patrol: b["patrol_far"].Add(s.Body * Turn(-Num.Tau / 4, 0, Vector3.Zero), 0, s.Hot, no); break;
        }
    }
}
