using System; using System.IO; using System.Text;
namespace Deepmaw.Core.Progress;

/// <summary>
/// A text file that survives a crash or a power cut in the middle of writing. Written beside the old one first (.new), pushed to the disk, then the names change places; the version before stays as .bak.
/// A reader takes the first of the three that is whole. A broken one is kept as .broken and never replaces a good backup. Works for the save and for any other small file (settings).
/// </summary>
public static class SafeFile
{
    static readonly UTF8Encoding Utf8 = new(false);
    /// <summary>False: nothing could be written (disk full, no rights). The old file is then still there.</summary>
    public static bool Write(string path, string text, Func<string, bool> whole)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); foreach (var p in new[] { path, path + ".new", path + ".bak", path + ".broken" }) if (File.Exists(p) && (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0) File.SetAttributes(p, FileAttributes.Normal); /* write protected, by a copying program for example: Windows would replace none of them */ string fresh = path + ".new";
            /* a whole .new beside a lost or broken main file is the best copy there is: put it in place before it is written over */
            if (!Good(path, whole) && Good(fresh, whole)) { Aside(path); File.Move(fresh, path); }
            using (var f = new FileStream(fresh, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(Utf8.GetBytes(text)); f.Flush(true); }
            if (File.Exists(path)) { if (Good(path, whole)) File.Move(path, path + ".bak", true); else Aside(path); }
            File.Move(fresh, path, true); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
    /// <summary>The newest whole text, or null. From: "", ".new" or ".bak", whichever it came from.</summary>
    public static string Read(string path, Func<string, bool> whole, out string from)
    {
        foreach (var end in new[] { "", ".new", ".bak" }) { var t = Text(path + end); if (t != null && whole(t)) { from = end; return t; } }
        from = null; return null;
    }
    static void Aside(string path) { if (File.Exists(path)) File.Move(path, path + ".broken", true); }
    static bool Good(string path, Func<string, bool> whole) { var t = Text(path); return t != null && whole(t); }
    static string Text(string path)
    {
        for (int i = 0; ; i++) try { return File.Exists(path) ? File.ReadAllText(path, Utf8) : null; } catch (IOException) when (i < 5) { System.Threading.Thread.Sleep(60); /* a virus scanner or a cloud folder holds it for a moment */ } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}
