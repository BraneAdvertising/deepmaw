using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Sound;
using Godot;
using Making;

namespace Deepmaw.Sounds;

/// <summary>Things nobody has recorded, because nobody knew they would be wished for: they sound by their stuff and size (core/Sound/Stuffed.cs, tools/port/sound/stuff.py). Whoever moves them says so: Hear(fx) for what the effects break and build, Moves once a picture for a body, Maker for the mode in which a person makes things. Animals among them have a voice (Calls).</summary>
public partial class SoundView
{
    readonly Dictionary<string, Cue> stuffCues = new(); readonly List<(string Cue, Vector3 At, float When, float Metres, float Loud, float Bend)> speaks = new();
    /// <summary>The mode in which a person makes things: every body in it is heard.</summary>
    public Maker Maker; float Tall => hero != null ? 2.3f * hero.R : 1.75f;
    Fx heard; /// <summary>From now on what this one breaks and builds is heard.</summary>
    public void Hear(Fx fx) { if (heard != null && IsInstanceValid(heard)) heard.Noised -= Noised; heard = fx; if (fx != null) { fx.Noised += Noised; TreeExiting += () => { if (heard != null && IsInstanceValid(heard)) heard.Noised -= Noised; heard = null; }; } }
    void Noised(Noise n, Stuff s, Vector3 at, float metres, float strength) { if (n == Noise.Falls) Lands(s, at, metres, strength); else OfStuff(s, n == Noise.Breaks ? Does.Break : Does.Made, at, metres, strength); }
    readonly float[] landed = new float[8];
    /// <summary>It meets the ground. In the recording of a fall it jumps two or three times by itself: so only the first one plays that, and the contacts that follow are single knocks.</summary>
    void Lands(Stuff s, Vector3 at, float metres, float strength) { int i = (int)Stuffed.Of(s); bool first = now - landed[i] > 0.6f; if (OfStuff(s, first ? Does.Fall : Does.Hit, at, metres, first ? strength : 0.7f * strength)) landed[i] = now; }

    Cue Known(string name, Does d) { if (!stuffCues.TryGetValue(name, out var c)) stuffCues[name] = c = Bank.Cue(name, d is Does.Break or Does.Fall ? Kin.Breaking : Kin.Body, d == Does.Break ? 3.2f : 2.4f, d == Does.Break ? 1.4f : 1.1f, d == Does.Made ? 0.12f : 0.05f); return c; }
    /// <summary>One thing of this stuff and so many metres breaks, falls, is struck or puts itself together. strength 0 to 1.</summary>
    public bool OfStuff(Stuff s, Does d, Vector3 at, float metres, float strength = 1)
    {
        if (Silent || Bank == null || d == Does.Roll || !(metres > 0.005f) /* rehearsals are that small */) return false; var (name, speed) = Stuffed.Sound(s, d, metres); return Given(Known(name, d), at, metres, Stuffed.Level(Stuffed.Of(s), d, metres, strength, Tall), speed);
    }
    bool Given(Cue c, Vector3 at, float metres, float level, float speed, bool loose = true /* a tuned one is played as high as it is asked */)
    {
        if (now - c.Last < c.Gap) return false; var h = HeardAt(at, c.Carry, 0.4f * metres); if (h.Gain < 0.004f || c.Pick(0.3f, out float any) is not { } t) return false; c.Last = now;
        return Send(new Later { Cue = c, Take = t, At = at, When = now + MathF.Min(1.2f, h.Delay), Db = level - t.M + Mathf.LinearToDb(h.Gain), Speed = loose ? speed * any : speed, Bus = Band(h.Cutoff), Kin = c.Kin, Score = c.Pri * h.Gain * Near01(0.4f * metres), On = true }, h.Delay);
    }
    /// <summary>It rolls: every picture as long as it does. key: the same for the same thing.</summary>
    public void Rolls(int key, Stuff s, Vector3 at, float metres, float speed)
    {
        float turns = Stuffed.Turns(metres, speed); if (turns <= 0 || Silent || Stuffed.Of(s) == Matter.Water) return; Hold(Stuffed.Sound(s, Does.Roll, metres).Name, key, Stuffed.Level(Stuffed.Of(s), Does.Roll, metres, MathF.Min(1, speed / (4 * MathF.Sqrt(metres))), Tall), at, 1.1f, turns, "Near", 0.4f * metres);
    }

    // ---- a body, whoever moves it ----
    sealed class Moving { public Vector3 V, At; public float Rest = 0.15f, Seen, /* metres a second at which it rolls, 0: it does not */ Rolls, Metres; public Stuff Of; }
    readonly Dictionary<int, Moving> moving = new(); readonly List<int> still = new();
    /// <summary>Once a step or a picture for every thing that can move: what stopped it since the last one was a blow, and what turns as fast as it goes rolls. v: metres a second; spin: radians a second.</summary>
    public void Moves(int key, Stuff s, Vector3 at, float metres, Vector3 v, float spin, float dt)
    {
        if (!moving.TryGetValue(key, out var m)) moving[key] = m = new Moving { V = v }; m.Seen = now; m.Of = s; m.At = at; m.Metres = metres; m.Rest -= dt; var was = m.V; m.V = v; float lost = (v - was + new Vector3(0, was.Y < -0.5f ? 9.8f * dt : 0, 0)).Length(), fast = new Vector2(v.X, v.Z).Length();
        if (lost > 1.1f && m.Rest <= 0) { m.Rest = 0.11f; float hard = Num.Clamp01((lost - 0.6f) / 8); if (was.Y < -0.9f && v.Y > was.Y + 0.6f) Lands(s, at, metres, hard); else OfStuff(s, Does.Hit, at, metres, hard); }
        float rim = 0.5f * metres * spin; m.Rolls = fast > 0.35f && MathF.Abs(v.Y) < 0.5f * fast && rim > 0.35f * fast && rim < 3 * fast ? fast : 0;
    }
    /// <summary>By the clock and not by pictures: bodies move sixty times a second, however fast the pictures come.</summary>
    void Forget() { if (moving.Count == 0) return; still.Clear(); int rollers = 0; foreach (var (k, m) in moving) { if (m.Seen < now - 0.15f) still.Add(k); else if (m.Rolls > 0 && rollers < 4) { rollers++; Rolls(k, m.Of, m.At, m.Metres, m.Rolls); } } foreach (int k in still) moving.Remove(k); }

    // ---- voices ----
    /// <summary>Is it flesh? A golden lion does not roar.</summary>
    static bool Lives(Making.Thing t) => Main_(t) is { } s && s.Name is "fur" or "hide" or "scale" or "feather" or "plume" or "chitin" or "wool" or "hair";
    static Stuff Main_(Making.Thing t) { Part best = null; foreach (var p in t.Parts) if (best == null || p.Weight > best.Weight) best = p; return best?.Stuff; }
    /// <summary>An animal made from a word lets itself be heard, if there is a recording of its family. said: what the player asked for. False: it has none, and is silent.</summary>
    public bool Call(Making.Thing t, string recipe, string said, Vector3 at, float strength = 1, float after = 0, float bend = 1)
    {
        if (Silent || Bank == null || !Lives(t) || Calls.Of(recipe, said) is not { } c) return false; bent = bend; float metres = MathF.Max(t.Size.X, MathF.Max(t.Size.Y, t.Size.Z)); if (after > 0) { speaks.Add((c.Cue, at, now + after, metres / c.Metres, strength, bend)); return true; } return Speak(c.Cue, at, metres / c.Metres, strength);
    }
    float bent = 1; bool Speak(string name, Vector3 at, float times, float strength)
    {
        if (!stuffCues.TryGetValue(name, out var c)) stuffCues[name] = c = Bank.Cue(name, Kin.Town, 2.6f, 1.6f, 0.4f); float metres = times * (Natural.TryGetValue(name, out float n) ? n : 1), q = metres / Tall, far = q < 0.3f ? MathF.Max(-20, 10 * MathF.Log10(q / 0.3f)) : 0;
        return Given(c, at, metres, -25 + Math.Clamp(9 * MathF.Log10(MathF.Max(0.02f, metres)), -9, 7) + far + 20 * MathF.Log10(0.2f + 0.8f * strength), bent * Calls.Speed(n > 0 ? n : 1, metres));
    }
    static readonly Dictionary<string, float> Natural = Nature(); static Dictionary<string, float> Nature() { var l = new Dictionary<string, float>(); foreach (var f in Calls.Families) if (Calls.Of(f == "raven" ? "crow" : f) is { } c) l[c.Cue] = c.Metres; return l; }

    // ---- deeds ----
    sealed class Doer { public Rhythm R; public float Seen; }
    readonly Dictionary<(int, int), Doer> doers = new(); readonly List<(int, int)> idle = new(); readonly List<Note> notes = new();
    /// <summary>Every picture (or step) in which a thing does something it was told to: singing, snoring, dancing (core/Sound/Rhythm.cs). key and no: the thing and which of its deeds; whoever moves it knows when it does it (near, at night, when touched). word: the word of Verbs.txt, if known; name: what it is, for the voice of an animal.</summary>
    public void Performs(int key, int no, Making.Thing t, Making.Deed deed, Vector3 at, float dt, string word = null, string name = null)
    {
        if (Silent || Bank == null || deed == null) return; if (!doers.TryGetValue((key, no), out var d)) doers[(key, no)] = d = new Doer { R = new Rhythm(t, deed, (uint)(key * 31 + no), word ?? deed.Word, name) }; d.Seen = now; if (!d.R.Heard) return; notes.Clear(); d.R.Step(dt, notes); if (notes.Count == 0) return;
        float metres = MathF.Max(t.Size.X, MathF.Max(t.Size.Y, t.Size.Z)), q = metres / Tall, size = Math.Clamp(8 * MathF.Log10(MathF.Max(1e-3f, metres)), -8, 7) + (q < 0.15f ? MathF.Max(-24, 11 * MathF.Log10(q / 0.15f)) : 0);
        foreach (var n in notes) { if (n.Cue == null) { var (name_, speed) = Stuffed.Sound(n.Stuff, Does.Hit, n.Metres); Given(Known(name_, Does.Hit), at, n.Metres, n.Db + size - (Stuffed.Of(n.Stuff) is Matter.Soft or Matter.Paper ? 5 : 0), speed * n.Speed, false); } else Given(Piece(n.Cue), at, metres, n.Db + size, n.Speed, false); }
    }
    static readonly Making.Deed slumber = new(Verb.Sleep);
    /// <summary>All that a thing does by itself, for one who does not know better when it does it: its deeds that go on always, and one that was made asleep snores. age: seconds since it was made.</summary>
    public void Behaves(int key, Making.Thing t, Vector3 at, float dt, float age = 9, string name = null)
    {
        bool sleeps = false; if (t.Deeds is { } l) for (int i = 0; i < l.Count; i++) { sleeps |= l[i].Verb == Verb.Sleep; if (l[i].When is When.Always or When.Now_and_then || l[i].When == When.Once && age < 3) Performs(key, i, t, l[i], at, dt, l[i].Word, name); } if (!sleeps && t.Mood == "sleeping") Performs(key, 99, t, slumber, at, dt, "snore", name);
    }
    Cue Piece(string name) { if (!stuffCues.TryGetValue(name, out var c)) stuffCues[name] = c = Bank.Cue(name, Kin.Body, 2, 1.1f, -1 /* two notes at once */); return c; }
    void Rests() { if (doers.Count == 0) return; idle.Clear(); foreach (var (k, d) in doers) if (d.Seen < now - 3) idle.Add(k); foreach (var k in idle) doers.Remove(k); }

    // ---- the mode in which a person makes things ----
    readonly Dictionary<Maker.Made, float> known = new(); readonly List<Maker.Made> lost_ = new();
    void Makes(float dt)
    {
        if (Maker == null) return; Matter broke = (Matter)255; foreach (var m in Maker.All)
        {
            var b = m.Body; if (b.Gone || Main_(b.Thing) is not { } s) continue; var at = new Vector3(b.At.X, b.At.Y, b.At.Z); float size = 2 * MathF.Max(b.Half.X, MathF.Max(b.Half.Y, b.Half.Z));
            if (!known.TryGetValue(m, out float speaksAt)) { if (!b.Piece) { OfStuff(s, Does.Made, at, size, 0.7f); { var how = Core.Sound.Running.Of(m.Text, m.Word); Call(b.Thing, m.Word, m.Word, at, 0.8f * how.Loud, 0.6f, how.Speed); } } else if (Stuffed.Of(s) != broke) { broke = Stuffed.Of(s); OfStuff(s, Does.Break, at, size * 1.3f, 0.9f); } known[m] = speaksAt = now + 9 + 14 * GD.Randf(); }
            if (!b.Piece) { if (b.Thing.Deeds is { Count: > 0 } l) { ulong on = Maker.Doings.Of(b).Acts; for (int i = 0; i < l.Count && i < 64; i++) if ((on >> i & 1) != 0) Performs(5000 + b.Id, i, b.Thing, l[i], at, dt, null, m.Word); } else Behaves(5000 + b.Id, b.Thing, at, dt, b.Age, m.Word); } if (!b.Rests) Moves(5000 + b.Id, s, at, size, new Vector3(b.Speed.X, b.Speed.Y, b.Speed.Z), MathF.Sqrt(b.Spin.X * b.Spin.X + b.Spin.Z * b.Spin.Z), dt); if (now > speaksAt) { var how = Core.Sound.Running.Of(m.Text, m.Word); known[m] = now + how.Wait * (11 + 18 * GD.Randf()); if (!b.Piece) Call(b.Thing, m.Word, m.Word, at, 0.6f * how.Loud, 0, how.Speed); } if (!b.Piece) Runs(m, at, dt);
        }
        lost_.Clear(); foreach (var m in known.Keys) if (m.Body.Gone) lost_.Add(m); foreach (var m in lost_) { known.Remove(m); motors.Remove(m); }
    }
    /// <summary>Once a picture, from Tick.</summary>
    void Things(float dt) { Forget(); Rests(); Makes(dt); Between(dt); for (int i = speaks.Count - 1; i >= 0; i--) if (speaks[i].When <= now) { var q = speaks[i]; speaks.RemoveAt(i); bent = q.Bend; Speak(q.Cue, q.At, q.Metres, q.Loud); } }
}
