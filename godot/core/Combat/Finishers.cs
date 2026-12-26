using System;
using static Deepmaw.Core.Combat.Tuning;

namespace Deepmaw.Core.Combat;

/// <summary>How a beaten one ends. DEEPMAW swallows it whole; GORMAUL heaves it up, smashes it on the ground twice and eats it from its fists; SKRITCH pins it down and gnaws it to pieces; FERROX holds it off and burns its strength out of it.</summary>
public enum Finish : byte { None, Gulp, Smash, Gnaw, Harvest }

/// <summary>The end of somebody who lies beaten (web: js/melee_eat.js with its 'engulf', 'fruit' and 'harvest'): about three seconds, an Attack.Seize with Fighter.Finish set. Whoever hits the eater meanwhile saves the other one.</summary>
public sealed partial class Brawl
{
    public const float FinishTime = 3;
    internal static Finish Way(Species s) => s switch { Species.Gormaul => Finish.Smash, Species.Skritch => Finish.Gnaw, Species.Ferrox => Finish.Harvest, _ => Finish.Gulp };
    /// <summary>When something happens in it, in shares of its length: the two smashes, the bites, the burst of light at the end.</summary>
    public static readonly float[] Smashes = { 0.34f, 0.62f }, Gnaws = { 0.2f, 0.32f, 0.44f, 0.56f, 0.68f, 0.8f, 0.92f }; public const float Bursts = 0.86f;

    /// <summary>How much of the prey is still to be seen, 1 to 0: it goes down the throat, or is eaten up, over the last part. For the picture.</summary>
    public static float Left(Fighter eater)
    {
        if (eater.Attack != Attack.Seize || eater.Phase != Phase.Hold) return 1; float u = Num.Clamp01(eater.T / MathF.Max(0.1f, eater.Hold));
        return eater.Finish switch { Finish.Smash => 1 - 0.75f * Num.Smooth(0.72f, 1, u), Finish.Gnaw => 1 - 0.15f * Num.Smooth(0.3f, 1, u) /* it loses pieces, it does not become a toy */, Finish.Harvest => 1 - 0.35f * Num.Smooth(Bursts, 1, u), Finish.Gulp => 1 - 0.85f * Num.Smooth(0.7f, 1, u), _ => 1 - 0.7f * Num.Smooth(0.8f, 1, u) };
    }

    /// <summary>One step of it. True: it was broken off.</summary>
    bool Finishes(Fighter a, Fighter v, float dt)
    {
        var m = a.M; var o = v.M; float u = Num.Clamp01(a.T / a.Hold), before = Num.Clamp01((a.T - dt) / a.Hold), s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), k = 1 - MathF.Exp(-10 * dt); v.Down = MathF.Max(v.Down, 0.5f); m.RootedFor = o.RootedFor = 0.05f; o.Carried = true;
        if (a.HurtAt > a.finishAt + 0.05f && a.HurtBy != o.Id) { LoseIt(a, v, s, c); return true; }   /* somebody hit it: it lets go */
        float far = 0.75f * m.R + 0.35f * o.R, up = 0; bool Now(float at) => before < at && u >= at;
        switch (a.Finish)
        {
            case Finish.Gulp: up = MathF.Max(0, 1.9f * m.R - 0.6f * o.R) * Num.Smooth(0.05f, 0.35f, u) + 0.35f * m.R * Num.Smooth(0.66f, 0.8f, u); if (Now(0.72f) || Now(0.88f)) w.Emit(EventKind.Hurt, o.X, o.ChestY, o.Z, 0.6f * m.R, o.Id, m.Id); break;
            case Finish.Smash:
                /* up over its head, down on the ground, once more, then to the mouth */
                foreach (float at in Smashes)
                {
                    float lift = Num.Smooth(at - 0.26f, at - 0.09f, u), fall = Num.Clamp01((u - at + 0.06f) / 0.06f); if (u < at + 0.02f) { up = 2.5f * m.R * lift * (1 - fall * fall); far = Num.Lerp(far, 0.25f * m.R, lift * (1 - fall)); if (fall > 0) k = 1; break; }
                }
                foreach (float at in Smashes) if (Now(at)) { float x = m.X + s * far, z = m.Z + c * far; w.Emit(EventKind.Quake, x, m.Y, z, 1.6f * m.R + 2, m.Id, o.Id); w.Emit(EventKind.Down, x, m.Y, z, o.R, o.Id, m.Id); if (Waves < waves.Length) waves[Waves++] = new Burst(x, m.Y, z, 1.6f * m.R + 2, m.Id, true); Drop(o, 0.02f * o.Mass, 2); }
                if (u > 0.68f) up = MathF.Max(0, 1.6f * m.R - 0.5f * o.R) * Num.Smooth(0.68f, 0.78f, u); break;
            case Finish.Gnaw:
                far = 0.95f * m.R + 0.2f * o.R; /* it lies on the ground, also where that is lower or higher than under the eater: on a slope it hung in the air */ if (o.Depth < 0.3f * o.R) up = Math.Clamp(w.Island.HeightAt(m.X + s * far, m.Z + c * far) - m.Y, -0.8f * m.R, 0.8f * m.R); foreach (float at in Gnaws) if (Now(at)) { w.Emit(EventKind.Tear, o.X, o.Y + 0.6f * o.R, o.Z, o.R, o.Id, m.Id); Drop(o, 0.015f * o.Mass, 1); } break;
            case Finish.Harvest:
                far = 1.15f * m.R + 0.5f * o.R; up = MathF.Max(0.15f * m.R, 1.5f * m.R - 0.7f * o.R) * Num.Smooth(0.08f, 0.32f, u); if (u > 0.35f && u < Bursts && (int)(u * 24) != (int)(before * 24)) w.Emit(EventKind.Hurt, o.X, o.Y + o.R, o.Z, 0.5f * o.R, o.Id, m.Id);
                if (Now(Bursts)) w.Emit(EventKind.Boom, o.X, o.Y + o.R, o.Z, 0.7f * o.R, m.Id, o.Id); break;
        }
        /* while it gets less it goes to the mouth: the jaws are 0.95 R before and 1.7 R above the feet */
        if (a.Finish is Finish.Gulp or Finish.Smash) { float gone = Num.Smooth(1, 0.35f, Left(a)); far = Num.Lerp(far, 0.5f * m.R, gone); up = Num.Lerp(up, 1.75f * m.R - 0.4f * o.R * Left(a), gone); if (gone > 0) k = 1 - MathF.Exp(-22 * dt); }
        o.X += (m.X + s * far - o.X) * k; o.Z += (m.Z + c * far - o.Z) * k; o.Y += (m.Y + up - o.Y) * (k == 1 ? 1 : 1 - MathF.Exp(-14 * dt)); o.Vx = o.Vz = o.Vy = o.KnockX = o.KnockZ = 0; return false;
    }
    void LoseIt(Fighter a, Fighter v, float s, float c)
    {
        var m = a.M; float k = MathF.Min(m.R, v.M.R) / Growth.Inertia(v.M.R); Back(a); a.seizeAt = w.Time + 2 * SeizeAgain; v.Down = MathF.Min(v.Down, 0.4f); v.Safe = 1; v.freedFrom = m.Id; v.freedAt = w.Time; v.M.KnockX += s * 4 * k; v.M.KnockZ += c * 4 * k; w.Emit(EventKind.Free, v.M.X, v.M.ChestY, v.M.Z, v.M.R, v.M.Id, m.Id);
    }
}
