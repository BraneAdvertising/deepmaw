#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Concentus;
using Concentus.Enums;
using Deepmaw.Net;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>VOICE AND TEXT on this PC (docs/VOICE.md; who hears whom: core/Net/VoiceNet.cs): microphone, codec, one loudspeaker for each friend, the lines of text. The microphone is opened only while the player has it switched on. Nothing is kept.
/// How a voice sounds, near, over the radio, under water, is the sound lane's (game/Audio/SoundSpeech.cs); while no world can be heard yet, nobody is.</summary>
public sealed partial class VoiceLine : Node
{
    public Action<byte[]> Send = _ => { }; public Func<bool, string, bool> Say = (_, _) => false; public Func<Queue<Spoken>?> Heard = () => null; public Func<Queue<Deepmaw.Net.Line>?> Read = () => null; /* a name by seat; where that one's voice comes from, null: nowhere to be seen */ public Func<int, string> Name_ = s => $"Player {s + 1}"; public Func<int, Vector3?> Place = _ => null; public Func<bool> Making = () => false; public Func<Sounds.SoundSpeech?> Sound = () => null; /* how far a friend can be heard in the air, in metres */ public Func<int, float> Reach = _ => 30; /* the monster this friend plays, and its size; null: a person */ public Func<int, (Core.Species M, float R)?> Beast = _ => null;
    /// <summary>A line of text is being typed: no key is a deed meanwhile.</summary>
    public static bool Typing { get; private set; }
    public bool Speaks { get; private set; } /* this player's own voice goes out now */ public int Out, In, Gaps; /* tests */ const int Rate = 48000, Piece = 960; public const int Shown = 5; const float Fades = 8;

    sealed class Friend { public readonly Pieces Pieces = new(); public readonly IOpusDecoder Reads = OpusCodecFactory.CreateDecoder(Rate, 1); public bool On; public Ear Ear; public float Since = 9; public bool Mute; public float Loud = 1; }
    readonly Dictionary<int, Friend> friends = new(); readonly List<(string Text, float Age)> lines = new(); readonly short[] pcm = new short[Piece]; readonly float[] air = new float[Piece]; double clock; string text = ""; bool team; Label? board;
    AudioStreamPlayer? mic; AudioEffectCapture? takes; readonly List<float> held = new(); double at; ulong opened; readonly BlockingCollection<short[]> raw = new(32); readonly ConcurrentQueue<byte[]> done = new(); Thread? coder; readonly bool fake = Main.Arg("speak") != null; double fakes;

    /// <summary>How loud a friend is for this player, 0 to 2, and silence for one.</summary>
    public void Loud(int seat, float to) => Of(seat).Loud = Mathf.Clamp(to, 0, 2); public void Mute(int seat, bool on) => Of(seat).Mute = on; public bool Muted(int seat) => friends.TryGetValue(seat, out var f) && f.Mute;
    /// <summary>Is this friend heard just now, and over the radio?</summary>
    public bool Speaking(int seat, out bool radio) { radio = false; if (!friends.TryGetValue(seat, out var f) || f.Since > 0.25f || f.Mute) return false; radio = f.Ear.How == Hearing.Radio; return true; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = -20; 
        var over = new CanvasLayer { Layer = 7 }; AddChild(over); over.AddChild(board = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Bottom, LabelSettings = new LabelSettings { FontSize = 18, OutlineSize = 6, OutlineColor = new Color(0, 0, 0, 0.8f), Font = UiStyle.Font(600) } }); board.SetAnchorsPreset(Control.LayoutPreset.BottomLeft); board.GrowVertical = Control.GrowDirection.Begin; board.Position = new Vector2(24, -170);
        coder = new Thread(Codes) { IsBackground = true, Name = "voice" }; coder.Start();
    }
    static void Bus(string name, string to, params AudioEffect[] fx) { if (AudioServer.GetBusIndex(name) >= 0) return; int i = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(i, name); AudioServer.SetBusSend(i, to); foreach (var f in fx) AudioServer.AddBusEffect(i, f); }
    public override void _ExitTree() { Typing = false; Close(); raw.CompleteAdding(); coder?.Join(500); }
    void Codes()
    {
        var e = OpusCodecFactory.CreateEncoder(Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP); e.Bitrate = 24000; e.Complexity = 4; e.UseInbandFEC = true; e.PacketLossPercent = 5; var o = new byte[Talk.Largest];
        try { foreach (var p in raw.GetConsumingEnumerable()) { int n = e.Encode(p, Piece, o, o.Length); if (n > 0 && done.Count < 32) done.Enqueue(o.AsSpan(0, n).ToArray()); } } catch (Exception x) when (x is InvalidOperationException or OpusException) { GD.PushWarning($"The voice could not be coded: {x.Message}"); }
    }

    // ---------------------------------------------------------------- the microphone
    void Open()
    {
        if (mic != null || fake) return; int i = AudioServer.GetBusIndex("Chat_mic"); if (i < 0) { Bus("Chat_mic", "Master", takes = new AudioEffectCapture { BufferLength = 0.3f }); i = AudioServer.GetBusIndex("Chat_mic"); AudioServer.SetBusMute(i, true); /* nobody hears himself */ } else takes = (AudioEffectCapture)AudioServer.GetBusEffect(i, 0); AddChild(mic = new AudioStreamPlayer { Stream = new AudioStreamMicrophone(), Bus = "Chat_mic" }); mic.Play(); opened = Time.GetTicksMsec(); takes.ClearBuffer();
    }
    void Close() { if (mic == null) return; mic.Stop(); mic.QueueFree(); mic = null; held.Clear(); }
    /// <summary>What the microphone gave, at 48000 a second whatever the sound card runs at.</summary>
    void Takes(bool speaks)
    {
        if (takes == null) return; int n = takes.GetFramesAvailable(); if (n <= 0) return; var b = takes.GetBuffer(n); if (!speaks) { held.Clear(); at = 0; return; } double step = AudioServer.GetMixRate() / Rate; float Mono(int i) => 0.5f * (b[i].X + b[i].Y); for (; at < b.Length - 1; at += step) { int i = (int)at; float t = (float)(at - i); held.Add(Mono(i) * (1 - t) + Mono(i + 1) * t); } at -= b.Length - 1; if (at < 0) at = 0;
        while (held.Count >= Piece) { var p = new short[Piece]; float top = 0; for (int i = 0; i < Piece; i++) { top = MathF.Max(top, MathF.Abs(held[i])); p[i] = (short)(Math.Clamp(held[i], -1, 1) * 32000); } held.RemoveRange(0, Piece); /* an open microphone sends only what is louder than the room */ if (top > 0.02f) loud = 0.4f; else loud -= 0.02f; if (UiSettings.Mic == "open" && loud <= 0) continue; raw.TryAdd(p); }
    } float loud;

    public override void _Process(double dt)
    {
        bool on = UiSettings.Chat; if (!on || UiSettings.Mic == "off") Close(); else Open(); Speaks = on && !Typing && (fake || UiSettings.Mic switch { "open" => true, "push" => InputMap.HasAction("talk") && Input.IsActionPressed("talk") && !(MakerPanel.Writes && UiSettings.PadInUse) /* the cross walks over the letters */, _ => false });
        if (mic != null) Takes(Speaks); if (fake && Speaks) { for (fakes += dt; fakes >= 0.02; fakes -= 0.02) { var p = new short[Piece]; for (int i = 0; i < Piece; i++) p[i] = (short)(8000 * Math.Sin(i * 2 * Math.PI * 200 / Rate)); raw.TryAdd(p); } }
        while (done.TryDequeue(out var d)) { if (!on) continue; Out++; Send(d); }
        if (Heard() is { } h) while (h.TryDequeue(out var q)) { if (!on) continue; In++; var f = Of(q.From); f.Pieces.Put(q); }
        if (Read() is { } r) while (r.TryDequeue(out var l)) if (on) { lines.Add(($"{(l.Team ? "[Team] " : "")}{Name_(l.From)}: {l.Text}", 0)); if (lines.Count > 20) lines.RemoveAt(0); PartyScreen.Read($"text: {lines[^1].Text}"); }
        clock += Math.Min(dt, 0.2); while (clock >= 0.02) { clock -= 0.02; foreach (var (s, f) in friends) Plays(s, f); } foreach (var (s, f) in friends) { f.Since += (float)dt; if (Sound() is not { } w) continue; w.Volume(s, f.Loud * UiSettings.Friends); if (Beast(s) is { } b) w.Beast(s, b.M, b.R); else w.Beast(s, null, 1); if (f.Ear.How is Hearing.Near or Hearing.Radio or Hearing.Belly && Place(s) is { } mouth) w.Place(s, mouth, Reach(s), f.Ear.How == Hearing.Radio, f.Ear.How == Hearing.Belly ? 1 : 0); else w.Beside(s); } Shows((float)dt);
    }

    // ---------------------------------------------------------------- the friends
    Friend Of(int seat)
    {
        if (!friends.TryGetValue(seat, out var f)) friends[seat] = f = new(); return f;
    }
    void Plays(int seat, Friend f)
    {
        if (!f.Pieces.Take(out var piece)) { if (f.On) { f.On = false; Sound()?.Ends(seat); } return; } int n; try { if (piece is { } p) { f.Ear = p.Ear; f.Since = 0; n = f.Reads.Decode(p.Data, pcm, Piece, false); } else { Gaps++; n = f.Reads.Decode(ReadOnlySpan<byte>.Empty, pcm, Piece, false); } } catch (OpusException) { return; } /* a broken piece is a gap */ if (f.Mute || Sound() is not { } w) return; f.On = true;
        const float k = 1 / 32768f; for (int i = 0; i < n; i++) air[i] = pcm[i] * k; w.Hear(seat, air, n, Rate);
    }

    // ---------------------------------------------------------------- text
    static readonly string[] Quick = { "Here!", "Help!", "Wait.", "Get on.", "Look out!", "Yes.", "No.", "Thanks!" }; public static IReadOnlyList<string> Phrases => Quick; public void Phrase(int i) => Say(false, Quick[Math.Clamp(i, 0, Quick.Length - 1)]);
    /// <summary>In the Maker Enter makes things, on a page it presses the lit button: there the line opens with Y.</summary>
    bool ByY => Making() || GetViewport().GuiGetFocusOwner() != null;
    public override void _Input(InputEvent e)
    {
        if (!UiSettings.Chat || GetTree().Paused || e is not InputEventKey k) return; if (!Typing) { if (k is { Pressed: true, Echo: false } && !k.CtrlPressed && !k.AltPressed && !MakerPanel.Writes && GetViewport().GuiGetFocusOwner() is not LineEdit && (ByY ? k.PhysicalKeycode == Key.Y : k.Keycode is Key.Enter or Key.KpEnter)) { Typing = true; text = ""; GetViewport().SetInputAsHandled(); } return; }
        GetViewport().SetInputAsHandled(); if (!k.Pressed) return; if (k.Keycode is Key.Enter or Key.KpEnter) { Typing = false; if (text.Trim().Length > 0 && !Say(team, text)) lines.Add(("Too many lines at once", 0)); } else if (k.Keycode == Key.Escape) Typing = false; else if (k.Keycode == Key.Tab) team = !team; else if (k.Keycode == Key.Backspace) text = text.Length == 0 ? "" : text[..^1]; else if (k.Unicode >= 32 && text.Length < Talk.Letters) text += char.ConvertFromUtf32((int)k.Unicode);
    }
    /* tests: a key as a player presses it */ void Press(char c) { var k = c == '\n' ? ByY && !Typing ? Key.Y : Key.Enter : Key.None; _Input(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = c < 32 ? 0 : c, Pressed = true }); }
    public override void _Notification(int what) { if (what == NotificationWMWindowFocusOut) Typing = false; }
    string? writes = Main.Arg("write"); double told = 5, wait = 4;
    void Shows(float dt)
    {
        if (writes != null && (wait -= dt) < 0) { foreach (char ch in "\n" + writes.Replace('_', ' ') + "\n") Press(ch); writes = null; } if (fake && (told -= dt) < 0) { told = 5; GD.Print($"VOICE out {Out} in {In} gaps {Gaps}"); }
        var b = new System.Text.StringBuilder(); for (int i = 0; i < lines.Count; i++) lines[i] = (lines[i].Text, lines[i].Age + dt); int from = lines.Count; for (int i = Math.Max(0, lines.Count - (Typing ? 20 : Shown)); i < lines.Count; i++) if (Typing || lines[i].Age < Fades) { from = i; break; } for (int i = from; i < lines.Count; i++) b.Append(lines[i].Text).Append('\n');
        foreach (int s in friends.Keys) if (Speaking(s, out bool radio)) b.Append(Name_(s)).Append(radio ? " speaks (radio)\n" : " speaks\n"); if (Speaks) b.Append("Your microphone is on\n"); if (Typing) b.Append(team ? "Team: " : "All: ").Append(text).Append("_   (Tab: ").Append(team ? "all" : "team").Append(")"); board!.Text = b.ToString(); board.Visible = b.Length > 0;
    }
}
