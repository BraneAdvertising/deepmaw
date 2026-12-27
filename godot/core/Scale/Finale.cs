using System;
namespace Deepmaw.Core;

/// <summary>
/// How the way ends (web: js/starform.js): who has swallowed most of the cosmos becomes a star, the star bursts, what is left is a hole, and everything there is falls in.
/// The rules only hold the clock and decide what falls when; all of it follows from the seconds since it began. The picture is game/Scale/FinaleView.cs.
/// </summary>
public sealed class Finale
{
    /// <summary>Seconds: it catches fire, it bursts, the hole is there, the hole has everything, black.</summary>
    public const float Star = 7, Burst = 9.5f, Falls = 21, Over = Falls + 0.6f;
    public readonly Monster Who; public float T { get; private set; } readonly Skies skies; readonly World world; readonly float from;
    public Finale(World w, Monster who) { world = w; Who = who; skies = w.Isles.Skies; from = 2.5f * who.R; }
    /// <summary>0 to 1 while the body turns into a star.</summary>
    public float Fire => Num.Smooth(0, Star - 1, T);
    /// <summary>How far the star has contracted in the last 0.95 seconds before the burst.</summary>
    public float Collapse => MathF.Pow(Num.Clamp01((T - Star + 0.95f) / 0.95f), 3);
    public float StarR => T >= Star + 0.12f ? 0 : Who.R * (0.55f + 1.55f * Num.Smooth(1.8f, 4.2f, T) + 0.25f * Num.Smooth(4, 6, T))
        * (1 + 0.012f * MathF.Sin(2.9f * T)) * (1 - 0.90f * Collapse);
    // The lensed silhouette is wider than the horizon. Let it reach the edges as the last objects fall in.
    public float HoleR => T < Burst - 0.3f ? 0 : Who.R * 0.62f * Num.Smooth(Burst - 0.3f, Burst + 2, T)
        * (0.5f + 1.3f * Num.Smooth(Star + 0.8f, Burst + 3, T) + 6 * MathF.Pow(Num.Clamp01((T - Falls + 3.5f) / 3.5f), 3));
    /// <summary>What lies nearer than this has begun to fall.</summary>
    public float Front => T < Burst ? 0 : from * MathF.Exp((T - Burst) / (Falls - 2 - Burst) * MathF.Log(2.2f * Skies.Reach5 / from));
    public void Tell(float t) => T = MathF.Max(T, t);
    /// <summary>True when it is over.</summary>
    public bool Step(float dt)
    {
        T += dt; Who.In = default; Who.Stomach = 0; Who.RootedFor = 1; Who.KnockX = Who.KnockZ = 0; if (T < Burst) return false; float front = Front, q = front * front; var f = world.Food;
        int n = 0; for (int i = 1; i < skies.Orbs.Count && n < 90 /* the picture has to follow each of them */; i++) { int e = skies.Orbs[i].Food; if (!f.Alive[e]) continue; float dx = f.X[e] - Who.X, dz = f.Z[e] - Who.Z; if (dx * dx + dz * dz > q) continue; world.Emit(EventKind.Eat, f.X[e], f.Y[e], f.Z[e], f.Size[e], Who.Id, e); f.Remove(e); n++; }
        foreach (var m in world.Monsters) if (m != Who && m.Alive) { float dx = m.X - Who.X, dz = m.Z - Who.Z; if (dx * dx + dz * dz < q) { m.Alive = false; world.Emit(EventKind.Death, m.X, m.Y, m.Z, m.R, m.Id, Who.Id); } }
        return T >= Over;
    }
}
