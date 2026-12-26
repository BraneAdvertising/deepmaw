using Godot;
using System.Collections.Generic;
using Deepmaw.Core.Modes; using Deepmaw.Core.Progress;

namespace Deepmaw.Progress;

/// <summary>The player's save, user://progress.json: read when first asked for, written after each thing that changes it. The rules are in core/Progress; this only knows where the file is.</summary>
public static class Keep
{
    static Profile now; static readonly string file = ProjectSettings.GlobalizePath("user://progress.json");
    /// <summary>Pictures, demos and the bot never touch the player's own save.</summary>
    static bool Mute => Main.Arg("saveas") == null && (Main.Arg("shot") != null || Main.Arg("uishot") != null || Main.Arg("tour") != null || Main.Arg("bot") != null);
    static string At => Main.Arg("saveas") ?? file;
    /// <summary>False when the last write failed (disk full, no rights): progress then lasts only until the game is closed.</summary>
    public static bool Safe { get; private set; } = true;
    public static Profile Now => now ??= Load();

    static Profile Load()
    {
        if (Mute) return new Profile(); if (!Lock(At)) { Safe = false; Other = true; GD.Print("save: the game is open a second time, this copy writes nothing"); } var t = SafeFile.Read(At, Profile.Whole, out var from); if (from is ".new" or ".bak") GD.Print($"save: read from the {from} copy"); if (t != null) return Profile.FromText(t);
        var p = new Profile(); var old = new ConfigFile(); if (old.Load("user://best.cfg") == Error.Ok) foreach (var k in System.Enum.GetValues<ModeKind>()) if (old.HasSectionKey("best", k.ToString())) p.Of(k).Score = old.GetValue("best", k.ToString()).AsDouble();   // best scores from before there was a save
        return p;
    }
    /// <summary>Another copy of the game is open and holds the save: whoever wrote last would wipe out the other's progress, so only the first one writes.</summary>
    public static bool Other { get; private set; } static System.IO.FileStream held;
    public static bool Lock(string path) { if (held != null) return true; try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))); held = new System.IO.FileStream(path + ".lock", System.IO.FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None); return true; } catch (System.IO.IOException) { return false; } catch (System.UnauthorizedAccessException) { return true; /* no rights in the folder: that is told when the save is written */ } }
    public static bool Save() { if (Mute) return true; if (Other) return false; Safe = SafeFile.Write(At, Now.ToText(), Profile.Whole); if (!Safe) GD.PushWarning("save: could not be written"); return Safe; }

    static object last; static List<Reward> news;
    /// <summary>The end of a match: what it brought, already saved. Asking twice about the same match counts it once.</summary>
    public static List<Reward> Finish(Match g) { if (last == g) return news; last = g; news = Rewards.Of(Now, g); Save(); return news; }
    public static List<Reward> Finish(Survival g) { if (last == g) return news; last = g; news = Rewards.Of(Now, g); Save(); return news; }
    public static List<Reward> Finish(Maker g) { if (last == g) return news; last = g; news = Rewards.Of(Now, g); Save(); return news; }
    public static List<Reward> FinishChapter(string id, Life life) { var r = Rewards.Finish(Now, id, life); Save(); return r; }
}
