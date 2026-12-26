using System;

namespace Deepmaw.Core.Modes;

/// <summary>HUNTED: Survival in which a player is the monster (docs/PORT_ONLINE.md). The people of the town look like the players; only while a player is in plain sight does the monster's player perceive a glow about that one, and can aim at it. Worked out by the host alone, once a step, and told to nobody but those two.</summary>
public sealed class Prey
{
    /// <summary>Seconds until the glow is full: a dash across a gap is a gamble, not a certain death. How far it is perceived, how far the aim takes hold (times the reach of its bite), how wide its view is to each side.</summary>
    public const float Comes = 0.4f, Far = 120, Aims = 4, Wide = 0.82f, High = 0.62f;
    readonly Survival game; public readonly Survival.Hunter Hunter; /* by the number of the person: seconds in sight without a break */ public readonly float[] Seen = new float[4]; /// <summary>Whom the aim holds, by number; -1: nobody.</summary>
    public int Locked { get; private set; } = -1; bool pressed;
    public Prey(Survival g, Survival.Hunter h) { game = g; Hunter = h; }
    public static float Glow(float seen) => Num.Clamp01(seen / Comes);
    /// <summary>Is this person on the monster's screen, with nothing between? Head, chest or feet: any one that is free counts. In a manhole, or crouching in the water, nobody is seen.</summary>
    public bool Sight(Person p)
    {
        var m = Hunter.M; if (!p.Here || !m.Alive || p.Under > 0 || p.Crouch > 0.5f && game.World.Island.HeightAt(p.X, p.Z) < 0.2f) return false; float dx = p.X - m.X, dz = p.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > Far) return false;
        /* the eye of its player stands behind it and a little above */ float yaw = m.In.AimYaw, back = 5 * m.R, ex = m.X - MathF.Sin(yaw) * back, ez = m.Z - MathF.Cos(yaw) * back, fx = p.X - ex, fz = p.Z - ez, along = fx * MathF.Sin(yaw) + fz * MathF.Cos(yaw), aside = MathF.Abs(fx * MathF.Cos(yaw) - fz * MathF.Sin(yaw)); if (along < 0.5f * m.R || aside > MathF.Tan(Wide) * along) return false;
        float head = m.Y + 1.9f * m.R, tall = 1.6f - 0.65f * p.Crouch; for (int k = 0; k < 3; k++) if (!game.Cover.Blocks(m.X, head, m.Z, p.X, p.Y + (k switch { 0 => tall, 1 => 0.65f * tall, _ => 0.2f }), p.Z)) return true; return false;
    }
    float Reach => Aims * (Hunter.M.R + 0.8f);
    public void Step(float dt, bool next)
    {
        var m = Hunter.M; int n = Math.Min(4, game.People.Count); for (int i = 0; i < n; i++) Seen[i] = game.Open && Sight(game.People[i]) ? Seen[i] + dt : 0; bool May(int i) => i >= 0 && i < n && Glow(Seen[i]) >= 1 && Far2(i) < Reach; float Far2(int i) { var p = game.People[i]; return MathF.Sqrt((p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z)); }
        if (!May(Locked)) Locked = -1; bool now = next && !pressed; pressed = next; if (Locked >= 0 && !now) return; int best = -1; float bv = 1e9f; for (int i = 0; i < n; i++) { if (!May(i) || i == Locked) continue; var p = game.People[i]; float v = MathF.Abs(Num.AngDiff(m.In.AimYaw, MathF.Atan2(p.X - m.X, p.Z - m.Z))) * 10 + Far2(i); if (v < bv) { bv = v; best = i; } } if (best >= 0) Locked = best;
    }
}
