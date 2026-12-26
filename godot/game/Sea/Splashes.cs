using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Water thrown up: a body that falls into the sea, steps in the shallows, and whatever calls Burst (blasts, shells). Twenty-two bursts at most, all made at the start; the oldest gives way.</summary>
public partial class Splashes : Node3D
{
    const int Pieces = 5, Bursts = 22; readonly World w; readonly MultiMeshInstance3D[] b = new MultiMeshInstance3D[Bursts]; readonly float[] age = new float[Bursts], end = new float[Bursts], wide = new float[Bursts], quick = new float[Bursts], force = new float[Bursts];
    /// <summary>Where the foam goes that stays on the water when the burst has fallen back.</summary>
    public SeaView Sea; float dice;
    /// <summary>The splashes of the world that is drawn now, for the hands that strike the water (SeaWake.Strokes).</summary>
    public static Splashes Now; public override void _ExitTree() { if (Now == this) Now = null; }
    public Splashes() { }
    public Splashes(World world) { w = world; }
    public override void _Ready()
    {
        Now = this;
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/splash.gdshader"), RenderPriority = 2 /* after the sea, which is drawn as see-through too */ }; mat.SetShaderParameter(Names.Of("films"), GD.Load<Texture2D>("res://assets/fx/splash_films.webp")); var quad = new QuadMesh { Size = Vector2.One, Material = mat };
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = quad, InstanceCount = Pieces }; for (int i = 0; i < Pieces; i++) mm.SetInstanceTransform(i, Transform3D.Identity);
        for (int i = 0; i < Bursts; i++) { AddChild(b[i] = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); age[i] = end[i] = 100; }
    }
    public const int Crown = 0, Sheet = 1, Trail = 2;
    /// <summary>size: radius in metres of what hits the water at (x, z); strength 1: thrown about twice as high as that. film: what the cards show (tools/art/splash).</summary>
    public void Burst(float x, float z, float size, float strength = 1, float vx = 0, float vz = 0, int film = Crown)
    {
        float high = MathF.Max(0.15f, 2.1f * size * strength * (size > 25 ? MathF.Pow(25 / size, 0.3f) : 1)); /* a giant's own spray must not hide its fight: lower in proportion, and down again after nine seconds (fight lane) */ int i = 0; for (int k = 1; k < Bursts; k++) if (age[k] / end[k] > age[i] / end[i]) i = k; age[i] = 0; wide[i] = size + 0.5f * high; force[i] = Math.Clamp(0.65f + 0.35f * strength, 0, 1); end[i] = 3.4f * MathF.Sqrt(2 * high / 9.81f); quick[i] = MathF.Max(1 + 0.6f * Num.Smooth(3, 20, size) /* a great body is gone from the place before its water stands: a little faster than nature */, end[i] / 9); dice = (dice + 0.618f) % 1;
        b[i].Position = new Vector3(x, w.Sea.Height(x, z, w.Time), z); b[i].CustomAabb = new Aabb(new Vector3(-size - 5 * high, -size, -size - 5 * high), new Vector3(2 * size + 10 * high, size + 2.5f * high, 2 * size + 10 * high)); { float most = 2.0f * MathF.Sqrt(2 * 9.81f * high), v = MathF.Sqrt(vx * vx + vz * vz), k = (v > most ? most / v : 1) / quick[i]; b[i].SetInstanceShaderParameter(Names.Of("carry"), new Vector4(vx * k, 0, vz * k, 0)); } b[i].SetInstanceShaderParameter(Names.Of("burst"), new Vector4(size, high, dice, film)); b[i].SetInstanceShaderParameter(Names.Of("age"), 0f); b[i].Visible = true;
    }
    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
        {
            if (e.Kind == EventKind.Splash) { if (e.Size > 0.45f * w.Monsters[e.Actor].R) Sea?.Plunge(e.X, e.Z, 1.05f * w.Monsters[e.Actor].R * Math.Clamp(e.Size / w.Monsters[e.Actor].R, 0.5f, 1.3f)); Burst(e.X, e.Z, 0.8f * w.Monsters[e.Actor].R, Math.Clamp(0.55f * e.Size / w.Monsters[e.Actor].R, 0.2f, 1.2f), w.Monsters[e.Actor].Vx, w.Monsters[e.Actor].Vz); }
            else if (e.Kind == EventKind.Quake && w.Island.HeightAt(e.X, e.Z) <= 0.15f) { Burst(e.X, e.Z, 0.5f * e.Size, 0.9f, film: Sheet); Sea?.Foam(e.X, e.Z, 0.9f * e.Size, 0.8f); }   // a body is struck on the water
            else if (e.Kind == EventKind.Maul && e.Target >= 0 && e.Target < w.Monsters.Count) { var m = w.Monsters[e.Target]; Burst(m.X, m.Z, 0.9f * m.R, 0.8f, film: Sheet); Sea?.Foam(m.X, m.Z, 1.6f * m.R, 0.7f); }   // the water boils where it was bitten
            else if (e.Kind == EventKind.Step && e.Actor >= 0 && e.Actor < w.Monsters.Count && !(w.Monsters[e.Actor].Sunk > 0.35f * w.Monsters[e.Actor].R && !w.Monsters[e.Actor].Air) /* who swims has no footsteps */) { var m = w.Monsters[e.Actor]; float deep = m.Depth / m.R; if (deep > 0.04f && deep < 1.1f) { Burst(e.X, e.Z, 0.34f * m.R, 0.5f + 0.9f * Num.Clamp01(m.SpeedNow / MathF.Max(0.1f, m.Speed)), 0.6f * m.Vx, 0.6f * m.Vz); Sea?.Foam(e.X, e.Z, 0.6f * m.R, 0.8f); } }
        }
    }
    readonly float[] deep = new float[64], trail = new float[64], dived = new float[64]; readonly bool[] struck = new bool[64];
    /// <summary>The head breaks through before the body does: a first, narrower crown, while the great one comes with the leap (EventKind.Splash).</summary>
    void Heads() { foreach (var m in w.Monsters) { int i = m.Id & 63; float s = m.Alive && !m.Air ? m.Sunk / m.R : 0; if (deep[i] > 1.15f && s is <= 1.15f and > 0.3f && m.Vy > 0.5f * MathF.Sqrt(9.81f * m.R)) Burst(m.X + 0.5f * m.R * MathF.Sin(m.Yaw), m.Z + 0.5f * m.R * MathF.Cos(m.Yaw), 0.75f * m.R, 0.6f, m.Vx, m.Vz); deep[i] = s;
        /* going under: the water closes over it with a ring of foam and a last spout */ if (m.Alive && !m.Air && deep[i] >= 0.45f && dived[i] < 0.45f && m.Vy < -0.15f * MathF.Sqrt(9.81f * m.R) && m.Depth > 1.5f * m.R) { Burst(m.X - 0.3f * m.R * MathF.Sin(m.Yaw), m.Z - 0.3f * m.R * MathF.Cos(m.Yaw), 0.7f * m.R, 0.5f, 0.5f * m.Vx, 0.5f * m.Vz); Sea?.Foam(m.X, m.Z, 1.5f * m.R, 0.95f); Sea?.Plunge(m.X, m.Z, 0.35f * m.R); } dived[i] = deep[i];
        /* while the rest of it still comes out of the water, the water comes with it: smaller crowns where the body stands in the surface now */ float level = m.Air ? w.Sea.Height(m.X, m.Z, w.Time) : 0; if (m.Alive && m.Air && m.Burst > 0 && m.Vy > 0 && m.Y < level + 1.5f * m.R && w.Time > trail[i]) { trail[i] = w.Time + 0.10f * MathF.Pow(MathF.Max(1, m.R / 3), 0.4f); Burst(m.X, m.Z, 0.5f * m.R, 1.7f, 0.45f * m.Vx, 0.45f * m.Vz); /* a row of columns along his way, not a slab that slides after him */ Sea?.Foam(m.X, m.Z, 0.9f * m.R, 0.9f); } if (trail[i] > w.Time + 9) trail[i] = 0;
        /* and falling back it strikes the water with whatever comes first, long before its middle floats (EventKind.Splash) */ bool falls = m.Alive && m.Air && m.Vy < -0.2f * MathF.Sqrt(9.81f * m.R) && w.Island.HeightAt(m.X, m.Z) < -m.R, low = m.Y < level + 0.15f * m.R; if (falls && low && !struck[i]) { struck[i] = true; Burst(m.X + 0.6f * m.R * MathF.Sin(m.Yaw), m.Z + 0.6f * m.R * MathF.Cos(m.Yaw), 1.0f * m.R, 1.0f, 0.95f * m.Vx, 0.95f * m.Vz, Sheet); Sea?.Foam(m.X, m.Z, 1.5f * m.R, 0.95f); } if (!m.Air) struck[i] = false; } }
    public void Draw(float dt) { Heads(); for (int i = 0; i < Bursts; i++) { if (!b[i].Visible) continue; float was = age[i] / end[i]; age[i] += dt * quick[i]; float now = age[i] / end[i]; if (now > 0.3f && was < 0.85f && Sea != null) Sea.Foam(b[i].Position.X, b[i].Position.Z, wide[i] * (0.6f + 0.6f * now), force[i] * Num.Smooth(0.3f, 0.6f, now)); if (age[i] > end[i]) b[i].Visible = false; else b[i].SetInstanceShaderParameter(Names.Of("age"), age[i]); } }
}
