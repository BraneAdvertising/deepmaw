using System;
using Making;

namespace Deepmaw.Core.Modes;
using Thing = Making.Thing;

/// <summary>What a made thing means to a monster: numbers from 0 to 1 that follow from its parts (core/Make/Thing.cs), never from its name.</summary>
public struct Sense
{
    /// <summary>Slides under a foot; holds a foot fast; seen from afar; heard from afar; burns now; gives a current; throws back what falls on it.</summary>
    public float Slip, Stick, Bright, Loud, Fire, Current, Spring; public float Food; /* kilograms that can be eaten */ public float Hard; public bool Burns, Conducts, Climb, Lives, /* a living thing that goes for whoever comes */ Fierce;
    /// <summary>It does its work under the feet: it is laid down, not dropped.</summary>
    public readonly bool Low => Slip > 0.3f || Stick > 0.3f || Fire > 0 || Current > 0;
    public static Sense Of(Thing t)
    {
        var s = new Sense { Slip = t.Slip, Stick = t.Stick, Bright = t.Bright, Loud = t.Loud, Current = t.Current, Spring = t.Spring, Hard = t.Hard, Burns = t.Burns, Conducts = t.Conducts, Lives = t.Alive != null }; float size = t.Size.Length;
        if (t.Alight) s.Fire = Math.Clamp(0.2f + 0.45f * size, 0.3f, 1); s.Climb = (t.Use & Use.Climb) != 0 || t.Size.Y is > 0.4f and < 1.1f; if (t.Food && s.Slip < 0.3f) s.Food = t.Weight;
        if (s.Lives && t.Weight > 25) foreach (var p in t.Parts) if (p.Name.Contains("horn") || p.Name.Contains("tusk") || p.Name.Contains("fang") || p.Name.Contains("teeth") || p.Name.Contains("tooth") || p.Name.Contains("claw")) { s.Fierce = true; break; } return s;
    }
}
