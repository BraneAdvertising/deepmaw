using System; using System.IO; using System.Threading; using Deepmaw.Core.Progress; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The save on a disk that is not friendly (core/Progress/SafeFile.cs).</summary>
static class SafeFileChecks
{
    public static void Run()
    {
        string d = Path.Combine(Path.GetTempPath(), "dm_safe_" + Guid.NewGuid().ToString("N")), f = Path.Combine(d, "progress.json"); bool W(string t) => t.StartsWith('{') && t.EndsWith('}'); try
        {
            bool ok = SafeFile.Write(f, "{1}", W); File.SetAttributes(f, FileAttributes.ReadOnly); ok &= SafeFile.Write(f, "{2}", W) && SafeFile.Write(f, "{3}", W) && SafeFile.Write(f, "{4}", W); Check("save: a write protected file is saved over, again and again", ok && SafeFile.Read(f, W, out var from) == "{4}" && from == "" && (File.GetAttributes(f + ".bak") & FileAttributes.ReadOnly) == 0, "");
            var hold = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None); var t = new Thread(() => { Thread.Sleep(150); hold.Dispose(); }); t.Start(); string got = SafeFile.Read(f, W, out from); t.Join(); Check("save: a file that is held for a moment is waited for, no older copy taken", got == "{4}" && from == "", $"{got} from '{from}'");
        }
        finally { Directory.Delete(d, true); }
    }
}
