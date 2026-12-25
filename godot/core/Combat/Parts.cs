using System;

namespace Deepmaw.Core.Combat;

public enum Part : byte { Head, ArmL, ArmR, LegL, LegR, Tail, Trunk }

/// <summary>What a monster has left of itself: parts are torn off or burned away, that costs something, and they grow back (web: js/body.js).</summary>
public sealed class Parts
{
    /// <summary>Tough: how many hits of 1 it takes. Wait: seconds the stump stays bare, Grow: from stump to whole. Move, Turn, Grip: what is left of it at a complete loss.</summary>
    readonly record struct Kind(float Tough, float Mass, float Wait, float Grow, float Move, float Turn, float Grip);
    static readonly Kind[] biped =
    {
        new(1, 0.04f, 6, 8, 0, 1, 1), new(1, 0.03f, 7, 18, 1, 1, 0.82f), new(1, 0.03f, 7, 18, 1, 1, 0.82f),
        new(1.25f, 0.045f, 7, 20, 0.6f, 0.75f, 1), new(1.25f, 0.045f, 7, 20, 0.6f, 0.75f, 1), new(1.15f, 0.05f, 8, 20, 0.94f, 0.6f, 1),
    };
    static readonly Kind[] quad =   // GORMAUL and SKRITCH walk on their arms too
    {
        biped[0], new(1.15f, 0.03f, 7, 18, 0.74f, 0.85f, 0.82f), new(1.15f, 0.03f, 7, 18, 0.74f, 0.85f, 0.82f),
        biped[3] with { Move = 0.68f }, biped[4] with { Move = 0.68f }, biped[5],
    };
    public const float Hit = 0.36f, Near = 0.5f, Quick = 0.5f, Finisher = 1.6f, Heal = 0.03f, Calm = 5, Busy = 0.3f, HeadSize = 0.85f, HeadHealth = 0.15f, HeadGap = 50, HeadGapPlayer = 90;
    const float Stump = 0.3f, PlayerHeadWait = 2.6f, PlayerHeadGrow = 3.2f;

    readonly Kind[] kind; readonly bool tail, player;
    /// <summary>Strength left in each part that is still on (1 untouched), and how much of its length there is (1 whole, Stump just torn off).</summary>
    public readonly float[] Strength = { 1, 1, 1, 1, 1, 1 }, Length = { 1, 1, 1, 1, 1, 1 };
    readonly float[] since = new float[6]; float hits, headAt = -999;
    /// <summary>Changes whenever something is torn off or has grown back, so that a picture knows when to look.</summary>
    public int Version { get; private set; }
    public int Missing { get; private set; }

    public Parts(Species s, bool player) { kind = s is Species.Gormaul or Species.Skritch ? quad : biped; tail = s is Species.Deepmaw or Species.Skritch; this.player = player; }

    public bool Has(Part p) => p != Part.Tail || tail;
    /// <summary>0 whole, 1 gone; a part that grows back runs from 1 to 0.</summary>
    public float Lost(Part p) => p == Part.Trunk || !Has(p) && p == Part.Tail ? 0 : Num.Clamp01((1 - Length[(int)p]) / (1 - Stump));
    public bool Headless => Missing > 0 && Length[0] < 1;
    public float Move => Headless ? 0 : Factor(0);
    public float Turn => MathF.Max(0.35f, Factor(1));
    public float Grip => MathF.Max(0.5f, Factor(2));
    float Factor(int which)
    {
        if (Missing == 0) return 1; float k = 1;
        for (int i = 1; i < 6; i++) { float g = Lost((Part)i); if (g <= 0) continue; ref readonly var d = ref kind[i]; k *= Num.Lerp(1, which == 0 ? d.Move : which == 1 ? d.Turn : d.Grip, Num.Smooth(0.12f, 0.8f, g)); }
        return which == 0 ? MathF.Max(0.3f, k) : k;
    }
    public bool CanBite => !Headless;
    public bool CanFire => !Headless;
    /// <summary>DEEPMAW and SKRITCH strike with the tail, GORMAUL and FERROX with the arms; nobody does it without legs.</summary>
    public bool CanSweep => !Headless && (tail ? Lost(Part.Tail) < 0.35f : Lost(Part.ArmL) < 0.35f || Lost(Part.ArmR) < 0.35f) && !(Lost(Part.LegL) > 0.35f && Lost(Part.LegR) > 0.35f);
    public bool ArmLeft(bool left) => Lost(left ? Part.ArmL : Part.ArmR) < 0.25f;

    /// <summary>Which part jaws close on: what they can reach from where they stand, rather a limb than the trunk, best of all one that is torn already (web: siteBias, nearLimb).</summary>
    /// <param name="side">Where the attacker stands, seen from the victim: 0 in front, positive to its left, in radians.</param>
    public Part Choose(float side, bool low, Rng r)
    {
        float best = 0.75f + 0.5f * r.Next(); Part at = Part.Trunk; float front = MathF.Cos(side), left = MathF.Sin(side);
        for (int i = 1; i < 6; i++)
        {
            var p = (Part)i; if (!Has(p) || Length[i] < 1) continue;
            float reach = i switch { 1 => 0.55f * front + 0.75f * left, 2 => 0.55f * front - 0.75f * left, 3 => 0.8f * left - 0.2f * front, 4 => -0.8f * left - 0.2f * front, _ => -front };
            float s = 0.45f + 0.7f * reach + 0.9f * (1 - Strength[i]) + (low && i is 3 or 4 ? 0.35f : 0) + 0.35f * r.Next();
            if (s > best) { best = s; at = p; }
        }
        return at;
    }
    /// <summary>Jaws of this strength (1: an equal's full chomp) tear at a part. True when it comes off.</summary>
    public bool Tear(Part p, float power, bool last, bool head, float now)
    {
        hits += power; int i = (int)p;
        if (p == Part.Trunk)
        {
            if (head && last && now - headAt > (player ? HeadGapPlayer : HeadGap)) { headAt = now; Lose(0); return true; }
            int j = -1; float w = 2; for (int k = 1; k < 6; k++) if (Has((Part)k) && Length[k] >= 1 && Strength[k] < w) { w = Strength[k]; j = k; }   // the limb that hangs on that side of the trunk suffers too
            if (j > 0) Strength[j] = MathF.Max(0.02f, Strength[j] - 0.5f * Near * Hit * power / kind[j].Tough); return false;
        }
        if (Length[i] < 1) return false; Strength[i] -= Hit * power / kind[i].Tough;
        if (Strength[i] <= 0 && hits > 1.5f && last) { Lose(i); return true; }
        Strength[i] = MathF.Max(0.02f, Strength[i]); return false;
    }
    /// <summary>A beam stands on this part: true when it burns through.</summary>
    public bool Burn(Part p, float amount)
    {
        hits += 0.25f * amount; int i = (int)p; if (p is Part.Trunk or Part.Head || Length[i] < 1) return false; Strength[i] -= amount / kind[i].Tough; if (Strength[i] > 0) return false; Lose(i); return true;
    }
    void Lose(int i) { Length[i] = Stump; Strength[i] = 0; since[i] = 0; Missing++; Version++; hits *= 0.4f; }
    public void Sever(Part p) { if (p != Part.Trunk && Has(p) && Length[(int)p] >= 1) Lose((int)p); }
    public void Restore() { for (int i = 0; i < 6; i++) { if (Length[i] < 1) Version++; Length[i] = Strength[i] = 1; } Missing = 0; hits = 0; }

    /// <summary>Online guest: the lengths as the host has them.</summary>
    public void Show(int i, float length, float strength) { if (Length[i] < 1 != length < 1) { Version++; Missing += length < 1 ? 1 : -1; } Length[i] = length; Strength[i] = strength; }

    public void Step(float dt, bool calm)
    {
        hits = MathF.Max(0, hits - 0.02f * dt); float k = calm ? 1 : Busy;
        for (int i = 0; i < 6; i++)
        {
            if (Length[i] >= 1) { if (calm && Strength[i] < 1) Strength[i] = MathF.Min(1, Strength[i] + Heal * dt); continue; }
            bool hd = i == 0; since[i] += hd ? dt : k * dt; float wait = hd && player ? PlayerHeadWait : kind[i].Wait, grow = hd && player ? PlayerHeadGrow : kind[i].Grow; if (since[i] < wait) continue;   // a head comes back at its own pace, fight or not
            Length[i] = MathF.Min(1, Stump + (1 - Stump) * (since[i] - wait) / grow); if (Length[i] >= 1) { Strength[i] = 1; Missing--; Version++; }
        }
    }
}
