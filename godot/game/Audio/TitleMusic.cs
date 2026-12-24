using System;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The track of the title screen. It comes in when the recordings are read (on another thread, behind the title), goes on while a match is built, and leaves over three seconds when the match can be seen; the match's own track comes in under it (SoundScore).
/// Tests: --titlerec=file.wav --soundfor=30 records what is heard from the title into a duel, begun after --titlefor=10 seconds; --switchat=5 turns the option "New music" over after that time (it is not saved).</summary>
public sealed partial class TitleMusic : Node
{
    /// <summary>LUFS. In a match the bare track lies at -30, under everything else; here it is alone.</summary>
    public const float Level = -24, In = 1.5f, Out = 3;
    /// <summary>Is there a match (or a chapter) to be heard?</summary>
    public Func<bool> Match; public float Now { get; private set; }
    AudioStreamPlayer player; float m; bool none; AudioStream log; AudioEffectRecord tape; float left = Main.ArgF("soundfor", 30);
    public override void _Ready()
    {
        Name = "TitleMusic"; ProcessMode = ProcessModeEnum.Always; SoundBank.Begin();
        if (Main.Arg("titlerec") != null) AudioServer.AddBusEffect(0, tape = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits });
    }
    public override void _Process(double delta)
    {
        if (tape != null) Record((float)delta); if (none) return; bool on = !(Match?.Invoke() ?? false);
        if (on && player != null && SoundBank.Ready is { } b && b.Retuned()) { player.QueueFree(); player = null; Now = 0; }   /* the option "New music" was changed */
        if (player == null) { if (!on || SoundBank.Ready is not { } bank) return; if (bank.One("mus_menu") is not { } t) { none = true; return; } m = t.M; AddChild(player = new AudioStreamPlayer { Stream = t.Stream, Bus = "Music", VolumeDb = -80 }); }
        /* a long picture (a world being built) must not end the fade in one step */
        Now = Mathf.MoveToward(Now, on ? 1 : 0, MathF.Min(0.1f, (float)delta) / (on ? In : Out)); if (Now <= 0) { if (player.Playing) player.Stop(); return; } if (!player.Playing) player.Play(); player.VolumeDb = Level - m + Mathf.LinearToDb(MathF.Max(1e-4f, MathF.Sin(Now * MathF.PI / 2)));
    }
    float turn = Main.ArgF("switchat", 0);
    void Record(float dt)
    {
        if (turn > 0 && (turn -= dt) <= 0) { Ui.UiSettings.NewMusic ^= true; GD.Print($"OPTION New music: {Ui.UiSettings.NewMusic}"); } if (turn < 0 && player != null && log != player.Stream) { log = player.Stream; GD.Print($"TITLE PLAYS a track of {log.GetLength():F0} s"); }
        if (!tape.IsRecordingActive() && left > 0) tape.SetRecordingActive(true); if (left <= 0 || (left -= dt) > 0) return; tape.GetRecording()?.SaveToWav(Main.Arg("titlerec")); tape.SetRecordingActive(false); GD.Print($"TITLE MUSIC {Now:F2}, playing {player?.Playing}"); QuitGuard.Now(GetTree());
    }
}
