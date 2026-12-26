using System;
using Making;

namespace Deepmaw.Core.Modes;
using Thing = Making.Thing;

/// <summary>What a made thing means to a monster: numbers from 0 to 1 that follow from its parts (core/Make/Thing.cs), never from its name.</summary>
public struct Sense
{
    /// <summary>Slides under a foot; holds a foot fast; seen from afar; heard from afar; burns now; gives a current; throws back what falls on it.</summary>
    public float Slip, Stick, Bright, Loud, Fire, Current, Spring; public float Food; /* kilograms that can be eaten */ public float Hard; public bool Burns, Conducts, Climb, Lives, /* a living thing that goes for whoever comes */ Fierce, Asleep, /* not a living thing, and yet it goes up */ Flies;
    /// <summary>-1 to 1, from the words before it (super dangerous, brave, lazy ...): how hard it bites, how long it stands, how fast and how strong it is. Poison: 0 to 1.</summary>
    public float Danger, Courage, Pace, Might, Poison;
    /// <summary>Animals that live by hunting, by the family their card names (core/Make/Cards/animals.txt).</summary>
    internal static bool Hunts(string name) => Cards.Find(name)?.Text("is a") is "big cat" or "dog family" or "bear family" or "reptile" or "dinosaur" or "bird of prey" or "ape family" or "cat family";
    /// <summary>It does its work under the feet: it is laid down, not dropped.</summary>
    public readonly bool Low => Slip > 0.3f || Stick > 0.3f || Fire > 0 || Current > 0;
    public static Sense Of(Thing t)
    {
        var s = new Sense { Slip = t.Slip, Stick = t.Stick, Bright = t.Bright, Loud = t.Loud, Current = t.Current, Spring = t.Spring, Hard = t.Hard, Burns = t.Burns, Conducts = t.Conducts, Lives = t.Alive != null || !t.Conducts && t.Hard < 0.5f && Plan.Somebody(t) /* people are made of cloth here */ }; float size = t.Size.Length;
        if (t.Alight) s.Fire = Math.Clamp(0.2f + 0.45f * size, 0.3f, 1); s.Climb = (t.Use & Use.Climb) != 0 || t.Size.Y is > 0.4f and < 1.1f; if (t.Food && s.Slip < 0.3f && !(t.Flies && !s.Lives)) s.Food = t.Weight;
        if (t.Alive == null && s.Food > 0 && Plan.Somebody(t)) s.Food = 0; /* people who were made are not for eating: it shakes them off */ s.Danger = t.Danger; s.Courage = t.Courage; s.Pace = t.Speed; s.Might = t.Strength; s.Poison = t.Poison; s.Asleep = t.Mood == "sleeping" || t.Mood == "sleepy"; s.Flies = t.Flies && !s.Lives; if (t.Kindled && s.Fire <= 0) s.Fire = Math.Clamp(0.2f + 0.45f * size, 0.3f, 1);
        if (s.Lives && (t.Danger > 0.25f || t.Mood == "angry" || t.Weight > 20 && t.Courage > -0.35f && t.Danger > -0.25f && t.Mood is null or "" && Hunts(t.Name))) s.Fierce = true; else if (s.Lives && t.Weight > 25 && t.Courage > -0.35f && t.Danger > -0.25f) foreach (var p in t.Parts) if (p.Name.Contains("horn") || p.Name.Contains("tusk") || p.Name.Contains("fang") || p.Name.Contains("teeth") || p.Name.Contains("tooth") || p.Name.Contains("claw")) { s.Fierce = true; break; } return s;
    }
}
