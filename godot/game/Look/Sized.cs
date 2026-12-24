using System;
using Godot;

namespace Deepmaw;

/// <summary>Pictures no larger than the graphics level needs: Low and Medium read the big pictures of the monsters from their second size on, so the first never comes into memory or onto the card. A packed picture (.ctex) holds all sizes one after the other; what stays is bit by bit what the card would show from a little farther away.</summary>
public static class Sized
{
    /// <summary>The level at work, or before there is one (title, loading ahead) the one that will be.</summary>
    static LookLevel Level => Quality.It != null ? Quality.Now : Quality.Find(Main.Arg("quality") ?? Ui.UiSettings.Quality);
    public static Texture2D Load(string path) => Load(path, Level.Monsters);
    public static Texture2D Load(string path, int most)
    {
        if (most >= 4096) return GD.Load<Texture2D>(path); string name = $"{path}#{most}"; if (ResourceLoader.GetCachedRef(name) is Texture2D had) return had;
        try { if (Read(path, most) is { } t) { t.ResourcePath = name; return t; } } catch (Exception e) { GD.PushWarning($"{path} is loaded whole: {e.Message}"); } return GD.Load<Texture2D>(path);
    }
    /// <summary>Null if the picture is small enough already.</summary>
    static ImageTexture Read(string path, int most)
    {
        using var how = new ConfigFile(); if (how.Load(path + ".import") != Error.Ok) return null; string at = null; foreach (string k in new[] { "path.bptc", "path.s3tc", "path" }) if (how.HasSectionKey("remap", k)) { at = how.GetValue("remap", k).AsString(); break; }
        using var f = at == null ? null : FileAccess.Open(at, FileAccess.ModeFlags.Read); if (f == null || f.Get32() != 0x32545347 /* GST2 */ || f.Get32() != 1) return null;
        f.Seek(36); if (f.Get32() != 0 /* blocks for the card, as they are */) return null; int w = f.Get16(), h = f.Get16(), sizes = (int)f.Get32(); var kind = (Image.Format)f.Get32(); if (Math.Max(w, h) <= most || w != h || sizes == 0) return null;
        long skip = 0; while (w > most) { skip += Image.CreateEmpty(4, 4, false, kind).GetData().Length * (long)(w / 4) * (h / 4); w /= 2; h /= 2; } f.Seek(52 + (ulong)skip); var b = f.GetBuffer((long)f.GetLength() - 52 - skip); using var i = Image.CreateFromData(w, h, true, kind, b); return ImageTexture.CreateFromImage(i);
    }
}
