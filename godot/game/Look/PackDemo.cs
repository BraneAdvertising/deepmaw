// How good and how fast core/Pack/Blocks.cs is, against the engine's own encoder: $GODOT --headless --path godot res://demo/pack.tscn   Error as signal to noise in dB (above 40 nobody sees it).
using System;
using System.Diagnostics;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

public partial class PackDemo : Node
{
    public override void _Ready()
    {
        foreach (string f in new[] { "kaiju/hide/deepmaw_f3_skin.webp", "kaiju/hide/gormaul_f3_skin.webp", "kaiju/hide/ferrox_f3_skin.webp", "kaiju/hide/deepmaw_f3_orm.webp", "kaiju/hide/deepmaw_f3_relief.webp", "kaiju/hide/gormaul_f3_hurt.webp", "kaiju/hide/skritch_f3_when.webp", "sea_life/tiger_shark_tiger_shark_color.jpg", "sea_life/tiger_shark_tiger_shark_normal.jpg", "sea_life/blue_tang_blue_tang_color.jpg" })
        {
            string p = "res://assets/" + f; bool two = f.Contains("relief") || f.Contains("normal") || f.Contains("torn"); var i = Prepared.Read(FileAccess.GetFileAsBytes(p), f); int w = i.GetWidth(), h = i.GetHeight(); var raw = (Image)i.Duplicate(); i.Convert(Image.Format.Rgba8); if (i.GenerateMipmaps(two) != Error.Ok) GD.PrintErr("mipmaps");
            var src = i.GetData(); var o = new byte[Blocks.Size(w, h)]; var t = Stopwatch.StartNew(); Blocks.Pack(src, w, h, two, o); double ms = t.Elapsed.TotalMilliseconds; var mine = Image.CreateFromData(w, h, true, two ? Image.Format.RgtcRg : Image.Format.BptcRgba, o); mine.Decompress();
            var its = GD.Load<Texture2D>(p).GetImage(); string kind = its.GetFormat().ToString(); if (its.IsCompressed()) its.Decompress(); GD.Print($"{f}: {w}, {ms:F0} ms on one core, mine {Noise(raw, mine, two):F1} dB, the engine's {kind} {Noise(raw, its, two):F1} dB");
        }
        // the half size that Low and Medium load (KaijuModel.Smaller) against the original made half as large
        foreach (string f in new[] { "deepmaw_f3_skin", "deepmaw_f3_relief", "gormaul_f3_skin", "ferrox_f3_skin" })
        {
            string p = $"res://assets/kaiju/hide/{f}.webp"; bool two = f.EndsWith("relief"); var s = KaijuModel.Smaller(p); if (s == null) { GD.Print($"{f}: stays as it is, {GD.Load<Texture2D>(p).GetWidth()}"); continue; }
            var raw = Prepared.Read(FileAccess.GetFileAsBytes(p), p); raw.Convert(Image.Format.Rgba8); raw.GenerateMipmaps(two); var half = Image.CreateFromData(raw.GetWidth() / 2, raw.GetHeight() / 2, true, Image.Format.Rgba8, raw.GetData().AsSpan((int)raw.GetMipmapOffset(1)).ToArray()); var i = s.GetImage(); i.Decompress(); GD.Print($"{f}: {s.GetWidth()} instead of {raw.GetWidth()}, {Noise(half, i, two):F1} dB");
        }
        GetTree().Quit();
    }
    static double Noise(Image a, Image b, bool two)
    {
        a = (Image)a.Duplicate(); b = (Image)b.Duplicate(); a.ClearMipmaps(); b.ClearMipmaps(); a.Convert(Image.Format.Rgba8); b.Convert(Image.Format.Rgba8); var x = a.GetData(); var y = b.GetData(); if (x.Length != y.Length) return -1; double s = 0; int c = two ? 2 : 3, n = 0; for (int i = 0; i < x.Length; i += 4) for (int k = 0; k < c; k++) { double d = x[i + k] - y[i + k]; s += d * d; n++; }
        return 10 * Math.Log10(255.0 * 255 / Math.Max(1e-9, s / n));
    }
}
