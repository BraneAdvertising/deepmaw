using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Off the Earth (chapters 11 to 13, and Free Play that goes so far): the air gets thin and roars past, then there is none, and only what goes through the hero's own bones is heard, its breath, and now and then a radio. What is swallowed sounds by what it is. The recordings: free.py space.</summary>
public partial class SoundView
{
    Cue pushoff, radio, orbRock, orbPlanet, orbGas, orbStar, orbCloud, orbGalaxy, orbHole; float thin, radioAt = 12, quietTill = -1, leftAt = -99; bool wasOut;
    void Heights(SoundBank b)
    {
        Cue Orb(string n, float pri, float gap) { var c = b.Cue(n, Core.Sound.Kin.Always, pri, gap: gap); c.Tires = true; return c; }
        pushoff = b.Cue("pushoff", Core.Sound.Kin.Always, 9, gap: 20); radio = b.Cue("radio", Core.Sound.Kin.Always, 1, gap: 6); orbRock = Orb("orb.rock", 4, 0.35f); orbPlanet = Orb("orb.planet", 7, 1); orbGas = Orb("orb.gas", 7, 1); orbStar = Orb("orb.star", 7, 1.2f); orbCloud = Orb("orb.cloud", 6, 1.5f); orbGalaxy = Orb("orb.galaxy", 7, 1.5f); orbHole = Orb("orb.hole", 7, 1.5f);
    }
    /// <summary>No sound at all for so long.</summary>
    void Hush(float seconds) => quietTill = MathF.Max(quietTill, now + seconds);
    /// <summary>0 on the ground, 1 where no air carries a sound.</summary>
    void Leaves(float dt)
    {
        var skies = world?.Isles?.Skies; float want = world?.Isles == null ? 0 : skies is { Out: true } ? 1 : 0.5f * Num.Smooth(0.12f, 1, (hero?.R ?? 1) / Skies.Leaves);   /* whoever still stands on the Earth hears by the ground: duller the higher the ears */ thin = Num.Lerp(thin, want, 1 - MathF.Exp(-dt / (now < 4 ? 0.1f : 2.5f))); Mix.Thin = thin; Around.Space = thin > 0.6f;
        if (skies is { Out: true } != wasOut) { wasOut = !wasOut; if (wasOut && now > 6) { Say(pushoff); leftAt = now; } } if (Silent || thin < 0.02f) return;
        float up = (now - leftAt) / 9, roar = up is > 0 and < 1 ? MathF.Sin(MathF.PI * MathF.Pow(up, 0.6f)) : 0; if (roar > 0.05f) Hold("thinair", 0, -22 + Mathf.LinearToDb(roar), null, 1, 0.7f + 0.9f * up, "Own");   /* the last air roars past and is gone */ if (thin > 0.5f && world.Match?.Finale == null) Hold("within", 0, -34 + Mathf.LinearToDb(thin), null, 1, 1, "Own");
        if (thin > 0.8f && now > radioAt && world.Match?.Finale == null) { radioAt = now + 22 + 26 * GD.Randf(); if (!Talk) Say(radio); }
        if (Talk && radioAt < now + 4) radioAt = now + 4;   /* never into a sentence */
    }
    /// <summary>In space one hears oneself, and hardly anything else: by touch, dull.</summary>
    void Vacuum(ref Later l, bool own) { if (thin < 0.02f || l.Kin == Core.Sound.Kin.Always) return; if (own) { if (thin > 0.5f) l.Bus = "Own"; } else { l.Db -= 17 * thin; if (thin > 0.4f) l.Bus = "Far"; } }
    /// <summary>One of the bodies of space, or the Earth, is swallowed.</summary>
    bool Orbs(int food, Vector3 at, float size, float r, bool own)
    {
        if (world.Isles?.Skies is not { } s) return false; int n = s.Of(food); if (n < 0) return false; if (!own) return true; var o = s.Orbs[n]; float v = Math.Clamp(size / (0.5f * r), 0.25f, 1);
        switch (o.Kind)
        {
            case OrbKind.Rock or OrbKind.Ice or OrbKind.Comet: Say(orbRock, v); break;
            case OrbKind.Sun: Say(orbStar, 1.15f); Hush(0); sunset = now + 4.4f; break;
            case OrbKind.Star or OrbKind.Giant: Say(orbStar, v); break; case OrbKind.Cluster or OrbKind.Nebula or OrbKind.Remnant: Say(orbCloud, v); break; case OrbKind.Hole: Say(orbHole, v); break; case OrbKind.Galaxy: Say(orbGalaxy, v); break;
            case OrbKind.Planet when o.Form is >= 3 and <= 6: Say(orbGas, v); break; default: Say(orbPlanet, v); break;
        }
        if (v > 0.8f) Play(swallow, at, r, 0.5f); return true;
    }
    float sunset = -1;
    /// <summary>The dark after the Sun, the breath before the burst: 1 = nothing is heard.</summary>
    float Silence()
    {
        if (sunset > 0 && now > sunset) { sunset = -1; Hush(2.4f); } if (world?.Match?.Finale is { } f && f.T > Finale.Star - 0.7f && f.T < Finale.Star) Hush(0.1f); return now < quietTill ? 1 : 0;
    }
}
