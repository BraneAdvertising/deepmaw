using System;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The buses under Music and Effects (res://game/buses.tres holds only what the player sets). Made at the start:
///   Near, Mid, Far (each duller) -> Hits -> World;   Cries, Town, Air -> World -> Effects.   Drums and tracks -> Tune -> Music.   A limiter on the master.
/// Hits steps back a little under a roar, Tune more. World carries the room: street, open field, under water.</summary>
public sealed class SoundMix
{
    readonly AudioEffectLowPassFilter lens = new() { CutoffHz = 20500, Resonance = 0.5f }, lensMusic = new() { CutoffHz = 20500, Resonance = 0.5f };
    readonly AudioEffectReverb room = new() { Dry = 1, Wet = 0.04f, RoomSize = 0.4f, Damping = 0.6f, Hipass = 0.05f, PredelayMsec = 20 }; readonly AudioEffectDelay echo = new() { Dry = 1, FeedbackActive = false, Tap1Active = true, Tap1DelayMs = 460, Tap1LevelDb = -60, Tap1Pan = 0.3f, Tap2Active = true, Tap2DelayMs = 790, Tap2LevelDb = -60, Tap2Pan = -0.4f };
    /* while people talk: a hole in the world where speech lies, so that a battle keeps its weight, and a little more of the consonants */ readonly AudioEffectEQ10 hole = new(), clear = new(); static readonly float[] Hole = { 0, 0, 0, -3, -8, -10, -11, -9, -3, 0 }, Clear = { 0, 0, 0, 0, 0.5f, 1.5f, 3, 3, 1, 0 }; float holed;
    AudioEffectReverb voice; int hits, tune, world; float duck, duckFor, cut = 20500, wet = 0.04f, back = -60;
    public SoundMix()
    {
        world = Bus("World", "Effects", lens, room, new AudioEffectCompressor { Threshold = -10, Ratio = 2.5f, AttackUs = 15000, ReleaseMs = 260, Gain = 0 }, hole); AudioServer.SetBusEffectEnabled(world, 3, false);   /* a battle of giants is a crowd of sounds: it gets denser, not louder and louder */ hits = Bus("Hits", "World"); Bus("Near", "Hits"); Bus("Mid", "Hits", new AudioEffectLowPassFilter { CutoffHz = 5200, Resonance = 0.4f }); Bus("Far", "Hits", new AudioEffectLowPassFilter { CutoffHz = 1300, Resonance = 0.4f });
        var knock = new AudioEffectEQ10(); foreach (var (b, g) in new[] { (0, -10), (1, -7), (2, 1), (3, 7), (4, 4) }) knock.SetBandGainDb(b, g); Bus("Rumble", "Hits", knock, new AudioEffectLowPassFilter { CutoffHz = 480, Resonance = 0.4f }); /* 100 to 400 Hz lifted: small loudspeakers have nothing below */ /* a giant miles off, to one on foot */ Bus("Cries", "World", echo); Bus("Town", "World"); Bus("TownFar", "Town", new AudioEffectLowPassFilter { CutoffHz = 1900, Resonance = 0.4f }); Bus("Air", "World"); tune = Bus("Tune", "Music", lensMusic);
        voice = new AudioEffectReverb { Dry = 1, Wet = 0.03f, RoomSize = 0.3f, Damping = 0.7f, Hipass = 0.1f, PredelayMsec = 15 }; Bus("Speech", "Voices", new AudioEffectCompressor { Threshold = -23, Ratio = 3.5f, AttackUs = 3000, ReleaseMs = 160, Gain = 6 }, voice, clear); /* the far voice gains more than the near one */ Bus("Radio", "Voices", clear);   /* people who talk online: in the world, and by walkie-talkie (SoundSpeech.cs) */
        Bus("Reel", "Effects", new AudioEffectHighPassFilter { CutoffHz = 60 }, new AudioEffectLowPassFilter { CutoffHz = 4300, Resonance = 0.6f });
        Bus("Own", "Effects", new AudioEffectLowPassFilter { CutoffHz = 2600, Resonance = 0.5f });   // the hero's own voice when head and ear are under water: in the bones, not through the water
        int m = AudioServer.GetBusIndex(Names.Of("Master")); bool has = false; for (int i = 0; i < AudioServer.GetBusEffectCount(m); i++) has |= AudioServer.GetBusEffect(m, i) is AudioEffectHardLimiter; if (!has) AudioServer.AddBusEffect(m, new AudioEffectHardLimiter { CeilingDb = -1.5f, Release = 0.15f });
    }
    static int Bus(string name, string to, params AudioEffect[] fx)
    {
        int i = AudioServer.GetBusIndex(name); if (i >= 0) { AudioServer.RemoveBus(i); }   // a second match: the old one's effects go
        i = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(i, name); AudioServer.SetBusSend(i, AudioServer.GetBusIndex(to) >= 0 ? to : "Master"); foreach (var f in fx) AudioServer.AddBusEffect(i, f); return i;
    }
    /// <summary>a: how much of the air a roar takes, 0..1; seconds: how long it lasts.</summary>
    public void Roar(float a, float seconds) { if (a < 0.08f) return; duck = MathF.Max(duck, a); duckFor = MathF.Max(duckFor, seconds); }
    float now, speech; /* how large the hero is, 0 to 1: what throws an echo back at a giant is far away */ public float Size; float sized = -1;
    /// <summary>Somebody speaks: everything but the voice steps back a little (the music more, SoundScore.Aside).</summary>
    public bool Talk; /* no air, 0 to 1 */ public float Thin; /* dB on everything but the voices */ public float Trim; float trim; /* the end of a fight, 0 to 1 slower: all but the blow steps back */ public float Slow; /* the match is over: everything of it goes, 0 to 1 */ public float Leave; float left; /* inside of whoever swallowed one: the world comes through its walls */ public float Inside; /* people talk online, 0 to 1: the world steps back a little, cries a little more */ public float Chat; float chatted; /* how loud the world is by itself, 0 calm to 1 a battle: in a battle it has to step back further, or nobody is understood */ public float Din { get; private set; }
    /// <summary>street: houses higher than the ear stand close, 0..1.</summary>
    public void Step(float dt, bool under, float street, bool space)
    {
        duckFor -= dt; if (duckFor <= 0) duck *= MathF.Exp(-dt / 0.45f); now += (duck - now) * (1 - MathF.Exp(-dt / 0.05f));
        if (Chat > 0) { int w = AudioServer.GetBusIndex(Names.Of("World")); float at = AudioServer.GetBusPeakVolumeLeftDb(w, 0) - AudioServer.GetBusVolumeDb(w); Din += (Math.Clamp((at + 24) / 14, 0, 1) - Din) * (1 - MathF.Exp(-dt / (at > 14 * Din - 24 ? 0.12f : 2.5f))); } else Din = 0;
        float back1 = Chat * (0.35f + 0.65f * Din); if (MathF.Abs(back1 - holed) > 0.01f || back1 == 0 && holed != 0) { if (holed == 0 || back1 == 0) AudioServer.SetBusEffectEnabled(AudioServer.GetBusIndex(Names.Of("World")), 3, back1 > 0); holed = back1; for (int i = 0; i < 10; i++) { hole.SetBandGainDb(i, Hole[i] * holed); clear.SetBandGainDb(i, Clear[i] * (0.4f + Din)); } }
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.Of("Hits")), -3 * now);
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.Of("Tune")), -6 * now - 12 * Slow); float say = speech; speech = Mathf.MoveToward(speech, Talk ? 1 : 0, dt / 0.35f); voice.Wet = under ? 0.12f : 0.03f + 0.12f * street; if (chatted != Chat) AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.Of("Cries")), -4 * Chat); if (speech != say || left != Leave || trim != Trim || chatted != Chat) { chatted = Chat; left = Mathf.MoveToward(left, Leave, dt / 0.25f); trim = Trim; float all = MathF.Min(-5 * speech, -Chat * (6 + 8 * Din)) - 50 * left + trim; AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.Of("World")), all); AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.Of("Own")), all); } cut *= MathF.Pow((under ? 620 : 20500 * MathF.Pow(0.12f, Slow) * MathF.Pow(0.16f, Thin) * MathF.Pow(0.018f, Inside)) / cut, 1 - MathF.Exp(-dt / (under ? 0.05f : 0.09f))); lens.CutoffHz = cut; lensMusic.CutoffHz = Math.Clamp(cut / MathF.Pow(0.16f, Thin), 900, 20500);
        float k = 1 - MathF.Exp(-dt / 0.4f); wet += ((under ? 0.28f : space ? 0.22f : 0.03f + 0.17f * street) - wet) * k; float grown = under || space ? 0 : Math.Clamp((Size - 0.3f) / 0.5f, 0, 1); room.Wet = wet + 0.09f * grown; room.RoomSize = under ? 0.85f : space ? 0.9f : 0.35f + 0.25f * street + 0.38f * grown * (1 - street); if (MathF.Abs(Size - sized) > 0.03f) { sized = Size; echo.Tap1DelayMs = 240 + 1000 * Size; echo.Tap2DelayMs = 420 + 1050 * Size; room.PredelayMsec = 10 + 70 * Size; } room.Damping = under ? 0.9f : 0.55f;
        back += ((under || space ? -60 : -26 + 14 * street) - back) * k; echo.Tap1LevelDb = back; echo.Tap2LevelDb = back - 5;
    }
}
