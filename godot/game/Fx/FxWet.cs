using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// Out of the sea: water sheets off the back for two or three seconds, the hide stays dark and shining and dries in patches, and the feet leave wet prints on street and grass.
/// It goes by where the drawn body stands against the drawn sea, so it holds for a leap out of the deep, for wading ashore and for the walk ashore before a match (KaijuView.Enter) alike.
/// </summary>
public partial class Fx
{
    /// <summary>Seconds in which the water runs off, and in which the hide dries (for R 1; a giant holds it longer).</summary>
    const float Runs = 2.6f, Dries = 38; struct Damp { public float Wet, Line, Run, Next, Deep; }
    readonly Dictionary<KaijuView, Damp> damp = new(); readonly List<KaijuView> dryUp = new(); const int Prints = 96; MultiMeshInstance3D wetPrints; readonly float[] printBuf = new float[Prints * 16], printLeft = new float[Prints]; int nextPrint, printWarm; public int WetPrints { get; private set; }
    /// <summary>For pictures: how wet somebody is, and how much still runs off.</summary>
    public (float Wet, float Run) WetOf(KaijuView v) => damp.TryGetValue(v, out var d) ? (d.Wet, d.Run) : (0, 0);
    /// <summary>For pictures: as if it had just come out of the sea.</summary>
    public void Drench(KaijuView v) => damp[v] = new Damp { Wet = 1, Line = 2.6f, Run = 1 };
    void MakePrints()
    {
        AddChild(wetPrints = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2) }, InstanceCount = Prints, VisibleInstanceCount = 1 }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/wetprint.gdshader"), RenderPriority = -4 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-50000, -400, -50000, 100000, 800, 100000) }); wetPrints.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));   // drawn once while the game loads
    }
    void Wet(Vector3 eye, float dt)
    {
        if (w0 == null) return; foreach (var v in KaijuView.Live) if (v.Visible && v.Mover is { } mv && v.GetParent() != null) Soak(v, mv, eye, dt);
        if (damp.Count > KaijuView.Live.Count) { dryUp.Clear(); foreach (var v in damp.Keys) if (!GodotObject.IsInstanceValid(v) || !v.IsInsideTree()) dryUp.Add(v); foreach (var v in dryUp) damp.Remove(v); }
        if (wetPrints == null) return; if (printWarm < 3) { if (++printWarm == 3) wetPrints.Multimesh.VisibleInstanceCount = 0; return; }
        int top = 0, n = 0; for (int i = 0; i < Prints; i++) { if (printLeft[i] <= 0) continue; printLeft[i] -= dt / 26; printBuf[i * 16 + 12] = MathF.Max(0, printLeft[i]); top = i + 1; n++; } WetPrints = n; wetPrints.Multimesh.VisibleInstanceCount = top; if (top > 0) RenderingServer.MultimeshSetBuffer(wetPrints.Multimesh.GetRid(), printBuf);
    }
    void Soak(KaijuView v, Core.Body.Mover mv, Vector3 eye, float dt)
    {
        damp.TryGetValue(v, out var d); float r = MathF.Max(0.05f, mv.Scale), x = mv.Root.X, z = mv.Root.Z, deep = w0.Island.HeightAt(x, z) > 0.5f * r + 1 ? -1 : (w0.Sea.Height(x, z, w0.Time) - mv.Root.Y) / r, slow = MathF.Pow(MathF.Max(0.5f, r), 0.25f);
        if (deep > 0.2f && deep + 0.1f >= d.Line * d.Wet) { d.Wet = 1; d.Line = MathF.Min(3.2f, deep + 0.12f); }
        else { if (d.Deep > 0.35f && d.Line - deep > 0.35f && d.Run <= 0 && d.Wet > 0.97f) d.Run = 1; if (deep < d.Line - 0.3f) d.Wet = MathF.Max(0, d.Wet - dt / (Dries * slow)); }
        if (deep > 0.35f) d.Deep = deep; else d.Deep = MathF.Max(0, d.Deep - dt * 0.4f); float bare = d.Line - MathF.Max(deep, 0);
        if (d.Run > 0) { d.Run = MathF.Max(0, d.Run - dt / (Runs * MathF.Min(slow, 1.35f))); if (bare > 0.2f && (d.Next -= dt) <= 0 && eye.DistanceTo(new Vector3(x, mv.Root.Y, z)) < 60 * r + 60) { d.Next = 1 / 30f; Sheets(mv, d, r); } }
        damp[v] = d; v.Soak(d.Wet, d.Line, d.Run, dt);
    }
    /// <summary>Curtains that tear off the back, the flanks and the jaw, and fall with the weight of water however big the body is.</summary>
    void Sheets(Core.Body.Mover mv, in Damp d, float r)
    {
        /* a giant's water falls for ten seconds: it must not hide him that long, so it tears off his flanks only and turns to mist on the way */ float giant = Num.Smooth(12, 60, r), q = MathF.Sqrt(r), s = MathF.Sin(mv.Yaw), c = MathF.Cos(mv.Yaw); for (int i = Many(8 * d.Run * (1 - 0.55f * giant) + 0.5f); i > 0; i--)
        {
            float along = R(-1.5f, 1.1f), side = R(-0.55f, 0.55f); if (giant > 0) side = Num.Lerp(side, MathF.Sign(side) * R(0.45f, 0.7f), giant); var hip = mv.PlaceOf(Core.Combat.Part.Trunk); var at = new Vector3(hip.X + (s * along + c * side) * r, hip.Y + R(-0.15f, 0.45f) * r * (1 - 0.35f * MathF.Abs(along)), hip.Z + (c * along - s * side) * r); float g = MathF.Max(Ground(at.X, at.Z), 0); if (at.Y < g + 0.1f * r) continue;
            float fall = MathF.Sqrt(2 * MathF.Max(0.1f, at.Y - g) / 9.8f); var v = new Vector3(c * side, 0, -s * side) * 1.6f * q + new Vector3(N(), 0, N()) * 0.3f * q;
            Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Vx = v.X, Vy = -0.4f * q, Vz = v.Z, Life = MathF.Min(fall, 1.9f) * R(0.8f, 1.05f), S0 = R(0.05f, 0.10f) * r, S1 = R(0.09f, 0.20f) * r, Tall = R(1.6f, 2.8f), Turn = MathF.PI + N() * 0.2f, R = 0.82f, G = 0.88f, B = 0.91f, A = R(0.25f, 0.5f) * MathF.Min(1, 1.6f * d.Run), Lift = -9.8f, Drag = 0.15f, FadeIn = 0.05f, FadeOut = 0.45f, Pic = Pic.Wisp, Start = U() * 32, Rate = 9, Soft = 0.1f * r });
            if (i % 2 == 0) Sparks.Add(at, v * 1.4f, fall * 1.1f, R(0.010f, 0.022f) * q, new Color(0.8f, 0.92f, 0.97f), 1.4f, 9.8f, 0.1f, g + 0.02f, 0.05f, R(5, 12));
            if (i % 4 == 0 && fall < 1.9f) Smoke(new Vector3(at.X, g + 0.05f * r, at.Z), v * 0.6f, 0.06f * r, R(0.16f, 0.28f) * r, R(0.5f, 0.9f), White * 0.95f, 0.35f, 0.2f, 0, Pic.Wisp, fall, 1.5f);   // where it lands
        }
    }
    /// <summary>A foot came down: while the body is wet it leaves a print that shines. Sand by the water has its own prints (Sea/PrintsView.cs).</summary>
    void Trod(in SimEvent e, World w)
    {
        if (wetPrints == null || e.Actor < 0 || e.Actor >= w.Monsters.Count) return; var m = w.Monsters[e.Actor]; float wet = 0; foreach (var v in KaijuView.Live) if (v.Of == m && damp.TryGetValue(v, out var d)) wet = MathF.Max(wet, d.Wet); if (wet < 0.35f) return; float y = w.Island.HeightAt(e.X, e.Z); if (w.Island.Inland(e.X, e.Z) < 30 || MathF.Abs(m.Y - y) > 0.4f * m.R + 0.3f) return;
        int i = nextPrint; nextPrint = (i + 1) % Prints; float s = 0.46f * m.R, q = MathF.Max(0.3f, s); var up = new Vector3(w.Island.HeightAt(e.X - q, e.Z) - w.Island.HeightAt(e.X + q, e.Z), 2 * q, w.Island.HeightAt(e.X, e.Z - q) - w.Island.HeightAt(e.X, e.Z + q)).Normalized(); var ahead = new Vector3(MathF.Sin(m.Yaw), 0, MathF.Cos(m.Yaw)); ahead = (ahead - up * ahead.Dot(up)).Normalized(); var side = up.Cross(ahead); var o = new Vector3(e.X, y, e.Z) + up * (0.03f + 0.02f * s); int k = i * 16;
        printBuf[k] = side.X * s; printBuf[k + 1] = up.X; printBuf[k + 2] = ahead.X * s; printBuf[k + 3] = o.X; printBuf[k + 4] = side.Y * s; printBuf[k + 5] = up.Y; printBuf[k + 6] = ahead.Y * s; printBuf[k + 7] = o.Y; printBuf[k + 8] = side.Z * s; printBuf[k + 9] = up.Z; printBuf[k + 10] = ahead.Z * s; printBuf[k + 11] = o.Z; printBuf[k + 12] = 1; printBuf[k + 13] = i * 0.618f % 1; printLeft[i] = Num.Clamp01((wet - 0.25f) * 1.6f);
    }
}
