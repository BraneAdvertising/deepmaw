using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Eating as each of the four does it, the ways a beaten one ends, jaws that hold each other; and the life round the town: church, harbour, farms, gardens, dogs and pigeons. The recordings: free.py life.</summary>
public partial class SoundView
{
    Cue scoop, burst, heave, lamp, bell, crane, sheep, rooster, dog, pigeons, taser, rifle, fence; readonly Cue[] eat = new Cue[4];
    void Alive(SoundBank b)
    {
        string[] who = { "deepmaw", "ferrox", "gormaul", "skritch" }; for (int i = 0; i < 4; i++) eat[i] = b.Cue("eat." + who[i], pri: 3.5f, carry: 1.2f, gap: 0.8f, mood: 0.03f, levelsOf: "eat");
        scoop = b.Cue("scoop", pri: 3, carry: 1.3f, gap: 0.3f); burst = b.Cue("burst", pri: 6, carry: 2, gap: 0.5f, mood: 0.2f); heave = b.Cue("heave", pri: 5, carry: 1.6f, gap: 0.5f); lamp = b.Cue("lamp", pri: 3, carry: 1.2f, gap: 0.12f); burst.Heavy = heave.Heavy = 0.5f; foreach (var c in eat) c.Heavy = 0.4f;
        bell = b.Cue("bell", pri: 3.5f, carry: 5, gap: 0.4f); crane = b.Cue("crane", Kin.Town, 1.5f, 2.2f, 4); sheep = b.Cue("sheep", Kin.Town, 1, 1.4f, 1); rooster = b.Cue("rooster", Kin.Town, 1.2f, 2.4f, 3); dog = b.Cue("dog", Kin.Town, 1.2f, 2, 1); pigeons = b.Cue("pigeons", pri: 2, carry: 1.2f, gap: 0.6f);
        taser = b.Cue("taser", pri: 4, carry: 1.2f, gap: 0.12f, mood: 0.04f); rifle = b.Cue("rifle", pri: 3.5f, carry: 1.8f, gap: 0.045f, mood: 0.02f); fence = b.Cue("fence", pri: 3, carry: 1.4f, gap: 0.12f);
    }

    // ------------------------------------------------------------------ jaws
    readonly float[] torn = new float[64], hurtAt = new float[64], share = new float[64];
    /// <summary>Every picture: who has somebody in its jaws or in its hands, and what it does to it.</summary>
    void Grips(Monster m, Fighter f)
    {
        int i = m.Id & 63; float big = Hearing.Of(m.R), lv = Mathf.Lerp(-28, -20, Num.Clamp01(big / 0.65f)), sp = Mathf.Lerp(1.4f, 0.55f, big);
        if (f.Lock > m.Id && Who(f.Lock) is { } o) { Hold("struggle", m.Id, lv, 0.5f * (V(m) + V(o)), 1.4f, sp * (0.95f + 0.15f * MathF.Sin(5 * now)), "Near", MathF.Max(m.R, o.R)); return; }
        if (f.Attack != Attack.Seize || f.Phase != Phase.Hold) { share[i] = 0; return; } float u = Num.Clamp01(f.T / MathF.Max(0.1f, f.Hold)), was = share[i]; share[i] = u; Swallowing(m, f, was, u); var at = Who(f.Victim) is { } v ? V(v) : V(m);
        switch (f.Finish)
        {
            case Finish.Smash: foreach (float hit in Brawl.Smashes) if (was < hit - 0.25f && u >= hit - 0.25f) Play(heave, V(m), m.R); if (u > 0.72f) Hold("gnaw", m.Id, lv, V(m), 1.2f, 0.7f * sp, "Near", m.R); break;
            case Finish.Gnaw: if (u > 0.15f) Hold("gnaw", m.Id, lv + 2, at, 1.3f, 1.15f * sp, "Near", m.R); break;
            case Finish.Harvest: if (u is > 0.3f and < Brawl.Bursts) Hold("harvest", m.Id, lv - 2 + 4 * u, at, 1.6f, Mathf.Lerp(1.1f, 0.6f, big) * (0.7f + 0.7f * u), "Near", m.R); break;
            default: if (u < 0.75f) Hold("struggle", m.Id, lv - 3, at, 1.3f, sp, "Near", m.R); break;
        }
    }
    /// <summary>The rules tell 24 times a second that somebody is hurt while its strength is burnt out of it, and seven times that it is torn while it is gnawed at: a cry each time would be a siren.</summary>
    bool Again(float[] at, Monster m, float within) { int i = (m?.Id ?? 0) & 63; bool yes = now - at[i] < within; at[i] = now; return yes; }

    // ------------------------------------------------------------------ the life round the town
    /// <summary>The pigeons of the picture tell when a flock goes up.</summary>
    public AnimalsView Birds { set { if (birds == value) return; if (birds != null) birds.Flew -= FlockUp; birds = value; if (birds != null) birds.Flew += FlockUp; } }
    AnimalsView birds; void FlockUp(Vector3 at) => Play(pigeons, at, 0.3f, Small);
    /// <summary>Hens, sheep, dogs and birds are lost on a giant: it hears its own feet.</summary>
    float Small => 1 - Num.Smooth(2.5f, 14, hero?.R ?? 1);
    readonly List<int> churches = new(), barns = new(), cranes = new(); bool looked; float round, dockG, henG, green, craneAt = 6, barnAt = 5, dogAt = 8, tollAt; int tolls, hourWas = -1, nearBarn = -1, nearCrane = -1; bool stormy; float rungAt = 4;
    Vector3 Top(int i, float up) { var b = world.Town.Buildings[i]; return new(b.X, b.Y + up * b.H, b.Z); }
    bool Stands(int i) => i >= 0 && !(world.Town.Buildings[i].Down > 0);
    int Next(List<int> of, float far) { int best = -1; far *= far; foreach (int i in of) { if (!Stands(i)) continue; var b = world.Town.Buildings[i]; float dx = b.X - ear.X, dz = b.Z - ear.Z, d = dx * dx + dz * dz; if (d < far) { far = d; best = i; } } return best; }
    /// <summary>Every picture; the search for what is near once in 0.7 s.</summary>
    void Country(float dt)
    {
        if (world.Town is not { } town || (hero?.R ?? 1) > 250 /* the island is a stone to it */ || world.Isles is { Home: >= 0 } sea && !world.Food.Alive[sea.Home] /* or eaten */) { dockG = henG = green = 0; return; }
        if (!looked) { looked = true; for (int i = 0; i < town.Buildings.Count; i++) { int s = town.Buildings[i].Shape; if (s < Kind.First) continue; string n = Kind.Of(s).Name; if (n == "church") churches.Add(i); else if (n == "barn") barns.Add(i); else if (n == "crane") cranes.Add(i); } }
        var A = Around; float alarm = world.Crowd?.Alarm ?? 0, small = Small; bool day = !A.Night, calm = alarm <= 0;
        if ((round -= dt) <= 0)
        {
            round = 0.7f; nearBarn = small > 0 ? Next(barns, 20 * arm) : -1; nearCrane = Next(cranes, 20 * arm); int g = 0; if (small > 0) foreach (var y in town.Edge.Yards) if (MathF.Abs(y.X - ear.X) + MathF.Abs(y.Z - ear.Z) < 90) g++;
            float land = town.Farm.At(ear.X, ear.Z) != Farm.Kind.None ? 0.6f : 0, park = town.At(Town.ColAt(ear.X), Town.RowAt(ear.Z)) == 2 ? 0.8f : 0; green = MathF.Max(MathF.Max(land, park), Num.Smooth(0, 4, g));
        }
        if (nearCrane >= 0) { var at = Top(nearCrane, 0) with { Y = 1 }; /* the recording "dock" has a made-up bell of a buoy in it, one pure tone again and again: ropes and masts instead */ if (HeardAt(at, 2.6f, 4).Gain > 0.06f) Hold("sails", 1, -37 + 4 * A.Gale, at, 2.6f, 1, "Town", 4); if (now > craneAt && calm) { craneAt = now + 9 + 14 * GD.Randf(); Play(crane, Top(nearCrane, 0.6f), 4); } }
        float birdsong = green * small * (A.Under || A.Night || A.Rain > 0.3f || !calm ? 0 : 1) * (1 - A.High) * (hour < 9 ? 1 : 0.6f); garden = Num.Lerp(garden, birdsong, 1 - MathF.Exp(-dt / 1.5f)); if (garden > 0.03f) Hold("garden", 0, -38 + Mathf.LinearToDb(garden));
        if (nearBarn >= 0 && !A.Under)
        {
            var at = Top(nearBarn, 0.3f); if (day && HeardAt(at, 1.6f, 1).Gain * small > 0.06f) Hold("hens", 0, -35 + Mathf.LinearToDb(small), at, 1.6f, 1, "Town", 1);
            if (now > barnAt) { bool dawn = hour is > 4.5f and < 8.5f; barnAt = now + (dawn ? 7 : 16) + 14 * GD.Randf(); Play(dawn || day && GD.Randf() < 0.3f ? rooster : sheep, at, 1, small * (0.7f + 0.3f * GD.Randf())); }
        }
        if (now > dogAt)   // a dog behind one of the houses near by; in an alarm all of them
        {
            dogAt = now + (calm ? 14 : 3) + (calm ? 20 : 5) * GD.Randf(); var lots = town.Edge.Lots; if (small > 0.05f && !A.Under) for (int k = 0; k < 24 && lots.Count > 0; k++) { var l = lots[(int)(GD.Randi() % (uint)lots.Count)]; if (MathF.Abs(l.X - ear.X) + MathF.Abs(l.Z - ear.Z) > 170) continue; Play(dog, new(l.X, world.Island.HeightAt(l.X, l.Z) + 0.6f, l.Z), 0.5f, small * (0.6f + 0.4f * GD.Randf())); break; }
        }
        // the hours, as many strokes as it is; and quick, when many people near by are afraid (not again for two minutes)
        int h = (int)hour; if (hourWas >= 0 && h != hourWas && now > 4 && tolls == 0 && crowdNow < 0.3f) { tolls = h % 12 == 0 ? 12 : h % 12; tollAt = now; stormy = false; } hourWas = h; if (crowdNow > 0.5f && now > rungAt) { rungAt = now + 120; tolls = 8; tollAt = now + 2.5f; stormy = true; }
        if (tolls > 0 && now >= tollAt) { tolls--; tollAt = now + (stormy ? 1.15f : 2.1f); int c = Next(churches, 1e5f); if (c < 0) tolls = 0; else Play(bell, Top(c, 0.7f), 6, stormy ? 1 : 0.7f); }
    }
    float garden;
    /// <summary>A tower with a bell in it comes down: the bell is heard once more.</summary>
    void Toll(int house, Vector3 at) { if (churches.Contains(house)) Play(bell, at, 6, 1); }
}
