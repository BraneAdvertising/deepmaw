using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>For --soundwatch: is the match ever silent? Listens to what leaves the master (after the limiter), to the music and to the effects, in pieces of 20 ms. A stretch of more than 0.4 s under -56 dBFS while the match runs is a QUIET line, with what the game believed at that time; a number that is none is a NAN line. --soundgrow=0.12: the hero grows by itself, so much of itself a second (e-fold), so that a minute goes through all sizes. tools/port/sound/silence.sh runs it and judges.</summary>
public partial class SoundView
{
    readonly bool watch = Main.Arg("soundwatch") != null; readonly float swells = Main.ArgF("soundgrow", 0); Ear3[] taps; float watched;
    sealed class Ear3 { public string Name; public AudioEffectCapture Tap; public double Sum; public int N, Nans; public float T, QuietFrom = -1, Longest, Total, Low = 0; public readonly List<float> Db = new(); }
    /* before anything records: a new effect on a bus makes all the others of that bus anew */ void WatchBegins() { if (watch) taps = Array.ConvertAll(new[] { "Master", "Music", "Effects" }, n => { var e = new Ear3 { Name = n, Tap = new AudioEffectCapture { BufferLength = 2 } }; AudioServer.AddBusEffect(AudioServer.GetBusIndex(n), e.Tap); return e; }); }
    void Watch(float dt)
    {
        if (taps == null) return;
        if (swells > 0 && !Silent && hero is { Alive: true } h && ending < 0) { h.R *= MathF.Exp(swells * dt); h.Mass = Growth.MassOf(h.R); }
        if (Around.Under != sunk && !Silent) { sunk = Around.Under; GD.Print(FormattableString.Invariant($"UNDER {(sunk ? 1 : 0)} at {now:F2} s, R {hero?.R ?? 0:F2}, ear {(ear.Y - world.Sea.Height(ear.X, ear.Z, world.Time)) / (hero?.R ?? 1):F2} R over the water, hero {(hero?.Depth ?? 0) / (hero?.R ?? 1):F2} R deep")); }
        if (poison != null && now > 12 && !poisoned && !Silent)   /* --soundpoison=place|loud|speed|eye|bed: one number that is none, once: does the match go on sounding? */
        {
            poisoned = true; GD.Print($"POISON {poison} at {now:F2} s"); var bad = new Vector3(float.NaN, 1, 1); var l = new Later { Cue = tier, Take = tier.Pick(0.3f, out _), At = poison == "place" ? bad : ear, Db = poison == "loud" ? float.NaN : poison == "huge" ? float.PositiveInfinity : -20, Speed = poison == "speed" ? float.NaN : 1, Bus = "Near", Kin = Kin.Always, Score = 9, On = true };
            if (poison == "eye") { if (GetViewport().GetCamera3D() is { } eye) eye.GlobalPosition = bad; Send(l, 0); } else if (poison == "bed") Hold("siren", 99, float.NaN, ear, 2, 1, "Near"); else if (poison == "water") Mix.Thin = float.NaN; else Send(l, 0);
        }
        int block = (int)(AudioServer.GetMixRate() * 0.02f); bool runs = !Silent && now > 2 && !begins; if (runs) watched += dt;
        foreach (var e in taps)
        {
            int n = e.Tap.GetFramesAvailable(); if (n > 0) foreach (var q in e.Tap.GetBuffer(n))
                {
                    if (!float.IsFinite(q.X) || !float.IsFinite(q.Y)) { if (e.Nans++ == 0) GD.Print($"NAN {e.Name} at {now:F2} s"); continue; } e.Sum += q.X * q.X + q.Y * q.Y; if (++e.N < block) continue;
                    float db = (float)(10 * Math.Log10(e.Sum / (2 * e.N) + 1e-12)); e.Sum = 0; e.N = 0; e.T += 0.02f; if (!runs) { e.QuietFrom = -1; continue; } e.Db.Add(db);
                    if (db < -56) { if (e.QuietFrom < 0) { e.QuietFrom = e.T; e.Low = 0; if (e.Name == "Master") state = State(); } e.Low = MathF.Min(e.Low, db); } else Ends(e);
                }
        }
    }
    string state = ""; bool sunk, poisoned; readonly string poison = Main.Arg("soundpoison");
    void Ends(Ear3 e) { if (e.QuietFrom < 0) return; float l = e.T - e.QuietFrom; e.QuietFrom = -1; if (l <= 0.4f) return; e.Total += l; e.Longest = MathF.Max(e.Longest, l); GD.Print(FormattableString.Invariant($"QUIET {e.Name} {l:F2} s until {now:F2} s, down to {e.Low:F0} dBFS; it began with {state}; now {State()}")); }
    string State() { static float B(string n) => AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(n)); return FormattableString.Invariant($"[R {hero?.R ?? 0:F2} under {Around.Under} space {Around.Space} thin {thin:F2} ending {ending:F0} hush {Silence():F0} aside {Score.Aside:F0} talk {talk:F0} World {B("World"):F0} Hits {B("Hits"):F0} Tune {B("Tune"):F0} Inside {Mix.Inside:F2} held {held.Count} playing {Places.Busy(now)} started {Started} track {Score.Playing}]"); }
    void WatchEnds()
    {
        if (taps == null) return; foreach (var e in taps) { Ends(e); e.Db.Sort(); if (e.Db.Count > 0) GD.Print(FormattableString.Invariant($"WATCH {e.Name} {watched:F0} s heard, R {hero?.R ?? 0:F1}, quiet {e.Total:F1} s, longest {e.Longest:F2} s, not a number {e.Nans}, dBFS lowest {e.Db[0]:F0}, one in twenty {e.Db[e.Db.Count / 20]:F0}, median {e.Db[e.Db.Count / 2]:F0}, most {e.Db[^1]:F0}")); }
    }

    // ------------------------------------------------------------------ in every game, not only in tests
    /// <summary>A sound whose place, loudness or speed is no number is left out. A speed that is none stops the engine's mixing thread for good, and with it the whole game, which waits for it in every picture (tools/port/sound/silence.sh, poison).</summary>
    void Bad(string name) { if (bads++ < 20) GD.PushWarning($"A sound without a proper place, loudness or speed was left out: {name}"); } int bads;
    float stood, mute_, told_ = -99; int silences;
    /// <summary>Nothing leaves the master although something should: that goes into the log of the player's PC with its reason, and the effects of the buses are made anew, for one of them that is stuck. The mixing thread that stands still (a PC too busy, a device that went away) is told as well.</summary>
    void Guard(float dt)
    {
        float since = (float)AudioServer.GetTimeSinceLastMix(); if (since > 0.25f && since < 1e4f) { if (stood == 0 && silences < 20) { silences++; GD.Print(FormattableString.Invariant($"SOUND STANDS: the mixer has not run for {since:F2} s, device {AudioServer.OutputDevice}, {AudioServer.GetMixRate():F0} Hz, R {hero?.R ?? ListenerR:F1}")); } stood = since; } else stood = 0;
        float peak = MathF.Max(AudioServer.GetBusPeakVolumeLeftDb(0, 0), AudioServer.GetBusPeakVolumeRightDb(0, 0)); bool meant = Silent || Leaving > 0 || Silence() > 0 || talk > 20 || now < 3 || AudioServer.IsBusMute(0) || AudioServer.GetBusVolumeDb(0) < -50 || GetTree().Paused || world == null;
        if (peak > -75 || meant) { mute_ = 0; return; } mute_ += dt; if (mute_ < 0.35f || now - told_ < 2) return; told_ = now; if (silences++ < 20) GD.Print($"SOUND GONE at {now:F1} s: {State()}");
        foreach (string n in new[] { "Master", "World", "Tune" }) { int i = AudioServer.GetBusIndex(n); if (i < 0) continue; int k = AudioServer.GetBusEffectCount(i); AudioServer.AddBusEffect(i, new AudioEffectAmplify()); AudioServer.RemoveBusEffect(i, k); }
    }
}
