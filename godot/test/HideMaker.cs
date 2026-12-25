using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using System.Text; using Deepmaw.Core; using Deepmaw.Core.Body;
namespace Deepmaw.Tests;
/// <summary>`-- hides`: writes core/Body/Hide.Data.cs from the models. Needed anew when a model changes (HideChecks tells).</summary>
static class HideMaker
{
    const int Many = 320;
    public static IEnumerable<(Species s, int form, Skin skin)> Forms() { foreach (var s in Enum.GetValues<Species>()) for (int f = 0; f < 4; f++) { float r = 0.2f; while (Growth.Form(r) < f) r *= 1.05f; yield return (s, f, Skin.Of(s, r)); } }
    public static void Write()
    {
        var o = new StringBuilder("namespace Deepmaw.Core.Body;\n/// <summary>Made by `dotnet run --project godot/test -- hides`; not to be edited by hand.</summary>\npublic sealed partial class Hide\n{\n    static readonly string[] Data =\n    {\n");
        foreach (var (s, form, k) in Forms())
        {
            var way = new Vector3[k.Rest.Length]; for (int t = 0; t < k.Outer.Length; t++) if (k.Outer[t]) { int a = k.Tri[3 * t], b = k.Tri[3 * t + 1], c = k.Tri[3 * t + 2]; var n = Vector3.Cross(k.Rest[b] - k.Rest[a], k.Rest[c] - k.Rest[a]); way[a] += n; way[b] += n; way[c] += n; }
            var all = Enumerable.Range(0, k.Rest.Length).Where(i => k.Counts[i] && way[i].LengthSquared() > 1e-12f).ToArray(); var take = new List<int> { all[0] }; var d = new float[all.Length]; Array.Fill(d, 1e9f);
            while (take.Count < Many) { var p = k.Rest[take[^1]]; int best = 0; for (int i = 0; i < all.Length; i++) { d[i] = MathF.Min(d[i], (k.Rest[all[i]] - p).Length() * (k.Rig.Names[k.Main[all[i]]].Contains("tail") ? 0.6f : 1)); if (d[i] > d[best]) best = i; } take.Add(all[best]); }
            var ws = take.Select(k.Two).ToArray(); o.Append($"        /* {s} {form} */ \"{Hide.Pack(k.Rig, take.Select(i => k.Rest[i]).ToArray(), take.Select(i => Vector3.Normalize(way[i])).ToArray(), ws.Select(x => x.a).ToArray(), ws.Select(x => x.b).ToArray(), ws.Select(x => x.w).ToArray())}\",\n");
        }
        o.Append("    };\n}\n"); string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "assets/kaiju"))) root = Path.GetDirectoryName(root); File.WriteAllText($"{root}/core/Body/Hide.Data.cs", o.ToString()); Console.WriteLine($"written, {o.Length / 1024} KB");
    }
}
public static class HideChecks { public static void Run() { int ok = 0, n = 0; foreach (var (_, _, k) in HideMaker.Forms()) { n++; var h = Hide.Of(k.Rig); if (h == null) continue; bool on = true; for (int i = 0; i < h.Count; i += 9) on &= k.Rest.Any(p => (p - h.At[i]).Length() < 0.002f); if (on) ok++; } T.Check("every form has its skin map, made from the model that is there", ok == n && n == 16, $"{ok} of {n}"); } }
