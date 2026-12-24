using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the army (core/Sim/Army.cs): one draw call for each part and distance, whatever the number of machines. Adds what the rules do not need: recoil, dust under the tracks, rotors, rocket tails,
/// and what is left of a machine: it blows up, throws its turret, burns and stays as a wreck. Models: tools/port/army_glb.js.</summary>
public partial class ArmyView : Node3D
{
    sealed class Batch
    {
        public MultiMesh Mm; float[] buf; int n; readonly int first;
        public Batch(Node3D parent, Mesh mesh, Material mat, int room, bool shadow)
        {
            first = room; buf = new float[room * 16]; Mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = room, VisibleInstanceCount = 0 };
            parent.AddChild(new MultiMeshInstance3D { Multimesh = Mm, MaterialOverride = mat, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-3000, -100, -3000), new Vector3(6000, 1500, 6000)) });
        }
        public void Add(in Transform3D t, float a = 0, float b = 0, float c = 0)
        {
            if (n >= first) return; int o = n++ * 16; var q = t.Basis; buf[o] = q.X.X; buf[o + 1] = q.Y.X; buf[o + 2] = q.Z.X; buf[o + 3] = t.Origin.X; buf[o + 4] = q.X.Y; buf[o + 5] = q.Y.Y; buf[o + 6] = q.Z.Y; buf[o + 7] = t.Origin.Y; buf[o + 8] = q.X.Z; buf[o + 9] = q.Y.Z; buf[o + 10] = q.Z.Z; buf[o + 11] = t.Origin.Z; buf[o + 12] = a; buf[o + 13] = b; buf[o + 14] = c; buf[o + 15] = 0;
        }
        public void Send() { if (n > 0) RenderingServer.MultimeshSetBuffer(Mm.GetRid(), buf); if (n > 0 || Mm.VisibleInstanceCount > 0) Mm.VisibleInstanceCount = n; n = 0; }
    }
    struct Seen { public bool Alive; public float Hot, Dust, X, Z; public bool Loose; public Vector3 Tp, Tv, Axis; public float Ta, Ts; }

    readonly World w; readonly Fx fx; readonly Seen[] seen; readonly Dictionary<string, Batch> b = new(); readonly RandomNumberGenerator rnd = new() { Seed = 3 }; float spin; readonly List<Vector3> tails = new();
    /// <summary>Metres from the eye at which the plain models take over.</summary>
    public float Near = 150;
    static readonly string[] Parts = { "tank_hull", "tank_turret", "tank_gun", "sam_truck", "sam_box", "heli", "jet", "patrol" };
    public ArmyView() { }
    public ArmyView(World world, Fx effects) { w = world; fx = effects; seen = new Seen[w.Army.Units.Length]; }

    static Mesh Take(string name) { var s = GD.Load<PackedScene>($"res://assets/army/{name}.glb").Instantiate(); Mesh m = null; void Look(Node n) { if (n is MeshInstance3D q) m = q.Mesh; foreach (var c in n.GetChildren()) Look(c); } Look(s); s.Free(); return m; }
    public override void _Ready()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/army.gdshader") }; mat.SetShaderParameter("noise", new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 8, Frequency = 0.03f, FractalOctaves = 5 } });
        int room = w.Army.Units.Length; foreach (var p in Parts) { b[p] = new Batch(this, Take(p), mat, room, true); b[p + "_far"] = new Batch(this, Take(p + "_far"), mat, room, false); if (p is not ("jet" or "patrol")) b["wreck_" + p] = new Batch(this, Take("wreck_" + p), mat, room, true); }
        b["rocket"] = new Batch(this, Take("rocket"), mat, 64, false); b["rotor"] = new Batch(this, new PlaneMesh { Size = new Vector2(2, 2) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/rotor.gdshader") }, room, false);
        foreach (var q in b.Values) q.Add(new Transform3D(Basis.FromScale(Vector3.One * 0.001f), new Vector3(0, -50, 0))); foreach (var q in b.Values) q.Send();   // each is drawn once while the game loads
    }
    static Transform3D At(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
    static Transform3D Turn(float yaw, float rise, Vector3 at) => new(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -rise), at);

    public void Draw(Camera3D eye, float blend, float dt)
    {
        spin = (spin + 34 * dt) % Num.Tau; var e = eye.GlobalPosition; var a = w.Army;
        for (int i = 0; i < a.Count; i++)
        {
            ref var u = ref a.Units[i]; ref var s = ref seen[i]; if (!u.Alive && !u.Wreck) { s = default; continue; }
            var p = new Vector3(Num.Lerp(u.PrevX, u.X, blend), Num.Lerp(u.PrevY, u.Y, blend), Num.Lerp(u.PrevZ, u.Z, blend)); float yaw = u.PrevYaw + Num.AngDiff(u.PrevYaw, u.Yaw) * blend, since = w.Time - u.Fired, kick = since < 0 ? 0 : since < 0.05f ? since * 20 : MathF.Exp(-5 * (since - 0.05f)); bool near = p.DistanceTo(e) < Near; string far = near ? "" : "_far"; float no = i * 0.7f;
            var body = new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -u.Pitch) * new Basis(Vector3.Back, -u.Roll), p); bool land = u.Kind is UnitKind.Tank or UnitKind.Launcher or UnitKind.Patrol;
            if (u.Wreck) { if (s.Alive || s.Hot == 0) Die(ref s, u, p, body); s.Alive = false; s.Hot = MathF.Max(0.02f, s.Hot * MathF.Exp(-0.3f * dt)); Remains(ref s, u, body, no, dt); continue; }
            s.Alive = true; float aim = Num.AngDiff(yaw, u.AimYaw);
            switch (u.Kind)
            {
                case UnitKind.Tank:
                    var hull = body * new Transform3D(new Basis(new Vector3(MathF.Cos(aim), 0, -MathF.Sin(aim)), -0.035f * kick), Vector3.Zero); b["tank_hull" + far].Add(hull, 0, 0, no); var tur = hull * Turn(aim, 0, new Vector3(0, Army.TurretY, Army.TurretZ)); b["tank_turret" + far].Add(tur, 0, 0, no);
                    b["tank_gun" + far].Add(tur * Turn(0, u.AimRise, new Vector3(0, Army.GunY, Army.GunZ)) * At(0, 0, -0.45f * kick), 0, 0, no); break;
                case UnitKind.Launcher: b["sam_truck" + far].Add(body, 0, 0, no); b["sam_box" + far].Add(body * Turn(aim, u.AimRise, new Vector3(0, Army.BoxY, Army.BoxZ)), 0, 0, no); break;
                case UnitKind.Heli: b["heli" + far].Add(body * At(0, -2, 0), 0, 0, no); b["rotor"].Add(body * new Transform3D(Basis.FromScale(new Vector3(6.3f, 1, 6.3f)), new Vector3(0, 1.88f, -0.05f)), spin + i); if (near && p.Y - fx.Ground(p.X, p.Z) is < 26 && (s.Dust -= dt) < 0) { s.Dust = 0.16f; fx.Wash(p, 1 - (p.Y - fx.Ground(p.X, p.Z)) / 26); } break;
                case UnitKind.Jet: b["jet" + far].Add(body, 0, 0, no); break;
                case UnitKind.Patrol: b["patrol" + far].Add(body * Turn(-Num.Tau / 4, 0, Vector3.Zero), 0, 0, no); break;
            }
            if (land && near) { float v = new Vector2(p.X - s.X, p.Z - s.Z).Length() / MathF.Max(dt, 1e-3f); if (v > 1.5f && v < 60 && (s.Dust -= dt) < 0) { s.Dust = 0.22f; for (int k = -1; k <= 1; k += 2) fx.TrackDust(body * new Vector3(1.4f * k, 0.3f, -3.2f), MathF.Min(1, v / 10)); } }
            s.X = p.X; s.Z = p.Z;
        }
        var sh = a.Shells; while (tails.Count < sh.Count) tails.Add(new Vector3(1e9f, 0, 0));
        for (int i = 0; i < sh.Count; i++)
        {
            var q = sh[i]; var p = new Vector3(Num.Lerp(q.PrevX, q.X, blend), Num.Lerp(q.PrevY, q.Y, blend), Num.Lerp(q.PrevZ, q.Z, blend)); var v = new Vector3(q.Vx, q.Vy, q.Vz);
            if (!q.Rocket) { fx.Shot(p, v, MathF.Max(0.012f, dt * 1.01f), 0.09f); continue; }
            b["rocket"].Add(Turn(MathF.Atan2(v.X, v.Z), MathF.Atan2(v.Y, MathF.Sqrt(v.X * v.X + v.Z * v.Z)), p)); if (tails[i].DistanceTo(p) > 1.4f) { var l = tails[i].DistanceTo(p) < 12 ? tails[i] : p; int m = Math.Max(1, (int)(l.DistanceTo(p) / 1.4f)); for (int k = 1; k <= m; k++) fx.Trail(l.Lerp(p, k / (float)m) - v.Normalized() * 1.2f, 0.55f); tails[i] = p; }
        }
        foreach (var q in b.Values) q.Send();
    }
    void Die(ref Seen s, in Unit u, Vector3 p, Transform3D body)
    {
        bool big = u.Kind != UnitKind.Patrol; fx.Boom(p + new Vector3(0, 1.4f, 0), big ? 3.4f : 2.2f); fx.Fire(p + new Vector3(0, 1.1f, 0), big ? 1.7f : 1.1f, 45); s.Hot = 1; s.Loose = false;
        if (u.Kind == UnitKind.Tank) { s.Loose = true; s.Tp = body * new Vector3(0, Army.TurretY, 0); float a = rnd.Randf() * 6.28f; s.Tv = new Vector3(MathF.Cos(a) * 2.6f, rnd.RandfRange(8, 11), MathF.Sin(a) * 2.6f); s.Axis = new Vector3(MathF.Sin(a), 0.2f, -MathF.Cos(a)).Normalized(); s.Ta = 0; s.Ts = rnd.RandfRange(2.2f, 3.4f); }
    }
    void Remains(ref Seen s, in Unit u, Transform3D body, float no, float dt)
    {
        switch (u.Kind)
        {
            case UnitKind.Tank:
                b["wreck_tank_hull"].Add(body, 0, s.Hot, no); if (!s.Loose) break; float g = fx.Ground(s.Tp.X, s.Tp.Z) + 0.35f;
                if (s.Tv != Vector3.Zero) { s.Tv.Y -= 9.8f * dt; s.Tp += s.Tv * dt; s.Ta += s.Ts * dt; if (s.Tp.Y < g && s.Tv.Y < 0) { s.Tp.Y = g; s.Tv = Vector3.Zero; s.Ta = MathF.Round(s.Ta / MathF.PI) * MathF.PI + 0.22f; if (((int)MathF.Round((s.Ta - 0.22f) / MathF.PI) & 1) == 1) s.Tp.Y += 0.75f; fx.TrackDust(s.Tp, 1); } }
                var t = new Transform3D(new Basis(s.Axis, s.Ta) * new Basis(Vector3.Up, no * 3), s.Tp); b["wreck_tank_turret"].Add(t, 0, s.Hot, no); b["wreck_tank_gun"].Add(t * Turn(0, -0.05f, new Vector3(0, Army.GunY, Army.GunZ)), 0, s.Hot, no); break;
            case UnitKind.Launcher: b["wreck_sam_truck"].Add(body, 0, s.Hot, no); b["wreck_sam_box"].Add(body * Turn(0.3f, 0.12f, new Vector3(0, Army.BoxY, Army.BoxZ)), 0, s.Hot, no); break;
            case UnitKind.Heli: b["wreck_heli"].Add(body * new Transform3D(new Basis(Vector3.Back, 0.35f), new Vector3(0, -0.7f, 0)), 0, s.Hot, no); break;
            case UnitKind.Patrol: b["patrol_far"].Add(body * Turn(-Num.Tau / 4, 0, Vector3.Zero), 0, s.Hot, no); break;
        }
    }
}
