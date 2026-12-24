using System;
using Godot;

namespace Deepmaw;

/// <summary>Every start must end in a picture or in a sentence. Two cases are caught: the engine has fallen back to a way of drawing this game cannot use (no Vulkan, a very old driver), and the last start never got through its loading (driver crashed,
/// memory ran out, somebody gave up on a frozen window): then the graphics go to Low before anything heavy is loaded. No graphics at all: the engine itself shows a box of the system.</summary>
public static class Safety
{
    const string Mark = "user://loading.flag";
    /// <summary>True if this start was put on Low because the last one did not finish.</summary>
    public static bool Lowered { get; private set; } /// <summary>It stopped although it was on Low already.</summary>
    public static bool Again { get; private set; }
    public static bool CanDraw => DisplayServer.GetName() == "headless" || RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
    static bool Tests => Main.Arg("shot") != null || Main.Arg("uishot") != null || Main.Arg("quality") != null;

    /// <summary>Before the first world is built, after the settings were read.</summary>
    public static void Begin()
    {
        if (Tests || !FileAccess.FileExists(Mark)) return; string at = FileAccess.GetFileAsString(Mark); if (Running(at)) return; /* a second double click while the first copy is still loading: no crash, and the flag is not ours */ Clear(); GD.Print($"The last start stopped while loading ({at}).");
        if (at.Contains(" low") || !at.Contains(' ')) { Again = at.Contains(" low"); return; }   // it was Low already: that was not the reason
        Lowered = true; Ui.UiSettings.Quality = "low"; Ui.UiSettings.Save(); Quality.Keep(); GD.Print("Graphics are set to Low.");
    }
    public static void Loading() { if (Tests || FileAccess.FileExists(Mark) && Running(FileAccess.GetFileAsString(Mark))) return; /* the mark of a copy that is loading stays its own */ using var f = FileAccess.Open(Mark, FileAccess.ModeFlags.Write); f?.StoreString($"{Time.GetDatetimeStringFromSystem()} {Ui.UiSettings.Quality} {System.Environment.ProcessId}"); }
    /// <summary>Is the copy of the game that wrote this line still at work?</summary>
    public static bool Running(string at)
    {
        var p = at.Split(' '); if (p.Length < 3 || !int.TryParse(p[2], out int id) || id == System.Environment.ProcessId) return false;
        try { using var q = System.Diagnostics.Process.GetProcessById(id); using var own = System.Diagnostics.Process.GetCurrentProcess(); return q.ProcessName == own.ProcessName; } catch (Exception) { return false; }
    }
    /// <summary>Loading is over, or the player closed the game in the ordinary way.</summary>
    public static void Clear() { if (FileAccess.FileExists(Mark) && !Running(FileAccess.GetFileAsString(Mark))) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(Mark)); }

    public static async void Tell(Node to)
    {
        var l = new CanvasLayer { Layer = 90 }; to.AddChild(l); var t = new Label { Text = Again ? $"The last start did not finish. The newest driver for the graphics card helps most.\nIf it happens again, send us the log: {LogFile}" : "The last start did not finish, so the graphics are on Low now.\nSettings, Picture brings them back.", HorizontalAlignment = HorizontalAlignment.Right }; t.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight, Control.LayoutPresetMode.Minsize, 28); t.GrowHorizontal = Control.GrowDirection.Begin; t.GrowVertical = Control.GrowDirection.Begin;
        t.AddThemeFontSizeOverride("font_size", 20); t.AddThemeConstantOverride("outline_size", 8); t.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.7f)); l.AddChild(t); await to.ToSignal(to.GetTree().CreateTimer(14), SceneTreeTimer.SignalName.Timeout); l.QueueFree();
    }

    /// <summary>The page instead of the game.</summary>
    public static void Explain(Node to)
    {
        GD.Print($"CANNOT DRAW: the engine uses {RenderingServer.GetCurrentRenderingMethod()} ({RenderingServer.GetCurrentRenderingDriverName()}) on {RenderingServer.GetVideoAdapterName()}");
        var l = new CanvasLayer { Layer = 100 }; to.AddChild(l); var back = new ColorRect { Color = new Color(0.02f, 0.05f, 0.07f) }; back.SetAnchorsPreset(Control.LayoutPreset.FullRect); l.AddChild(back);
        var mid = new CenterContainer(); mid.SetAnchorsPreset(Control.LayoutPreset.FullRect); back.AddChild(mid); var box = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) }; box.AddThemeConstantOverride("separation", 18); mid.AddChild(box);
        void Text(string s, int size, Color c) { var t = new Label { Text = s, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(760, 0) }; t.AddThemeFontSizeOverride("font_size", size); t.AddThemeColorOverride("font_color", c); box.AddChild(t); }
        var pale = new Color(0.8f, 0.86f, 0.88f); Text("DEEPMAW cannot draw on this computer yet", 34, Colors.White);
        Text($"The graphics driver does not offer Vulkan, which the game needs. The card found: {RenderingServer.GetVideoAdapterName()}.", 20, pale);
        Text("What helps in most cases:\n1.  Install the newest driver from the maker of the card (NVIDIA, AMD or Intel), then restart the computer.\n2.  On a laptop with two graphics cards, choose the faster one: Windows Settings, System, Display, Graphics.\n3.  Do not start the game through Remote Desktop.", 20, pale);
        Text("Cards from about 2016 on can do it. A log for asking is in " + ProjectSettings.GlobalizePath("user://logs"), 16, new Color(0.55f, 0.64f, 0.68f));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16); box.AddChild(row); Button B(string s, Action a) { var b = new Button { Text = s, CustomMinimumSize = new Vector2(200, 48) }; b.AddThemeFontSizeOverride("font_size", 20); b.Pressed += a; row.AddChild(b); return b; }
        B("Close", () => QuitGuard.Now(to.GetTree())).GrabFocus(); B("Show the log folder", () => OS.ShellOpen(ProjectSettings.GlobalizePath("user://logs")));
        if (Main.Arg("page") is string file) Shot(to, file);
    }
    /// <summary>Something went wrong: what, what to do, where the log lies. One button, then the title.</summary>
    public static void Trouble(Node to, string what)
    {
        var l = new CanvasLayer { Layer = 100, ProcessMode = Node.ProcessModeEnum.Always }; to.AddChild(l); var back = new ColorRect { Color = new Color(0.02f, 0.05f, 0.07f, 0.96f), MouseFilter = Control.MouseFilterEnum.Stop }; back.SetAnchorsPreset(Control.LayoutPreset.FullRect); l.AddChild(back); Input.MouseMode = Input.MouseModeEnum.Visible;
        var mid = new CenterContainer(); mid.SetAnchorsPreset(Control.LayoutPreset.FullRect); back.AddChild(mid); var box = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) }; box.AddThemeConstantOverride("separation", 18); mid.AddChild(box);
        void Text(string s, int size, Color c) { var t = new Label { Text = s, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(760, 0) }; t.AddThemeFontSizeOverride("font_size", size); t.AddThemeColorOverride("font_color", c); box.AddChild(t); }
        var pale = new Color(0.8f, 0.86f, 0.88f); Text(what, 34, Colors.White); Text("Your progress is safe. Please try this:\n1.  Close the game, start it again and try once more.\n2.  Unpack the downloaded file again into a new folder; a file may be damaged.\n3.  If it happens again, send us the log:", 20, pale); Text(LogFile, 16, new Color(0.55f, 0.64f, 0.68f));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16); box.AddChild(row); Button B(string s, Action a) { var b = new Button { Text = s, CustomMinimumSize = new Vector2(200, 48) }; b.AddThemeFontSizeOverride("font_size", 20); b.Pressed += a; row.AddChild(b); return b; }
        B("Back to the title", l.QueueFree).GrabFocus(); B("Show the log folder", () => OS.ShellOpen(ProjectSettings.GlobalizePath("user://logs"))); B("Close the game", () => QuitGuard.Now(to.GetTree())); if (Main.Arg("page") is string file) Shot(to, file);
    }
    /// <summary>Shown once the title is there again.</summary>
    public static string After;
    /// <summary>--break=match, chapter or tour: something goes wrong there, once, to see that the player gets words and a way out.</summary>
    public static void Break(string where) { if (!broke && Main.Arg("break") == where) { broke = true; throw new InvalidOperationException($"--break={where}"); } } static bool broke;
    public static string LogFile => ProjectSettings.GlobalizePath("user://logs/deepmaw.log");
    static async void Shot(Node n, string file) { for (int i = 0; i < 6; i++) await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); n.GetViewport().GetTexture().GetImage().SavePng(file); QuitGuard.Now(n.GetTree()); }
}
