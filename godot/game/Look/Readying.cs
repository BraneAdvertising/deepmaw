using Godot;

namespace Deepmaw;

/// <summary>How far the preparing of drawing programs is, 0 to 1, for the bar on the loading page and on the page of a level change (Stage.Warm fills it). How many programs will come is not known beforehand: the tour of the warm-up counts by its stops, what is still being built after it comes nearer to the end without reaching it.</summary>
public static class Readying
{
    public static float Share { get; private set; } static long from;
    public static void Begin() { Share = 0; from = Look.Compiled(); }
    /// <summary>One stop of the tour more; between two stops the count of programs moves the bar.</summary>
    public static void Stop(int done, int of) { Share = Mathf.Max(Share, 0.85f * done / of); from = Look.Compiled(); }
    public static void Built() { long n = Look.Compiled() - from; Share = Mathf.Max(Share, 0.85f + 0.14f * (1 - Mathf.Exp(-n / 25f))); }
    public static void End() => Share = 1;
    public static ProgressBar Bar(Control on, float below)
    {
        var b = new ProgressBar { MaxValue = 1, Step = 0.001, ShowPercentage = false, CustomMinimumSize = new Vector2(420, 10), MouseFilter = Control.MouseFilterEnum.Ignore }; on.AddChild(b); b.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); b.OffsetLeft = -210; b.OffsetRight = 210; b.OffsetTop = below; b.OffsetBottom = below + 10; return b;
    }
}
