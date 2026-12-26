using System;
namespace Deepmaw.Core.Story;

/// <summary>Plays a chapter through nothing but the hero's commands, for tests and balance. Skill 0.3 is a newcomer: it takes the wrong things, looks away for a while and sees a claw going up late; 0.9 is very good.</summary>
public sealed class StoryPilot
{
    readonly StoryRun g; readonly float skill; readonly Rng rnd; readonly int[] near = new int[512]; int prey = -1; float until, stuck, idle, dodge, dx0, dz0; readonly int[] skip = new int[6]; int skips;
    /// <summary>friend: plays the friend instead of the hero</summary>
    readonly bool friend; /* a guest's own body has no step before */ float wasX, wasZ; public StoryPilot(StoryRun run, float skill, uint seed, bool friend = false) { this.friend = friend; g = run; this.skill = skill; rnd = new Rng(seed * 131 + 7); }
    public string Say => $"prey {prey} gun {gun} hide {hideFor:F1} free {free:F1} wedged {wedged:F1} way {way.Count}@{step} idle {idle:F1} in {g.Hero.In.MoveX:F2},{g.Hero.In.MoveZ:F2} next {(g.Next(out float a, out float b) ? $"{a:F0},{b:F0}" : "-")}";
    public void Step(World w)
    {
        var m = friend ? g.Friend : g.Hero; if (m == null) return; m.In.Breath = false; if (!g.Playing || m.Downed > 0) { m.In = default; return; } var F = w.Food; m.In.Run = false; if ((idle -= World.Dt) > 0) { m.In.MoveX = m.In.MoveZ = 0; return; }
        if (g.Match is { } three) { if (g.Heavens is { Last: false } sky && m.R >= sky.ForSun && w.Fights[m.Id].Down <= 0) { var (sx, sz) = sky.Due(m); Head(m, sx, sz); m.In.Run = true; return; } (match ??= new Modes.Pilot(three, skill, w.Setup.Seed, m)).Step(w); if (three.Ending != Modes.Ending.None) { lead.Step(w, m); if (lead.On) { Head(m, lead.X, lead.Z); m.In.Run = true; } } return; } if (g.Abyss is { } sea) { Sea(w, m, sea); return; } if (g.Reactor is { } core) { Duel(w, m, core.Boss, core.Phase >= 3 && core.Lying && !core.Melting ? core.LyingFor : 0, !core.Melting && !core.Dead); return; }
        if (g.Town != null) { if (free > 0) { free -= World.Dt; var (nx, nz) = g.Net.At(Around(w, m, m.X, m.Z, true)); if (free > 0.02f) { nx = g.Net.X(g.Net.Column(m.X)); nz = g.Net.Z(g.Net.Row(m.Z)); } Head(m, nx, nz); return; } wedged = m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ > 0.1f && MathF.Abs(m.X - (friend ? wasX : m.PrevX)) + MathF.Abs(m.Z - (friend ? wasZ : m.PrevZ)) < 0.15f * m.Speed * World.Dt ? wedged + World.Dt : 0; wasX = m.X; wasZ = m.Z; if (wedged > 0.8f + 0.35f * MathF.Max(0, m.R - 3) /* a heavy body needs its time to turn */) { wedged = 0; free = g.Hospital != null && g.Hospital.Inside(m.X, m.Z, 6) ? 0.35f : 1.5f; again = inAgain = 0; after = -1; if (prey >= 0) skip[skips++ % skip.Length] = prey; prey = -1; return; } if (g.Police != null && Town(w, m)) return; if (g.Army != null && War(w, m)) return; if (g.Hospital != null && Wards(w, m)) return; }
        if (g.Army != null && prey >= 0 && w.Town.Blocks(m.X, m.Y + 1.5f * m.R, m.Z, F.X[prey], F.Y[prey] + 1, F.Z[prey])) { skip[skips++ % skip.Length] = prey; prey = -1; }   /* behind a house: not worth the way */
        /* the big fish: into the shallows, a newcomer later than a good one; and people are there to be frightened */
        if (g.Shore.Big >= 0 && !g.Shore.Escaped && !g.Shore.Hunted) { if (g.Chapter.Id == "spawn" && g.Next(out float bx, out float bz)) { Head(m, bx, bz); return; } } else if (g.Shore.Big >= 0 && !g.Shore.Escaped) { if (g.Shore.BigFor > 1 + 7 * (1 - skill)) { float dep = -w.Island.HeightAt(m.X, m.Z); if (dep > 0.8f * ShoreLife.Shallow) { Head(m, 0, 0); m.In.Run = true; return; } if (g.Shore.BigFor < ShoreLife.BigStays && prey >= 0 && w.Island.HeightAt(F.X[prey], F.Z[prey]) < -0.8f * ShoreLife.Shallow) prey = -1; } }
        if (g.Chapter.Id == "beach" && !g.Met(3) && (g.Met(2) || rnd.Chance(0.002f) || scares > 0)) { if (scares <= 0) scares = 6; scares -= World.Dt; int b = -1; float bd = 1e9f; for (int i = 0; i < g.Shore.Count; i++) { int f = g.Shore.Index(i); if (!F.Alive[f] || (Shore.TribeOf(F.Kind[f]) & Tribe.Person) == 0 || g.Shore.Has(i)) continue; float ex = F.X[f] - m.X, ez = F.Z[f] - m.Z, e = ex * ex + ez * ez; if (e < bd) { bd = e; b = f; } } if (b >= 0) { m.In.Run = true; Head(m, F.X[b], F.Z[b]); return; } }
        /* something raises its claws: out of the way, if it notices */
        if (dodge <= 0) foreach (int f in g.Shore.Winding) { float ax = m.X - F.X[f], az = m.Z - F.Z[f], a = MathF.Sqrt(ax * ax + az * az) + 1e-3f; if (a < 1.2f * F.Size[f] + m.R && rnd.Chance(skill * 0.12f)) { dodge = 0.7f; dx0 = ax / a; dz0 = az / a; } }
        if (dodge > 0) { dodge -= World.Dt; m.In.MoveX = dx0; m.In.MoveZ = dz0; m.In.Run = true; return; }
        if (prey >= 0 && (!F.Alive[prey] || F.Want(prey) > m.MaxFood)) { prey = -1; if (rnd.Chance(0.35f * (1 - skill))) { idle = rnd.Range(0.2f, 1.6f); return; } }
        if (prey < 0 || w.Time > until) { prey = Pick(w, m); until = w.Time + 5; stuck = 0; }
        if (prey < 0 && g.Town != null) { var (tx, tz) = g.Net.At(Around(w, m, m.X, m.Z, true)); Head(m, tx, tz); return; } if (prey < 0) { float c = MathF.Atan2(m.Z, m.X) + 0.05f, d = w.Island.CoastAt(c) - 6; Head(m, MathF.Cos(c) * d, MathF.Sin(c) * d); return; }   // nothing here: along the beach
        float x = F.X[prey] - m.X, z = F.Z[prey] - m.Z, q = MathF.Sqrt(x * x + z * z); if (q < 1.2f * m.R + 0.3f && (stuck += World.Dt) > 1.5f) { skip[skips++ % skip.Length] = prey; prey = -1; stuck = 0; return; } m.In.Run = q > 4 * m.R + 1; if (g.Town != null && g.Fort is not { } && Shut(w, m, F.X[prey], F.Z[prey])) { Way(w, m, F.X[prey], F.Z[prey]); return; } Head(m, F.X[prey], F.Z[prey]);
    }
    // ------------------------------------------------------------------ chapters 8 and 9: a fight of giants
    float scares; Modes.Pilot match; readonly Play.Lead lead = new(); float seenOpen = -1, still, jam, jamYaw, guard, back, ray_, powerAt, tapAt, feed, brave; bool wound, atomic;
    /// <summary>At the other one, jaws first, now and then a power; a raised claw is answered late or not at all; hurt, it goes away and eats. open: seconds it still lies there with its reactor bare.</summary>
    void Duel(World w, Monster m, Monster o, float open, bool on)
    {
        var b = w.Fights; var a = b[m.Id]; var v = b[o.Id]; float dt = World.Dt, dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, at = MathF.Atan2(dx, dz), reach = Combat.Tuning.Reach(m.R, o.R); m.In.AimYaw = at; m.In.AimPitch = Combat.RayAim.Pitch(m, d, o.Y + 0.7f * o.R); m.In.Guard = m.In.Breath = false;
        if (a.Holder >= 0 || a.Lock >= 0) { if (w.Time >= tapAt) { m.In.Bite = true; tapAt = w.Time + rnd.Range(0.13f, 0.24f) * (1.2f - 0.3f * skill); } return; }
        if (!on) { m.In.Run = true; if (d < 9 * o.R) Head(m, m.X - dx, m.Z - dz); else Meal(w, m); return; }
        if (a.Charge >= 0) return; if (open > 0) { feed = 0; if (seenOpen < 0) seenOpen = rnd.Range(0.3f, 0.6f + 2.4f * (1 - skill)); if ((seenOpen -= dt) > 0) return; seenOpen = 0; if (b.CanAtomic(a) && d < 6 * m.R) { if (MathF.Abs(Num.AngDiff(m.Yaw, at)) < 0.25f) m.In.Atomic = true; else Head(m, o.X, o.Z); return; } if (d > 5 * m.R) { m.In.Run = true; Head(m, o.X, o.Z); return; } }
        if (open <= 0) seenOpen = -1; if (v.Charge >= 0) { if (d < 4 * m.R || skill > 0.5f && b.CanDash(a)) { m.In.Run = true; Head(m, o.X, o.Z); if (d < Combat.Tuning.DashReach(m.R, o.R) && b.CanDash(a) && MathF.Abs(Num.AngDiff(m.Yaw, at)) < 0.4f) m.In.Dash = true; if (d < reach) m.In.Bite = true; } else { m.In.Run = true; Head(m, m.X + dz, m.Z - dx); } return; }
        if (feed <= 0 && (brave -= dt) < 0 && a.Health < 0.22f + 0.2f * skill && v.Down <= 0) { feed = 14; brave = 20; /* then back to it, healed or not */ } if (feed > 0) { feed -= dt; if (a.Health > 0.8f) feed = 0; m.In.Run = true; if (d < 7 * o.R) { Head(m, m.X - dx + 0.7f * dz, m.Z - dz - 0.7f * dx); return; } Meal(w, m); return; }
        if (jam > 0) { jam -= dt; m.In.Run = true; m.In.MoveX = MathF.Sin(jamYaw); m.In.MoveZ = MathF.Cos(jamYaw); if (w.Tick % 30 == 0) m.In.Bite = true; return; } still = d > 1.3f * reach && ray_ <= 0 && MathF.Abs(m.X - m.PrevX) + MathF.Abs(m.Z - m.PrevZ) < 0.15f * m.Speed * dt ? still + dt : 0; if (still > 0.7f) { still = 0; jam = rnd.Range(0.8f, 2); jamYaw = at + (rnd.Chance(0.5f) ? 1 : -1) * rnd.Range(0.9f, 1.9f); }
        bool wind = v.Winding && d < 1.5f * reach; if (wind && !wound && rnd.Chance(0.25f + 0.6f * skill)) { if (rnd.Chance(0.6f)) guard = 0.7f; else back = 0.5f; } wound = wind; if ((guard -= dt) > 0) { m.In.Guard = true; return; } if ((back -= dt) > 0) { Head(m, m.X - dx, m.Z - dz); return; }
        if (ray_ > 0) { ray_ -= dt; m.In.Breath = true; return; } if (w.Time > powerAt) { powerAt = w.Time + rnd.Range(1.5f, 4) * (1.4f - skill); if (d < 1.5f * reach && rnd.Chance(0.5f)) { if (rnd.Chance(0.5f)) m.In.Sweep = true; else m.In.Stomp = true; } else if (d > 1.6f * reach && d < Combat.Tuning.DashReach(m.R, o.R) && b.CanDash(a)) m.In.Dash = true; else if (d > 1.8f * reach && a.Heat > 0.5f && d < 9 * m.R) { ray_ = 1.4f; return; } }
        m.In.Run = d > 1.5f * reach; if (d > 0.8f * reach) Head(m, o.X, o.Z); else { m.In.MoveX = m.In.MoveZ = 0; } if (d < 1.02f * reach && MathF.Abs(Num.AngDiff(m.Yaw, at)) < 0.6f && rnd.Chance(0.05f + 0.2f * skill)) m.In.Bite = true;
    }
    /// <summary>The next house or whatever else fills the mouth.</summary>
    void Meal(World w, Monster m) { var F = w.Food; if (prey >= 0 && (!F.Alive[prey] || F.Want(prey) > m.MaxFood) || w.Time > until) prey = -1; if (prey < 0) { prey = Pick(w, m); until = w.Time + 5; } if (prey >= 0) Head(m, F.X[prey], F.Z[prey]); else Head(m, 0, 0); }
    // ------------------------------------------------------------------ chapter 7: under water
    int boat = -1; float ram, rise, boatFor, listen, heal;
    /// <summary>Out to deep water, down, under a boat, up through it; still while the sonar pings; down at once when the machine comes.</summary>
    void Sea(World w, Monster m, Abyss a)
    {
        var F = w.Food; m.In.Down = m.In.Jump = false; m.In.Run = true; float deep = MathF.Min(88, (boat >= 0 ? 1.9f : 2.6f) * m.R), bed = -w.Island.HeightAt(m.X, m.Z), off = MathF.Atan2(m.Z, m.X); bool danger = a.Hunted && a.Far(m) < 260;
        if (m.Air) { if (boat >= 0) Head(m, F.X[boat], F.Z[boat]); return; }
        if (m.Health < 0.4f) heal = 8; heal -= World.Dt;
        if (bed < deep) { if (bed > 1.5f * m.R) m.In.Down = true; Head(m, m.X + MathF.Cos(off) * 50, m.Z + MathF.Sin(off) * 50); return; }
        if (rise > 0) { rise -= World.Dt; m.In.Jump = true; if (boat >= 0 && F.Alive[boat]) Head(m, F.X[boat], F.Z[boat]); if (boat < 0 || !F.Alive[boat]) rise = 0; return; }
        m.In.Down = true; if (m.Hidden && a.Mood != Hunting.Patrol && a.Far(m) < 1.6f * (m.R + a.Proto.R)) { if (a.Rams == 0 && a.Proto.Depth > 0.6f * a.Proto.R && a.Far(m) < 0.6f * a.Proto.R && rnd.Chance(0.01f * skill)) { boat = -1; m.In.Down = false; m.In.Jump = true; ram = 3; return; } if (ram > 0) { ram -= World.Dt; m.In.Down = false; m.In.Jump = true; Head(m, a.Proto.X, a.Proto.Z); return; } float ux = m.X - a.Proto.X, uz = m.Z - a.Proto.Z, away = MathF.Atan2(ux, uz); if (w.Island.Inland(m.X + ux, m.Z + uz) > -300) away = MathF.Atan2(MathF.Cos(off), MathF.Sin(off)); boat = -1; Head(m, m.X + MathF.Sin(away) * 50, m.Z + MathF.Cos(away) * 50); return; } ram = 0; if (heal > 0 || danger && !m.Hidden) { float x = m.X - a.Proto.X, z = m.Z - a.Proto.Z, c = x * MathF.Cos(off) + z * MathF.Sin(off); if (a.Far(m) > 300) { m.In.MoveX = m.In.MoveZ = 0; return; } float gx = x, gz = z; if (w.Island.Inland(m.X + x, m.Z + z) > -330) { float s = MathF.Sign(x * -MathF.Sin(off) + z * MathF.Cos(off)); gx = -MathF.Sin(off) * s + 0.3f * MathF.Cos(off); gz = MathF.Cos(off) * s + 0.3f * MathF.Sin(off); } Head(m, m.X + gx * 10, m.Z + gz * 10); return; }
        /* the next ping: a good player keeps still, a newcomer often forgets */
        if (a.Mood == Hunting.Search && a.Far(m) < 6 * a.Proto.R && (listen -= World.Dt) <= 0) { listen = 1.2f; if (rnd.Chance(0.25f + 0.6f * skill)) idle = 1.1f; if (idle > 0) { m.In.MoveX = m.In.MoveZ = 0; return; } }
        if (boat >= 0 && (!F.Alive[boat] || (boatFor -= World.Dt) < 0)) { boat = -1; if (rnd.Chance(0.5f * (1 - skill))) { idle = rnd.Range(0.3f, 2); return; } }
        if (boat < 0) { boat = a.Prey(m.X, m.Z, rnd.Chance(skill)); boatFor = 30; if (boat < 0) return; }
        float dx = F.X[boat] - m.X, dz = F.Z[boat] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); Head(m, F.X[boat], F.Z[boat]); if (m.Hidden && d < (0.7f + 0.9f * (1 - skill) * rnd.Next()) * m.R && !(danger && a.Far(m) < 120)) rise = 4;
    }
    // ------------------------------------------------------------------ chapter 3: streets and police
    readonly System.Collections.Generic.List<int> way = new(64); int step; float again, free, wedged, gx, gz, flee, seenAt = -9; bool leaving;
    bool Shut(World w, Monster m, float x, float z) => g.Town.Blocks(m.X, m.Y + 1, m.Z, x, m.Y + 1, z);
    /// <summary>Along the streets to a point.</summary>
    void Way(World w, Monster m, float x, float z)
    {
        if (g.Fort is { } base_) { if (base_.Inside(m.X, m.Z, hideFor > 0 ? 6 : 4)) { if (!base_.Inside(x, z, 4)) { var (u, v) = base_.In(m.X, m.Z); (x, z) = base_.At(MathF.Abs(u) > base_.HalfU - 12 ? MathF.Sign(u) * (base_.HalfU + 9) : 0, base_.HalfV + 40); } Head(m, x, z); return; } if (hideFor > 0 && base_.Inside(m.X, m.Z, 40) && base_.In(m.X, m.Z) is { V: var v0 } && v0 < base_.HalfV + 6) { var (ex, ez) = base_.At(MathF.Sign(base_.In(m.X, m.Z).U) * (base_.HalfU + 9), base_.HalfV + 40); Head(m, ex, ez); return; } if (base_.Inside(x, z, 4) && base_.Inside(m.X, m.Z, 60)) { Head(m, x, z); return; } }
        if (g.Hospital is { } H)
        {
            bool here = H.Inside(m.X, m.Z, 14), there = H.Inside(x, z, 14); if (here || there)
            {
                if (!here && MathF.Abs(m.X - H.Lot.X) + MathF.Abs(m.Z - H.Lot.Z) > 90) { (x, z) = H.Of(0, -H.Lot.Front); }
                else { if (w.Time > inAgain || MathF.Abs(x - ix) + MathF.Abs(z - iz) > 3) { inAgain = w.Time + 1.5f; ix = x; iz = z; H.Path(m.X, m.Z, x, z, rooms); at = 0; } while (at + 1 < rooms.Count && MathF.Abs(rooms[at].X - m.X) + MathF.Abs(rooms[at].Z - m.Z) < 1.6f + 0.4f * m.R) at++; Head(m, rooms[at].X, rooms[at].Z); return; }
            }
        }
        if (w.Time > again || MathF.Abs(x - gx) + MathF.Abs(z - gz) > 20) { again = w.Time + 4; gx = x; gz = z; g.Net.Route(m.X, m.Z, x, z, way); step = 0; if (way.Count > 1) { var (ax, az) = g.Net.At(way[0]); var (bx, bz) = g.Net.At(way[1]); if ((bx - ax) * (m.X - ax) + (bz - az) * (m.Z - az) > 0 && !Shut(w, m, bx, bz)) step = 1; } }
        if (step >= way.Count) { Head(m, x, z); return; } var (tx, tz) = g.Net.At(way[step]); if (MathF.Abs(tx - m.X) + MathF.Abs(tz - m.Z) < 4 + m.R) step++; Head(m, tx, tz);
    }
    /// <summary>A crossing next to this place that nobody who hunts it can see; or simply the next one.</summary>
    int Around(World w, Monster m, float x, float z, bool any)
    {
        var net = g.Net; int i0 = net.Column(m.X), j0 = net.Row(m.Z), best = g.Net.NodeAt(i0, j0); float bs = -1e9f;
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
            {
                if (!net.Open(i0 + i, j0 + j) || i == 0 && j == 0) continue; float px = net.X(i0 + i), pz = net.Z(j0 + j), s = any ? rnd.Range(0, 60) : 0; s -= 0.35f * (MathF.Abs(px - m.X) + MathF.Abs(pz - m.Z));
                if (!any) { s += 0.4f * MathF.Min(260, MathF.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z))); if (g.Police != null) foreach (var c in g.Police.Fleet) foreach (var o in c.Crew) if (o.Food >= 0) { float d = MathF.Sqrt((px - o.X) * (px - o.X) + (pz - o.Z) * (pz - o.Z)); s += MathF.Min(0.5f * d, 40); if (!g.Town.Blocks(o.X, m.Y + 1.4f, o.Z, px, m.Y + 1, pz)) s -= 40; if ((px - m.X) * (o.X - m.X) + (pz - m.Z) * (o.Z - m.Z) > 0 && MathF.Abs(o.X - m.X) + MathF.Abs(o.Z - m.Z) < 60) s -= 60; } }
                if (s > bs) { bs = s; best = g.Net.NodeAt(i0 + i, j0 + j); }
            }
        return best;
    }
    readonly System.Collections.Generic.List<(float X, float Z)> rooms = new(16); int at, after = -1; float ix, iz, inAgain, afterUntil;
    /// <summary>In the hospital: somebody a goal still asks for, or where the next ones come down the stairs.</summary>
    bool Wards(World w, Monster m)
    {
        var H = g.Hospital; if (H.Empty) return false; if (after >= 0 && (after >= H.People.Count || H.People[after].Gone || w.Time > afterUntil)) { after = -1; if (rnd.Chance(0.3f * (1 - skill))) { idle = rnd.Range(0.2f, 1.2f); return true; } }
        if (after < 0) { float bs = 1e9f; for (int i = 0; i < H.People.Count; i++) { var n = H.People[i]; if (n.Gone || !g.Wanted(w.Food.Kind[n.Food])) continue; bool within = H.Inside(n.X, n.Z, 1); float d = MathF.Sqrt((n.X - m.X) * (n.X - m.X) + (n.Z - m.Z) * (n.Z - m.Z)); if (!within && d > 45) continue; if (H.Blocks(m.X, m.Y + 1, m.Z, n.X, m.Y + 1, n.Z)) d = 1.4f * d + 12; d /= rnd.Range(skill, 1); if (d < bs) { bs = d; after = i; } } afterUntil = w.Time + 8; }
        if (after >= 0) { var n = H.People[after]; m.In.Run = true; if (H.Blocks(m.X, m.Y + 1, m.Z, n.X, m.Y + 1, n.Z)) Way(w, m, n.X, n.Z); else Head(m, n.X, n.Z); return true; }
        if (H.Within + H.Above == 0) return false; var (x, z) = H.StairsAt; if (MathF.Abs(x - m.X) + MathF.Abs(z - m.Z) > 5) Way(w, m, x, z); return true;
    }
    float hideFor, soonAt, armsAt, rayFor, rayYaw; int gun = -1;
    /// <summary>What a player does with the other keys: the ray at a machine or a building in reach, the tail when they are close, and now and then it goes for a tank to eat it.</summary>
    void Arms(World w, Monster m)
    {
        if (w.Fights?[m.Id] is not { } f) return; if (rayFor > 0) { rayFor -= World.Dt; m.In.Breath = true; m.In.AimYaw = rayYaw; m.In.AimPitch = -0.05f; } if (w.Time < armsAt) return; armsAt = w.Time + rnd.Range(0.6f, 2.4f) * (1.3f - skill); gun = -1; float bd = 110 + 5 * m.R, fx = 0, fz = 0; int close = 0; bool any = false;
        foreach (var v in w.Troops.Units) { if (!v.Live || v.Falling >= 0 || v.Kind is Combat.Unit.Patrol or Combat.Unit.Eye) continue; float d = MathF.Sqrt((v.X - m.X) * (v.X - m.X) + (v.Z - m.Z) * (v.Z - m.Z)); if (d < 2.6f * m.R && !v.Flies) close++; if (d < bd && (v.Food >= 0 || f.RayLevel > 0) && (d < 45 || !Shut(w, m, v.X, v.Z))) { bd = d; any = true; fx = v.X; fz = v.Z; gun = !v.Flies && d < 60 + 2 * m.R && !Shut(w, m, v.X, v.Z) && rnd.Chance(0.3f + 0.6f * skill) ? v.Food : -1; } }
        if (close > 0 && rnd.Chance(skill)) m.In.Sweep = true; if (!any && g.Fort is { Chase: false } && g.Next(out float x, out float z, m)) { any = MathF.Abs(x - m.X) + MathF.Abs(z - m.Z) < 9 * m.R; fx = x; fz = z; } if (any && f.RayLevel > 0 && f.Heat > 0.5f && rnd.Chance(0.35f + 0.6f * skill)) { rayFor = 1.2f; rayYaw = MathF.Atan2(fx - m.X, fz - m.Z) + rnd.Range(-0.25f, 0.25f) * (1 - skill); }
    }
    /// <summary>Chapters 5 and 6: hurt, it leaves and eats elsewhere; otherwise to the next thing to break, with a meal on the way.</summary>
    bool War(World w, Monster m)
    {
        var A = g.Army; if (m.Health < 0.25f + 0.2f * skill && hideFor <= 0) { hideFor = 9; goal = Around(w, m, A.Lx, A.Lz, false); again = 0; if (g.Fort is { } f0 && f0.Inside(g.Net.At(goal).X, g.Net.At(goal).Z, 8)) { var (gx0, gz0) = f0.At(0, f0.HalfV + 110); goal = g.Net.NodeAt(g.Net.Column(gx0), g.Net.Row(gz0)); } }
        if (hideFor > 0 && g.Fort is not { Chase: true }) { hideFor -= World.Dt; if (m.Health > 0.75f) hideFor = 0; var (hx, hz) = g.Net.At(goal); m.In.Run = true; if (MathF.Abs(hx - m.X) + MathF.Abs(hz - m.Z) < 6 + m.R) { goal = Around(w, m, A.Lx, A.Lz, false); again = 0; } Way(w, m, hx, hz); return true; }
        if (g.Fort is { Chase: true } fo) { var (sx, sz) = fo.SeaFor(m); m.In.Run = true; if (Shut(w, m, sx, sz) && w.Island.Inland(m.X, m.Z) > 60) Way(w, m, sx, sz); else Head(m, sx, sz); return true; } Arms(w, m); if (gun >= 0 && w.Food.Alive[gun] && w.Food.Size[gun] <= m.MaxFood) { m.In.Run = true; Head(m, w.Food.X[gun], w.Food.Z[gun]); return true; } if (!g.Next(out float x, out float z, m)) return false; float d = MathF.Sqrt((x - m.X) * (x - m.X) + (z - m.Z) * (z - m.Z)); if (g.Fort is { } fort && prey >= 0 && w.Food.Alive[prey] && (FoodKind)w.Food.Kind[prey] == FoodKind.Debris && w.Food.Size[prey] < m.MaxFood) return false; if (prey >= 0 && d > 14 && w.Food.Alive[prey] && MathF.Abs(w.Food.X[prey] - m.X) + MathF.Abs(w.Food.Z[prey] - m.Z) < 12 + 3 * m.R || d > 14 && (g.Fort == null || m.R < 12) && w.Time > soonAt && (soonAt = w.Time + rnd.Range(1.5f, 5) * (1.4f - skill)) > 0) return false;
        m.In.Run = true; if (d < (g.Fort != null ? 60 : 14) + 2 * m.R && (g.Fort != null || !Shut(w, m, x, z))) { if (d < 3) { x = m.X + MathF.Sin(m.Yaw) * 9; z = m.Z + MathF.Cos(m.Yaw) * 9; } Head(m, x, z); if (w.Tick % 40 == 0) m.In.Bite = true; } else Way(w, m, x, z); return true;
    }
    int goal = -1;
    bool Town(World w, Monster m)
    {
        var P = g.Police; bool rest = g.OnlyShake; if (rest) { leaving = true; } else leaving = false; bool big = m.R > 1.35f && m.Health > 0.55f;   // officers are food now
        if (P.Eyes && !big && flee <= 0 && w.Time - seenAt > 1.5f) { seenAt = w.Time; if (P.Noticed >= 1 || rnd.Chance(skill)) { flee = rnd.Range(5, 9); goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } } if (m.Health < 0.4f && flee <= 0 && P.Heat > 0.3f) { flee = 8; goal = Around(w, m, P.Lx, P.Lz, false); again = 0; }
        if (flee > 0) { flee -= World.Dt; var (x, z) = P.At(goal); m.In.Run = true; if (MathF.Abs(x - m.X) + MathF.Abs(z - m.Z) < 6 + m.R) { if (P.Eyes || m.Health < 0.7f && P.Heat > 0.3f) { goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } else flee = 0; } Way(w, m, x, z); return true; }
        if (!leaving || P.Heat <= 0) return false; if (goal < 0 || w.Time > until) { until = w.Time + 6; goal = Around(w, m, P.Lx, P.Lz, false); again = 0; } var (gx1, gz1) = P.At(goal); m.In.Run = true; Way(w, m, gx1, gz1); return true;
    }
    void Head(Monster m, float x, float z) { if (g.Fort is { } f) f.Round(m, 0.5f * m.R + 2, ref x, ref z); float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; m.In.MoveX = dx / d; m.In.MoveZ = dz / d; }
    int Pick(World w, Monster m)
    {
        var F = w.Food; int best = -1; float bs = 0;
        foreach (float r in new[] { 8 + 10 * m.R, 30 + 20 * m.R, 110 })
        {
            int n = F.Near(m.X, m.Z, r, near); for (int k = 0; k < n; k++)
            {
                int f = near[k]; float s = F.Size[f]; bool wanted = g.Wanted(F.Kind[f]); if (F.Want(f) > 0.97f * m.MaxFood || s < (wanted ? 0.06f : 0.15f) * m.R || Array.IndexOf(skip, f) >= 0) continue; float dx = F.X[f] - m.X, dz = F.Z[f] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
                float v = (MathF.Pow(F.Mass[f] / m.Mass, 0.55f) + (wanted ? 0.35f : 0)) / (d + 3 * m.R + 0.3f) * rnd.Range(skill, 1); if (v > bs) { bs = v; best = f; }
            }
            if (best >= 0) return best;
        }
        return best;
    }
}
