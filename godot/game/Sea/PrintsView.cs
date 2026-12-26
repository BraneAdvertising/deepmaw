using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Footprints on the beaches and in snow, one draw call. The next wash that runs over one takes it away; above the wash the wind does, in two minutes.</summary>
public partial class PrintsView : Node3D
{
    const int Most = 180; readonly World w; MultiMeshInstance3D node; readonly float[] data = new float[Most * 16], left = new float[Most], fade = new float[Most]; readonly Vector3[] at = new Vector3[Most]; int next, warm; bool dirty;
    public int Alive { get; private set; }
    public PrintsView() { }
    public PrintsView(World world) { w = world; }
    public override void _Ready()
    {
        AddChild(node = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2) }, InstanceCount = Most, VisibleInstanceCount = 1 }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/print.gdshader"), RenderPriority = -5 /* under the sea, which is see-through too */ }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-50000, -400, -50000, 100000, 800, 100000) }); node.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));
    }
    /// <summary>Metres off the nearest waterline, negative on land.</summary>
    float Off(float x, float z) => w.Island.Beyond != null && MathF.Max(MathF.Abs(x), MathF.Abs(z)) > w.Island.Half ? w.Island.Beyond.Coasts.At(x, z, out float off, out _) ? off : 1e5f : -w.Island.Inland(x, z);
    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
        {
            if (e.Kind != EventKind.Step || e.Actor < 0 || e.Actor >= w.Monsters.Count) continue; var m = w.Monsters[e.Actor]; float off = Off(e.X, e.Z), y = w.Island.HeightAt(e.X, e.Z); bool snow = off < -3 && Skyfall.At(w.Setup.Weather, w.Setup.Seed, w.Time).White > 0.25f; if (off > 1.5f || off < -30 && !snow || y < -0.12f || MathF.Abs(m.Y - y) > 0.4f * m.R + 0.3f) continue;
            int i = next; next = (next + 1) % Most; float s = 0.42f * m.R, q = MathF.Max(0.3f, s); var up = new Vector3(w.Island.HeightAt(e.X - q, e.Z) - w.Island.HeightAt(e.X + q, e.Z), 2 * q, w.Island.HeightAt(e.X, e.Z - q) - w.Island.HeightAt(e.X, e.Z + q)).Normalized(); var ahead = new Vector3(MathF.Sin(m.Yaw), 0, MathF.Cos(m.Yaw)); ahead = (ahead - up * ahead.Dot(up)).Normalized(); var side = up.Cross(ahead); at[i] = new Vector3(e.X, y, e.Z); var o = at[i] + up * (0.012f + 0.03f * s);
            int k = i * 16; data[k] = side.X * s; data[k + 1] = up.X; data[k + 2] = ahead.X * s; data[k + 3] = o.X; data[k + 4] = side.Y * s; data[k + 5] = up.Y; data[k + 6] = ahead.Y * s; data[k + 7] = o.Y; data[k + 8] = side.Z * s; data[k + 9] = up.Z; data[k + 10] = ahead.Z * s; data[k + 11] = o.Z; data[k + 12] = 1; data[k + 13] = i * 0.618f % 1; data[k + 14] = snow ? 2 + (w.Town != null && w.Town.At(Town.ColAt(e.X), Town.RowAt(e.Z)) == 0 && w.Town.Paved(e.X, e.Z) /* a carriageway */ ? 0.46f : 1) : 1 - Num.Smooth(0.15f, 0.7f, y); left[i] = 120; fade[i] = 0; dirty = true;
        }
    }
    public void Follow(float dt)
    {
        if (warm < 3) { warm++; if (warm == 3) node.Multimesh.VisibleInstanceCount = 0; return; } int n = 0, top = 0; for (int i = 0; i < Most; i++)
        {
            if (left[i] <= 0) continue; left[i] -= dt; if (fade[i] == 0 && w.Sea.Height(at[i].X, at[i].Z, w.Time) > at[i].Y + 0.015f) fade[i] = 0.9f;   // the wash is over it
            if (fade[i] > 0) { left[i] = MathF.Min(left[i], 1.1f); } float was = data[i * 16 + 12], now = Num.Clamp01(left[i] / (fade[i] > 0 ? 1.1f : 25)); if (left[i] <= 0) now = 0; if (MathF.Abs(was - now) > 0.01f || now == 0) { data[i * 16 + 12] = now; dirty = true; } if (left[i] > 0) { n++; top = i + 1; }
        }
        Alive = n; if (!dirty) return; dirty = false; node.Multimesh.VisibleInstanceCount = top; if (top > 0) RenderingServer.MultimeshSetBuffer(node.Multimesh.GetRid(), data);
    }
}
