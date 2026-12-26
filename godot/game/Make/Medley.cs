using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw;

/// <summary>Draws many things, each another one, in one call (and one more for what one can see through; the shadows once for each ring of the shadow map). As World/Herd.cs, only that every thing brings its own goods from the Depot. Begin, Put for each thing, End.</summary>
public sealed class Medley
{
    const int W = 20;   // transform by rows, COLOR (row of the thing, bundle, seconds since it was made, charred), INSTANCE_CUSTOM
    sealed class Bin
    {
        public MultiMesh Mesh; public MultiMeshInstance3D Node; public float[] Buf; public int Top, Count; public bool News; readonly Stack<int> holes = new(); public int[][] At; public byte[] Level; public Depot.Goods[] What; public readonly List<int> Here = new();
        public int Slot() { if (holes.TryPop(out int i)) return i; if ((Top + 1) * W > Buf.Length) { Array.Resize(ref Buf, Buf.Length * 2); Mesh.InstanceCount = Buf.Length / W; } return Top++; }
        public void Empty(int thing) { var a = At[thing]; if (a == null) return; foreach (int i in a) { Array.Clear(Buf, i * W, W); holes.Push(i); } Count -= a.Length; At[thing] = null; News = true; }
        public void Tidy() { if (Count == 0) { Top = 0; holes.Clear(); } }
    }
    readonly Bin solid, clear, shade; readonly Herd.Eye look = new(); readonly int[] seen, shaded, glassy; int tick; Vector3 eye, dir; float openS, openC, focal, dark; public float Near = 100, Far = 9, ShadowFrom = 55; public int Drawn { get; private set; } public int Triangles { get; private set; }
    public readonly float[] One = new float[16];

    public Medley(Node3D parent, string name, Aabb all, int things, int room = 256)
    {
        seen = new int[things]; shaded = new int[things]; glassy = new int[things]; solid = Make(Depot.Solid, "", GeometryInstance3D.ShadowCastingSetting.Off); clear = Make(Depot.Clear, " clear", GeometryInstance3D.ShadowCastingSetting.Off); shade = Make(Depot.Solid, " shadows", GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        Bin Make(Material mat, string id, GeometryInstance3D.ShadowCastingSetting how)
        {
            var b = new Bin { Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Depot.Bundle, InstanceCount = room, CustomAabb = all }, Buf = new float[room * W], At = new int[things][], Level = new byte[things], What = new Depot.Goods[things] };
            b.Node = new MultiMeshInstance3D { Name = name + id, Multimesh = b.Mesh, MaterialOverride = mat, CastShadow = how, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; b.Mesh.VisibleInstanceCount = 0; parent.AddChild(b.Node); return b;
        }
    }
    public void Begin(Camera3D cam, float fine, float shadow) { tick++; eye = cam.GlobalPosition; dir = -cam.GlobalBasis.Z; float t = MathF.Tan(cam.Fov * MathF.PI / 360); focal = 540 / t * fine; float open = MathF.Atan(t * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.06f; openS = MathF.Sin(open); openC = MathF.Cos(open); dark = shadow; look.Look(cam, shadow); }
    /// <summary>a: 16 numbers (transform by rows, INSTANCE_CUSTOM). moves: they are others than in the last picture. since: seconds since it was made, while it builds itself.</summary>
    public bool Put(int thing, Depot.Goods g, float[] a, float scale = 1, bool moves = true, float since = 9, float burnt = 0)
    {
        if (g == null || g.From < 0) return false; float x = a[3] - eye.X, y = a[7] - eye.Y, z = a[11] - eye.Z, s = g.Half * 1.75f * scale, dd = x * x + y * y + z * z, d = MathF.Sqrt(dd) + 1e-3f, px = g.Half * scale * focal / d; if (px < Far) return false;
        float ahead = x * dir.X + y * dir.Y + z * dir.Z; bool drawn = false; if (d < 3 * s || MathF.Sqrt(MathF.Max(0, dd - ahead * ahead)) * openC - ahead * openS < s)
        {
            int k = px >= Near ? 0 : px >= 0.3f * Near ? 1 : 2; if (solid.At[thing] != null && solid.What[thing] == g && solid.Level[thing] is byte was && was < k && px > (was == 0 ? 0.87f : 0.26f) * Near) k = was;   // no flicker at the limit
            while (k < 2 && !g.Has(k)) k++; while (k > 0 && !g.Has(k)) k--; var l = g.Levels[k]; Take(solid, thing, g, k, l.First, l.Solid, a, moves, since, burnt); seen[thing] = tick; if (l.Clear > 0) { Take(clear, thing, g, k, l.First + l.Solid, l.Clear, a, moves, since, burnt); glassy[thing] = tick; } drawn = true;
        }
        if (px > ShadowFrom && d < dark * 1.1f + s && look.Falls(x, y, z, s)) { int k = 2; while (k > 0 && !g.Has(k)) k--; var l = g.Levels[k]; Take(shade, thing, g, k, l.First, l.Solid, a, moves, since, burnt); shaded[thing] = tick; } return drawn;
    }
    /// <summary>Call it once while loading, wherever things may appear later: the two drawing programs are compiled then and not in play.</summary>
    public static void Warm(Node3D on) { foreach (var m in new[] { Depot.Solid, Depot.Clear }) foreach (var how in new[] { GeometryInstance3D.ShadowCastingSetting.Off, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly }) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Depot.Bundle, InstanceCount = 1 }; var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = how, CustomAabb = new Aabb(new(-1e4f, -1e4f, -1e4f), new(2e4f, 2e4f, 2e4f)) }; on.AddChild(n); on.GetTree().CreateTimer(1).Timeout += n.QueueFree; } }
    static void Take(Bin b, int thing, Depot.Goods g, int level, int first, int n, float[] a, bool moves, float since, float burnt)
    {
        var at = b.At[thing]; if (at != null && (b.What[thing] != g || b.Level[thing] != level)) { b.Empty(thing); b.Here.Remove(thing); at = null; } if (at != null && !moves) return;
        if (at == null) { at = new int[n]; for (int i = 0; i < n; i++) at[i] = b.Slot(); b.At[thing] = at; b.Level[thing] = (byte)level; b.What[thing] = g; b.Here.Add(thing); b.Count += n; }
        for (int i = 0; i < n; i++) { int o = at[i] * W; Array.Copy(a, 0, b.Buf, o, 12); b.Buf[o + 12] = g.From; b.Buf[o + 13] = first + i; b.Buf[o + 14] = since; b.Buf[o + 15] = burnt; Array.Copy(a, 12, b.Buf, o + 16, 4); } b.News = true;
    }
    /// <summary>A thing that does not move has changed after all.</summary>
    public void Changed(int thing) { foreach (var b in new[] { solid, clear, shade }) if (b.At[thing] != null) { b.Empty(thing); b.Here.Remove(thing); } }
    public void End()
    {
        Close(solid, seen); Close(clear, glassy); Close(shade, shaded); Drawn = solid.Here.Count; Triangles = 0; foreach (int i in solid.Here) Triangles += solid.What[i].Triangles[solid.Level[i]];
        void Close(Bin b, int[] stamp)
        {
            for (int k = b.Here.Count - 1; k >= 0; k--) { int i = b.Here[k]; if (stamp[i] != tick) { b.Empty(i); b.Here[k] = b.Here[^1]; b.Here.RemoveAt(b.Here.Count - 1); } } b.Tidy(); if (b.News && b.Top > 0) RenderingServer.MultimeshSetBuffer(b.Mesh.GetRid(), b.Buf); if (b.Mesh.VisibleInstanceCount != b.Top) b.Mesh.VisibleInstanceCount = b.Top; b.Node.Visible = b.Top > 0 || EmptyGuard.Loading; b.News = false;
        }
    }
    public override string ToString() => $"{Drawn} different things, {Triangles} triangles in {solid.Top} + {clear.Top} bundles, shadows {shade.Here.Count} in {shade.Top}";
}
