using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>What floats in the water while the lens is under it: specks that drift by, bubbles from the mouths of the monsters, sand stirred up by their feet. Two draw calls; nothing is allocated while it runs.</summary>
public partial class Drift : Node3D
{
    const int Max = 420, Specks = 700; readonly World w; readonly Vector3[] at = new Vector3[Max], go = new Vector3[Max]; readonly float[] life = new float[Max], full = new float[Max], size = new float[Max]; readonly bool[] sand = new bool[Max], red = new bool[Max]; readonly float[] data = new float[Max * 16];
    MultiMeshInstance3D pieces, specks; ShaderMaterial speckMat; int next, seen; float breath; readonly Rng r = new(11); readonly int[] foot = new int[16];
    public int Alive { get; private set; }
    public Drift() { }
    public Drift(World world) { w = world; }
    public override void _Ready()
    {
        AddChild(pieces = Many(Max, "drift", 110, out _)); AddChild(specks = Many(Specks, "specks", 109, out speckMat)); specks.Multimesh.VisibleInstanceCount = Specks;
        for (int i = 0; i < Specks; i++) { specks.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(r.Next(), r.Next(), r.Next()))); specks.Multimesh.SetInstanceCustomData(i, new Color(r.Next(), r.Next(), r.Next())); }
        Visible = false;
    }
    static MultiMeshInstance3D Many(int n, string shader, int order, out ShaderMaterial m)
    {
        m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/sea/{shader}.gdshader"), RenderPriority = order };
        return new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = n, VisibleInstanceCount = 0 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Herd.Wide };
    }
    void Put(Vector3 p, Vector3 v, float s, float t, bool isSand) { int i = next; next = (next + 1) % Max; at[i] = p; go[i] = v; size[i] = s; life[i] = full[i] = t; sand[i] = isSand; red[i] = false; }
    float Any(float a) => r.Range(-a, a);

    /// <summary>Air out of a mouth: a cluster, few large ones and many small.</summary>
    public void Bubbles(Vector3 p, float big, int count) { for (int i = 0; i < count; i++) { float s = 0.06f * big * (0.45f + 1.8f * MathF.Pow(r.Next(), 3)); Put(p + new Vector3(Any(0.18f), Any(0.12f), Any(0.18f)) * big, new Vector3(Any(0.3f), 0.2f, Any(0.3f)) * MathF.Sqrt(big), s, 12, false); } }
    /// <summary>Sand thrown up from the bed: it billows outwards, hangs and sinks.</summary>
    public void Silt(Vector3 p, float big, int count) { for (int i = 0; i < count; i++) { float a = r.Range(0, Num.Tau), k = r.Range(0.3f, 1) * MathF.Sqrt(big); Put(p + new Vector3(MathF.Cos(a) * 0.45f, 0.22f, MathF.Sin(a) * 0.45f) * big, new Vector3(MathF.Cos(a) * k, r.Range(0.25f, 0.8f) * k, MathF.Sin(a) * k), r.Range(0.5f, 0.95f) * big, r.Range(2.5f, 4.5f) * MathF.Sqrt(MathF.Max(1, big)), true); } }

    /// <summary>What a bite leaves in the water: a dark cloud that spreads and thins out.</summary>
    public void Cloud(Vector3 p, float big, int count) { for (int i = 0; i < count; i++) { Put(p + new Vector3(Any(0.35f), Any(0.3f), Any(0.35f)) * big, new Vector3(Any(0.6f), Any(0.4f), Any(0.6f)) * MathF.Sqrt(big), r.Range(0.35f, 0.7f) * big, r.Range(2.2f, 3.8f) * MathF.Sqrt(MathF.Max(1, big)), true); red[(next + Max - 1) % Max] = true; } }

    /// <summary>A reef head that is bitten off or stamped on goes up in sand, chips and the air that sat in its holes.</summary>
    public void Apply(System.Collections.Generic.List<SimEvent> events, ReefView reef) { foreach (var e in events) if (reef != null && reef.Apply(e)) { var p = new Vector3(e.X, e.Y + 0.2f * e.Size, e.Z); Silt(p, 1.3f * e.Size, 16); Bubbles(p, e.Size, 12); } }

    /// <summary>Once a frame, after the camera. level: height of the water at the lens.</summary>
    public void Follow(Vector3 eye, float level, float dt, float r = 1)
    {
        bool under = eye.Y < level; if (Visible != under) Visible = under; if (w != null) Monsters(eye, dt, under); if (!under && Alive == 0) return; speckMat.SetShaderParameter(Names.Of("eye"), eye); speckMat.SetShaderParameter(Names.Of("dark"), Num.Smooth(18, 70, (level - eye.Y) / UnderWater.Big(r))); speckMat.SetShaderParameter(Names.Of("big"), UnderWater.Big(r)); { Monster by = null; if (w != null) foreach (var m in w.Monsters) if (m.Alive && (by == null || (m.X - eye.X) * (m.X - eye.X) + (m.Z - eye.Z) * (m.Z - eye.Z) < (by.X - eye.X) * (by.X - eye.X) + (by.Z - eye.Z) * (by.Z - eye.Z))) by = m; speckMat.SetShaderParameter(Names.Of("stir"), by == null ? Vector4.Zero : new Vector4(by.X, by.Y + by.R, by.Z, by.R * (0.8f + 2.2f * Num.Clamp01(by.SpeedNow / by.Speed)))); } dt = MathF.Min(dt, 0.1f);
        int n = 0; for (int i = 0; i < Max; i++)
        {
            if (life[i] <= 0) continue; life[i] -= dt; if (life[i] <= 0) continue; float age = 1 - life[i] / full[i];
            if (sand[i]) { float slow = MathF.Exp(-1.6f * dt); go[i] = new Vector3(go[i].X * slow, (go[i].Y + 0.05f * dt) * slow - 0.07f * dt, go[i].Z * slow); }
            else
            {   // a bubble rises as fast as its size lets it, on a winding path, grows as the water gets lighter and is gone at the surface
                float up = Math.Clamp(3.2f * MathF.Sqrt(size[i]), 0.25f, 3), t = (full[i] - life[i]) * 7 + i; go[i] = new Vector3(Num.Damp(go[i].X, 0.22f * MathF.Sin(t), 4, dt), Num.Damp(go[i].Y, up, 5, dt), Num.Damp(go[i].Z, 0.22f * MathF.Cos(t * 0.9f), 4, dt)); if (at[i].Y > level - 0.1f) { life[i] = 0; continue; }
            }
            at[i] += go[i] * dt; float s = sand[i] ? size[i] * (0.6f + 1.9f * MathF.Sqrt(age)) : size[i] * (1 + 0.5f * age); int o = n++ * 16;
            data[o] = s; data[o + 1] = 0; data[o + 2] = 0; data[o + 3] = at[i].X; data[o + 4] = 0; data[o + 5] = s; data[o + 6] = 0; data[o + 7] = at[i].Y; data[o + 8] = 0; data[o + 9] = 0; data[o + 10] = s; data[o + 11] = at[i].Z; data[o + 12] = age; data[o + 13] = i * 0.618f % 1; data[o + 14] = red[i] ? 2 : sand[i] ? 1 : 0; data[o + 15] = 0;
        }
        Alive = n; pieces.Multimesh.VisibleInstanceCount = n; if (n > 0 && under) RenderingServer.MultimeshSetBuffer(pieces.Multimesh.GetRid(), data);
    }
    void Monsters(Vector3 eye, float dt, bool under)
    {
        breath -= dt; bool puff = breath <= 0; if (puff) breath = r.Range(0.5f, 1.6f); if (!under) return;
        for (int i = 0; i < w.Monsters.Count && i < foot.Length; i++)
        {
            var m = w.Monsters[i]; if (!m.Alive || m.Depth < 0.5f * m.R) continue; float dx = m.X - eye.X, dz = m.Z - eye.Z; if (dx * dx + dz * dz > 120 * 120 + 400 * m.R * m.R) continue; float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), head = m.Y + 1.75f * m.R;
            if (puff && head < w.Sea.Height(m.X, m.Z, w.Time)) Bubbles(new Vector3(m.X + s * 0.9f * m.R, head, m.Z + c * 0.9f * m.R), m.R, 5 + r.Int(9));
            int f = (int)MathF.Floor(m.Stride * 2); if (f == foot[i]) continue; foot[i] = f; float g = w.Island.HeightAt(m.X, m.Z); if (m.Y < g + 0.3f * m.R) Silt(new Vector3(m.X, g, m.Z), m.R, 7);
        }
    }
}
