using System;

namespace Deepmaw.Core.Sound;

/// <summary>What the music follows (web: js/score.js): Heat 0 calm, 0.3 hunted, 0.6 and more in a fight, 0.85 and more against a boss. Up within two seconds, down over half a minute.</summary>
public sealed class Mood
{
    public float Heat; float fight, hold;
    /// <summary>A blow was heard: weight 0.05 (a shell) .. 0.5 (somebody goes down), gain at the ear. A brawl on the horizon does not count.</summary>
    /// <summary>What strikes near by leaves it cold: one who hides from a player must not hear from the music how near it is.</summary>
    public bool Cold;
    public void Blow(float weight, float gain) { if (Cold) return; if (gain > 0.35f) fight = MathF.Min(1.25f, fight + weight * gain); }
    /// <summary>danger: 0..1, how near and how many hunters; boss: something much bigger, or a chapter's boss, is close.</summary>
    public void Step(float dt, float danger, bool boss, bool alive = true)
    {
        fight *= MathF.Exp(-dt / 7);
        float want = !alive ? 0 : MathF.Max(0.45f * Num.Clamp01(danger), MathF.Max(fight > 0.3f ? 0.55f + 0.3f * Num.Smooth(0.3f, 1, fight) : 0.4f * Num.Smooth(0, 0.3f, fight), boss ? fight > 0.3f ? 1 : 0.5f : 0));
        hold = want >= Heat - 0.02f ? 5 : MathF.Max(0, hold - dt);
        Heat = want > Heat ? MathF.Min(want, Heat + dt * 0.45f) : hold > 0 ? Heat : MathF.Max(want, Heat - dt * 0.045f);
    }
    /// <summary>How much of the three layers over the track is heard, 0..1.</summary>
    public float Hunt => Num.Smooth(0.08f, 0.38f, Heat);
    public float Fight => Num.Smooth(0.45f, 0.65f, Heat);
    public float Boss => Num.Smooth(0.82f, 0.94f, Heat);
    /// <summary>Small and big have two tempi, so they change over once, with room between up and down.</summary>
    public static bool BigTrack(float r, bool was) => r > 4.6f || was && r > 3.8f;
}
