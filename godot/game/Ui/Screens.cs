using Godot;
using System;
using System.Collections.Generic;
using Deepmaw.Core;

namespace Deepmaw.Ui;

/// <summary>What stands on the set-up screen; Make turns it into the MatchSetup the rules read.</summary>
sealed class Picks
{
    public GameMode Mode; public string Hero = "deepmaw", Rival, Difficulty = "normal", Mood = "sunset", Weather = "clear"; public int Rivals = 1, Minutes = 8; public float Height = 2.5f;
    static readonly string[] All = { "deepmaw", "gormaul", "skritch", "ferrox" };
    static T Of<T>(string s) where T : struct, Enum => Enum.Parse<T>(s, true);
    public MatchSetup Make()
    {
        var m = new MatchSetup { Mode = Mode, Hero = Of<Species>(Hero), Difficulty = Of<Difficulty>(Difficulty), Hour = Mood == "day" ? 13 : Mood == "night" ? 23 : 18, Weather = Of<Weather>(Weather), StartHeight = Height, TimeLimit = Minutes * 60, Seed = GD.Randi() };
        var others = new List<string>(All); others.Remove(Hero); if (Mode == GameMode.Duel) m.Rivals.Add(new(Of<Species>(Rival ?? others[(int)(GD.Randi() % 3)]), m.Difficulty)); else if (Mode == GameMode.FreePlay) for (int i = 0; i < Rivals; i++) m.Rivals.Add(new(Of<Species>(others[i % 3]), m.Difficulty)); return m;
    }
}

/// <summary>A screen with the column on the left: title, back, content. Title screen and pause menu are both made of it.</summary>
public abstract partial class ColumnScreen : Control
{
    protected VBoxContainer Col, Body; protected Label Head; protected TextureRect Logo; Button back; readonly Stack<(Action show, int focus)> path = new(); Action now; protected bool Open => Visible;
    protected SettingsPanel Settings; TextureRect shade; protected Control gapTop;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); var g = new Gradient(); g.SetColor(0, new Color(0, 0.015f, 0.025f, 0.92f)); g.SetColor(1, new Color(0, 0.015f, 0.025f, 0)); g.AddPoint(0.42f, new Color(0, 0.015f, 0.025f, 0.6f));
        shade = this.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 4 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Stop }); shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); shade.AnchorRight = 0.72f;
        Col = this.Add(new VBoxContainer { AnchorBottom = 1, OffsetLeft = 72, OffsetRight = 72 + 470, OffsetTop = 34, OffsetBottom = -30 }); Col.AddThemeConstantOverride("separation", 0);
        Logo = Col.Add(new TextureRect { Texture = UiStyle.Icon("logo"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspect, TextureFilter = TextureFilterEnum.LinearWithMipmaps, CustomMinimumSize = new Vector2(420, 132) });
        var top = Col.Add(new HBoxContainer()); top.AddThemeConstantOverride("separation", 16); back = top.Add(new Button { Text = "\u2039  Back", Name = "back", SizeFlagsVertical = SizeFlags.ShrinkCenter }); back.Pressed += () => Back(); Head = top.Add(UiStyle.Text("", 32, 900)); Col.Add(new Control { CustomMinimumSize = new Vector2(0, 16) }); gapTop = new Control { CustomMinimumSize = new Vector2(0, 14) }; Col.AddChild(gapTop); Col.MoveChild(gapTop, 1);
        Body = Col.Add(new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }); Body.AddThemeConstantOverride("separation", 12);
    }
    /// <summary>Shows a page; the way back remembers which item was used.</summary>
    protected void Go(Action show) { path.Push((now, FocusIndex())); Show(show); }
    void Show(Action show, int focus = -1)
    {
        now = show; foreach (var c in Body.GetChildren()) { Body.RemoveChild(c); c.QueueFree(); } Settings = null; back.Visible = path.Count > 0; back.GetParent<Control>().Visible = true; show(); var f = Items(Body); if (Settings != null) Settings.FocusFirst(); else if (f.Count > 0) f[focus >= 0 && focus < f.Count ? focus : 0].GrabFocus();
    }
    public bool Back() { if (path.Count == 0) return false; var (s, i) = path.Pop(); Show(s, i); return true; }
    protected void Root(Action show) { path.Clear(); Show(show); }
    int FocusIndex() => Items(Body).FindIndex(c => c.HasFocus());
    protected static List<Control> Items(Node n) { var l = new List<Control>(); foreach (var c in n.GetChildren()) { if (c is Control { FocusMode: FocusModeEnum.All, Visible: true } k) l.Add(k); l.AddRange(Items(c)); } return l; }
    protected void Title(string t, bool logo = false) { Head.Text = t.ToUpper(); Head.Visible = t.Length > 0; Logo.CustomMinimumSize = logo ? new Vector2(420, 132) : GetViewportRect().Size.Y < 820 ? new Vector2(200, 63) : new Vector2(300, 94); }
    protected void Item(string word, Action act, int size = 30, string sub = "") { var b = Body.Add(new MenuItem(word, size, sub)); b.Name = word.Replace(' ', '_'); b.Pressed += act; }
    protected void ShowSettings() { Title("Settings"); Settings = Body.Add(new SettingsPanel()); }
    protected void ShowHowTo()
    {
        Title("How to play"); void P(string h, string t) { var r = Body.Add(new HBoxContainer()); r.AddThemeConstantOverride("separation", 16); var l = r.Add(UiStyle.Text(h, 18, 900, Colors.White)); l.CustomMinimumSize = new Vector2(78, 0); l.SizeFlagsVertical = SizeFlags.ShrinkBegin; r.Add(UiStyle.Text(t, 16, 600, new Color(UiStyle.Bone, 0.88f), true)); }
        P("Eat", "Touch anything smaller than you to eat it, and you grow. Bite what is too big to swallow."); P("Grow", $"You change shape at {UiSettings.Length(5)}, {UiSettings.Length(13)} and {UiSettings.Length(30)}. The bigger you are, the bigger your food."); P("Powers", "Food fills your claws. Creatures: Atomic Breath. Vehicles: Dash. Buildings: Stomp. Electric things: Heat Ray. Army: Tail Sweep."); P("Rivals", "1.3 times bigger swallows the other. A fang on its picture: you can. A skull: it can, so run."); P("Dive", $"Under water nobody on land sees you. {UiSettings.Label("dive")} to dive, hold it to sink, {UiSettings.Label("stomp")} to rise.");
    }
    public override void _UnhandledInput(InputEvent e) { if (!Visible || !IsVisibleInTree()) return; if (e.IsActionPressed("ui_cancel") && Settings?.Waiting != true && Back()) GetViewport().SetInputAsHandled(); }
}

/// <summary>Title screen: Hunt, Settings, How to play, Quit. The game draws what is behind it.</summary>
public partial class TitleScreen : ColumnScreen
{
    public Action<MatchSetup> Start; public Action Quit; readonly Picks m = new();
    /// <summary>The story comes later in the port: its item is shown only when the game can start it.</summary>
    public Action Story; public string StoryLine = "";
    public override void _Ready() { base._Ready(); Home(); }
    public void Home() => Root(() =>
    {
        Title("", true); Body.AddThemeConstantOverride("separation", 8); if (Story != null) Item("Story", Story, 66, StoryLine); Item("Hunt", () => Go(Modes), Story != null ? 46 : 66, "Duel, Feast, Free Play"); Item("Settings", () => Go(ShowSettings), 24); Item("How to play", () => Go(ShowHowTo), 24); Item("Quit", () => Quit?.Invoke(), 24);
    });
    void Modes() { Title("Hunt"); Item("Duel", () => Setup(GameMode.Duel, "Duel"), 34, "Outgrow one rival and swallow it before it swallows you"); Item("Feast", () => Setup(GameMode.Feast, "Feast"), 34, "No rivals. Eat as much as you can before the clock runs out"); Item("Free Play", () => Setup(GameMode.FreePlay, "Free Play"), 34, "Choose the rivals, their number and your size"); }
    public void OpenSettings(int page = 0) { Go(ShowSettings); Settings.Open(page); Settings.FocusFirst(); }
    public void OpenSetup(GameMode mode, string name) => Setup(mode, name);
    public void OpenHowTo() => Go(ShowHowTo);
    void Setup(GameMode mode, string name) => Go(() =>
    {
        m.Mode = mode; Title(name); var sc = Body.Add(new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }); var pad = sc.Add(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); foreach (var s in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride("margin_" + s, 4); var v = pad.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", GetViewportRect().Size.Y < 820 ? 11 : 15); VBoxContainer to = v;
        void F(string label, Control c) { var f = to.Add(new VBoxContainer()); f.AddThemeConstantOverride("separation", 6); f.Add(UiStyle.Text(label, 14, 750, UiStyle.Dim)); f.Add(c); }
        F("Your monster", new Faces(false, m.Hero, x => m.Hero = x)); if (mode == GameMode.Duel) F("Rival", new Faces(true, m.Rival ?? "", x => m.Rival = x == "" ? null : x)); if (mode == GameMode.FreePlay) F("Rivals", new Choice(new[] { ("0", "0"), ("1", "1"), ("2", "2"), ("3", "3") }, $"{m.Rivals}", x => m.Rivals = int.Parse(x))); if (mode != GameMode.Feast) F("Difficulty", new Choice(new[] { ("easy", "Easy"), ("normal", "Normal"), ("hard", "Hard"), ("brutal", "Brutal") }, m.Difficulty, x => m.Difficulty = x)); F("Time of day", new Choice(new[] { ("day", "Day"), ("sunset", "Sunset"), ("night", "Night") }, m.Mood, x => m.Mood = x));
        var more = v.Add(new Button { Text = "More options", SizeFlagsHorizontal = SizeFlags.ShrinkBegin, Name = "more" }); var adv = v.Add(new VBoxContainer { Visible = false }); adv.AddThemeConstantOverride("separation", 15); more.Pressed += () => { adv.Visible = !adv.Visible; more.Text = adv.Visible ? "Fewer options" : "More options"; }; to = adv;
        F("Weather", new Choice(new[] { ("clear", "Clear"), ("rain", "Rain"), ("storm", "Storm"), ("mist", "Mist") }, m.Weather, x => m.Weather = x)); F("Starting size", new Choice(new[] { ("0.23", UiSettings.Length(0.23f)), ("2.5", UiSettings.Length(2.5f)), ("5", UiSettings.Length(5)), ("11", UiSettings.Length(11)) }, m.Height.ToString(System.Globalization.CultureInfo.InvariantCulture), x => m.Height = float.Parse(x, System.Globalization.CultureInfo.InvariantCulture))); F("Match length", new Choice(new[] { ("5", "5:00"), ("8", "8:00"), ("20", "20:00"), ("0", "No limit") }, $"{m.Minutes}", x => m.Minutes = int.Parse(x)));
        var go = Body.Add(new Button { Text = "START", Name = "start", CustomMinimumSize = new Vector2(0, 54) }); var on = UiStyle.Box(UiStyle.Bone, 3); go.AddThemeStyleboxOverride("normal", on); go.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); go.AddThemeFontOverride("font", UiStyle.Font(900)); go.AddThemeFontSizeOverride("font_size", 20); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) go.AddThemeColorOverride(c, UiStyle.Ink); go.Pressed += () => Start?.Invoke(m.Make());
    });
}

/// <summary>Pictures to choose a monster from.</summary>
public partial class Faces : HBoxContainer
{
    public Faces() { }
    public Faces(bool chance, string now, Action<string> pick)
    {
        AddThemeConstantOverride("separation", 6); var g = new ButtonGroup(); var l = new List<string> { "deepmaw", "gormaul", "skritch", "ferrox" }; if (chance) l.Insert(0, "");
        foreach (var s in l)
        {
            var b = this.Add(new Button { ToggleMode = true, ButtonGroup = g, ButtonPressed = s == now, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 98), Name = "m_" + (s == "" ? "random" : s), TooltipText = "" }); b.Pressed += () => pick(s);
            var paint = b.Add(new Block { MouseFilter = MouseFilterEnum.Ignore }); paint.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); paint.Paint = p => { var c = new Vector2(p.Size.X / 2, 39); p.Disc(c, 33, new Color("0b2630")); if (s == "") p.Say("?", c.X, c.Y + 13, 36, 900, UiStyle.Lure, 0); else p.Face(UiStyle.Portrait(s), c, 33, Colors.White); p.Say(s == "" ? "Random" : char.ToUpper(s[0]) + s[1..], c.X, 90, 13, 800, b.ButtonPressed ? UiStyle.Ink : UiStyle.Bone, 0); }; b.Toggled += _ => paint.QueueRedraw();
        }
    }
}

/// <summary>Pause: the same list over the stopped game.</summary>
public partial class PauseScreen : ColumnScreen
{
    public Action Resume, Restart, Quit; public string Line = "";
    public void Home() => Root(() =>
    {
        Title("Paused"); Logo.Visible = false; Body.AddThemeConstantOverride("separation", 6); Body.Add(UiStyle.Text(Line, 15, 650, UiStyle.Dim)); Body.Add(new Control { CustomMinimumSize = new Vector2(0, 8) }); Item("Resume", () => Resume?.Invoke()); Item("Restart", () => Restart?.Invoke()); Item("Settings", () => Go(ShowSettings)); Item("How to play", () => Go(ShowHowTo)); Item("Quit to menu", () => Quit?.Invoke());
    });
    public override void _Ready() { base._Ready(); Col.OffsetTop = 150; Home(); }
    public void OpenSettings(int page = 0) { Go(ShowSettings); Settings.Open(page); Settings.FocusFirst(); }
}

public sealed class EndResult { public string Title = "Victory", Line = ""; public bool Won = true; public float HeightM; public int Eaten; public string Time = ""; public List<(string, string)> More = new(); public string Score = ""; public bool Best; public int Stars; }

/// <summary>The end of a match: the result, three big numbers, the rest small.</summary>
public partial class EndScreen : Control
{
    public Action Again, Menu; double age; Button first;
    public void Show(EndResult r)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); foreach (var c in GetChildren()) c.QueueFree(); this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0.62f) }).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(720, 0) }); p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.95f), 4, UiStyle.Faint, 1, 40, 32)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", 12);
        v.Add(UiStyle.Text(r.Title.ToUpper(), 60, 900, r.Won ? UiStyle.Gold : UiStyle.Red)); if (r.Line.Length > 0) v.Add(UiStyle.Text(r.Line, 19, 650, UiStyle.Bone, true)); if (r.Stars > 0) { var st = v.Add(new Block { CustomMinimumSize = new Vector2(0, 40) }); int k = r.Stars; st.Paint = b => { for (int i = 0; i < 3; i++) b.Star(new Vector2(18 + i * 44, 20), 18, i < k ? UiStyle.Gold : UiStyle.Faint); }; } var big = v.Add(new HBoxContainer()); foreach (var (n, t) in new[] { ("Final height", UiSettings.Length(r.HeightM)), ("Things eaten", $"{r.Eaten:N0}"), ("Time", r.Time) }) { var c = big.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); c.AddThemeConstantOverride("separation", 0); c.Add(UiStyle.Text(t, 36, 900, Colors.White)); c.Add(UiStyle.Text(n, 14, 600, UiStyle.Dim)); }
        var g = v.Add(new GridContainer { Columns = 2 }); g.AddThemeConstantOverride("h_separation", 34); g.AddThemeConstantOverride("v_separation", 8); void Line(Node to, string a, string b, int size) { var h = to.Add(new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); var l = h.Add(UiStyle.Text(a, 15, 600, UiStyle.Dim)); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; h.Add(UiStyle.Text(b, size, 800, Colors.White)); }
        foreach (var (a, b) in r.More) Line(g, a, b, 16); if (r.Score.Length > 0) { v.Add(new ColorRect { Color = UiStyle.Faint, CustomMinimumSize = new Vector2(0, 1) }); Line(v, r.Best ? "Score, a new best" : "Score", r.Score, 26); }
        var row = v.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 10); first = row.Add(Btn("Play again", true)); first.Pressed += () => { if (age > 0.6) Again?.Invoke(); }; var m = row.Add(Btn("Main menu", false)); m.Pressed += () => { if (age > 0.6) Menu?.Invoke(); }; age = 0; Visible = true; first.CallDeferred(Control.MethodName.GrabFocus);
    }
    /* a key still held from the fight must not press a button: both answer only after 0.6 s */
    public override void _Process(double dt) { if (Visible) age += dt; }
    static Button Btn(string t, bool main) { var b = new Button { Text = t, Name = t.Replace(' ', '_'), SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 52) }; b.AddThemeFontOverride("font", UiStyle.Font(850)); b.AddThemeFontSizeOverride("font_size", 18); if (main) { b.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.Bone, 3)); b.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, UiStyle.Ink); } return b; }
}

/// <summary>Subtitles: who speaks in amber, the words in white on a soft dark field, their size from the settings.</summary>
public partial class Subtitles : RichLine
{
    double left;
    public override void _Ready() { AnchorLeft = AnchorRight = 0.5f; AnchorTop = AnchorBottom = 1; OffsetTop = OffsetBottom = -205; Visible = false; }
    public void Say(string who, string words, double secs) { int s = (int)(20 * UiSettings.Subtitles); Set((who.Length > 0 ? $"^{Clean(who).ToUpper()}^  " : "") + Clean(words), s, 34 * s); left = secs; Visible = words.Length > 0; }
    public override void _Process(double dt) { if (Visible && (left -= dt) <= 0) Visible = false; }
}
