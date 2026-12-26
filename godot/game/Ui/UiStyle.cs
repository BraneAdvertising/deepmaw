using Godot;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>Colours, letters and the shared theme. One font (Inter, OFL) in a few weights; nothing here is drawn from pictures, so it is sharp at any size.</summary>
public static class UiStyle
{
    public static readonly Color Bone = new("ece5d3"), Dim = new(0.925f, 0.898f, 0.827f, 0.66f), Faint = new(0.925f, 0.898f, 0.827f, 0.2f), Ink = new("04080a"), Night = new(0.012f, 0.04f, 0.055f, 0.72f), Lure = new("56e3ff"), Gold = new("ffe08a"), Amber = new("ffc56b"), Red = new("ff7a66");
    static readonly Dictionary<int, Font> fonts = new();
    static readonly Dictionary<string, Texture2D> pics = new();
    static Theme theme;

    /// <summary>The font in a weight from 400 to 900.</summary>
    public static Font Font(int weight = 600)
    {
        if (fonts.TryGetValue(weight, out var f)) return f;
        var v = new FontVariation { BaseFont = GD.Load<Font>("res://ui/fonts/Inter.ttf") };
        var tag = TextServerManager.GetPrimaryInterface();
        v.VariationOpentype = new Godot.Collections.Dictionary { { tag.NameToTag("wght"), weight }, { tag.NameToTag("opsz"), weight >= 850 ? 32 : 16 } };
        v.OpentypeFeatures = new Godot.Collections.Dictionary { { tag.NameToTag("tnum"), 1 } };   // digits of one width: a clock does not jitter
        return fonts[weight] = v;
    }

    public static Texture2D Icon(string n) => Pic($"res://ui/icons/{n}.svg");
    public static Texture2D Portrait(string n) => Pic($"res://ui/portraits/{n}.png");
    static Texture2D Pic(string p) => pics.TryGetValue(p, out var t) ? t : pics[p] = ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null;

    public static StyleBoxFlat Box(Color bg, float radius = 3, Color? line = null, float width = 1, float padX = 0, float padY = 0)
    {
        var b = new StyleBoxFlat { BgColor = bg, CornerDetail = 6, AntiAliasing = true, ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY };
        b.SetCornerRadiusAll((int)radius); if (line is { } l) { b.BorderColor = l; b.SetBorderWidthAll((int)width); }
        return b;
    }

    public static Label Text(string t, int size = 16, int weight = 600, Color? col = null, bool wrap = false)
    {
        var l = new Label { Text = t }; l.AddThemeFontOverride("font", Font(weight)); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", col ?? Bone);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; }
        return l;
    }

    /// <summary>The theme of every screen: quiet dark fields, one light field for what is chosen, a blue ring for the focus.</summary>
    public static Theme Theme()
    {
        if (theme != null) return theme;
        var t = theme = new Theme { DefaultFont = Font(600), DefaultFontSize = 16 };
        var no = Box(new Color(Bone, 0.05f), 4, Faint, 1, 14, 9); var hov = Box(new Color(Bone, 0.1f), 4, new Color(Lure, 0.7f), 1, 14, 9); var on = Box(Bone, 4, Bone, 1, 14, 9);
        var focus = Box(Colors.Transparent, 5, Lure, 2); focus.ExpandMarginLeft = focus.ExpandMarginRight = focus.ExpandMarginTop = focus.ExpandMarginBottom = 2; focus.DrawCenter = false;
        t.SetStylebox("normal", "Button", no); t.SetStylebox("hover", "Button", hov); t.SetStylebox("pressed", "Button", on); t.SetStylebox("hover_pressed", "Button", on); t.SetStylebox("focus", "Button", focus); t.SetStylebox("disabled", "Button", no);
        t.SetFont("font", "Button", Font(750)); t.SetFontSize("font_size", "Button", 15);
        t.SetColor("font_color", "Button", new Color(Bone, 0.86f)); t.SetColor("font_hover_color", "Button", Colors.White); t.SetColor("font_focus_color", "Button", Colors.White); t.SetColor("font_pressed_color", "Button", Ink); t.SetColor("font_hover_pressed_color", "Button", Ink); t.SetColor("font_disabled_color", "Button", new Color(Bone, 0.3f));
        var track = Box(new Color(Bone, 0.2f), 2); track.ContentMarginTop = track.ContentMarginBottom = 2; var fill = Box(Lure, 2); fill.ContentMarginTop = fill.ContentMarginBottom = 2;
        t.SetStylebox("slider", "HSlider", track); t.SetStylebox("grabber_area", "HSlider", fill); t.SetStylebox("grabber_area_highlight", "HSlider", fill); t.SetStylebox("focus", "HSlider", focus);
        var g = Dot(18); t.SetIcon("grabber", "HSlider", g); t.SetIcon("grabber_highlight", "HSlider", g); t.SetConstant("center_grabber", "HSlider", 0);
        var bar = Box(Colors.Transparent, 2); bar.ContentMarginLeft = bar.ContentMarginRight = 3; var grab = Box(new Color(Bone, 0.3f), 3);
        t.SetStylebox("scroll", "VScrollBar", bar); foreach (var s in new[] { "grabber", "grabber_highlight", "grabber_pressed" }) t.SetStylebox(s, "VScrollBar", grab);
        return t;
    }

    static Texture2D Dot(int d)
    {
        int n = d * 3; var im = Image.CreateEmpty(n, n, false, Image.Format.Rgba8); float r = n / 2f;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) im.SetPixel(x, y, new Color(Lure, Mathf.Clamp(r - new Vector2(x + 0.5f - r, y + 0.5f - r).Length(), 0, 1)));
        var t = ImageTexture.CreateFromImage(im); t.SetSizeOverride(new Vector2I(d, d)); return t;
    }

    public static T Named<T>(this T c, string n) where T : Node { c.Name = n; return c; }
    public static T Add<T>(this Node p, T c) where T : Node { p.AddChild(c); return c; }
}

/// <summary>A big word of a list, with the lure's light beside the one under the cursor or the focus.</summary>
public partial class MenuItem : Button
{
    readonly string sub; float lit; int size, small = 14; readonly int full; StyleBoxEmpty pad;
    public MenuItem() { }
    public MenuItem(string word, int size = 30, string sub = "")
    {
        this.sub = sub; this.size = full = size; Text = word.ToUpper(); Alignment = HorizontalAlignment.Left; Flat = false; MouseDefaultCursorShape = CursorShape.PointingHand;
        var e = new StyleBoxEmpty { ContentMarginLeft = 26, ContentMarginRight = 8, ContentMarginTop = 2, ContentMarginBottom = sub.Length > 0 ? 24 : 2 };
        pad = e; foreach (var s in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" }) AddThemeStyleboxOverride(s, e);
        AddThemeFontOverride("font", UiStyle.Font(900)); AddThemeFontSizeOverride("font_size", size); AddThemeColorOverride("font_color", UiStyle.Bone); AddThemeColorOverride("font_pressed_color", Colors.White);
        MouseEntered += () => GrabFocus();   // one light, never two: the mouse moves the focus
    }
    /// <summary>In a window too low for the whole list every item is drawn so much smaller (0.55 to 1).</summary>
    public void Shrink(float f) { size = Mathf.Max(13, (int)(full * f)); small = f > 0.95f ? 14 : f > 0.75f ? 13 : 12; AddThemeFontSizeOverride("font_size", size); pad.ContentMarginTop = f > 0.95f ? 2 : 0; pad.ContentMarginBottom = sub.Length > 0 ? small + (f > 0.95f ? 10 : f > 0.75f ? 7 : 4) : pad.ContentMarginTop; UpdateMinimumSize(); QueueRedraw(); }
    public override void _Process(double dt) { float to = HasFocus() || IsHovered() ? 1 : 0; if (lit == to) return; lit = Mathf.MoveToward(lit, to, (float)dt * 6); QueueRedraw(); }
    public override void _Draw()
    {
        if (sub.Length > 0) DrawString(UiStyle.Font(600), new Vector2(26, Size.Y - (small < 14 ? 4 : 8)), sub, HorizontalAlignment.Left, -1, small, UiStyle.Dim);
        if (lit <= 0) return; float y = (Size.Y - (sub.Length > 0 ? 22 : 0)) / 2; var c = new Vector2(9, y);
        for (int i = 6; i > 0; i--) DrawCircle(c, 4 + i * 2.2f * lit, new Color(UiStyle.Lure, 0.09f * lit), true, -1, true);
        DrawCircle(c, 4.5f * lit, new Color("effdff"), true, -1, true);
    }
}

/// <summary>A row of buttons of which one is chosen.</summary>
public partial class Choice : HBoxContainer
{
    public System.Action<string> Picked; public string Value { get; private set; }
    public Choice() { }
    public Choice((string v, string t)[] opts, string value, System.Action<string> picked = null)
    {
        AddThemeConstantOverride("separation", 6); SizeFlagsHorizontal = SizeFlags.ExpandFill; Picked = picked; Value = value; var g = new ButtonGroup();
        foreach (var (v, t) in opts)
        {
            var b = new Button { Text = t, ToggleMode = true, ButtonGroup = g, ButtonPressed = v == value, SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = "o_" + v.Replace('.', '_') };
            b.Pressed += () => { Value = v; Picked?.Invoke(v); }; AddChild(b);
        }
        Land(this);
    }
    /// <summary>Whoever comes into a row of choices with the arrows or the gamepad lands on what is chosen, not on what lies nearest; inside the row the light goes from one to the next.</summary>
    public static void Land(Container row)
    {
        ulong left = ulong.MaxValue; foreach (var n in row.GetChildren()) if (n is Button b)
            {
                b.FocusExited += () => left = Engine.GetProcessFrames(); b.FocusEntered += () =>
                {
                    if (left == Engine.GetProcessFrames() || b.ButtonPressed || Input.IsMouseButtonPressed(MouseButton.Left)) return; foreach (var m in row.GetChildren()) if (m is Button { ButtonPressed: true } on) { left = Engine.GetProcessFrames(); Callable.From(() => { if (IsInstanceValid(on) && on.IsInsideTree()) on.GrabFocus(); }).CallDeferred(); return; }
                };
            }
    }
}

/// <summary>One line of a long list of choices: the name on the left, the value between two arrows on the right. Left and right change it, a click on the arrows too, and Enter goes on to the next value.</summary>
public partial class Stepper : Button
{
    readonly string label, hint; readonly int n; int at; readonly System.Func<int, string> say; readonly System.Action<int> pick; bool mine, locked; const float Wide = 210;
    /// <summary>A portrait beside the value ("": a question mark), or null.</summary>
    public System.Func<int, string> Face; /// <summary>Chosen by the player, not the usual value.</summary>
    public bool Mine { set { mine = value; QueueRedraw(); } } public bool Locked { set { locked = value; Disabled = value; QueueRedraw(); } }
    public int At => at; public void Show(int i) { at = i; QueueRedraw(); }
    public Stepper() { }
    public Stepper(string label, int n, int at, System.Func<int, string> say, System.Action<int> pick, string hint = "") { this.label = label; this.n = n; this.at = at; this.say = say; this.pick = pick; this.hint = hint; SizeFlagsHorizontal = SizeFlags.ExpandFill; CustomMinimumSize = new Vector2(0, hint.Length > 0 ? 52 : 36); var e = new StyleBoxEmpty(); foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" }) AddThemeStyleboxOverride(s, e); MouseEntered += QueueRedraw; MouseExited += QueueRedraw; }
    void Go(int d) { if (locked) return; at = (at + d + n) % n; pick(at); QueueRedraw(); }
    public override void _GuiInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_left", true)) { Go(-1); AcceptEvent(); } else if (e.IsActionPressed("ui_right", true)) { Go(1); AcceptEvent(); } else if (e.IsActionPressed("ui_accept")) { Go(1); AcceptEvent(); }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) { GrabFocus(); Go(b.Position.X > Size.X - Wide && b.Position.X < Size.X - Wide / 2 ? -1 : 1); AcceptEvent(); }
    }
    public override void _Draw()
    {
        float x0 = Size.X - Wide, k = locked ? 0.35f : 1; var f = UiStyle.Font(650); bool here = HasFocus() || IsHovered(); DrawString(f, new Vector2(4, 24), label, HorizontalAlignment.Left, x0 - 8, 15, new Color(UiStyle.Bone, 0.88f * k)); if (hint.Length > 0) DrawString(UiStyle.Font(600), new Vector2(4, 43), hint, HorizontalAlignment.Left, Size.X - 8, 12, new Color(UiStyle.Dim, 0.62f * k));
        DrawStyleBox(UiStyle.Box(new Color(UiStyle.Bone, here ? 0.11f : 0.05f), 4, mine ? new Color(UiStyle.Lure, 0.7f) : UiStyle.Faint), new Rect2(x0, 3, Wide, 30)); var c = new Color(here ? UiStyle.Lure : UiStyle.Bone, (here ? 1 : 0.6f) * k); DrawString(UiStyle.Font(900), new Vector2(x0 + 10, 25), "\u2039", HorizontalAlignment.Left, -1, 20, c); DrawString(UiStyle.Font(900), new Vector2(Size.X - 17, 25), "\u203a", HorizontalAlignment.Left, -1, 20, c);
        string t = say(at); float left = x0 + 24, wide = Wide - 48; if (Face != null) { string who = Face(at); if (who.Length > 0) DrawTextureRect(UiStyle.Portrait(who), new Rect2(x0 + 26, 4, 28, 28), false); left += 26; wide -= 26; } int size = 15; while (size > 11 && UiStyle.Font(750).GetStringSize(t, HorizontalAlignment.Left, -1, size).X > wide) size--; DrawString(UiStyle.Font(750), new Vector2(left, 23), t, HorizontalAlignment.Center, wide, size, new Color(mine ? Colors.White : UiStyle.Bone, k));
    }
}

/// <summary>The content of a page: it comes in from the side it was opened from, a short way and quickly, and out of the other one on the way back. Nothing moves with "less motion".</summary>
public partial class Gliding : VBoxContainer
{
    float left; int way; const float Time = 0.17f, Far = 34;
    public void Glide(int way) { this.way = way; left = UiSettings.LessMotion || !IsInsideTree() ? 0 : 1; Place(); }
    public override void _Process(double dt) { if (left <= 0) return; left = Mathf.MoveToward(left, 0, (float)dt / Time); Place(); }
    public override void _Notification(int what) { if (what == NotificationSortChildren && left > 0) CallDeferred(MethodName.Place); }
    void Place() { float e = left * left; Position = new Vector2(way * Far * e, Position.Y); Modulate = new Color(1, 1, 1, 1 - 0.9f * left); }
}
