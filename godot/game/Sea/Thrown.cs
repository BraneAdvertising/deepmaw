using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Water torn up where something huge goes through the surface: streaks that fly their arcs and come apart, and veils of fine spray that hang behind them. Whoever calls it says where body and water meet (Tear); nothing starts anywhere else. One MultiMesh; nothing is allocated while it runs.</summary>
public partial class Thrown : MultiMeshInstance3D
{
    const int Max = 1500; readonly Vector3[] at = new Vector3[Max], go = new Vector3[Max]; readonly float[] life = new float[Max], full = new float[Max], size = new float[Max], veil = new float[Max]; readonly float[] data = new float[Max * 16]; int next, warm; float last = -1; Rng r = new(23); ShaderMaterial mat;
    /// <summary>The lamp of the hero: what flies near it takes its light at night.</summary>
    public Vector3? Lamp; public float Reach = 1, Day = 1;
    public override void _Ready()
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = Max }; data[0] = data[5] = data[10] = 1; data[7] = -390; RenderingServer.MultimeshSetBuffer(Multimesh.GetRid(), data); /* one out of sight while the game loads */ CastShadow = ShadowCastingSetting.Off; IgnoreOcclusionCulling = true; Room(Vector3.Zero);
        MaterialOverride = mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/thrown.gdshader"), RenderPriority = 3 };
    }
    Vector3 mid; void Room(Vector3 eye) { mid = eye; CustomAabb = new Aabb(eye.X - 6000, -500, eye.Z - 6000, 12000, 3000, 12000); }   // travels with the lens
    /// <summary>p: where body and water meet; away: from the body outwards, flat, length 1; carry: speed of the body; big: how thick the water is thrown there (metres); high: how high (metres); many: streaks a second.</summary>
    public void Tear(Vector3 p, Vector3 away, Vector3 carry, float big, float high, float many, float dt)
    {
        int n = (int)(many * dt + r.Next()); float up = MathF.Sqrt(2 * 9.81f * high); Vector3 beside = new(-away.Z, 0, away.X); for (int k = 0; k < n; k++)
        {
            bool mist = r.Chance(0.36f); float j = r.Next(), u = up * (0.3f + 0.7f * j * j) * (mist ? 0.75f : 1); Vector3 v = away * (up * r.Range(0.15f, 0.62f)) + beside * (up * r.Range(-0.22f, 0.22f)) + Vector3.Up * u + carry * r.Range(0.15f, 0.55f); float s = big * (mist ? r.Range(0.9f, 1.9f) : r.Range(0.16f, 0.5f));
            int i = next; next = (next + 1) % Max; at[i] = p + beside * (big * r.Range(-1.6f, 1.6f)) + away * (big * r.Range(-0.1f, 0.5f)) + Vector3.Down * 0.15f * big; go[i] = v; size[i] = s; veil[i] = mist ? 1 : 0; life[i] = full[i] = 2 * u / 9.81f * (mist ? r.Range(1.0f, 1.5f) : r.Range(0.8f, 1.1f)) + 0.15f;
        }
    }
    public void Follow(Vector3 eye, float time)
    {
        if (warm < 3) { warm++; last = time; return; } float dt = last < 0 ? 0 : Math.Clamp(time - last, 0, 0.1f); last = time; int n = 0; for (int i = 0; i < Max; i++)
        {
            if (life[i] <= 0) continue; life[i] -= dt; if (life[i] <= 0) continue; float drag = MathF.Exp(-dt * (veil[i] > 0 ? 0.55f : 0.10f)); go[i] = new Vector3(go[i].X * drag, (go[i].Y - (veil[i] > 0 ? 6.0f : 9.81f) * dt) * drag, go[i].Z * drag); at[i] += go[i] * dt; float age = 1 - life[i] / full[i]; if (at[i].Y < -0.8f * size[i]) { life[i] = 0; continue; }
            Vector3 see = (eye - at[i]).Normalized(), way = go[i]; float speed = way.Length() + 1e-3f; way /= speed; Vector3 side = way.Cross(see); float sl = side.Length(); if (sl < 0.05f) { side = Vector3.Up.Cross(see); sl = side.Length() + 1e-3f; } side /= sl; Vector3 upw = see.Cross(side).Normalized(); if (upw.Dot(go[i]) < 0) upw = -upw;
            float w = size[i] * (veil[i] > 0 ? 1 + 1.7f * age : 1.3f + 1.6f * age), l = veil[i] > 0 ? w * 1.35f : w * (1.25f + 1.35f * MathF.Max(0.2f, sl)); int o = n++ * 16; side *= w; upw *= l;
            data[o] = side.X; data[o + 1] = upw.X; data[o + 2] = see.X; data[o + 3] = at[i].X; data[o + 4] = side.Y; data[o + 5] = upw.Y; data[o + 6] = see.Y; data[o + 7] = at[i].Y; data[o + 8] = side.Z; data[o + 9] = upw.Z; data[o + 10] = see.Z; data[o + 11] = at[i].Z; data[o + 12] = age; data[o + 13] = i * 0.618f % 1; data[o + 14] = veil[i]; data[o + 15] = at[i].Y / MathF.Max(0.1f, size[i]);
        }
        Multimesh.VisibleInstanceCount = n; Visible = n > 0; if (n == 0) return; if (MathF.Abs(eye.X - mid.X) + MathF.Abs(eye.Z - mid.Z) > 1500) Room(eye); RenderingServer.MultimeshSetBuffer(Multimesh.GetRid(), data); mat.SetShaderParameter(Names.Of("lamp"), Lamp is { } q ? new Vector4(q.X, q.Y, q.Z, Reach) : new Vector4(0, 0, 0, 0)); mat.SetShaderParameter(Names.Of("day"), Day);
    }
}
