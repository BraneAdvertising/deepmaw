using System;
using System.IO;

namespace Deepmaw;

/// <summary>How much memory the graphics card has of its own. The engine does not tell; Windows writes it down where its drivers are listed, Linux beside the card (AMD). Whatever goes wrong here means "not known".</summary>
public static class CardMemory
{
    /// <summary>GB, 0: not known.</summary>
    public static double Gb(string name)
    {
        if (Main.Arg("cardgb") != null) return Main.ArgF("cardgb", 0); try { return OperatingSystem.IsWindows() ? Windows(name) : OperatingSystem.IsLinux() ? Linux() : 0; } catch (Exception) { return 0; }
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static double Windows(string name)
    {
        double most = 0; using var all = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"); if (all == null) return 0;
        foreach (string k in all.GetSubKeyNames())
        {
            if (k.Length != 4) continue; using var one = all.OpenSubKey(k); if (one?.GetValue("DriverDesc") is not string what || !what.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;   /* only the card that draws: laptops have two */
            most = Math.Max(most, one.GetValue("HardwareInformation.qwMemorySize") switch { long l => l, byte[] { Length: >= 8 } b => BitConverter.ToInt64(b), _ => 0 } / 1073741824.0);
        }
        return most;
    }
    static double Linux() { double most = 0; foreach (var d in Directory.GetDirectories("/sys/class/drm", "card*")) { string f = d + "/device/mem_info_vram_total"; if (File.Exists(f)) most = Math.Max(most, long.Parse(File.ReadAllText(f)) / 1073741824.0); } return most; }
}
