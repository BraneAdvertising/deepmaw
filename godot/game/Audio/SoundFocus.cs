using System;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What the player has to hear comes first. When a blow, a cry of a fighter, the beginning of a ray, SPOTTED or LOST YOU begins close by, everything that only fills the scene steps back for a moment: helicopters, engines, rubble, footsteps, shells. Found by --soundmask: over whole matches blows and cries lay 7 LU under the rest.</summary>
public partial class SoundView
{
    const float Depth = 9, Close = -30; float focus, focusFor; bool dipped;
    /// <summary>Is this one of the sounds that matter?</summary>
    static bool Matters(string n) => n is "hit" or "bite" or "tear" or "chomp" or "down" or "breath" or "laser" or "nuke" or "nuke.beam" or "lastblow" or "swallow" || n.StartsWith("spot.") || n.EndsWith(".roar") || n.EndsWith(".hurt") || n.EndsWith(".die") || n.EndsWith(".hunt");
    /// <summary>What is information as well, or belongs to what matters, does not step back.</summary>
    static bool Stays(string n) => n is "ray" or "charge" or "heart" or "pant.out" or "pant.run" or "lockon" or "nuke.wind" or "bot.charge" or "blast" or "gulp" or "bones" or "plate" || n.StartsWith("feel.") || n.StartsWith("cine.") || Matters(n);
    float Dip(string n) => focus <= 0 || Stays(n) ? 0 : n.StartsWith("step.") || n == "stamp" ? 4 * focus /* a giant without feet is no giant */ : n is "floor" or "slab" or "collapse" or "tail" ? 12 * focus : Depth * focus;
    void Focus(string n, float lufs) { if (lufs < Close || !Matters(n)) return; focusFor = MathF.Max(focusFor, n.StartsWith("spot.") ? 1.6f : 0.3f); }
    /// <summary>Once a picture: down in 40 ms, back in half a second.</summary>
    void Focusing(float dt)
    {
        focusFor -= dt; focus = focusFor > 0 ? MathF.Min(1, focus + dt / 0.04f) : MathF.Max(0, focus - dt / 0.5f); if (focus <= 0 && !dipped) return; dipped = focus > 0;
        foreach (var v in voices) if (v.P.Playing && !Stays(v.Name)) v.P.VolumeDb = v.Db - Dip(v.Name);
    }
}
