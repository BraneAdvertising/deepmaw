#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Net;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>Plain pages of an online match, in the interface's colours: what the host chooses, who is there, the countdown, the result. The interface lane may replace them (OnlineGame.OwnPages = false); everything they show comes from OnlineGame.Rules.</summary>
public partial class PartyPages : CanvasLayer
{
    private readonly OnlineGame _g; private readonly PanelContainer _card = new(); private readonly VBoxContainer _body = new(); private readonly Label _big; private string _shown = ""; private bool _choosing; private double _over; public bool Choosing => _choosing;
    public PartyPages() : this(null!) { }
    public PartyPages(OnlineGame g) { _g = g; Layer = 20; _big = UiStyle.Text("", 72, 900, UiStyle.Bone); }
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; _card.Theme = UiStyle.Theme(); _card.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Night, 6, UiStyle.Faint, 1, 28, 22)); _card.SetAnchorsPreset(Control.LayoutPreset.Center); _card.GrowHorizontal = _card.GrowVertical = Control.GrowDirection.Both; _card.CustomMinimumSize = new Vector2(560, 0); _body.AddThemeConstantOverride("separation", 10); _card.AddChild(_body); AddChild(_card); _card.Visible = false;
        _big.HorizontalAlignment = HorizontalAlignment.Center; _big.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide); _big.OffsetTop = 120; _big.AddThemeConstantOverride("outline_size", 12); _big.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f)); AddChild(_big);
    }
    private void Clear(string title) { foreach (Node n in _body.GetChildren()) { _body.RemoveChild(n); n.QueueFree(); } _body.AddChild(UiStyle.Text(title, 30, 900)); if (!_card.Visible) { _card.Visible = true; if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Visible; } }
    private void Hide_() { _shown = ""; if (!_card.Visible) return; _card.Visible = false; if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured; }
    private Button Key(string text, Action a, bool on = true) { var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 46), Disabled = !on }; b.Pressed += a; _body.AddChild(b); return b; }
    private void Row(string name, (string text, string value)[] all, string now, Action<string> pick) { _body.AddChild(UiStyle.Text(name, 14, 750, UiStyle.Dim)); var row = new HBoxContainer(); _body.AddChild(row); foreach (var (t, v) in all) { var b = new Button { Text = t, ToggleMode = true, ButtonPressed = v == now, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 40) }; b.Pressed += () => pick(v); row.AddChild(b); } }
    public static string Name(PartyKind k) => k switch { PartyKind.Duel => "Duel", PartyKind.Feast => "Feast", PartyKind.Free => "Free Play", PartyKind.Survive => "Survival", PartyKind.Story => "Story", _ => "Last one standing" };
    private static string About(PartyKind k) => k switch { PartyKind.Duel => "Two players. Swallow the other one; after 8 minutes the bigger one wins.", PartyKind.Feast => "Who eats most? The swallowed come back after 5 seconds.", PartyKind.Free => "As Feast, with computer rivals and the islands beyond.", PartyKind.Survive => "You are people on foot. Hide until the helicopter comes; help each other up.", PartyKind.Story => "A chapter of the story for two. What both of you eat counts.", _ => "Three or four players. Whoever is swallowed is out." };

    /// <summary>the host's choice before the match is opened</summary>
    public void Choose(PartySetup p)
    {
        _choosing = true; Clear("Host a match"); void Again() => Choose(p.Fit()); Row("Mode", [("Duel", "Duel"), ("Feast", "Feast"), ("Free Play", "Free"), ("Last standing", "Last"), ("Survival", "Survive")], p.Kind.ToString(), v => { p.Kind = Enum.Parse<PartyKind>(v); Again(); }); _body.AddChild(UiStyle.Text(About(p.Kind), 15, 600, UiStyle.Dim, true));
        if (p.Kind != PartyKind.Duel) Row("Players", p.Kind == PartyKind.Last ? [("3", "3"), ("4", "4")] : [("2", "2"), ("3", "3"), ("4", "4")], p.Players.ToString(), v => { p.Players = int.Parse(v); Again(); }); if (p.Kind is PartyKind.Free or PartyKind.Last or PartyKind.Survive) Row(p.Kind == PartyKind.Survive ? "Monsters" : "Computer rivals", [.. p.Kind == PartyKind.Survive ? Array.Empty<(string, string)>() : new[] { ("None", "0") }, ("1", "1"), ("2", "2"), ("3", "3")], p.Rivals.ToString(), v => { p.Rivals = int.Parse(v); Again(); });
        Row("Time of day", [("Morning", "8"), ("Afternoon", "16"), ("Sunset", "18"), ("Night", "22")], ((int)p.Hour).ToString(), v => { p.Hour = int.Parse(v); Again(); }); Row("Weather", [("Clear", "Clear"), ("Rain", "Rain"), ("Storm", "Storm"), ("Mist", "Mist"), ("Snow", "Snow"), ("Changing", "Changing")], p.Weather.ToString(), v => { p.Weather = Enum.Parse<Weather>(v); Again(); }); Key("Open the match", () => { _choosing = false; Hide_(); _g.Host(p.Fit()); }).CallDeferred(Control.MethodName.GrabFocus); if (_g.Go != null) Key("Back", () => { _choosing = false; _g.Back(); });
    }
    public override void _Process(double dt)
    {
        if (_choosing || !_g.OwnPages) return; if (_g.Rules is not { } q || _g.Rejoining || _g.Gone && !_g.HostGone) { if (_card.Visible) Hide_(); _big.Text = ""; return; }
        float back = _g.Me < 0 ? 0 : q.BackIn(_g.Me); _big.Text = q.Stage == PartyPhase.Countdown ? MathF.Ceiling(q.StartsIn).ToString("0") : q.Stage == PartyPhase.Play && back > 0 ? $"Back in {MathF.Ceiling(back):0}" : q.Stage == PartyPhase.Play && back < 0 ? "You are out" + (q.Foot != null ? ". Your friend goes on" : "") : ""; _over = q.Stage == PartyPhase.Over ? _over + dt : 0;
        if (q.Stage == PartyPhase.Lobby) Lobby(q); else if (q.Stage == PartyPhase.Over && _over > 2 && q.Story == null) Result(q); else Hide_();
    }
    private string Who(int actor) => actor == _g.Me ? "You" : _g.Who(actor);
    private bool Changed(string now) { if (now == _shown && _card.Visible) return false; _shown = now; return true; }
    private void Lobby(WorldSim q)
    {
        string now = $"L{q.Seated}{_g.Yes}{_g.Hosting}"; foreach (WorldSim.SeatState s in q.Roster) now += $"{s.In}{s.Yes}{s.Species}"; if (!Changed(now)) return; PartySetup p = q.Party!; Clear(Name(p.Kind)); _body.AddChild(UiStyle.Text(About(p.Kind), 15, 600, UiStyle.Dim, true));
        for (int i = 0; i < p.Players; i++) { var s = q.Roster[i]; _body.AddChild(UiStyle.Text(s.In ? $"{(s.Actor == _g.Me ? "You" : _g.Who(s.Actor))}   {(q.Foot != null ? "" : s.Species.ToString().ToUpperInvariant() + "   ")}{(i == 0 ? "host" : s.Yes ? "ready" : "not ready yet")}" : "Free place", 18, 700, s.In ? UiStyle.Bone : UiStyle.Dim)); }
        if (p.Rivals > 0) _body.AddChild(UiStyle.Text($"{p.Rivals} {(q.Foot != null ? "monster" : "computer rival")}{(p.Rivals > 1 ? "s" : "")}", 18, 700, UiStyle.Dim)); if (_g.Hosting) Key(q.Seated < 2 && q.Story == null ? "Waiting for friends\u2026" : "Start", () => _g.StartMatch(), q.Seated > 1 || q.Story != null).CallDeferred(Control.MethodName.GrabFocus); else Key(_g.Yes ? "Not ready after all" : "I am ready", () => _g.Yes = !_g.Yes).CallDeferred(Control.MethodName.GrabFocus);
    }
    public static string Why(PartyEnd e) => e switch { PartyEnd.Swallowed => "Swallowed whole.", PartyEnd.Time => "Time is up.", PartyEnd.Eaten => "60 % of the island is eaten.", PartyEnd.LastStanding => "One is left.", PartyEnd.PlayersLeft => "The others have left.", PartyEnd.HostLeft => "The host has ended the match.", PartyEnd.Rescued => "The helicopter has got away with whoever was in it.", PartyEnd.LineLost => "The connection to the host was lost. This is what your PC knew.", _ => "" };
    private void Result(WorldSim q)
    {
        string now = $"R{_g.Yes}{_g.HostGone}{q.Seated}"; foreach (WorldSim.SeatState s in q.Roster) now += s.Yes; if (!Changed(now)) return; int place = 0; foreach (Standing s in q.Standings) if (s.Actor == _g.Me) place = s.Place; Clear(place == 1 ? "Victory" : place > 0 ? $"Place {place}" : "The match is over"); _body.AddChild(UiStyle.Text(Why(q.End), 15, 600, UiStyle.Dim, true)); bool eaten = q.Party!.Kind is PartyKind.Feast or PartyKind.Free && q.End != PartyEnd.LineLost;
        if (q.Foot != null) foreach (Standing s in q.Standings) _body.AddChild(UiStyle.Text($"{s.Place}.  {Who(s.Actor)}   {(s.PeakR > 0 ? "rescued" : s.Alive ? "alive" : "swallowed")}   {(int)s.Devoured / 60}:{(int)s.Devoured % 60:00}{(s.Falls > 0 ? $"   down {s.Falls}" : "")}{(s.Kills > 0 ? $"   helped {s.Kills}" : "")}", 18, 700, s.Actor == _g.Me ? UiStyle.Amber : UiStyle.Bone));
        else foreach (Standing s in q.Standings) _body.AddChild(UiStyle.Text($"{s.Place}.  {Who(s.Actor)}   {UiSettings.Length(s.PeakR * Growth.ModelHeight)}   {(eaten ? $"food {s.Devoured:N0}   " : "")}{s.Kills} swallowed{(s.Alive ? "" : "   out")}", 18, 700, s.Actor == _g.Me ? UiStyle.Amber : UiStyle.Bone));
        if (!_g.HostGone) { int yes = 0; foreach (WorldSim.SeatState s in q.Roster) if (s.In && s.Yes) yes++; Key(_g.Yes ? $"Waiting for the others ({yes} of {q.Seated})" : "Rematch", () => _g.Yes = !_g.Yes, q.Seated > 1).CallDeferred(Control.MethodName.GrabFocus); }
    }
}
