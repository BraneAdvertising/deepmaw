using System;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What the player has to hear comes first. When a blow, a cry of a fighter, the beginning of a ray, SPOTTED or LOST YOU begins close by, everything that only fills the scene steps back for a moment: helicopters, engines, rubble, footsteps, shells. Found by --soundmask: over whole matches blows and cries lay 7 LU under the rest.</summary>
public partial class SoundView
{
    const float Depth = 9, Close = -30; float focus, focusFor; bool dipped;
    /// <summary>Is this one of the sounds that matter?</summary>
    static bool Matters(string n) => n is "hit" or "bite" or "tear" or "chomp" or "down" or "breath" or "laser" or "nuke" or "nuke.beam" or "lastblow" or "swallow" or "tower.slam" || n.StartsWith("spot.") || n.EndsWith(".roar") || n.EndsWith(".hurt") || n.EndsWith(".die") || n.EndsWith(".hunt");
    /// <summary>What is information as well, or belongs to what matters, does not step back.</summary>
    static bool Stays(string n) => n is "crack" or "flesh" or "iron" /* parts of a step and of a blow */ or "ray" or "charge" or "heart" or "pant.out" or "pant.run" or "lockon" or "nuke.wind" or "bot.charge" or "blast" or "gulp" or "bones" or "plate" || n.StartsWith("feel.") || n.StartsWith("cine.") || Matters(n);
    const float Give = 7; float jaws; /* the bite is the shortest of all and lies under the cry, the ray and the hit of the same blow: for a quarter of a second those give way too */ static bool Yields(string n) => n is "ray" or "hit" or "flesh" or "iron" or "tear" or "charge" or "crack" or "stamp" /* a bite matters more than a step */ || n.StartsWith("step.") || n.StartsWith("ground.") || n.EndsWith(".hurt") || n.EndsWith(".hunt") || n.EndsWith(".mutter");
    /* the weight of the hero: while its own foot comes down, what breaks and what drives gives way */ float tread; readonly bool noTread = Main.Arg("notread") != null; /* to compare */ bool Own(string n) => hero != null && n.StartsWith("step.") && n.EndsWith(OwnName ??= hero.Species.ToString().ToLower()); string OwnName; static bool Debris(string n) => n is "steel" or "collapse" or "tail" or "floor" or "slab" or "topple" or "grind" or "rubblelow" or "shards" or "heli" or "tank" or "engine" or "metal" or "brick" or "crumble" or "debris" or "impact" or "molten" or "boom" or "lamp" or "airraid" or "siren" or "ambulance" or "breakers" or "blaze" or "jet" or "missile" or "gun" or "gunnear" || n.StartsWith("fall.");
    float Dip(string n) => MathF.Max(tread > 0 && Debris(n) ? 6 * MathF.Min(1, tread / 0.12f) : 0, MathF.Max(now < toppling && (n is "grind" or "rubblelow" or "shards" or "floor" or "slab") ? 7 : 0, Dip1(n))); float Dip1(string n) => jaws > 0 && Yields(n) ? Give * MathF.Min(1, jaws / 0.12f) : focus <= 0 || Stays(n) ? 0 : n.StartsWith("step.") || n == "stamp" ? 4 * focus /* a giant without feet is no giant */ : n is "floor" or "slab" or "collapse" or "tail" || n.StartsWith("fall.") ? 12 * focus : Depth * focus;
    void Focus(string n, float lufs) { if (lufs > Close && !noTread && Own(n)) { tread = 0.24f; foreach (var v in voices) if (v.P.Playing && Debris(v.Name)) v.P.VolumeDb = v.Db - Dip(v.Name); } if (lufs < Close || !Matters(n)) return; if (n is "chomp" or "bite") { jaws = 0.32f; foreach (var v in voices) if (v.P.Playing && Yields(v.Name)) v.P.VolumeDb = v.Db - Give; } focusFor = MathF.Max(focusFor, n.StartsWith("spot.") ? 1.6f : 0.3f); }
    /// <summary>Once a picture: down in 40 ms, back in half a second.</summary>
    void Focusing(float dt)
    {
        MaskedTread(); bool bit = jaws > 0, trod = tread > 0; tread -= dt; jaws -= dt; focusFor -= dt; focus = focusFor > 0 ? MathF.Min(1, focus + dt / 0.04f) : MathF.Max(0, focus - dt / 0.5f); if (focus <= 0 && !dipped && !bit && !trod) return; dipped = focus > 0;
        foreach (var v in voices) if (v.P.Playing && (!Stays(v.Name) || bit && Yields(v.Name) || trod && Debris(v.Name))) v.P.VolumeDb = v.Db - Dip(v.Name);
    }
}
