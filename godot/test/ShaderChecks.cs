using System; using System.IO; using System.Linq; using System.Text.RegularExpressions;
namespace Deepmaw.Tests;

/// <summary>What a shader of ours may not mention, because the engine then builds more of every other shader too.</summary>
public static class ShaderChecks
{
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "shaders"))) d = d.Parent;
        var all = Directory.EnumerateFiles(Path.Combine(d.FullName, "shaders"), "*.gdshader*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".uid")).ToArray();
        /* Merely writing SSS_STRENGTH, even 0, tells Godot that subsurface scattering is in use: 28 variants of every shader instead of 8, on every level. Low took 10.1 GB with the software card instead of 5.8 and loaded twice as long (docs/PORT_SPEED.md). */
        var bad = all.Where(f => Regex.IsMatch(Regex.Replace(Regex.Replace(File.ReadAllText(f), @"/\*.*?\*/", "", RegexOptions.Singleline), @"//[^\n]*", ""), @"\bSSS_\w+|\bsss_mode\w*")).Select(Path.GetFileName).ToArray();
        T.Check("no shader asks for subsurface scattering", all.Length > 50 && bad.Length == 0, $"{all.Length} shaders, {(bad.Length == 0 ? "none" : string.Join(", ", bad))}");
    }
}
