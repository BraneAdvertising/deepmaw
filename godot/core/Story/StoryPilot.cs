using System;
namespace Deepmaw.Core.Story;

/// <summary>Plays a chapter through nothing but the hero's commands, for tests and balance. Skill 0.3 is a newcomer: it takes the wrong things, looks away for a while and sees a claw going up late; 0.9 is very good.</summary>
public sealed class StoryPilot
{
    readonly StoryRun g; readonly float skill; readonly Rng rnd; readonly int[] near = new int[512]; int prey = -1; float until, stuck, idle, dodge, dx0, dz0; readonly int[] skip = new int[6]; int skips;
    public StoryPilot(StoryRun run, float skill, uint seed) { g = run; this.skill = skill; rnd = new Rng(seed * 131 + 7); }
    public void Step(World w)
    {
        var m = g.Hero; if (!g.Playing || m.Downed > 0) { m.In = default; return; } var F = w.Food; m.In.Run = false; if ((idle -= World.Dt) > 0) { m.In.MoveX = m.In.MoveZ = 0; return; }
        /* something raises its claws: out of the way, if it notices */
        if (dodge <= 0) foreach (int f in g.Shore.Winding) { float ax = m.X - F.X[f], az = m.Z - F.Z[f], a = MathF.Sqrt(ax * ax + az * az) + 1e-3f; if (a < 1.2f * F.Size[f] + m.R && rnd.Chance(skill * 0.12f)) { dodge = 0.7f; dx0 = ax / a; dz0 = az / a; } }
        if (dodge > 0) { dodge -= World.Dt; m.In.MoveX = dx0; m.In.MoveZ = dz0; m.In.Run = true; return; }
        if (prey >= 0 && (!F.Alive[prey] || F.Size[prey] > m.MaxFood)) { prey = -1; if (rnd.Chance(0.35f * (1 - skill))) { idle = rnd.Range(0.2f, 1.6f); return; } }
        if (prey < 0 || w.Time > until) { prey = Pick(w, m); until = w.Time + 5; stuck = 0; }
        if (prey < 0) { float c = MathF.Atan2(m.Z, m.X) + 0.05f, d = w.Island.CoastAt(c) - 6; Head(m, MathF.Cos(c) * d, MathF.Sin(c) * d); return; }   // nothing here: along the beach
        float x = F.X[prey] - m.X, z = F.Z[prey] - m.Z, q = MathF.Sqrt(x * x + z * z); if (q < 1.2f * m.R + 0.3f && (stuck += World.Dt) > 1.5f) { skip[skips++ % skip.Length] = prey; prey = -1; stuck = 0; return; } m.In.Run = q > 4 * m.R + 1; Head(m, F.X[prey], F.Z[prey]);
    }
    static void Head(Monster m, float x, float z) { float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; m.In.MoveX = dx / d; m.In.MoveZ = dz / d; }
    int Pick(World w, Monster m)
    {
        var F = w.Food; int best = -1; float bs = 0;
        foreach (float r in new[] { 8 + 10 * m.R, 30 + 20 * m.R, 110 })
        {
            int n = F.Near(m.X, m.Z, r, near); for (int k = 0; k < n; k++)
            {
                int f = near[k]; float s = F.Size[f]; bool wanted = g.Wanted(F.Kind[f]); if (s > 0.97f * m.MaxFood || s < (wanted ? 0.06f : 0.15f) * m.R || Array.IndexOf(skip, f) >= 0) continue; float dx = F.X[f] - m.X, dz = F.Z[f] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
                float v = (MathF.Pow(F.Mass[f] / m.Mass, 0.55f) + (wanted ? 0.35f : 0)) / (d + 3 * m.R + 0.3f) * rnd.Range(skill, 1); if (v > bs) { bs = v; best = f; }
            }
            if (best >= 0) return best;
        }
        return best;
    }
}
