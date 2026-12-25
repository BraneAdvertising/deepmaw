using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;
using Thing = Making.Thing;

/// <summary>What a made thing means to a monster: numbers from 0 to 1 that follow from its parts, never from its name.</summary>
public struct Sense
{
    /// <summary>Slides under a foot; holds a foot fast; seen from afar; heard from afar; burns now; gives a current.</summary>
    public float Slip, Stick, Bright, Loud, Fire, Current; public float Food; /* kilograms that can be eaten */ public float Hard; public bool Burns, Conducts, Climb;
    /// <summary>STAND-IN until core/Make says these itself (story lane): what the first words of Words.cs do.</summary>
    internal static readonly Dictionary<string, Sense> Given = new(StringComparer.Ordinal);
    public static Sense Of(Thing t)
    {
        var s = Given.TryGetValue(t.Name, out var g) ? g : default; s.Hard = t.Hard; s.Burns = t.Burns; s.Conducts = t.Conducts; s.Climb = (t.Use & Use.Climb) != 0 || t.Size.Y is > 0.4f and < 1.1f; if (t.Food && s.Slip <= 0) s.Food = t.Weight;
        float lit = 0; foreach (var p in t.Parts) if (p.Stuff.Name == "light") { V h = p.Half; lit += 4 * MathF.Max(h.X * h.Y, MathF.Max(h.Y * h.Z, h.X * h.Z)); } s.Bright = MathF.Max(MathF.Max(s.Bright, 0.8f * s.Fire), MathF.Min(0.7f, 1.2f * MathF.Sqrt(lit))); return s;
    }
}
