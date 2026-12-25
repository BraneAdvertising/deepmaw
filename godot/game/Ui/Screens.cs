using Godot;
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;

namespace Deepmaw.Ui;

/// <summary>What stands on the set-up screen; Make turns it into the MatchSetup the rules read. One set of choices per mode, kept while the program runs.</summary>
sealed class Picks
{
    public readonly ModeKind Mode; public string Hero = "deepmaw", Rival = "", Level = "Normal", Mood = "sunset", Weather = "Clear"; public int Rivals = 2; public float StartR, Length, Truce, Size = 1, Growth, Appetite; public bool Events = true, Far;
    static readonly string[] All = { "deepmaw", "gormaul", "skritch", "ferrox" };
    static T Of<T>(string s) where T : struct, Enum => Enum.Parse<T>(s, true);
    Setup Defaults(uint seed) => Mode switch { ModeKind.Duel => Core.Modes.Setup.Duel(seed), ModeKind.Feast => Core.Modes.Setup.Feast(seed), ModeKind.Survival => Core.Modes.Setup.Survival(seed), _ => Core.Modes.Setup.Free(seed) };
    public Picks(ModeKind mode) { Mode = mode; var d = Defaults(1); StartR = d.StartR; Length = d.Length; Truce = d.Truce; Growth = d.MonsterGrowth; Far = d.Far; Appetite = d.Appetite; }
    public MatchSetup Make()
    {
        var s = Defaults(GD.Randi()); s.Hero = Of<Species>(Hero); s.StartR = StartR; s.Length = Length; s.Truce = Truce; s.Events = Events; s.Far = Far; s.MonsterGrowth = Growth; s.Appetite = Appetite; s.Rivals.Clear(); var others = new List<string>(All); if (Mode != ModeKind.Survival) others.Remove(Hero); int n = Mode == ModeKind.Survival ? Rivals : Mode == ModeKind.Duel ? 1 : Mode == ModeKind.Free ? Rivals : 0;
        for (int i = 0; i < n; i++) s.Rivals.Add(new RivalSetup { Species = Of<Species>(Mode == ModeKind.Duel && Rival != "" ? Rival : others[(int)((s.Seed + i) % others.Count)]), Level = Of<Level>(Level), Size = Size });
        return new MatchSetup { Rules = s, Hour = Mood == "day" ? 13 : Mood == "night" ? 23 : 17.5f, Weather = Of<Weather>(Weather) };
    }
}

/// <summary>A screen with the column on the left: title, back, content. Title screen and pause menu are both made of it.</summary>
public abstract partial class ColumnScreen : Control
{
    protected VBoxContainer Col, Body; protected Label Head; protected TextureRect Logo; Button back; readonly Stack<(Action show, int focus)> path = new(); Action now; protected bool Open => Visible;
    protected SettingsPanel Settings; TextureRect shade, sheet; protected Control gapTop;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); var g = new Gradient(); g.SetColor(0, new Color(0, 0.015f, 0.025f, 0.92f)); g.SetColor(1, new Color(0, 0.015f, 0.025f, 0)); g.AddPoint(0.42f, new Color(0, 0.015f, 0.025f, 0.6f));
        shade = this.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 4 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Stop }); shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); shade.AnchorRight = 0.72f;
        /* behind an open page darker: text must not stand on a monster */
        var d = new Gradient(); d.SetColor(0, new Color(0, 0.015f, 0.025f, 0.8f)); d.SetColor(1, new Color(0, 0.015f, 0.025f, 0)); d.AddPoint(0.78f, new Color(0, 0.015f, 0.025f, 0.8f)); sheet = this.Add(new TextureRect { Name = "sheet", Texture = new GradientTexture2D { Gradient = d, Width = 256, Height = 4 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore, AnchorBottom = 1, OffsetRight = 720, Visible = false });
        Col = this.Add(new VBoxContainer { AnchorBottom = 1, OffsetLeft = 72, OffsetRight = 72 + 470, OffsetTop = 34, OffsetBottom = -30 }); Col.AddThemeConstantOverride("separation", 0);
        Logo = Col.Add(new TextureRect { Texture = UiStyle.Icon("logo"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspect, TextureFilter = TextureFilterEnum.LinearWithMipmaps, CustomMinimumSize = new Vector2(420, 132) });
        var top = Col.Add(new HBoxContainer()); top.AddThemeConstantOverride("separation", 16); back = top.Add(new Button { Text = "\u2039  Back", Name = "back", SizeFlagsVertical = SizeFlags.ShrinkCenter }); back.Pressed += () => Back(); Head = top.Add(UiStyle.Text("", 32, 900)); Col.Add(new Control { CustomMinimumSize = new Vector2(0, 16) }); gapTop = new Control { CustomMinimumSize = new Vector2(0, 14) }; Col.AddChild(gapTop); Col.MoveChild(gapTop, 1);
        Body = Col.Add(new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }); Body.AddThemeConstantOverride("separation", 12);
    }
    /// <summary>Shows a page; the way back remembers which item was used.</summary>
    protected void Go(Action show) { path.Push((now, FocusIndex())); Show(show); }
    void Show(Action show, int focus = -1)
    {
        now = show; foreach (var c in Body.GetChildren()) { Body.RemoveChild(c); c.QueueFree(); } Settings = null; back.Visible = sheet.Visible = path.Count > 0; back.GetParent<Control>().Visible = true; show(); var f = Items(Body); if (Settings != null) Settings.FocusFirst(); else if (f.Count > 0) f[focus >= 0 && focus < f.Count ? focus : 0].GrabFocus();
    }
    /// <summary>The same page anew, after a choice that changes what stands on it; the light stays.</summary>
    protected void Refresh() => Show(now, FocusIndex());
    public bool Back() { if (path.Count == 0) return false; var (s, i) = path.Pop(); Show(s, i); return true; }
    protected void Root(Action show) { path.Clear(); Show(show); }
    int FocusIndex() => Items(Body).FindIndex(c => c.HasFocus());
    protected static List<Control> Items(Node n) { var l = new List<Control>(); foreach (var c in n.GetChildren()) { if (c is Control { FocusMode: FocusModeEnum.All, Visible: true } k) l.Add(k); l.AddRange(Items(c)); } return l; }
    protected void Title(string t, bool logo = false) { Head.Text = t.ToUpper(); Head.Visible = t.Length > 0; Logo.CustomMinimumSize = logo ? GetViewportRect().Size.Y < 700 ? new Vector2(300, 94) : new Vector2(420, 132) : GetViewportRect().Size.Y < 820 ? new Vector2(200, 63) : new Vector2(300, 94); }
    protected void Item(string word, Action act, int size = 30, string sub = "") { var b = Body.Add(new MenuItem(word, size, sub)); b.Name = word.Replace(' ', '_'); b.Pressed += act; }
    protected void ShowSettings() { Title("Settings"); Settings = Body.Add(new SettingsPanel()); }
    protected void ShowCredits() { Title("Credits"); Body.Add(new CreditsPage { Up = back }); }
    protected void ShowHowTo()
    {
        Title("How to play"); bool low = GetViewportRect().Size.Y < 700; /* a small window: a size smaller, or the last lines lie outside */ if (low) Body.AddThemeConstantOverride("separation", 4); else Body.AddThemeConstantOverride("separation", 12); void P(string h, string t) { var r = Body.Add(new HBoxContainer()); r.AddThemeConstantOverride("separation", 16); var l = r.Add(UiStyle.Text(h, low ? 15 : 18, 900, Colors.White)); l.CustomMinimumSize = new Vector2(78, 0); l.SizeFlagsVertical = SizeFlags.ShrinkBegin; r.Add(UiStyle.Text(t, low ? 13 : 16, 600, new Color(UiStyle.Bone, 0.88f), true)); }
        P("Eat", "Touch things up to half your size to eat them and grow. Bite whatever is too big to eat."); P("Grow", $"You change shape at {UiSettings.Length(4)}, {UiSettings.Length(14)} and {UiSettings.Length(39)}. The bigger you are, the bigger your food."); P("Powers", "Eat the food named under a slot, then grow to the size shown: that unlocks it. Creatures: Atomic Breath. Vehicles: Dash. Buildings: Stomp. Streetlights: Heat Ray. Army: Tail Sweep."); P("Rivals", "1.3 times bigger swallows the other. A fang on its picture: you can. A skull: it can, so run."); P("Fight", $"{UiSettings.Label("guard")} guards: hold it to step back or aside without turning your back; standing still it halves a hit. In a rival's jaws, press {UiSettings.Label("bite")} again and again."); P("On foot", $"{UiSettings.Label("sweep")} use, {UiSettings.Label("atomic")} flare, {UiSettings.Label("dive")} crouch, {UiSettings.Label("jump")} leap, {UiSettings.Label("run")} sprint."); P("Dive", $"Hold {UiSettings.Label("dive")} in deep water: under it nobody on land sees you. Let go and you rise. Hold {UiSettings.Label("jump")} down there and you shoot up and leap out of the sea.");
    }
    public override void _UnhandledInput(InputEvent e) { if (!Visible || !IsVisibleInTree()) return; if (e.IsActionPressed("ui_cancel") && Settings?.Waiting != true && Back()) GetViewport().SetInputAsHandled(); }
}

/// <summary>Title screen: Hunt, Settings, How to play, Quit. The game draws what is behind it.</summary>
public partial class TitleScreen : ColumnScreen
{
    public Action<MatchSetup> Start; public Action Quit; readonly Dictionary<ModeKind, Picks> picks = new();
    /// <summary>Starts a chapter by its id, from its checkpoint or from its beginning. The item is shown when this is set and a chapter can be played (StoryMap, Chapter.Ready), or with AllChapters (demo).</summary>
    public Action<string, bool> Story; public bool AllChapters;
    /// <summary>The save; the demo puts one of its own here, which is never written.</summary>
    public Profile Mine; Profile Now => Mine ?? Progress.Keep.Now; void Keep() { if (Mine == null) Progress.Keep.Save(); } bool Can(Chapter c) => AllChapters || c.Ready;
    /// <summary>Online: "host" or an address, the monster, the host's choice; null = the item is not shown. LeftTogether: the player went away from that page.</summary>
    public Action<string, string, Deepmaw.Net.PartySetup> Together; public Action LeftTogether;
    public override void _Ready() { base._Ready(); Home(); }
    public void Home() => Root(() =>
    {
        Title("", true); bool tight = GetViewportRect().Size.Y < 700; int big = tight ? 40 : 66, mid = tight ? 32 : 46, small = tight ? 19 : 24; Body.AddThemeConstantOverride("separation", tight ? 1 : 8); bool story = Story != null && Array.Exists(StoryMap.Chapters, Can); if (story) { var c = StoryMap.Current(Now); Item("Story", () => Go(StoryPage), big, Now.Done.Count > 0 ? $"Chapter {c.N}: {c.Title}" : "Thirteen chapters, from the shallows to the end of everything"); } Item("Hunt", () => Go(Modes), story ? mid : big, "Duel, Feast, Free Play, Survival"); if (Together != null) Item("Together", OpenTogether, mid, "Two to four players, each on their own computer"); Item("Settings", () => Go(ShowSettings), small); Item("How to play", () => Go(ShowHowTo), small); Item("Credits", () => Go(ShowCredits), small); Item("Quit", () => Quit?.Invoke(), small); if (Mine == null && !Progress.Keep.Safe) Body.Add(UiStyle.Text(Progress.Keep.Other ? "The game is open a second time. This copy does not save your progress." : "Your progress cannot be saved: the disk is full or write-protected.", 15, 700, UiStyle.Amber, true));
    });
    void Modes() { Title("Hunt"); Item("Duel", () => Setup(ModeKind.Duel, "Duel"), 34, "Outgrow one rival and swallow it before it swallows you"); Item("Feast", () => Setup(ModeKind.Feast, "Feast"), 34, "No rivals. Eat as much as you can before the clock runs out"); Item("Free Play", () => Setup(ModeKind.Free, "Free Play"), 34, "Choose your rivals. Grow until you are a star"); Item("Survival", () => Setup(ModeKind.Survival, "Survival"), 34, "You are a person in the street. Stay out of sight until the helicopter comes"); }
    public void OpenSettings(int page = 0) { Go(ShowSettings); Settings.Open(page); Settings.FocusFirst(); }
    public void OpenSetup(ModeKind mode, string name) => Setup(mode, name);
    public void OpenHowTo() => Go(ShowHowTo); public void OpenCredits() => Go(ShowCredits);
    public void OpenStory() => Go(StoryPage);
    static Button Main(string t, string name) { var b = new Button { Text = t, Name = name, CustomMinimumSize = new Vector2(0, 54) }; b.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.Bone, 3)); b.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); b.AddThemeFontOverride("font", UiStyle.Font(900)); b.AddThemeFontSizeOverride("font_size", 20); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, UiStyle.Ink); return b; }
    internal static VBoxContainer Scroll(Node to) { var sc = to.Add(new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }); var pad = sc.Add(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); foreach (var s in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride("margin_" + s, 4); var v = pad.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", 6); return v; }

    // ---- the story: continue on top, every chapter below it
    async void Seen(Control line, ScrollContainer list) { for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (IsInstanceValid(line) && IsInstanceValid(list) && line.IsInsideTree()) list.EnsureControlVisible(line); }
    void StoryPage()
    {
        var p = Now; var now = StoryMap.Current(p); bool begun = p.Done.Count > 0, all = Array.TrueForAll(StoryMap.Chapters, c => p.Done.Contains(c.Id)); Title("Story"); var go = Body.Add(Main(!Can(now) ? "COMING LATER" : all ? $"AGAIN: {now.N}. {now.Title}" : begun ? $"CONTINUE: {now.N}. {now.Title}" : "START CHAPTER 1", "continue")); go.Disabled = !Can(now); var ck = p.Check?.Chapter == now.Id ? p.Check : null; go.Pressed += () => Story?.Invoke(now.Id, true); if (ck != null) go.Text = $"CONTINUE: {now.N}. {now.Title}"; Body.Add(UiStyle.Text(ck != null ? $"Checkpoint: {ck.Name}, {UiSettings.Length((float)ck.Hero.HeightM)}" : all ? "The story is told. Every chapter can be played again." : now.Aim, 16, 650, UiStyle.Bone, true));
        var f = Body.Add(new VBoxContainer()); f.AddThemeConstantOverride("separation", 6); f.Add(UiStyle.Text("Difficulty", 14, 750, UiStyle.Dim)); f.Add(new Choice(new[] { ("Easy", "Easy"), ("Normal", "Normal"), ("Hard", "Hard") }, p.StoryLevel.ToString(), x => { p.StoryLevel = Enum.Parse<Level>(x); Keep(); }));
        var v = Scroll(Body); int act = 0; Control here = null; foreach (var c in StoryMap.Chapters) { if (c.Act != act) { act = c.Act; var t = StoryMap.Acts[act - 1]; var h = UiStyle.Text(t[0] + t[1..].ToLower(), 14, 750, UiStyle.Amber); h.CustomMinimumSize = new Vector2(0, 24); h.VerticalAlignment = VerticalAlignment.Bottom; v.Add(h); } var line = v.Add(new ChapterRow(c, StoryMap.Of(p, c), Can(c), () => Story?.Invoke(c.Id, false))); if (c == now) here = line; }
        if (now.N > 3) Seen(here, v.GetParent().GetParent<ScrollContainer>());   /* the list opens where the story stands */
        if (!begun && ck == null) return; var over = Body.Add(new Button { Text = "Start over", Name = "over", SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); bool sure = false; over.Pressed += () => { if (!sure) { sure = true; over.Text = "Press again to lose your place in the story"; return; } Rewards.NewStory(p); p.Check = null; Keep(); Back(); Go(StoryPage); };
    }

    // ---- together: host, matches found in this house, an address
    Deepmaw.Game.Net.LanFinder finder; VBoxContainer found; Label status; int shown = -1; string friendHero = "deepmaw"; readonly Deepmaw.Net.PartySetup party = new() { Kind = Deepmaw.Net.PartyKind.Duel, Players = 2, Hour = 16 }; string typed = "";
    public void OpenTogether() => Go(TogetherPage);
    /// <summary>One line under the page: connecting, or why it did not work.</summary>
    public string TogetherLine => IsInstanceValid(status) ? status.Text : "";
    public void TogetherSays(string s) { if (status != null && IsInstanceValid(status)) { status.Text = s; status.Visible = s.Length > 0; } }
    void TogetherPage()
    {
        Title("Together"); var page = Scroll(Body); page.AddThemeConstantOverride("separation", 9); void H(string t) => page.Add(UiStyle.Text(t, 14, 750, UiStyle.Dim)); H("Your monster"); page.Add(new Faces(false, friendHero, x => friendHero = x)); H("Your name"); var called = page.Add(new LineEdit { Name = "called", PlaceholderText = "Player", Text = UiSettings.Called, MaxLength = Deepmaw.Net.CardText.Most, CustomMinimumSize = new Vector2(0, 46) }); Letters.For(called, this, false); called.TextChanged += t => UiSettings.Set("called", () => UiSettings.Called = Deepmaw.Net.CardText.Clean(t), GetWindow());
        var host = page.Add(Main("HOST A MATCH", "host")); host.Pressed += () => Go(HostPage);
        H("Matches in this house"); found = page.Add(new VBoxContainer()); shown = -1; finder?.Dispose(); finder = new(false); H("Or a friend's address"); var row = page.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 8); var a = row.Add(new LineEdit { Name = "address", PlaceholderText = "192.168.1.20", Text = typed, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 46), MaxLength = 80 }); var join = row.Add(new Button { Text = "Join", Name = "join", CustomMinimumSize = new Vector2(110, 0) });
        Letters.For(a, this, true); void Typed() { typed = a.Text.Trim(); if (typed.Length == 0) { TogetherSays("Type the address your friend sent you."); return; } Join(typed); } a.TextSubmitted += _ => Typed(); join.Pressed += Typed; status = Body.Add(UiStyle.Text("", 16, 750, UiStyle.Amber, true)); status.Visible = false;
    }
    /// <summary>What the host chooses before the match is opened: the friends' computers build the same world from it.</summary>
    void HostPage()
    {
        Title("Host a match"); var page = Scroll(Body); page.AddThemeConstantOverride("separation", 9); void F(string t, (string, string)[] o, string now, Action<string> set) { page.Add(UiStyle.Text(t, 14, 750, UiStyle.Dim)); page.Add(new Choice(o, now, x => { set(x); party.Fit(); CallDeferred(MethodName.RefreshPage); })); } var P = party;
        F("Mode", new[] { ("Duel", "Duel"), ("Feast", "Feast"), ("Free", "Free Play"), ("Last", "Last one"), ("Survive", "Survival"), ("Story", "Story") }, P.Kind.ToString(), x => P.Kind = Enum.Parse<Deepmaw.Net.PartyKind>(x)); page.Add(UiStyle.Text(PartyScreen.About(P.Kind), 15, 600, UiStyle.Bone, true));
        if (P.Kind == Deepmaw.Net.PartyKind.Story) { int at = P.Tale?.Chapter.N ?? Math.Min(Deepmaw.Story.StoryGame.Together, StoryMap.Current(Now).N); void Tell(int n) { var c = StoryMap.Chapters[n - 1]; P.Tale = Deepmaw.Net.StoryStart.Of(Now, c, Now.Check?.Chapter == c.Id ? Now.Check : null); } Tell(at); var open = Array.FindAll(StoryMap.Chapters, c => c.N <= Deepmaw.Story.StoryGame.Together && c.Ready && StoryMap.Of(Now, c) != Place.Locked); for (int from = 0; from < open.Length; from += 5) { var some = open[from..Math.Min(open.Length, from + 5)]; var o = Array.ConvertAll(some, c => ($"{c.N}", $"{c.N}")); if (from == 0) F("Chapter", o, $"{at}", x => Tell(int.Parse(x))); else { var more = page.Add(new Choice(o, $"{at}", x => { Tell(int.Parse(x)); CallDeferred(MethodName.RefreshPage); })); } } page.Add(UiStyle.Text($"{at}. {StoryMap.Chapters[at - 1].Title}: {StoryMap.Chapters[at - 1].Sub}", 15, 750, UiStyle.Bone, true)); page.Add(UiStyle.Text("Your friend plays a DEEPMAW as big as yours.", 15, 600, UiStyle.Dim, true)); }
        if (P.Kind is not (Deepmaw.Net.PartyKind.Duel or Deepmaw.Net.PartyKind.Story)) F("Players", P.Kind == Deepmaw.Net.PartyKind.Last ? new[] { ("3", "3"), ("4", "4") } : new[] { ("2", "2"), ("3", "3"), ("4", "4") }, P.Players.ToString(), x => P.Players = int.Parse(x)); if (P.Kind == Deepmaw.Net.PartyKind.Survive) F("Monsters", new[] { ("1", "1"), ("2", "2"), ("3", "3") }, Math.Clamp(P.Rivals, 1, 3).ToString(), x => P.Rivals = int.Parse(x)); if (P.Kind is Deepmaw.Net.PartyKind.Free or Deepmaw.Net.PartyKind.Last) F("Computer rivals", new[] { ("0", "0"), ("1", "1"), ("2", "2"), ("3", "3") }, P.Rivals.ToString(), x => P.Rivals = int.Parse(x));
        if (P.Kind != Deepmaw.Net.PartyKind.Story) { F("Time of day", new[] { ("13", "Day"), ("17.5", "Sunset"), ("23", "Night") }, P.Hour > 20 ? "23" : P.Hour > 17 ? "17.5" : "13", x => P.Hour = float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); F("Weather", new[] { ("Clear", "Clear"), ("Rain", "Rain"), ("Storm", "Storm"), ("Mist", "Mist") }, P.Weather.ToString(), x => P.Weather = Enum.Parse<Weather>(x)); }
        var go = Body.Add(Main("OPEN THE MATCH", "open")); status = Body.Add(UiStyle.Text("", 16, 750, UiStyle.Amber, true)); status.Visible = false; go.Pressed += () => { TogetherSays("Opening the match\u2026"); Together?.Invoke("host", friendHero, P); };
    }
    public void RefreshPage() => Refresh();
    void Join(string to) { TogetherSays("Connecting\u2026"); Together?.Invoke(to, friendHero, null); }
    public override void _Process(double dt)
    {
        if (finder == null) return; bool here = IsInstanceValid(found) && found.IsInsideTree() && !found.IsQueuedForDeletion(); if (!here || !Visible) { finder.Dispose(); finder = null; if (!here) LeftTogether?.Invoke(); return; }
        finder.Update(dt); if (finder.Matches.Count == shown) return; shown = finder.Matches.Count; foreach (var n in found.GetChildren()) { found.RemoveChild(n); n.QueueFree(); } if (shown == 0) { found.Add(UiStyle.Text("Looking for matches\u2026", 15, 600, new Color(UiStyle.Bone, 0.7f))); return; }
        foreach (var m in finder.Matches.Values) { var b = found.Add(new Button { Text = $"{m.Name}, {m.Players} of {m.Seats} players", CustomMinimumSize = new Vector2(0, 44), Disabled = m.Players >= m.Seats }); b.Pressed += () => Join($"{m.Address}:{m.Port}"); }
    }
    void Setup(ModeKind mode, string name) => Go(() =>
    {
        if (!picks.TryGetValue(mode, out var m)) picks[mode] = m = new Picks(mode); bool low = GetViewportRect().Size.Y < 820; Title(name); if (mode != ModeKind.Survival) Ahead.Want(Enum.Parse<Species>(m.Hero, true));
        var sc = Body.Add(new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }); var pad = sc.Add(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); foreach (var s in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride("margin_" + s, 4);
        var v = pad.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", low ? 11 : 15); VBoxContainer to = v; var inv = System.Globalization.CultureInfo.InvariantCulture;
        void F(string label, Control c) { var f = to.Add(new VBoxContainer()); f.AddThemeConstantOverride("separation", 6); f.Add(UiStyle.Text(label, 14, 750, UiStyle.Dim)); f.Add(c); }
        void N(string label, float now, Action<float> set, params (float v, string t)[] o) { var l = new List<(string, string)>(); string at = ""; float best = float.MaxValue; foreach (var (x, t) in o) { var k = x.ToString(inv); l.Add((k, t)); if (Math.Abs(x - now) < best) { best = Math.Abs(x - now); at = k; } } F(label, new Choice(l.ToArray(), at, x => set(float.Parse(x, inv)))); }
        (float, string) H(float r) => (r, UiSettings.Length(r * Growth.ModelHeight)); bool duel = mode == ModeKind.Duel, free = mode == ModeKind.Free, foot = mode == ModeKind.Survival;
        if (foot) { N("Monsters", m.Rivals, x => m.Rivals = (int)x, (1, "1"), (2, "2"), (3, "3"), (4, "4")); N("Survive for", m.Length, x => m.Length = x, (180, "3:00"), (300, "5:00"), (480, "8:00"), (720, "12:00")); N("Monsters are", m.Appetite, x => m.Appetite = x, (0.25f, "Wary"), (0.55f, "Hungry"), (0.9f, "Relentless")); }
        else F("Your monster", new Faces(false, m.Hero, x => { m.Hero = x; Ahead.Want(Enum.Parse<Species>(x, true)); })); if (duel) F("Rival", new Faces(true, m.Rival, x => { m.Rival = x; if (x != "") Ahead.Want(Enum.Parse<Species>(x, true)); })); if (free) N("Rivals", m.Rivals, x => m.Rivals = (int)x, (0, "0"), (1, "1"), (2, "2"), (3, "3"));
        if (foot) { } else if (mode != ModeKind.Feast) F("Difficulty", new Choice(new[] { ("Easy", "Easy"), ("Normal", "Normal"), ("Hard", "Hard"), ("Brutal", "Brutal") }, m.Level, x => m.Level = x)); else { N("Starting size", m.StartR, x => m.StartR = x, H(0.1f), H(1.1f), H(2.18f), H(5)); N("Match length", m.Length, x => m.Length = x, (300, "5:00"), (600, "10:00"), (1200, "20:00"), (0, "No limit")); }
        F("Time of day", new Choice(new[] { ("day", "Day"), ("sunset", "Sunset"), ("night", "Night") }, m.Mood, x => m.Mood = x));
        var more = v.Add(new Button { Text = "More options", SizeFlagsHorizontal = SizeFlags.ShrinkBegin, Name = "more" }); var adv = v.Add(new VBoxContainer { Visible = false }); adv.AddThemeConstantOverride("separation", 15); more.Pressed += () => { adv.Visible = !adv.Visible; more.Text = adv.Visible ? "Fewer options" : "More options"; }; to = adv;
        F("Weather", new Choice(new[] { ("Clear", "Clear"), ("Rain", "Rain"), ("Storm", "Storm"), ("Mist", "Mist") }, m.Weather, x => m.Weather = x));
        if (foot) { N("Monster size at start", m.StartR, x => m.StartR = x, (0.4f, "Small"), (1.2f, "Your size"), (3, "Big"), (8, "Huge")); N("Monster growth", m.Growth, x => m.Growth = x, (1, "Normal"), (2, "Fast"), (4, "Wild")); }
        else if (mode != ModeKind.Feast)
        {
            if (duel) N("Starting size", m.StartR, x => m.StartR = x, H(1.1f), H(2.18f), H(5), H(20)); else N("Starting size", m.StartR, x => m.StartR = x, H(0.1f), H(1.1f), H(5), H(20)); N("Match length", m.Length, x => m.Length = x, (300, "5:00"), (480, "8:00"), (1800, "30:00"), (0, "No limit"));
            if (duel) N("Fighting starts", m.Truce, x => m.Truce = x, (0, "At once"), (30, "After 0:30"), (120, "After 2:00")); else { N("Fighting starts", m.Truce > 1e9f ? 999 : m.Truce, x => m.Truce = x > 900 ? float.MaxValue : x, (0, "At once"), (30, "0:30"), (120, "2:00"), (999, "Never")); N("Rivals begin", m.Size, x => m.Size = x, (0.5f, "Half my size"), (1, "The same"), (2, "Double")); }
        }
        if (mode is ModeKind.Free or ModeKind.Feast) F("World", new Choice(new[] { ("0", "The city"), ("1", "On to the islands") }, m.Far ? "1" : "0", x => m.Far = x == "1"));
        if (!foot) F("Events", new Choice(new[] { ("1", "On"), ("0", "Off") }, m.Events ? "1" : "0", x => m.Events = x == "1"));
        var go = Body.Add(new Button { Text = "START", Name = "start", CustomMinimumSize = new Vector2(0, 54) }); var on = UiStyle.Box(UiStyle.Bone, 3); go.AddThemeStyleboxOverride("normal", on); go.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); go.AddThemeFontOverride("font", UiStyle.Font(900)); go.AddThemeFontSizeOverride("font_size", 20); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) go.AddThemeColorOverride(c, UiStyle.Ink); go.Pressed += () => Start?.Invoke(m.Make());
    });
}

/// <summary>One chapter in the list: number, name, its line, and whether it is done or still closed.</summary>
public partial class ChapterRow : Button
{
    readonly Chapter c; readonly bool open, done, soon;
    public ChapterRow() { }
    public ChapterRow(Chapter c, Place place, bool can, Action start) { this.c = c; open = place != Place.Locked && can; done = place == Place.Done; soon = !can; Name = "ch_" + c.Id; CustomMinimumSize = new Vector2(0, 52); Disabled = !open; FocusMode = open ? FocusModeEnum.All : FocusModeEnum.None; Pressed += start; }
    public override void _Draw()
    {
        float a = open ? 1 : 0.42f, y = Size.Y / 2; void T(string t, float x, float at, int size, int w, Color k, HorizontalAlignment how = HorizontalAlignment.Left, float wide = -1) => DrawString(UiStyle.Font(w), new Vector2(x, at), t, how, wide, size, new Color(k, k.A * a)); T($"{c.N}", 0, y + 8, 22, 900, UiStyle.Bone, HorizontalAlignment.Center, 48); T(c.Title, 54, y - 2, 17, 850, Colors.White); T(c.Sub, 54, y + 17, 13, 600, UiStyle.Dim);
        if (done) { var m = new Vector2(Size.X - 26, y); DrawPolyline(new[] { m + new Vector2(-7, 0), m + new Vector2(-2, 6), m + new Vector2(8, -6) }, UiStyle.Lure, 3, true); } else if (!open) { if (soon) { T("later", 0, y + 5, 13, 700, UiStyle.Bone, HorizontalAlignment.Right, Size.X - 14); return; } var m = new Vector2(Size.X - 26, y + 3); DrawRect(new Rect2(m - new Vector2(7, 4), new Vector2(14, 11)), new Color(UiStyle.Bone, 0.42f)); DrawArc(m - new Vector2(0, 4), 4.5f, Mathf.Pi, Mathf.Tau, 12, new Color(UiStyle.Bone, 0.42f), 2, true); }
    }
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
        Choice.Land(this);
    }
}

/// <summary>Pause: the same list over the stopped game.</summary>
public partial class PauseScreen : ColumnScreen
{
    /// <summary>Live: a match with other people goes on behind this page and cannot begin again.</summary>
    public Action Resume, Restart, Quit; public string Line = ""; public bool Live;
    /// <summary>What the page "Cheats" acts on, set by the match or the chapter while it runs; null: the page is not there. Cut: the camera jumps to a new size instead of travelling.</summary>
    public Core.Play.Cheats Cheats; public Action Cut; Label cheated;
    public void Home() => Root(() =>
    {
        bool low = GetViewportRect().Size.Y < 700; Col.OffsetTop = low ? 60 : 150; Title(Live ? "Menu" : "Paused"); Logo.Visible = false; Body.AddThemeConstantOverride("separation", low ? 2 : 6); Body.Add(UiStyle.Text(Line, 15, 650, UiStyle.Dim)); Body.Add(new Control { CustomMinimumSize = new Vector2(0, 8) }); Item("Resume", () => Resume?.Invoke()); if (!Live) Item("Restart", () => Restart?.Invoke()); Item("Settings", () => Go(ShowSettings)); Item("How to play", () => Go(ShowHowTo)); if (Core.Play.Cheats.On && Cheats != null && !Live) Item("Cheats", () => Go(ShowCheats)); Item("Credits", () => Go(ShowCredits)); Item(Live ? "Leave the match" : "Quit to menu", () => Quit?.Invoke());
    });
    public void OpenCheats() => Go(ShowCheats);
    void ShowCheats()
    {
        Col.OffsetTop = 60; Title("Cheats"); Body.AddThemeConstantOverride("separation", 8); cheated = Body.Add(UiStyle.Text("For trying things out. A match in which one was used earns nothing.", 15, 700, UiStyle.Amber, true)); cheated.Name = "said"; cheated.CustomMinimumSize = new Vector2(0, 40); var v = TitleScreen.Scroll(Body);
        Button B(HFlowContainer row, string id, string text) { var b = row.Add(new Button { Text = text, Name = "ch_" + id }); b.Pressed += () => { cheated.Text = Cheats.Do(id); Cut?.Invoke(); }; return b; }
        HFlowContainer Row(string head) { v.Add(UiStyle.Text(head, 14, 750, UiStyle.Dim)); var r = v.Add(new HFlowContainer()); r.AddThemeConstantOverride("h_separation", 6); r.AddThemeConstantOverride("v_separation", 6); return r; }
        var size = Row("Jump to size"); foreach (var (id, text, _) in Core.Play.Cheats.Sizes) B(size, id, text);
        var you = Row("You and the match"); foreach (var (id, text) in Core.Play.Cheats.You) { var b = B(you, id, text); if (id != "god") continue; void Word() => b.Text = "God mode: " + (Core.Play.Cheats.God ? "ON" : "OFF"); Word(); b.Pressed += Word; }
        var body = Row("Body"); { var b = B(body, "who", ""); void Word() => b.Text = "Body of: " + (Cheats.OnRival ? "RIVAL" : "YOU"); Word(); b.Pressed += Word; } foreach (var (id, text) in Core.Play.Cheats.Body) B(body, id, text);
        var now = Row("Make it happen"); foreach (var (id, text) in Core.Play.Cheats.Happen) B(now, id, text);
    }
    public override void _Ready() { base._Ready(); Col.OffsetTop = 150; Home(); }
    public void OpenSettings(int page = 0) { Go(ShowSettings); Settings.Open(page); Settings.FocusFirst(); }
}

public sealed class EndResult { public string Title = "Victory", Line = ""; public bool Won = true; public float HeightM; public int Eaten; public string Time = ""; public List<(string, string)> More = new(); public string Score = ""; public bool Best; public int Stars; public List<(string Text, bool Done)> Goals = new();
    /// <summary>Who it was, for the portrait, and what went into it.</summary>
    public string Species = "", Form = ""; public List<(string What, int N)> Ate = new();
    public void Hero(Core.Monster m, string form) { Species = m.Species.ToString().ToLower(); Form = form; string[] w = { "people", "animals", "vehicles", "trees", "army", "storeys", "islands", "worlds" }; for (int i = 0; i < w.Length; i++) if (m.Powers.Menu[i] > 0) Ate.Add((w[i], m.Powers.Menu[i])); }
    /// <summary>The three big numbers; null = height, things eaten, time.</summary>
    public (string, string)[] Big;
    /// <summary>What this match brought that is new, in one line.</summary>
    public string News = "";
    /// <summary>What can be done now, the first one is the likely one; null = play again, main menu.</summary>
    public (string Text, Action Do)[] Buttons; }

/// <summary>The end of a match: the result, three big numbers, the rest small.</summary>
public partial class EndScreen : Control
{
    public Action Again, Menu; double age; Button first;
    public void Show(EndResult r)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); foreach (var c in GetChildren()) c.QueueFree(); this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0.62f) }).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        bool low = GetViewportRect().Size.Y < 700; float f = low ? 0.68f : 1; int gl = low ? 22 : 27;   /* a low window: everything a size smaller, or the buttons lie outside it */
        var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(720, 0) }); p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.95f), 4, UiStyle.Faint, 1, 40, low ? 14 : 32)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", low ? 6 : 12);
        var top = v.Add(new HBoxContainer()); top.AddThemeConstantOverride("separation", 24); var words = top.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center }); if (r.Species.Length > 0) { var who = top.Add(new Block { CustomMinimumSize = new Vector2(170 * f, 176 * f) }); who.Paint = b => { var c = new Vector2(85 * f, 74 * f); b.Disc(c, 74 * f, new Color("050c10")); b.Disc(c, 69 * f, new Color(Hud.SpeciesColour(r.Species), 0.25f)); b.Face(UiStyle.Portrait(r.Species), c, 69 * f, Colors.White); b.Arc(c, 71.5f * f, 0, Mathf.Tau, Hud.SpeciesColour(r.Species), 5); b.Say(r.Form.Length > 0 ? r.Form : r.Species.ToUpper(), 85 * f, 170 * f, low ? 13 : 17, 850, Colors.White, 0); }; }
        words.Add(UiStyle.Text(r.Title.ToUpper(), r.Title.Length > 9 && r.Species.Length > 0 ? low ? 34 : 42 : low ? 44 : 60, 900, r.Won ? UiStyle.Gold : UiStyle.Red)); if (r.Line.Length > 0) words.Add(UiStyle.Text(r.Line, 19, 650, UiStyle.Bone, true)); if (r.News.Length > 0) v.Add(UiStyle.Text(r.News, 17, 800, UiStyle.Lure, true)); if (r.Goals.Count > 0) { var st = v.Add(new Block { CustomMinimumSize = new Vector2(0, r.Goals.Count * gl) }); st.Paint = b => { for (int i = 0; i < r.Goals.Count; i++) { bool d = r.Goals[i].Done; b.Star(new Vector2(11, 14 * f + i * gl), low ? 9 : 11, d ? UiStyle.Gold : UiStyle.Faint); b.Say(r.Goals[i].Text, 32, (low ? 15 : 20) + i * gl, low ? 14 : 16, 700, d ? Colors.White : UiStyle.Dim); } }; } var big = v.Add(new HBoxContainer()); foreach (var (n, t) in r.Big ?? new[] { ("Final height", UiSettings.Length(r.HeightM)), ("Things eaten", $"{r.Eaten:N0}"), ("Time", r.Time) }) { var c = big.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); c.AddThemeConstantOverride("separation", 0); c.Add(UiStyle.Text(t, low ? 27 : 36, 900, Colors.White)); c.Add(UiStyle.Text(n, 14, 600, UiStyle.Dim)); }
        if (r.Ate.Count > 0) { var ate = v.Add(new HFlowContainer()); ate.AddThemeConstantOverride("h_separation", 22); ate.AddThemeConstantOverride("v_separation", 4); foreach (var (what, n) in r.Ate) { var h = ate.Add(new HBoxContainer()); h.AddThemeConstantOverride("separation", 6); h.Add(UiStyle.Text($"{n:N0}", 17, 850, UiStyle.Lure)); h.Add(UiStyle.Text(what, 15, 600, UiStyle.Bone)); } }
        var g = v.Add(new GridContainer { Columns = 2 }); g.AddThemeConstantOverride("h_separation", 34); g.AddThemeConstantOverride("v_separation", 8); void Line(Node to, string a, string b, int size) { var h = to.Add(new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); var l = h.Add(UiStyle.Text(a, 15, 600, UiStyle.Dim)); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; h.Add(UiStyle.Text(b, size, 800, Colors.White)); }
        foreach (var (a, b) in r.More) Line(g, a, b, 16); if (r.Score.Length > 0) { v.Add(new ColorRect { Color = UiStyle.Faint, CustomMinimumSize = new Vector2(0, 1) }); Line(v, r.Best ? "New best score" : "Score", r.Score, 26); }
        var row = v.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 10); first = null; foreach (var (text, act) in r.Buttons ?? new[] { ("Play again", () => Again?.Invoke()), ("Main menu", (Action)(() => Menu?.Invoke())) }) { var q = row.Add(Btn(text, first == null)); first ??= q; q.Pressed += () => { if (age > 0.6) act(); }; } age = 0; Visible = true; first.CallDeferred(Control.MethodName.GrabFocus);
    }
    /* a key still held from the fight must not press a button: both answer only after 0.6 s */
    public override void _Process(double dt) { if (Visible) age += dt; }
    public static Button Btn(string t, bool main) { var b = new Button { Text = t, Name = t.Replace(' ', '_'), SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 52) }; b.AddThemeFontOverride("font", UiStyle.Font(850)); b.AddThemeFontSizeOverride("font_size", 18); if (main) { b.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.Bone, 3)); b.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, UiStyle.Ink); } return b; }
}

/// <summary>Subtitles: who speaks in amber, the words in white on a soft dark field, their size from the settings.</summary>
public partial class Subtitles : RichLine
{
    double left;
    /// <summary>The menu is open: silent and still.</summary>
    public bool Hold { set { Visible = !value && left > 0; SetProcess(!value); } }
    public override void _Ready() { AnchorLeft = AnchorRight = 0.5f; AnchorTop = AnchorBottom = 1; OffsetTop = OffsetBottom = -205; Visible = false; }
    /// <summary>What stands behind the words, as the player wants it.</summary>
    protected override StyleBox Under => UiSettings.SubField < 0.3f ? null : UiStyle.Box(new Color(0.012f, 0.03f, 0.04f, UiSettings.SubField), 4);
    public void Say(string who, string words, double secs) { if (UiSettings.Subtitles < 0.5f) { left = 0; Visible = false; return; } int s = (int)(20 * UiSettings.Subtitles); Set((who.Length > 0 ? $"^{Clean(who).ToUpper()}^  " : "") + Clean(words), s, 34 * s); left = secs; Visible = words.Length > 0; }
    /// <summary>Told by UiRoot: down to here, in pixels from the top, the left edge belongs to the list of goals. A line at that height stands beside it, not on it.</summary>
    public float Below, Beside = 290;
    public override void _Process(double dt)
    {
        if (Visible && (left -= dt) <= 0) Visible = false; if (!Visible) return; var wide = GetParentAreaSize().X; bool beside = Below > 0 && Position.Y < Below + 6; float push = beside ? Mathf.Clamp(Beside + 40 - (wide - Size.X) / 2, 0, Mathf.Max(0, (wide - Size.X) / 2 - 12)) : 0;
        float half = Size.X / 2; if (Mathf.Abs(OffsetLeft - (push - half)) > 0.5f) { OffsetLeft = push - half; OffsetRight = push + half; }
    }
}
