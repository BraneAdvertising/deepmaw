using Godot;

namespace Deepmaw.Sounds;

/// <summary>The web version's tick when a button of a menu is pressed (js/ui.js). It finds the buttons by itself; no page has to ask for it.</summary>
public sealed partial class Clicks : Node
{
    AudioStreamPlayer p; float m;
    public override void _Ready() { Name = "Clicks"; ProcessMode = ProcessModeEnum.Always; AddChild(p = new AudioStreamPlayer { Bus = "Effects" }); GetTree().NodeAdded += Found; foreach (var n in GetTree().Root.FindChildren("*", "BaseButton", true, false)) Found(n); if (Main.Arg("clicktest") != null) GetTree().CreateTimer(6).Timeout += () => { foreach (var n in GetTree().Root.FindChildren("*", "BaseButton", true, false)) if (n is Button b && b.IsVisibleInTree() && !b.Disabled && b.Text.ToLower().Contains("settings")) { b.EmitSignal(BaseButton.SignalName.Pressed); break; } GetTree().CreateTimer(1).Timeout += () => QuitGuard.Now(GetTree()); }; }   /* --clicktest: presses Settings once */
    public override void _ExitTree() => GetTree().NodeAdded -= Found;
    void Found(Node n) { if (n is BaseButton b) b.Pressed += Tick; }
    void Tick() { if (!IsInstanceValid(this) || SoundBank.Ready?.One("ui") is not { } t) return; p.Stream = t.Stream; p.VolumeDb = -30 - t.M; p.Play(); if (Main.Arg("soundlog") != null) GD.Print("CLICK"); }
}
