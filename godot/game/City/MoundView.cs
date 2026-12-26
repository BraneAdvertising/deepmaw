using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the rubble on the ground (core/City/Mounds.cs) in pieces of 48 m, made on worker threads when something has fallen there.</summary>
public partial class MoundView : Node3D
{
    readonly Mounds mounds; readonly Func<float, float, float> ground; readonly Material skin; readonly Dictionary<int, MeshInstance3D> drawn = new(); readonly int[] have = new int[Mounds.Chunks * Mounds.Chunks]; readonly ConcurrentQueue<(int at, ArrayMesh mesh)> done = new(); int seen, busy; bool again; readonly bool[] asked = new bool[Mounds.Chunks * Mounds.Chunks];
    public MoundView() { }
    public MoundView(Mounds m, Func<float, float, float> ground, Material skin) { mounds = m; this.ground = ground; this.skin = skin; }
    public void Draw(bool wait)
    {
        if (mounds.Cx != 0 || mounds.Cz != 0) Visible = !mounds.Sunk;   // the first island's goes with its island
        if (seen != mounds.Changes || again) { seen = mounds.Changes; again = false; for (int c = 0; c < have.Length; c++) if (have[c] != mounds.Version[c] && !asked[c]) { asked[c] = true; have[c] = mounds.Version[c]; Ask(c); } }
        do { if (done.TryDequeue(out var d)) { busy--; asked[d.at] = false; again = true;   /* it may have changed again since */ if (!drawn.TryGetValue(d.at, out var n)) { drawn[d.at] = n = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); } n.Mesh = d.mesh; d.mesh.Dispose(); /* as in HouseView */ } else if (wait && busy > 0) System.Threading.Thread.Sleep(1); } while (wait && busy > 0);
    }
    void Ask(int c)
    {
        const int S = Mounds.Chunk + 3; int ci = c % Mounds.Chunks * Mounds.Chunk, ck = c / Mounds.Chunks * Mounds.Chunk; var h = new float[S * S]; for (int k = 0; k < S; k++) for (int i = 0; i < S; i++) h[k * S + i] = mounds.Node(ci + i - 1, ck + k - 1);   // a copy: the rules go on while the worker draws
        busy++; Task.Run(Crew.Of(() => { ArrayMesh m; try { m = Make(ci, ck, h, S); } catch (Exception e) { GD.PrintErr($"ERROR rubble: {e}"); m = new ArrayMesh(); } done.Enqueue((c, m)); }));
    }
    static float Hash(int i, int k) { uint q = (uint)(i * 73856093 ^ k * 19349663) * 2654435761u; q ^= q >> 15; q *= 0x85ebca6b; q ^= q >> 13; return (q & 4095) / 4095f; }
    ArrayMesh Make(int ci, int ck, float[] h, int S)
    {
        const int F = 3, M = Mounds.Chunk * F; const float step = Mounds.Cell / F; int w = M + 3; var y = new float[w * w];   // three times finer than the rules, with stones up to half a metre that only the picture knows
        float Fine(int i, int k) { float u = (float)i / F + 1, v = (float)k / F + 1; int a = (int)u, b = (int)v; u -= a; v -= b; a = Math.Min(a, S - 2); b = Math.Min(b, S - 2); float q = (h[b * S + a] * (1 - u) + h[b * S + a + 1] * u) * (1 - v) + (h[(b + 1) * S + a] * (1 - u) + h[(b + 1) * S + a + 1] * u) * v; return q <= 0.02f + 0.4f * Hash((ci * F + i + 1300) / 3, (ck * F + k + 1300) / 3) /* thin rubble lies in patches, not as a disc */ ? -0.4f : q - (0.7f * Hash((ci * F + i + 900) / 4, (ck * F + k + 900) / 4) + 0.35f * Hash((ci * F + i + 900) / 2, (ck * F + k + 900) / 2)) * MathF.Max(0, 1 - 0.7f * q) /* its rim is torn, not a round disc */ + (Hash(ci * F + i, ck * F + k) - 0.5f) * MathF.Min(0.9f, q * 0.9f) - 0.12f * MathF.Max(0, 1 - q); }
        for (int k = 0; k < w; k++) for (int i = 0; i < w; i++) y[k * w + i] = Fine(i - 1, k - 1);
        var p = new List<Vector3>(); var nn = new List<Vector3>(); var d = new List<float>(); var ix = new List<int>(); var at = new int[w * w]; Array.Fill(at, -1);
        int Vert(int i, int k) { ref int v = ref at[k * w + i]; if (v >= 0) return v; v = p.Count; float x = mounds.Cx + Mounds.At(ci) + (i - 1) * step, z = mounds.Cz + Mounds.At(ck) + (k - 1) * step; p.Add(new(x, ground(x, z) + y[k * w + i], z)); nn.Add(new Vector3(y[k * w + i - 1] - y[k * w + i + 1], 2 * step, y[(k - 1) * w + i] - y[(k + 1) * w + i]).Normalized()); d.Add(11); d.Add(0); d.Add(0); d.Add(Hash(ci * F + i + 7, ck * F + k)); return v; }
        for (int k = 1; k <= M; k++) for (int i = 1; i <= M; i++) { if (MathF.Max(MathF.Max(y[k * w + i], y[k * w + i + 1]), MathF.Max(y[(k + 1) * w + i], y[(k + 1) * w + i + 1])) <= 0) continue; int a = Vert(i, k), b = Vert(i + 1, k), c = Vert(i, k + 1), e = Vert(i + 1, k + 1); if (((i + k) & 1) == 0) { ix.Add(a); ix.Add(b); ix.Add(e); ix.Add(a); ix.Add(e); ix.Add(c); } else { ix.Add(a); ix.Add(b); ix.Add(c); ix.Add(b); ix.Add(e); ix.Add(c); } }
        // what sticks out of it: slabs of floor and wall, beams; one to a field of the rules at most, always the same ones in the same place
        for (int k = 0; k < Mounds.Chunk; k++) for (int i = 0; i < Mounds.Chunk; i++)
            {
                float q = h[(k + 1) * S + i + 1]; int gi = ci + i, gk = ck + k; float R1(int n) => Hash(gi * 31 + n * 977, gk * 17 + n * 131); if (q < 0.25f || R1(1) > 0.4f + 0.3f * q) continue; float grand = q > 1.2f && R1(12) < 0.4f ? 1.9f : q < 0.7f ? 0.7f : 1; /* a few large ones; at the rim small ones, or it ends in a clean line */
                bool beam = R1(2) < 0.35f; float x = mounds.Cx + Mounds.At(gi) + (R1(3) - 0.5f) * 2.4f, z = mounds.Cz + Mounds.At(gk) + (R1(4) - 0.5f) * 2.4f; var half = beam ? new Vector3(0.11f, 0.11f, 1.2f + 1.5f * R1(5)) : new Vector3(0.6f + 0.9f * R1(5), 0.13f, 0.5f + 0.8f * R1(6));
                var turn = new Basis(Vector3.Up, R1(7) * Mathf.Tau) * new Basis(Vector3.Right, (beam ? 0.12f + 0.5f * R1(8) : 0.15f + 0.75f * R1(8)) * (R1(9) < 0.5f ? -1 : 1)); var mid = new Vector3(x, ground(x, z) + 0.92f * q + 0.25f * half.Z, z); float kind = beam ? R1(10) < 0.6f ? 6 : 5 : R1(10) < 0.55f ? 5 : R1(10) < 0.8f ? 2 : 8, tone = R1(11);
                for (int side = 0; side < 6; side++)
                {
                    int axis = side / 2, sign = side % 2 * 2 - 1; var n = Vector3.Zero; n[axis] = sign; int u = (axis + 1) % 3, v = (axis + 2) % 3; int o = p.Count; for (int c = 0; c < 4; c++) { var e = Vector3.Zero; e[axis] = sign * half[axis]; e[u] = (c is 1 or 2 ? 1 : -1) * half[u]; e[v] = (c > 1 ? 1 : -1) * half[v]; e *= grand; if (!beam) { e.X *= 0.82f + 0.3f * Hash(gi * 7 + (c is 1 or 2 ? 1 : 0), gk * 5 + (c > 1 ? 1 : 0)); } p.Add(mid + turn * e); nn.Add(turn * n); d.Add(kind); d.Add(0); d.Add(0); d.Add(tone); }
                    if (sign > 0) { ix.Add(o); ix.Add(o + 2); ix.Add(o + 1); ix.Add(o); ix.Add(o + 3); ix.Add(o + 2); } else { ix.Add(o); ix.Add(o + 1); ix.Add(o + 2); ix.Add(o); ix.Add(o + 2); ix.Add(o + 3); }
                }
            }
        var mesh = new ArrayMesh(); if (ix.Count == 0) return mesh; using var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = p.ToArray(); arr[(int)Mesh.ArrayType.Normal] = nn.ToArray(); arr[(int)Mesh.ArrayType.Custom0] = d.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray();
        mesh.Surface(Mesh.PrimitiveType.Triangles, arr, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); mesh.SurfaceSetMaterial(0, skin); return mesh;
    }
}
