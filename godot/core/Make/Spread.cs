using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What can be the matter with any thing, whatever it is.</summary>
public enum State : byte { Burning, Frozen, Wet, Charged, Hot, Smoking }

/// <summary>How a stuff burns. All of it for the eye: quicker than in the world, in the same order.</summary>
/// <param name="Pace">seconds the fire needs for a metre of it</param> <param name="Lasts">seconds that a centimetre of it burns; 0: it does not burn, it only gets hot</param> <param name="Flame">height of its flames, 1: dry wood</param> <param name="Smoke">0 none, 1 black and thick</param> <param name="Ash">what is left, 0 black coal, 1 grey ash</param> <param name="Glow">how much it glows in a fire without burning</param>
public readonly record struct Burn(float Pace, float Lasts, float Flame, float Smoke, float Ash, float Glow)
{
    public static Burn Of(Stuff s) => s.Name switch
    {
        "paper" => new(0.5f, 9, 0.9f, 0.1f, 0.9f, 0), "card" => new(0.9f, 9, 1, 0.2f, 0.7f, 0), "cloth" => new(0.8f, 7, 1.1f, 0.35f, 0.5f, 0), "hair" or "feather" or "plume" or "fur" => new(0.7f, 5, 0.6f, 0.4f, 0.1f, 0),
        "leaf" => new(1.1f, 8, 1, 0.55f, 0.5f, 0), "wood" => new(4.5f, 11, 1, 0.35f, 0.3f, 0), "plank" => new(3.8f, 11, 1.1f, 0.55f, 0.25f, 0), "plastic" => new(3.2f, 16, 0.9f, 0.9f, 0, 0), "rubber" => new(6, 20, 0.8f, 1, 0, 0), /* the coat burns, not the sheet */ "paint" => new(3.4f, 38, 0.55f, 0.6f, 0.45f, 0),
        _ => s.Metal > 0 || s.Conducts && s.Name != "water" ? new(14, 0, 0, 0, 0, 1) : s.Burns ? new(4, 10, 0.8f, 0.5f, 0.3f, 0) : new(20, 0, 0, 0, 0, s.Name is "stone" or "concrete" ? 0.25f : 0),
    };
}

/// <summary>
/// How a state goes over a thing from the place where it began: along each part at the pace of its stuff, and over to the next where they are joined or touch. It is worked out once and then only read: the same thing, state and place give the same
/// numbers on every PC, so that only these three and the time have to be told. What looks as if it burns is what burns: rules may read the same numbers as the picture.
/// </summary>
public sealed class Spread
{
    public const float Never = 1e6f;
    public readonly Thing Thing; public readonly State State; public readonly V From;
    /// <summary>For each part: seconds until the state is there, where it comes in, and how many seconds it needs for a metre of the part.</summary>
    public readonly float[] At, Pace; public readonly V[] Enters;
    /// <summary>Seconds that a place of the part burns; 0: it does not.</summary>
    public readonly float[] Lasts;
    /// <summary>Until the last part has it all, and how many parts it reaches.</summary>
    public float Whole { get; } public int Reached { get; }

    /// <param name="near">a current: only if something that conducts is close to the place; false: it seeks the nearest, however far</param>
    public Spread(Thing t, State s, V from, bool near = true)
    {
        Thing = t; State = s; int n = t.Parts.Count; At = new float[n]; Pace = new float[n]; Enters = new V[n]; Lasts = new float[n]; var lo = new V[n]; var hi = new V[n]; var done = new bool[n];
        for (int i = 0; i < n; i++)
        {
            var p = t.Parts[i]; At[i] = Never; Pace[i] = PaceOf(p.Stuff, s); var b = Making.Burn.Of(p.Stuff); float thin = p.Shape is Shell or Leaves || p.Shape.Wall > 0 ? 100 * MathF.Max(0.003f, MathF.Abs(p.Shape.Wall)) : 200 * MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)); Lasts[i] = s == State.Burning && b.Lasts > 0 ? Math.Clamp(b.Lasts * MathF.Sqrt(thin), 2.5f, 90) : 0;
            V a = new(1e9f, 1e9f, 1e9f), c = -a; for (int k = 0; k < 8; k++) { V q = p.Pose.Place(p.Middle + new V((k & 1) != 0 ? p.Half.X : -p.Half.X, (k & 2) != 0 ? p.Half.Y : -p.Half.Y, (k & 4) != 0 ? p.Half.Z : -p.Half.Z)); a = V.Least(a, q); c = V.Most(c, q); } lo[i] = a; hi[i] = c;
        }
        /* it begins at the part that is nearest to the place, of those that can have it at all */ int first = -1; float gone = 1e9f; for (int i = 0; i < n; i++) { if (Pace[i] >= Never) continue; float d = (Near(t.Parts[i], from) - from).Length; if (d < gone - 1e-5f) { gone = d; first = i; } }
        if (first < 0 || near && s == State.Charged && gone > 0.25f * MathF.Max(0.4f, t.Size.Length)) { From = from; return; }   // a current does not go through wood to find iron
        From = Enters[first] = Near(t.Parts[first], from); At[first] = 0;
        for (int round = 0; round < n; round++)
        {
            int i = -1; for (int k = 0; k < n; k++) if (!done[k] && At[k] < Never && (i < 0 || At[k] < At[i])) i = k; if (i < 0) break; done[i] = true;
            for (int k = 0; k < n; k++)
            {
                if (done[k] || Pace[k] >= Never) continue; bool held = t.Parts[k].Parent == i || t.Parts[i].Parent == k; const float gap = 0.025f; V a = V.Most(lo[i], lo[k]), b = V.Least(hi[i], hi[k]); if (!held && (a.X > b.X + gap || a.Y > b.Y + gap || a.Z > b.Z + gap)) continue;
                V over = held ? (t.Parts[k].Parent == i ? t.Parts[k] : t.Parts[i]).Joint.At : (a + b) * 0.5f; V leaves = Near(t.Parts[i], over), into = Near(t.Parts[k], over); float when = At[i] + (leaves - Enters[i]).Length * Pace[i] + (into - leaves).Length * Pace[k]; if (when < At[k]) { At[k] = when; Enters[k] = into; }
            }
        }
        for (int i = 0; i < n; i++) { if (At[i] >= Never) continue; Reached++; float far = 0; for (int k = 0; k < 8; k++) far = MathF.Max(far, (new V((k & 1) != 0 ? lo[i].X : hi[i].X, (k & 2) != 0 ? lo[i].Y : hi[i].Y, (k & 4) != 0 ? lo[i].Z : hi[i].Z) - Enters[i]).Length); Whole = MathF.Max(Whole, At[i] + far * Pace[i] + Lasts[i]); }
    }
    static V Near(Part p, V to) { V o = p.Pose.Own(to) - p.Middle; return p.Pose.Place(p.Middle + new V(Math.Clamp(o.X, -p.Half.X, p.Half.X), Math.Clamp(o.Y, -p.Half.Y, p.Half.Y), Math.Clamp(o.Z, -p.Half.Z, p.Half.Z))); }
    static float PaceOf(Stuff s, State state) => state switch { State.Burning => Making.Burn.Of(s).Pace, State.Frozen => s.Conducts ? 0.7f : 1.3f, State.Wet => 0.35f, State.Charged => s.Conducts ? 0.12f : Never, State.Hot => s.Conducts ? 1.6f : 5, _ => 1.5f };

    /// <summary>Seconds after the beginning at which the state is at a place of a part.</summary>
    public float When(int part, V at) => At[part] >= Never ? Never : At[part] + (at - Enters[part]).Length * Pace[part];
    /// <summary>0 to 1: how much of the state is at a place now. In a fire: how high the flames stand there; it rises, burns and goes out when the stuff is used up. In a part that does not burn: how it glows.</summary>
    public float Now(int part, V at, float seconds)
    {
        float t = seconds - When(part, at); if (t <= 0) return 0; if (State != State.Burning) return MathF.Min(1, t / 0.6f); if (Lasts[part] <= 0) return Making.Burn.Of(Thing.Parts[part].Stuff).Glow * MathF.Min(1, t / 8);
        return MathF.Min(1, t / 0.7f) * Math.Clamp((Lasts[part] - t) / (0.35f * Lasts[part]), 0, 1);
    }
    /// <summary>0 to 1: how much of a place the fire has eaten by now.</summary>
    public float Burnt(int part, V at, float seconds) => Lasts[part] <= 0 ? 0 : Math.Clamp((seconds - When(part, at)) / Lasts[part], 0, 1);
}
