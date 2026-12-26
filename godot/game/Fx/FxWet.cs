using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// Out of the sea: water sheets off the back for two or three seconds, and the feet leave wet prints on street and grass while the hide is wet. How wet it is, and up to where, is the core's (Body/Mover.Swim.cs); how that looks is shaders/kaiju_wet.gdshaderinc.
/// It goes by where the drawn body stands against the drawn sea, so it holds for a leap out of the deep, for wading ashore and for the walk ashore before a match (KaijuView.Enter) alike.
/// </summary>
public partial class Fx
{
    /// <summary>Seconds in which the water runs off.</summary>
    const float Runs = 1.7f; struct Damp { public float Wet, Line, Run, Deep; public Vector3 Way, At; }
    readonly Dictionary<KaijuView, Damp> damp = new(); readonly List<KaijuView> dryUp = new(); const int Prints = 96; MultiMeshInstance3D wetPrints; readonly float[] printBuf = new float[Prints * 16], printLeft = new float[Prints]; int nextPrint, printWarm; public int WetPrints { get; private set; }
    /// <summary>For pictures: how wet somebody is, and how much still runs off.</summary>
    public (float Wet, float Run) WetOf(KaijuView v) => damp.TryGetValue(v, out var d) ? (d.Wet, d.Run) : (0, 0);
    /// <summary>For pictures: the water starts to run now.</summary>
    public void Drench(KaijuView v) { damp.TryGetValue(v, out var d); d.Run = 1; damp[v] = d; }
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
        d.Wet = mv.Wet; d.Line = mv.WetLine; deep = MathF.Min(deep, 2.4f); d.Deep = MathF.Max(d.Deep, deep); if (d.Deep - MathF.Max(deep, 0) > 0.35f) { d.Run = 1; d.Deep = MathF.Max(deep, 0); }   // it has come out by another third of its size: now it runs. At once, or it ran three times one after the other and still far inland
        { var now = new Vector3(x, mv.Root.Y, z); if (dt > 1e-4f) { var way = (now - d.At) / dt; if (way.Length() < 12 * r + 20) d.Way = d.Way.Lerp(way, MathF.Min(1, 12 * dt)); } d.At = now; }   // the way the body goes, up and down as well: the water keeps it
        float bare = d.Line - MathF.Max(deep, 0);
        if (d.Run > 0) { d.Run = MathF.Max(0, d.Run - dt / (Runs * MathF.Min(slow, 1.35f))); if (bare > 0.2f && eye.DistanceTo(new Vector3(x, mv.Root.Y, z)) < 60 * r + 60) Sheets(mv, d, r, dt); }
        damp[v] = d; v.Run(d.Run, dt);
    }
    /// <summary>What the skin cannot hold: drops and a few thin sheets, that part from the undersides of the body as it stands in this moment, keep its way and fall as fast as everything falls at that size. The water that runs down the skin itself is kaiju_wet.gdshaderinc.
    /// Before, cards were strewn round the hip and fell with 9.8 m/s2: over a giant they hung in the air for seconds, a row of white rags, while he walked on.</summary>
    int fell; float fellTold;
    void Sheets(Core.Body.Mover mv, in Damp d, float r, float dt)
    {
        float g = Num.Lerp(9.8f, 0.85f * Growth.Gravity(r), Num.Smooth(3, 15, r)), k = d.Run * d.Run; int n = (int)((80 + 1000 * k) * Amount * dt + U());
        if (Main.Shooting && (fellTold += dt) > 1) { GD.Print($"WET R {r:F0}: {fell} drops in the last second of running water, run {d.Run:F2}"); fell = 0; fellTold = 0; }
        for (int i = 0; i < n; i++)
        {
            System.Numerics.Vector3 p = default, o = default; bool found = false; for (int t = 0; t < 6 && !found; t++) { if (!mv.Skin((int)(U() * 65535), out p, out o)) return; found = i % 3 == 0 ? o.Y < -0.1f : MathF.Abs(o.Y) < 0.45f; } if (!found) continue;   // from below, and off the flanks, the arms and the edge of the tail
            float floor = MathF.Max(Ground(p.X, p.Z), 0), h = p.Y - floor; if (h < 0.08f * r || p.Y > floor + (d.Line + 0.3f) * r) continue; float fall = MathF.Sqrt(2 * h / g); var at = new Vector3(p.X, p.Y, p.Z) + new Vector3(o.X, o.Y, o.Z) * 0.01f * r; var v = d.Way * 0.92f + new Vector3(o.X, 0, o.Z) * 0.45f * r + new Vector3(N(), 0, N()) * 0.06f * r;
            float grain = U(); LipSpray.Now?.Fall(at, v, (0.018f + 0.085f * grain * grain) * r /* many small, few large: all of one size they hung there like dashes */, MathF.Min(fall * 1.05f, 1.6f), g);
            fell++; if (i % 4 == 1 && k > 0.08f) Puffs.Add(new Puff { X = at.X, Y = at.Y - 0.03f * r, Z = at.Z, Vx = v.X, Vy = v.Y - 0.25f * r, Vz = v.Z, Life = MathF.Min(fall, R(0.30f, 0.55f)), S0 = R(0.022f, 0.045f) * r, S1 = R(0.035f, 0.075f) * r, Tall = R(2.6f, 4.6f), Turn = MathF.PI + N() * 0.08f, R = 0.78f, G = 0.85f, B = 0.89f, A = R(0.28f, 0.5f) * MathF.Min(1, 1.6f * d.Run), Lift = -g, Drag = 0.05f, FadeIn = 0.12f, FadeOut = 0.6f, Pic = Pic.Wisp, Start = U() * 32, Rate = 9, Soft = 0.05f * r });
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
