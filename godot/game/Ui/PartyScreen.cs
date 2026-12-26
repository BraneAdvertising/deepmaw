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
    public static void Read(string what) { if (what == read || Main.Arg("read") == null) return; read = what; GD.Print("READS " + what); }
    /// <summary>The host's code for friends, large, with a button that copies it; Note: where it works and what helps. "": not shown.</summary>
    public string Code = "", Note = ""; public Action Copy; string key = ""; int light; bool moved; double age;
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
    public override void _Process(double dt) { if (!Visible) { key = ""; return; } age += dt; if (IsInstanceValid(sheet)) { var all = GetViewportRect().Size; float fit = Mathf.Min(1, (all.Y - 12) / Mathf.Max(1, sheet.Size.Y)); /* a full lobby in a low window: all of it smaller, or the buttons lie outside */ sheet.PivotOffset = sheet.Size / 2; sheet.Scale = Vector2.One * fit; if (fit < 1) sheet.Position = (all - sheet.Size) / 2; } }
    Control sheet;

    public void Set(string now, string title, bool good, string line, List<Row> rows, (string Text, bool On, Action Do)[] buttons)
    {
        now = title + now + Code + Note; foreach (var r in rows) now += r.ToString(); if (now == key) return; if (Main.Arg("read") != null) { string all = $"{title} / {line.Replace("\n", " / ")}{(Code + Note == "" ? "" : $" / code {Code} / {Note}")}"; foreach (var r in rows) all += $" [{r.Name}, {r.What}, {r.Right}]"; foreach (var b in buttons) all += b.On ? $" <{b.Text}>" : $" ({b.Text})"; Read(all); } bool first = key.Length == 0 || !key.StartsWith(title), onCopy = GetViewport().GuiGetFocusOwner() is Button { Name: var had } && had == "copy_code"; key = now; if (first) { light = 0; age = 0; } else if (GetViewport().GuiGetFocusOwner() is Button f && IsAncestorOf(f)) light = moved ? 0 : f.GetIndex();   /* it stood beside only because the first button was off */
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); } this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0.5f) }).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(760, 0) }); sheet = p; p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.95f), 4, UiStyle.Faint, 1, 36, 28)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", 12);
        v.Add(UiStyle.Text(title.ToUpper(), 48, 900, good ? UiStyle.Gold : UiStyle.Bone)); if (line.Length > 0) v.Add(UiStyle.Text(line, 16, 620, UiStyle.Bone, true)); Button copy = null; if (Code.Length > 0) { var c = v.Add(new HBoxContainer()); c.AddThemeConstantOverride("separation", 20); var big = c.Add(UiStyle.Text(Code, Code.Length > 10 ? 34 : 44, 900, UiStyle.Lure)); big.Name = "code"; big.SizeFlagsHorizontal = SizeFlags.ExpandFill; copy = c.Add(new Button { Name = "copy_code", Text = "Copy the code", CustomMinimumSize = new Vector2(170, 48), SizeFlagsVertical = SizeFlags.ShrinkCenter }); copy.Pressed += () => Copy?.Invoke(); } if (Note.Length > 0) v.Add(UiStyle.Text(Note, 15, 620, new Color(UiStyle.Bone, 0.85f), true)); foreach (var r in rows) v.Add(Line(r));
        var row = v.Add(new HBoxContainer()); row.AddThemeConstantOverride("separation", 10); for (int i = 0; i < buttons.Length; i++) { var (text, on, act) = buttons[i]; var b = row.Add(EndScreen.Btn(text, i == 0)); b.Disabled = !on; if (i == 0) b.CustomMinimumSize = new Vector2(150, 52); if (buttons.Length > 4) b.AddThemeFontSizeOverride("font_size", 16); b.FocusMode = on ? FocusModeEnum.All : FocusModeEnum.None; b.Pressed += () => { if (age > 0.6) act(); }; if (i == 0 && !on) b.Modulate = new Color(1, 1, 1, 0.45f); }
        var at = row.GetChildOrNull<Button>(light); if (at == null || at.Disabled) foreach (var c in row.GetChildren()) if (c is Button { Disabled: false } q) { at = q; break; } moved = at != null && at.GetIndex() != light && light == 0; if (onCopy && copy != null) at = copy; at?.CallDeferred(Control.MethodName.GrabFocus);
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
