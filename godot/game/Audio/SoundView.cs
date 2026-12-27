using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What the ear is surrounded by. SoundView fills what the island alone tells; the city and the sky lanes set the rest (Street, Town, Rain, Gale) each frame.</summary>
public sealed class Surroundings { public bool Under, Night, Space, Survival; public int Stage; public float Street, Town, Shore, High, Rain, Gale, Danger; public bool Boss; }

public enum Ground { Grass, Sand, Street, Shallow, Wet, Rubble }
/// <summary>What the front of a house is made of.</summary>
public enum Wall { Brick, Plaster, Glass, Steel }

/// <summary>Everything that is heard in a match. Apply(world.Events) turns what happened into sound; other lanes call Play, Break, Hold and the few names below.
/// Distances, sizes, places and the roar of rubble follow core/Sound; the recordings lie in assets/sound (tools/port/sound/bake.js).</summary>
public partial class SoundView : Node3D
{
    public readonly Surroundings Around = new(); public readonly Mood Mood = new(); public readonly Places Places = new(); public readonly Rubble Rubble = new();
    /// <summary>Asked for every step on land; without it the island decides between sand and grass. The city says where streets are.</summary>
    public Func<float, float, Ground> GroundAt;
    /// <summary>Set by a demo or a cut-scene; otherwise the camera hears, and its distance to the hero is the yardstick.</summary>
    public Vector3? Ear; public float Arm;
    /// <summary>False: the scene itself says what is around (the demo); true: crowd, cars, hunters and rays are read from the world.</summary>
    public bool Hears = true;
    /// <summary>Survival: the listener is a person, not a monster (no hero): how big, in metres. Around.Danger and Around.Boss are then set by the scene.</summary>
    public float ListenerR;
    /// <summary>Somebody speaks: the music steps back. Silent: a film with a sound of its own runs, nothing of the world is heard.</summary>
    public bool Talk, Silent; /* dB: the chapters of the story are brought to one loudness (StoryGame) */ public float Trim;
    public SoundScore Score { get; private set; } public SoundBank Bank { get; private set; } public SoundMix Mix { get; private set; } public int Started;
    readonly World world; readonly Monster hero; float hour; /* the clock time, for matches in which the day passes */ public float Hour { set => hour = value; }

    sealed class Voice { public AudioStreamPlayer3D P; public float Lufs = -99, Began = -9; public string Name = ""; public float Db; }
    readonly Voice[] voices = new Voice[Places.All];
    struct Later { public Cue Cue; public Vector3 At; public float When, Db, Speed; public Take Take; public string Bus; public Kin Kin; public float Score; public bool On; }
    readonly Later[] later = new Later[40];
    /// <summary>A sound that lasts: it is kept alive by being asked for every frame.</summary>
    sealed class Held { public AudioStreamPlayer3D P; public AudioStreamPlayer Flat; public float Db = -80, Want = -80, Speed = 1; public int Seen; public float M; }
    readonly Dictionary<(string, int), Held> held = new(); readonly List<(string, int)> gone = new(); int frame; float now, mutter = 5, bird = 3; bool wasUnder; readonly float[] cried = new float[64], weary = new float[64], wearyAt = new float[64];
    int rays; bool rayNear;

    Cue hit, bite, chomp, tear, down, jump, thud, quake, splash, bigsplash, wade, gulp, crunch, bones, swallow, whirl, dash, grab, tier, unlock, shell, missile, gun, gunNear, jet, sonic, siren, scream, gasp, horn, crash, window, steel, blast, whoosh, groan, nuke, breach, pistol, thunder, tree, getup, steam, plate;
    Cue pop, brick, plaster, impact, crumble, collapse, debris, glass, shatter, metal, boom, explode, topple; readonly Cue[] ground = new Cue[6], step = new Cue[4], hunt = new Cue[4], dying = new Cue[4], roar = new Cue[4], hurt = new Cue[4], muttering = new Cue[4];

    public SoundView(World w, Monster player) { world = w; hero = player; hour = w?.Setup?.Hour ?? 16; Name = "Sound"; }

    public override void _Ready()
    {
        Mix = new SoundMix(); Bank = SoundBank.Again(); var b = Bank;
        string[] who = { "deepmaw", "ferrox", "gormaul", "skritch" }, gs = { "grass", "sand", "street", "shallow", "wet", "rubble" }; for (int i = 0; i < gs.Length; i++) ground[i] = b.Cue("ground." + gs[i], pri: 2, carry: 1, gap: 0.08f, levelsOf: "step", db: i == 2 ? -3 : i is 3 or 5 ? 0 : i == 4 ? -2 : -3);
        for (int i = 0; i < 4; i++) { bool own = b.Has("step.any"); /* the owner's set: one voice for each monster, so it hunts and dies in it as well */ step[i] = b.Cue("step." + who[i], pri: 2.5f, carry: 2.4f, gap: 0.1f, levelsOf: "step", takesOf: own ? i == 1 ? "step.ferrox" : "step.any" : null); roar[i] = b.Cue(who[i] + ".roar", pri: 7, carry: 1.8f, gap: 0.25f, mood: 0.12f, levelsOf: "roar"); hunt[i] = b.Cue(who[i] + ".hunt", pri: 6, carry: 1.8f, gap: 0.4f, mood: 0.1f, levelsOf: "hunt", takesOf: own ? who[i] + ".roar" : null); dying[i] = b.Cue(who[i] + ".die", pri: 8, carry: 2.2f, gap: 1, mood: 0.1f, levelsOf: "die", takesOf: own && i != 2 ? who[i] + ".hurt" : null); if (own && i != 2) dying[i].Slow = 0.72f; hurt[i] = b.Cue(who[i] + ".hurt", pri: 5, carry: 1.4f, gap: 0.12f, mood: 0.25f, levelsOf: "hurt"); muttering[i] = b.Cue(who[i] + ".mutter", pri: 3, carry: 2.2f, gap: 1, levelsOf: "mutter"); }
        hit = b.Cue("hit", pri: 4, carry: 1.5f, mood: 0.2f); bite = b.Cue("bite", mood: 0.05f); chomp = b.Cue("chomp", pri: 4, carry: 1.3f, mood: 0.16f); tear = b.Cue("tear", pri: 4, carry: 1.3f, mood: 0.25f); down = b.Cue("down", pri: 7, carry: 2.5f, gap: 0.4f, mood: 0.5f); jump = b.Cue("jump", carry: 1.3f, gap: 0.2f); thud = b.Cue("thud", pri: 4, carry: 1.6f, gap: 0.1f); quake = b.Cue("quake", pri: 8, carry: 3, gap: 0.5f);
        splash = b.Cue("splash", carry: 1.3f, gap: 0.15f); bigsplash = b.Cue("bigsplash", pri: 5, carry: 2, gap: 0.3f); wade = b.Cue("wade", pri: 2, gap: 0.16f); gulp = b.Cue("gulp", gap: 0.9f); crunch = b.Cue("crunch", pri: 2, gap: 0.07f); bones = b.Cue("bones", pri: 2, gap: 0.9f); swallow = b.Cue("swallow", pri: 6, carry: 2.5f, gap: 0.3f); whirl = b.Cue("whirl", pri: 4, carry: 1.5f, gap: 0.3f); dash = b.Cue("dash", pri: 3.5f, carry: 1.3f, gap: 0.2f); grab = b.Cue("grab", gap: 1.1f); breach = b.Cue("breach", pri: 5, carry: 2, gap: 0.4f); pistol = b.Cue("pistol", pri: 3, carry: 1.8f, gap: 0.05f, mood: 0.08f); thunder = b.Cue("thunder", Kin.Always, 5, 6, 1); nuke = b.Cue("nuke", pri: 9, carry: 5, gap: 1, mood: 0.5f); tree = b.Cue("treefall", carry: 1.4f, gap: 0.12f); getup = b.Cue("getup", gap: 0.3f); steam = b.Cue("steam", carry: 1.3f, gap: 0.3f); plate = b.Cue("plate", pri: 4, carry: 1.3f, gap: 0.12f); whoosh = b.Cue("whoosh", carry: 1.3f, gap: 0.15f);
        tier = b.Cue("tier", Kin.Always, gap: 1); unlock = b.Cue("unlock", Kin.Always, gap: 0.5f); shell = b.Cue("shell", carry: 1.8f, gap: 0.1f, mood: 0.05f); missile = b.Cue("missile", carry: 1.6f, gap: 0.5f, mood: 0.05f); gun = b.Cue("gun", pri: 4, carry: 2.5f, gap: 0.35f, mood: 0.05f, levelsOf: "explode", db: -3); gunNear = b.Cue("gunnear", pri: 4, carry: 1.5f, gap: 0.12f, mood: 0.05f, levelsOf: "explode", db: -4); jet = b.Cue("jet", pri: 4, carry: 3.5f, gap: 1.5f, levelsOf: "jetpass"); sonic = b.Cue("sonic", pri: 5, carry: 3.8f, gap: 1.2f); blast = b.Cue("blast", pri: 6, carry: 3, gap: 0.2f, levelsOf: "explode", db: 1);
        siren = b.Cue("siren", Kin.Siren, 2, 2, 2.5f); scream = b.Cue("cry", Kin.Town, 1.5f, 1.5f, 0.35f); gasp = b.Cue("gasp", Kin.Town, 1.5f, 1.5f, 6); horn = b.Cue("horn", Kin.Town, 1.5f, 0.9f, 0.25f); crash = b.Cue("crash", Kin.Town, 2, 1, 0.12f);
        pop = b.Breaks("crumb", 0.12f, 0.08f, 0.9f, takesOf: "crunch"); impact = b.Breaks("impact", 0.55f, 0.12f, 0.5f, carry: 1.4f); crumble = b.Breaks("crumble", 0.9f, 0.16f, 0.9f); collapse = b.Breaks("collapse", 2.5f, 0.5f, 1.6f, big: true, carry: 3, pri: 6); debris = b.Breaks("debris", 0.8f, 0.16f, 1.1f); brick = b.Breaks("brick", 0.8f, 0.14f, 0.9f); plaster = b.Breaks("plaster", 0.7f, 0.14f, 0.9f); glass = b.Breaks("glass", 0.35f, 0.2f, 0.45f, glass: true); window = b.Breaks("window", 0.35f, 0.22f, 0.6f, glass: true); shatter = b.Breaks("shatter", 0.7f, 0.15f, 0.7f, big: true, glass: true); metal = b.Breaks("metal", 0.5f, 0.2f, 0.5f, glass: true); steel = b.Breaks("steel", 0.6f, 1.2f, 3, big: true, glass: true, carry: 2.5f); boom = b.Breaks("boom", 0.7f, 0.1f, 0.45f, carry: 2, pri: 5); explode = b.Breaks("explode", 1, 0.15f, 0.8f, big: true, carry: 2.2f, pri: 6); topple = b.Breaks("topple", 0.8f, 0.12f, 0.6f, big: true); groan = b.Breaks("groan", 0.4f, 0.5f, 1.8f, big: true, carry: 2);
        for (int i = 0; i < voices.Length; i++) { voices[i] = new Voice { P = Player3D("Near") }; AddChild(voices[i].P); } foreach (var c in step) { c.Heavy = 0.6f; c.Deepest = 0.78f; } foreach (var c in dying) c.Heavy = 0.5f; foreach (var c in hunt) c.Heavy = 0.5f; quake.Heavy = down.Heavy = thud.Heavy = swallow.Heavy = 0.7f; foreach (var c in roar) c.Heavy = 0.6f; foreach (var c in hurt) c.Heavy = 0.6f; foreach (var c in muttering) c.Heavy = 0.6f; Alive(b); Sea(b); Ends(b); More(b); Heights(b); Owner(b); Web(b); Street(b); Nearby(b); Acts(b); foreach (var c in new[] { explode, boom, blast, gun, gunNear, missile, horn, doorSlam, bell, crash }) c.Tires = true; Array.Fill(torn, -9f); Array.Fill(hurtAt, -9f); Houses ??= world?.Breaking; Score = new SoundScore(this, b); Array.Fill(cried, -9f); if (Main.Arg("soundlog") != null) Tally = new(); WatchBegins(); if (Main.Arg("soundrec") != null) { AudioServer.AddBusEffect(0, tape = new AudioEffectRecord()); tape.SetRecordingActive(true); }        GD.Print($"SOUND {b.Count} recordings read in {b.Milliseconds:F0} ms, {b.MusicMilliseconds:F0} of it for the {(b.NewMusic ? "new music" : "music of the web version")}");
    }
    /// <summary>The engine only pans; loudness and dullness come from core/Sound/Hearing.cs.</summary>
    internal static AudioStreamPlayer3D Player3D(string bus) => new() { AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, AttenuationFilterDb = 0, MaxDistance = 0, PanningStrength = 0.9f, MaxDb = 6, Bus = bus, TopLevel = true };
    static string Band(float cutoff) => cutoff > 9000 ? "Near" : cutoff > 2600 ? "Mid" : "Far";

    Vector3 ear; float arm = 10;
    public Heard HeardAt(Vector3 p, float carry, float sourceR = 0) => Hearing.At(p.DistanceTo(ear), arm, carry, sourceR, hero?.R ?? ListenerR);
    int PlayingOf(Kin k) => Places.Count(k, now);

    /// <summary>One sound at a place. r: the size of the monster (or thing) that makes it; vol 0..1.2.</summary>
    public bool Play(Cue c, Vector3 at, float r, float vol = 1)
    {
        if (Silent || now - c.Last < c.Gap && c.Kin != Kin.Breaking) return false; var h = HeardAt(at, c.Carry, r); bool far = OnFoot && r > Afoot.From && c.Carry >= 1.5f && c.Kin is Kin.Body or Kin.Breaking && !Around.Under; if (far) h = Afoot.Hear(h, r, at.DistanceTo(ear), arm, ListenerR); float g = h.Gain * vol; if (g < 0.004f) return false;
        if (c.Kin == Kin.Breaking && !Rubble.Alone(c.Id, now, c.Weight * MathF.Min(1.2f, vol), h.Gain, c.Few, c.Many, rayNear, PlayingOf(Kin.Breaking), c.Big, at.X, at.Y, at.Z, c.Glass)) return false;
        float big = Hearing.Of(r); var t = c.Pick(big, out float speed); if (t == null) return false; if (c.Tires) c.Worn = c.Worn * MathF.Exp(-(now - c.Last) / 4) + 1; c.Last = now; float db = c.LevelAt(big) - t.M + Mathf.LinearToDb(g) - (c.Tires ? MathF.Min(6, 1.5f * (c.Worn - 1)) : 0); if (c.Mood > 0) Mood.Blow(c.Mood * MathF.Min(1, vol), h.Gain);
        bool cry = c.Cry; if (cry && c.Pri >= 7) Mix.Roar(MathF.Min(1, vol) * MathF.Pow(h.Gain, 0.6f) * (0.35f + 0.65f * Num.Smooth(0, 0.6f, big)), 0.4f + 1.3f * big);
        var l = new Later { Cue = c, At = at, When = now + reacts + MathF.Min(1.2f, h.Delay * (0.6f + 4.5f * big)) /* a giant's far is miles */, Db = db, Speed = speed, Take = t, Kin = c.Kin, Score = c.Pri * g * Near01(r), On = true, Bus = cry ? "Cries" : c.Kin is Kin.Siren or Kin.Town ? h.Cutoff > 6000 ? "Town" : "TownFar" : far && h.Cutoff < 800 ? "Rumble" : Band(h.Cutoff) }; if (far && cry && h.Cutoff < 9000) l.Bus = h.Cutoff < 800 ? "Rumble" : Band(h.Cutoff);
        if (world != null && c.Kin != Kin.Always) Waterline(ref l, r, cry);
        if (c.Heavy > 0 && big > 0.44f) { float k = c.Heavy * Num.Smooth(0.4f, 0.68f, big); var deep = l; deep.Speed *= MathF.Max(c.Deepest, Mathf.Lerp(0.56f, 0.44f, Num.Smooth(0.6f, 0.95f, big))); deep.Db += Mathf.Lerp(-16, 0, k); deep.Score *= 0.5f; Send(deep, h.Delay); }   // the same once more, an octave down: longer and deeper, the more the bigger
        if (c.Tail > 0) Tails(c, at, r, g, big, MathF.Min(1.2f, h.Delay * (0.6f + 4.5f * big))); return Send(l, h.Delay + reacts);
    }
    /// <summary>For the places: who is larger than the hero comes before what is small.</summary>
    float Near01(float r) => hero == null ? 1 : MathF.Pow(Math.Clamp(r / MathF.Max(0.01f, hero.R), 0.05f, 8), 0.22f);
    /// <summary>The surface parts two worlds: what sounds on its other side is faint and dull. The hero's own voice under water goes through the bones: loud and near.</summary>
    void Waterline(ref Later l, float r, bool cry)
    {
        bool sunk = l.At.Y + 1.2f * r < world.Sea.Height(l.At.X, l.At.Z, world.Time), own = hero != null && MathF.Abs(r - hero.R) < 0.01f * r && l.At.DistanceSquaredTo(V(hero)) < 6 * r * r;
        Vacuum(ref l, own); if (Around.Space) return; if (Around.Under && own) { l.Bus = "Own"; l.Db += cry ? 2 : -3; } else if (sunk != Around.Under) { l.Db -= own ? 6 : 13; if (sunk) l.Bus = "Far"; }
    }
    bool Send(in Later l, float delay)
    {
        if (delay < 0.02f && fresh < AtOnce) return Start(l); for (int i = 0; i < later.Length; i++) if (!later[i].On) { later[i] = l; return true; } return false;
    }
    /// <summary>Starting a sound costs the engine up to a millisecond: a few in one picture, the rest in the next.</summary>
    const int AtOnce = 3; int fresh, began = -1;
    /// <summary>LUFS at the ear below which a sound takes no place once half of them are taken: under a fight nobody hears it, and it would push out others.</summary>
    const float Faint = -47; int faint, cut;
    bool Start(in Later l)
    {
        if (!(float.IsFinite(l.Db) && float.IsFinite(l.Speed) && l.At.IsFinite()) || l.Speed < 0.02f || l.Speed > 16) { Bad(l.Cue.Name); return false; } fresh++; float ear = l.Db + l.Take.M; if (ear < Faint && (l.Kin is Core.Sound.Kin.Body or Core.Sound.Kin.Breaking) && Places.Busy(now) > Places.All / 2) { faint++; return false; }
        int i = Places.Ask(l.Kin, l.Score, now, l.Take.Seconds / l.Speed, out bool robbed, l.Cue.Id); if (i < 0) return false; var p = voices[i].P; Started++; if (robbed && voices[i].Lufs > -32 && now - voices[i].Began < 0.4f * voices[i].P.Stream.GetLength() / voices[i].P.PitchScale) { cut++; if (Tally != null) GD.Print($"CUT {voices[i].Name} {voices[i].Lufs:F0} after {now - voices[i].Began:F2} s by {l.Cue.Name} {ear:F0}"); }
        p.Stream = l.Take.Stream; p.Bus = Names.Of(l.Bus); p.VolumeDb = l.Db; p.MaxDb = 24; p.PanningStrength = OnFoot ? 1.8f : 0.9f; /* on foot left and right matter most: they have no arrow */ p.PitchScale = l.Speed; p.GlobalPosition = l.At; if (mask) Masked(l.Cue.Name, l.Db + l.Take.M, i); voices[i].Lufs = l.Db + l.Take.M; voices[i].Began = now; voices[i].Name = l.Cue.Name; voices[i].Db = l.Db; Focus(l.Cue.Name, voices[i].Lufs); p.VolumeDb -= Dip(l.Cue.Name); p.Play(); if (Tally != null) { Tally.TryGetValue(l.Cue.Name, out int n); Tally[l.Cue.Name] = n + 1; Heard(l.Cue.Name, l.Db + l.Take.M); } return true;
    }
    /// <summary>Tests (--soundlog): how often each sound was started; printed when the scene ends. --soundrec=file.wav: everything that was heard; works without a screen (--headless), in real time. --soundfor=40: ends by itself.</summary>
    public SortedDictionary<string, int> Tally; int mostAtOnce; float secs = Main.ArgF("soundfor", float.MaxValue);
    AudioEffectRecord tape;
    public override void _ExitTree() { WatchEnds(); Sky = null; Birds = null; Swimmers = null; Giants = null; if (tape != null) { tape.GetRecording()?.SaveToWav(Main.Arg("soundrec")); tape.SetRecordingActive(false); } if (Tally != null) { LevelTable(); GD.Print($"SOUNDS {now:F0} s, {Started} started, at most {mostAtOnce} at once, thrown out {Places.Stolen} (town {Places.StolenFromTown}), refused {Places.Refused}, too faint {faint}, loud ones cut short {cut}, heat {Mood.Heat:F2}, {Score.Playing}, {cost / Math.Max(1, pictures):F3} ms a picture (worst {worst:F2}, without the mixer {worstOwn:F2}; waited for it {lockSum / Math.Max(1, locks):F3} ms in {locks} of them), held {string.Join(' ', heldEver)} | {string.Join(", ", Tally)}");} }
    readonly SortedSet<string> heldEver = new();
    /// <summary>A sound without a place: the interface, growing, a new power.</summary>
    public void Say(Cue c, float vol = 1) => Play(c, ear, hero?.R ?? 1, vol);

    /// <summary>A sound that lasts as long as it is asked for every frame. level: LUFS next to it. at == null: all around.</summary>
    public void Hold(string bed, int key, float level, Vector3? at = null, float carry = 1, float speed = 1, string bus = "Air", float sourceR = 0)
    {
        if (!(float.IsFinite(level) && float.IsFinite(speed)) || speed < 0.02f || speed > 16 || at is { } there && !there.IsFinite()) { Bad(bed); return; } if (!held.TryGetValue((bed, key), out var h))
        {
            if (level < -70 || began == frame) return; began = frame;   /* a long recording takes milliseconds to open: one in a picture, and from its start (looking for another place takes longer) */ var t = Bank.One(bed); if (t == null) return; h = held[(bed, key)] = new Held { M = t.M };
            if (at.HasValue) { AddChild(h.P = Player3D(bus)); h.P.Stream = t.Stream; h.P.MaxDb = 24; h.P.GlobalPosition = at.Value; h.P.VolumeDb = -80; h.P.Play(); } else { AddChild(h.Flat = new AudioStreamPlayer { Stream = t.Stream, Bus = bus, VolumeDb = -80 }); h.Flat.Play(); }
        }
        h.Seen = frame; h.Speed = speed; float g = 1; if (at.HasValue && h.P != null) { var e = HeardAt(at.Value, carry, sourceR); g = e.Gain; h.P.GlobalPosition = at.Value; if (bus is "Near" or "Mid" or "Far") h.P.Bus = Names.Of(Band(e.Cutoff)); else if (bus == "Town") h.P.Bus = Names.Of(e.Cutoff > 6000 ? "Town" : "TownFar"); }
        h.Want = g < 0.003f ? -80 : level - h.M + Mathf.LinearToDb(g);
    }

    // ---- names for the other lanes ----
    /// <summary>A newsreel runs: every frame. Only the projector is heard (and ReelBlast), whatever Silent says.</summary>
    public void Reel() => Hold("projector", 0, -40, null, 1, 1, "Reel");
    public void ReelBlast() { var t = Bank.One("nuke"); if (t == null) return; var p = new AudioStreamPlayer { Stream = t.Stream, Bus = "Reel", VolumeDb = -15 - t.M }; AddChild(p); p.Finished += p.QueueFree; GetTree().CreateTimer(0.35, false).Timeout += () => { if (IsInstanceValid(p) && p.IsInsideTree()) p.Play(); }; }
    /// <summary>Lightning was seen: the seconds until it is heard, and how near it is, 0..1. A near one cracks, a far one only rolls. For Look.Thunder.</summary>
    public void Thunder(float delay, float near)
    {
        if (thunder == null || Silent) return; var t = thunder.Pick(0.3f, out float speed); if (t == null) return; float a = GD.Randf() * MathF.Tau; var l = new Later { Cue = thunder, At = ear + 50 * new Vector3(MathF.Cos(a), 0.6f, MathF.Sin(a)), When = now + delay, Db = Mathf.Lerp(-31, -17, near) - t.M, Speed = speed * Mathf.Lerp(0.7f, 1, near), Take = t, Kin = Kin.Always, Score = 5, On = true, Bus = near > 0.75f ? "Near" : near > 0.4f ? "Mid" : "Far" };
        for (int i = 0; i < later.Length; i++) if (!later[i].On) { later[i] = l; return; }
    }
    Look sky;
    /// <summary>The sky of the scene: its rain is heard, and its thunder.</summary>
    public Look Sky { set { if (sky == value) return; if (sky != null) sky.Thunder -= Thunder; sky = value; if (sky != null) sky.Thunder += Thunder; } }
    /// <summary>The heat ray, every frame while it burns. mouth: where it comes from.</summary>
    public void Ray(int monster, Vector3 mouth, float r, int level = 1)
    {
        float big = Hearing.Of(r), lv = Mathf.Lerp(-23, -17.5f, Num.Clamp01(big / 0.65f)) + (level - 1) - (jaws > 0 ? 5 : 0); if (!held.ContainsKey(("ray", monster)) && Bank.Has("blast") && !Play(laser, mouth, r)) Play(sonic, mouth, r, 0.6f);
        Hold("ray", monster, lv, mouth, 2, Mathf.Lerp(1.05f, 0.66f, big), "Near", r); rays++; if (HeardAt(mouth, 2, r).Gain > 0.3f) rayNow = true;
    }
    bool rayNow; float talk, fellAt = -99;
    /// <summary>A siren that stands or drives: two of them are heard at most, the nearest.</summary>
    public void Siren(int id, Vector3 at, bool ambulance = false) => sirens.Add((id, at, ambulance)); readonly List<(int id, Vector3 at, bool amb)> sirens = new(16); static readonly Comparison<(int id, Vector3 at, bool amb)> nearer = (a, b) => a.at.LengthSquared().CompareTo(b.at.LengthSquared());
    public void AirRaid(Vector3 tower) => Hold("airraid", 0, -21, tower, 5, 1, "Town");
    public void Helicopter(int id, Vector3 at) => Hold("heli", id, -20, at, 2, 0.95f + 0.1f * (id * 0.37f % 1), "Near");
    public void Engine(int id, Vector3 at, float effort) => Hold("engine", id, -27 + 4 * effort, at, 1.2f, 0.7f + 0.35f * effort, "Near");
    public void Gun(Vector3 at) => Play(HeardAt(at, 1.5f).Far < 1.4f ? gunNear : gun, at, 6); public void Missile(Vector3 at) => Play(missile, at, 1); public void Jet(Vector3 at) => Play(jet, at, 10);
    public void Scream(Vector3 at, float vol = 1) => Play(scream, at, hero?.R ?? 1, vol); public void Horn(Vector3 at) => Play(horn, at, hero?.R ?? 1); public void CarCrash(Vector3 at) => Play(crash, at, hero?.R ?? 1);
    public void Roar(Monster m) => Play(roar[(int)m.Species], V(m), m.R); public void Hurt(Monster m, float vol = 1) { if (m == null) return; int i = m.Id & 63; float worn = weary[i] * MathF.Exp(-(now - wearyAt[i]) / 10); if (now - cried[i] < 0.6f + 0.6f * worn) return; /* who is shot at for minutes gets hoarse: it cries more and more seldom */ weary[i] = worn + 1; wearyAt[i] = cried[i] = now; reacts = 0.06f + 0.16f * Hearing.Of(m.R); Play(hurt[(int)m.Species], V(m), m.R, vol); reacts = 0; }
    /// <summary>Seconds until pain becomes a cry, longer in a larger body: the bite or blow is heard first, then the cry.</summary>
    float reacts;
    /// <summary>state: 0 calm, 1 hunting, 2 hurt, 3 dying, 4 triumphant.</summary>
    public void Say(Monster m, Species who, int state) => Play((state switch { 0 => muttering, 1 => hunt, 2 => hurt, 3 => dying, _ => roar })[(int)who], V(m), m.R);
    public void Blow(Vector3 at, float r, float strength = 1) => Play(hit, at, r, strength); public void Tear(Vector3 at, float r) => Play(tear, at, r); public void Sweep(Monster m) => Play(whirl, V(m), m.R); public void Falls(Monster m) => Play(down, V(m), m.R); public void Dash(Monster m) => Play(dash, V(m), m.R); public void Grab(Monster m) => Play(grab, V(m), m.R); public void Flung(Vector3 at, float size) => Play(whoosh, at, size);
    static Vector3 V(Monster m) => new(m.X, m.ChestY, m.Z);
    /// <summary>Rooms broken out of a house in one blow; metres across the hole.</summary>
    public void Rooms(Vector3 at, int rooms, Wall wall)
    {
        float v = Math.Clamp(0.25f + 0.12f * MathF.Sqrt(rooms), 0.25f, 1.1f), r = 1 + MathF.Sqrt(rooms); Play(wall switch { Wall.Brick => brick, Wall.Plaster => plaster, _ => crumble }, at, r, wall is Wall.Glass or Wall.Steel ? 0.7f * v : v);
        if (wall is Wall.Glass or Wall.Steel) Play(rooms > 12 ? shatter : window, at, r, v); else if (GD.Randf() < 0.3f) Play(glass, at, r, 0.6f * v); if (wall == Wall.Steel) Play(rooms > 10 ? steel : metal, at, r * 2, v); else if (rooms > 40) Play(steel, at, r * 2, 0.7f * v);
    }
    public void Rooms(Vector3 at, int rooms, bool glassy) => Rooms(at, rooms, glassy ? Wall.Glass : Wall.Plaster);
    /// <summary>A part of a house starts to give (landed false) or strikes the ground.</summary>
    public void Collapse(Vector3 at, int rooms, bool landed) { float r = 2 + 0.6f * MathF.Sqrt(rooms); if (!landed) { Play(groan, at, r); return; } float fresh = 0.45f + 0.55f * Num.Smooth(1, 9, now - fellAt); fellAt = now; /* the first house is an event, the tenth in a row a noise */ Play(rooms > 24 ? collapse : topple, at, r, fresh * Math.Clamp(0.4f + rooms / 300f, 0.4f, 1.1f)); if (rooms > 40) Layers(at, r, fresh * Math.Clamp(0.4f + rooms / 300f, 0.4f, 1)); /* a house, not a corner of one */ if (rooms > 500 && fresh > 0.7f) Play(quake, at, r, Math.Clamp(rooms / 3000f, 0.35f, 1)); }

    /// <summary>The weight of the body, and on top what the foot lands on. In water over the ankles the splash is all there is.</summary>
    public void Footfall(Monster m, Vector3 at)
    {
        if (m == null) return; float vol = m == hero ? noTread ? 1 : 1 + 0.35f * Mood.Heat /* 2.6 dB heavier in the thick of a fight */ : 0.9f, wet = Seen(m).Depth / MathF.Max(0.05f, m.R); if (wet > 0.75f) { Play(wade, at, m.R); return; } if (wet < 0.06f && FirstFoot(m, at)) return;
        var g = wet > 0.04f ? Ground.Shallow : GroundOf(at); var c = step[(int)m.Species]; Play(c, at, m.R, vol * Firm(g) * (1 - 0.6f * Num.Clamp01(wet / 0.75f)) * (m.In.Run ? 1.1f : 1)); if (m.Species == Species.Ferrox && wet < 0.4f) Play(stamp, at, m.R, vol * (m.In.Run ? 0.95f : 0.5f)); Play(ground[(int)g], at, m.R, vol); Heavy(g, at, m.R, vol); if (OnFoot && m.R > Afoot.From && !Around.Under) Around_(m, at, vol);
    }
    Ground GroundOf(Vector3 at)
    {
        if (GroundAt != null) return GroundAt(at.X, at.Z); if (world == null) return Ground.Grass; float wet = sky?.Wet ?? 0, land = world.Island.HeightAt(at.X, at.Z);
        if (world.Breaking is { Mounds.Changes: > 0 } b && b.Mounds.HeightAt(at.X, at.Z) > 0.25f || world.Town != null && at.Y > land + 2.5f) return Ground.Rubble;   // a heap, or a roof that gives way under it
        if (world.Town is { } t && t.Paved(at.X, at.Z) && !t.Meadow(at.X, at.Z)) return wet > 0.35f ? Ground.Wet : Ground.Street; return world.Island.Inland(at.X, at.Z) < 34 && land < 3 ? Ground.Sand : Ground.Grass;
    }

    static readonly bool bare = Main.Arg("nomixerguard") != null; int before0, gc, locks; double cost, worst, lockMs, lockSum, worstOwn; /* the lock: how long the mixer was waited for */ int pictures; long applied;
    public override void _Process(double delta) { long a = System.Diagnostics.Stopwatch.GetTimestamp(); Tick(delta); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(a - applied).TotalMilliseconds; applied = 0; if (now > 3) { cost += ms; pictures++; if (ms > 4 && Tally != null) GD.Print($"SOUND SLOW {ms:F1} ms ({lockMs:F1} waiting for the mixer) at {now:F1} s: {Started - before0} started, {held.Count} held, collections {GC.CollectionCount(0) - gc}"); worst = Math.Max(worst, ms); worstOwn = Math.Max(worstOwn, ms - lockMs); } before0 = Started; gc = GC.CollectionCount(0); }
    bool begins;
    /// <summary>The dark sheet of loading lies over the picture (true), or was just taken away (false): then everything is there within a third of a second. It used to come back like after a film, 14 dB a second: a match at R 40 or R 300, which loads long enough to be turned down all the way, began with four seconds and more of near silence (tools/port/sound/start.sh).</summary>
    public void Covered(bool on) { if (Silent && !on) { begins = true; if (Tally != null) GD.Print(FormattableString.Invariant($"SOUND BEGINS at {now:F2} s, {talk:F0} dB down")); } Silent = on; }
    void Tick(double delta)
    {
        /* The engine frees what a playing sound had for its bus and loudness two pictures after a change, and only hopes that the mixing thread has let go of it (AudioServer::_cleanup_lists, 4.8). On a busy PC the thread can be asleep for longer: a crash, seen twice in the online tests.
           The mixer holds this lock while it mixes, so once it was ours it holds nothing old any more. In every picture, whatever delta says: until 25 December only above 80 pictures a second, but delta is what the engine wishes (with --fixed-fps, and smoothed after a stutter), not how fast the pictures come,
           and five test runs died of it. tools/port/mixer.sh shows the crash without the game, and that this ends it. --nomixerguard: tests. */ lockMs = 0; if (!bare) { long l0 = System.Diagnostics.Stopwatch.GetTimestamp(); AudioServer.Lock(); AudioServer.Unlock(); lockMs = System.Diagnostics.Stopwatch.GetElapsedTime(l0).TotalMilliseconds; locks++; lockSum += lockMs; }
        float dt = (float)Math.Min(delta, 0.1); now += dt; fresh = 0; frame++; Watch(dt); Guard(dt); var cam = GetViewport().GetCamera3D(); if (Ear.HasValue) ear = Ear.Value; else if (cam != null) ear = cam.GlobalPosition; arm = Arm > 0 ? Arm : hero != null ? MathF.Max(5 * hero.R, ear.DistanceTo(V(hero))) : 5; talk = Mathf.MoveToward(talk, Silent ? 60 : Talk ? 11 : 0, dt * (Silent ? 60 : begins ? 200 : 14)); if (begins && talk <= 0) begins = false;
        for (int i = 0; i < later.Length; i++) if (later[i].On && later[i].When <= now && fresh < AtOnce) { later[i].On = false; Start(later[i]); }
        Things(dt); rayNear = rayNow; rayNow = false; rays = 0; Rubble.Step(dt, rayNear); if (world != null) { Place(); Leaves(dt); if (Hears) Listen(dt); } else Sting(dt); var A = Around;
        // the roar of what breaks: how much breaks is one thing, how far away it is another
        float lv = Rubble.Level, big = Hearing.Of(hero?.R ?? 1); if (lv > 0) { var p = new Vector3(Rubble.X, Rubble.Y, Rubble.Z); float db = -19.5f + Mathf.LinearToDb(lv), sp = Mathf.Lerp(1.25f, 0.7f, big); Hold("grind", 0, db, p, 1.6f, sp, "Near"); Hold("rubblelow", 0, db - 2, p, 1.6f, sp, "Near"); if (rayNear) Hold("molten", 0, db - 4, p, 1.6f, sp, "Near"); if (Rubble.Glass > 0.03f) Hold("shards", 0, db - 5 + Mathf.LinearToDb(MathF.Min(1, Rubble.Glass)), p, 1.6f, 1, "Near"); }
        Focusing(dt); Echoes(); Beds(dt); Speaks(dt); Mood.Cold = Blind; Mood.Step(dt, Blind ? 0 : A.Danger, !Blind && A.Boss, hero?.Alive ?? true); Score.Aside = talk + underNow + HuntQuiet(dt) + (8 + 5 * Mix.Din) * (Mix.Chat = speech?.Now ?? 0) + 5 * focus + 40 * MathF.Max(Leaving, Silence()) - Trim; Mix.Leave = MathF.Max(Leaving, Silence()); Mix.Trim = Trim; Score.Step(dt, Mood, hero?.R ?? 1, A.Stage, A.Survival); Mix.Talk = Talk; Mix.Size = Hearing.Of(hero?.R ?? 1); Mix.Step(dt, A.Under, A.Street, A.Space); Mutter(dt); if (Tally != null) { if (now > secs) { secs = float.MaxValue; QuitGuard.Now(GetTree()); } int n = 0; foreach (var q in Places.At) if (q.Taken && q.Until > now) n++; mostAtOnce = Math.Max(mostAtOnce, n); foreach (var (k, h) in held) if (h.Db > -60) heldEver.Add(k.Item1); Levels(); }
        if (sirens.Count > 0) { for (int i = 0; i < sirens.Count; i++) sirens[i] = (sirens[i].id, sirens[i].at - ear, sirens[i].amb); sirens.Sort(nearer); for (int i = 0; i < Math.Min(Places.ForSirens, sirens.Count); i++) Hold(sirens[i].amb ? "ambulance" : "siren", 1000 + sirens[i].id, -23, sirens[i].at + ear, 2, 1, "Town"); sirens.Clear(); }
        foreach (var (k, h) in held)
        {
            if (h.Seen < frame - 1) h.Want = -80; /* scenes above this node ask one picture earlier */ float tc = k.Item1 is "ray" or "grind" or "rubblelow" or "molten" or "shards" ? 0.09f : h.P != null ? 0.15f : 0.7f; float a = Mathf.DbToLinear(h.Db), z = Mathf.DbToLinear(h.Want); h.Db = Mathf.LinearToDb(MathF.Max(1e-4f, a + (z - a) * (1 - MathF.Exp(-dt / tc))));
            if (h.P != null) { h.P.VolumeDb = h.Db - Dip(k.Item1); h.P.PitchScale = h.Speed; } else { h.Flat.VolumeDb = h.Db - Dip(k.Item1); h.Flat.PitchScale = h.Speed; } if (h.Want <= -80 && h.Db < -75) gone.Add(k);
        }
        foreach (var k in gone) { ((Node)held[k].P ?? held[k].Flat).QueueFree(); held.Remove(k); } gone.Clear();
    }
    /// <summary>What the island and the sea alone tell about the place of the ear.</summary>
    void Place()
    {
        var A = Around; if (sky != null) hour = sky.Hour; A.Under = ear.Y < world.Sea.Height(ear.X, ear.Z, world.Time); A.Night = hour < 5.5f || hour > 20; float inland = world.Island.Inland(ear.X, ear.Z), up = ear.Y - MathF.Max(0, world.Island.HeightAt(ear.X, ear.Z));
        if (sky != null) A.Rain = sky.Now.Rain; A.High = Num.Smooth(0, 1, MathF.Log(MathF.Max(1, up / 6)) / MathF.Log(60)); A.Shore = (1 - Num.Smooth(30, 160, inland)) * (1 - 0.6f * A.High);
    }
    void Beds(float dt)
    {
        if (Silent || Bare) return; var A = Around; float gust = 0.72f + 0.28f * MathF.Sin(now * 0.37f + 2 * MathF.Sin(now * 0.11f)); float L(float full, float w) => w < 0.02f ? -80 : full + Mathf.LinearToDb(w); float dry = A.Under || A.Space ? 0 : 1;   /* no air, no surf, no birds */
        Hold("traffic", 0, L(-38, dry * A.Town * (1 - A.High) * (A.Night ? 0.5f : 1))); Hold("city", 0, L(-39, dry * A.Town * (0.4f + 0.6f * A.High))); Hold("surf", 0, L(-41 + 7 * A.Gale, dry * A.Shore)); /* what is all around; the beach itself: */ Surroundings(dry, L); Belly(); Hold("wind", 0, L(-36, dry * (A.Space ? 0 : MathF.Min(1.5f, 0.12f + 0.88f * A.High + A.Gale)) * gust)); Hold("rain", 0, L(-30, dry * A.Rain)); Hold("deep", 0, A.Under ? -36 : -80); Hold("space", 0, A.Space ? -36 : -80);
        /* no gulls: their cries, faint under the surf, were the high noise going up and down that the owner heard from the first moment on the beach (feedback 37, 2) */ Hold("crickets", 0, L(-46, dry * (A.Night ? 1 : 0) * (1 - A.Shore) * (1 - A.High) * (1 - 0.8f * A.Town)));
        if (A.Under != wasUnder && now > 1) { wasUnder = A.Under; Play((hero?.R ?? 1) > 6 ? bigsplash : splash, ear, hero?.R ?? 1, 0.5f); }
    }
    /// <summary>Rivals are heard before they are seen: between fights they growl from where they stand.</summary>
    void Mutter(float dt)
    {
        mutter -= dt; if (mutter > 0 || world == null || Bare) return; mutter = (3.5f + 4.5f * GD.Randf()) * (Abyss != null || Reactor != null ? 2.2f : 1); /* one alone is not to grumble all the time */ Monster best = null; float bg = 0.1f;
        foreach (var m in world.Monsters) { if (!m.Alive || m == hero || m.Air) continue; float g = HeardAt(V(m), 2.2f, m.R).Gain; if (g > bg) { bg = g; best = m; } } if (best != null) Play(muttering[(int)best.Species], V(best), best.R); else if (hero != null && hero.Alive && GD.Randf() < 0.35f) Play(muttering[(int)hero.Species], V(hero), hero.R, 0.7f);
    }
}
