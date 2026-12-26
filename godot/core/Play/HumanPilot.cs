using System;
using Deepmaw.Core.Modes;

namespace Deepmaw.Core.Play;

/// <summary>
/// Plays a match as a person at the keyboard would, to find out where the game is stuck, boring or unfair (docs/PLAYTEST_PORT.md). Modes.Pilot tests balance and knows where all food lies; this one does not:
/// it goes for what is in front of its camera and not behind a house, turns round when it sees nothing, knows no way through the streets, reads the board now and then with its hands off the keys,
/// notices a raised claw late, then guards, steps aside or does nothing, and taps itself free.
/// </summary>
public sealed class HumanPilot
{
    public enum Doing { Eat, Search, Read, Fight, Flee, Unstick, Goal }
    public Doing Now { get; private set; } = Doing.Search;
    /// <summary>Counted for the report.</summary>
    public int Guards, Steps, Missed, Taps, Wedged;
    readonly Match g; readonly Rng rnd; readonly int[] near = new int[8192], skip = new int[8]; int skips, prey = -1, foe = -1, coreSeen;
    float look, eye, read, nextRead, think, turnTo, tries, wedge, gone, goneYaw, tapAt, biteAt, power, react, answer, guard, side = 1, ray, flee, lastX, lastZ, chaseFrom, chaseAt = 1e9f, quit = -1; bool wound, held, wasBare, had, flings; float takes = 1e9f;
    /// <summary>Set: it follows the sign to food as well (Lead); null: it does not look at it.</summary>
    public Lead Sign;
    /// <summary>He knows nothing: when he sees nothing to eat he goes on where he looks, into the sea as well, instead of back to the town.</summary>
    public bool Lost;
    /// <summary>The sign has once said "Houses" to one who can bite them: from then on it goes for houses as well.</summary>
    public bool Houses { get; private set; } int house = -1; float gnaw; readonly int[] doors = new int[64], bare = { -1, -1, -1, -1, -1, -1, -1, -1 }; int bares;
    public HumanPilot(Match m, uint seed) { g = m; rnd = new Rng(seed * 57 + 11); Array.Fill(skip, -1); nextRead = rnd.Range(12, 25); }

    public void Step(World w)
    {
        const float dt = World.Dt; var P = g.Hero; P.In = default; if (!P.Alive) return; bool lies = g.Brawl.Down(P.Id); if (lies && !Caught(P)) { held = false; return; }
        eye += Math.Clamp(Num.AngDiff(eye, P.Yaw), -2.5f * dt, 2.5f * dt); P.In.AimYaw = eye;   // the camera comes after the body

        /* caught: it takes a moment to understand, then the key is hammered */
        bool caught = Caught(P);
        if (caught) { if (!held) { held = true; tapAt = w.Time + rnd.Range(0.3f, 0.6f); } if (w.Time >= tapAt) { P.In.Bite = true; Taps++; tapAt = w.Time + rnd.Range(0.14f, 0.24f); } return; } held = false;

        Monster near_ = null; float fd = 1e9f; foreach (var q in g.Minds) if (q.M.Alive && !q.Hidden) { float d = Dist(P, q.M.X, q.M.Z); if (d < fd) { fd = d; near_ = q.M; } }
        float hp = g.Brawl.Health(P.Id);
        /* one that runs and does not get nearer in 15 seconds is let go for a while: it followed a rival of its own speed over 300 km of sea, without a meal */
        if (near_ != null && fd > 4 * P.R && g.Setup.Kind != ModeKind.Duel) { if (w.Time > chaseFrom + 15) { if (fd > 0.75f * chaseAt && w.Time < chaseFrom + 16) quit = w.Time + 25; chaseFrom = w.Time; chaseAt = fd; } if (w.Time < quit && near_.R < 1.3f * P.R) near_ = null; } else { chaseFrom = w.Time; chaseAt = fd; }
        if (near_ != null && fd < 14 * MathF.Max(P.R, near_.R) + 20 && g.Open && Fight(w, P, near_, fd, hp)) { Watch(w, P, dt); return; }
        if (w.Time > nextRead) { Now = Doing.Read; read = rnd.Range(0.6f, 1.8f); nextRead = w.Time + rnd.Range(18, 40); } if ((read -= dt) > 0) return;
        if (gone > 0) { gone -= dt; Now = Doing.Unstick; Head(P, goneYaw); return; }

        /* the board names a core, a bounty; the mark on the screen leads there in a straight line */
        if (g.Happenings?.Prize is { } p && p.Fits(P)) { Now = Doing.Goal; Head(P, MathF.Atan2(p.X - P.X, p.Z - P.Z)); P.In.Run = true; Watch(w, P, dt); return; }
        /* a duel, or a smaller one: it goes and looks for the rival */
        if (near_ != null && g.Open && hp > 0.6f && (g.Setup.Kind == ModeKind.Duel && near_.R < 1.15f * P.R && g.Elapsed > g.Setup.Truce + 25 || P.R > g.NeedToSwallow(near_.Id) * near_.R)) { Now = Doing.Goal; Head(P, MathF.Atan2(near_.X - P.X, near_.Z - P.Z)); P.In.Run = true; Watch(w, P, dt); return; }

        if (Sign != null) { if (!g.Wide || !Sign.Outward(w, P)) Sign.Step(w, P); if (Sign.On) { Houses |= Sign.What == "Houses" && P.R > 4; Now = Doing.Goal; Head(P, MathF.Atan2(Sign.X - P.X, Sign.Z - P.Z)); P.In.Run = true; Watch(w, P, dt); return; } }
        if (house >= 0) { var b = w.Town.Buildings[house]; if (b.Down > 0 || (gnaw -= dt) < 0 || Dist(P, b.X, b.Z) < 0.4f * P.R) { bare[bares++ % bare.Length] = house; house = -1; } else { Now = Doing.Eat; Head(P, MathF.Atan2(b.X - P.X, b.Z - P.Z)); P.In.Run = Dist(P, b.X, b.Z) > 4 * P.R + 2; Watch(w, P, dt); return; } }
        else if (Houses && P.R < 60 && prey < 0 && think <= 0.02f) { house = Door(w, P); gnaw = 9; }
        var F = w.Food; if (prey >= 0 && (!F.Alive[prey] || F.Want(prey) > P.MaxFood)) { prey = -1; think = rnd.Range(0.1f, 0.5f); } if (prey >= 0 && (tries += dt) > 8) { skip[skips++ % skip.Length] = prey; prey = -1; }
        if (prey < 0 && (think -= dt) <= 0) { prey = Seen(w, P); think = 0.4f; tries = 0; if (prey >= 0) Now = Doing.Eat; }
        if (prey >= 0) { float d = Dist(P, F.X[prey], F.Z[prey]); Head(P, MathF.Atan2(F.X[prey] - P.X, F.Z[prey] - P.Z)); P.In.Run = d > 4 * P.R + 2; Watch(w, P, dt); return; }
        /* nothing to eat in sight: a glance to the side, then on; from the edge back towards the town */
        if (Now != Doing.Search || (look -= dt) <= 0) { Now = Doing.Search; look = rnd.Range(1.5f, 4); turnTo = P.Yaw + rnd.Range(-1.6f, 1.6f); if (!Lost && w.Island.Inland(P.X, P.Z) < 4 * P.R && P.X * P.X + P.Z * P.Z < 9 * w.Island.R0 * w.Island.R0 /* not from the coast of another island */ && !(P.R > 40 && w.Isles is { Open: true }) /* a giant goes on over the sea */) turnTo = MathF.Atan2(-P.X, -P.Z) + rnd.Range(-0.5f, 0.5f); }
        Head(P, turnTo); P.In.Run = true; Watch(w, P, dt);
    }

    bool Caught(Monster P) { foreach (var q in g.Minds) if (g.Brawl.Seizes(q.M.Id, P.Id)) return true; return g.Brawl is Combat.Brawl b && b[P.Id] is { } me && (me.Holder >= 0 || me.Lock >= 0); }
    /// <summary>What the picture shows of food: in front, not too small to notice, no house before it. The nearest big thing wins, not the best one.</summary>
    int Seen(World w, Monster P)
    {
        var F = w.Food; int best = -1; float bs = 0, far = P.R < 11 ? 25 + 22 * P.R : MathF.Max(260, 14 * P.R); int n = F.Near(P.X, P.Z, far, near, 0.12f * P.R); if (n == 0 && P.R > 20) n = F.Near(P.X, P.Z, 60 * P.R, near, 0.12f * P.R);
        for (int k = 0; k < n; k++)
        {
            int f = near[k]; float s = F.Size[f]; if (F.Want(f) > P.MaxFood || s < 0.12f * P.R || F.Sunken(f, P.R) || Array.IndexOf(skip, f) >= 0) continue; float dx = F.X[f] - P.X, dz = F.Z[f] - P.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (s / (d + 3 * P.R) < 0.004f) continue;
            if (d > 3 * P.R && MathF.Abs(Num.AngDiff(eye, MathF.Atan2(dx, dz))) > 0.75f) continue; float v = s / (d + 2 * P.R) * rnd.Range(0.5f, 1); if (v <= bs) continue; if (d > 3 * P.R && g.Cover != null && g.Cover.Blocks(P.X, P.Y + 3.5f * P.R, P.Z, F.X[f], F.Y[f] + s, F.Z[f])) continue; bs = v; best = f;
        }
        return best;
    }

    /// <summary>The house that stands largest in the picture, in front of it.</summary>
    int Door(World w, Monster P)
    {
        if (w.Town == null) return -1; int n = w.Town.Near(P.X, P.Z, 8 * P.R + 40, doors), best = -1; float bs = 0; for (int k = 0; k < n; k++)
        {
            var b = w.Town.Buildings[doors[k]]; if (b.H <= 0.4f * P.R || b.Down > 0 || Array.IndexOf(bare, doors[k]) >= 0 || w.Breaking != null && w.Breaking.Houses.TryGetValue(doors[k], out var h) && h.Count < 8) continue;
            float d = Dist(P, b.X, b.Z); if (d > 3 * P.R && MathF.Abs(Num.AngDiff(eye, MathF.Atan2(b.X - P.X, b.Z - P.Z))) > 0.75f) continue; float v = MathF.Sqrt(b.W * b.D + b.H * b.H) / (d + 2 * P.R) * rnd.Range(0.5f, 1); if (v > bs) { bs = v; best = doors[k]; }
        }
        return best;
    }

    bool Fight(World w, Monster P, Monster o, float d, float hp)
    {
        const float dt = World.Dt; float at = MathF.Atan2(o.X - P.X, o.Z - P.Z), reach = Combat.Tuning.Reach(P.R, o.R), theirs = Combat.Tuning.Reach(o.R, P.R); if (foe != o.Id) { foe = o.Id; answer = 0; }
        if (flee > 0) flee -= dt; else if (o.R > 1.3f * P.R || hp < 0.25f && !g.Brawl.Down(o.Id) && rnd.Chance(1.2f * dt)) flee = rnd.Range(4, 9);
        if (flee > 0) { Now = Doing.Flee; Head(P, at + MathF.PI + 0.4f * side); P.In.Run = true; return true; }
        if (g.Brawl.Fighting(o.Id) is false && d > 8 * P.R + 10 && g.Setup.Kind != ModeKind.Duel) return false;
        Now = Doing.Fight; eye += Math.Clamp(Num.AngDiff(eye, at), -4 * dt, 4 * dt); P.In.AimYaw = eye;
        /* a claw goes up: seen after a while, or not at all */
        bool wind = g.Brawl.Winding(o.Id) && d < 1.4f * theirs; if (wind && !wound) { react = rnd.Range(0.25f, 0.5f); if (rnd.Chance(0.4f)) { react = 9; } } if (!wind && wound && react > 0) Missed++; wound = wind;
        if (wind && react > 0 && (react -= dt) <= 0) { if (rnd.Chance(0.65f)) { guard = rnd.Range(0.5f, 0.9f); Guards++; } else { answer = 0.5f; Steps++; if (rnd.Chance(0.5f)) side = -side; } }
        /* it keeps up its guard, or keeps away, until the blow has come: half a second and back in was right into the jaws of a big one */ if (wind && guard > 0) guard = MathF.Max(guard, 0.12f); if (wind && answer > 0) answer = MathF.Max(answer, 0.12f);
        if ((guard -= dt) > 0) { P.In.Guard = true; return true; }
        if ((answer -= dt) > 0) { Head(P, at + MathF.PI - 0.9f * side); P.In.Run = P.In.Guard = true; return true; } /* as the game teaches it: guard held, a step back and aside without turning its back */
        /* the other one has struck past it or into its guard: it has learned that this is the moment, and takes it three times in five; a guard held against it is answered with a leap */
        if (g.Brawl is Combat.Brawl rules && rules[o.Id] is { } it) { bool bare = it.Bare > 0; if (bare && !wasBare) takes = rnd.Chance(0.6f) ? w.Time + rnd.Range(0.15f, 0.35f) : 1e9f; wasBare = bare; if (bare && w.Time > takes && d < 1.1f * reach) { Head(P, at); P.In.Bite = true; takes = 1e9f; return true; } if (it.Braced && d < reach + 2 * P.R && P.Powers.Ready(Power.Dash) && rnd.Chance(0.8f * dt)) { Head(P, at); P.In.Dash = true; return true; } }
        /* DEEPMAW with the other one in its jaws: one time in three it flings it aside */
        if (P.Species == Species.Deepmaw && g.Brawl is Combat.Brawl jaws && jaws[P.Id] is { } own) { bool has = own.Attack == Combat.Attack.Chomp && own.Phase == Combat.Phase.Hold; if (has && !had) flings = rnd.Chance(0.35f); had = has; if (has && flings && own.PhaseU > 0.45f) { Head(P, at + 1.6f * side); P.In.Bite = true; return true; } }
        /* the powers it remembers, once in a while */
        if ((power -= dt) <= 0) { power = rnd.Range(1.5f, 5); if (d < reach && P.Powers.Ready(Power.Sweep)) P.In.Sweep = true; else if (d > 1.3f * reach && d < reach + 3 * P.R && P.Powers.Ready(Power.Dash)) P.In.Dash = true; else if (d > 1.2f * reach && P.Powers.Level(Power.Ray) > 0) ray = rnd.Range(0.8f, 2); }
        if ((ray -= dt) > 0) { P.In.Breath = true; P.In.AimYaw = eye + 0.08f * MathF.Sin(7 * w.Time); return true; }
        if (d > 0.7f * reach) { Head(P, at + 0.15f * side); P.In.Run = d > 3 * reach; } else Head(P, at, 0.15f);
        if (d < 1.15f * reach && w.Time > biteAt) { P.In.Bite = true; biteAt = w.Time + rnd.Range(0.3f, 0.8f); }
        return true;
    }

    /// <summary>It pushes and does not get on: after a second and a half it tries another way.</summary>
    void Watch(World w, Monster P, float dt)
    {
        float il = MathF.Sqrt(P.In.MoveX * P.In.MoveX + P.In.MoveZ * P.In.MoveZ), went = MathF.Sqrt((P.X - lastX) * (P.X - lastX) + (P.Z - lastZ) * (P.Z - lastZ)); lastX = P.X; lastZ = P.Z; if (il < 0.5f || P.RootedFor > 0 || went > 0.2f * P.Speed * dt) { wedge = MathF.Max(0, wedge - 2 * dt); return; }
        if ((wedge += dt) < 1.5f) return; wedge = 0; Wedged++; gone = rnd.Range(0.8f, 2); goneYaw = P.Yaw + (rnd.Chance(0.5f) ? 1 : -1) * rnd.Range(1.2f, 2.6f); if (prey >= 0) { skip[skips++ % skip.Length] = prey; prey = -1; }
    }
    static float Dist(Monster P, float x, float z) => MathF.Sqrt((P.X - x) * (P.X - x) + (P.Z - z) * (P.Z - z));
    static void Head(Monster P, float yaw, float k = 1) { P.In.MoveX = k * MathF.Sin(yaw); P.In.MoveZ = k * MathF.Cos(yaw); }
}
