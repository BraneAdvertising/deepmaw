using System;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The music. As delivered: the owner's tracks of the web version (music_old.pak), each a loop without a seam, chosen as there: small, big from R 4.6 on, space, survival; over them three loops of drums and low tones on their beat and in their key. With the option "New music": for each of the four feelings a list of pieces (tools/port/sound/music.py pieces), all in one key and tempo, each with a rest behind it, and over them three loops of drums and low tones in that key and on that beat. List and layers run in one synchronised stream, so they can never drift apart.
/// The list goes on where it was left, over changes of the feeling and from match to match, so a piece comes again only after a quarter of an hour.</summary>
public sealed class SoundScore
{
    sealed class Track { public string Name; public AudioStreamSynchronized Sync; public AudioStreamPlayer Player; public float Now, M, At; public float[] Ends; public int Piece = -1, First; public readonly float[] LayerM = new float[3], Layer = new float[3]; }
    readonly Track[] tracks; bool big;
    /// <summary>LUFS of the bare track, and of the layers when they are fully in. LayerDb turns drums and tones down (or, at -60, off).</summary>
    public float Level = -30, LayerDb = 0;
    /// <summary>How many dB it steps back for a voice.</summary>
    public float Aside; static readonly float[] LayerLevel = { -34, -29, -27 }; static readonly string[] LayerName = { "hunt", "fight", "boss" };
    public string Playing { get; private set; }
    /// <summary>Which piece each feeling begins with next time.</summary>
    static readonly System.Collections.Generic.Dictionary<string, int> next = new(); static readonly bool log = Main.Arg("soundlog") != null; float clock;
    public SoundScore(Node home, SoundBank bank)
    {
        this.bank = bank; home.AddChild(call = new AudioStreamPlayer { Bus = "Tune" }); tracks = Array.ConvertAll(new[] { "mus_small", "mus_big", "mus_space", "mus_survival" }, n =>
        {
            var t = new Track { Name = n }; var main = bank.One(n); if (main == null) return t; t.M = main.M; t.Sync = new AudioStreamSynchronized { StreamCount = 4 }; int count = 0; while (bank.One($"{n}/{count}") != null) count++;
            if (count < 2) t.Sync.SetSyncStream(0, main.Stream);
            else { var list = new AudioStreamPlaylist { StreamCount = count, Loop = true, FadeTime = 0 }; t.Ends = new float[count]; next.TryGetValue(n, out int first); for (int i = 0; i < count; i++) { var p = bank.One($"{n}/{(first + i) % count}"); list.SetListStream(i, p.Stream); t.M = p.M; t.Ends[i] = (i > 0 ? t.Ends[i - 1] : 0) + p.Seconds; } t.First = first; t.Sync.SetSyncStream(0, list); }
            for (int i = 0; i < 3; i++) if (bank.One($"{n}.{LayerName[i]}") is { } l) { t.Sync.SetSyncStream(i + 1, l.Stream); t.LayerM[i] = l.M; t.Sync.SetSyncStreamVolume(i + 1, -80); }
            home.AddChild(t.Player = new AudioStreamPlayer { Stream = t.Sync, Bus = "Tune", VolumeDb = -80 }); return t;
        });
    }
    public void Step(float dt, Mood mood, float r, int stage, bool survival)
    {
        since += dt; clock += dt; big = stage > 0 || Mood.BigTrack(r, big); string want = survival ? "mus_survival" : stage >= 4 ? "mus_space" : big ? "mus_big" : "mus_small"; Playing = want;
        foreach (var t in tracks)
        {
            if (t.Player == null) continue; bool on = t.Name == want; t.Now = Mathf.MoveToward(t.Now, on ? 1 : 0, dt / 5); if (t.Now <= 0) { if (t.Player.Playing) t.Player.StreamPaused = true; continue; } if (t.Player.StreamPaused) t.Player.StreamPaused = false; if (!t.Player.Playing) t.Player.Play();
            if (t.Ends != null) { t.At += dt; float at = t.At % t.Ends[^1]; int k = 0; while (at >= t.Ends[k]) k++; if (k != t.Piece) { t.Piece = k; int piece = (t.First + k) % t.Ends.Length; next[t.Name] = (piece + 1) % t.Ends.Length; if (log) GD.Print($"PIECE {t.Name}/{piece} at {clock:F0} s"); } }
            t.Player.VolumeDb = Mathf.LinearToDb(MathF.Sin(t.Now * MathF.PI / 2)) - Aside; float calm = t.Name == "mus_big" ? -2.5f * (1 - Num01(mood.Heat / 0.45f)) : 0; t.Sync.SetSyncStreamVolume(0, Level + (t.Name == "mus_survival" ? 4 : 0) - t.M + calm - mood.Heat);
            for (int i = 0; i < 3; i++) { float w = i == 0 ? mood.Hunt : i == 1 ? mood.Fight : mood.Boss; t.Layer[i] += (w - t.Layer[i]) * (1 - MathF.Exp(-dt / 0.5f)); t.Sync.SetSyncStreamVolume(i + 1, t.Layer[i] < 0.01f ? -80 : LayerLevel[i] - t.LayerM[i] + LayerDb + Mathf.LinearToDb(t.Layer[i])); }
        }
    }
    /// <summary>A short call of victory in the key of the running track; at most twice a minute.</summary>
    public void Triumph() { if (since < 30 || bank.One(Playing + ".triumph") is not { } t || call.Playing) return; since = 0; call.Stream = t.Stream; call.VolumeDb = -20 - t.M - Aside; call.Play(); }
    float since = 99; readonly SoundBank bank; readonly AudioStreamPlayer call;
    static float Num01(float x) => Math.Clamp(x, 0, 1);
}
