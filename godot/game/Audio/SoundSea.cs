using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Story;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The open sea: what hunts there and how it sounds, boats, the machine of chapters 7 and 8; and the doors people run through. The recordings: free.py deep.</summary>
public partial class SoundView
{
    Cue bull, spout, squid, gape, slap, whalesong, hull, ferry, lockon, dive, doorSlam, doorOpen, doorBurst;
    /// <summary>Set by the scene of the story.</summary>
    public Abyss Abyss; public Reactor Reactor;
    void Sea(SoundBank b)
    {
        bull = b.Cue("bull.call", pri: 6, carry: 2.6f, gap: 3, mood: 0.1f); spout = b.Cue("spout", pri: 4, carry: 2, gap: 1); squid = b.Cue("squid.rasp", pri: 6, carry: 2.2f, gap: 2, mood: 0.1f); gape = b.Cue("gape.call", pri: 6, carry: 2.6f, gap: 3, mood: 0.12f); slap = b.Cue("slap", pri: 6, carry: 2.2f, gap: 0.3f, mood: 0.2f); slap.Heavy = 0.5f;
        whalesong = b.Cue("whalesong", Core.Sound.Kin.Town, 1, 5, 6); hull = b.Cue("hull", pri: 5, carry: 2, gap: 0.3f); ferry = b.Cue("horn.ferry", Core.Sound.Kin.Town, 2, 3, 4); lockon = b.Cue("lockon", pri: 7, carry: 5.5f, gap: 4, mood: 0.2f); dive = b.Cue("dive", pri: 3, gap: 1.5f);
        doorSlam = b.Cue("door.slam", Core.Sound.Kin.Town, 1.3f, 1.2f, 0.18f); doorOpen = b.Cue("door.open", Core.Sound.Kin.Town, 0.6f, 0.8f, 2.5f); doorBurst = b.Cue("door.burst", Core.Sound.Kin.Town, 2, 1.4f, 0.35f);
    }

    // ------------------------------------------------------------------ what hunts swimmers
    Hunter Beast(int i) => (Sharks ?? world.Match?.Hunters) is { } h && (uint)i < (uint)h.All.Length ? h.All[i] : null;
    /// <summary>The picture tells when a big one breaks through the surface or breathes (Sea/SeaLifeView.Stir): sound and water at one moment.</summary>
    public SeaLifeView Swimmers { set { if (swimmers == value) return; if (swimmers != null) swimmers.Stirred -= Surfaced; swimmers = value; if (swimmers != null) swimmers.Stirred += Surfaced; } } SeaLifeView swimmers;
    void Surfaced(Vector3 at, float length, bool breath) { if (breath) Play(spout, at, 0.17f * length); else Play(length > 14 ? bigsplash : splash, at, 0.17f * length, 0.7f); }
    /// <summary>Giant whales that fall back into the sea, mountains that break out (Scale/StirView.cs).</summary>
    public StirView Giants { set { if (giants == value) return; if (giants != null && IsInstanceValid(giants)) giants.Struck -= Struck; giants = value; if (giants != null) giants.Struck += Struck; } } StirView giants;
    void Struck(Vector3 at, float size, bool fire) { if (fire) { Play(quake, at, 0.6f * size, 1.1f); Play(bigsplash, at with { Y = 0 }, 0.4f * size, 0.5f); } else Play(bigsplash, at, size, 0.8f); }
    /// <summary>One of the hunters did something: seen first, about to come, has struck, is beaten.</summary>
    void Hunter(in SimEvent e, Vector3 at)
    {
        float r = 0.17f * e.Size; var kind = Beast(e.Actor)?.Kind ?? Core.Combat.Beast.GreatWhite; var voice = kind switch { Core.Combat.Beast.OldBull => bull, Core.Combat.Beast.ColossalSquid => squid, Core.Combat.Beast.Nightgape => gape, _ => null }; bool arms = kind == Core.Combat.Beast.ColossalSquid;
        switch (e.Kind)
        {
            case EventKind.Fin: if (voice != null && !arms) { Play(voice, at with { Y = -0.5f * r }, r, 0.7f); if (e.Target == hero?.Id) huntAt = now; } else if (e.Target != hero?.Id) /* the hero hears of its own hunt in OpenSea, once */ Play(groan, at with { Y = -2.4f * r }, r, 0.7f); break;   // something heavy turns in the water
            case EventKind.Lunge: if (voice != null) Play(voice, at, r, 1.1f); else Play(muttering[0], at, 1.2f * r, 1.1f); Play(bigsplash, at with { Y = 0 }, 1.2f * r, 0.8f); break;
            case EventKind.Maul: if (arms) { Play(slap, at, r); Grips(e.Target); } else { Play(chomp, at, 1.2f * r); if (kind == Core.Combat.Beast.OldBull) Play(slap, at with { Y = 0 }, r, 0.9f); } Play(tear, at, 1.2f * r); Hurt(Who(e.Target)); break;
            case EventKind.Beaten: Play(hit, at, 1.2f * r); if (voice != null) Play(voice, at, r, 0.9f); else Play(hurt[0], at, 1.2f * r, 0.8f); Play(slap, at with { Y = 0 }, r, 0.7f); break;
        }
    }
    readonly Core.Play.Below beneath = new(); int hunts; float huntAt = -99, huntDue = 1e9f; /* the low sound when something comes for the hero out of the water */
    float songAt = 9; bool wasDeep;
    void OpenSea()
    {
        if (hero != null) { beneath.Look(world, hero, Sharks ?? world.Match?.Hunters, 0); if (beneath.Hunts > hunts) huntDue = now + 0.1f; hunts = beneath.Hunts; if (now >= huntDue) { huntDue = 1e9f; if (now - huntAt > 8) { huntAt = now; Play(groan, V(hero) with { Y = -1.5f * hero.R }, 1.6f * hero.R, 0.8f); } } }
        if ((Sharks ?? world.Match?.Hunters) is { } pack) for (int i = 0; i < pack.All.Length; i++) { var h = pack.All[i]; if (h.Live && h.Mood == Chase.Rush) Hold("swim", 500 + i, -21, new Vector3(h.X, MathF.Min(0, h.Y), h.Z), 2, Mathf.Lerp(1.1f, 0.5f, Core.Sound.Hearing.Of(0.17f * h.Length)), "Near", 0.17f * h.Length); }   // the water before its head
        if (hero is { Alive: true } m) { bool deep = m.Hidden; if (deep && !wasDeep && now > 2) Play(dive, V(m), m.R); wasDeep = deep; }
        if (now > songAt) { songAt = now + 14 + 22 * GD.Randf(); if (Around.Under && world.Island.HeightAt(ear.X, ear.Z) < -18) { float a = GD.Randf() * MathF.Tau; Play(whalesong, ear + 3 * arm * new Vector3(MathF.Cos(a), -0.2f, MathF.Sin(a)), 1, 0.9f); } }
    }

    // ------------------------------------------------------------------ boats, and the machine
    float boatRound, hornAt = 7, lockAt = -99; int boat = -1; Hunting huntWas;
    void Boats(float dt)
    {
        if (Abyss is { } a)
        {
            var P = a.Proto; var at = V(P); if ((boatRound -= dt) <= 0) { boatRound = 0.5f; boat = -1; float best = 1e9f; foreach (int f in a.Boats) { if (!world.Food.Alive[f]) continue; float dx = world.Food.X[f] - ear.X, dz = world.Food.Z[f] - ear.Z, d = dx * dx + dz * dz; if (d < best) { best = d; boat = f; } } }
            if (boat >= 0 && world.Food.Alive[boat]) { var q = new Vector3(world.Food.X[boat], 1, world.Food.Z[boat]); float big = world.Food.Size[boat]; if (HeardAt(q, 1.6f, big).Gain > 0.05f) { Hold("boat", boat, -31, q, 1.6f, Mathf.Clamp(1.5f - 0.07f * big, 0.75f, 1.3f), "Near", big); if (now > hornAt && HeardAt(q, 2, big).Far < 5) { hornAt = now + 16 + 14 * GD.Randf(); Play(ferry, q, big, 0.8f); } } }
            if (P.Alive) { Hold(a.Stunned ? "shorted" : "machine", P.Id, a.Stunned ? -22 : a.Mood == Hunting.Chase ? -24 : -28, at, 2.2f, a.Mood == Hunting.Chase ? 1.12f : 0.92f, "Near", P.R); }
            if (a.Mood == Hunting.Chase && huntWas != Hunting.Chase && now > lockAt) { lockAt = now + 9; Play(lockon, at, P.R); } huntWas = a.Mood;
            if (hero is { Hidden: true, Alive: true } h && a.Mood != Hunting.Patrol) { float near = 1 - Num.Smooth(2 * P.R, 7 * P.R, a.Distance); if (near > 0.1f) Hold("heart", 0, -30 + 6 * near, null, 1, 1 + 0.45f * near, "Own"); }   // under water, and it looks for you
        }
        if (Reactor is { Dead: false } R && R.Rise > 0) { var at = V(R.Boss); Hold(R.Phase > 1 || R.Lying ? "shorted" : "machine", R.Boss.Id, R.Melting ? -17 : R.Phase > 1 ? -25 : -28, at, 2.2f, R.Melting ? 1.7f : R.Lying ? 0.8f : 1, "Near", R.Boss.R); if (R.Melting || R.Phase >= 3 && R.Lying) Hold("klaxon", 1, R.Melting ? -21 : -27, at, 3, R.Melting ? 1.25f : 1, "Town", R.Boss.R); }
    }
    /// <summary>A boat between somebody's jaws.</summary>
    bool Boat(int kind, Vector3 at, float size, float r) { if (kind != (int)FoodKind.Boat && !(Shore.Is(kind) && Shore.Of(kind).Habit == Habit.Sail)) return false; float big = MathF.Max(size, 0.6f * r); Play(hull, at, big, 1); Play(big > 5 ? bigsplash : splash, at, big, 0.7f); return true; }

    // ------------------------------------------------------------------ doors
    byte[] through;
    /// <summary>A walker near the ear, looked at every 0.6 s: did it go in or out since? Whose house is torn open runs out in panic.</summary>
    void Door(Crowd c, int i)
    {
        if (c.Inside.Length != c.People) return; if (through == null || through.Length != c.People) { through = (byte[])c.Inside.Clone(); return; } byte was = through[i], is_ = c.Inside[i]; if (was == is_) return; through[i] = is_; int k = c.GoesTo[i]; if (k < 0 || k >= c.Doors.Count) return; var d = c.Doors[k]; var at = new Vector3(d.X, d.Y + 1, d.Z); float r = hero?.R ?? 0.3f, v = 1 - Num.Smooth(6, 25, r); if (v <= 0) return;   /* a giant does not hear doors */
        bool fear = c.Fear[i] > 0.3f; if (!fear && (r > 5 || at.DistanceTo(ear) > 2 * arm)) return;   /* an ordinary door is heard by somebody small who stands beside it */
        if (is_ == 2) Play(fear ? doorSlam : doorOpen, at, r, v); else if (was == 2) { if (c.Fear[i] > 0.5f) { Play(doorBurst, at, r, v); if (now > scare - 0.2f) { scare = now + 0.4f; Scream(at, 0.9f); } } else Play(doorOpen, at, r); }
    }
}
