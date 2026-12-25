using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Spray of the breakers: drops torn off the lip while it falls, a burst of white where it lands. It looks along the beach near the lens for waves that plunge now (Core.Sea.WaveAt), so it starts where the drawn wave breaks.
/// One MultiMesh of drops, moved here; nothing is allocated while it runs.</summary>
public partial class LipSpray : MultiMeshInstance3D
{
    const int Max = 5200; const float Reach = 70; readonly Island isle; readonly Core.Sea sea; readonly Vector3[] at = new Vector3[Max], go = new Vector3[Max]; readonly float[] life = new float[Max], full = new float[Max], size = new float[Max]; readonly bool[] mist = new bool[Max]; readonly float[] pull = new float[Max]; readonly float[] data = new float[Max * 16];
    int next; float last = -1; Rng r = new(5);
    public int Alive { get; private set; }
    public LipSpray() { }
    public LipSpray(Island i, Core.Sea s) { isle = i; sea = s; }
    public override void _Ready()
    {
        Now = this;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = Max }; CastShadow = ShadowCastingSetting.Off; CustomAabb = new Aabb(-55000, -50, -55000, 110000, 1000, 110000);
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/spray.gdshader"), RenderPriority = 5 };
    }
    void Drop(Vector3 p, Vector3 v, float s, float t, bool hang = false) { int i = next; next = (next + 1) % Max; at[i] = p; go[i] = v; size[i] = s; life[i] = full[i] = t; mist[i] = hang; pull[i] = hang ? 0.55f : 9.81f; }
    /// <summary>The spray of the world that is drawn now.</summary>
    public static LipSpray Now; public override void _ExitTree() { if (Now == this) Now = null; }
    /// <summary>Water that falls off a body (Fx/FxWet.cs): g is what pulls at it, for a giant more than at a drop of the surf.</summary>
    public void Fall(Vector3 p, Vector3 v, float s, float t, float g) { int i = next; Drop(p, v, s, t); pull[i] = g == 9.81f ? 9.8f : g; }
    /// <summary>Once a frame, with the time the sea is drawn for.</summary>
    public void Follow(Vector3 eye, float time)
    {
        float dt = last < 0 ? 0 : Math.Clamp(time - last, 0, 0.1f); last = time; float off = -isle.Inland(eye.X, eye.Z); coast = -1; if (isle.Beyond != null && MathF.Max(MathF.Abs(eye.X), MathF.Abs(eye.Z)) > isle.Half) { coast = isle.Beyond.Coasts.Nearest(eye.X, eye.Z); if (coast >= 0) isle.Beyond.Coasts.At(eye.X, eye.Z, out off, out _); } if (dt > 0 && eye.Y < 60 && off is > -90 and < 140) Birth(eye, time, dt);
        int n = 0; for (int i = 0; i < Max; i++)
        {
            if (life[i] <= 0) continue; life[i] -= dt; if (life[i] <= 0) continue;
            float slow = MathF.Exp(-dt * (mist[i] ? 1.7f : pull[i] != 9.81f ? 0.15f : 0.9f)); go[i] = new Vector3(go[i].X * slow, (go[i].Y - pull[i] * dt) * slow, go[i].Z * slow); at[i] += go[i] * dt; if (at[i].Y < -0.6f) { life[i] = 0; continue; }
            float age = 1 - life[i] / full[i], w = size[i] * (1 + (mist[i] ? 2.2f : 1.6f) * age); int o = n++ * 16;   // three rows of the transform, then the custom data: age, shape, stretch
            data[o] = w; data[o + 1] = 0; data[o + 2] = 0; data[o + 3] = at[i].X; data[o + 4] = 0; data[o + 5] = w; data[o + 6] = 0; data[o + 7] = at[i].Y; data[o + 8] = 0; data[o + 9] = 0; data[o + 10] = w; data[o + 11] = at[i].Z; data[o + 12] = age; data[o + 13] = i * 0.6180f % 1 + (mist[i] ? 1 : pull[i] != 9.81f ? 2 : 0); data[o + 14] = go[i].Y; data[o + 15] = size[i];
        }
        Alive = n; Multimesh.VisibleInstanceCount = n; Visible = n > 0; if (n > 0) RenderingServer.MultimeshSetBuffer(Multimesh.GetRid(), data);
    }
    /// <summary>For pictures: plays the spray in small steps up to this time, the first time from two seconds before.</summary>
    public void Run(Vector3 eye, float time) { if (last < 0) Follow(eye, time - 2); while (last < time - 1e-3f) Follow(eye, MathF.Min(time, last + 1 / 30f)); }
    readonly float[] wet = new float[64];
    /// <summary>Water that runs and falls off whoever came out of it. Call before Follow.</summary>
    public void Shed(System.Collections.Generic.List<Monster> all, Vector3 eye, float dt)
    {
        foreach (var real in all)
        {
            var m = KaijuView.Seen(real); int i = m.Id & 63; if (!m.Alive) { wet[i] = 0; continue; } bool lies = !m.Air && (m.Sunk > 0.25f * m.R || m.Depth > 0.4f * m.R); if (lies) { wet[i] = 1; continue; } if (wet[i] <= 0) continue; wet[i] -= dt / (1.6f + 0.5f * MathF.Sqrt(m.R)); if ((eye - new Vector3(m.X, m.Y, m.Z)).Length() > 60 + 25 * m.R) continue;
            /* a small one drips all over; from a giant it runs off in strings along both flanks and behind him, for a few seconds, and never as a curtain */
            float big = Num.Smooth(4, 40, m.R), s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), n = Num.Lerp(14 /* a few drops; the sheets are Fx/FxWet.cs */, 300, big) * wet[i] * wet[i] * dt + r.Next(); wet[i] -= big * 0.12f * dt; n *= 1 - Num.Smooth(3, 10, m.R); /* from a big one these cards hung in the air like rags: his water is Fx/FxWet.cs */ for (int k = 0; k < (int)n; k++)
            {   // from the back, the flanks and the jaws, in strings
                float along = r.Range(-1.9f, 1.5f) * m.R, u = r.Range(-1, 1f), side = Num.Lerp(0.55f * u, 0.62f * MathF.Sign(u) * (0.72f + 0.28f * MathF.Abs(u)), big) * m.R, up = r.Range(0.35f, 1.0f) * (along > 0 ? 2.1f : 1.5f) * m.R; Drop(new Vector3(m.X + s * along + c * side, m.Y + up, m.Z + c * along - s * side), new Vector3(m.Vx * 0.8f + r.Range(-0.5f, 0.5f), m.Vy * 0.75f - r.Range(0, 1.2f), m.Vz * 0.8f + r.Range(-0.5f, 0.5f)), r.Range(0.10f, 0.24f) * Num.Lerp(1, 0.34f, big) * m.R, r.Range(0.5f, 1.0f) * MathF.Sqrt(MathF.Max(0.5f, m.R)));
            }
        }
    }
    int coast = -1;   // the island beyond the first one whose surf is near, -1: the first one
    void Birth(Vector3 eye, float time, float dt)
    {
        var far = coast >= 0 ? isle.Beyond.Coasts : null; float mx = far == null ? 0 : far.Of(coast).X, mz = far == null ? 0 : far.Of(coast).Z, ex = eye.X - mx, ez = eye.Z - mz, th0 = MathF.Atan2(ez, ex), rad = MathF.Max(1, MathF.Sqrt(ex * ex + ez * ez)), span = Reach / rad; int tries = (int)(dt * 10500 * (1 + sea.Gale) + r.Next());
        for (int k = 0; k < tries; k++)
        {   // a place along the beach, more of them near the lens, and on it one of the crests that are coming in
            float u = r.Range(-1, 1), th = th0 + u * MathF.Abs(u) * span, c = MathF.Cos(th), z = MathF.Sin(th), rim = far == null ? isle.CoastAt(th) : far.Radius(coast, th), s = 15, x = 0, zz = 0; int j = 0, pick = r.Int(3); float e = r.Range(-0.055f, 0.03f);
            for (int it = 0; it < 3; it++) { x = mx + c * (rim + s); zz = mz + z * (rim + s); float bend = sea.Phase(0, x, zz, 0) - Core.Sea.Travel(0) / Core.Sea.Period; if (it == 0) j = (int)MathF.Ceiling((time + Core.Sea.Travel(0)) / Core.Sea.Period + bend) + pick; s = Core.Sea.Offshore((j + e - bend) * Core.Sea.Period - time); if (s > 60) break; }
            if (s is < 2.5f or > 58) continue; x = mx + c * (rim + s); zz = mz + z * (rim + s); float at = Core.Sea.Along(x, zz); if (far != null) far.At(x, zz, out _, out at); var w = sea.WaveAt(s, e, j, at); if (w.Height < 0.25f) continue; float speed = MathF.Sqrt(9.81f * (0.3f + 0.045f * s)), y = sea.Height(x, zz, time);
            float lip = w.Plunge * Num.Smooth(0.86f, 1.02f, w.Load) * (1 - Num.Smooth(1.25f, 1.45f, w.Load));
            if (e > -0.03f && e < 0.03f && r.Chance(lip)) Drop(new Vector3(x - c * 0.5f * w.Height, y - 0.05f, zz - z * 0.5f * w.Height), new Vector3(-c * speed * r.Range(0.5f, 1.1f) + r.Range(-0.4f, 0.4f), r.Range(0.4f, 2.2f) * MathF.Sqrt(w.Height), -z * speed * r.Range(0.5f, 1.1f) + r.Range(-0.4f, 0.4f)), r.Range(0.12f, 0.32f) * (0.6f + w.Height), r.Range(0.4f, 0.9f));   // torn off the lip; the wind holds some of it back
            else if (e < -0.012f && r.Chance(w.Broken * 0.75f))
            {   // the foot of the falling water: up and forward, with a veil that hangs
                float hit = MathF.Sqrt(9.81f * w.Height); bool veil = r.Chance(0.10f); float beside = r.Range(-1f, 1f) * (veil ? 1.6f : 0.9f), fore = r.Range(-0.5f, 1.1f); Drop(new Vector3(x - c * fore - z * beside, y + r.Range(-0.05f, 0.25f) * w.Height, zz - z * fore + c * beside), new Vector3(-c * speed * r.Range(0.4f, 1.0f) + r.Range(-0.7f, 0.7f), hit * (veil ? r.Range(0.3f, 0.7f) : 0.2f + 0.95f * MathF.Pow(r.Next(), 1.8f)), -z * speed * r.Range(0.4f, 1.0f) + r.Range(-0.7f, 0.7f)), (veil ? r.Range(0.8f, 1.7f) : r.Range(0.14f, 0.40f)) * MathF.Sqrt(w.Height), veil ? r.Range(1.4f, 3.0f) : r.Range(0.3f, 0.8f), veil);
            }
        }
    }
}
