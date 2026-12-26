using Godot;
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;

namespace Deepmaw.Ui;

/// <summary>A screen with the column on the left: title, back, content. Title screen and pause menu are both made of it.</summary>
public abstract partial class ColumnScreen : Control
{
    protected VBoxContainer Col; protected Gliding Body; protected Label Head; protected TextureRect Logo; Button back; readonly Stack<(Action show, int focus)> path = new(); Action now; protected bool Open => Visible;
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
        Body = Col.Add(new Gliding { SizeFlagsVertical = SizeFlags.ExpandFill }); Body.AddThemeConstantOverride("separation", 12);
    }
    /// <summary>Shows a page; the way back remembers which item was used.</summary>
    protected void Go(Action show) { path.Push((now, FocusIndex())); Show(show); Body.Glide(1); }
    void Show(Action show, int focus = -1)
    {
        Sounds.Clicks.It?.Hush(); now = show; foreach (var c in Body.GetChildren()) { Body.RemoveChild(c); c.QueueFree(); } Settings = null; back.Visible = sheet.Visible = path.Count > 0; back.GetParent<Control>().Visible = true; show(); Fits(); var f = Items(Body); if (Settings != null) Settings.FocusFirst(); else if (f.Count > 0) f[focus >= 0 && focus < f.Count ? focus : Math.Max(0, f.FindIndex(static c => c.HasMeta("first")))].GrabFocus();
    }
    /// <summary>A list of items has to be there whole, in the smallest window too: first the picture over it gets smaller, then the items.</summary>
    void Fits()
    {
        var items = new List<MenuItem>(); foreach (var c in Body.GetChildren()) if (c is MenuItem m && !m.IsQueuedForDeletion()) items.Add(m); if (items.Count == 0) return; float Over() => Col.GetCombinedMinimumSize().Y - (GetViewportRect().Size.Y - Col.OffsetTop - 14);
        foreach (var m in items) m.Shrink(1); if (Over() <= 0) return; Col.OffsetBottom = -14; if (Logo.Visible && Logo.CustomMinimumSize.Y > 60) Logo.CustomMinimumSize = new Vector2(192, 60); for (float f = 0.95f; f > 0.54f && Over() > 0; f -= 0.05f) foreach (var m in items) m.Shrink(f); if (Over() > 0) Body.AddThemeConstantOverride("separation", 0);
    }
    /// <summary>The same page anew, after a choice that changes what stands on it; the light stays.</summary>
    protected void Refresh() => Show(now, FocusIndex());
    public bool Back() { if (path.Count == 0) return false; var (s, i) = path.Pop(); Show(s, i); Body.Glide(-1); return true; }
    protected void Root(Action show) { path.Clear(); Show(show); Body.Glide(1); }
    int FocusIndex() => Items(Body).FindIndex(c => c.HasFocus());
    protected static List<Control> Items(Node n) { var l = new List<Control>(); foreach (var c in n.GetChildren()) { if (c is Control { FocusMode: FocusModeEnum.All, Visible: true } k) l.Add(k); l.AddRange(Items(c)); } return l; }
    protected void Title(string t, bool logo = false) { Col.OffsetRight = 72 + 470; Head.Text = t.ToUpper(); Head.Visible = t.Length > 0; Logo.CustomMinimumSize = logo ? GetViewportRect().Size.Y < 700 ? new Vector2(300, 94) : new Vector2(420, 132) : GetViewportRect().Size.Y < 820 ? new Vector2(200, 63) : new Vector2(300, 94); }
    protected void Item(string word, Action act, int size = 30, string sub = "") { var b = Body.Add(new MenuItem(word, size, sub)); b.Name = word.Replace(' ', '_'); b.Pressed += act; }
    protected void ShowSettings() { Title("Settings"); Settings = Body.Add(new SettingsPanel()); }
    protected void ShowCredits() { Title("Credits"); Body.Add(new CreditsPage { Up = back }); }
    protected void ShowHowTo()
    {
        Title("How to play"); bool low = GetViewportRect().Size.Y < 700; /* a small window: a size smaller, or the last lines lie outside */ bool tiny = GetViewportRect().Size.Y < 500; if (tiny) { /* the smallest window: broader lines in smaller letters */ Col.OffsetRight = Mathf.Min(72 + 660, GetViewportRect().Size.X - 24); Logo.CustomMinimumSize = new Vector2(150, 40); } if (low) Body.AddThemeConstantOverride("separation", tiny ? 1 : 4); else Body.AddThemeConstantOverride("separation", 12); void P(string h, string t) { var r = Body.Add(new HBoxContainer()); r.AddThemeConstantOverride("separation", 16); var l = r.Add(UiStyle.Text(h, tiny ? 13 : low ? 15 : 18, 900, Colors.White)); l.CustomMinimumSize = new Vector2(78, 0); l.SizeFlagsVertical = SizeFlags.ShrinkBegin; r.Add(UiStyle.Text(t, tiny ? 12 : low ? 13 : 16, 600, new Color(UiStyle.Bone, 0.88f), true)); }
        P("Eat", "Touch things to eat them and grow: shells first, then people, trees, cars, whole islands. Beside your size stands what you can eat now. Bite whatever is too big."); P("Grow", $"You change shape at {UiSettings.Length(4)}, {UiSettings.Length(14)} and {UiSettings.Length(39)}. The bigger you are, the bigger your food."); P("Powers", "Each power has its food. Eat enough of it and grow, and the power is yours. People and animals: Atomic Breath. Cars: Dash. Buildings: Stomp. Streetlights: Heat Ray. Soldiers and tanks: Tail Sweep."); P("Rivals", "1.3 times bigger swallows the other. A fang on its picture: you can. A skull: it can, so run."); P("Fight", $"{UiSettings.Label("guard")} guards: hold it to step back or aside without turning your back; standing still it halves a hit. In a rival's jaws, press {UiSettings.Label("bite")} again and again."); P("On foot", $"{UiSettings.Label("sweep")} use, {UiSettings.Label("atomic")} flare, {UiSettings.Label("dive")} crouch, {UiSettings.Label("jump")} leap, {UiSettings.Label("run")} sprint."); P("Dive", $"Hold {UiSettings.Label("dive")} in deep water: under it nobody on land sees you. Let go and you rise. Hold {UiSettings.Label("jump")} down there and you shoot up and leap out of the sea.");
    }
    public override void _UnhandledInput(InputEvent e) { if (!Visible || !IsVisibleInTree()) return; if (e.IsActionPressed("ui_cancel") && Settings?.Waiting != true && Back()) GetViewport().SetInputAsHandled(); }
}

/// <summary>Title screen: Hunt, Settings, How to play, Quit. The game draws what is behind it.</summary>
public partial class TitleScreen : ColumnScreen
{
    public Action<MatchSetup> Start; public Action Quit; readonly Dictionary<int, Choices> picks /* by mode, 4: the maker */ = new();
    /// <summary>Starts a chapter by its id, from its checkpoint or from its beginning. The item is shown when this is set and a chapter can be played (StoryMap, Chapter.Ready), or with AllChapters (demo).</summary>
    public Action<string, bool> Story; public bool AllChapters;
    /// <summary>The save; the demo puts one of its own here, which is never written.</summary>
    public Profile Mine; Profile Now => Mine ?? Progress.Keep.Now; void Keep() { if (Mine == null) Progress.Keep.Save(); } bool Can(Chapter c) => AllChapters || c.Ready;
    /// <summary>Online: "host" or an address, the monster, the host's choice; null = the item is not shown. LeftTogether: the player went away from that page.</summary>
    public Action<string, string, Deepmaw.Net.PartySetup> Together; public Action LeftTogether;
    public override void _Ready() { base._Ready(); Home(); }
    public void Home() => Root(() =>
    {
        Title("", true); bool tight = GetViewportRect().Size.Y < 700; int big = tight ? 40 : 66, mid = tight ? 32 : 46, small = tight ? 19 : 24; Body.AddThemeConstantOverride("separation", tight ? 1 : 8); bool story = Story != null && Array.Exists(StoryMap.Chapters, Can); if (story) { var c = StoryMap.Current(Now); Item("Story", () => Go(StoryPage), big, Now.Done.Count > 0 ? $"Chapter {c.N}: {c.Title}" : "Thirteen chapters, from the shallows to the end of everything"); } Item("Hunt", () => Go(Modes), story ? mid : big, "Duel, Feast, Free Play, Survival, Maker"); if (Together != null) Item("Together", OpenTogether, mid, "Two to four players, each on their own computer"); Item("Settings", () => Go(ShowSettings), small); Item("How to play", () => Go(ShowHowTo), small); Item("Credits", () => Go(ShowCredits), small); Item("Quit", () => Quit?.Invoke(), small); if (Mine == null && !Progress.Keep.Safe) Body.Add(UiStyle.Text(Progress.Keep.Other ? "The game is open a second time. This copy does not save your progress." : "Your progress cannot be saved: the disk is full or write-protected.", 15, 700, UiStyle.Amber, true));
    });
    void Modes() { Title("Hunt"); Item("Duel", () => Setup(ModeKind.Duel, "Duel"), 34, "Outgrow one rival and swallow it before it swallows you"); Item("Feast", () => Setup(ModeKind.Feast, "Feast"), 34, "No rivals. Eat as much as you can before the clock runs out"); Item("Free Play", () => Setup(ModeKind.Free, "Free Play"), 34, "Choose your rivals. Grow until you are a star"); Item("Survival", () => Setup(ModeKind.Survival, "Survival"), 34, "You are a person in the street. Stay out of sight until the helicopter comes"); Item("Maker", () => Setup(ModeKind.Survival, "Maker", true), 34, "A person against a monster. Type a thing, and it is there"); }
    public void OpenSettings(int page = 0) { Go(ShowSettings); Settings.Open(page); Settings.FocusFirst(); }
    public void OpenSetup(ModeKind mode, string name, bool makes = false) => Setup(mode, name, makes);
    public void OpenHowTo() => Go(ShowHowTo); public void OpenCredits() => Go(ShowCredits);
    public void OpenStory() => Go(StoryPage);
    static Button Main(string t, string name) { var b = new Button { Text = t, Name = name, CustomMinimumSize = new Vector2(0, 54) }; Bright(b); return b; }
    /// <summary>The one button a page is about.</summary>
    static void Bright(Button b) { b.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.Bone, 3)); b.AddThemeStyleboxOverride("hover", UiStyle.Box(Colors.White, 3)); b.AddThemeFontOverride("font", UiStyle.Font(900)); b.AddThemeFontSizeOverride("font_size", 20); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, UiStyle.Ink); }
    static void Quiet(Button b) { foreach (var s in new[] { "normal", "hover" }) b.RemoveThemeStyleboxOverride(s); foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.RemoveThemeColorOverride(c); }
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
    Deepmaw.Game.Net.LanFinder finder; VBoxContainer found; Label status; string shown = ""; Button hosts; string friendHero = "deepmaw"; readonly Deepmaw.Net.PartySetup party = new() { Kind = Deepmaw.Net.PartyKind.Duel, Players = 2, Hour = 16 }; string typed = "";
    public void OpenTogether() => Go(TogetherPage);
    /// <summary>One line under the page: connecting, or why it did not work.</summary>
    public string TogetherLine => IsInstanceValid(status) ? status.Text : "";
    public void TogetherSays(string s) { if (status != null && IsInstanceValid(status)) { status.Text = s; status.Visible = s.Length > 0; } }
    void TogetherPage()
    {
        Title("Together"); var page = Scroll(Body); page.AddThemeConstantOverride("separation", 9); void H(string t) => page.Add(UiStyle.Text(t, 14, 750, UiStyle.Dim));
        /* who has been invited looks for the way in, not for a monster: name, both ways, then the rest (the monster can be changed in the lobby too) */ var name = page.Add(new HBoxContainer()); name.AddThemeConstantOverride("separation", 12); var asks = name.Add(UiStyle.Text("Your name", 15, 750, UiStyle.Dim)); asks.VerticalAlignment = VerticalAlignment.Center; asks.CustomMinimumSize = new Vector2(100, 0); var called = name.Add(new LineEdit { Name = "called", PlaceholderText = "Player", Text = UiSettings.Called, MaxLength = Deepmaw.Net.CardText.Most, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 42) }); Letters.For(called, this, false); called.TextChanged += t => UiSettings.Set("called", () => UiSettings.Called = Deepmaw.Net.CardText.Clean(t), GetWindow());
        var host = page.Add(Main("HOST A MATCH", "host")); host.Pressed += () => Go(HostPage); host.SetMeta("first", true); /* not the field for the name: there Escape would only leave the field */
        H("Join a friend in this house"); found = page.Add(new VBoxContainer()); shown = ""; hosts = host; finder?.Dispose(); finder = new(false); H("Join with the code your friend sent you"); var row = page.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 8); var a = row.Add(new LineEdit { Name = "address", PlaceholderText = "Code or address", Text = typed, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 42), MaxLength = 80 }); var join = row.Add(new Button { Text = "Join", Name = "join", CustomMinimumSize = new Vector2(110, 0) }); /* what went wrong stands where it was typed */ status = page.Add(UiStyle.Text("", 16, 750, UiStyle.Amber, true)); status.Visible = false;
        H("Your monster"); page.Add(new Faces(false, friendHero, x => friendHero = x));
        Letters.For(a, this, true); void Typed() { typed = a.Text.Trim(); if (typed.Length == 0) { TogetherSays("Type the code your friend sent you."); return; } string to = typed; if (Deepmaw.Net.JoinCode.Looks(typed)) { int usual = Deepmaw.Game.Net.PeerTransport.DefaultPort; if (!Deepmaw.Net.JoinCode.Read(typed, usual, out string where, out int port, out string wrong)) { TogetherSays(wrong); return; } to = port == usual ? where : $"{where}:{port}"; } Join(to); } a.TextSubmitted += _ => Typed(); join.Pressed += Typed;
    }
    /// <summary>What the host chooses before the match is opened: the friends' computers build the same world from it.</summary>
    void HostPage()
    {
        Title("Host a match"); var page = Scroll(Body); page.AddThemeConstantOverride("separation", 9); void F(string t, (string, string)[] o, string now, Action<string> set) { page.Add(UiStyle.Text(t, 14, 750, UiStyle.Dim)); page.Add(new Choice(o, now, x => { set(x); party.Fit(); CallDeferred(MethodName.RefreshPage); })); } var P = party;
        F("Mode", new[] { ("Duel", "Duel"), ("Feast", "Feast"), ("Free", "Free Play"), ("Last", "Last one"), ("Survive", "Survival"), ("Make", "Maker"), ("Story", "Story") }, P.Kind.ToString(), x => P.Kind = Enum.Parse<Deepmaw.Net.PartyKind>(x)); page.Add(UiStyle.Text(PartyScreen.About(P), 15, 600, UiStyle.Bone, true));
        if (P.Kind == Deepmaw.Net.PartyKind.Story) { int at = P.Tale is { } had && StoryMap.Of(Now, had.Chapter) != Place.Locked /* the story may have begun anew since */ ? had.Chapter.N : Math.Min(Deepmaw.Story.StoryGame.Together, StoryMap.Current(Now).N); void Tell(int n) { var c = StoryMap.Chapters[n - 1]; P.Tale = Deepmaw.Net.StoryStart.Of(Now, c, Now.Check?.Chapter == c.Id ? Now.Check : null); } Tell(at); var open = Array.FindAll(StoryMap.Chapters, c => c.N <= Deepmaw.Story.StoryGame.Together && c.Ready && StoryMap.Of(Now, c) != Place.Locked); for (int from = 0; from < open.Length; from += 5) { var some = open[from..Math.Min(open.Length, from + 5)]; var o = Array.ConvertAll(some, c => ($"{c.N}", $"{c.N}")); if (from == 0) F("Chapter", o, $"{at}", x => Tell(int.Parse(x))); else { var more = page.Add(new Choice(o, $"{at}", x => { Tell(int.Parse(x)); CallDeferred(MethodName.RefreshPage); })); } } page.Add(UiStyle.Text($"{at}. {StoryMap.Chapters[at - 1].Title}: {StoryMap.Chapters[at - 1].Sub}", 15, 750, UiStyle.Bone, true)); page.Add(UiStyle.Text("Your friend plays a DEEPMAW as big as yours.", 15, 600, UiStyle.Dim, true)); }
        if (P.Kind == Deepmaw.Net.PartyKind.Survive) F("Who is the monster", new[] { ("pc", "The computer"), ("us", "One of us") }, P.Hunted ? "us" : "pc", x => P.Hunted = x == "us");
        if (P.Kind is not (Deepmaw.Net.PartyKind.Duel or Deepmaw.Net.PartyKind.Story)) F("Players", P.Kind == Deepmaw.Net.PartyKind.Last ? new[] { ("3", "3"), ("4", "4") } : new[] { ("2", "2"), ("3", "3"), ("4", "4") }, P.Players.ToString(), x => P.Players = int.Parse(x)); if (P.Hunted) F("The monster begins", new[] { ("1", "Small"), ("0", "Big"), ("2", "Giant") }, P.Bulk.ToString(), x => P.Bulk = int.Parse(x)); if (P.Kind == Deepmaw.Net.PartyKind.Make || P.Hunted) F("The monster's player hears people talk", new[] { ("near", "When near") , ("no", "Never") }, P.Deaf ? "no" : "near", x => P.Deaf = x == "no"); if (P.Kind == Deepmaw.Net.PartyKind.Make || P.Kind == Deepmaw.Net.PartyKind.Survive && !P.Hunted) F("Monsters", new[] { ("1", "1"), ("2", "2"), ("3", "3") }, Math.Clamp(P.Rivals, 1, 3).ToString(), x => P.Rivals = int.Parse(x)); if (P.Kind is Deepmaw.Net.PartyKind.Free or Deepmaw.Net.PartyKind.Last) F("Computer rivals", new[] { ("0", "0"), ("1", "1"), ("2", "2"), ("3", "3") }, P.Rivals.ToString(), x => P.Rivals = int.Parse(x)); if (P.Kind is Deepmaw.Net.PartyKind.Feast or Deepmaw.Net.PartyKind.Free) F("Swallowed friends", new[] { ("hatch", "Hatch again, small"), ("out", "Are out") }, P.Out ? "out" : "hatch", x => P.Out = x == "out");
        if (P.Kind != Deepmaw.Net.PartyKind.Story) { F("Time of day", new[] { ("13", "Day"), ("17.5", "Sunset"), ("23", "Night") }, P.Hour > 20 ? "23" : P.Hour > 17 ? "17.5" : "13", x => P.Hour = float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); F("Weather", new[] { ("Clear", "Clear"), ("Rain", "Rain"), ("Storm", "Storm"), ("Mist", "Mist"), ("Snow", "Snow"), ("Changing", "Changing") }, P.Weather.ToString(), x => P.Weather = Enum.Parse<Weather>(x)); }
        if (P.Kind != Deepmaw.Net.PartyKind.Story) { if (P.More?.Mode != P.Mode) P.More = new Choices(P.Mode, () => { var plain = new Deepmaw.Net.PartySetup { Kind = P.Kind, Rivals = P.Rivals, Players = P.Players }.Fit(); return new MatchSetup { Rules = plain.Plain() }; }); if (Array.Exists(P.More.Options, o => o.Online)) { var more = Body.Add(new Button { Name = "customize", Text = P.More.Count_ > 0 ? "Customize  \u203a   your own rules are on" : "Customize  \u203a", CustomMinimumSize = new Vector2(0, 44), Alignment = HorizontalAlignment.Left }); more.Pressed += () => Customize(P.More, PartyScreen.Name(P.Kind), true, P.Kind is Deepmaw.Net.PartyKind.Free or Deepmaw.Net.PartyKind.Last ? P.Rivals : 0); } }
        var go = Body.Add(Main("OPEN THE MATCH", "open")); status = Body.Add(UiStyle.Text("", 16, 750, UiStyle.Amber, true)); status.Visible = false; go.Pressed += () => { TogetherSays("Opening the match\u2026"); Together?.Invoke("host", friendHero, P); };
    }
    /// <summary>Is this match in the list of those found in the house? Then it is open, however long it takes to answer.</summary>
    public bool Listed(string to) { if (finder != null) foreach (var m in finder.Matches.Values) if ($"{m.Address}:{m.Port}" == to) return true; return false; }
    double looked; public void RefreshPage() => Refresh();
    void Join(string to) { TogetherSays("Connecting\u2026"); Together?.Invoke(to, friendHero, null); }
    public override void _Process(double dt)
    {
        if (finder == null) return; bool here = IsInstanceValid(found) && found.IsInsideTree() && !found.IsQueuedForDeletion(); if (!here || !Visible) { finder.Dispose(); finder = null; if (!here) LeftTogether?.Invoke(); return; }
        finder.Update(dt); if (finder.Matches.Count > 0) looked = 0; else looked += dt; bool late = looked > 8; string now = late ? "1" : "0"; bool open = false; foreach (var m in finder.Matches.Values) { now += $"{m}"; open |= m.Players < m.Seats && !m.Running; } if (now == shown) return; shown = now; if (IsInstanceValid(hosts)) if (open) Quiet(hosts); else Bright(hosts); /* a friend's match is there: that is what one came for */ bool had = false; foreach (var n in found.GetChildren()) had |= n is Button { } q && q.HasFocus(); foreach (var n in found.GetChildren()) { found.RemoveChild(n); n.QueueFree(); } if (finder.Matches.Count == 0) { found.Add(UiStyle.Text(late ? "No match in this house yet, still looking\u2026 Your friend opens one with \"Host a match\". Or type the code." + (OS.GetName() == "macOS" ? " On a Mac, DEEPMAW must be allowed under System Settings, Privacy & Security, Local Network." : "") : "Looking for matches\u2026", 15, 600, new Color(UiStyle.Bone, 0.7f), late)); return; }
        foreach (var m in finder.Matches.Values) { bool full = m.Players >= m.Seats; var b = found.Add(new Button { Text = full ? $"{m.Name}'s match is full" : m.Running ? $"{m.Name}'s match is running: wait for the next one" : $"Join {m.Name}, {m.Players} of {m.Seats} are here", CustomMinimumSize = new Vector2(0, 48), Disabled = full }); if (!full && !m.Running) { Bright(b); if (had) { had = false; b.CallDeferred(Control.MethodName.GrabFocus); } } b.Pressed += () => Join($"{m.Address}:{m.Port}"); }
    }
    /// <summary>The choices of a mode, as they were left the last time.</summary>
    Choices Pick(ModeKind mode, bool makes = false) { int at = makes ? 4 : (int)mode; if (!picks.TryGetValue(at, out var m)) { picks[at] = m = new Choices(mode, null, makes); m.Read(UiSettings.Picked[at]); } return m; }
    /// <summary>Reads the kept choices anew (tests).</summary>
    public void Fresh() => picks.Clear();
    void Kept(Choices m) { UiSettings.Picked[m.Makes ? 4 : (int)m.Mode] = m.Text; UiSettings.Save(); }
    static string Said(Option o, int i) => o.Sized ? (o.Of[i].Text.Length > 0 ? o.Of[i].Text + ", " : "") + UiSettings.Length(o.Of[i].Value * Growth.ModelHeight) : o.Of[i].Text;
    static string Face(Species k) => k.ToString().ToLower();
    /// <summary>The first page of a mode: the few things most people choose, Customize with everything else, Start.</summary>
    void Setup(ModeKind mode, string name, bool makes = false) => Go(() =>
    {
        var m = Pick(mode, makes); bool low = GetViewportRect().Size.Y < 820, foot = mode == ModeKind.Survival; Title(name); if (!foot) Ahead.Want(m.Hero); var v = Scroll(Body); v.AddThemeConstantOverride("separation", low ? 11 : 15); Button custom = null, start = null;
        void F(string label, Control c) { var f = v.Add(new VBoxContainer()); f.AddThemeConstantOverride("separation", 6); f.Add(UiStyle.Text(label, 14, 750, UiStyle.Dim)); f.Add(c); }
        void Word() { bool own = false; foreach (var o in m.Options) own |= !o.Quick && !o.Room && m.Chosen(o.Id); own |= m.Seed != 0; custom.Text = own ? "Customize  \u203a   your own rules are on" : makes ? "Customize  \u203a   the other monsters, weather" : foot ? "Customize  \u203a   which monsters, size, growth, weather" : "Customize  \u203a   size, growth, powers, weather, army\u2026"; start.Text = "START"; }
        if (makes) v.Add(UiStyle.Text(UiSettings.PadInUse ? $"Hold {UiSettings.Label("breath")} and point at a thing. With a keyboard: press T and type anything. What you type is what you get." : "Press T and type anything: piano, glue, a winged ladder. What you type is what you get. Trap the monster or drive it off.", 15, 600, new Color(UiStyle.Bone, 0.88f), true)); if (!foot) F("Your monster", new Faces(false, Face(m.Hero), x => { m.Hero = Enum.Parse<Species>(x, true); Ahead.Want(m.Hero); Kept(m); }));
        var quick = Array.FindAll(m.Options, o => o.Quick); int First(Option o) => o.Id == "r0.kind" ? 0 : 1; Array.Sort(quick, (a, b) => First(a) != First(b) ? First(a) - First(b) : Array.IndexOf(m.Options, a) - Array.IndexOf(m.Options, b)); foreach (var o in quick)
            {
                void Set(float x) { m[o.Id] = x; Kept(m); Word(); } if (o.Id.EndsWith(".kind")) { float now = m[o.Id]; F(o.Label, new Faces(true, now < 0 ? "" : Face((Species)(int)now), x => { if (x == "") Set(Choices.Anyone); else { var k = Enum.Parse<Species>(x, true); Ahead.Want(k); Set((float)k); } })); continue; }
                if (o.Of.Length > 5) { v.Add(new Stepper(o.Label, o.Of.Length, o.At(m[o.Id]), i => Said(o, i), i => Set(o.Of[i].Value)) { Name = "q_" + o.Id }); continue; }
                var l = new (string, string)[o.Of.Length]; for (int i = 0; i < l.Length; i++) l[i] = ($"{i}", o.Sized ? UiSettings.Length(o.Of[i].Value * Growth.ModelHeight) : o.Of[i].Text); F(o.Label, new Choice(l, $"{o.At(m[o.Id])}", x => Set(o.Of[int.Parse(x)].Value)) { Name = "q_" + o.Id });
            }
        custom = Body.Add(new Button { Name = "customize", CustomMinimumSize = new Vector2(0, 46), Alignment = HorizontalAlignment.Left }); custom.AddThemeStyleboxOverride("normal", UiStyle.Box(new Color(UiStyle.Lure, 0.08f), 4, new Color(UiStyle.Lure, 0.55f), 1, 14, 9)); custom.Pressed += () => Customize(m, name, false);
        start = Body.Add(Main("START", "start")); start.Pressed += () => Start?.Invoke(m.Make(GD.Randi())); Word();
    });
    /// <summary>Everything that can be chosen, in groups, one line each. room: what the host of an online match can choose.</summary>
    void Customize(Choices m, string name, bool room, int rivals = -1) => Go(() =>
    {
        bool foot = m.Mode == ModeKind.Survival; Title("Customize"); Body.Add(UiStyle.Text(room ? $"{name}. All players get the same rules" : $"{name}. Your choices are kept for the next time", 15, 650, UiStyle.Dim, true)); var v = Scroll(Body); v.AddThemeConstantOverride("separation", 4); var lines = new List<(Option o, Stepper s)>();
        void Shown() { float stage = room ? 0 : foot || m.Mode != ModeKind.Free ? 0 : m["stage"]; foreach (var (o, s) in lines) { if (!m.Chosen(o.Id)) s.Show(o.At(m[o.Id])); s.Mine = m.Chosen(o.Id); s.Locked = stage > 0 && (o.Id == "size" || o.Id == "reach" && stage > 3) && stage > 0; } }
        var groups = new List<string>(); foreach (var o in m.Options) if (!groups.Contains(o.Group)) groups.Add(o.Group); int n = rivals >= 0 ? rivals : foot || m.Mode == ModeKind.Free ? (int)m["rivals"] : 1;
        foreach (string g in groups)
        {
            var some = Array.FindAll(m.Options, o => o.Group == g && o.Rival < n && (room ? o.Online : !o.Room)); if (some.Length == 0) continue; var head = v.Add(UiStyle.Text(g, 15, 850, UiStyle.Amber)); head.CustomMinimumSize = new Vector2(0, 30); head.VerticalAlignment = VerticalAlignment.Bottom;
            foreach (var o in some)
            {
                var s = v.Add(new Stepper(o.Label, o.Of.Length, o.At(m[o.Id]), i => Said(o, i), i => { m[o.Id] = o.Of[i].Value; if (!room) Kept(m); Shown(); if (o.Id == "rivals") CallDeferred(MethodName.RefreshPage); if (o.Id.EndsWith(".kind") && o.Of[i].Value >= 0) Ahead.Want((Species)(int)o.Of[i].Value); }, o.Hint) { Name = "c_" + o.Id.Replace('.', '_') }); if (o.Id.EndsWith(".kind")) s.Face = i => o.Of[i].Value < 0 ? "" : Face((Species)(int)o.Of[i].Value); lines.Add((o, s));
            }
        }
        if (!room) { var row = v.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 10); var t = row.Add(UiStyle.Text("Island number", 15, 650, new Color(UiStyle.Bone, 0.88f), true)); t.VerticalAlignment = VerticalAlignment.Center; var e = row.Add(new LineEdit { Name = "seed", Text = m.Seed == 0 ? "" : $"{m.Seed}", PlaceholderText = "another one each time", MaxLength = 9, CustomMinimumSize = new Vector2(220, 36) }); e.TextChanged += x => { m.Seed = uint.TryParse(x, out uint q) ? q : 0; Kept(m); }; }
        var back = Body.Add(new Button { Text = "Back to the usual rules", Name = "usual", SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); back.Pressed += () => { m.Forget(); if (!room) Kept(m); CallDeferred(MethodName.RefreshPage); };
        if (!room) { var go = Body.Add(Main("START", "start")); go.Pressed += () => Start?.Invoke(m.Make(GD.Randi())); } Shown();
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
        bool low = GetViewportRect().Size.Y < 700; Col.OffsetTop = low ? 60 : 150; Title(Live ? "Menu" : "Paused"); Logo.Visible = false; Body.AddThemeConstantOverride("separation", low ? 2 : 6); Body.Add(UiStyle.Text(Line, 15, 650, UiStyle.Dim)); Body.Add(new Control { CustomMinimumSize = new Vector2(0, 8) }); Item("Resume", () => Resume?.Invoke()); if (!Live) Item("Restart", () => Restart?.Invoke()); if (Live) Item("Friends' voices", () => Go(ShowFriends)); Item("Settings", () => Go(ShowSettings)); Item("How to play", () => Go(ShowHowTo)); if (Core.Play.Cheats.On && Cheats != null && !Live) Item("Cheats", () => Go(ShowCheats)); Item("Credits", () => Go(ShowCredits)); Item(Live ? "Leave the match" : "Quit to menu", () => Quit?.Invoke());
    });
    public void OpenCheats() => Go(ShowCheats);
    void ShowFriends() { Col.OffsetTop = 60; Title("Friends' voices"); Body.AddThemeConstantOverride("separation", 10); FriendsPage.Fill(Body, Deepmaw.Game.Net.VoiceLine.Now); }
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
    public void Hero(Core.Monster m, string form) { Species = m.Species.ToString().ToLower(); Form = form; string[] w = { "people", "animals", "vehicles", "trees", "army", "storeys", "islands", "worlds", "other things" }; for (int i = 0; i < w.Length; i++) if (m.Powers.Menu[i] > 0) Ate.Add((w[i], m.Powers.Menu[i])); Agree(); }
    /// <summary>The parts add up to the things eaten: storeys are no things and stand with the buildings, and what no part knows are other things.</summary>
    public void Agree()
    {
        int at = Ate.FindIndex(static q => q.What == "storeys"); if (at >= 0) { More.Add(("Storeys eaten", $"{Ate[at].N:N0}")); Ate.RemoveAt(at); } int sum = 0; foreach (var (_, n) in Ate) sum += n; if (sum > Eaten) Eaten = sum; else if (sum < Eaten) { int o = Ate.FindIndex(static q => q.What == "other things"); if (o >= 0) Ate[o] = ("other things", Ate[o].N + Eaten - sum); else Ate.Add(("other things", Eaten - sum)); }
    }
    /// <summary>The three big numbers; null = height, things eaten, time.</summary>
    public (string, string)[] Big;
    /// <summary>What this match brought that is new, in one line.</summary>
    public string News = "";
    /// <summary>One sentence of advice for the next try, from what happened in this one; "" when there is none.</summary>
    public string Tip = "";
    /// <summary>What can be done now, the first one is the likely one; null = play again, main menu.</summary>
    public (string Text, Action Do)[] Buttons; }

/// <summary>The end of a match: the result, three big numbers, the rest small.</summary>
public partial class EndScreen : Control
{
    public Action Again, Menu; double age; Button first;
    /* the page comes up, its numbers run, its stars fall into their places one after the other; a key shows all of it at once */ double play; float heard; Control sheet; ColorRect veil; Block stars; EndResult shown; readonly List<(Label Word, string Last, Func<float, string> At)> running = new(); const float StarAt = 0.75f, StarGap = 0.3f;
    static float Ease(float u) { u = Mathf.Clamp(u, 0, 1); return 1 - (1 - u) * (1 - u) * (1 - u); }
    float Fallen(int i) { int n = 0; for (int k = 0; k < i; k++) if (shown.Goals[k].Done) n++; return ((float)play - StarAt - n * StarGap) / 0.22f; }
    void Run(double dt)
    {
        if (shown == null) return; double was = play; play += dt; float e = Ease((float)play / 0.35f); if (IsInstanceValid(sheet)) { sheet.PivotOffset = sheet.Size / 2; float fit = Mathf.Min(1, (GetViewportRect().Size.Y - 12) / Mathf.Max(1, sheet.Size.Y)); /* a full page in the smallest window: all of it smaller, or the buttons lie outside */ sheet.Scale = Vector2.One * (0.965f + 0.035f * e) * fit; if (fit < 1) sheet.Position = (GetViewportRect().Size - sheet.Size) / 2; sheet.Modulate = new Color(1, 1, 1, e); } if (IsInstanceValid(veil)) veil.Color = new Color(0, 0.01f, 0.02f, 0.62f * e); if (was > 9 && !(IsInstanceValid(sheet) && sheet.Size.Y > GetViewportRect().Size.Y - 12)) return;
        float u = Mathf.Clamp(((float)play - 0.25f) / 0.8f, 0, 1); foreach (var (w, last, at) in running) if (IsInstanceValid(w)) w.Text = u >= 1 ? last : at(Ease(u)); if (u < 1 && play > heard + 0.07) { heard = (float)play; if (running.Count > 0) Sounds.Clicks.It?.Count(); }
        int done = 0; for (int i = 0; i < shown.Goals.Count; i++) { if (!shown.Goals[i].Done) continue; double t = StarAt + done * StarGap + 0.1; if (was < t && play >= t && play < 9) Sounds.Clicks.It?.Star(done); done++; } if (shown.Best && was < StarAt + done * StarGap + 0.3 && play >= StarAt + done * StarGap + 0.3 && play < 9) Sounds.Clicks.It?.Best(); if (play < StarAt + done * StarGap + 1 && IsInstanceValid(stars)) stars.QueueRedraw();
    }
    public void Show(EndResult r)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); foreach (var c in GetChildren()) c.QueueFree(); running.Clear(); shown = r; stars = null; heard = 0; Sounds.Clicks.It?.Hush(); veil = this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0) }); veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        bool low = GetViewportRect().Size.Y < 700; float f = low ? 0.68f : 1; int gl = low ? 22 : 27;   /* a low window: everything a size smaller, or the buttons lie outside it */
        var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(720, 0) }); sheet = p; p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.95f), 4, UiStyle.Faint, 1, 40, low ? 14 : 32)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", low ? 6 : 12);
        var top = v.Add(new HBoxContainer()); top.AddThemeConstantOverride("separation", 24); var words = top.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center }); if (r.Species.Length > 0) { var who = top.Add(new Block { CustomMinimumSize = new Vector2(170 * f, 176 * f) }); who.Paint = b => { var c = new Vector2(85 * f, 74 * f); b.Disc(c, 74 * f, new Color("050c10")); b.Disc(c, 69 * f, new Color(Hud.SpeciesColour(r.Species), 0.25f)); b.Face(UiStyle.Portrait(r.Species), c, 69 * f, Colors.White); b.Arc(c, 71.5f * f, 0, Mathf.Tau, Hud.SpeciesColour(r.Species), 5); b.Say(r.Form.Length > 0 ? r.Form : r.Species.ToUpper(), 85 * f, 170 * f, low ? 13 : 17, 850, Colors.White, 0); }; }
        words.Add(UiStyle.Text(r.Title.ToUpper(), r.Title.Length > 9 && r.Species.Length > 0 ? low ? 34 : 42 : low ? 44 : 60, 900, r.Won ? UiStyle.Gold : UiStyle.Red)); if (r.Line.Length > 0) words.Add(UiStyle.Text(r.Line, 19, 650, UiStyle.Bone, true)); if (r.Tip.Length > 0) { var tip = v.Add(new HBoxContainer()); tip.AddThemeConstantOverride("separation", 10); var next = tip.Add(UiStyle.Text("Next time", 16, 850, UiStyle.Gold)); next.SizeFlagsVertical = SizeFlags.ShrinkBegin; var say = tip.Add(UiStyle.Text(r.Tip, 16, 650, UiStyle.Bone, true)); say.SizeFlagsHorizontal = SizeFlags.ExpandFill; } if (r.News.Length > 0) v.Add(UiStyle.Text(r.News, 17, 800, UiStyle.Lure, true)); if (r.Goals.Count > 0) { var st = v.Add(new Block { CustomMinimumSize = new Vector2(0, r.Goals.Count * gl) }); stars = st; st.Paint = b => { for (int i = 0; i < r.Goals.Count; i++) { bool d = r.Goals[i].Done; float in_ = d ? Fallen(i) : 0; b.Star(new Vector2(11, 14 * f + i * gl), low ? 9 : 11, UiStyle.Faint); if (d && in_ > 0) { float size = in_ < 1 ? 2.6f - 1.8f * in_ : 0.8f + 0.2f * Mathf.Min(1, (in_ - 1) * 1.6f); b.Star(new Vector2(11, 14 * f + i * gl), (low ? 9 : 11) * size, new Color(UiStyle.Gold, Mathf.Min(1, in_ * 1.6f))); } d &= in_ > 0.8f; b.Say(r.Goals[i].Text, 32, (low ? 15 : 20) + i * gl, low ? 14 : 16, 700, d ? Colors.White : UiStyle.Dim); } }; } var big = v.Add(new HBoxContainer()); foreach (var (n, t) in r.Big ?? new[] { ("Final height", UiSettings.Length(r.HeightM)), ("Things eaten", $"{r.Eaten:N0}"), ("Time", r.Time) }) { var c = big.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); c.AddThemeConstantOverride("separation", 0); var num = c.Add(UiStyle.Text(t, low ? 27 : 36, 900, Colors.White)); c.Add(UiStyle.Text(n, 14, 600, UiStyle.Dim)); if (r.Big == null && n == "Final height") running.Add((num, t, u => UiSettings.Length(r.HeightM * Mathf.Pow(Mathf.Min(1, 0.3f / Mathf.Max(0.3f, r.HeightM)), 1 - u)))); if (r.Big == null && n == "Things eaten") running.Add((num, t, u => $"{(int)(r.Eaten * u):N0}")); }
        if (r.Ate.Count > 0) { var ate = v.Add(new HFlowContainer()); ate.AddThemeConstantOverride("h_separation", 22); ate.AddThemeConstantOverride("v_separation", 4); foreach (var (what, n) in r.Ate) { var h = ate.Add(new HBoxContainer()); h.AddThemeConstantOverride("separation", 6); if (n > 1 || r.HeightM > 0) h.Add(UiStyle.Text($"{n:N0}", 17, 850, UiStyle.Lure)); /* a list of things made: the number only where there are more of one */ h.Add(UiStyle.Text(what, 15, 600, UiStyle.Bone)); } }
        var g = v.Add(new GridContainer { Columns = 2 }); g.AddThemeConstantOverride("h_separation", 34); g.AddThemeConstantOverride("v_separation", 8); void Line(Node to, string a, string b, int size) { var h = to.Add(new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }); var l = h.Add(UiStyle.Text(a, 15, 600, UiStyle.Dim)); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; h.Add(UiStyle.Text(b, size, 800, Colors.White)); }
        foreach (var (a, b) in r.More) Line(g, a, b, 16); if (r.Score.Length > 0) { v.Add(new ColorRect { Color = UiStyle.Faint, CustomMinimumSize = new Vector2(0, 1) }); Line(v, r.Best ? "New best score" : "Score", r.Score, 26); }
        v.Add(new Control { CustomMinimumSize = new Vector2(0, low ? 6 : 10) }); var row = v.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 10); first = null; foreach (var (text, act) in r.Buttons ?? new[] { ("Play again", () => Again?.Invoke()), ("Main menu", (Action)(() => Menu?.Invoke())) }) { var q = row.Add(Btn(text, first == null)); first ??= q; q.Pressed += () => { if (age > 0.6) act(); }; } age = 0; play = UiSettings.LessMotion ? 10 : 0; Visible = true; Run(0); first.CallDeferred(Control.MethodName.GrabFocus);
    }
    /* a key still held from the fight must not press a button: both answer only after 0.6 s */
    public override void _Process(double dt) { if (!Visible) return; age += dt; Run(dt); }
    public override void _Input(InputEvent e) { if (Visible && play > 0.5 && play < 9 && e is InputEventKey { Pressed: true, Echo: false } or InputEventJoypadButton { Pressed: true } or InputEventMouseButton { Pressed: true }) { play = Math.Max(play, 8.99); Run(0.02); } }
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
    public void Say(string who, string words, double secs) { if (UiSettings.Subtitles < 0.5f) { left = 0; Visible = false; return; } said = (who.Length > 0 ? $"^{Clean(who).ToUpper()}^  " : "") + Clean(words); Lay(); left = secs; Visible = words.Length > 0; Spoken++; }
    /// <summary>Counts the lines; how wide a line may be where it stands.</summary>
    public int Spoken; public float Between = 1e9f;
    string said = "";
    /// <summary>As wide as there is room now: beside a long list of goals it is narrower.</summary>
    void Lay()
    {
        int s = (int)(20 * UiSettings.Subtitles * Mathf.Max(K, 0.7f)); var all = GetParentAreaSize(); float room = Mathf.Min(34 * s, Mathf.Min(all.X - 76, Mathf.Max(260, Between))); if (Below > all.Y + Lift - lines_ * 1.5f * s - 24) room = Mathf.Min(room, Mathf.Max(200, all.X - Beside - 66)); Set(said, s, room);
    }
    const int lines_ = 4;
    /// <summary>Told by UiRoot: down to here, in pixels from the top, the left edge belongs to the list of goals. A line at that height stands beside it, not on it.</summary>
    public float Below, Beside = 290; /* the scale of the HUD, and how far its lower edge stands from the bottom: over the claws and the coach */ public float K = 1, Lift = -205;
    public override void _Process(double dt)
    {
        if (Visible && (left -= dt) <= 0) Visible = false; if (!Visible) return; Lay(); if (Mathf.Abs(OffsetBottom - Lift) > 0.5f) { OffsetTop += Lift - OffsetBottom; OffsetBottom = Lift; } var wide = GetParentAreaSize().X; bool beside = Below > 0 && Position.Y < Below + 6; float push = beside ? Mathf.Clamp(Beside + 46 - (wide - Size.X) / 2, 0, Mathf.Max(0, (wide - Size.X) / 2 - 12)) : 0;
        float half = Size.X / 2; if (Mathf.Abs(OffsetLeft - (push - half)) > 0.5f) { OffsetLeft = push - half; OffsetRight = push + half; }
    }
}
