using System;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The recordings the owner chose for the web version, at the moments where it plays them (js/sndbank.js, js/svcine.js, js/cine.js) and the port had nothing: the crack before the ray, the breath before the atomic blast, the machine's hum, SPOTTED and LOST YOU, heart and panting of a person, titles and cuts of the story, goals. The pack: tools/port/sound/owner.py.</summary>
public partial class SoundView
{
    Cue laser, wind, beam, load, readied, grabGrowl, person, hornSmall, title, slice, goal, open, alarm, sizzle; float hoot = 9, cool = -1; int atomic = -1; bool wasOpen = true;
    void Owner(SoundBank b)
    {
        laser = b.Cue("laser", pri: 7, carry: 2.2f, gap: 0.5f, db: 8); wind = b.Cue("nuke.wind", pri: 7, carry: 2.5f, gap: 1, db: 1); beam = b.Cue("nuke.beam", pri: 8, carry: 4, gap: 1, db: 7); load = b.Cue("bot.charge", pri: 7, carry: 2.5f, gap: 1, db: -1); readied = b.Cue("bot.ready", Kin.Always, 5, gap: 2, db: 1); grabGrowl = b.Cue("grab.growl", pri: 5, carry: 1.4f, gap: 14, levelsOf: "grab"); person = b.Cue("step.person", pri: 2, gap: 0.1f, db: -4); hornSmall = b.Cue("horn.small", Kin.Town, 2, 2.2f, 8, db: -2);
        alarm = b.Cue("carAlarm", Kin.Town, 2, 1.5f, 9); sizzle = b.Cue("sizzle", pri: 4, carry: 1.5f, gap: 0.9f);
        title = b.Cue("cine.impact", Kin.Always, 8, gap: 0.4f, db: 3); slice = b.Cue("cine.whoosh", Kin.Always, 5, gap: 1.2f, db: -3); goal = b.Cue("levelup", Kin.Always, 6, gap: 1, db: -3); open = b.Cue("pvp", Kin.Always, 6, gap: 9);
    }
    /// <summary>A title of the story comes up; the picture cuts to another camera; a goal is reached.</summary>
    public void Title() { if (hit != null) Say(title); }
    public void Slice() { if (hit != null) Say(slice); }
    public void Goal() { if (hit != null) Say(goal); }

    void Owned(float dt)
    {
        Sting(dt); if (hero is not { Alive: true } h) return; if (h.Species == Species.Ferrox && !Around.Space) Hold("hum", h.Id, -37, V(h), 1.2f, 1, "Near", h.R);
        int level = h.Powers.Level(Power.Atomic); if (atomic == 0 && level > 0) Breath(); atomic = level; float c = h.Powers.Cooldown(Power.Atomic); if (cool > 0 && c <= 0 && h.Species == Species.Ferrox) Say(readied); cool = c;
        if (world.Match is { } m) { if (m.Open && !wasOpen) { int n = 0; foreach (var q in world.Monsters) if (q.Alive) n++; if (n > 1) { Say(open); Say(showdown); } } wasOpen = m.Open; }
        if (Police is { } p && p.Level > 0) Chased(p.Eyes, new Vector3(p.Lx, 0, p.Lz).DistanceTo(ear), 20, 6); else if (chased && Police is { Clear: true }) Lost();
        if (Camp is { } k) Chased(k.Eyes, new Vector3(k.Lx, 0, k.Lz).DistanceTo(ear), 20, 6);
    }

    // ------------------------------------------------------------------ seen, and lost again
    AudioStreamPlayer sting; float stingFor, stingDb, stingOut, stung = -99, unseen, under; bool chased; string lastSting;
    void Sound1(string name, float level, float out_, int turn = 0) { if (Silent || Bank.One(name, turn) is not { } t) return; if (sting == null) AddChild(sting = new AudioStreamPlayer { Bus = "Air" }); sting.Stop(); sting.Stream = t.Stream; stingDb = level - t.M; sting.VolumeDb = stingDb; stingFor = t.Seconds; stingOut = 0; under = out_; sting.Play(); if (mask) Masked(name, level, -1); lastSting = name; Focus(name, level); Heard(name, level); if (Tally != null) { Tally.TryGetValue(name, out int n); Tally[name] = n + 1; } }
    /// <summary>The first atomic breath: its own short track; the score makes way.</summary>
    void Breath() => Sound1("breath", -20, 30);
    /// <summary>Called again and again: does something that hunts the listener see it now, and how far away is it? gap: seconds between two SPOTTED; after: seconds unseen until it counts as lost.</summary>
    public void Chased(bool seen, float away, float gap = 9, float after = 0.8f)
    {
        if (hit == null) return; if (seen) { unseen = 0; if (!chased && now - stung > gap) { chased = true; stung = now; Sound1(away < 15 ? "spot.near" : away < 40 ? "spot.mid" : "spot.far", -19, 7); } return; }
        if (chased && (unseen += (float)Math.Min(0.1, GetProcessDeltaTime())) > after) Lost();
    }
    void Lost() { chased = false; unseen = 0; if (now - stung > 1.5f) Sound1("spot.lost", -19.5f, 4); }
    /// <summary>The person of a survival round, every picture: how near a hunter is that could eat it, whether one is after it; out of breath, running, badly hurt.</summary>
    public void Lives(bool alive, bool hunted, float away, bool winded, bool running)
    {
        if (hit == null) return; if (!alive) { if (sting is { Playing: true } && lastSting != "breath") stingOut = MathF.Max(stingOut, 0.01f); return; } float near = hunted ? Math.Clamp(1 - away / 60, 0.45f, 1) : away < 45 ? 0.5f * (1 - away / 45) : 0;
        if (near > 0.02f && !Blind) Hold("heart", 1, -29 + Mathf.LinearToDb(near), null, 1, 0.82f + 0.5f * near, "Air"); if (winded) Hold("pant.out", 0, -31); else if (running && hunted) Hold("pant.run", 0, -34);
    }
    /// <summary>How many dB the score steps back under a sting.</summary>
    float Under => sting is { Playing: true } && under > 0 && stingOut == 0 ? 14 : 0; float underNow;
    void Sting(float dt)
    {
        under -= dt; underNow = Mathf.MoveToward(underNow, Under, dt * (Under > underNow ? 60 : 9)); if (sting is not { Playing: true }) return; stingFor -= dt; if (ending >= 0 || Silent) stingOut = MathF.Max(stingOut, 0.01f); if (stingOut > 0) stingOut += dt;
        sting.VolumeDb = stingDb - (stingOut > 0 ? 60 * stingOut : 0) - Mathf.Max(0, talk * 0.5f); if (stingOut > 1) sting.Stop();
    }
}
