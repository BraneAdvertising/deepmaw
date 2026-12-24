using System;
namespace Deepmaw.Core.Story;

/// <summary>Plays a chapter through nothing but the hero's commands, for tests and balance. Skill 0.3 is a newcomer: it takes the wrong things, looks away for a while and sees a claw going up late; 0.9 is very good.</summary>
public sealed class StoryPilot
{
    readonly StoryRun g; readonly float skill; readonly Rng rnd; readonly int[] near = new int[512]; int prey = -1; float until, stuck, idle, dodge, dx0, dz0; readonly int[] skip = new int[6]; int skips;
    /// <summary>who: plays the friend instead of the hero</summary>
    readonly bool friend; public StoryPilot(StoryRun run, float skill, uint seed, bool friend = false) { this.friend = friend; g = run; this.skill = skill; rnd = new Rng(seed * 131 + 7); }
    public void Step(World w)
    {
        var m = friend ? g.Friend : g.Hero; if (m == null) return; if (!g.Playing || m.Downed > 0) { m.In = default; return; } var F = w.Food; m.In.Run = false; if ((idle -= World.Dt) > 0) { m.In.MoveX = m.In.MoveZ = 0; return; }
        if (g.Police != null) { if (free > 0) { free -= World.Dt; var (nx, nz) = g.Police.At(Around(w, m, m.X, m.Z, true)); if (free > 0.02f) { nx = g.Police.Net.X(g.Police.Net.Column(m.X)); nz = g.Police.Net.Z(g.Police.Net.Row(m.Z)); } Head(m, nx, nz); return; } wedged = m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ > 0.1f && MathF.Abs(m.X - m.PrevX) + MathF.Abs(m.Z - m.PrevZ) < 0.15f * m.Speed * World.Dt ? wedged + World.Dt : 0; if (wedged > 0.8f) { wedged = 0; free = 1.5f; again = 0; if (prey >= 0) skip[skips++ % skip.Length] = prey; prey = -1; return; } if (Town(w, m)) return; }
        /* something raises its claws: out of the way, if it notices */
        if (dodge <= 0) foreach (int f in g.Shore.Winding) { float ax = m.X - F.X[f], az = m.Z - F.Z[f], a = MathF.Sqrt(ax * ax + az * az) + 1e-3f; if (a < 1.2f * F.Size[f] + m.R && rnd.Chance(skill * 0.12f)) { dodge = 0.7f; dx0 = ax / a; dz0 = az / a; } }
        if (dodge > 0) { dodge -= World.Dt; m.In.MoveX = dx0; m.In.MoveZ = dz0; m.In.Run = true; return; }
        if (prey >= 0 && (!F.Alive[prey] || F.Size[prey] > m.MaxFood)) { prey = -1; if (rnd.Chance(0.35f * (1 - skill))) { idle = rnd.Range(0.2f, 1.6f); return; } }
        if (prey < 0 || w.Time > until) { prey = Pick(w, m); until = w.Time + 5; stuck = 0; }
        if (prey < 0 && g.Town != null) { var (tx, tz) = g.Police.At(Around(w, m, m.X, m.Z, true)); Head(m, tx, tz); return; } if (prey < 0) { float c = MathF.Atan2(m.Z, m.X) + 0.05f, d = w.Island.CoastAt(c) - 6; Head(m, MathF.Cos(c) * d, MathF.Sin(c) * d); return; }   // nothing here: along the beach
        float x = F.X[prey] - m.X, z = F.Z[prey] - m.Z, q = MathF.Sqrt(x * x + z * z); if (q < 1.2f * m.R + 0.3f && (stuck += World.Dt) > 1.5f) { skip[skips++ % skip.Length] = prey; prey = -1; stuck = 0; return; } m.In.Run = q > 4 * m.R + 1; if (g.Town != null && Shut(w, m, F.X[prey], F.Z[prey])) { Way(w, m, F.X[prey], F.Z[prey]); return; } Head(m, F.X[prey], F.Z[prey]);
    }
    // ------------------------------------------------------------------ chapter 3: streets and police
    readonly System.Collections.Generic.List<int> way = new(64); int step; float again, free, wedged, gx, gz, flee, seenAt = -9; bool leaving;
    bool Shut(World w, Monster m, float x, float z) => g.Town.Blocks(m.X, m.Y + 1, m.Z, x, m.Y + 1, z);
    /// <summary>Along the streets to a point.</summary>
    void Way(World w, Monster m, float x, float z)
    {
        if (w.Time > again || MathF.Abs(x - gx) + MathF.Abs(z - gz) > 20) { again = w.Time + 4; gx = x; gz = z; g.Police.Route(m.X, m.Z, x, z, way); step = 0; if (way.Count > 1) { var (ax, az) = g.Police.At(way[0]); var (bx, bz) = g.Police.At(way[1]); if ((bx - ax) * (m.X - ax) + (bz - az) * (m.Z - az) > 0 && !Shut(w, m, bx, bz)) step = 1; } }
        if (step >= way.Count) { Head(m, x, z); return; } var (tx, tz) = g.Police.At(way[step]); if (MathF.Abs(tx - m.X) + MathF.Abs(tz - m.Z) < 4 + m.R) step++; Head(m, tx, tz);
    }
    /// <summary>A crossing next to this place that nobody who hunts it can see; or simply the next one.</summary>
    int Around(World w, Monster m, float x, float z, bool any)
    {
        var net = g.Police.Net; int i0 = net.Column(m.X), j0 = net.Row(m.Z), best = g.Police.NodeAt(i0, j0); float bs = -1e9f;
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
            {
                if (!net.Open(i0 + i, j0 + j) || i == 0 && j == 0) continue; float px = net.X(i0 + i), pz = net.Z(j0 + j), s = any ? rnd.Range(0, 60) : 0; s -= 0.35f * (MathF.Abs(px - m.X) + MathF.Abs(pz - m.Z));
                if (!any) { s += 0.4f * MathF.Min(260, MathF.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z))); foreach (var c in g.Police.Fleet) foreach (var o in c.Crew) if (o.Food >= 0) { float d = MathF.Sqrt((px - o.X) * (px - o.X) + (pz - o.Z) * (pz - o.Z)); s += MathF.Min(0.5f * d, 40); if (!g.Town.Blocks(o.X, m.Y + 1.4f, o.Z, px, m.Y + 1, pz)) s -= 40; if ((px - m.X) * (o.X - m.X) + (pz - m.Z) * (o.Z - m.Z) > 0 && MathF.Abs(o.X - m.X) + MathF.Abs(o.Z - m.Z) < 60) s -= 60; } }
                if (s > bs) { bs = s; best = g.Police.NodeAt(i0 + i, j0 + j); }
            }
        return best;
    }
    int goal = -1;
    bool Town(World w, Monster m)
    {
        var P = g.Police; bool rest = g.OnlyShake; if (rest) { leaving = true; } else leaving = false; bool big = m.R > 1.35f && m.Health > 0.55f;   // officers are food now
        if (P.Eyes && !big && flee <= 0 && w.Time - seenAt > 1.5f) { seenAt = w.Time; if (P.Noticed >= 1 || rnd.Chance(skill)) { flee = rnd.Range(5, 9); goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } } if (m.Health < 0.4f && flee <= 0 && P.Heat > 0.3f) { flee = 8; goal = Around(w, m, P.Lx, P.Lz, false); again = 0; }
        if (flee > 0) { flee -= World.Dt; var (x, z) = P.At(goal); m.In.Run = true; if (MathF.Abs(x - m.X) + MathF.Abs(z - m.Z) < 6 + m.R) { if (P.Eyes || m.Health < 0.7f && P.Heat > 0.3f) { goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } else flee = 0; } Way(w, m, x, z); return true; }
        if (!leaving || P.Heat <= 0) return false; if (goal < 0 || w.Time > until) { until = w.Time + 6; goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } var (gx1, gz1) = P.At(goal); m.In.Run = true; Way(w, m, gx1, gz1); return true;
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
