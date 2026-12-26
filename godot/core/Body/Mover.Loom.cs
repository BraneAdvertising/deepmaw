using System;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>The one big wind-up of each monster, for its heaviest close blow: far back in the first part of the time the rules give as a warning, dead still for the rest of it, then it goes. Meant to be read as a dark outline from far off, without the ring on the ground.</summary>
public sealed partial class Mover
{
    /// <summary>Off for the bodies the rules ask (Bodies): the warning is only to be seen, what a body touches stays as it was.</summary>
    public bool Looms = true;
    /// <summary>The share of the wind-up in which it draws back; for the rest it stands.</summary>
    const float Drawn = 0.45f;
    float loom, loomSide = 1, loomBy = 1;
    /// <summary>In seconds; in the water, where the pose fades out, it takes the whole time as before. SKRITCH's arms go farthest and need longer.</summary>
    float Draws(Fighter f) => f.Wind * Num.Lerp(Species == Species.Skritch ? 0.65f : Drawn, 1, Num.Smooth(0, 0.4f, Swim));
    /// <summary>How far it has wound up for its heaviest blow, 0 to 1.</summary>
    public float Loomed => loom;
    bool Looming(Fighter f) => Looms && FightClips && Swim < 0.4f && f.Phase == Phase.Reach && !aimLow && Species switch { Species.Deepmaw => f.Attack == Attack.Chomp, Species.Gormaul => f.Attack == Attack.Blow && Slams, _ => f.Attack == Attack.Blow };
    void Loom(Fighter f, float dt)
    {
        bool on = Looming(f) && f.T <= f.Wind; if (on) { loom = MathF.Min(1, loom + dt / MathF.Max(0.1f, Draws(f))); loomBy = Num.Smooth(0.1f, 0.45f, f.Wind) /* no time, no big pose */; loomSide = Species == Species.Deepmaw ? (f.Chomps & 1) == 0 ? 1 : -1 : strikeSide; }
        else loom = MathF.Max(0, loom - dt / (f.Attack != Attack.None && f.Phase == Phase.Reach ? MathF.Max(0.05f, 0.8f * (f.Contact - f.Wind)) : 0.3f)); if (loom <= 0) return;
        float k = Num.Smooth(0, 1, loom) * loomBy * (1 - Num.Smooth(0, 0.4f, Swim)), s = loomSide;
        switch (Species)
        {
            case Species.Deepmaw:   /* a drawn bow: the breast up, the head thrown back over the shoulders, the jaws wide open, the arms spread */
                act.Rear += 0.34f * k; act.Bow -= 0.3f * k; act.NeckX += 0.12f * k; act.Jaw += 1.0f * k; act.ArmsOut += 0.95f * k; act.ArmsUp += 0.5f * k; act.Forward -= 0.14f * k; act.Tail += 0.05f * k; break;
            case Species.Gormaul:   /* a tower: on its hind legs, both fists as high as they go */
                act.FreeLeft = MathF.Max(act.FreeLeft, k); act.FreeRight = MathF.Max(act.FreeRight, k); act.Rear += 0.12f * k; act.Bow += 0.06f * k; act.ArmsUp += 0.1f * k; act.ArmsOut += 0.3f * k; act.Elbow -= 0.6f * k; act.Crouch -= 0.06f * k; act.NeckX += 0.55f * k; act.Jaw += 0.6f * k; break;
            case Species.Ferrox:   /* a piston at its stop: turned away, low, one arm far back, the other before it */
                act.Twist += 0.55f * s * k; act.Crouch += 0.16f * k; act.Bow -= 0.1f * k; act.Forward -= 0.14f * k; act.NeckY -= 0.5f * s * k; break;
            default:   /* up on its hind legs, both paws spread, the claws over its head */
                act.FreeLeft = MathF.Max(act.FreeLeft, k); act.FreeRight = MathF.Max(act.FreeRight, k); act.Rear += 0.32f * k; act.ArmsUp += 0.9f * k; act.ArmsOut += 0.35f * k; act.Elbow -= 0.5f * k; act.NeckX += 0.3f * k; act.Forward -= 0.12f * k; act.Jaw += 0.4f * k; break;
        }
    }
}
