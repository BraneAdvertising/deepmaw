using System;

namespace Deepmaw.Core.Modes;

/// <summary>Plays the hero through nothing but its commands, for tests and balance. Skill 0.3 is a newcomer: it sees a bite coming late and seldom steps out of it, walks straight in and bites when it is in reach. 0.6 knows the game, 0.85 is very good.</summary>
public sealed class Pilot
{
    readonly Match g; readonly Forage food = new(); readonly float skill; readonly Rng rnd; float think, dodge, side = 1, biteAt, react; bool rest; float seen = -1;
    public Pilot(Match m, float skill, uint seed) { g = m; this.skill = skill; rnd = new Rng(seed * 31 + 5); }
    public void Step(World w)
    {
        var P = g.Hero; if (!P.Alive || g.Brawl.Down(P.Id)) { P.In = default; return; } P.In.Run = false; Monster foe = null; float fd = 1e9f; if (g.Open) foreach (var q in g.Minds) if (q.M.Alive && !q.Hidden) { float d = MathF.Sqrt((q.M.X - P.X) * (q.M.X - P.X) + (q.M.Z - P.Z) * (q.M.Z - P.Z)); if (d < fd) { fd = d; foe = q.M; } }
        float hp = g.Brawl.Health(P.Id); if (hp < 0.35f) rest = true; else if (hp > 0.75f) rest = false; if (foe != null && g.Brawl.Down(foe.Id)) rest = false;
        if (foe != null)
        {
            bool big = foe.R > 1.22f * P.R, small = P.R > g.NeedToSwallow(foe.Id) * foe.R, close = fd < 14 * P.R + 20, hunt = g.Happenings != null && g.Happenings.Bounty == foe.Id; float dx = foe.X - P.X, dz = foe.Z - P.Z; dx /= fd + 1e-3f; dz /= fd + 1e-3f;
            if ((big || rest) && fd < 10 * foe.R + 10) { P.In.MoveX = -dx + 0.4f * dz * side; P.In.MoveZ = -dz - 0.4f * dx * side; Shore(w, P); P.In.Run = true; return; }
            if (!big && !rest && (close || small && fd < 60 * P.R || hunt || g.Setup.Kind == ModeKind.Duel && g.Elapsed > g.Setup.Truce + 20 && fd < 40 * P.R + 60))
            {
                /* a bite is being drawn back: does it notice, and in time? */
                bool wind = g.Brawl is Sparring s && s.Winding(foe.Id); if (wind && seen < 0) { seen = 0; react = rnd.Chance(skill) ? 0.32f - 0.22f * skill : 9; } if (!wind) seen = -1; else if ((seen += World.Dt) > react && fd < 1.3f * Sparring.Reach(foe, P)) { dodge = 0.55f; seen = -99; if (rnd.Chance(0.5f)) side = -side; }
                if ((dodge -= World.Dt) > 0) { P.In.MoveX = -dx + dz * side; P.In.MoveZ = -dz - dx * side; P.In.Run = true; return; }
                P.In.Run = fd > 5 * P.R; float reach = Sparring.Reach(P, foe); bool in_ = fd < (0.8f + 0.12f * skill) * reach; P.In.MoveX = dx * (fd < 0.55f * reach ? 0.1f : 1); P.In.MoveZ = dz * (fd < 0.55f * reach ? 0.1f : 1); if (in_ && w.Time > biteAt) { P.In.Bite = true; biteAt = w.Time + 0.8f + 0.9f * (1 - skill) * rnd.Next() + (1 - skill) * 0.5f; } return;
            }
        }
        if (g.Happenings?.Prize is { } p && p.Fits(P)) { Forage.Head(P, p.X, p.Z); return; }
        food.Go(w, P);
    }
    static void Shore(World w, Monster P) { if (w.Island.Inland(P.X, P.Z) > 60) return; float r = MathF.Sqrt(P.X * P.X + P.Z * P.Z) + 1e-3f; P.In.MoveX -= 1.2f * P.X / r; P.In.MoveZ -= 1.2f * P.Z / r; }
}
