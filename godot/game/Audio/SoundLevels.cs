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
    /// <summary>For the measuring stand: any sound by its name; Bare: no beds round it.</summary>
    public bool PlayNamed(string name, Vector3 at, float r) { if (name == "house") { fellAt = -99; Collapse(at, (int)Math.Clamp(30 + 6 * r * r, 30, 2500), true); return true; } if (name.StartsWith("foot.")) { var g = Enum.Parse<Ground>(name[5..], true); Play(step[0], at, r, Firm(g)); Play(ground[(int)g], at, r); Heavy(g, at, r, 1); return true; } if (name is "blow.flesh" or "blow.iron") { Play(hit, at, r); Play(name == "blow.iron" ? iron : flesh, at, r); return true; } if (!Bank.Known(name)) return false; var c = Bank.Cue(name); c.Last = -9; return Play(c, at, r); } public bool Bare; public string Now_() => string.Join(' ', voices.Where(v => v.P.Playing).Select(v => $"{v.Name} {v.P.VolumeDb:F0} {v.P.GetPlaybackPosition():F1}")) + " | " + string.Join(' ', held.Keys) + $" | {later.Count(q => q.On)}";
    readonly bool mask = Main.Arg("soundmask") != null; readonly SortedDictionary<string, List<(float Over, float At, string By)>> masks = new();
    /// <summary>--soundmask: by how many LU what matters (louder than -27 LUFS at the ear: near by) stands over everything else at the moment it begins. Reckoned from the levels at the ear: single sounds fall 10 LU after 0.8 s, 25 after 2 s; music and beds as they are. Loudness only, not pitch.</summary>
    void Masked(string name, float lufs, int self)
    {
        if (Own(name)) { trodAt = now; return; } if (!Matters(name) && name != "bite") return;   /* what steps back for it is counted as it is 40 ms later (SoundFocus.cs) */ float back(string n) => name is "chomp" or "bite" && Yields(n) ? Give : lufs >= Close && !Stays(n) ? Depth : 0;
        double sum = 1e-9; float most = -99; string by = ""; void Add(float l, string n) { sum += Math.Pow(10, 0.1 * l); if (l > most) { most = l; by = n; } }
        for (int i = 0; i < voices.Length; i++) if (i != self && voices[i].P.Playing) { float age = now - voices[i].Began; Add(voices[i].Lufs - (age < 0.8f ? 0 : age < 2 ? 10 : 25) - back(voices[i].Name), voices[i].Name); } foreach (var (k, h) in held) Add(h.Db + h.M - back(k.Item1), k.Item1); Add(Score.Level - Score.Aside - (lufs >= Close ? 5 * (1 - focus) : 0) + (Around.Survival ? 4 : 0) + 6 * Mood.Heat, "music"); if (self >= 0 && sting is { Playing: true }) Add(sting.VolumeDb + 9, lastSting);
        if (!masks.TryGetValue(name, out var l)) masks[name] = l = new(); l.Add((lufs - (float)(10 * Math.Log10(sum)), lufs, by));
    }
    float trodAt = -1;
    /// <summary>One picture after the hero's foot came down: all of the footfall (step, ground, crack) against all that is heard with it, with what really has stepped back by then. Until 26 December every sound was credited with 9 dB here, whether it gave way or not, and the ground and the crack did not count: 30 to 42 % buried on that ruler are 94 % on this one.</summary>
    void MaskedTread()
    {
        if (!mask || trodAt < 0 || trodAt == now) return; float from = trodAt - 1e-3f; trodAt = -1; double foot = 1e-9, rest = 1e-9; float most = -99; string by = "";
        foreach (var v in voices) if (v.P.Playing) { float age = now - v.Began, l = v.Lufs - (age < 0.8f ? 0 : age < 2 ? 10 : 25) - Dip(v.Name); if (v.Began >= from && (Own(v.Name) || v.Name.StartsWith("ground.") || v.Name is "crack" or "stamp" or "panes")) { foot += Math.Pow(10, 0.1 * l); continue; } rest += Math.Pow(10, 0.1 * l); if (l > most) { most = l; by = v.Name; } }
        foreach (var (k, h) in held) { float l = h.Db + h.M - Dip(k.Item1); rest += Math.Pow(10, 0.1 * l); if (l > most) { most = l; by = k.Item1; } } float mu = Score.Level - Score.Aside + (Around.Survival ? 4 : 0) + 6 * Mood.Heat; rest += Math.Pow(10, 0.1 * mu); if (mu > most) by = "music";
        if (!masks.TryGetValue("step.own", out var q)) masks["step.own"] = q = new(); q.Add(((float)(10 * Math.Log10(foot / rest)), (float)(10 * Math.Log10(foot)), by));
    }
    void MaskTable() { foreach (var (n, l) in masks) { var near = l.Where(q => q.At > -27).OrderBy(q => q.Over).ToList(); if (near.Count > 0) GD.Print($"MASK {n} {near.Count} median {near[near.Count / 2].Over:F1} worst tenth {near[near.Count / 10].Over:F1} least {near[0].Over:F1}, under -3: {near.Count(q => q.Over < -3)}, mostly by {string.Join(", ", near.Where(q => q.Over < 0).GroupBy(q => q.By).OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Key} {g.Count()}"))}"); } }
    void Levels()
    {
        float dt = (float)Math.Min(0.1, now - lastLevels); lastLevels = now; foreach (var (k, h) in held) { float at = h.Db + h.M; if (at < -60) continue; bedsHeard.TryGetValue(k.Item1, out var b); bedsHeard[k.Item1] = (b.On + dt, b.Sum + dt * MathF.Pow(10, 0.1f * at), MathF.Max(b.On > 0 ? b.Most : -99, at)); }
        float peak = MathF.Max(Bus("Effects"), Bus("Music")), sum = Mathf.LinearToDb(Mathf.DbToLinear(Bus("Effects")) + Mathf.DbToLinear(Bus("Music"))); if (peak > -80) effects.Add(sum); if (sum > -1.5f) over++; if (trace && (int)(now * 2) != (int)((now - dt) * 2)) GD.Print($"AT {now:F2} == peak {sum:F1} {string.Join(' ', held.Where(q => q.Value.Db + q.Value.M > -40).Select(q => $"{q.Key.Item1} {q.Value.Db + q.Value.M:F0}"))}");
        static float Bus(string n) { int i = AudioServer.GetBusIndex(n); return i < 0 ? -99 : MathF.Max(AudioServer.GetBusPeakVolumeLeftDb(i, 0), AudioServer.GetBusPeakVolumeRightDb(i, 0)); }
    }
    void LevelTable()
    {
        MaskTable();
        foreach (var (n, l) in levelsHeard) { l.Sort(); GD.Print($"LEVEL {n} {l.Count} {l[l.Count / 2]:F1} {l[^1]:F1}"); } foreach (var (n, b) in bedsHeard) GD.Print($"BED {n} {b.On:F1} {10 * Math.Log10(b.Sum / b.On):F1} {b.Most:F1}");
        effects.Sort(); if (effects.Count > 0) GD.Print($"LIMITER peaks before it: median {effects[effects.Count / 2]:F1}, one in a hundred {effects[(int)(0.99 * effects.Count)]:F1}, most {effects[^1]:F1} dBFS; over its ceiling in {100.0 * over / effects.Count:F1} % of the pictures");
    }
}
