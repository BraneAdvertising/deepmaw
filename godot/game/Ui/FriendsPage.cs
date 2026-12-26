using System;
using System.Collections.Generic;
using Deepmaw.Game.Net;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Who is in the match with you, and how loud each of them is: one row for each, silence on one button. The same rows in the lobby (FriendsScreen) and in the menu during a match.</summary>
public static class FriendsPage
{
    /// <summary>Puts the rows into a column. The first thing that can be lit, or null when nobody is there.</summary>
    public static Control Fill(VBoxContainer v, VoiceLine line)
    {
        Control first = null; var all = line?.Others() ?? new List<(int, string)>(); if (!UiSettings.Chat) { v.Add(UiStyle.Text("Voice and text online are off. Settings, Voice switches them on.", 16, 650, UiStyle.Amber, true)); return null; } if (all.Count == 0) { v.Add(UiStyle.Text("Nobody else is here yet.", 16, 650, UiStyle.Dim)); return null; }
        foreach (var (seat, name) in all)
        {
            int s = seat; var r = v.Add(new HBoxContainer { Name = $"friend_{s}" }); r.AddThemeConstantOverride("separation", 14); var l = r.Add(UiStyle.Text(name, 17, 800)); l.CustomMinimumSize = new Vector2(140, 40); l.VerticalAlignment = VerticalAlignment.Center; l.ClipText = true;
            var slide = r.Add(new HSlider { Name = "loud", MinValue = 0, MaxValue = 2, Step = 0.1, Value = line.LoudOf(s), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, FocusMode = Control.FocusModeEnum.All }); var pc = r.Add(UiStyle.Text($"{line.LoudOf(s) * 100:0}%", 14, 800)); pc.CustomMinimumSize = new Vector2(52, 0); pc.HorizontalAlignment = HorizontalAlignment.Right; pc.VerticalAlignment = VerticalAlignment.Center; slide.ValueChanged += x => { line.Loud(s, (float)x); pc.Text = $"{x * 100:0}%"; };
            var mute = r.Add(new Button { Name = "mute", ToggleMode = true, ButtonPressed = line.Muted(s), CustomMinimumSize = new Vector2(96, 40) }); void Show() { mute.Text = line.Muted(s) ? "Muted" : "Mute"; l.Modulate = new Color(1, 1, 1, line.Muted(s) ? 0.5f : 1); slide.Modulate = l.Modulate; } mute.Toggled += on => { line.Mute(s, on); Show(); }; Show(); first ??= slide;
        }
        v.Add(UiStyle.Text("Muted: you hear nothing of them and read none of their lines. They are not told.", 14, 600, UiStyle.Dim, true)); return first;
    }
}

/// <summary>The rows over the lobby. Back, Escape or B closes it.</summary>
public partial class FriendsScreen : Control
{
    public Action Closed;
    public void Open(VoiceLine line)
    {
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); } SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = UiStyle.Theme(); this.Add(new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0.6f) }).SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var mid = this.Add(new CenterContainer()); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var p = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(620, 0) }); p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.012f, 0.04f, 0.055f, 0.97f), 4, UiStyle.Faint, 1, 32, 26)); var v = p.Add(new VBoxContainer()); v.AddThemeConstantOverride("separation", 12);
        v.Add(UiStyle.Text("FRIENDS' VOICES", 34, 900)); var first = FriendsPage.Fill(v, line); var back = v.Add(EndScreen.Btn("Back", true)); back.Name = "friends_back"; back.Pressed += Close; Visible = true; (first ?? back).CallDeferred(Control.MethodName.GrabFocus); PartyScreen.Read("friends' voices" + (line == null ? "" : ": " + string.Join(", ", line.Others().ConvertAll(static q => q.Name))));
    }
    public void Close() { if (!Visible) return; Visible = false; Closed?.Invoke(); }
    public override void _Input(InputEvent e) { if (Visible && e.IsActionPressed("ui_cancel")) { GetViewport().SetInputAsHandled(); Close(); } }
}
