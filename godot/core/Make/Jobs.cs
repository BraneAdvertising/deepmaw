using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What a part is there FOR. Adjectives, wear, sound and conduct ask for this and not for a shape. A part can have several jobs.</summary>
[Flags]
public enum Job
{
    None = 0,
    /* bears the other parts: frame, trunk, the legs of a table */ Carries = 1,
    /* touches the ground */ Stands = 2,
    /* a body sits, lies or stands on it */ Seat = 4,
    /* door, lid, drawer */ Closes = 8,
    /* handle, grip, reins */ Held = 16,
    Rolls = 32,
    /* cuts the air or the water: wing, sail, rotor, fin */ Flies = 64,
    /* eye, headlamp, window in front */ Sees = 128,
    /* roof, shade, bonnet, skin */ Covers = 256,
    /* something lies in it: vessel, box, bed of a cart */ Holds = 512,
    Lights = 1024,
    /* blade, tooth, claw */ Cuts = 2048,
    /* sign, dial, picture */ Shows = 4096,
    /* nothing depends on it */ Adorns = 8192,
}

/// <summary>A place of a thing at which something can be fastened.</summary>
public enum Side { Top, Front, Back, Left, Right, Under, Inside, Grip }

/// <param name="Out">away from the thing</param> <param name="Up">how what is fastened there stands</param> <param name="Room">metres it may be wide there</param> <param name="Part">the part that carries it, -1: there is no such place</param>
public readonly record struct Socket(V At, V Out, V Up, float Room, int Part) { public bool Is => Part >= 0; }

/// <summary>Finds out what the parts of a thing are for: by their joints, place, stuff, shape, and by the words of their names. A recipe that knows better says so with Bench.Does.</summary>
public static class Jobs
{
    static readonly Dictionary<string, Job> words = Words(
        (Job.Held, "handle grip handlebar knob lever reins haft hilt push shank mouthpiece strap pedal pedals key button trigger tap latch crank cane"), (Job.Seat, "seat saddle cushion bench bed deck floor step rung thwart mattress slat pillow plank stool"),
        (Job.Closes, "door lid drawer hatch flap gate cork cap shutter curtain port"), (Job.Rolls, "wheel wheels caster tyre roller"), (Job.Flies, "wing wings sail rotor propeller prop fin fluke rudder oar paddle fan keel jib"),
        (Job.Sees, "eye eyes windscreen lens porthole periscope head_light headlight finder"), (Job.Covers, "roof shade awning canopy bonnet hood thatch umbrella dome brim skin blanket tarp shell mudguard fender husk peel rind"),
        (Job.Holds, "tub pot bowl bucket basket tank box crate case bag hold cup glass bottle barrel vase kettle pan drum trough container tray inside boot sack jar carton hopper load"), (Job.Lights, "lamp light bulb lantern flame candle beacon headlight fire spark wick"),
        (Job.Cuts, "blade tooth teeth claw claws tusk tusks horn horns beak tine prong needle fang edge sting talon"), (Job.Shows, "sign plate dial screen poster label face board flag title words word name badge menu digit clock picture print paper card"),
        (Job.Adorns, "ball stripe band line ornament star knob_mark crown bow fringe trim cross bauble finial rosette cornice jewel dot spot mark icing sprinkle"));
    static Dictionary<string, Job> Words(params (Job Job, string Names)[] of) { var d = new Dictionary<string, Job>(); foreach (var (j, names) in of) foreach (string n in names.Split(' ')) d[n] = d.GetValueOrDefault(n) | j; return d; }

    internal static void Find(Thing t)
    {
        var p = t.Parts; int n = p.Count; if (n == 0) return; float tall = MathF.Max(0.01f, t.Size.Y), low = t.Low.Y; var bears = new float[n]; for (int i = 0; i < n; i++) if (p[i].Parent >= 0) for (int k = p[i].Parent, turns = 0; k >= 0 && turns++ < n; k = p[k].Parent) bears[k] += p[i].Weight;
        for (int i = 0; i < n; i++)
        {
            var q = p[i]; if (q.Said) continue; Job j = Job.None; string last = null; foreach (string w in q.Name.Split(' ')) { last = w; if (words.TryGetValue(w, out var f)) j |= f & (Job.Rolls | Job.Lights | Job.Cuts); } if (last != null && words.TryGetValue(last, out var g)) j |= g;   // "door handle" is a handle, "wheel to steer" too, whatever else it is called
            if (q.Joint.Kind == Hold.Wheel) j |= Job.Rolls; if (q.Joint.Kind is Hold.Hinge or Hold.Slide && (j & (Job.Held | Job.Flies)) == 0) j |= Job.Closes; if (q.Stuff.Name == "light" || q.Glow > 0) j |= Job.Lights; if (q.Mark > 0) j |= Job.Shows;
            var (lo, _) = Span(q); if (lo - low < 0.02f * tall + 0.003f && q.Half.Length > 0.03f * tall) j |= Job.Stands; if (i == 0 || bears[i] > 0.12f * t.Weight) j |= Job.Carries; if (j == Job.None && q.Half.Length < 0.12f * t.Size.Length) j = Job.Adorns; q.Jobs = j;
        }
        if ((t.Use & Use.Sit) != 0) { bool any = false; foreach (var q in p) any |= (q.Jobs & Job.Seat) != 0; if (!any) { int who = -1; float most = 0; for (int i = 0; i < n; i++) { var q = p[i]; float a = q.Half.X * q.Half.Z, top = Span(q).High - low; if (top > 0.25f && top < 0.9f && a > most) { most = a; who = i; } } if (who >= 0) p[who].Jobs |= Job.Seat; } }
    }
    /// <summary>The lowest and highest point of a part in the whole thing.</summary>
    public static (float Low, float High) Span(Part p) { V c = p.Pose.Place(p.Middle); float h = MathF.Abs(p.Pose.Right.Y) * p.Half.X + MathF.Abs(p.Pose.Up.Y) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Y) * p.Half.Z; return (c.Y - h, c.Y + h); }

    /// <summary>Where one can fasten a hat, wings, wheels, a load. Front is +Z.</summary>
    public static Socket Place(Thing t, Side side)
    {
        var p = t.Parts; V mid = (t.Low + t.High) * 0.5f; var none = new Socket(V.Zero, V.Up, V.Up, 0, -1);
        if (side is Side.Inside or Side.Grip) { int who = -1; float most = 0; for (int i = 0; i < p.Count; i++) if ((p[i].Jobs & (side == Side.Inside ? Job.Holds : Job.Held)) != 0) { float a = p[i].Half.X * p[i].Half.Z + 1e-6f; if (a > most) { most = a; who = i; } } if (who < 0) return none; var q = p[who]; V c = q.Pose.Place(q.Middle); return new(side == Side.Inside ? new V(c.X, Span(q).Low + 0.02f, c.Z) : c, V.Up, V.Up, 1.6f * MathF.Min(q.Half.X, q.Half.Z), who); }
        V way = side switch { Side.Top => V.Up, Side.Under => -V.Up, Side.Front => V.Ahead, Side.Back => -V.Ahead, Side.Left => -V.Right, _ => V.Right }; int best = -1; float far = float.MinValue; V at = mid;
        for (int i = 0; i < p.Count; i++)
        {   // the face farthest out, rather in the middle and on what bears something; not on wheels, lamps, blades or what only adorns
            var q = p[i]; if ((q.Jobs & (Job.Rolls | Job.Cuts | Job.Flies)) != 0) continue; V c = q.Pose.Place(q.Middle); float reach = MathF.Abs(V.Dot(q.Pose.Right, way)) * q.Half.X + MathF.Abs(V.Dot(q.Pose.Up, way)) * q.Half.Y + MathF.Abs(V.Dot(q.Pose.Ahead, way)) * q.Half.Z;
            V off = c - mid; off -= way * V.Dot(off, way); float size = t.Size.Length, wide = MathF.Min(0.2f * size, q.Half.Length), score = V.Dot(c, way) + reach - 0.8f * off.Length + 0.6f * wide + ((q.Jobs & Job.Carries) != 0 ? 0.12f * size : 0) - (q.Jobs == Job.Adorns ? 0.15f * size : 0) - (q.Stuff.Name is "leaf" or "glass" ? 0.1f * size : 0); if (side == Side.Top && (q.Name == "head" || q.Name.EndsWith(" head")) && (t.Food || t.Parts.Exists(e => e.Name.EndsWith("eye")))) score += 3 * size; /* a hat goes on the head, not on the back */ if (score > far) { far = score; best = i; at = c + way * reach; }
        }
        if (best < 0) return none; var b = p[best]; float across = MathF.Abs(way.Y) > 0.5f ? MathF.Min(b.Half.X, b.Half.Z) : MathF.Min(b.Half.Y, MathF.Abs(way.X) > 0.5f ? b.Half.Z : b.Half.X); return new(at, way, MathF.Abs(way.Y) > 0.5f ? V.Ahead : V.Up, 2 * across, best);
    }
}
