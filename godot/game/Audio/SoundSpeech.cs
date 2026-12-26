using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The people of an online match who talk (sound.Speech). The line hands over what it has decoded (Hear) and says where everybody is (Place); who hears whom and by which way is the host's word (docs/VOICE.md); how loud, how muffled and what steps back for it is decided here.
/// The rules and both sounds are worked out in core/Sound/Speaking.cs without the engine. Everything on the main thread.</summary>
public sealed partial class SoundSpeech : Node
{
    /// <summary>So many at most; who comes after them is not heard.</summary>
    public const int Most = 16;
    sealed class Person { public readonly SpeechLine Line = new(); public AudioStreamPlayer3D World; public AudioStreamPlayer Set; public AudioStreamGeneratorPlayback ToWorld, ToSet; public Vector3 Mouth; public float Reach = 40, Walls, LookAt, Inside; public bool Radio, Known, Plays; public Species? Kind; public float R = 1; public BeastVoice Beast; public double Asleep; }
    readonly Dictionary<int, Person> people = new(); readonly float[] plain = new float[4096], radio = new float[4096]; readonly Vector2[] pairs = new Vector2[4096]; readonly SoundView view;
    /// <summary>Somebody can be heard, 0..1: music and roars step back a little.</summary>
    public float Now { get; private set; } float wait;
    public SoundSpeech(SoundView v) { view = v; Name = "Speech"; }

    /// <summary>Samples of one voice, -1..1, one channel, 8000 to 48000 a second, blocks of any length as they arrive.</summary>
    public void Hear(int who, float[] pcm, int count, int hz) { if (Of(who) is { } p) p.Line.Hear(pcm.AsSpan(0, Math.Clamp(count, 0, pcm.Length)), hz); }
    /// <summary>Each picture for everybody who can speak: the mouth; the metres after which nothing is heard (Speaking.Reach); by radio or through the air, as the host says; muffled: 1 out of the belly of a monster. Who was never placed is right beside the ear (lobby, last page).</summary>
    public void Place(int who, Vector3 mouth, float reach, bool radio, float muffled = 0) { if (Of(who) is { } p) { p.Mouth = mouth; p.Reach = MathF.Max(1e-3f, reach); p.Radio = radio; p.Inside = muffled; p.Known = true; } }
    /// <summary>Back to right beside the ear.</summary>
    public void Beside(int who) { if (people.TryGetValue(who, out var p)) { p.Known = p.Radio = false; p.Inside = 0; } }
    /// <summary>This player is a monster: species and R in metres, whenever they change (each picture is fine; growing glides). null: a person.</summary>
    public void Beast(int who, Species? kind, float r = 1) { if (Of(who) is { } p) { p.Kind = kind; p.R = r; } }
    /// <summary>How loud this player wants that one, 0 to 2. (All voices are made equally loud first, so turning the samples up or down does nothing.)</summary>
    public void Volume(int who, float to) { if (Of(who) is { } p) p.Line.Volume = Math.Clamp(to, 0, 2); }
    /// <summary>The switch "plain voices": monsters speak like people.</summary>
    public static bool Plain;
    public void Ends(int who) { if (people.TryGetValue(who, out var p)) p.Line.Ends(); }
    public void Leaves(int who) { if (people.Remove(who, out var p)) { p.World?.QueueFree(); p.Set?.QueueFree(); } }
    /// <summary>For the screen: does this person speak, and by radio?</summary>
    public (bool Speaks, bool Radio) Is(int who) => people.TryGetValue(who, out var p) ? (p.Line.Talking, p.Line.OnAir) : default; public string State(int who) => people.TryGetValue(who, out var p) ? p.Line.State + (p.Plays ? $" dry {p.ToWorld.GetSkips()} {p.ToSet.GetSkips()} free {p.ToWorld.GetFramesAvailable()} {p.ToSet.GetFramesAvailable()}" : "") : "";
    Person Of(int who) { if (people.TryGetValue(who, out var p)) return p; if (people.Count >= Most) return null; return people[who] = new Person(); }

    /// <summary>Once a picture, by SoundView. at: the listener's body (without one the ear).</summary>
    public void Step(float dt, Vector3 ear, Vector3 at)
    {
        float most = 0;
        foreach (var (_, p) in people)
        {
            var l = p.Line;
            {
                float d = p.Known ? at.DistanceTo(p.Mouth) : 0, way = d / p.Reach; l.Radio = p.Radio; if (p.Kind is { } k && !Plain) { p.Beast ??= new BeastVoice(); p.Beast.Kind = k; p.Beast.R = p.R; p.Beast.Metres = d; p.Beast.Din = 0.5f + 0.5f * view.Mix.Din; /* a match is never quiet */ l.Beast = p.Beast; } else l.Beast = null; l.Poor = Speaking.Poor(d, p.Reach);
                if (!l.Radio) { if (l.Talking && (p.LookAt -= dt) <= 0) { p.LookAt = 0.15f; p.Walls = p.Known && way < 1 && view.Walled(p.Mouth, at) ? 1 : 0; } Air(l, way, p); } else if (view.Around.Under || p.Known && view.Wet(p.Mouth)) l.Poor = MathF.Min(1, l.Poor + 0.25f);
            }
            most = MathF.Max(most, l.Heard); Play(p, dt);
        }
        /* down in a tenth of a second; between two sentences it waits, then it comes back so slowly that one hears no pumping */ float to = MathF.Min(1, 3 * most); wait = to >= Now - 0.02f ? 0.7f : wait - dt; if (to > Now) Now = MathF.Min(to, Now + dt / 0.1f); else if (wait <= 0) Now = MathF.Max(to, Now - dt / 2.5f);
    }
    void Air(SpeechLine l, float way, Person p)
    {
        float g = Speaking.Gain(way), cut = Speaking.Dull(way); if (p.Walls > 0) { g *= 0.63f; cut = MathF.Min(cut, 1500); }
        bool here = view.Around.Under, there = p.Known && view.Wet(p.Mouth); if (here && there) { cut = MathF.Min(cut, 800); g *= 0.8f; } else if (here || there) { cut = MathF.Min(cut, 650); g *= 0.5f; }   /* through the surface little gets */
        float skin = MathF.Max(view.Mix.Inside, p.Inside); if (skin > 0) { cut = MathF.Min(cut, Mathf.Lerp(3000, 600, skin)); g *= 1 - 0.4f * skin; } l.Loud = g; l.Cut = cut;
    }
    void Play(Person p, float dt)
    {
        if (!p.Plays) { if (!p.Line.Talking) return; Begin(p); } if (p.Known) p.World.GlobalPosition = p.Mouth;
        /* as little ahead as the pictures allow: three of them, 50 to 170 ms */
        int cap = (int)(0.2f * Speaking.Hz), free = Math.Min(p.ToWorld.GetFramesAvailable(), p.ToSet.GetFramesAvailable()), ahead = Math.Max(0, cap - free), n = Math.Min(Math.Min(free, plain.Length), (int)(Math.Clamp(3 * dt, 0.05f, 0.17f) * Speaking.Hz) - ahead); if (n <= 0) return;
        bool on = p.Line.Read(plain.AsSpan(0, n), radio.AsSpan(0, n)); for (int i = 0; i < n; i++) pairs[i] = new Vector2(plain[i], plain[i]); p.ToWorld.PushBuffer(pairs.AsSpan(0, n)); for (int i = 0; i < n; i++) pairs[i] = new Vector2(radio[i], radio[i]); p.ToSet.PushBuffer(pairs.AsSpan(0, n));
        if (on) p.Asleep = 0; else if ((p.Asleep += dt) > 2) { p.World.Stop(); p.Set.Stop(); p.Plays = false; }
    }
    static AudioStreamGenerator Pipe() => new() { MixRateMode = AudioStreamGenerator.AudioStreamGeneratorMixRate.Custom, MixRate = Speaking.Hz, BufferLength = 0.2f };
    void Begin(Person p)
    {
        if (p.World == null) { AddChild(p.World = SoundView.Player3D("Speech")); p.World.VolumeDb = 3;   /* what the panning takes */
            p.World.Stream = Pipe(); AddChild(p.Set = new AudioStreamPlayer { Bus = "Radio", Stream = Pipe() }); }
        p.World.GlobalPosition = p.Known ? p.Mouth : Vector3.Zero; p.World.Play(); p.Set.Play(); p.ToWorld = (AudioStreamGeneratorPlayback)p.World.GetStreamPlayback(); p.ToSet = (AudioStreamGeneratorPlayback)p.Set.GetStreamPlayback(); p.Plays = true; p.Asleep = 0;
    }
}

public partial class SoundView
{
    SoundSpeech speech; /// <summary>Voices of the people in an online match.</summary>
    public SoundSpeech Speech { get { if (speech == null) AddChild(speech = new SoundSpeech(this)); return speech; } }
    void Speaks(float dt) { if (speech != null) speech.Step(dt, ear, hero != null ? V(hero) : ear); }
    /// <summary>Under the sea there?</summary>
    public bool Wet(Vector3 p) => world != null && !Around.Space && p.Y < world.Sea.Height(p.X, p.Z, world.Time);
    /// <summary>Does a house stand between the two?</summary>
    public bool Walled(Vector3 a, Vector3 b) => world?.Town is { } t && t.Blocks(a.X, a.Y, a.Z, b.X, b.Y, b.Z);
}
