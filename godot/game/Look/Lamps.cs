using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>Thousands of street lamps: all of them glow and throw a pool of light; the nearest ones to the lens have real lights. Give it places (foot of the pole, way the head points).</summary>
public partial class Lamps : Node3D
{
    public const float Height = 6.8f, Reach = 1.6f; readonly List<(Vector3 at, float yaw)> all; readonly List<SpotLight3D> real = new(); readonly List<Node3D> pools = new(); ShaderMaterial head, pool; public int Lights = 32; float on = -1, wait; readonly List<(float d, int i)> near = new();
    /// <summary>The heads nearest to the lens, for the rain that falls through their light; w 0: no more.</summary>
    public void Heads(Vector4[] to) { var l = Away ?? all; for (int i = 0; i < to.Length; i++) { if (i >= near.Count || near[i].i >= l.Count) { to[i] = default; continue; } var (at, yaw) = l[near[i].i]; to[i] = new Vector4(at.X + MathF.Sin(yaw) * Reach, at.Y + Height, at.Z + MathF.Cos(yaw) * Reach, 1); } }
    /// <summary>How well the street lamps light a place, 0 none .. 1 a street; far: metres they count from.</summary>
    public float Near(float x, float z, float far) { float n = 0; for (int i = 0; i < all.Count && n < 3; i++) { float dx = all[i].at.X - x, dz = all[i].at.Z - z, d = (dx * dx + dz * dz) / (far * far); if (d < 1 && (i >= gone.Length || !gone[i])) n += 1.5f * (1 - d); } return MathF.Min(1, n / 3); }
    LampMap map; public override void _ExitTree() => map?.End();
    public Lamps() { all = new(); }
    public Lamps(List<(Vector3, float)> places) { all = places; }
    /// <summary>One lamp every 24 m on both sides of the streets of an island (a grid of blocks), turned to the road.</summary>
    public static List<(Vector3, float)> Along(Deepmaw.Core.Island land, float block, float street)
    {
        var l = new List<(Vector3, float)>(); float side = street / 2 + .6f; int n = (int)(land.Half / block);
        void Put(float x, float z, float yaw) { float y = land.HeightAt(x, z); if (land.Inland(x, z) > 32 && y < 5) l.Add((new Vector3(x, y, z), yaw)); }
        for (int i = -n; i <= n; i++) for (int k = -n; k < n; k++) for (int j = 0; j < 2; j++) { float a = i * block, b = (k + .31f + .38f * j) * block; Put(a - side, b, MathF.PI / 2); Put(a + side, b, -MathF.PI / 2); Put(b, a - side, 0); Put(b, a + side, MathF.PI); }
        return l;
    }
    /// <summary>The lamps of the town, as core/Street/Poles.cs has set them up.</summary>
    public static List<(Vector3, float)> Of(Deepmaw.Core.World w) { var l = new List<(Vector3, float)>(); foreach (var p in w.Poles.All) l.Add((new Vector3(p.X, p.Y, p.Z), p.Yaw)); return l; }
    /// <summary>Whether a lamp still stands; whoever eats one takes its light away as well.</summary>
    public Func<int, bool> Stands; /* where the top of one that was run over points, or no number */ public Func<int, float> Lies; bool[] down = Array.Empty<bool>(); readonly List<(int i, float t, float to)> tilt = new(); bool[] gone = Array.Empty<bool>(); (MultiMesh Pole, MultiMesh Head, MultiMesh Light, int At, Vector3 Middle)[] own = Array.Empty<(MultiMesh, MultiMesh, MultiMesh, int, Vector3)>(); float look;
    void Set(int i, bool there)
    {
        var o = own[i]; var t = new Transform3D(there ? new Basis(Vector3.Up, all[i].yaw) : Basis.FromScale(Vector3.One * 1e-4f), all[i].at - o.Middle); o.Pole.SetInstanceTransform(o.At, t); o.Head.SetInstanceTransform(o.At, t * new Transform3D(Basis.Identity, new Vector3(0, Height - .05f, Reach))); o.Light.SetInstanceTransform(o.At, t * new Transform3D(Basis.Identity, new Vector3(0, .06f, Reach)));
    }
    /// <summary>It falls like a tree and its light goes out.</summary>
    void Tilt(int i, float ang, float to)
    {
        var o = own[i]; var t = new Transform3D(new Basis(new Vector3(MathF.Cos(to), 0, -MathF.Sin(to)), ang) * new Basis(Vector3.Up, all[i].yaw), all[i].at - o.Middle); o.Pole.SetInstanceTransform(o.At, t); o.Head.SetInstanceTransform(o.At, new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), t.Origin)); o.Light.SetInstanceTransform(o.At, new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), t.Origin));
    }
    /// <summary>The meshes of a lamp, for the towns of the far islands (City/FarTownView.cs); they glow with all others.</summary>
    public static (Mesh Pole, Mesh Head, Mesh Light) Parts { get; private set; }
    /// <summary>Lamps of a far town the lens is near to: then the real lights stand there and not in the first town.</summary>
    public static List<(Vector3 at, float yaw)> Away;
    static MultiMesh Many(Node3D n, Mesh mesh, int count, bool shadow, float seen = 0) { var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = count }; n.AddChild(new MultiMeshInstance3D { Multimesh = m, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = seen }); return m; }
    public override void _Ready()
    {
        var steel = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/lamppost.gdshader") }; steel.SetShaderParameter(Names.Of("high"), Height); head = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/lamphead.gdshader") }; pool = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/pool.gdshader"), RenderPriority = 1 };
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.Append(new CylinderMesh { TopRadius = .06f, BottomRadius = .11f, Height = Height, RadialSegments = 8, Rings = 1 }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height / 2, 0))); st.Append(new BoxMesh { Size = new Vector3(.08f, .08f, Reach) }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height - .04f, Reach / 2))); st.Append(new BoxMesh { Size = new Vector3(.34f, .10f, .8f) }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height + .03f, Reach))); var pole = st.Commit(); pole.SurfaceSetMaterial(0, steel);
        /* pieces of 200 m, so that what is out of sight costs nothing; poles without a shadow: there are over a thousand */
        var bulb = new BoxMesh { Size = new Vector3(.28f, .04f, .7f), Material = head }; Mesh glow = Streaks.With(new PlaneMesh { Size = new Vector2(26, 26), Material = pool }, 1.1f, (new Vector3(0, Height, 0), new Color(1, .70f, .38f), Vector3.Up)); Parts = (pole, bulb, glow); var parts = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < all.Count; i++) { var key = ((int)MathF.Floor(all[i].at.X / 200), (int)MathF.Floor(all[i].at.Z / 200)); if (!parts.TryGetValue(key, out var l)) parts[key] = l = new(); l.Add(i); }
        gone = new bool[all.Count]; down = new bool[all.Count]; own = new (MultiMesh, MultiMesh, MultiMesh, int, Vector3)[all.Count]; foreach (var (key, l) in parts)
        {
            var part = new Node3D { Position = new Vector3(key.Item1 * 200 + 100, 0, key.Item2 * 200 + 100) }; AddChild(part); var lit = new Node3D { Visible = false }; part.AddChild(lit); pools.Add(lit); MultiMesh poles = Many(part, pole, l.Count, false, 420), heads = Many(part, bulb, l.Count, false, 900), light = Many(lit, glow, l.Count, false, 1500); foreach (var c in lit.GetChildren()) if (c is GeometryInstance3D v) { v.Layers = Fx.Bodies; v.ExtraCullMargin = 60; } /* as in HeadLamps */
            for (int i = 0; i < l.Count; i++) { own[l[i]] = (poles, heads, light, i, part.Position); Set(l[i], true); }
        }
        eaten = Many(this, pole, 12, false); eaten.VisibleInstanceCount = 0; eaten.CustomAabb = Herd.Wide;
        for (int i = 0; i < 64; i++) { var l = new SpotLight3D { LightColor = new Color(1, .74f, .43f), SpotRange = 18, SpotAngle = 84, SpotAngleAttenuation = .45f, SpotAttenuation = 1.0f /* wide enough for the walls beside it and for a monster that walks past */, ShadowEnabled = false, RotationDegrees = new Vector3(-90, 0, 0), Visible = false, LightSpecular = .6f, LightVolumetricFogEnergy = 2 }; real.Add(l); AddChild(l); }
    }
    MultiMesh eaten; readonly float[] held = new float[12 * 12]; readonly float[] one = new float[12]; /* which food is a post of these */ public Func<int, bool> Post;
    /// <summary>Posts in the hands and jaws (core/Body/Mover.Eat.cs), held by the middle, their light out.</summary>
    public void Dine()
    {
        int n = 0; if (Post != null) foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int m = 0; m < eater.Morsels && n < 12; m++) { ref readonly var e = ref eater.Prey(m); if (e.Kind != (byte)Core.FoodKind.Lamp || !Post(e.Food)) continue; CrowdView.Held(one, e, 1, 0.5f * Height); Array.Copy(one, 0, held, 12 * n++, 12); }
        if (n > 0) RenderingServer.MultimeshSetBuffer(eaten.GetRid(), held); if (n > 0 || eaten.VisibleInstanceCount > 0) eaten.VisibleInstanceCount = n;
    }
    /// <summary>k: 0 day .. 1 night.</summary>
    public void Follow(Vector3 eye, float k, float dt)
    {
        if (Stands != null && (look -= dt) <= 0) { look = .1f; for (int i = 0; i < gone.Length; i++) if (gone[i] == Stands(i)) { gone[i] = !gone[i]; map?.Changed(); Set(i, !gone[i]); if (!gone[i]) down[i] = false; tilt.RemoveAll(q => q.i == i); } else if (!gone[i] && !down[i] && Lies != null && Lies(i) is var to && !float.IsNaN(to)) { down[i] = true; tilt.Add((i, 0, to)); } }
        for (int j = tilt.Count - 1; j >= 0; j--) { var (i, t, to) = tilt[j]; t += dt; float q = MathF.Min(1, t / 0.75f); Tilt(i, 1.53f * q * q, to); if (q >= 1) tilt.RemoveAt(j); else tilt[j] = (i, t, to); }
        if (k > .01f) { if (map == null && this.all.Count > 0) map = new LampMap(this.all, gone); map?.Step(gone, dt); }
        if (MathF.Abs(k - on) > .004f) { on = k; head.SetShaderParameter(Names.Of("power"), 9 * k); pool.SetShaderParameter(Names.Of("power"), .15f * k); foreach (var p in pools) p.Visible = k > .01f; }
        if ((wait -= dt) > 0) return; wait = .15f; near.Clear(); int standing = 0; var all = Away ?? this.all; if (k > .01f) for (int i = 0; i < all.Count; i++) if (Away != null || !gone[i] && !down[i]) { standing++; float d = all[i].at.DistanceSquaredTo(eye); if (d < 110 * 110) near.Add((d, i)); } /* no real light stands farther off, so only these need an order */ near.Sort(); float far = standing <= Lights ? 60 : Lights == 0 ? 0 : near.Count > Lights ? MathF.Sqrt(near[Lights].d) : 110; pool.SetShaderParameter(Names.Of("real"), far);
        for (int i = 0; i < real.Count; i++) { bool v = i < Lights && i < near.Count && near[i].d < far * far; real[i].Visible = v; if (!v) continue; var (at, yaw) = all[near[i].i]; real[i].Position = at + new Vector3(MathF.Sin(yaw) * Reach, Height - .1f, MathF.Cos(yaw) * Reach); real[i].LightEnergy = 5.5f * k * (1 - Mathf.SmoothStep(far * .65f, far * .95f, MathF.Sqrt(near[i].d))); }
    }
}
