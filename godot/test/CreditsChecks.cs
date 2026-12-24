using System; using System.IO; using System.Linq; using System.Text.RegularExpressions; using System.Collections.Generic; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The credits page (assets/credits.json, made by tools/port/credits.py) names every source of LICENSES.md and docs/PORT_SOUND.md.</summary>
static class CreditsChecks
{
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!File.Exists(Path.Combine(d.FullName, "LICENSES.md"))) d = d.Parent; string page = File.ReadAllText(Path.Combine(d.FullName, "assets/credits.json")); int n = 0; var miss = new List<string>();
        foreach (var f in new[] { "LICENSES.md", "../docs/PORT_SOUND.md" }) foreach (var l in File.ReadLines(Path.Combine(d.FullName, f)))
            {
                if (!l.StartsWith('|') || l.StartsWith("|---") || l.StartsWith("| item ") || l.Contains("own work")) continue; var c = l.Trim().Trim('|').Split('|').Select(q => q.Trim()).ToArray(); if (c.Length < 5 || c.Length == 7 && c[3].Contains("confirmed by the owner")) continue;
                var url = Regex.Match(l, @"https?://[^\s,()]+").Value; string who = c[c.Length == 7 ? 1 : 2].Split('@')[0]; if (url.Length == 0 && c.Length != 7) continue; n++; if (url.Length > 0 && !page.Contains(url) || !page.Contains(who.Replace("\"", "\\\""))) miss.Add(c[0]);
            }
        Check("credits: every source of LICENSES.md and PORT_SOUND.md stands on the page (else run tools/port/credits.py)", n > 200 && miss.Count == 0, miss.Count == 0 ? $"{n} rows" : string.Join("; ", miss.Take(5)));
    }
}
