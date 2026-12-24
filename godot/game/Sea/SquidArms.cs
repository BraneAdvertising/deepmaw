using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The eight arms and two tentacles of a great squid that fights at the surface: they rise out of the sea before its head, sway along their whole length, lay themselves round whoever it goes for and hold on while it passes. Picture only: when and whom, the rules say (core/Combat/Hunters).
/// One mesh with all its suckers, drawn ten times; its curve is worked out here as fourteen points for each arm and bent in shaders/sea_life/arm.gdshader. Nothing is allocated while it runs, but for the two lists handed to the shader.</summary>
public partial class SquidArms : Node3D
{
    const int Arms = 10, P = 14, Rings = 60, Sides = 14; public const float Thick = 0.047f; readonly Vector3[] p = new Vector3[Arms * P], face = new Vector3[Arms * P]; readonly Vector4[] sendP = new Vector4[Arms * P], sendF = new Vector4[Arms * P]; ShaderMaterial mat; MultiMeshInstance3D body; int warm; float up, grab, last = -1, beat;
    /// <summary>Where an arm goes through the surface: place, how thick it is there. For foam and spray.</summary>
    public readonly (Vector3 At, float R)[] Through = new (Vector3, float)[Arms]; public int Holes { get; private set; } public float Up => up; public float Grab => grab; public Vector3 Origin => body.Position;
    static float Girth(float t) => 0.05f + 0.95f * MathF.Pow(1 - t, 0.8f);
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea_life/arm.gdshader") }; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Form(), InstanceCount = Arms }; for (int i = 0; i < Arms; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color(i, i < 8 ? 0 : 1, i * 0.618f % 1, 0)); }
        AddChild(body = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, Position = new Vector3(0, -390, 0) }); body.CustomAabb = new Aabb(-9000, -9000, -9000, 18000, 18000, 18000); for (int i = 0; i < p.Length; i++) { p[i] = new Vector3(i / P, 0, i % P); face[i] = Vector3.Up; } Send(0.1f);   // drawn once out of sight while the game loads
    }
    /// <summary>x, y, z in radii of the arm at its place: to the side, to the face with the suckers, along it. UV.x: how far along the arm; UV.y 1: sucker.</summary>
    static ArrayMesh Form()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); for (int i = 0; i < Rings; i++) for (int k = 0; k <= Sides; k++) { float a = k * Num.Tau / Sides; float s = MathF.Sin(a), c = MathF.Cos(a), flat = c > 0 ? 0.78f : 1; v.Add(new Vector3(s, c * flat, 0)); n.Add(new Vector3(s, c / flat, 0).Normalized()); uv.Add(new Vector2(i / (Rings - 1f), 0)); }
        int row = Sides + 1; for (int i = 0; i + 1 < Rings; i++) for (int k = 0; k < Sides; k++) { int q = i * row + k; ix.Add(q); ix.Add(q + 1); ix.Add(q + row); ix.Add(q + 1); ix.Add(q + row + 1); ix.Add(q + row); }
        float[] rad = { 0.30f, 0.36f, 0.30f, 0.17f }, high = { 0f, 0.20f, 0.27f, 0.06f }; const int S = 7; int count = 0; for (float t = 0.07f; t < 0.985f && count < 150; t += 0.70f * Thick * Girth(t) + 0.0018f, count++)
        {
            float x = (count & 1) == 0 ? 0.40f : -0.40f; int o = v.Count; for (int r = 0; r < 4; r++) for (int k = 0; k <= S; k++) { float a = k * Num.Tau / S; v.Add(new Vector3(x + rad[r] * MathF.Sin(a), 0.64f + high[r], rad[r] * MathF.Cos(a))); float lean = r == 0 ? 0.9f : r == 1 ? 0.8f : r == 2 ? -0.2f : -0.8f; n.Add(new Vector3(lean * MathF.Sin(a), r == 2 ? 1 : 0.5f, lean * MathF.Cos(a)).Normalized()); uv.Add(new Vector2(t, 1 + r * 0.1f)); }
            for (int r = 0; r < 3; r++) for (int k = 0; k < S; k++) { int q = o + r * (S + 1) + k; ix.Add(q); ix.Add(q + 1); ix.Add(q + S + 1); ix.Add(q + 1); ix.Add(q + S + 2); ix.Add(q + S + 1); }
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
    /// <summary>Nobody fights: they sink.</summary>
    public void Rest(float time) { if (warm < 3) { warm++; return; } float dt = last < 0 ? 0 : Math.Clamp(time - last, 0, 0.1f); last = time; up = MathF.Max(0, up - dt); grab = 0; if (up <= 0) { body.Visible = false; Holes = 0; } }
    /// <summary>h: the squid, c: its middle as drawn, m: whom it goes for (mx, my, mz: as drawn), level: height of the sea there.</summary>
    public void Pose(Core.Combat.Hunter h, Vector3 c, Monster m, float time, float level)
    {
        warm = 3; bool missed = last < 0 || time - last > 0.4f || time < last; /* it was not looked at: no time to rise now */ float dt = last < 0 ? 0 : Math.Clamp(time - last, 0, 0.1f); last = time; beat += dt; float L = h.Length, R = m.R, s = MathF.Sin(h.Yaw), co = MathF.Cos(h.Yaw); Vector3 F = new(s, 0, co), S = new(co, 0, -s), root = new Vector3(c.X, level, c.Z) - F * 0.13f * L, H = new(m.X, m.Y + 1.45f * R, m.Z); float hs = MathF.Sin(m.Yaw), hc = MathF.Cos(m.Yaw); Vector3 Hf = new(hs, 0, hc), Hs = new(hc, 0, -hs);
        bool shallow = h.Y > -0.16f * L, high = shallow && (h.Mood is Core.Combat.Chase.Tell or Core.Combat.Chase.Rush || h.Mood == Core.Combat.Chase.Turn && h.T < 3); float gap = new Vector2(H.X - root.X, H.Z - root.Z).Length(); bool hold = shallow && m.Alive && !m.Hidden && h.Mood is Core.Combat.Chase.Rush or Core.Combat.Chase.Turn && gap < (grab > 0.3f ? 0.66f : 0.52f) * L + R; if (!m.Alive || !shallow) hold = false; high |= hold;   // once it has hold it lets go late
        up += ((high ? 1 : 0) - up) * (1 - MathF.Exp(-(high ? 2.4f : 1.0f) * dt)); grab += ((hold ? 1 : 0) - grab) * (1 - MathF.Exp(-(hold ? 2.6f : 1.3f) * dt)); if (missed) { up = high ? 1 : 0; grab = hold ? 1 : 0; } body.Visible = up > 0.02f; if (!body.Visible) { Holes = 0; return; }
        body.Position = root; float slow = 5.5f / MathF.Sqrt(MathF.Max(1, L)); /* long limbs swing slowly */ Holes = 0;
        for (int a = 0; a < Arms; a++)
        {
            bool long_ = a > 7; float turn = long_ ? (a == 8 ? -0.5f : 0.5f) : a * Num.Tau / 8 + 0.35f, dice = a * 0.618f % 1, len = (long_ ? 0.50f : 0.25f + 0.09f * dice) * L, seg = len / (P - 1), g = Num.Smooth(0.08f * dice, 0.55f + 0.4f * dice, grab), T = beat * slow;
            Vector3 at = S * (MathF.Sin(turn) * (long_ ? 0.045f : 0.085f) * L) + F * ((MathF.Cos(turn) * 0.055f + (long_ ? 0.03f : 0)) * L) + Vector3.Down * ((1 - up) * 0.85f * len + 0.02f * L); float side = MathF.Sin(turn), e0 = 1.25f + 0.22f * MathF.Sin(T + 2 * a), curl = (long_ ? 1.5f : 2.3f) + 0.7f * MathF.Sin(0.7f * T + a * 1.9f);
            /* where it would lie round the body: over the back on one side, round it, a turn and a half at most */
            float along = long_ ? (a == 8 ? 0.55f : -0.45f) * R : (-1.0f + 1.8f * (a * 3 % 8) / 7f) * R, way = (a & 1) == 0 ? 1 : -1, big = (0.72f + 0.08f * dice) * R + 0.5f * Thick * len, near = MathF.Sign((root - H).Dot(Hs)); if (near == 0) near = 1; float th0 = near * 1.0f; Vector3 On(float th, float r) => H - root + Hf * along + Hs * (MathF.Sin(th) * r) + Vector3.Up * (MathF.Cos(th) * 0.98f * r); Vector3 first = On(th0, big), lift = (at + first) * 0.5f + Vector3.Up * (0.10f * len + 0.7f * R); float reach = (lift - at).Length() * 0.5f + (first - lift).Length() * 0.5f + (first - at).Length() * 0.5f, went = MathF.Min(reach, 0.9f * len);
            Vector3 q = at; for (int k = 0; k < P; k++)
            {
                float t = k / (P - 1f), el = e0 - curl * t * t - 0.25f * t + 0.45f * t * MathF.Sin(1.3f * T - 4.2f * t + a * 1.7f), az = 0.75f * side * (1 - 0.6f * t) + 0.55f * t * MathF.Sin(T - 3.4f * t + a * 2.3f), ce = MathF.Cos(el); if (k > 0) q += (F * (MathF.Cos(az) * ce) + S * (MathF.Sin(az) * ce) + Vector3.Up * MathF.Sin(el)) * seg;
                Vector3 want = q, look = (F * MathF.Sin(el) - Vector3.Up * ce).Normalized(); /* the suckers look to where it curls */ if (g > 0.001f)
                {
                    float run = t * len; Vector3 w, inward; if (run < went) { float u = run / reach; Vector3 x = at.Lerp(lift, u), y = lift.Lerp(first, u); w = x.Lerp(y, u); inward = (H - root - w).Normalized(); }
                    else { float th = th0 - way * near * MathF.Min((run - went) / big, 8.5f); float spiral = (run - went) / len * 1.1f * Thick * len; Vector3 axis = H - root + Hf * (along + way * spiral * 1.6f); w = On(th, big + 0.25f * spiral) + Hf * (way * spiral * 1.6f); inward = (axis - w).Normalized(); }
                    want = q.Lerp(w, g); look = look.Lerp(inward, g).Normalized();
                }
                int i = a * P + k; if (k > 0) { Vector3 d = want - p[i - 1]; float l = d.Length() + 1e-3f; want = p[i - 1] + d * (MathF.Min(l, seg * (1 + 0.35f * g)) / l); } p[i] = want; face[i] = look;
                if (k > 0 && (p[i - 1].Y < 0) != (want.Y < 0) && Holes < Arms && t < 0.8f) { float u = p[i - 1].Y / (p[i - 1].Y - want.Y + 1e-4f); Through[Holes++] = (root + p[i - 1].Lerp(want, u), Thick * len * (long_ ? 0.4f : Girth(t))); }
            }
            sendF[a * P].W = 0; sendP[a * P].W = 0;
        }
        Send(L);
    }
    void Send(float L)
    {
        for (int i = 0; i < p.Length; i++) { int a = i / P; float len = a > 7 ? 0.30f * L : (0.25f + 0.09f * (a * 0.618f % 1)) * L; sendP[i] = new Vector4(p[i].X, p[i].Y, p[i].Z, Thick * len); sendF[i] = new Vector4(face[i].X, face[i].Y, face[i].Z, 0); }
        mat.SetShaderParameter(Names.Of("at"), sendP); mat.SetShaderParameter(Names.Of("face"), sendF); mat.SetShaderParameter(Names.Of("level"), -0f);
    }
}
