using System; using System.IO; using System.Linq; using System.Text.RegularExpressions; using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>The sea lies still under a hero that grows (docs/FEEDBACK37.md, 14).</summary>
public static class GrainChecks
{
    public static void Run()
    {
        const float dt = 1 / 60f, away = 3000; /* metres from the middle of the world */ float most = 0, jump = 0, least = 9, large = 0, old = 0; foreach (float pace in new[] { 1f, 3f })
        {
            float r = 20; var was = Grain.At(r); while (r < 2000)
            {
                float next = r * MathF.Exp(pace * Growth.RateCap(r) / 3 * dt); old = MathF.Max(old, away * (next / r - 1) / dt); r = next; var now = Grain.At(r); least = MathF.Min(least, now.Size / r); large = MathF.Max(large, (now.Over > 0 ? 2 : 1) * now.Size / r);
                /* what the two layers show, each by its size: a layer may only move when nobody sees it */ float Weight((float Size, float Over) g, float size) => (MathF.Abs(g.Size / size - 1) < 1e-4f ? 1 - g.Over : 0) + (MathF.Abs(2 * g.Size / size - 1) < 1e-4f ? g.Over : 0);
                foreach (float size in new[] { was.Size, 2 * was.Size, now.Size, 2 * now.Size }) jump = MathF.Max(jump, MathF.Abs(Weight(now, size) - Weight(was, size)));
                /* metres a second by which the pattern at the hero's place moves: every size in use is one of the fixed ladder */ float step = MathF.Log2(now.Size / (Grain.Middle * MathF.Pow(2, -0.25f))); most = MathF.Max(most, away * MathF.Abs(MathF.Pow(2, step - MathF.Round(step)) - 1) / dt); was = now;
            }
        }
        T.Check("sea: patterns by his size lie still while he grows", most < 0.05f * 60, $"moved by at most {most / 60:0.0000} m in a picture 3 km from the middle of the world; divided by R it was {old:0} m a second");
        T.Check("sea: one size of pattern is faded into the next", jump < 0.02f, $"at most {100 * jump:0.0} % of the picture in one sixtieth of a second");
        T.Check("sea: patterns still fit his size", least > 0.55f && large < 2.4f, $"{least:0.00} to {large:0.00} R");
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "shaders"))) d = d.Parent; string text = Regex.Replace(File.ReadAllText(Path.Combine(d.FullName, "shaders/sea/sea.gdshader")), @"//[^\n]*|/\*.*?\*/", "", RegexOptions.Singleline);
        var bad = Regex.Matches(text, @"\b(p|drift|p\.yx)\s*/\s*(max\()?\(?\s*([\d.]+\s*\*\s*)?(R\b|body\.z|hulls\[0\]\.z)").Select(m => m.Value).ToArray(); T.Check("sea: no place of the world is divided by his size", text.Contains("grown(") && bad.Length == 0, bad.Length == 0 ? "none" : string.Join("; ", bad));
    }
}
