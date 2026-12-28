using Godot;
using System;
using Deepmaw.Core;

namespace Deepmaw.Ui;

/// <summary>
/// The whole interface as one node. The game adds ui/Ui.tscn, listens to Start / Restarted / ToTitle / Quit, fills Hud.S and Hud.Coach.Did, and calls ShowTitle, ShowPlay, ShowEnd, Say.
/// Pausing is done here (GetTree().Paused); the interface keeps running while the tree is paused.
/// </summary>
public partial class UiRoot : CanvasLayer
{
    public event Action<MatchSetup> Start; public event Action Restarted, ToTitle, Quit;
    public Hud Hud { get; private set; } public TitleScreen Title { get; private set; } public PauseScreen Pause { get; private set; } public EndScreen End { get; private set; } public Subtitles Subs { get; private set; } Label fps; string look; Input.MouseModeEnum before;
    /// <summary>Something covers everything (loading): no HUD, no menu.</summary>
    public bool Busy { get => busy; set { busy = value; Hud.Visible = !value && Playing && !Pause.Visible; if (!value) Away(); } }
    /// <summary>The player went to another window while it was loading: the match waits for him behind the menu.</summary>
    void Away() { if (Playing && looked && OwnsWindow && DisplayServer.GetName() != "headless" && !GetWindow().HasFocus()) SetPaused(true); } bool busy;
    public PartyScreen Party { get; private set; } public FriendsScreen Friends { get; private set; }
    /// <summary>Set for a match with other people: the menu opens, the game goes on. Line stands in that menu.</summary>
    public bool Live; public string LiveLine = "";
    public bool Playing { get; private set; } [Export] public bool OwnsWindow = true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; Layer = 10; UiSettings.Load(); UiSettings.Apply(GetWindow(), OwnsWindow && !placed); placed |= OwnsWindow; /* the window is put in its place once, not at every chapter */ Input.JoyConnectionChanged += Joy; GetWindow().SizeChanged += Fit; UiSettings.Changed += OnChanged;
        MakeHud(); Subs = this.Add(new Subtitles { Theme = UiStyle.Theme() }); Title = this.Add(new TitleScreen()); Pause = this.Add(new PauseScreen { Visible = false }); End = this.Add(new EndScreen { Visible = false }); Party = this.Add(new PartyScreen { Visible = false }); MoveChild(Party, Pause.GetIndex()); Friends = this.Add(new FriendsScreen { Visible = false }); fps = this.Add(UiStyle.Text("", 13, 700, UiStyle.Dim)); fps.AnchorTop = fps.AnchorBottom = 1; fps.OffsetTop = -22; fps.OffsetLeft = 8; fps.Visible = UiSettings.ShowFps;
        Title.Start = m => Start?.Invoke(m); Title.Quit = () => { Quit?.Invoke(); QuitGuard.Now(GetTree()); }; Pause.Resume = () => SetPaused(false); Pause.Restart = () => { SetPaused(false); Restarted?.Invoke(); }; Pause.Quit = () => { SetPaused(false); ShowTitle(); ToTitle?.Invoke(); }; End.Again = () => { End.Visible = false; Restarted?.Invoke(); }; End.Menu = () => { ShowTitle(); ToTitle?.Invoke(); };
        ShowTitle();
    }
    static bool placed;
    /// <summary>The controller in use was pulled out or its battery is empty.</summary>
    void Joy(long device, bool there) { if (!there && UiSettings.PadInUse && device == UiSettings.Pad) SetPaused(true); }
    public override void _ExitTree() { Input.JoyConnectionChanged -= Joy; UiSettings.Changed -= OnChanged; GetWindow().SizeChanged -= Fit; }
    void Fit() => GetWindow().ContentScaleFactor = UiSettings.Scale(GetWindow().Size);
    void OnChanged(string what) { fps.Visible = UiSettings.ShowFps; if (what == "hud" && look != UiSettings.HudLook) MakeHud(); }
    void MakeHud() { var old = Hud; var s = old?.S ?? new HudState(); look = UiSettings.HudLook; Hud = look == "comic" ? new HudComic() : new HudQuiet(); Hud.S = s; Hud.Calm = old?.Calm ?? new Calm(s); Hud.Name = "Hud_" + look; Hud.Visible = Playing; if (old != null) { RemoveChild(old); old.QueueFree(); } AddChild(Hud); MoveChild(Hud, 0); }

    public void ShowTitle() { Playing = false; Hud.Visible = false; End.Visible = false; Pause.Visible = false; Party.Visible = false; Title.Visible = true; Title.Home(); Input.MouseMode = Input.MouseModeEnum.Visible; }
    public void ShowPlay() { Playing = true; Title.Visible = End.Visible = Pause.Visible = false; Hud.Visible = !Busy; Hud.Coach.Restart(); Hud.Calm.Begin(Newcomer); Hud.Quiet(0); }
    /// <summary>Nobody has finished a match or a chapter in this save.</summary>
    static bool Newcomer { get { var p = Deepmaw.Progress.Keep.Now; foreach (var q in p.Modes.Values) if (q.Played > 0) return false; return p.Done.Count == 0; } }
    public void ShowEnd(EndResult r) { Playing = false; Hud.Visible = false; End.Show(r); Input.MouseMode = Input.MouseModeEnum.Visible; }
    public void Say(string who, string words, double secs) => Subs.Say(who, words, secs);
    public void SetPaused(bool on)
    {
        if (!Playing || Busy || on == Pause.Visible) return; GetTree().Paused = on && !Live; Pause.Visible = on; Hud.Visible = !on; Subs.Hold = on; Pause.Live = Live; if (on) { before = Input.MouseMode; Input.MouseMode = Input.MouseModeEnum.Visible; Pause.Line = Live ? LiveLine : Hud.S.Mode; Pause.Home(); } else Input.MouseMode = before;
    }
    int spoken = -1; float lift = 34, free;
    public override void _Process(double dt) { float k = Hud.Scale.X; Subs.K = k; Hud.Speaking = Subs.Visible; if (Subs.Visible) { /* at the lower edge, out of the monster's way; over the powers while some of them are shown, and then until the line is over */ if (Subs.Spoken != spoken) { spoken = Subs.Spoken; lift = 34; } float up = Mathf.Max(34, Hud.Taken() + 10); if (up >= lift) { lift = up; free = 0; } else if ((free += (float)dt) > 0.5f) lift = UiSettings.LessMotion ? up : Mathf.MoveToward(lift, up, 500 * (float)dt); if (Hud.Coach.Now.Length > 0 && Hud.Coach.AnchorTop > 0.5f) lift = Mathf.Max(lift, 150 + Hud.Coach.Size.Y); } Subs.Lift = -k * lift; Subs.Between = lift < 206 ? 2 * (k * Hud.MapLeft - Hud.GetViewportRect().Size.X / 2) - 24 : 1e9f; Subs.Beside = Hud.GoalsWide * k; { var r = Subs.GetRect(); Hud.Said = Subs.Visible ? new Rect2(r.Position / k, r.Size / k) : default; } Subs.Below = Hud.Visible && Hud.S.Goals.Count > 0 && Hud.Calm.Shows(Calm.Part.Goals) ? k * (176 + 40 + 24 * Hud.S.Goals.Count) : 0; if (fps.Visible) fps.Text = $"{Engine.GetFramesPerSecond():0} fps"; }
    public override void _Input(InputEvent e) { UiSettings.Saw(e); if (Stage.Preparing && (e is InputEventKey or InputEventJoypadButton)) GetViewport().SetInputAsHandled(); /* the page stops the mouse only: Escape would let the match run behind it */ if (Visible && InputMap.HasAction("mute") && e.IsActionPressed("mute") && GetViewport().GuiGetFocusOwner() is not LineEdit && !MakerPanel.Writes && !Deepmaw.Game.Net.VoiceLine.Typing /* a letter of a word */) { UiSettings.Mute(!UiSettings.Muted); Say("", UiSettings.Muted ? "Sound off. The same key brings it back." : "Sound on", 4); } }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Playing || e.IsEcho()) return; if (e.IsActionPressed("pause") || e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { SetPaused(!Pause.Visible); GetViewport().SetInputAsHandled(); }
        else if (Pause.Visible && e.IsActionPressed("ui_cancel")) { SetPaused(false); GetViewport().SetInputAsHandled(); }
    }
    static bool looked; /* a window that never had the light (a test without a window manager) has not lost it */
    public override void _Notification(int what) { if (what == NotificationApplicationFocusIn) looked = true; if (what == NotificationApplicationFocusOut && Playing && !Engine.IsEditorHint() && OwnsWindow) SetPaused(true); }
}
