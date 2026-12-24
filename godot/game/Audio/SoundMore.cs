using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Machines between teeth, the squid that holds on, the slow end of a fight, guests and boats of the beach, headlines of chapters 9 and 10, islands that go under. The recordings: free.py more.</summary>
public partial class SoundView
{
    Cue chewHeli, chewTank, isle, drawn, lastblow, press, wire;
    void More(SoundBank b)
    {
        chewHeli = b.Cue("chew.heli", pri: 6, carry: 1.8f, gap: 0.6f, mood: 0.1f); chewTank = b.Cue("chew.tank", pri: 6, carry: 1.8f, gap: 0.6f, mood: 0.1f); isle = b.Cue("isle", pri: 7, carry: 3, gap: 1.2f, mood: 0.1f); isle.Tires = true;
        drawn = b.Cue("drawn", Core.Sound.Kin.Always, 6, gap: 1.5f); lastblow = b.Cue("lastblow", pri: 9, carry: 3, gap: 1, mood: 0.4f); press = b.Cue("press", Core.Sound.Kin.Always, 2, gap: 5); wire = b.Cue("wire", Core.Sound.Kin.Always, 2, gap: 5);
    }

    /// <summary>A helicopter has no number among the food: it goes by its own (Army.EatenFlyer). True: this wreck was no crash but a mouthful.</summary>
    bool Swallows(in SimEvent e) { if (Who(e.Target) is not { } m || m.Ate.Food != Army.EatenFlyer(e.Actor) || world.Time - m.Ate.Time > 0.5f) return false; Play(chewHeli, new Vector3(e.X, e.Y, e.Z), m.R); Play(eat[(int)m.Species], V(m), m.R, 0.7f); return true; }
    /// <summary>What is chewed in a way of its own: tanks, whole islands.</summary>
    bool Chews(int kind, Vector3 at, float size, float r)
    {
        if (kind == (int)FoodKind.Tank) { Play(chewTank, at, r); return true; } if ((kind == (int)Isles.IsleKind || kind == (int)Isles.IsletKind) && size > 0.3f * r) { Play(isle, at, r, Math.Clamp(size / r, 0.4f, 1.1f)); return true; } return false;
    }

    int gripped = -1; float gripFor;
    /// <summary>The squid does not bite and go by: for some seconds its arms are round its prey.</summary>
    void Grips(int prey) { gripped = prey; gripFor = now + 2.8f; }

    float slow = 1; int blows = -1;
    /// <summary>Every picture (Camera/KnockOut.cs): how fast time goes at the end of a fight, and how many ended so far. Everything goes down in pitch there; here the world steps back, air is drawn in, and the last blow comes out of the quiet.</summary>
    public void Slows(float scale, int ended)
    {
        if (hit == null) return; if (scale < 0.9f && slow >= 0.9f && blows == ended) Say(drawn); slow = scale; if (blows < 0) blows = ended; if (ended != blows) { blows = ended; Say(lastblow); } Mix.Slow = 1 - scale;
    }

    /// <summary>A headline is read out: the press of chapter 9, the wire of chapter 10.</summary>
    public void Headline(bool wired) { if (hit != null) Say(wired ? wire : press); }

    float beachRound, beachG; Vector3 beachAt; int anchored = -1, sailing = -1;
    void OnTheBeach(float dt)
    {
        if (gripped >= 0) { if (now > gripFor || Who(gripped) is not { Alive: true } p) gripped = -1; else Hold("coil", 0, Mathf.Lerp(-26, -19, Num.Clamp01(Core.Sound.Hearing.Of(p.R) / 0.6f)), V(p), 1.4f, Mathf.Lerp(1.3f, 0.55f, Core.Sound.Hearing.Of(p.R)), "Near", p.R); }
        if (world.Crowd is not { } c || c.At.Length == 0) return; float small = 1 - Num.Smooth(4, 25, hero?.R ?? 1);
        if ((beachRound -= dt) <= 0)
        {
            beachRound = 0.7f; Vector3 sum = default; float all = 0, far = MathF.Min(140, 7 * arm); if (small > 0) for (int k = 0; k < c.At.Length; k++) { int i = c.FirstGuest + k; if (c.Fear[i] > 0.3f || !world.Food.Alive[c.PersonFood[i]]) continue; float dx = c.X[i] - ear.X, dz = c.Z[i] - ear.Z, d = dx * dx + dz * dz; if (d > far * far) continue; float w = 1 / (1 + MathF.Sqrt(d) / arm); all += w; sum += w * new Vector3(c.X[i], c.Y[i] + 1.2f, c.Z[i]); }
            if (all > 0) beachAt = sum / all; beachWant = Num.Smooth(1, 12, all) * small; float a = 1e9f, s = 1e9f; anchored = sailing = -1; for (int b = 0; b < c.Bx.Length; b++) { if (!world.Food.Alive[c.BoatFood[b]]) continue; float dx = c.Bx[b] - ear.X, dz = c.Bz[b] - ear.Z, d = dx * dx + dz * dz; if (c.Bv[b] > 0.8f && c.Sails[b] == 0) { if (d < s) { s = d; sailing = b; } } else if (d < a) { a = d; anchored = b; } }
        }
        beachG = Num.Lerp(beachG, beachWant, 1 - MathF.Exp(-dt)); if (Around.Under) return; if (beachG > 0.03f) Hold("beach", 0, -35 + Mathf.LinearToDb(beachG), beachAt, 1.6f, 1, "Town", 1);
        if (anchored >= 0 && small > 0) { var at = new Vector3(c.Bx[anchored], 2, c.Bz[anchored]); if (HeardAt(at, 1.6f, 1).Gain * small > 0.06f) Hold("sails", 0, -38 + Mathf.LinearToDb(small), at, 1.6f, 1, "Town", 1); }
        if (sailing >= 0 && small > 0) { var at = new Vector3(c.Bx[sailing], 1, c.Bz[sailing]); if (HeardAt(at, 1.6f, 1).Gain * small > 0.05f) Hold("boat", -2, -28 + Mathf.LinearToDb(small), at, 1.8f, 0.95f + 0.08f * MathF.Min(8, c.Bv[sailing]), "Near", 1); if (now > hoot && c.Fear.Length > 0 && Play(hornSmall, at, 1)) hoot = now + 14 + 20 * GD.Randf(); }
    }
    float beachWant;
}
