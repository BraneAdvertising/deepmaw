using System; using System.Collections.Generic; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Says the recorded lines: many lie in one file, so a line is a start and an end. A radio, a loudspeaker and the newsreel sound like what they are (web: voiceFx in js/vo.js); each way of speaking is a bus of its own that ends in Voices.</summary>
public partial class VoiceBox : Node
{
    const string Dir = "res://assets/story/vo/"; readonly Dictionary<string, AudioStream> files = new(); AudioStreamPlayer voice, fx; double left; AudioStreamWav beep; public bool Speaking => left > 0;
    public static Voice Lines() => FileAccess.FileExists(Dir + "lines.json") ? new Voice(FileAccess.GetFileAsString(Dir + "lines.json")) : new Voice();
    public override void _Ready()
    {
        Way("reel", 230, 4300, 0.12f, 1); Way("radio", 480, 2800, 0.45f, 0); Way("pa", 320, 3600, 0.25f, 0); Way("tinny", 520, 2600, 0.15f, 0); Way("air", 160, 5200, 0, 0); AddChild(voice = new AudioStreamPlayer { Bus = "Voices" }); AddChild(fx = new AudioStreamPlayer { Bus = "Effects" });
        foreach (var f in new[] { "p", "c1", "c2", "c3", "c4", "c5", "c6", "c7", "c8", "c9", "c10", "c11", "x3", "x1", "x2" }) if (ResourceLoader.Exists(Dir + f + ".mp3")) files[f] = GD.Load<AudioStream>(Dir + f + ".mp3"); beep = Tone(); sonar = Sonar();
    }
    static void Way(string name, float from, float to, float drive, float db)
    {
        string bus = "Voice_" + name; if (AudioServer.GetBusIndex(bus) >= 0) return; int i = AudioServer.BusCount; AudioServer.AddBus(i); AudioServer.SetBusName(i, bus); AudioServer.SetBusSend(i, "Voices"); AudioServer.SetBusVolumeDb(i, db);
        AudioServer.AddBusEffect(i, new AudioEffectHighPassFilter { CutoffHz = from }); if (drive > 0) AudioServer.AddBusEffect(i, new AudioEffectDistortion { Mode = AudioEffectDistortion.ModeEnum.Overdrive, Drive = drive, PostGain = -3 * drive }); AudioServer.AddBusEffect(i, new AudioEffectLowPassFilter { CutoffHz = to });
    }
    static AudioStreamWav Tone() { const int hz = 22050, n = hz * 28 / 100; var b = new byte[n * 2]; for (int i = 0; i < n; i++) { float e = MathF.Min(1, MathF.Min(i, n - i) / 300f); short v = (short)(9000 * e * MathF.Sin(i * 2 * MathF.PI * 1000 / hz)); b[2 * i] = (byte)v; b[2 * i + 1] = (byte)(v >> 8); } return new AudioStreamWav { Data = b, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = hz }; }
    public void Say(Line l) { if (l.File == "" || !files.TryGetValue(l.File, out var s)) return; string bus = "Voice_" + l.Way; voice.Bus = l.Way != "" && AudioServer.GetBusIndex(bus) >= 0 ? bus : "Voices"; voice.Stream = s; voice.VolumeDb = Even(l); voice.Play(l.Off); left = l.Dur; }
    /// <summary>The recordings differ by many dB; this brings every line to the same loudness (tools/port/sound/lines.py).</summary>
    float Even(Line l) { even ??= FileAccess.FileExists("res://assets/sound/lines.json") ? Json.ParseString(FileAccess.GetFileAsString("res://assets/sound/lines.json")).AsGodotDictionary() : new(); return even.TryGetValue(l.File + ":" + l.Off.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), out var v) ? v.AsSingle() : 0; }
    Godot.Collections.Dictionary even;
    AudioStreamWav sonar;
    /// <summary>A falling sine and its echo (web: ping() in js/story_deep.js).</summary>
    static AudioStreamWav Sonar() { const int hz = 22050, n = hz * 17 / 10; var b = new byte[n * 2]; double a = 0; for (int i = 0; i < n; i++) { float t = i / (float)hz; a += 2 * Math.PI * (1480 - 100 * MathF.Min(1, t / 0.9f)) / hz; float e = MathF.Exp(-4.5f * t) * MathF.Min(1, t / 0.004f) + (t > 0.45f ? 0.3f * MathF.Exp(-4.5f * (t - 0.45f)) : 0); short v = (short)(11000 * e * Math.Sin(a)); b[2 * i] = (byte)v; b[2 * i + 1] = (byte)(v >> 8); } return new AudioStreamWav { Data = b, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = hz }; }
    /// <summary>near: 1 beside it, less from afar.</summary>
    public void Ping(float near) { fx.Stream = sonar; fx.VolumeDb = Mathf.LinearToDb(MathF.Max(0.02f, 0.8f * near)); fx.Play(); }
    public void Beep() { fx.Stream = beep; fx.Play(); }
    public void Hush() { voice.Stop(); left = 0; }
    public override void _Process(double dt) { if (left > 0 && (left -= dt * Engine.TimeScale) <= 0) voice.Stop(); }
}
