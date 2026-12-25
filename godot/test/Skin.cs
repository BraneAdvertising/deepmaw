using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using System.Text; using System.Text.Json; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body;
namespace Deepmaw.Tests;
/// <summary>The skin of a model as it is drawn (its second level of detail), moved by the bones of a pose: for measuring how two bodies touch.</summary>
sealed class Skin
{
    public readonly Rig Rig; public readonly Vector3[] Rest; readonly int[] bone; readonly float[] weight; public readonly int[] Tri; public readonly bool[] Outer; public readonly int[] Main; /* the bone that moves it most */ public readonly List<int> Upper = new(), Lower = new(); /* teeth */ public readonly bool[] Counts; /* neither hair nor teeth nor tongue */
    static readonly string[] thin = { "fur", "whisker", "hair", "hackle", "quill", "filament", "spines", "tongue", "tooth", "teeth", "incisor", "gums", "glow", "aerial", "pelt", "photophores", "ear", "gills" }, bite = { "tooth", "teeth", "incisor", "grinder", "clevis" };
    static readonly Dictionary<string, Skin> kept = new();
    /// <summary>The bones alone: quick.</summary>
    public static Rig Bones(Species s, float r) { string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "assets/kaiju"))) root = Path.GetDirectoryName(root); return BodyChecks.Load($"{root}/assets/kaiju/{s.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", s); }
    public static Skin Of(Species s, float r) { string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "assets/kaiju"))) root = Path.GetDirectoryName(root); string f = $"{root}/assets/kaiju/{s.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; lock (kept) return kept.TryGetValue(f, out var k) ? k : kept[f] = new Skin(f, s); }
    Skin(string file, Species s)
    {
        Rig = BodyChecks.Load(file, s); byte[] b = File.ReadAllBytes(file); int n = BitConverter.ToInt32(b, 12), at = 28 + n; using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, n)); var j = doc.RootElement; var ac = j.GetProperty("accessors"); var bv = j.GetProperty("bufferViews"); var nodes = j.GetProperty("nodes"); var joints = j.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(e => Rig.Find(nodes[e.GetInt32()].GetProperty("name").GetString())).ToArray();
        (int from, int count, int type) At(int i) { var a = ac[i]; var v = bv[a.GetProperty("bufferView").GetInt32()]; return (at + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var q) ? q.GetInt32() : 0), a.GetProperty("count").GetInt32(), a.GetProperty("componentType").GetInt32()); }
        var P = new List<Vector3>(); var B = new List<int>(); var W = new List<float>(); var T = new List<int>(); var C = new List<bool>();
        foreach (var node in nodes.EnumerateArray())
        {
            if (!node.TryGetProperty("mesh", out var mesh)) continue; string name = node.GetProperty("name").GetString(); if (!name.EndsWith("LOD1") || name.Contains("broken")) continue; bool counts = !thin.Any(name.Contains), teeth = bite.Any(name.Contains); if (!counts && !teeth) continue; var seen = new Dictionary<int, int>();
            foreach (var p in j.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var a = p.GetProperty("attributes"); int pi = a.GetProperty("POSITION").GetInt32(); if (!seen.TryGetValue(pi, out int first)) { seen[pi] = first = P.Count; var (pf, pc, _) = At(pi); var (jf, _, jt) = At(a.GetProperty("JOINTS_0").GetInt32()); var (wf, _, wt) = At(a.GetProperty("WEIGHTS_0").GetInt32()); for (int i = 0; i < pc; i++) { P.Add(new(BitConverter.ToSingle(b, pf + 12 * i), BitConverter.ToSingle(b, pf + 12 * i + 4), BitConverter.ToSingle(b, pf + 12 * i + 8))); C.Add(counts); for (int k = 0; k < 4; k++) { B.Add(joints[jt == 5121 ? b[jf + 4 * i + k] : BitConverter.ToUInt16(b, jf + 8 * i + 2 * k)]); W.Add(wt == 5126 ? BitConverter.ToSingle(b, wf + 16 * i + 4 * k) : wt == 5123 ? BitConverter.ToUInt16(b, wf + 8 * i + 2 * k) / 65535f : b[wf + 4 * i + k] / 255f); } } }
                if (counts) { var (tf, tc, tt) = At(p.GetProperty("indices").GetInt32()); for (int i = 0; i < tc; i++) T.Add(first + (tt == 5125 ? BitConverter.ToInt32(b, tf + 4 * i) : tt == 5123 ? BitConverter.ToUInt16(b, tf + 2 * i) : b[tf + i])); }
            }
            if (teeth) foreach (int first in seen.Values) for (int i = first; i < P.Count; i++) { int k = 4 * i, m = 0; for (int q = 1; q < 4; q++) if (W[k + q] > W[k + m]) m = q; (B[k + m] == Rig.Jaw ? Lower : Upper).Add(i); }
        }
        Rest = P.ToArray(); bone = B.ToArray(); weight = W.ToArray(); Tri = T.ToArray(); Counts = C.ToArray(); Main = new int[Rest.Length]; for (int i = 0; i < Rest.Length; i++) { int m = 0; for (int q = 1; q < 4; q++) if (weight[4 * i + q] > weight[4 * i + m]) m = q; Main[i] = bone[4 * i + m]; }
        if (s == Species.Ferrox) { Upper.Clear(); var mouth = Rig.At[Rig.Head] + Rig.Mouth; for (int i = 0; i < Rest.Length; i++) if (Counts[i] && Main[i] == Rig.Head && (Rest[i] - mouth).Length() < 0.3f && Rest[i].Z > mouth.Z - 0.08f) Upper.Add(i); }   /* its grinder sits deep in the opening: the rim of the opening is what closes on the other one */
        Outer = new bool[Tri.Length / 3]; Parallel.For(0, Outer.Length, t => { Vector3 x = Rest[Tri[3 * t]], y = Rest[Tri[3 * t + 1]], z = Rest[Tri[3 * t + 2]], c = Vector3.Cross(y - x, z - x); float l = c.Length(); if (l < 1e-9f) return; Outer[t] = Winding(Rest, (x + y + z) / 3 + c / l * 0.012f) < 0.5f; });
    }
    /// <summary>The two strongest bones of a point and the share of the first.</summary>
    public (int a, int b, float w) Two(int i) { int a = 0; for (int q = 1; q < 4; q++) if (weight[4 * i + q] > weight[4 * i + a]) a = q; int b = -1; for (int q = 0; q < 4; q++) if (q != a && (b < 0 || weight[4 * i + q] > weight[4 * i + b])) b = q; float x = weight[4 * i + a], y = weight[4 * i + b]; return (bone[4 * i + a], bone[4 * i + b], x / (x + y)); }
    /// <summary>All points in the frame of the world.</summary>
    public Vector3[] Pose(Mover mv) { var o = new Vector3[Rest.Length]; for (int i = 0; i < o.Length; i++) { Vector3 v = default; for (int k = 0; k < 4; k++) { float w = weight[4 * i + k]; if (w <= 0) continue; int b = bone[4 * i + k]; v += w * (mv.Pose.P[b] + Vector3.Transform(Rest[i] - Rig.At[b], mv.Pose.Q[b])); } o[i] = mv.ToWorld(v); } return o; }
    /// <summary>How often the skin goes round a point: 0 outside, 1 or more inside.</summary>
    public float Winding(Vector3[] at, Vector3 p) { double sum = 0; for (int t = 0; t < Tri.Length; t += 3) { Vector3 a = at[Tri[t]] - p, b = at[Tri[t + 1]] - p, c = at[Tri[t + 2]] - p; float la = a.Length(), lb = b.Length(), lc = c.Length(); sum += MathF.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb); } return (float)(sum / (2 * Math.PI)); }
    /// <summary>To the outside of the skin.</summary>
    public float Far(Vector3[] at, Vector3 p) { float best = 1e30f; for (int t = 0; t < Outer.Length; t++) if (Outer[t]) best = MathF.Min(best, (p - Near(p, at[Tri[3 * t]], at[Tri[3 * t + 1]], at[Tri[3 * t + 2]])).LengthSquared()); return MathF.Sqrt(best); }
    /// <summary>The nearest point of a triangle.</summary>
    public static Vector3 Near(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6)); float k = 1 / (va + vb + vc); return a + ab * (vb * k) + ac * (vc * k);
    }
}
