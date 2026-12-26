using System;

namespace Deepmaw.Core.Play;

/// <summary>How far the eye stands from the hero, without the engine (game/Camera/ChaseCamera.cs draws from it). The rule of the web version (js/feel.js, camDist): the picture may only widen slowly, 3 % a second and more only to catch up. A big meal then makes the HERO larger in the picture,
/// and the eye follows over the next seconds; before, it went along with every bite and every wall that let go, and the whole map seemed to rush away for a second (docs/FEEDBACK36.md, 9 and 13).</summary>
public sealed class EyeArm
{
    /// <summary>Steady widening a second; from this lag on it catches up, by so much of the rest; what walls that let go may add a second; what fights and leaps may change a second, out or in (framing the opponent drew the eye 18 % nearer in a second, the close-up of a knock-down 19 %); the most the eye may come nearer a second in all, walls aside.</summary>
    public const float Steady = 0.03f, From = 0.10f, Catch = 0.6f, Extra = 0.07f, Duel = 0.03f, Nearer = 0.05f;
    /// <summary>Metres for the size alone; what a fight or a leap makes of it; the player's zoom; how much of the arm the walls leave.</summary>
    public float Base { get; private set; } public float More { get; private set; } = 1; public float Key { get; private set; } = 1; public float Room { get; private set; } = 1;
    /// <summary>Without the walls; with them.</summary>
    public float Arm => Base * More * Key; public float Full => Arm * Room; float calm; bool begun;
    /* the distances of the web version as they are while one plays: 10.5, 8.5, 7.2, 6.6, 6.2, 6 R at R 1, 2, 4, 8, 20, 300 (docs/PORT_MEASURES.md, gap 3) */
    public static float Frame(float r) => Tele * (5.9f * r + 5.2f * Growth.Small(r));
    /// <summary>The eye sees 44 degrees and not 55 as the web version, and stands farther off by so much that the monster is as large in the picture: with the wide angle the towers at the edge leaned by up to 18 degrees.</summary>
    public const float Tele = 1.28f;
    /// <summary>The next Step begins anew, without a way there.</summary>
    public void Cut() => begun = false;
    /// <param name="r">radius of the hero</param><param name="zoom">the player's own</param><param name="more">what fights and leaps ask for, 1 = nothing</param>
    public void Step(float r, float zoom, float more, float dt)
    {
        float to = Frame(r); if (!begun) { begun = true; Base = to; More = more; Key = zoom; Room = 1; left = 0; return; }
        float lag = MathF.Log(to / Base), lim = (Steady + Catch * MathF.Max(0, MathF.Abs(lag) - From)) * dt; Base *= MathF.Exp(Math.Clamp(lag * (1 - MathF.Exp(-3 * dt)), -lim, lim)); Base = Math.Clamp(Base, 0.65f * to, 1.6f * to);
        Key = Num.Damp(Key, zoom, 3, dt); left = Extra * dt; float go = MathF.Log(more / More) * (1 - MathF.Exp(-3 * dt)); go = Math.Clamp(go, -Duel * dt, Duel * dt); left -= MathF.Max(0, go); More *= MathF.Exp(go);
    }
    float left;
    /// <summary>free: the share of the arm no wall stands in. In at once, out slowly, and only when the way has been free for a while: past door posts and corners it would pump.</summary>
    public void Walls(float free, float dt, bool start = false)
    {
        calm = free < Room - 0.02f ? 0 : calm + dt; if (start) { Room = free; return; }
        if (free < Room) Room = Num.Damp(Room, free, 14, dt); else if (calm > 0.8f) Room = MathF.Min(free, Room * MathF.Exp(left * Num.Clamp01((calm - 0.8f) / 0.8f)));
    }
}
