using System;
using Deepmaw.Game.Net;
using Godot;

namespace Deepmaw.Ui;

/// <summary>How loud the microphone is, to see that it works. It listens only while this bar is on the screen and the microphone is switched on; nothing is kept or sent. In a match the talk itself has the microphone open and says how loud it is.</summary>
public partial class MicMeter : Control
{
    AudioStreamPlayer mic; AudioEffectCapture takes; float level, top; ulong opened; bool heard;
    public override void _Ready() { CustomMinimumSize = new Vector2(0, 18); SizeFlagsHorizontal = SizeFlags.ExpandFill; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    public override void _ExitTree() => Close();
    void Close() { if (mic == null) return; mic.Stop(); mic.QueueFree(); mic = null; }
    void Open()
    {
        if (mic != null) return; VoiceLine.MayListen(); int i = AudioServer.GetBusIndex("Mic_try"); if (i < 0) { i = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(i, "Mic_try"); AudioServer.AddBusEffect(i, new AudioEffectCapture { BufferLength = 0.2f }); AudioServer.SetBusMute(i, true); /* nobody hears himself */ } takes = (AudioEffectCapture)AudioServer.GetBusEffect(i, 0); takes.ClearBuffer(); AddChild(mic = new AudioStreamPlayer { Stream = new AudioStreamMicrophone(), Bus = "Mic_try" }); mic.Play(); opened = Time.GetTicksMsec(); heard = false;
    }
    /// <summary>0 to 1 from the largest swing: from a whisper (-50 dB) to too loud.</summary>
    public static float Shown(float swing) => swing <= 1e-5f ? 0 : Mathf.Clamp(1 + 20 * MathF.Log10(swing) / 50, 0, 1);
    public override void _Process(double dt)
    {
        bool on = IsVisibleInTree() && UiSettings.Chat && UiSettings.Mic != "off"; float now = 0; if (VoiceLine.Now != null || !on) Close(); if (on) { if (VoiceLine.Now is { } l) now = l.Level; else { Open(); int n = takes.GetFramesAvailable(); if (n > 0) foreach (var f in takes.GetBuffer(n)) now = MathF.Max(now, MathF.Max(MathF.Abs(f.X), MathF.Abs(f.Y))); } } heard |= now > 0.002f;
        float to = Shown(now); level = to > level ? to : MathF.Max(to, level - 1.6f * (float)dt); top = MathF.Max(level, top - 0.35f * (float)dt); if (IsVisibleInTree()) QueueRedraw();
    }
    public override void _Draw()
    {
        var z = Size; DrawRect(new Rect2(0, z.Y / 2 - 5, z.X, 10), new Color(UiStyle.Bone, 0.14f)); if (UiSettings.Mic == "off" || !UiSettings.Chat) return; DrawRect(new Rect2(0, z.Y / 2 - 5, z.X * level, 10), level > 0.95f ? UiStyle.Red : UiStyle.Lure); DrawRect(new Rect2(z.X * top - 2, z.Y / 2 - 7, 2, 14), UiStyle.Bone);
    }
    /// <summary>Three seconds open and not a sound: something is wrong with it.</summary>
    public bool Silent => mic != null && !heard && Time.GetTicksMsec() - opened > 3000;
}
