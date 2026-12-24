using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Deepmaw.Ui;

/// <summary>Everybody whose work is in the game, with title, licence and source, as their licences ask: assets/credits.json, made by tools/port/credits.py from LICENSES.md and docs/PORT_SOUND.md, and what the engine itself says about its parts.
/// One long text that is scrolled with up and down, the stick or the wheel.</summary>
public partial class CreditsPage : RichTextLabel
{
    /// <summary>Where the light goes from the top of the page.</summary>
    public Control Up; public const string File = "res://assets/credits.json"; double held; float at;
    sealed record Row(string t, string a, string l, string u, int c = 0); sealed record Part(string name, Row[] rows); sealed record Note(string name, string text); sealed record All(Part[] parts, Note[] texts);
    /// <summary>How many works stand on the page; 0: the list is not in the package.</summary>
    public int Works { get; private set; }

    public override void _Ready()
    {
        Name = "credits"; SizeFlagsVertical = SizeFlags.ExpandFill; FocusMode = FocusModeEnum.All; ScrollActive = true; SelectionEnabled = false; ShortcutKeysEnabled = false; AutowrapMode = TextServer.AutowrapMode.WordSmart; AddThemeFontOverride("normal_font", UiStyle.Font(600)); AddThemeFontSizeOverride("normal_font_size", 15); AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        All all = null; try { all = JsonSerializer.Deserialize<All>(FileAccess.GetFileAsString(File)); } catch (JsonException) { }
        if (all == null) { AddText("The list of credits is missing. It stands in LICENCES.txt beside the game."); return; }
        Say("DEEPMAW uses the work of many people. Thank you.\n", 15, 650, UiStyle.Bone);
        foreach (var p in all.parts)
        {
            Head(p.name); foreach (var r in p.rows)
            {
                Works++; Say(r.t + "\n", 15, 700, UiStyle.Bone); if (r.l.Length == 0) { AddText("\n"); continue; }
                Say($"{r.a}, {r.l}{(r.c == 1 ? ", changed" : "")}\n", 13, 600, UiStyle.Dim); if (r.u.Length > 0) Say(r.u + "\n", 12, 500, UiStyle.Dim); AddText("\n");
            }
        }
        Head("Licences"); Say("CC0 1.0: creativecommons.org/publicdomain/zero/1.0\nCC BY 4.0: creativecommons.org/licenses/by/4.0\n\n", 13, 600, UiStyle.Dim); foreach (var n in all.texts) { Say(n.name + "\n", 15, 700, UiStyle.Bone); Say(n.text + "\n\n", 12, 500, UiStyle.Dim); }
        Say("Godot Engine, and all others named here under the MIT licence\n", 15, 700, UiStyle.Bone); Say(Engine.GetLicenseText().Trim() + "\n\n", 12, 500, UiStyle.Dim);
        Head("Inside the Godot Engine"); var used = new SortedSet<string>(StringComparer.Ordinal); foreach (var c in Engine.GetCopyrightInfo())
        {
            Say((string)c["name"] + "\n", 13, 700, UiStyle.Bone); foreach (var q in (Godot.Collections.Array)c["parts"]) { var d = (Godot.Collections.Dictionary)q; foreach (var w in (Godot.Collections.Array)d["copyright"]) Say("\u00a9 " + (string)w + "\n", 12, 500, UiStyle.Dim); Say((string)d["license"] + "\n", 12, 500, UiStyle.Dim); }
            AddText("\n");
        }
        foreach (var (k, v) in Engine.GetLicenseInfo()) { Say((string)k + "\n", 13, 700, UiStyle.Bone); Say(((string)v).Trim() + "\n\n", 12, 500, UiStyle.Dim); }
    }
    void Head(string t) => Say(t + "\n", 19, 850, UiStyle.Amber);
    void Say(string t, int size, int weight, Color c) { PushFont(UiStyle.Font(weight), size); PushColor(c); AddText(t); Pop(); Pop(); }

    public override void _GuiInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_up") && GetVScrollBar().Value <= 0) { Up?.GrabFocus(); AcceptEvent(); return; }
        foreach (var a in new[] { "ui_up", "ui_down", "ui_left", "ui_right" }) if (e.IsAction(a)) AcceptEvent();
        if (e.IsActionPressed("ui_page_down", true)) { Move(0.9f * Size.Y); AcceptEvent(); } else if (e.IsActionPressed("ui_page_up", true)) { Move(-0.9f * Size.Y); AcceptEvent(); }
    }
    void Move(float d) { var b = GetVScrollBar(); b.Value += d; at = (float)b.Value; }
    public override void _Process(double dt)
    {
        if (!HasFocus() || !IsVisibleInTree()) { held = 0; return; } float dir = Input.GetAxis("ui_up", "ui_down"); if (Mathf.Abs(dir) < 0.3f) { held = 0; return; }
        if (held == 0) at = (float)GetVScrollBar().Value; held += dt; at = Mathf.Clamp(at + dir * (float)dt * (260 + 900 * (float)Math.Min(2.5, held)), 0, (float)Math.Max(0, GetVScrollBar().MaxValue - Size.Y)); GetVScrollBar().Value = at;   /* the longer, the faster */
    }
}
