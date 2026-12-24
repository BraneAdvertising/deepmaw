using System;

namespace Deepmaw.Core.Modes;

/// <summary>Plays the hero through nothing but its commands, for tests and balance. Skill 0.3 is a newcomer: it sees a bite coming late and seldom steps out of it, walks straight in and bites when it is in reach. 0.6 knows the game, 0.85 is very good.</summary>
public sealed class Pilot
{
    readonly Match g; readonly Forage food = new() { Eats = true }; readonly float skill; readonly Rng rnd; float pull, dodge, side = 1, biteAt, react; bool rest; float seen = -1;
    /// <summary>False: it never runs from a fight to heal (to see what running is worth).</summary>
    public bool Runs = true;
    readonly Monster who; /* me: plays this one instead of the hero */ Monster Me => who ?? g.Hero; public Pilot(Match m, float skill, uint seed, Monster me = null) { g = m; who = me; this.skill = skill; rnd = new Rng(seed * 31 + 5); }
    /// <summary>What it is after, for tests.</summary>
    public Forage Meal => food;
    readonly Ai.Steer way = new(); bool eats;
    /// <summary>A person sees the house in its way.</summary>
    public void Step(World w) { eats = false; Play(w); if (Me.Alive && !(eats && food.AtHouse)) way.Bend(w, Me); }
    void Play(World w)
    {
        var P = Me; if (!P.Alive || g.Brawl.Down(P.Id)) { P.In = default; return; } P.In.Run = P.In.Breath = P.In.Sweep = P.In.Dash = false; bool caught = false; foreach (var q in g.Minds) caught |= g.Brawl.Seizes(q.M.Id, P.Id); if (caught) { P.In.Bite = false; if (w.Time > pull) { P.In.Bite = true; pull = w.Time + rnd.Range(0.7f, 1.3f) / (1 + 6 * this.skill); } return; }   /* about to be swallowed: it pulls, a newcomer less than three times a second. An ordinary bite is over before a newcomer has understood it */ Monster foe = null; float fd = 1e9f; if (g.Open) foreach (var q in g.Minds) if (q.M.Alive && !q.Hidden) { float d = MathF.Sqrt((q.M.X - P.X) * (q.M.X - P.X) + (q.M.Z - P.Z) * (q.M.Z - P.Z)); if (d < fd) { fd = d; foe = q.M; } }
        float hp = g.Brawl.Health(P.Id); if (hp < 0.35f && Runs) rest = true; else if (hp > 0.75f) rest = false; if (foe != null && g.Brawl.Down(foe.Id)) rest = false;
        if (foe != null)
        {
            foe.Toward(P.X, P.Z, out float dx, out float dz); fd = MathF.Sqrt(dx * dx + dz * dz);
            bool big = foe.R > 1.22f * P.R, small = P.R > g.NeedToSwallow(foe.Id) * foe.R, close = fd < 14 * P.R + 20, hunt = g.Happenings != null && g.Happenings.Bounty == foe.Id; dx /= fd + 1e-3f; dz /= fd + 1e-3f;
            if ((big || rest) && fd < 10 * foe.R + 10) { P.In.MoveX = -dx + 0.4f * dz * side; P.In.MoveZ = -dz - 0.4f * dx * side; Shore(w, P); P.In.Run = true; return; }
            /* who does not get nearer to one that runs lets it go after a while */ if (small && fd > 5 * P.R) { if (w.Time > chaseFrom + 14) { if (fd > 0.75f * chaseAt) quit = w.Time + 25; chaseFrom = w.Time; chaseAt = fd; } } else { chaseFrom = w.Time; chaseAt = fd; }
            if (!big && !rest && !(w.Time < quit && fd > 5 * P.R) && (close || small && fd < 60 * P.R || hunt || g.Setup.Kind == ModeKind.Duel && g.Elapsed > g.Setup.Truce + 20 && fd < 40 * P.R + 60))
            {
                /* a bite is being drawn back: does it notice, and in time? */
                bool wind = g.Brawl.Winding(foe.Id); if (wind && seen < 0) { seen = 0; react = rnd.Chance(skill) ? 0.32f - 0.22f * skill : 9; } if (!wind) seen = -1; else if ((seen += World.Dt) > react && fd < 1.3f * Combat.Tuning.Reach(foe.R, P.R)) { dodge = 0.55f; seen = -99; if (rnd.Chance(0.5f)) side = -side; }
                if ((dodge -= World.Dt) > 0) { P.In.MoveX = -dx + dz * side; P.In.MoveZ = -dz - dx * side; P.In.Run = true; return; }
                P.In.Run = fd > 5 * P.R; P.In.Dash = P.In.Sweep = false; Use(P, foe, fd); float reach = Combat.Tuning.Reach(P.R, foe.R); bool in_ = fd < (0.8f + 0.12f * skill) * reach; P.In.MoveX = dx * (fd < 0.55f * reach ? 0.1f : 1); P.In.MoveZ = dz * (fd < 0.55f * reach ? 0.1f : 1); if (in_ && w.Time > biteAt) { P.In.Bite = true; biteAt = w.Time + 0.8f + 0.9f * (1 - skill) * rnd.Next() + (1 - skill) * 0.5f; } return;
            }
        }
        if (g.Happenings?.Prize is { } p && p.Fits(P)) { Forage.Head(P, p.X, p.Z); return; }
        eats = true; food.Go(w, P);
    }
    float chaseFrom, chaseAt = 1e9f, quit = -1;
    float rayFor; 
    /// <summary>Powers: a newcomer remembers them now and then, a good player when they are worth it.</summary>
    void Use(Monster P, Monster foe, float d)
    {
        float reach = Combat.Tuning.Reach(P.R, foe.R), at = MathF.Atan2(foe.X - P.X, foe.Z - P.Z); bool faces = MathF.Abs(Num.AngDiff(P.Yaw, at)) < 0.5f; float often = (0.15f + 1.2f * skill * skill) * World.Dt;
        if (d < 0.9f * reach && P.Powers.Ready(Power.Sweep) && rnd.Chance(often)) P.In.Sweep = true; if (d > 1.2f * reach && d < reach + 2.4f * P.R && faces && P.Powers.Ready(Power.Dash) && rnd.Chance(often)) P.In.Dash = true;
        if (rayFor <= 0 && d > 1.3f * reach && d < 4 * reach && faces && P.Powers.Level(Power.Ray) > 0 && rnd.Chance(0.6f * often)) rayFor = 1.5f; rayFor -= World.Dt; P.In.Breath = rayFor > 0; if (rayFor > 0) { P.In.AimYaw = at + 0.2f * (1 - skill) * MathF.Sin(9 * rayFor); P.In.AimPitch = 0; }
    }
    static void Shore(World w, Monster P) { if (P.R > 45 || w.Island.Inland(P.X, P.Z) > 60) return; float r = MathF.Sqrt(P.X * P.X + P.Z * P.Z) + 1e-3f; P.In.MoveX -= 1.2f * P.X / r; P.In.MoveZ -= 1.2f * P.Z / r; }
}
