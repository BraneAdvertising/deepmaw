using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>For --soundlog: how loud every sound was at the ear, in the running game, and how hard the limiter had to work. LUFS as played, before the buses. tools/port/sound/levels.sh makes a table of it; --soundtrace prints each sound as it begins.</summary>
public partial class SoundView
{
    readonly SortedDictionary<string, List<float>> levelsHeard = new(); readonly SortedDictionary<string, (float On, double Sum, float Most)> bedsHeard = new(); readonly List<float> effects = new(); readonly bool trace = Main.Arg("soundtrace") != null; int over; double lastLevels;
    void Heard(string name, float lufs) { if (!levelsHeard.TryGetValue(name, out var l)) levelsHeard[name] = l = new(); l.Add(lufs); if (trace) GD.Print($"AT {now:F2} {name} {lufs:F1}"); }
    void Levels()
    {
        float dt = (float)Math.Min(0.1, now - lastLevels); lastLevels = now; foreach (var (k, h) in held) { float at = h.Db + h.M; if (at < -60) continue; bedsHeard.TryGetValue(k.Item1, out var b); bedsHeard[k.Item1] = (b.On + dt, b.Sum + dt * MathF.Pow(10, 0.1f * at), MathF.Max(b.On > 0 ? b.Most : -99, at)); }
        float peak = MathF.Max(Bus("Effects"), Bus("Music")), sum = Mathf.LinearToDb(Mathf.DbToLinear(Bus("Effects")) + Mathf.DbToLinear(Bus("Music"))); if (peak > -80) effects.Add(sum); if (sum > -1.5f) over++; if (trace && (int)(now * 2) != (int)((now - dt) * 2)) GD.Print($"AT {now:F2} == peak {sum:F1} {string.Join(' ', held.Where(q => q.Value.Db + q.Value.M > -40).Select(q => $"{q.Key.Item1} {q.Value.Db + q.Value.M:F0}"))}");
        static float Bus(string n) { int i = AudioServer.GetBusIndex(n); return i < 0 ? -99 : MathF.Max(AudioServer.GetBusPeakVolumeLeftDb(i, 0), AudioServer.GetBusPeakVolumeRightDb(i, 0)); }
    }
    void LevelTable()
    {
        foreach (var (n, l) in levelsHeard) { l.Sort(); GD.Print($"LEVEL {n} {l.Count} {l[l.Count / 2]:F1} {l[^1]:F1}"); } foreach (var (n, b) in bedsHeard) GD.Print($"BED {n} {b.On:F1} {10 * Math.Log10(b.Sum / b.On):F1} {b.Most:F1}");
        effects.Sort(); if (effects.Count > 0) GD.Print($"LIMITER peaks before it: median {effects[effects.Count / 2]:F1}, one in a hundred {effects[(int)(0.99 * effects.Count)]:F1}, most {effects[^1]:F1} dBFS; over its ceiling in {100.0 * over / effects.Count:F1} % of the pictures");
    }
}
