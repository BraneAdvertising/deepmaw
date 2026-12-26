using System;
using System.Collections.Generic;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>One recording: M is how loud its loudest 0.4 s is at 0 dB (LUFS), so that every sound can be set to the level it should have.</summary>
public sealed class Take { public AudioStreamOggVorbis Stream; public float M, Seconds; /* from the owner's set (owner.pak): the first choice */ public bool Own; }

/// <summary>A kind of sound, with takes for one or for five sizes of the monster that makes it. Levels: LUFS next to the ear at R 0.3, 2, 8, 40 in the city and R 5 in stage 3 (assets/sound/levels.json).</summary>
public sealed class Cue
{
    public string Name; public int Id; public Kin Kin; public float Pri = 3, Carry = 1, Gap = 0.08f, Mood;
    /// <summary>Big ones sound an octave deeper and twice as long on top of themselves: how much of that, 0..1 (SoundView.Play).</summary>
    public float Heavy; /* not slower than this: half the speed of a giant's step lies below 25 Hz, where no loudspeaker gives it */ public float Deepest; /* how much of a blow stays in ground and air (SoundStreet.Tails) */ public float Tail; public bool Cry; /* heard over and over it gets fainter, 1.5 dB each time, 6 at most; four seconds of rest and it is fresh again */ public bool Tires; public float Worn;
    /// <summary>For things that break: weight of stone, gaps when little and when much breaks (core/Sound/Rubble.cs).</summary>
    public float Weight, Few, Many; public bool Big, Glass;
    public float[] Level = { -24, -24, -24, -24, -24 }; public readonly Take[][] Sets = new Take[5][]; public float Last = -9; int turn; /* a sound taken from another one, slower */ public float Slow = 1;
    /// <summary>Where the owner has a recording, it is played; Beside: one time in four another recording of the same thing, so that a street that falls does not repeat itself.</summary>
    public bool Beside;
    static readonly float[] At = { 0.116f, 0.317f, 0.464f, 0.634f, 0.871f };
    /// <summary>Which of the five sizes lies next to this bigness.</summary>
    public static int Nearest(float big) { int b = 0; for (int i = 1; i < 5; i++) if (MathF.Abs(At[i] - big) < MathF.Abs(At[b] - big)) b = i; return b; }
    public float LevelAt(float big) { if (big <= At[0]) return Level[0]; for (int i = 0; i < 4; i++) if (big < At[i + 1]) return Mathf.Lerp(Level[i], Level[i + 1], (big - At[i]) / (At[i + 1] - At[i])); return Level[4]; }
    /// <summary>A take for this size, never the same twice running, and the speed that bends it to the exact size.</summary>
    public Take Pick(float big, out float speed)
    {
        int s = Nearest(big); speed = 1; var set = Sets[s]; if (set == null || set.Length == 0) return null;
        if (Sets[0] != Sets[4]) speed = MathF.Pow(2, Math.Clamp(At[s] - big, -0.12f, 0.12f) * 2.2f); if (big > 0.66f) speed *= MathF.Pow(2, (0.66f - big) * 1.7f);   /* past the largest recordings: slower still */ speed *= 0.96f + 0.08f * GD.Randf();
        if (s == 4) speed = MathF.Max(0.45f, 0.88f * speed); /* the largest recordings lay hardly under those of the city: at a mile many sounds were shorter and higher than at 750 ft (tools/port/sound/sizes.py) */ speed *= Slow; int own = 0; while (own < set.Length && set[own].Own) own++; if (own > 0 && own < set.Length) { if (Beside && GD.Randf() < 0.25f) return set[own + (int)(GD.Randi() % (uint)(set.Length - own))]; turn = own > 1 ? (turn + 1 + (int)(GD.Randi() % (uint)(own - 1))) % own : 0; return set[turn]; }
        if (set.Length > 1) turn = (turn + 1 + (int)(GD.Randi() % (uint)(set.Length - 1))) % set.Length; else turn = 0; return set[turn];
    }
}

/// <summary>Reads the packs that tools/port/sound/bake.js writes.</summary>
public sealed class SoundBank
{
    const string Home = "res://assets/sound/";
    readonly Dictionary<string, List<Take>> takes = new(); readonly Dictionary<string, Cue> cues = new(); readonly Dictionary<string, float[]> levels = new();
    public int Count { get; private set; } public double Milliseconds { get; private set; } /// <summary>How much of that the music took.</summary>
    public double MusicMilliseconds { get; private set; }

    static SoundBank kept; static System.Threading.Tasks.Task<SoundBank> coming; /// <summary>Reads them on another thread, behind the title.</summary>
    public static void Begin() { if (kept == null) coming ??= Crew.Run(() => new SoundBank()); }
    /// <summary>What Begin has read, once it is there; never waits.</summary>
    public static SoundBank Ready => kept ?? (coming is { IsCompletedSuccessfully: true } t ? kept = t.Result : null);
    /// <summary>The recordings stay in memory from the first match on; what a match made of them does not.</summary>
    public static SoundBank Again() { if (kept == null) kept = coming?.GetAwaiter().GetResult() ?? new SoundBank(); else kept.cues.Clear(); if (kept.NewMusic != Chosen) kept.Tune(kept.Tunes(Chosen), Chosen); return kept; }
    /// <summary>Which music: the owner's five tracks from the web version (as delivered), or, by the option "New music", the pieces written here. Only the chosen one is read. --music=new or --music=old decides for one start.</summary>
    static bool Chosen => Main.Arg("music") is string m ? m == "new" : Ui.UiSettings.NewMusic;
    public bool NewMusic { get; private set; } static System.Threading.Tasks.Task<Dictionary<string, List<Take>>> tuning; static bool tuningNew;
    /// <summary>For the title, every picture: has the option been changed? The other music is read behind the picture; true once it is there.</summary>
    public bool Retuned()
    {
        if (tuning == null) { if (NewMusic == Chosen) return false; bool q = tuningNew = Chosen; tuning = Crew.Run(() => Tunes(q)); return false; } if (!tuning.IsCompleted) return false;
        var t = tuning; tuning = null; if (!t.IsCompletedSuccessfully || tuningNew != Chosen) return false; Tune(t.Result, tuningNew); return true;
    }
    Dictionary<string, List<Take>> Tunes(bool fresh) { var l = new Dictionary<string, List<Take>>(); foreach (var p in Packs.Music(fresh)) Read(p, l); return l; }
    void Tune(Dictionary<string, List<Take>> l, bool fresh) { foreach (var k in new List<string>(takes.Keys)) if (k.StartsWith("mus_")) { Count -= takes[k].Count; takes.Remove(k); } foreach (var (k, v) in l) { takes[k] = v; Count += v.Count; } NewMusic = fresh; }
    SoundBank()
    {
        var t = System.Diagnostics.Stopwatch.StartNew(); foreach (var p in Packs.Sounds) Read(p, takes); foreach (var l in takes.Values) Count += l.Count; double was = t.Elapsed.TotalMilliseconds; bool q = Chosen; Tune(Tunes(q), q); MusicMilliseconds = t.Elapsed.TotalMilliseconds - was;
        if (FileAccess.FileExists(Home + "levels.json") && Json.ParseString(FileAccess.GetFileAsString(Home + "levels.json")).AsGodotDictionary() is { } d) foreach (var (k, v) in d) levels[k.AsString()] = v.AsFloat32Array();
        Milliseconds = t.Elapsed.TotalMilliseconds;
    }
    /// <summary>A damaged pack costs its sounds, not the others and not the match.</summary>
    static void Read(string pack, Dictionary<string, List<Take>> takes) { try { Unpack(pack, takes); } catch (Exception e) { GD.PushError($"sound pack {pack} cannot be read to its end: {e.Message}"); } }
    static void Unpack(string pack, Dictionary<string, List<Take>> takes)
    {
        if (Crew.Over) return; if (!FileAccess.FileExists(Home + pack + ".json") || !FileAccess.FileExists(Home + pack + ".pak")) { GD.PushWarning($"sound pack {pack} is missing"); return; }
        var all = FileAccess.GetFileAsBytes(Home + pack + ".pak");
        foreach (var e in Json.ParseString(FileAccess.GetFileAsString(Home + pack + ".json")).AsGodotArray())
        {
            if (Crew.Over) return; var d = e.AsGodotDictionary(); string name = d["name"].AsString(); int at = d["at"].AsInt32(), len = d["len"].AsInt32(), colon = name.IndexOf(':'); if (colon > 0) name = name[..colon];
            var s = AudioStreamOggVorbis.LoadFromBuffer(all.AsSpan(at, len).ToArray()); if (s == null) { GD.PushWarning($"sound {name} cannot be read"); continue; }
            if (d.TryGetValue("loop", out var from)) { s.Loop = true; s.LoopOffset = from.AsDouble(); }
            if (d.TryGetValue("beats", out var beats)) { s.Loop = false; s.BeatCount = beats.AsInt32(); s.Bpm = d["bpm"].AsDouble(); }   /* a piece of music with its rest: played in a list */
            if (!takes.TryGetValue(name, out var l)) takes[name] = l = new(); l.Add(new Take { Stream = s, M = d["m"].AsSingle(), Seconds = d["sec"].AsSingle(), Own = pack == "owner" });
        }
    }
    /// <summary>The k-th recording under this name, round and round.</summary>
    public Take One(string name, int k) => takes.TryGetValue(name, out var l) ? l[k % l.Count] : null;
    public Take One(string name) => takes.TryGetValue(name, out var l) ? l[0] : null;
    public bool Known(string cue) => cues.ContainsKey(cue);
    public bool Has(string cue) => takes.ContainsKey(cue) || takes.ContainsKey(cue + ".0");
    /// <summary>A cue by name; asked for the first time it is put together. levelsOf: take the levels of another one, moved by db.</summary>
    public Cue Cue(string name, Kin kin = Kin.Body, float pri = 3, float carry = 1, float gap = 0.08f, float mood = 0, string levelsOf = null, float db = 0, string takesOf = null)
    {
        if (cues.TryGetValue(name, out var c)) return c;
        c = cues[name] = new Cue { Name = name, Id = cues.Count, Kin = kin, Pri = pri, Carry = carry, Gap = gap, Mood = mood, Beside = kin == Kin.Breaking || name is "gulp" or "swallow" or "bones" or "grab" or "cry" or "carAlarm", Cry = name.EndsWith(".roar") || name.EndsWith(".hurt") || name.EndsWith(".mutter") || name.EndsWith(".hunt") || name.EndsWith(".die") };
        if (levels.TryGetValue(levelsOf ?? name, out var lv) && lv.Length == 5) { c.Level = (float[])lv.Clone(); for (int i = 0; i < 5; i++) c.Level[i] += db; } else c.Level = new[] { -24 + db, -24 + db, -24 + db, -24 + db, -24 + db };
        string from = takesOf ?? name; if (takes.TryGetValue(from, out var flat)) { var a = flat.ToArray(); for (int i = 0; i < 5; i++) c.Sets[i] = a; }
        else for (int i = 0; i < 5; i++) c.Sets[i] = takes.TryGetValue($"{from}.{i}", out var l) ? l.ToArray() : null;
        return c;
    }
    public Cue Breaks(string name, float weight, float few, float many, bool big = false, bool glass = false, float carry = 1.5f, float pri = 3, string takesOf = null)
    { var c = Cue(name, Kin.Breaking, pri, carry, few, levelsOf: takesOf, takesOf: takesOf); c.Weight = weight; c.Few = few; c.Many = many; c.Big = big; c.Glass = glass; return c; }
}
