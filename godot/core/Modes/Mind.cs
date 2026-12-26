using System;

namespace Deepmaw.Core.Modes;

/// <summary>What a species is like outside a fight (web: WILL in js/instinct.js). Seek: seconds between two outings; Sneak: chance that one is an ambush; Greed: runs for a prize; Pride: grudge it takes until it comes back; Bold: how much bigger the hated one may be.</summary>
public readonly record struct Nature(float SeekMin, float SeekMax, float Sneak, float Greed, float Pride, float Bold)
{
    public static Nature Of(Species s) => s switch { Species.Gormaul => new(34, 52, 0.08f, 0.5f, 0.9f, 1.22f), Species.Skritch => new(30, 50, 0.85f, 0.9f, 1.4f, 1.08f), Species.Ferrox => new(38, 58, 0.12f, 0.45f, 1.3f, 1.15f), _ => new(36, 56, 0.5f, 0.7f, 1.1f, 1.15f) };
}
public enum Wish { Eat, Prize, Seek, Lurk, Fight, Flee, LastStand, Travel }

/// <summary>What a rival wants: eat, go for somebody, lie in wait, run, and at the end stand (web: Brain.decide in js/ai.js and js/instinct.js). How it fights is the brawl's business.</summary>
public sealed partial class Mind
{
    /// <summary>Below Hurt it breaks off. A hurt one limps and bleeds: it can be caught. After RunMost seconds of flight, all flights since it was last well taken together, it turns round and fights to the end.</summary>
    public const float Hurt = 0.3f, Well = 0.6f, Limp = 0.72f, RunMost = 9;
    public readonly Monster M; public readonly Skill Skill; public readonly Nature Nature; public Wish Wish { get; private set; }
    /// <summary>Behind a house and not seen: the map and the tag do not show it.</summary>
    public bool Hidden { get; internal set; } /// <summary>Whom it is after right now (id), or -1.</summary>
    public int Prey => Wish is Wish.Seek or Wish.Lurk or Wish.Fight or Wish.LastStand ? foe : -1;
    readonly Match g; readonly float growth, speed; readonly Forage food = new() { Eats = true }; readonly float[] grudge = new float[16];
    float think, until, next, ran, rest, felt = -99, x, z, wait; int foe = -1, prize = -1, falls; bool well = true;
    /// <summary>It smells blood: somebody hurt this much, who is worse off than itself, it runs after faster (by Chase times its aggression). Without it running away and healing beat every fight: a newcomer won 97 % of the Normal duels that way and 60 % by standing.</summary>
    public static float Scent = 0.5f, Chase = 0.4f;
    public readonly Ai.Steer Way = new();
    /// <summary>Fighting somebody within reach: its feet belong to the fight, no house lies between the two.</summary>
    public bool AtGrips { get { if (foe < 0 || !g.Brawl.Fighting(M.Id)) return false; var o = g.World.Monsters[foe]; return Dist(o) < Close * Combat.Tuning.Reach(M.R, o.R); } }
    public bool AtHouse => Wish == Wish.Eat && food.AtHouse;
    /// <summary>How many times the player's size it can grow to by eating, in the wide world: Easy 1.15, Normal 1.22, Hard 1.31, Brutal 1.40. Swallowing takes 1.3 standing and 1.0 lying, so up to Normal it is a lost fight that ends the way. With 1.11 and 1.3 a newcomer was never swallowed at all (0 of 12).</summary>
    internal float Ahead => 1 + (Loose ? 0.28f /* since all four strike better (41edb80f) a newcomer lost 14 of 40 climbs at 0.5, with rivals that quarrel less */ : 0.5f) * Skill.Aggression;
    public static float Close = 1.5f;
    public int Outings, Ambushes, Pounces, Revenges, Prizes, LastStands;

    public Mind(Match match, Monster m, Skill s, RivalSetup v) { g = match; M = m; Skill = s; Nature = Nature.Of(m.Species); growth = s.Growth * v.Growth; speed = m.SpeedMul; think = 0.1f * m.Id; }
    /// <summary>Somebody else is already at it. Two against one is no fight: in 30 of 48 Free Play matches a newcomer had both rivals on it at once while they left each other alone.</summary>
    bool Taken(Monster o) { foreach (var q in g.Minds) if (q != this && q.M.Alive && q.foe == o.Id && q.Wish is (Wish.Fight or Wish.LastStand or Wish.Seek or Wish.Lurk)) return true; return false; }
    /// <summary>In the wide world nobody who was swallowed comes back, so a rival has to be able to save itself: chased by somebody who could swallow it, it is for Dart seconds a third faster than that one, and out of sight. Not again within Gather seconds: who follows it up catches it.</summary>
    const float Dart = 8, Gather = 45, QuarrelCut = 3, QuarrelGap = 55, Faster = 1.35f, /* health at which it breaks off a fight with the player: whoever is felled is eaten, and gone */ Careful = 0.5f; float dart, gathered; bool outcast;
    /// <summary>A beginner gets a breath: below R Beginner a rival that has been at grips with the player for Patience seconds, and nobody has won, lets go for a moment and stays near, where it can be found. Larger ones fight it out: letting go there made the match half as long again.</summary>
    const float Beginner = 50, Patience = 28, LetGoFor = 8, Stalemate = 60 /* above that size: two that are equals fought for ten minutes, neither ate nor won (growth up to 12 times the web's time); it swims off to another island and leaves the player alone for a minute */; float clash, leaving = -1;
    bool Weary(float t)
    {
        var h = g.Hero; if (!h.Alive) return false; if (t < leaving) { foe = h.Id; Become(Wish.Flee); return true; }
        clash = foe == h.Id && Wish is Wish.Fight or Wish.LastStand ? clash + 0.3f : MathF.Max(0, clash - 0.1f); bool large = h.R > Beginner; if (clash < (large ? Stalemate : Patience) || g.Brawl.Down(h.Id) || g.Brawl.Seizes(M.Id, h.Id)) return false;
        clash = 0; leaving = t + (large ? 14 : LetGoFor); peace = leaving + (large ? 45 : 12); if (large) { dart = 12; gathered = t + Gather; outcast = true; } ran = 0; g.Brawl.Rest(M.Id); foe = h.Id; Become(Wish.Flee); return true;
    }
    /* only in Free Play from the menu: the chapters are measured with rivals that stay and fight */ bool Loose => g.Wide && g.menu; bool Outmatched(Monster o) => Loose && o.R >= 0.97f * Match.Swallow * M.R;
    float Hp(int id) => g.Brawl.Health(id);
    float Dist(Monster o) { float dx = o.X - M.X, dz = o.Z - M.Z; return MathF.Sqrt(dx * dx + dz * dz); }
    public float Grudge(int id) => grudge[id];
    public void Bear(int id, float k) { float was = grudge[id]; grudge[id] = MathF.Min(3, was + k); if (was < Nature.Pride && grudge[id] >= Nature.Pride) { next = MathF.Min(next, g.Elapsed + 14); g.Tell(News.Grudge, M.Id, id); } }

    public void Step(World w, float dt)
    {
        if (!M.Alive) return; if (g.Brawl.Down(M.Id)) { M.In = default; return; }
        if (Wish == Wish.Flee && dart > 0) dart -= dt; winded = Wish == Wish.Flee && dart <= 0 ? MathF.Min(2 * Breath, winded + dt) : MathF.Max(0, winded - dt); if ((think -= dt) <= 0) { think = 0.3f; Decide(w); }
        switch (Wish)
        {
            case Wish.Eat: food.Go(w, M); break;
            case Wish.Seek: if (!food.OnTheWay(w, M, x, z)) Forage.Head(M, x, z); break;
            case Wish.Prize: Forage.Head(M, x, z); break;
            case Wish.Travel: if (!food.OnTheWay(w, M, x, z)) Forage.Head(M, x, z); M.In.Run = true; break;   // Mind.Voyage.cs
            case Wish.Lurk: if ((x - M.X) * (x - M.X) + (z - M.Z) * (z - M.Z) > M.R * M.R) Forage.Head(M, x, z); else M.In.MoveX = M.In.MoveZ = 0; break;
            case Wish.Flee when diving: Under(w, dt); break;
            case Wish.Flee: var o = w.Monsters[foe]; float dx = M.X - o.X, dz = M.Z - o.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, r = MathF.Sqrt(M.X * M.X + M.Z * M.Z) + 1e-3f, edge = Num.Smooth(120, 20, w.Island.Inland(M.X, M.Z)) * Num.Smooth(60, 30, M.R); /* a big one may as well swim */ M.In.MoveX = dx / l - 1.3f * edge * M.X / r; M.In.MoveZ = dz / l - 1.3f * edge * M.Z / r; if (outcast && bound >= 0) { float tx = x - M.X, tz = z - M.Z, tl = MathF.Sqrt(tx * tx + tz * tz) + 1e-3f; if ((tx * dx + tz * dz) / (tl * l) > -0.3f) { M.In.MoveX = 0.6f * dx / l + tx / tl; M.In.MoveZ = 0.6f * dz / l + tz / tl; } } /* to the island it has in mind, if that is not in the other one's arms */ M.In.Run = true; M.In.Dash = l < 3.5f * (M.R + o.R) && MathF.Cos(Num.AngDiff(M.Yaw, MathF.Atan2(M.In.MoveX, M.In.MoveZ))) > 0.5f && M.Powers.Ready(Power.Dash); /* a leap out of its jaws */ if (dart <= 0) ran += dt; break;
        }
    }
    /// <summary>In the wide world a chase has an end: who has run for so many seconds gets slower until it has rested as long. At the same pace a hero followed one for forty minutes across the open sea.</summary>
    const float Breath = 9, Tired = 0.78f, Spent = 0.6f; float winded;
    float peace; /// <summary>In the wide world: it has felled the player and is content, goes back to its meals and leaves this one alone for a while, unless it is bitten.</summary>
    internal void Content() { peace = g.Elapsed + 40 * (1.35f - Skill.Aggression); if (foe >= 0 && (foe == g.Hero.Id || g.World.Monsters[foe].IsPlayer) && Wish is Wish.Fight or Wish.Seek or Wish.Lurk) { Become(Wish.Eat); Pause(g.World); } }
    bool diving; float surface; public int Dives;
    /// <summary>Is the sea a way out? The coast has to be near and not behind the one it runs from.</summary>
    bool SeaNear(World w, Monster from)
    {
        float r = MathF.Sqrt(M.X * M.X + M.Z * M.Z) + 1e-3f, land = w.Island.Inland(M.X, M.Z); if (M.R > 40 || land > 32 * M.R + 90) return false; if (from == null) return true;
        float dx = M.X - from.X, dz = M.Z - from.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; return (dx * M.X + dz * M.Z) / (l * r) > -0.25f;
    }
    /// <summary>Straight out, down as soon as it is deep enough, along the coast under water, up again when it has got its breath back.</summary>
    void Under(World w, float dt)
    {
        float r = MathF.Sqrt(M.X * M.X + M.Z * M.Z) + 1e-3f, x = M.X / r, z = M.Z / r, side = (M.Id & 1) == 0 ? 1 : -1; bool deep = M.Depth > 2.7f * M.R; if (M.Hidden && surface == 0) { surface = g.Elapsed + 16; Dives++; }
        M.In.Run = true; M.In.Down = deep; M.In.Dash = !deep && M.Powers.Ready(Power.Dash) && MathF.Cos(Num.AngDiff(M.Yaw, MathF.Atan2(x, z))) > 0.6f; M.In.MoveX = deep ? -z * side + 0.15f * x : x; M.In.MoveZ = deep ? x * side + 0.15f * z : z; if (!M.Hidden) ran += 0.5f * dt;
    }
    void Become(Wish v) { if (v != Wish.Flee) { diving = false; surface = 0; } if (v == Wish) return; if (Wish == Wish.Fight || Wish == Wish.LastStand) g.Brawl.Rest(M.Id); if (v != Wish.Lurk) Hidden = false; M.In = default; Wish = v; }

    void Decide(World w)
    {
        if (g.Wide) Weigh(); float hp = Hp(M.Id), t = g.Elapsed; bool gone = Loose && Weary(t); bool blood = Wish is Wish.Fight or Wish.Seek && foe >= 0 && Hp(foe) < Scent && hp > Hp(foe) + 0.1f && !g.Brawl.Down(foe); M.SpeedMul = Wish == Wish.Flee && dart > 0 && foe >= 0 ? Math.Clamp(Faster * Growth.Speed(w.Monsters[foe].R) * w.Monsters[foe].SpeedMul / Growth.Speed(M.R), speed, 2.4f) : speed * (hp < Hurt + 0.05f ? Limp : Loose && winded > 1.9f * Breath ? Spent : g.Wide && winded > Breath || Wish == Wish.Flee && g.Happenings?.Bounty == M.Id /* "worn out", so the news said: at the same pace a hero ran after it for forty seconds */ ? Tired : blood ? 1 + Chase * Skill.Aggression : 1);
        { float q = g.Hero.Mass / M.Mass; M.GrowthMul = growth * (Loose ? g.Hurry : 1) * (!g.Setup.Catchup ? 1 : q > 1 ? MathF.Min(MathF.Pow(q, 0.3f), 1.45f) : g.Wide ? MathF.Sqrt(q) * Num.Clamp01((Ahead - M.R / g.Hero.R) * 10) /* on a way of half an hour one lucky minute of a rival must not decide it: it outgrows the player only so far (Normal 1.22 times, less than swallowing takes while the player stands), the better ones farther */ : MathF.Max(MathF.Sqrt(q), 0.45f) * (g.Setup.Kind == ModeKind.Duel ? Num.Clamp01((Match.DuelAhead - M.R / g.Hero.R) * 10) : 1)); }   // rubber band (web: catchup)
        int by = g.Brawl.HurtBy(M.Id); if (by >= 0 && g.Brawl.HurtAt(M.Id) > felt + 0.4f) { felt = g.Brawl.HurtAt(M.Id); Bear(by, 0.06f); } if (g.Falls[M.Id] > falls) { falls = g.Falls[M.Id]; if (Loose) gathered = ran = 0; /* up again: it may run once more */ if (by >= 0) Bear(by, 0.6f); }
        if (hp > Well) { well = true; ran = 0; }
        if (gone) return;
        if (Wish == Wish.LastStand) { if (w.Monsters[foe].Alive && !w.Monsters[foe].Unseen(M) && !(hp > Well) && Dist(w.Monsters[foe]) < 40 * M.R + 80) return; Become(Wish.Eat); }

        if (Wish == Wish.Flee && diving && (surface > 0 ? t < surface && hp < Well : ran < 2 * RunMost)) return;   // on its way down or below: it stays there until it is well again
        if (hp < Hurt + 0.05f && Wish != Wish.Flee && (g.Army?.After(M.Id) ?? 0) > 2 && SeaNear(w, null)) { Become(Wish.Flee); diving = true; surface = 0; return; }
        Monster threat = null, prey = null, equal = null; float td = 1e9f, pd = 1e9f, ed = 1e9f, small = MathF.Max(0.3f, Growth.Small(M.R));
        if (g.Open) foreach (var o in w.Monsters)
            {
                if (o == M || !o.Alive || o.Unseen(M) || o.IsPlayer && g.Elapsed < peace && !(g.Brawl.HurtBy(M.Id) == o.Id && w.Time - g.Brawl.HurtAt(M.Id) < 3)) continue; float d = Dist(o); bool down = g.Brawl.Down(o.Id);
                if (M.R >= g.NeedToSwallow(o.Id) * o.R) { if (d < pd) { pd = d; prey = o; } } else if (o.R >= 0.97f * Match.Swallow * M.R && !down) { if (d < td) { td = d; threat = o; } } else if (d < ed) { ed = d; equal = o; }
            }
        if (equal != null && hp < (Loose && equal.IsPlayer ? Careful : Hurt) && Hp(equal.Id) > hp + 0.1f && !g.Brawl.Down(equal.Id) && ed < 14 * M.R + 30 * small) { well = false; threat = equal; td = ed; equal = null; }
        /* a hurt one that got away eats itself well before it comes back */
        if (!well && equal != null) { if (ed < 7 * M.R) { threat = equal; td = ed; } equal = null; prey = null; }
        if (threat != null && td < 9 * threat.R + 60 * small) { if (ran > RunMost && td < 12 * M.R + 20 * small && !Outmatched(threat) /* a last stand against jaws it fits into is none */) { foe = threat.Id; LastStands++; Become(Wish.LastStand); g.Brawl.Fight(M.Id, foe); return; } foe = threat.Id; if ((Outmatched(threat) || Loose && hp < Careful) && t > gathered) { dart = Dart; gathered = t + Gather; outcast = true; } if (Wish != Wish.Flee) { Become(Wish.Flee); diving = hp < Well && SeaNear(w, threat) && w.Rng.Chance(0.75f); } return; }
        if (prey != null && (pd < 12 * M.R + 140 * small || g.Setup.Kind == ModeKind.Duel)) { foe = prey.Id; Become(Wish.Fight); g.Brawl.Fight(M.Id, foe); return; }
        if (Company(w, hp, t, small)) return;   // three and more in one place: Mind.Company.cs
        if (Wish == Wish.Fight) { var o = w.Monsters[foe]; float od = Dist(o);
            /* nobody turns to lunch beside a foe, or lets a weaker one go */
            bool on = od < 7 * M.R || g.Setup.Kind == ModeKind.Duel && Hp(foe) < hp; if (o.Alive && !o.Unseen(M) && (t < until || on) && od < 30 * M.R + 60 * small) return; rest = t + (g.Minds.Count > 1 ? 8 : 4) + 4 * w.Rng.Next(); Become(Wish.Eat); next = MathF.Max(next, rest); }
        if (Wish == Wish.Lurk && Lie(w)) return;
        bool bitten = equal != null && g.Brawl.HurtBy(M.Id) == equal.Id && w.Time - g.Brawl.HurtAt(M.Id) < 3; if (equal != null && (t > rest || bitten || ed < 3 * M.R) && (bitten || !Taken(equal)) && (ed < 6 * M.R || ed < 12 * M.R + 30 * small /* from farther off it comes, but eats on its way: a rival that walked 150 m with an empty mouth met a hero a quarter bigger */ && w.Rng.Chance(0.5f * Skill.Aggression))) { Start(equal, w); return; }
        if (Wish == Wish.Seek) { var o = w.Monsters[foe]; if (!o.Alive || t > until || o.R > 1.1f * Nature.Bold * M.R) { Become(Wish.Eat); Pause(w); } else { if (!o.Unseen(M)) { x = o.X; z = o.Z; } /* dived: it goes where it saw it last */ return; } }
        if (g.Happenings is { } H && H.Prize is { } p && p.Id != prize && p.Fits(M)) { float d = MathF.Sqrt((p.X - M.X) * (p.X - M.X) + (p.Z - M.Z) * (p.Z - M.Z)); if (d < 14 * M.Speed + 60 * small) { prize = p.Id; if (w.Rng.Chance(Nature.Greed * (0.6f + 0.6f * Skill.Aggression))) { Prizes++; Become(Wish.Prize); } } }
        if (Wish == Wish.Prize) { if (g.Happenings?.Prize is { } q && q.Id == prize) { x = q.X; z = q.Z; return; } Become(Wish.Eat); }
        if (Voyage(w)) return;
        if (g.Open && Away < 0 && well && hp > 0.65f && t > next && t > g.Setup.Truce + 50 * (1 - Skill.Aggression) * (1 - Skill.Aggression)) Choose(w, small);
        if (Wish != Wish.Seek && Wish != Wish.Lurk) Become(Wish.Eat);
    }
    /// <summary>It comes for this one now, sneaking or with a grudge (core/Play/Cheats.cs).</summary>
    public void After(Monster o, bool sneak) { foe = o.Id; peace = rest = 0; well = true; x = o.X; z = o.Z; if (!sneak) Bear(o.Id, 3); until = g.Elapsed + 120; if (sneak && Den(g.World, o)) { Ambushes++; wait = -1; Become(Wish.Lurk); return; } Become(Wish.Seek); if (!sneak) g.Tell(News.Revenge, M.Id, foe); }
    void Pause(World w) => next = g.Elapsed + (g.Setup.Kind == ModeKind.Duel ? 0.35f : g.Wide && M.R > 60 ? 2 /* on the long way across the sea a fight every other minute was too many: it took a newcomer 42 minutes */ : 1) * w.Rng.Range(Nature.SeekMin, Nature.SeekMax) * (1.45f - 0.75f * Skill.Aggression);
    void Start(Monster o, World w) { foe = o.Id; until = g.Elapsed + (g.Minds.Count > 1 ? 12 : 28) + 10 * w.Rng.Next(); grudge[foe] *= 0.4f; Become(Wish.Fight); g.Brawl.Fight(M.Id, foe); Pause(w); }

    /// <summary>Time to go for somebody: whom it hates, who is hurt, who is near, whom it can beat.</summary>
    void Choose(World w, float small)
    {
        Monster best = null; float bs = -1e9f; foreach (var o in w.Monsters)
        {
            if (o == M || !o.Alive || o.Unseen(M) || o.IsPlayer && g.Elapsed < peace) continue; float k = o.R / M.R, d = Dist(o) / M.Speed; bool full = grudge[o.Id] >= Nature.Pride; if (k > (full ? Nature.Bold : 1.12f) || d > (full || g.Setup.Kind == ModeKind.Duel ? 70 : 32)) continue;
            if (Taken(o) && !full) continue; float s = 1.4f * grudge[o.Id] + 0.8f * (1 - Hp(o.Id)) - 0.02f * d + (o.IsPlayer ? 0.35f : 0) + 0.5f * w.Rng.Next() - 0.6f * MathF.Max(0, k - 1); if (s > bs) { bs = s; best = o; }
        }
        if (best == null) { next = g.Elapsed + 6; return; } foe = best.Id; Outings++; if (grudge[foe] >= Nature.Pride) { Revenges++; g.Tell(News.Revenge, M.Id, foe); }
        until = g.Elapsed + 40 + Dist(best) / M.Speed; x = best.X; z = best.Z; if (w.Rng.Chance(Nature.Sneak) && Den(w, best)) { Ambushes++; wait = -1; until = g.Elapsed + 30; Become(Wish.Lurk); } else Become(Wish.Seek);
    }
    /// <summary>A spot beside the other one's way that is free to stand in and cannot be seen from there: behind a corner, in a yard, in a side street. The nearest of two dozen tries.</summary>
    bool Den(World w, Monster o)
    {
        if (g.Cover == null || Dist(o) > 34 * M.R + 60 && g.Setup.Kind != ModeKind.Duel) return false; float px = o.X + 4 * o.Vx, pz = o.Z + 4 * o.Vz, best = 1e9f;
        for (int i = 0; i < 24; i++)
        {
            float a = w.Rng.Range(0, Num.Tau), d = w.Rng.Range(8 * M.R, 16 * M.R + 30), dx = px + MathF.Sin(a) * d, dz = pz + MathF.Cos(a) * d, y = w.Island.HeightAt(dx, dz), way = MathF.Sqrt((dx - M.X) * (dx - M.X) + (dz - M.Z) * (dz - M.Z)); if (y < 0.3f || way > best) continue;
            float qx = dx, qz = dz; w.Obstacles?.Collide(ref qx, ref qz, 0.7f * M.R, y + 0.3f * M.R, y + 2 * M.R); if (MathF.Abs(qx - dx) + MathF.Abs(qz - dz) > 0.01f || g.Cover.Solid(dx, y + M.R, dz)) continue;
            if (!g.Cover.Blocks(px, w.Island.HeightAt(px, pz) + 1.6f * o.R, pz, dx, y + 1.1f * M.R, dz)) continue; best = way; x = dx; z = dz;
        }
        return best < 1e8f;
    }
    /// <summary>On its way to the den or lying there. False: given up.</summary>
    bool Lie(World w)
    {
        var o = w.Monsters[foe]; float t = g.Elapsed; if (!o.Alive || t > until || o.R > 1.12f * Nature.Bold * M.R) { Become(Wish.Eat); Pause(w); return false; } float d = Dist(o); Hidden = g.Cover.Blocks(o.X, o.Y + 1.6f * o.R, o.Z, M.X, M.Y + 1.1f * M.R, M.Z);
        bool there = (x - M.X) * (x - M.X) + (z - M.Z) * (z - M.Z) < 1.5f * M.R * M.R; if (there && wait < 0) wait = t;
        if (d < 6.5f * M.R + o.R || wait > 0 && t - g.Brawl.HurtAt(M.Id) < 0.6f) { Pounces++; if (o.IsPlayer) g.Tell(News.Ambush, M.Id, foe); Start(o, w); return true; }
        if (wait > 0 && t - wait > 14) { x = o.X; z = o.Z; until = t + 30; Become(Wish.Seek); }
        return true;
    }
}
