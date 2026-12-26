using System;
using System.Collections.Generic;
using Deepmaw.Net;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Lobby and result of an online match: a title, one line, who is there with their monsters, and what can be done. GameLink fills it; it is built anew only when the key changes, and the light stays where it was.</summary>
public partial class PartyScreen : Control
{
    /// <summary>Species "" = a free place. Lit: ready, or still alive at the end.</summary>
    public readonly record struct Row(string Species, string Name, string What, string Right, bool Me, bool Lit);
    /// <summary>instead of a species: a person on foot</summary>
    public const string OnFoot = "person";
    static string read = ""; /// <summary>--read: prints what stands on the screen, for tests with several programs (tools/port/net_pages.js)</summary>
    public static void Read(string what) { if (what == read || Deepmaw.Main.Arg("read") == null) return; read = what; GD.Print("READS " + what); }
    /// <summary>The host's code for friends, large, with a button that copies it; Note: where it works and what helps. "": not shown.</summary>
    public string Code = "", Note = ""; public Action Copy; string key = "", light = "", stands = ""; double age;
    /// <summary>One thing that can be done, and where its button stands: At = Main (large, below), Plain (beside it), Out_ (apart from the others), Role_ (in the own row) and Face_ + species (under it when asked for, "*": the present one), Talk_ (beside the title), Way_ (with the code).</summary>
    public readonly record struct Choice(string Text, bool On, Action Do, string At); public const string Main = "main", /* in the place of Main when nothing is left to do: says so, keeps the light, and a second press does nothing */ Rest = "rest", Plain = "plain", Out_ = "out", Role_ = "role", Face_ = "face:", Talk_ = "talk", Way_ = "way", /* each on a line of its own */ Wide = "wide";
    public static string Name(PartyKind k) => k switch { PartyKind.Duel => "Duel", PartyKind.Feast => "Feast", PartyKind.Free => "Free Play", PartyKind.Survive => "Survival", PartyKind.Make => "Maker", PartyKind.Story => "Story", _ => "Last one standing" };
    /// <summary>what becomes of friends who are swallowed: the same words for all, before the match and in it</summary>
    public const string Hatch = "Swallowed friends hatch again, small.", Out = "Swallowed friends are out.";
    /// <summary>A friend is swallowed or back: the same sentence on every screen. me: it is said to that one itself; left: seconds until it hatches, -1: it is out.</summary>
    public static (string big, string small) Eaten(string whom, string by, bool me, float left) => ($"{(me ? "You were" : whom + " was")} swallowed{(by.Length > 0 ? " by " + by : "")}", left < 0 ? $"{(me ? "You are" : whom + " is")} out" : $"{(me ? "You hatch" : whom + " hatches")} again in {MathF.Ceiling(left):0} s, small");
    public static (string big, string small) Hatched(string whom, bool me) => ($"{(me ? "You have" : whom + " has")} hatched again", $"Nobody can grab {(me ? "you" : "it")} for {Deepmaw.Net.WorldSim.HatchSafe:0} seconds");
    public static string About(PartySetup p) => (p.Hunted ? "One of you is the monster, the others hide among the people of the town until the helicopter comes. If it sees you clearly, it knows you. After each round the next one is the monster." : About(p.Kind)) + (p.Kind is PartyKind.Feast or PartyKind.Free ? " " + (p.Out ? Out : Hatch) : "");
    public static string About(PartyKind k) => k switch { PartyKind.Duel => "Two players. Swallow the other one; when the clock runs out, the bigger one wins.", PartyKind.Feast => "Eat the most before 60% of the island is gone.", PartyKind.Free => "Like Feast, with computer rivals and the islands beyond.", PartyKind.Survive => "You are people on foot. Hide from the monsters until the helicopter comes, and help each other up.", PartyKind.Make => "Type a thing and it is there: all of you are makers, or some are makers and others the monsters. Ride together what one of you made.", PartyKind.Story => "Play a chapter of your story with a friend. What both of you eat counts, and you fall together. The host's saved game goes on.", _ => "Three or four players. Whoever is swallowed is out." };
    public static string Why(PartyEnd e) => e switch { PartyEnd.Swallowed => "Swallowed whole.", PartyEnd.Time => "The time is up.", PartyEnd.Eaten => "Most of the island is eaten.", PartyEnd.LastStanding => "Only one is left.", PartyEnd.PlayersLeft => "The others have left.", PartyEnd.HostLeft => "The host has left.", PartyEnd.Driven => "The monsters had enough and ran back into the sea.", PartyEnd.Rescued => "The helicopter got away.", PartyEnd.ChapterWon => "Chapter complete.", PartyEnd.ChapterLost => "Knocked down too often.", PartyEnd.LineLost => "Lost connection to the host. These are the last known results.", _ => "" };
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); }
    public override void _Process(double dt) { if (!Visible) { key = ""; return; } age += dt; if (IsInstanceValid(sheet)) { var all = GetViewportRect().Size; float fit = Mathf.Min(1, Mathf.Min((all.Y - 12) / Mathf.Max(1, sheet.Size.Y), (all.X - 12) / Mathf.Max(1, sheet.Size.X))); /* a full lobby in a low window: all of it smaller, or the buttons lie outside */ sheet.PivotOffset = sheet.Size / 2; sheet.Scale = Vector2.One * fit; if (fit < 1) sheet.Position = (all - sheet.Size) / 2; } }
    Control sheet;

    public void Set(string now, string title, bool good, string line, List<Row> rows, params Choice[] choices)
    {
        string asked = now; now = title + now + Code + Note; foreach (var r in rows) now += r.ToString(); foreach (var c in choices) now += c.Text + c.On + c.At; if (now == key) return; if (Deepmaw.Main.Arg("read") != null) { string all = $"{title} / {line.Replace("\n", " / ")}{(Code + Note == "" ? "" : $" / code {Code} / {Note}")}"; foreach (var r in rows) all += $" [{r.Name}, {r.What}, {r.Right}]"; foreach (var b in choices) all += b.On ? $" <{b.Text}>" : $" ({b.Text})"; Read(all); } bool first = key.Length == 0 || !key.StartsWith(title); key = now; if (first) { light = Main; age = 0; reasons = faces = false; } else if (GetViewport().GuiGetFocusOwner() is Button f && IsAncestorOf(f)) light = Slot(f) == stands && stands.Length > 0 ? Main : Slot(f);   /* it stood beside only because the first button was off */ all.Clear(); again = () => Set(asked, title, good, line, rows, choices);
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); } this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0.5f) }).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(760, 0) }); sheet = p; p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.95f), 4, UiStyle.Faint, 1, 36, 28)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", 12);
        var head = v.Add(new HBoxContainer()); var name = head.Add(UiStyle.Text(title.ToUpper(), 48, 900, good ? UiStyle.Gold : UiStyle.Bone)); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; foreach (var c in choices) if (c.At == Talk_) Small(head, c, 120); if (line.Length > 0) v.Add(UiStyle.Text(line, 16, 620, UiStyle.Bone, true));
        if (Code.Length + Note.Length > 0)
        {   /* the way in, all of it in one place: the code, what one does with it, and where it works; the reasons only when somebody asks */
            var plate = v.Add(new PanelContainer()); plate.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(UiStyle.Lure, 0.07f), 4, new Color(UiStyle.Lure, 0.3f), 1, 18, 12)); var way = plate.Add(new VBoxContainer()); way.AddThemeConstantOverride("separation", 6); if (Code.Length > 0) { var c = way.Add(new HBoxContainer()); c.AddThemeConstantOverride("separation", 10); var big = c.Add(UiStyle.Text(Code, Code.Length > 10 ? 30 : 42, 900, UiStyle.Lure)); big.Name = "code"; big.SizeFlagsHorizontal = SizeFlags.ExpandFill; var copy = Small(c, new("Copy", true, () => Copy?.Invoke(), "copy"), 90); copy.Name = "copy_code"; foreach (var q in choices) if (q.At == Way_) Small(c, q, 226); } else foreach (var q in choices) if (q.At == Way_) Small(way, q, 226);
            var (say, why) = Split(Note); var low = way.Add(new HBoxContainer()); low.AddThemeConstantOverride("separation", 10); var words = low.Add(UiStyle.Text(reasons ? Note : say, 15, 650, UiStyle.Bone, true)); words.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (why.Length > 0) Small(low, Fold(reasons ? "Less" : "Why?", "fold:why", () => reasons = !reasons), 90);
        }
        foreach (var r in rows) { var b = v.Add(Line(r)); if (r.Me) Own(v, b, choices); }
        { int n = 0; GridContainer two = null; foreach (var c in choices) if (c.At == Wide) { two ??= v.Add(new GridContainer { Columns = 2 }); two.AddThemeConstantOverride("h_separation", 10); two.AddThemeConstantOverride("v_separation", 10); var b = Put(two, c with { At = "wide" + n++ }, false); b.CustomMinimumSize = new Vector2(335, 52); } }
        /* below: what the match waits for, and well apart from it the way out */
        var row = v.Add(new HBoxContainer { Name = "below" }); row.AddThemeConstantOverride("separation", 10); foreach (var c in choices) if (c.At == Rest) { var b = Put(row, c, false); b.SizeFlagsStretchRatio = 2; b.CustomMinimumSize = new Vector2(150, 52); foreach (var s in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(s, UiStyle.Box(new Color(UiStyle.Bone, 0.05f), 3)); } else if (c.At is Main or Plain) { var b = Put(row, c, c.At == Main); if (c.At == Main) b.CustomMinimumSize = new Vector2(150, 52); } foreach (var c in choices) if (c.At == Out_) { row.Add(new Control { CustomMinimumSize = new Vector2(60, 0) }); var b = Put(row, c, false); b.SizeFlagsHorizontal = SizeFlags.Fill; b.CustomMinimumSize = new Vector2(150, 52); }
        Button at = null; foreach (var b in all) if (Slot(b) == light && !b.Disabled) { at = b; break; } if (at == null) foreach (var want in new[] { Main, Rest, "copy", "" }) { at = all.Find(b => !b.Disabled && (want.Length == 0 || Slot(b) == want)); if (at != null) break; } stands = at != null && light is Main or Rest && Slot(at) != light ? Slot(at) : ""; at?.CallDeferred(Control.MethodName.GrabFocus);
    }
    readonly List<Button> all = new(); static string Slot(Button b) => b.HasMeta("slot") ? (string)b.GetMeta("slot") : "";
    /// <summary>the button the match waits for: the first one below</summary>
    public static bool IsMain(Button b) => Slot(b) == Main;
    Button Put(Node to, Choice c, bool main) { var b = to.Add(EndScreen.Btn(c.Text, main)); b.Disabled = !c.On; b.FocusMode = c.On ? FocusModeEnum.All : FocusModeEnum.None; if (main && !c.On) b.Modulate = new Color(1, 1, 1, 0.45f); b.SetMeta("slot", c.At == Plain ? c.Text : c.At); b.Pressed += () => { if (age > 0.6) c.Do(); }; all.Add(b); return b; }
    /// <summary>a small button beside the thing it is about</summary>
    Button Small(Node to, Choice c, float w) { var b = Put(to, c, false); b.AddThemeFontSizeOverride("font_size", 15); b.CustomMinimumSize = new Vector2(w, 40); b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; b.SizeFlagsVertical = SizeFlags.ShrinkCenter; return b; }
    bool reasons, faces; Action again;
    /// <summary>A button that opens or closes a part of the page; the light stays on it.</summary>
    Choice Fold(string text, string at, Action turn) => new(text, true, () => { turn(); key += "?"; again?.Invoke(); }, at);
    /// <summary>What everybody has to know at once (whole sentences, about a line), and the rest.</summary>
    public static (string Say, string Why) Split(string note) { int end = 0; for (int i = 0; i + 1 < note.Length; i++) if (note[i] == '.' && note[i + 1] == ' ') { if (i > 112 && end > 0) break; end = i + 1; } if (note.Length <= 125 || end == 0) return (note, ""); return (note[..end], note[end..].Trim()); }
    /// <summary>In the own row what else one could be; the four monsters below it only when asked for (the own one ringed).</summary>
    void Own(Node v, Block line, Choice[] choices)
    {
        bool some = Array.Exists(choices, static c => c.At.StartsWith(Face_)); if (!some && !Array.Exists(choices, static c => c.At == Role_)) return; var side = line.Add(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End }); side.AddThemeConstantOverride("separation", 8); side.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); side.OffsetLeft = 320; side.OffsetRight = -104;
        if (some) Small(side, Fold(faces ? "Done" : "Change", "fold:faces", () => faces = !faces), 88); foreach (var c in choices) if (c.At == Role_) Small(side, c, 166).AddThemeFontSizeOverride("font_size", 14);
        if (!some || !faces) return; var h = v.Add(new HBoxContainer { Name = "own" }); h.AddThemeConstantOverride("separation", 8); h.Add(new Control { CustomMinimumSize = new Vector2(58, 0) });
        foreach (var c in choices) if (c.At.StartsWith(Face_)) { string who = c.At[Face_.Length..]; bool mine = who.EndsWith('*'); who = who.TrimEnd('*'); var b = Put(h, c with { At = Face_ + who }, false); b.Text = ""; b.TooltipText = c.Text; b.CustomMinimumSize = new Vector2(118, 84); b.SizeFlagsHorizontal = SizeFlags.Fill; string called = c.Text[3..]; var pic = b.Add(new Block { MouseFilter = MouseFilterEnum.Ignore }); pic.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); pic.Paint = p => { var at = new Vector2(p.Size.X / 2, 34); p.Face(UiStyle.Portrait(who), at, 26, new Color(1, 1, 1, mine ? 1 : 0.8f)); if (mine) p.Arc(at, 28.5f, 0, Mathf.Tau, UiStyle.Amber, 3); p.Say(called, at.X, 77, 13, 800, mine ? UiStyle.Amber : UiStyle.Bone, 0); }; }
    }
    static Block Line(Row r)
    {
        var b = new Block { CustomMinimumSize = new Vector2(0, 54), MouseFilter = MouseFilterEnum.Ignore }; b.Paint = p =>
        {
            bool there = r.Species.Length > 0; p.Box(new Rect2(0, 0, p.Size.X, 54), UiStyle.Box(new Color(UiStyle.Bone, r.Me ? 0.12f : 0.05f), 4)); var c = new Vector2(32, 27); if (!there) { p.Arc(c, 21, 0, Mathf.Tau, new Color(UiStyle.Bone, 0.25f), 2); p.Say(r.Name, 66, 33, 17, 650, UiStyle.Dim); return; }
            p.Disc(c, 22, new Color("0b2630")); if (r.Species == OnFoot) { var bone = new Color(UiStyle.Bone, r.Lit ? 1 : 0.55f); p.Disc(c + new Vector2(0, -8), 5.5f, bone); p.Disc(c + new Vector2(0, 5), 7.5f, bone); p.Box(new Rect2(c.X - 7.5f, c.Y + 5, 15, 9), UiStyle.Box(bone, 1)); } else p.Face(UiStyle.Portrait(r.Species), c, 22, new Color(1, 1, 1, r.Lit ? 1 : 0.55f)); p.Say(r.Name, 66, 34, 19, 850, r.Me ? UiStyle.Amber : Colors.White); p.Say(r.What, 230, 33, 15, 700, UiStyle.Dim); p.Say(r.Right, p.Size.X - 18, 33, 16, 750, r.Lit ? Colors.White : UiStyle.Dim, 1);
        }; return b;
    }
}
