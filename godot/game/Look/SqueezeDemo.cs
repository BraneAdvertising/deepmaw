// Smaller originals for the package: res://demo/squeeze.tscn, run by tools/port/game.sh, writes into out/squeezed. A picture is saved again as .webp at the lowest quality that stays within 42 dB of it (an error of 2 in 255); what does not become a tenth smaller stays as it is.
using System; using System.IO; using System.Threading; using System.Threading.Tasks; using System.Linq; using Godot;
namespace Deepmaw;
public partial class SqueezeDemo : Node
{
    public override void _Ready()
    {
        string root = ProjectSettings.GlobalizePath("res://"), to = root + "out/squeezed/"; if (Directory.Exists(to)) Directory.Delete(to, true); Directory.CreateDirectory(to); long before = 0, after = 0; int n = 0, bad = 0;
        var files = Directory.GetFiles(root + "assets/kaiju/hide", "*.webp").Concat(Directory.GetFiles(root + "assets/sea_life").Where(f => f.EndsWith(".jpg") || f.EndsWith(".png") || f.EndsWith(".webp"))).ToArray();
        Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount) }, f =>
        {
            try
            {
                var b = File.ReadAllBytes(f); using var i = Prepared.Read(b, f); Interlocked.Add(ref before, b.Length); if (i.DetectAlpha() == Image.AlphaMode.None) i.Convert(Image.Format.Rgb8); int c = i.GetFormat() == Image.Format.Rgb8 ? 3 : 4; if (c == 4) i.Convert(Image.Format.Rgba8); var a = i.GetData(); byte[] best = null;
                foreach (float q in new[] { 0.75f, 0.82f, 0.88f, 0.92f, 0.95f }) { var w = i.SaveWebpToBuffer(true, q); if (w.Length > 0.9 * b.Length) break; using var r = Prepared.Read(w, ".webp"); r.Convert(i.GetFormat()); var d = r.GetData(); double s = 0; for (int k = 0; k < a.Length; k++) { int e = a[k] - d[k]; s += e * e; } if (10 * Math.Log10(65025 / Math.Max(1e-9, s / a.Length)) >= 42) { best = w; break; } }
                if (best != null) { File.WriteAllBytes(to + Path.GetFileName(f) + ".webp", best); Interlocked.Increment(ref n); } Interlocked.Add(ref after, best?.Length ?? b.Length);
            }
            catch (Exception e) { Interlocked.Increment(ref bad); GD.PrintErr($"ERROR {f}: {e.Message}"); }
        });
        GD.Print($"SQUEEZED {n} of {files.Length} pictures, {before / 1e6:F1} -> {after / 1e6:F1} MB, {bad} failed"); GetTree().Quit(bad);
    }
}
