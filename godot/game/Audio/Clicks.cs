using Godot;

namespace Deepmaw.Sounds;

/// <summary>The voice of the interface, everywhere: a soft tick when the light moves to another button, the click of a button, a lower one for Back, a deep one for Start; stars and numbers of the result page. All from recordings that were there, at other speeds.</summary>
public sealed partial class Clicks : Node
{
    public static Clicks It { get; private set; } AudioStreamPlayer p, soft; ulong last, moved; Node home;
    public override void _Ready() { It = this; Name = "Clicks"; ProcessMode = ProcessModeEnum.Always; AddChild(p = new AudioStreamPlayer { Bus = "Effects" }); AddChild(soft = new AudioStreamPlayer { Bus = "Effects" }); GetTree().NodeAdded += Found; GetViewport().GuiFocusChanged += Lit; foreach (var n in GetTree().Root.FindChildren("*", "BaseButton", true, false)) Found(n); if (Main.Arg("clicktest") != null) GetTree().CreateTimer(6).Timeout += () => { foreach (var n in GetTree().Root.FindChildren("*", "BaseButton", true, false)) if (n is BaseButton { Visible: true } b) { b.EmitSignal(BaseButton.SignalName.Pressed); break; } }; }
    public override void _ExitTree() { GetTree().NodeAdded -= Found; GetViewport().GuiFocusChanged -= Lit; if (It == this) It = null; }
    void Found(Node n) { if (n is BaseButton b) b.Pressed += () => Press(b); }
    void Press(BaseButton b) { string n = b.Name; if (n == "start" || n == "continue" || n == "open") { Say("ui", 0.62f, -27); Say("feel.woosh", 0.8f, -33, true); } else if (n == "back") Say("ui", 0.8f, -31); else Say("ui", b.ToggleMode ? 1.18f : 1, -30); }
    /// <summary>The light has moved. Not in the same moment as a click, and not when a page has just opened and put it somewhere.</summary>
    void Lit(Control c) { ulong now = Time.GetTicksMsec(); if (c is BaseButton && now > last + 90 && now > moved + 45) Say("ui", 1.55f, -41, true); moved = now; }
    /// <summary>A page opens: what puts the light on it is no key of the player's.</summary>
    public void Hush() => last = Time.GetTicksMsec();
    public void Star(int i) => Say("feel.pickup", 0.9f + 0.18f * i, -25); public void Count() => Say("ui", 1.9f, -40, true); public void Best() => Say("feel.combo3", 1, -26, true);
    void Say(string what, float speed, float loud, bool beside = false)
    {
        if (!IsInstanceValid(this) || SoundBank.Ready?.One(what) is not { } t) return; var q = beside ? soft : p; q.Stream = t.Stream; q.PitchScale = speed; q.VolumeDb = loud - t.M; q.Play(); if (!beside) last = Time.GetTicksMsec(); if (Main.Arg("soundlog") != null) GD.Print($"CLICK {what} {speed:0.00}");
    }
}
