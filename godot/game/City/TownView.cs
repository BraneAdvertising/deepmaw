using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the houses of the town: pieces of 200 m, each kind of house in two versions (fine near, plain far), and boxes that hide what lies behind them.
/// A fallen house sinks into its dust and leaves a heap (stop-gap until the city lane breaks them by floors).</summary>
public partial class TownView : Node3D
{
    const float Piece = 200; readonly Town town; readonly List<GeometryInstance3D> fine = new(), plain = new(); (MultiMesh a, MultiMesh b, int slot, Vector3 mid, (int, int) at)[] where; readonly Dictionary<(int, int), OccluderInstance3D> hide = new();
    readonly List<int> falling = new(); MultiMesh heaps; int heapN; readonly GpuParticles3D[] dust = new GpuParticles3D[6]; int dustN;
    public TownView() { }
    public TownView(Town t) { town = t; }
    static (int, int) At(Building b) => ((int)Mathf.Floor(b.X / Piece), (int)Mathf.Floor(b.Z / Piece));

    public override void _Ready()
    {
        var mat = Surfaces.Mat("city/house", ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")));
        var groups = new Dictionary<((int, int), int), List<int>>(); for (int i = 0; i < town.Buildings.Count; i++) { var k = (At(town.Buildings[i]), town.Buildings[i].Shape); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new(); l.Add(i); }
        where = new (MultiMesh, MultiMesh, int, Vector3, (int, int))[town.Buildings.Count]; var near = new ArrayMesh[TownShapes.Houses]; var far = new ArrayMesh[TownShapes.Houses]; for (int i = 0; i < near.Length; i++) { near[i] = TownShapes.House(i, true, mat); far[i] = TownShapes.House(i, false, mat); }
        foreach (var ((at, shape), l) in groups)
        {
            var mid = new Vector3((at.Item1 + 0.5f) * Piece, 0, (at.Item2 + 0.5f) * Piece); var buf = new float[l.Count * 16]; float top = 0; for (int i = 0; i < l.Count; i++) { var b = town.Buildings[l[i]]; Surfaces.Put(buf, i * 16, 0, 1, b.X - mid.X, b.Y, b.Z - mid.Z); buf[i * 16 + 12] = b.W; buf[i * 16 + 13] = b.D; buf[i * 16 + 14] = b.H; buf[i * 16 + 15] = b.Skin + b.Seed; top = Mathf.Max(top, b.Y + b.H); }
            var mm = new[] { Surfaces.Many(near[shape], l.Count, buf), Surfaces.Many(far[shape], l.Count, buf) }; for (int v = 0; v < 2; v++) { var n = new MultiMeshInstance3D { Multimesh = mm[v], Position = mid, CustomAabb = new Aabb(new(-Piece / 2 - 20, -3, -Piece / 2 - 20), new(Piece + 40, top + 12, Piece + 40)) }; AddChild(n); (v == 0 ? fine : plain).Add(n); }
            for (int i = 0; i < l.Count; i++) where[l[i]] = (mm[0], mm[1], i, mid, at);
        }
        foreach (var ((at, _), _) in groups) if (!hide.ContainsKey(at)) { AddChild(hide[at] = new OccluderInstance3D()); Hide(at); }
        heaps = Surfaces.Many(TownShapes.Heap(mat), 256); heaps.VisibleInstanceCount = 0; AddChild(new MultiMeshInstance3D { Multimesh = heaps, CustomAabb = new Aabb(new(-1200, -5, -1200), new(2400, 60, 2400)) }); for (int i = 0; i < dust.Length; i++) AddChild(dust[i] = Puff());
    }
    /// <summary>A house that is open to the sky hides nothing any more; called when the city lane takes over its picture.</summary>
    public void Open(int house) { Show(house, false); Hide(where[house].at); }
    void Hide((int, int) at)
    {
        var v = new List<Vector3>(); var ix = new List<int>(); for (int q = 0; q < town.Buildings.Count; q++)
        {
            var b = town.Buildings[q]; if (At(b) != at || b.Down > 0 || town.Opened.ContainsKey(q) || b.H < 9 || b.Shape == 2) continue; float s = b.Shape == 4 ? 0.7f : 0.98f, h = b.Y + (b.Shape == 1 ? b.H * 0.42f : b.Shape == 3 ? b.H - 3 : b.H * 0.93f), w = b.W * s / 2, d = b.D * s / 2; int k = v.Count; for (int i = 0; i < 8; i++) v.Add(new(b.X + ((i & 1) != 0 ? w : -w), (i & 2) != 0 ? h : b.Y, b.Z + ((i & 4) != 0 ? d : -d)));
            foreach (int i in new[] { 0, 2, 3, 0, 3, 1, 5, 7, 6, 5, 6, 4, 4, 6, 2, 4, 2, 0, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3 }) ix.Add(k + i);
        }
        if (v.Count == 0) { hide[at].Occluder = null; return; } var o = new ArrayOccluder3D(); o.SetArrays(v.ToArray(), ix.ToArray()); hide[at].Occluder = o;
    }
    static GpuParticles3D Puff()
    {
        var ramp = new Gradient { Offsets = new[] { 0f, 0.12f, 1 }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.42f), new Color(1, 1, 1, 0) } }; var soft = new GradientTexture2D { Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Gradient = new Gradient { Offsets = new[] { 0f, 0.6f, 1 }, Colors = new[] { new Color(1, 1, 1, 0.9f), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) } } };
        var how = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new(0.5f, 0.25f, 0.5f), Direction = Vector3.Up, Spread = 70, InitialVelocityMin = 0.1f, InitialVelocityMax = 0.5f, RadialVelocityMin = 0.1f, RadialVelocityMax = 0.45f, Gravity = new(0, -0.02f, 0), DampingMin = 0.1f, DampingMax = 0.25f, ScaleMin = 0.35f, ScaleMax = 0.9f, AngleMin = 0, AngleMax = 360, ColorRamp = new GradientTexture1D { Gradient = ramp }, Color = new(0.6f, 0.56f, 0.5f) };
        var look = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = soft, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, ProximityFadeEnabled = true, ProximityFadeDistance = 3, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled };
        return new GpuParticles3D { Amount = 110, Lifetime = 5, OneShot = true, Explosiveness = 0.75f, Emitting = false, ProcessMaterial = how, DrawPass1 = new QuadMesh { Material = look }, VisibilityAabb = new Aabb(new(-3, -1, -3), new(6, 4, 6)) };
    }
    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events) if (e.Kind == EventKind.Break && e.Target >= 0 && e.Target < where.Length && town.Buildings[e.Target].Down > 0)
            {
                falling.Add(e.Target); var b = town.Buildings[e.Target]; Hide(where[e.Target].at); var d = dust[dustN++ % dust.Length]; d.Position = new(b.X, b.Y + 1, b.Z); d.Scale = Vector3.One * Mathf.Max(b.W, b.D) * 1.2f; d.Restart();
                if (heapN < 256) { float h = Mathf.Clamp(b.H * 0.13f, 1.2f, 9); int k = heapN++; heaps.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, (k % 4) * Mathf.Pi / 2), new(b.X, b.Y - 0.3f, b.Z))); bool turn = k % 2 == 1; heaps.SetInstanceCustomData(k, new Color(turn ? b.D : b.W, turn ? b.W : b.D, h, b.Skin + b.Seed)); heaps.VisibleInstanceCount = heapN; }
            }
    }
    /// <summary>Moves the falling houses on: they sink by their own weight and lean a little.</summary>
    public void Draw(float time)
    {
        for (int k = falling.Count - 1; k >= 0; k--)
        {
            int i = falling[k]; var b = town.Buildings[i]; float t = time - b.Down; float drop = 2.6f * t * t + 1.2f * t, lean = Mathf.Min(0.16f, t * 0.07f) * (b.Seed > 0.5f ? 1 : -1); var (n, f, slot, mid, _) = where[i]; var tr = drop > b.H + 1 ? new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0)) : new Transform3D(new Basis(new Vector3(b.Seed, 0, 1 - b.Seed).Normalized(), lean), new Vector3(b.X, b.Y - drop, b.Z) - mid);
            n.SetInstanceTransform(slot, tr); f.SetInstanceTransform(slot, tr); if (drop > b.H + 1) falling.RemoveAt(k);
        }
    }
    /// <summary>Takes one house out of the picture, or puts it back: a damaged house is drawn by the city lane. Its box stops hiding what is behind it only once Building.Down is set.</summary>
    public void Show(int house, bool on)
    {
        var (n, f, slot, mid, _) = where[house]; var b = town.Buildings[house]; var tr = on ? new Transform3D(Basis.Identity, new Vector3(b.X, b.Y, b.Z) - mid) : new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0)); n.SetInstanceTransform(slot, tr); f.SetInstanceTransform(slot, tr);
    }
    public void Range(float r) { foreach (var n in fine) n.VisibilityRangeEnd = r + 141; foreach (var n in plain) n.VisibilityRangeBegin = r + 141; }
}
