using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>Thousands of street lamps: all of them glow and throw a pool of light; the nearest ones to the lens have real lights. Give it places (foot of the pole, way the head points).</summary>
public partial class Lamps : Node3D
{
    public const float Height = 6.8f, Reach = 1.6f; readonly List<(Vector3 at, float yaw)> all; readonly List<SpotLight3D> real = new(); readonly List<Node3D> pools = new(); ShaderMaterial head, pool; int lights; public int Lights { get => lights; set { lights = Math.Clamp(value, 0, 64); while (real.Count < lights && IsInsideTree()) Lamp(); for (int i = lights; i < real.Count; i++) real[i].Visible = false; } }
    float on = -1, wait; readonly List<(float d, int i)> near = new();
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
    /// <summary>The lamps of the town (numbers: core/City/Town.cs): on the pavements along its streets and on both sides of the boulevard.</summary>
    public static List<(Vector3, float)> Of(Deepmaw.Core.Town t)
    {
        var l = new List<(Vector3, float)>(); const float In = .9f; void Put(float x, float z, float yaw) => l.Add((new Vector3(x, t.Island.HeightAt(x, z), z), yaw));
        for (int r = 0; r < Deepmaw.Core.Town.Rows; r++) for (int c = 0; c < Deepmaw.Core.Town.Cols; c++)
            {
                if (t.At(c, r) == 0) continue; float x0 = Deepmaw.Core.Town.ColX(c), z0 = Deepmaw.Core.Town.RowZ(r), w = Deepmaw.Core.Town.BlockW, d = Deepmaw.Core.Town.BlockD;
                for (float s = 14; s < w; s += 30) { Put(x0 + s, z0 + In, MathF.PI); Put(x0 + w - s, z0 + d - In, 0); }
                for (float s = 14; s < d; s += 28) { bool left = c == Deepmaw.Core.Town.HalfCols, right = c == Deepmaw.Core.Town.HalfCols - 1; Put(x0 + (left ? -6.8f : In), z0 + s, -MathF.PI / 2); Put(x0 + w + (right ? 6.8f : -In), z0 + d - s, MathF.PI / 2); }
            }
        return l;
    }
    static MultiMesh Many(Node3D n, Mesh mesh, int count, bool shadow, float seen = 0) { var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = count }; n.AddChild(new MultiMeshInstance3D { Multimesh = m, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = seen }); return m; }
    public override void _Ready()
    {
        var steel = new StandardMaterial3D { AlbedoColor = new Color(.10f, .11f, .12f), Roughness = .55f, Metallic = .4f }; head = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/lamphead.gdshader") }; pool = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/look/pool.gdshader"), RenderPriority = 1 };
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.AppendFrom(new CylinderMesh { TopRadius = .06f, BottomRadius = .11f, Height = Height, RadialSegments = 8, Rings = 1 }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height / 2, 0))); st.AppendFrom(new BoxMesh { Size = new Vector3(.08f, .08f, Reach) }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height - .04f, Reach / 2))); st.AppendFrom(new BoxMesh { Size = new Vector3(.34f, .10f, .8f) }, 0, new Transform3D(Basis.Identity, new Vector3(0, Height + .03f, Reach))); var pole = st.Commit(); pole.SurfaceSetMaterial(0, steel);
        /* pieces of 200 m, so that what is out of sight costs nothing; poles without a shadow: there are over a thousand */
        var bulb = new BoxMesh { Size = new Vector3(.28f, .04f, .7f), Material = head }; var glow = new PlaneMesh { Size = new Vector2(26, 26), Material = pool }; var parts = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < all.Count; i++) { var key = ((int)MathF.Floor(all[i].at.X / 200), (int)MathF.Floor(all[i].at.Z / 200)); if (!parts.TryGetValue(key, out var l)) parts[key] = l = new(); l.Add(i); }
        foreach (var (key, l) in parts)
        {
            var part = new Node3D { Position = new Vector3(key.Item1 * 200 + 100, 0, key.Item2 * 200 + 100) }; AddChild(part); var lit = new Node3D { Visible = false }; part.AddChild(lit); pools.Add(lit); MultiMesh poles = Many(part, pole, l.Count, false, 420), heads = Many(part, bulb, l.Count, false, 900), light = Many(lit, glow, l.Count, false, 1500);
            for (int i = 0; i < l.Count; i++) { var t = new Transform3D(new Basis(Vector3.Up, all[l[i]].yaw), all[l[i]].at - part.Position); poles.SetInstanceTransform(i, t); heads.SetInstanceTransform(i, t * new Transform3D(Basis.Identity, new Vector3(0, Height - .05f, Reach))); light.SetInstanceTransform(i, t * new Transform3D(Basis.Identity, new Vector3(0, .06f, Reach))); }
        }
        while (real.Count < Lights) Lamp();
    }
    void Lamp() { var l = new SpotLight3D { LightColor = new Color(1, .74f, .43f), SpotRange = 15, SpotAngle = 68, SpotAngleAttenuation = .7f, SpotAttenuation = 1.1f, ShadowEnabled = false, RotationDegrees = new Vector3(-90, 0, 0), Visible = false, LightSpecular = 1.5f, LightVolumetricFogEnergy = 2 }; real.Add(l); AddChild(l); }
    /// <summary>k: 0 day .. 1 night.</summary>
    public void Follow(Vector3 eye, float k, float dt)
    {
        if (MathF.Abs(k - on) > .004f) { on = k; head.SetShaderParameter("power", 9 * k); pool.SetShaderParameter("power", .15f * k); foreach (var p in pools) p.Visible = k > .01f; }
        if ((wait -= dt) > 0 && k > 0) return; wait = .15f; near.Clear(); if (k > .01f) for (int i = 0; i < all.Count; i++) near.Add((all[i].at.DistanceSquaredTo(eye), i)); near.Sort(); float far = near.Count > Lights ? Lights == 0 ? 0 : MathF.Sqrt(near[Lights].d) : 60; far = MathF.Min(far, 110); pool.SetShaderParameter("real", far);
        for (int i = 0; i < Lights; i++) { bool v = i < near.Count && near[i].d < far * far; real[i].Visible = v; if (!v) continue; var (at, yaw) = all[near[i].i]; real[i].Position = at + new Vector3(MathF.Sin(yaw) * Reach, Height - .1f, MathF.Cos(yaw) * Reach); real[i].LightEnergy = 5.5f * k * (1 - Mathf.SmoothStep(far * .65f, far * .95f, MathF.Sqrt(near[i].d))); }
    }
}
