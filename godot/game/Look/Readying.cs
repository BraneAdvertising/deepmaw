using Godot;

namespace Deepmaw;

/// <summary>How far the preparing of drawing programs is, 0 to 1, for the bar on the loading page and on the page of a level change (Stage.Warm fills it). How many programs will come is not known beforehand: the tour of the warm-up counts by its stops, what is still being built after it comes nearer to the end without reaching it.</summary>
public static class Readying
{
    public static float Share { get => share; private set { if (value == share) return; Mark(); share = value; steps++; } } static float share; static long from; static int steps; static ulong began, last; static double still;
    static void Mark() { ulong now = Time.GetTicksMsec(); still = System.Math.Max(still, (now - last) / 1000.0); last = now; }
    public static void Begin() { share = 0; steps = 0; still = 0; began = last = Time.GetTicksMsec(); from = Look.Compiled(); }
    /// <summary>One stop of the tour more; between two stops the count of programs moves the bar.</summary>
    public static void Stop(int done, int of) { Share = Mathf.Max(Share, 0.85f * done / of); from = Look.Compiled(); }
    public static void Built() { long n = Look.Compiled() - from; Share = Mathf.Max(Share, 0.85f + 0.14f * (1 - Mathf.Exp(-n / 25f))); }
    public static void End() { Share = 1; Remember(); GD.Print(System.FormattableString.Invariant($"BAR moved {steps} times in {(last - began) / 1000.0:F1} s and stood still for at most {still:F1} s")); }
    /* one line for each build, card and level that has been through it: the engine and the card's driver keep the programs from then on */
    const string Marks = "user://programs.cfg"; static string Mine => $"{Log.Build} {RenderingServer.GetVideoAdapterName()} {Quality.Now.Id}";
    /// <summary>True if this machine has never built the programs of this level: then the first picture takes long, and while it does nothing on the page can move.</summary>
    public static bool FirstTime { get { var f = new ConfigFile(); return f.Load(Marks) != Error.Ok || !f.GetValue("done", Mine.Sha256Text(), false).AsBool(); } }
    static void Remember() { if (DisplayServer.GetName() == "headless") return; var f = new ConfigFile(); f.Load(Marks); if (f.GetValue("done", Mine.Sha256Text(), false).AsBool()) return; f.SetValue("done", Mine.Sha256Text(), true); f.Save(Marks); }
    /// <summary>What the page says then.</summary>
    public static Label Word(Control on, float below) { var l = Ui.UiStyle.Text("The first time the pictures are prepared for your graphics card. This can take a minute or two, and the bar may stand still.", 17, 600, Ui.UiStyle.Bone); on.AddChild(l); l.HorizontalAlignment = HorizontalAlignment.Center; l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); l.OffsetLeft = -300; l.OffsetRight = 300; l.OffsetTop = below; l.OffsetBottom = below + 60; return l; }
    public static ProgressBar Bar(Control on, float below)
    {
        var b = new ProgressBar { MaxValue = 1, Step = 0.001, ShowPercentage = false, CustomMinimumSize = new Vector2(420, 10), MouseFilter = Control.MouseFilterEnum.Ignore }; on.AddChild(b); b.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); b.OffsetLeft = -210; b.OffsetRight = 210; b.OffsetTop = below; b.OffsetBottom = below + 10; return b;
    }
}
