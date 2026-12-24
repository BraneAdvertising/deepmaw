using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the reefs: at most twenty draw calls and half a million triangles, wherever the lens is.</summary>
public partial class ReefView : Node3D
{
    Reef reef; readonly float half; 
    public ReefView() { }
    /// <summary>Dresses the reef on another thread; until it is ready nothing is drawn.</summary>
    public ReefView(World w) { half = w.Island.Half; food = w.Food; var r = w.Reef ?? new Reef(w.Island, w.Setup.Seed); job = Task.Run(() => Sort(r.Dress())); }
    readonly Food food; bool stale;
    /// <summary>A head that was eaten or crushed goes with everything that grew on it. True: this event was one.</summary>
    public bool Apply(in SimEvent e) { if (e.Kind is not (EventKind.Eat or EventKind.Crush) || food == null || e.Target < 0 || food.Kind[e.Target] != (byte)Reef.Coral) return false; stale = true; return true; }
    public ReefView(Reef r, Island isle) { half = isle.Half; job = Task.FromResult(Sort(r.Dress())); }
    readonly Task<(Reef, Reef.Piece[], int[])> job; static readonly bool still = Main.Arg("shot") != null;
    /// <summary>The pieces by squares of 16 m, so that only squares near the lens are looked at.</summary>
    (Reef, Reef.Piece[], int[]) Sort(Reef r)
    {
        int n = (int)(2 * half / Cell) + 1; var start = new int[n * n + 1]; var piece = new Reef.Piece[r.Pieces.Count]; int Of(in Reef.Piece p) => Math.Clamp((int)((p.X + half) / Cell), 0, n - 1) + n * Math.Clamp((int)((p.Z + half) / Cell), 0, n - 1);
        foreach (var p in r.Pieces) start[Of(p) + 1]++; for (int i = 0; i < n * n; i++) start[i + 1] += start[i]; var put = (int[])start.Clone(); foreach (var p in r.Pieces) piece[put[Of(p)]++] = p; return (r, piece, start);
    }
    static readonly int[] Style = { 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 };
    static readonly uint[][] Tints = {   // colours of living coral: mostly brown, olive and cream, a few loud ones
        new uint[] { 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff }, new uint[] { 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff }, new uint[] { 0xa07a4c, 0x7a7f46, 0xb8955f, 0x6f6888, 0x5a7a88, 0xa86a72 },
        new uint[] { 0x8a6f48, 0x68733f, 0x7d5f68, 0x967c4e, 0x55736a, 0x74603f }, new uint[] { 0xa89048, 0x7f9048, 0x9a7448, 0xb8a468, 0x6f8a6a, 0xa87868 }, new uint[] { 0x8f3f78, 0xb04a3a, 0xb88a3a, 0x7a4a98, 0x9a3a58, 0xb0703a },
        new uint[] { 0xc0683a, 0xc09a3a, 0x7a4a8a, 0xa84a58, 0x4a78a0, 0xb88858 }, new uint[] { 0x8aa870, 0xa87a8a, 0x8a80a8, 0xb0a070, 0x70a098, 0x90a058 },
        new uint[] { 0xa08a3c, 0x8c8236, 0xac903e, 0x7e7632, 0x988f40, 0xb08c3a }, new uint[] { 0x7f9a50, 0x8ba256, 0x6f8c48, 0x98a860, 0x82944e, 0x768a54 } };
    // ---- what is drawn: one MultiMesh per shape, near and far, filled anew when the lens has moved or turned. Everything that is behind the lens, lost in the haze or smaller than a few points on the screen stays out;
    // when it still gets more than Budget triangles, the limits tighten by themselves
    public const int Budget = 450_000; const float Cell = 16;
    static readonly int[] CapNear = { 160, 400, 260, 140, 260, 120, 140, 160, 130, 420 }, CapFar = { 900, 600, 2200, 900, 1400, 500, 500, 900, 900, 1800 };
    readonly MultiMesh[] mm = new MultiMesh[Reef.Kinds * 2]; readonly MultiMeshInstance3D[] node = new MultiMeshInstance3D[Reef.Kinds * 2]; readonly float[][] data = new float[Reef.Kinds * 2][]; readonly int[] n = new int[Reef.Kinds * 2], tris = new int[Reef.Kinds * 2];
    Reef.Piece[] piece; int[] start; int side; Vector3 at = new(1e9f, 0, 0), look = Vector3.Up; bool was; float tight = 1;
    public int Triangles { get; private set; }
    /// <summary>False while the corals are still being placed on the other thread.</summary>
    public bool Placed => job.IsCompleted;
    public int Drawn { get; private set; }
    public override void _Ready()
    {
        var shader = GD.Load<Shader>("res://shaders/sea/coral.gdshader"); var col = GD.Load<Texture2D>("res://assets/sea/coral_ground_02_diff.jpg"); var nor = GD.Load<Texture2D>("res://assets/sea/coral_ground_02_nor.jpg");
        for (int k = 0; k < Reef.Kinds; k++)
        {
            var m = new ShaderMaterial { Shader = shader }; m.SetShaderParameter(Names.Of("style"), Style[k]); m.SetShaderParameter(Names.Of("rock_col"), col); m.SetShaderParameter(Names.Of("rock_nor"), nor); var t = new Vector3[6]; for (int i = 0; i < 6; i++) { var c = new Color((Tints[k][i] << 8) | 0xff).SrgbToLinear(); t[i] = new Vector3(c.R, c.G, c.B); } m.SetShaderParameter(Names.Of("tint"), t);
            for (int far = 0; far < 2; far++)
            {
                int q = k * 2 + far, cap = far == 0 ? CapNear[k] : CapFar[k]; var mesh = far == 0 ? CoralMesh.Of((Reef.Kind)k) : CoralMesh.Far((Reef.Kind)k); mesh.SurfaceSetMaterial(0, m); tris[q] = mesh.SurfaceGetArrayIndexLen(0) / 3; data[q] = new float[cap * 16];
                mm[q] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = cap, VisibleInstanceCount = 0 };
                AddChild(node[q] = new MultiMeshInstance3D { Multimesh = mm[q], CastShadow = q == 0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-half, -60, -half, 2 * half, 80, 2 * half) });   // only the rock near by throws a shadow
            }
        }
        side = (int)(2 * half / Cell) + 1;
    }
    /// <summary>Once a frame. r: size of the monster (its lens stands that much farther off); level: height of the water at the lens. A refill runs over several frames: first the squares are looked through, then two shapes a frame go to the card.</summary>
    public void Follow(Camera3D cam, float r, float level)
    {
        if (reef == null) { if (!still && !job.IsCompleted) return; if (job.IsFaulted) { if (Visible) { Visible = false; GD.PushError($"The corals could not be placed: {job.Exception}"); } return; } (reef, piece, start) = job.Result; }   // a picture for a check waits for it
        var eye = cam.GlobalPosition; var to = -cam.GlobalBasis.Z; bool under = eye.Y < level; float step = 1.2f + 0.35f * r, gone = eye.DistanceTo(at); bool first = at.X > 1e8f, jump = first || gone > 12 * step;
        if (row < 0) { if (!stale && under == was && gone < step && to.Dot(look) > 0.992f) return; stale = false; Begin(eye, to, cam.Fov, under, step); }
        long t0 = Stopwatch.GetTimestamp(); float budget = jump ? 1e9f : to.Dot(look) < 0.92f ? 1.2f : 0.35f; do { Step(); } while (row >= 0 && Stopwatch.GetElapsedTime(t0).TotalMilliseconds < budget);   // a quick turn may take more of a frame
        float took = (float)Stopwatch.GetElapsedTime(t0).TotalMilliseconds; if (!jump) longest = MathF.Max(longest, took);
        if (first && row < 0) while (Triangles > Budget && tight < 12) { Begin(eye, to, cam.Fov, under, step); while (row >= 0) Step(); }
    }
    int row = -1, x0, x1, z0, z1, send; float reach, open, small, near, height, margin, longest;
    void Begin(Vector3 eye, Vector3 to, float fov, bool under, float step)
    {
        if (Triangles > Budget) tight = MathF.Min(tight * 1.3f, 12); else if (Triangles < Budget / 2) tight = MathF.Max(1, tight / 1.15f);
        at = eye; look = to; was = under; margin = 1.6f * step; Array.Clear(n); height = MathF.Max(0, eye.Y); reach = under ? 78 : MathF.Min(120, 45 + 2.5f * height); open = MathF.Atan(MathF.Tan(fov * MathF.PI / 360) * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.2f; small = (under ? 0.0075f : 0.012f) * tight; near = (under ? 0.075f : 0.13f) * MathF.Sqrt(tight);
        x0 = Math.Max(0, (int)((eye.X - reach + half) / Cell)); x1 = Math.Min(side - 1, (int)((eye.X + reach + half) / Cell)); z0 = Math.Max(0, (int)((eye.Z - reach + half) / Cell)); z1 = Math.Min(side - 1, (int)((eye.Z + reach + half) / Cell)); if (height >= 110) z1 = z0 - 1; row = z0 * side + x0; send = 0;
    }
    /// <summary>One square, or, when all are done, one shape to the card.</summary>
    void Step()
    {
        int j = row / side, i = row % side; if (j > z1 || x1 < x0)
        {
            for (int q = send * 2; q < send * 2 + 2; q++) { mm[q].VisibleInstanceCount = n[q]; node[q].Visible = n[q] > 0; if (n[q] > 0) RenderingServer.MultimeshSetBuffer(mm[q].GetRid(), data[q]); }
            if (++send < Reef.Kinds) return; row = -1; Triangles = Drawn = 0; for (int q = 0; q < n.Length; q++) { Triangles += n[q] * tris[q]; Drawn += n[q]; } return;
        }
        row = i < x1 ? row + 1 : (j + 1) * side + x0; int a = start[j * side + i], b = start[j * side + i + 1]; if (a == b || Hidden(new Vector3((i + 0.5f) * Cell - half, piece[a].Y, (j + 0.5f) * Cell - half), Cell * 0.9f + margin, at, look, open, reach)) return; bool under = was;
        for (int q = a; q < b; q++)
        {
            ref var p = ref piece[q]; if (p.Head >= 0 && food != null && reef.First >= 0 && !food.Alive[reef.First + p.Head]) continue; float high = p.High, big = MathF.Max(p.Size, high); var c = new Vector3(p.X, p.Y + 0.5f * high, p.Z); float d = MathF.Max(0.3f, c.DistanceTo(at) - margin); if (big / d < small || Hidden(c, big + margin, at, look, open, reach)) continue;
            float deep = MathF.Max(0.3f, -p.Y - 0.8f * high); if (!under && deep * d / MathF.Max(0.5f, height + deep) > 26) continue;   // so much water on the way that nothing of it comes up
            int k = (int)p.Kind * 2; bool low = (p.Kind == Reef.Kind.Kelp ? 2 * p.Size : p.Size) / d < near || n[k] >= CapNear[k >> 1]; if (low) { k++; if (n[k] >= CapFar[k >> 1]) continue; }
            int o = n[k]++ * 16; var f = data[k]; float s = MathF.Sin(p.Yaw) * p.Size, e = MathF.Cos(p.Yaw) * p.Size;
            f[o] = e; f[o + 1] = 0; f[o + 2] = s; f[o + 3] = p.X; f[o + 4] = 0; f[o + 5] = high; f[o + 6] = 0; f[o + 7] = p.Y; f[o + 8] = -s; f[o + 9] = 0; f[o + 10] = e; f[o + 11] = p.Z; f[o + 12] = p.Tint; f[o + 13] = p.Tint * 7.31f % 1; f[o + 14] = p.Kind == Reef.Kind.Kelp ? high : 0; f[o + 15] = 0;
        }
    }
    static bool Hidden(Vector3 c, float rad, Vector3 eye, Vector3 to, float open, float reach) { var v = c - eye; float l = v.Length(); if (l < rad) return false; if (l - rad > reach) return true; return MathF.Acos(Math.Clamp(v.Dot(to) / l, -1, 1)) > open + MathF.Asin(MathF.Min(1, rad / l)); }
    public override string ToString() { if (reef == null) return "reef: not placed yet"; var s = $"reef: {reef.Heads} heads, {reef.Pieces.Count} pieces; drawn {Drawn}, {Triangles} triangles, limits x{tight:F2}, most time in one frame {longest:F2} ms;"; for (int k = 0; k < Reef.Kinds; k++) s += $" {(Reef.Kind)k} {n[k * 2]}x{tris[k * 2]}+{n[k * 2 + 1]}x{tris[k * 2 + 1]}"; return s; }
}
