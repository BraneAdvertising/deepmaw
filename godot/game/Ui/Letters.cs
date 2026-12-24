using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>A keyboard on the screen for who holds a gamepad: letters, digits and the signs a name or an address needs. It opens when a field is pressed with the gamepad; with a keyboard the field is typed into as ever.
/// The stick or the cross moves, A types, X deletes, Y is a space, Start is Done, B leaves the text as it was.</summary>
public partial class Letters : Control
{
    LineEdit field; string before, text; bool address, big = true; Label shown; readonly List<List<Button>> rows = new(); Button caps;
    /// <summary>Puts the keyboard behind a field: pressing A on it opens it.</summary>
    public static void For(LineEdit f, Control screen, bool address)
    {
        f.GuiInput += e => { if (e is not InputEventJoypadButton { Pressed: true } || !e.IsActionPressed("ui_accept")) return; f.AcceptEvent(); screen.Add(new Letters { field = f, address = address }); };
    }
    /// <summary>One is open.</summary>
    public static bool Open(Control screen) { foreach (var c in screen.GetChildren()) if (c is Letters l && !l.IsQueuedForDeletion()) return true; return false; }

    public override void _Ready()
    {
        Name = "letters"; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); before = text = field.Text; big = !address && text.Length == 0; var dark = this.Add(new ColorRect { Color = new Color(0, 0.015f, 0.025f, 0.72f), MouseFilter = MouseFilterEnum.Stop }); dark.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var box = mid.Add(new PanelContainer()); box.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("07151b", 0.98f), 6, UiStyle.Faint, 1, 24, 20)); var col = box.Add(new VBoxContainer()); col.AddThemeConstantOverride("separation", 8);
        col.Add(UiStyle.Text(address ? "Your friend's address" : "Your name", 15, 750, UiStyle.Dim)); shown = col.Add(UiStyle.Text("", 28, 800, Colors.White)); shown.CustomMinimumSize = new Vector2(0, 46); shown.ClipText = true;
        foreach (var line in address ? new[] { "1234567890", ".:-qwertyu", "iopasdfghj", "klzxcvbnm_" } : new[] { "1234567890", "qwertyuiop", "asdfghjkl-", "zxcvbnm.'_" })
        {
            var row = Row(col); foreach (var c in line) { var b = Key(row, c.ToString(), 58); string own = c.ToString(); b.Pressed += () => Put(big ? own.ToUpper() : own); }
        }
        var last = Row(col); caps = Key(last, "Capitals", 128); caps.Pressed += () => { big = !big; Draw_(); }; var gap = Key(last, "Space", 128); gap.Pressed += () => Put(" "); gap.Disabled = address; if (address) gap.FocusMode = FocusModeEnum.None; Key(last, "Delete", 128).Pressed += Delete; Key(last, "Done", 128).Pressed += () => Close(true);
        if (address) rows[^1].Remove(gap);
        /* the light stays on this keyboard and comes round at its edges */
        for (int j = 0; j < rows.Count; j++) for (int i = 0; i < rows[j].Count; i++)
            {
                var b = rows[j][i]; Button At(int r, int k) { r = (r + rows.Count) % rows.Count; var l = rows[r]; return l[l.Count == rows[j].Count ? k : Mathf.Clamp((int)((k + 0.5f) * l.Count / rows[j].Count), 0, l.Count - 1)]; }
                b.FocusNeighborLeft = b.GetPathTo(rows[j][(i + rows[j].Count - 1) % rows[j].Count]); b.FocusNeighborRight = b.GetPathTo(rows[j][(i + 1) % rows[j].Count]); b.FocusNeighborTop = b.GetPathTo(At(j - 1, i)); b.FocusNeighborBottom = b.GetPathTo(At(j + 1, i)); b.FocusNext = b.FocusNeighborRight; b.FocusPrevious = b.FocusNeighborLeft;
            }
        var help = col.Add(new RichLine { SizeFlagsHorizontal = SizeFlags.ShrinkCenter }); string P(JoyButton q) => "{" + UiSettings.PadName((int)q) + "}"; help.Set($"{P(JoyButton.X)} delete   {(address ? "" : P(JoyButton.Y) + " space   ")}{P(JoyButton.Start)} done   {P(JoyButton.B)} back", 15, 700); help.CustomMinimumSize = help.Size; Draw_(); rows[address ? 0 : 1][0].GrabFocus();
    }
    HBoxContainer Row(Node to) { var r = to.Add(new HBoxContainer()); r.AddThemeConstantOverride("separation", 6); rows.Add(new()); return r; }
    Button Key(HBoxContainer row, string t, float wide) { var b = row.Add(new Button { Text = t, Name = "k_" + (t == "." ? "dot" : t == ":" ? "colon" : t == "'" ? "mark" : t), CustomMinimumSize = new Vector2(wide, 48), SizeFlagsHorizontal = SizeFlags.ExpandFill }); rows[^1].Add(b); return b; }
    void Put(string c) { if (field.MaxLength > 0 && text.Length >= field.MaxLength) return; text += c; if (big && !address && text.Length == 1) big = false; Draw_(); }
    void Delete() { if (text.Length > 0) text = text[..^1]; Draw_(); }
    void Draw_() { shown.Text = text + "|"; foreach (var r in rows) foreach (var b in r) if (b.Text.Length == 1) b.Text = big ? b.Text.ToUpper() : b.Text.ToLower(); caps.Text = big ? "Small" : "Capitals"; }
    void Close(bool keep)
    {
        string now = keep ? text.Trim() : before; if (IsInstanceValid(field)) { if (field.Text != now) { field.Text = now; field.EmitSignal(LineEdit.SignalName.TextChanged, now); } field.GrabFocus(); } QueueFree();
    }
    public override void _Input(InputEvent e)
    {
        if (IsQueuedForDeletion()) return; if (e.IsActionPressed("ui_cancel")) { Close(false); GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventJoypadButton { Pressed: true } j) { if (j.ButtonIndex == JoyButton.X) Delete(); else if (j.ButtonIndex == JoyButton.Y && !address) Put(" "); else if (j.ButtonIndex == JoyButton.Start) Close(true); else return; GetViewport().SetInputAsHandled(); }
        /* a real keyboard may be there as well */
        else if (e is InputEventKey { Pressed: true } k) { if (k.Keycode == Godot.Key.Backspace) Delete(); else if (k.Unicode > 32) Put(char.ConvertFromUtf32((int)k.Unicode)); else return; GetViewport().SetInputAsHandled(); }
    }
}
