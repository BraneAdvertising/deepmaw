using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Footprints on the beaches and in snow, one draw call. The next wash that runs over one takes it away; above the wash the wind fills it, in two and a half minutes.</summary>
public partial class PrintsView : Node3D
{
    const int Most = 320; readonly World w; MultiMeshInstance3D node; readonly float[] data = new float[Most * 16], left = new float[Most], fade = new float[Most]; readonly Vector3[] at = new Vector3[Most]; int next, warm; bool dirty;
    public int Alive { get; private set; }
    public PrintsView() { }
    public PrintsView(World world) { w = world; }
    public override void _Ready()
    {
        AddChild(node = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2) }, InstanceCount = Most, VisibleInstanceCount = 1 }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/print.gdshader"), RenderPriority = -5 /* under the sea, which is see-through too */ }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-50000, -400, -50000, 100000, 800, 100000) }); node.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));
    }
    /// <summary>Metres off the nearest waterline, negative on land.</summary>
    float Off(float x, float z) => w.Island.Beyond != null && MathF.Max(MathF.Abs(x), MathF.Abs(z)) > w.Island.Half ? w.Island.Beyond.Coasts.At(x, z, out float off, out _) ? off : 1e5f : -w.Island.Inland(x, z);
    /// <summary>What a body's feet had done when it was last looked at.</summary>
    sealed class Seen { public Core.Body.Mover Mover; public readonly int[] Falls = new int[4]; public bool Air; }
    readonly Dictionary<KaijuView, Seen> seen = new();
    /// <summary>Every foot that has come down leaves its print where it stands, turned as it is turned (the rules' steps are beside the body and know no foot).</summary>
    void Tread()
    {
        foreach (var v in KaijuView.Live)
        {
            if (v.Mover is not { } mv || v.Who is not { Alive: true } m || !w.Monsters.Contains(m)) continue; if (!seen.TryGetValue(v, out var q)) seen[v] = q = new Seen(); bool lands = q.Air && !m.Air; q.Air = m.Air;
            if (q.Mover != mv) { q.Mover = mv; Array.Copy(mv.Falls, q.Falls, 4); continue; }
            for (int i = 0; i < 4; i++) { if (mv.Falls[i] == q.Falls[i] && !(lands && mv.Rig.Limbs[i].Walks)) continue; q.Falls[i] = mv.Falls[i]; ref readonly var f = ref mv.Feet[i]; Print(m, f.At.X, f.At.Z, f.Yaw, mv.Rig.Limbs[i].Left, mv.Rig.Limbs[i].Fore); }
        }
    }
    static int Sole(Species s, bool fore) => s switch { Species.Ferrox => 1, Species.Gormaul => fore ? 3 : 2, Species.Skritch => fore ? 5 : 4, _ => 0 };
    void Print(Monster m, float x, float z, float yaw, bool left_, bool fore)
    {
        float off = Off(x, z), y = w.Island.HeightAt(x, z); bool snow = off < -3 && Skyfall.At(w.Setup.Weather, w.Setup.Seed, w.Time).White > 0.25f; if (off > 1.5f || !snow && (off < -26 + 0.5f * MathF.Min(m.R, 10) /* where the grass begins (shaders/city/ground.gdshader) */ || w.Town != null && w.Town.Paved(x, z)) || y < -0.12f || MathF.Abs(m.Y - y) > 0.4f * m.R + 0.3f) return;
        int i = next; next = (next + 1) % Most; float s = 0.75f * m.R /* the plane; the soles are drawn in R */, q = MathF.Max(0.2f, 0.35f * m.R); var up = new Vector3(w.Island.HeightAt(x - q, z) - w.Island.HeightAt(x + q, z), 2 * q, w.Island.HeightAt(x, z - q) - w.Island.HeightAt(x, z + q)).Normalized(); var ahead = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); ahead = (ahead - up * ahead.Dot(up)).Normalized(); var side = up.Cross(ahead) * (left_ ? 1 : -1); at[i] = new Vector3(x, y, z); var o = at[i] + up * (0.006f + 0.008f * m.R);
        int k = i * 16; data[k] = side.X * s; data[k + 1] = up.X; data[k + 2] = ahead.X * s; data[k + 3] = o.X; data[k + 4] = side.Y * s; data[k + 5] = up.Y; data[k + 6] = ahead.Y * s; data[k + 7] = o.Y; data[k + 8] = side.Z * s; data[k + 9] = up.Z; data[k + 10] = ahead.Z * s; data[k + 11] = o.Z; data[k + 12] = 1; data[k + 13] = i * 0.618f % 1; data[k + 14] = snow ? 2 + (w.Town != null && w.Town.At(Town.ColAt(x), Town.RowAt(z)) == 0 && w.Town.Paved(x, z) /* a carriageway */ ? 0.46f : 1) : 1 - Num.Smooth(0.15f, 0.7f, y); data[k + 15] = Sole(m.Species, fore); left[i] = Lasts; fade[i] = 0; dirty = true;
    }
    const float Lasts = 150, Washed = 1.8f;
    public void Follow(float dt)
    {
        if (warm < 3) { warm++; if (warm == 3) node.Multimesh.VisibleInstanceCount = 0; return; } Tread(); int n = 0, top = 0; for (int i = 0; i < Most; i++)
        {
            if (left[i] <= 0) continue; left[i] -= dt; if (fade[i] == 0 && w.Sea.Height(at[i].X, at[i].Z, w.Time) > at[i].Y + 0.015f) { fade[i] = data[i * 16 + 12]; left[i] = Washed; }   // the wash is over it
            float was = data[i * 16 + 12], now = fade[i] > 0 ? fade[i] * Num.Clamp01(left[i] / Washed) : MathF.Pow(Num.Clamp01(left[i] / Lasts), 0.7f) /* it fills slowly */; if (left[i] <= 0) now = 0; if (MathF.Abs(was - now) > 0.01f || now == 0) { data[i * 16 + 12] = now; dirty = true; } if (left[i] > 0) { n++; top = i + 1; }
        }
        Alive = n; if (!dirty) return; dirty = false; node.Multimesh.VisibleInstanceCount = top; if (top > 0) RenderingServer.MultimeshSetBuffer(node.Multimesh.GetRid(), data);
    }
}
