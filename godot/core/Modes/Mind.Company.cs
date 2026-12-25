using System;

namespace Deepmaw.Core.Modes;

/// <summary>Three and more in one place (fight lane): a rival joins a fight of two others against the weaker one, picks quarrels with rivals and not only with the hero, and leaves when two are on it or when it is losing badly. One call in Decide. Never two on the hero: that rule (Taken) stays.</summary>
public sealed partial class Mind
{
    /// <summary>Seconds between two quarrels among rivals, how far it goes for one (radii, metres), health at which a losing one leaves, how long it stays away.</summary>
    public static float QuarrelMin = 3, QuarrelMax = 8, QuarrelFar = 90, QuarrelRoom = 320, LeaveAt = 0.42f, LeaveFor = 9, CatchUp = 1.8f;
    public int Joined, Quarrels, Left, Glory; int beat = -1; float beatAt; float away = -1, quarrel = -1; bool company; float missed, lastAt;

    /// <summary>True: it has made up its mind here, Decide has nothing more to say.</summary>
    bool Company(World w, float hp, float t, float small)
    {
        if (g.Setup.Kind != ModeKind.Free || !g.Open || g.Minds.Count < 2 || g.Brawl is not Combat.Brawl b) return false; if (quarrel < 0) quarrel = t + w.Rng.Range(2, QuarrelMin);
        /* a quarrel costs it meals: what it missed it makes up for afterwards, or the hero would win by watching */
        float past = MathF.Min(1, t - lastAt); lastAt = t; if (Wish is Wish.Fight or Wish.Seek or Wish.Flee && foe >= 0 && foe != g.Hero.Id) missed = MathF.Min(60, missed + past); else if (Wish == Wish.Eat && missed > 0) { missed -= (CatchUp - 1) * past; M.GrowthMul *= CatchUp; }
        if (Wish == Wish.Flee && t < away) { if (foe >= 0 && w.Monsters[foe].Alive && Dist(w.Monsters[foe]) < 22 * M.R + 60 * small) return true; away = -1; }

        /* whoever has won a quarrel comes for the hero next: on Easy and Normal it eats first, on Hard often, on Brutal nearly always at once */
        if (Wish == Wish.Fight && foe >= 0 && foe != g.Hero.Id) { beat = foe; beatAt = t; }
        else if (beat >= 0 && Wish is Wish.Eat)
        {
            var o = w.Monsters[beat]; bool won = t - beatAt < 3 && hp > 0.4f && (!o.Alive || Hp(beat) < hp - 0.15f); beat = -1; var h = g.Hero;
            if (won && Skill.Wit > 0.5f && h.Alive && !h.Unseen(M) && h.R < 1.15f * M.R && !Taken(h) && w.Rng.Chance(1.6f * (Skill.Wit - 0.4f))) { Glory++; foe = h.Id; company = false; x = h.X; z = h.Z; rest = 0; quarrel = MathF.Max(quarrel, t + 40); until = t + 45 + Dist(h) / MathF.Max(0.1f, M.Speed); Become(Wish.Seek); return true; }
        }
        if (Wish == Wish.Fight)
        {
            /* two on it, or it is losing: away, while there is still something to save */
            var o = w.Monsters[foe]; int on = 0; foreach (var q in g.Minds) if (q != this && q.M.Alive && q.foe == M.Id && q.Wish == Wish.Fight && q.Dist(M) < 9 * MathF.Max(q.M.R, M.R)) on++; if (g.Hero.Alive && b.HurtBy(M.Id) == g.Hero.Id && w.Time - b.HurtAt(M.Id) < 4) on++;
            if (o.Alive && !b.Down(foe) && (on > 1 && hp < 0.75f || hp < LeaveAt && Hp(foe) > hp + 0.2f) && hp < 0.95f && ran < RunMost) { Left++; away = t + LeaveFor; quarrel = MathF.Max(quarrel, t + LeaveFor + 6); rest = MathF.Max(rest, away); Become(Wish.Flee); return true; }
            /* a quarrel among rivals has an end: standing beside each other they never let go, and were at it more than half of the time */
            if (Loose && foe != g.Hero.Id && o.Alive && !b.Down(foe) && t > until - QuarrelCut && ran < RunMost) { Left++; away = t + LeaveFor; quarrel = MathF.Max(quarrel, t + LeaveFor + QuarrelGap); rest = MathF.Max(rest, away); Become(Wish.Flee); return true; }
            company = false; return false;
        }
        if (Wish == Wish.Seek && company)
        {
            var o = w.Monsters[foe]; if (!o.Alive || o.Unseen(M) || t > until || o.R > 1.15f * M.R || hp < 0.5f) { company = false; Become(Wish.Eat); return false; }
            x = o.X; z = o.Z; if (Dist(o) < 7 * M.R + 12 * small) { company = false; Start(o, w); if (!Loose) until += 16; rest = 0; quarrel = until + 3; } return true;
        }
        if (Wish is not Wish.Eat || t < quarrel || !well || hp < 0.6f) return false;

        /* whose fight is it worth to join, or who is near enough to begin with? never the hero */
        Monster best = null; float bs = 0.15f; bool joins = false; foreach (var q in g.Minds)
        {
            var o = q.M; if (q == this || !o.Alive || o.Unseen(M) || b.Down(o.Id) || o.R > 1.12f * M.R || o.R < 0.6f * M.R) continue; float d = Dist(o); if (d > QuarrelFar * M.R + QuarrelRoom * small) continue;
            int foes = 0; foreach (var p in g.Minds) if (p != this && p != q && p.M.Alive && p.foe == o.Id && p.Wish == Wish.Fight) foes++; if (foes > 1) continue; bool busy = foes > 0 || q.Wish == Wish.Fight;
            float s = 0.6f + (busy ? 0.5f : 0) + 0.7f * (1 - Hp(o.Id)) + 0.4f * grudge[o.Id] - 0.6f * d / (QuarrelFar * M.R + QuarrelRoom * small) + 0.3f * w.Rng.Next(); if (s > bs) { bs = s; best = o; joins = busy; }
        }
        quarrel = t + 0.9f * w.Rng.Range(QuarrelMin, QuarrelMax); if (best == null) return false;
        foe = best.Id; if (joins) Joined++; else Quarrels++; company = true; x = best.X; z = best.Z; until = t + 12 + Dist(best) / MathF.Max(0.1f, M.Speed); Become(Wish.Seek); return true;
    }
}
