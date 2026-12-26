using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Modes;

/// <summary>Something the player should be told. Words belong to the interface; the rules only say what happened, to whom, and one number.</summary>
public enum News { FightingOpen, Down, Swallowed, Grudge, Revenge, Ambush, CoreLies, CoreEaten, CoreCold, Bounty, BountyPaid, BountyLost, Dare, DareDone, DareLost, Spotted, Lost, Lured, Rescue, End, /* on foot together: somebody is helped up, or was not in time */ Up, Died, /* another rival comes out of the sea */ Arrives, /* the player has swallowed the last of them, and goes on */ Alone }
public readonly record struct Notice(float At, News What, int Who, int Whom, float Value);

/// <summary>One match of Duel, Feast or Free Play: who starts where, when fighting opens, who swallows whom, and how it ends (web: Game.resetSession and checkEnd in js/game.js). Survival is in Survival.cs.</summary>
public sealed class Match : ISystem
{
    /// <summary>A monster swallows another that is this much smaller.</summary>
    public const float Swallow = Growth.Swallow;
    /// <summary>In a duel every fall makes the loser easier to swallow: 1.3 standing, then 1.15, 1.0 and so on when it lies there. One mistake does not end the match, and it cannot go on for ever either
    /// (the web version kept 1.3 for ever: a beaten rival ran about until the clock was out).</summary>
    public const float FallStep = 0.15f, FallLeast = 0.7f, DownSwallow = 1.12f;
    /// <summary>In a duel the first fall does not make anybody easier to swallow: 63 of 100 losers were gone with their first, and getting up again meant nothing. How many times the player's size a rival can graze itself up to there: half of the duels at R 8 and R 20 were over before the first blow.</summary>
    public const int DuelSpared = 1; public const float DuelAhead = 1.1f;
    /// <summary>The player who lies there in the wide world can be swallowed by one of its own size: a fall is the danger of the way.</summary>
    public const float WideSwallow = 1;
    /// <summary>How much faster the player grows in the wide world: half an hour is meant for the whole way.</summary>
    public const float WideGrowth = 1.35f;

    /// <summary>Seconds a duellist stays down longer for every fall it has had before, and the most: a beaten one that is felled from afar was up again before the winner came, up to fifteen times.</summary>
    public const float StayDown = 2.5f, StayMost = 10;

    public readonly World World; public readonly Setup Setup; public readonly IBrawl Brawl; public readonly ICover Cover;
    public Monster Hero { get; internal set; }
    /// <summary>A friend who plays along (story for two, chapter 9): only when both are swallowed it is lost.</summary>
    public Monster Second; /// <summary>the bigger one of the two who is there; alone the hero</summary>
    public Monster Big => Second is { Alive: true } f && (!Hero.Alive || f.R > Hero.R) ? f : Hero; public int Taken => Kills[Hero.Id] + (Second != null ? Kills[Second.Id] : 0);
    /// <summary>Two together: how often one of them was swallowed, and how often that may happen; it comes back behind the other one, smaller, after Back seconds.</summary>
    public int Lost { get; private set; } public int Lives = 3; public const float Back = 6; float away0, away1;
    /// <summary>here: the friend's PC is on the line</summary>
    public void Mates(float dt, bool here) { if (Second == null || Ending != Ending.None || Finale != null) return; if (here) { Return(Hero, Second, ref away0, dt); Return(Second, Hero, ref away1, dt); } if (Lost >= Lives) End(Ending.Lost); }
    void Return(Monster m, Monster o, ref float gone, float dt)
    {
        if (m.Alive || !o.Alive) { gone = 0; return; } if (gone == 0) Lost++; gone += dt; if (Lost >= Lives || gone < Back || o.Downed > 0) return; gone = 0;
        float r = MathF.Min(m.R, 0.7f * o.R), a = o.Yaw + MathF.PI, x = o.X + MathF.Sin(a) * (o.R + r) * 1.3f, z = o.Z + MathF.Cos(a) * (o.R + r) * 1.3f; m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = World.Isles?.Skies is { Out: true } ? 0 : MathF.Max(World.Island.HeightAt(x, z), -0.72f * r); m.Yaw = m.PrevYaw = o.Yaw; m.Vx = m.Vy = m.Vz = m.KnockX = m.KnockZ = m.RootedFor = 0; m.GuardYaw = float.NaN; m.MoveK = m.TurnK = m.Health = 1; m.Downed = 0; m.Air = false; m.In = default; m.Alive = true;
        if (Brawl is Combat.Brawl b) { b.Enter(m, b[m.Id].Skill, false); b[m.Id].Safe = 4; } Falls[m.Id] = 0; wasDown[m.Id] = false; Tell(News.Up, m.Id, -1, r);
    }
    /// <summary>The rivals were taken out by a cheat: nobody follows, and it is no victory.</summary>
    public bool Vacant;
    public readonly List<Mind> Minds = new(); public readonly List<Notice> Notices = new(64);
    public Happenings Happenings { get; private set; }
    /// <summary>Police and army, or null.</summary>
    public Combat.Army Army { get; }
    /// <summary>What hunts in the sea, or null.</summary>
    public Combat.Hunters Hunters { get; }
    public float Elapsed { get; internal set; }
    public float Left => Setup.Length > 0 ? MathF.Max(0, Setup.Length - Elapsed) : float.PositiveInfinity;
    public Ending Ending { get; private set; }
    public bool Open => Elapsed >= Setup.Truce;
    public float FoodAtStart { get; private set; }
    public float Devoured { get; internal set; }
    public readonly int[] Falls = new int[16], Kills = new int[16], /* who swallowed this one last, plus one; 0: nobody yet */ By = new int[16]; readonly int things; readonly bool[] wasDown = new bool[16]; bool told, alone; internal readonly bool menu; float sweep;

    /// <summary>Everybody comes ashore on both sides of the boulevard, where the town meets the sea. From anywhere on the coast most fights took place on the meadows and the city was only their backdrop.</summary>
    public static bool ByTown = true;
    /* hero: one who stands there already (story, chapter 9) */ public Match(World w, Setup s, IBrawl brawl, ICover cover = null, Monster hero = null)
    {
        menu = hero == null; World = w; Setup = s; Brawl = brawl; brawl.Open = Open; Cover = cover; var I = w.Island; float a0 = w.Rng.Range(0, Num.Tau); if (w.Town != null && ByTown) a0 = MathF.PI / 2 + w.Rng.Range(-0.12f, 0.12f) - (s.Rivals.Count > 0 ? 0.5f * MathF.Max(s.Apart, 16 * s.StartR) / I.CoastAt(MathF.PI / 2) : 0);
        bool given = hero != null; if (!given && s.StartStage > 0 && w.Isles is { Open: true }) hero = Late(w, s);
        giants = hero == null && s.Rivals.Count > 0 && 16 * s.StartR * (s.Rivals.Count + 1) > Num.Tau * I.CoastAt(a0) ? MathF.Max(I.CoastAt(a0), 2.3f * s.StartR / MathF.Sin(MathF.PI / (s.Rivals.Count + 1))) : 0;   /* a match that begins with giants (tests, pictures): the island has no room for them, they stood in each other and were flung apart; now they stand round it in the shallows */
        if (hero != null) a0 = MathF.Atan2(hero.Z, hero.X); Hero = hero ?? Place(s.Hero, a0, s.StartR); Hero.IsPlayer = true; Hero.Pace = s.Growth; Arm(Hero, s.Powers); if (menu && s.Kind is ModeKind.Free or ModeKind.Feast) Hero.Powers.Early = 30; brawl.Enter(Hero, new Skill(1, 1, 0, 0.3f, 0.12f, 0, 1, 1), false); if (!given) Hero.Powers.Fit(s.StartR);
        float step = MathF.Max(s.Apart, 16 * s.StartR) / I.CoastAt(a0); bool ring = step > 1.6f; /* only giants, who find nothing on the island any more: at R 45 one that began in the open sea had a single meal in four minutes; so far apart the coast is not long enough: at R 300 all four stood in one place */
        for (int i = 0; i < s.Rivals.Count; i++)
        {
            var v = s.Rivals[i]; float r = s.StartR * v.Size, away = step * (i / 2 + 1) * (i % 2 == 0 ? 1 : -1); var k = Skill.Of(v.Level);
            var m = ring ? Round(v.Species, a0, i, s.Rivals.Count, r) : Place(v.Species, giants > 0 ? a0 + Num.Tau * (i + 1) / (s.Rivals.Count + 1) : a0 + away, r); m.SpeedMul = k.Speed * v.Speed; Arm(m, v.Powers); brawl.Enter(m, k, true); m.Powers.Fit(r); Minds.Add(new Mind(this, m, k, v));
        }
        if (s.InTurn && Wide) for (int i = 1; i < Minds.Count; i++) { due[i] = MathF.Max(i == 1 ? 1.3f * Ladder.Stages[1].From : 1.15f * Ladder.Stages[3].From, s.StartR * MathF.Pow(6, i)); Minds[i].M.Alive = false; Minds[i].Hidden = true; }
        things = w.Food.Count; /* what is laid down later, rubble and tanks, is no part of the island: with it "devoured" went back to nothing */ for (int i = 0; i < things; i++) if (w.Food.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) FoodAtStart += w.Food.Mass[i];
        if (s.Kind == ModeKind.Duel && s.Rivals.Count > 0 && brawl is Combat.Brawl own) { own.Duel = true; own.Edge = Combat.Brawl.DuelEdge[(int)s.Rivals[0].Level]; } Built(w); if (s.Events) Happenings = new Happenings(this); w.Systems.Add(brawl); if (brawl is Combat.Brawl fights) { fights.Walls = w.Obstacles as ICover; /* what stops a body stops a ray */ if (s.Army) w.Systems.Add(Army = new Combat.Army(w, fights, cover) { March = true }); w.Systems.Add(new Combat.Collateral(fights, Army)); if (s.Hunters) w.Systems.Add(Hunters = new Combat.Hunters(w, fights)); } w.Systems.Add(this);
    }
    /// <summary>Online (core/Net/PartyNet.cs): several players. Who comes in, who returns and how it ends is decided there; this one keeps the clock, the swallowing, the rivals' minds, police and hunters. On a guest it only carries what the host tells, for the same pictures.</summary>
    public readonly bool Party; public bool Running;
    public Match(World w, Setup s, Combat.Brawl brawl, ICover cover, bool host)
    {
        Party = true; World = w; Setup = s; Brawl = brawl; Cover = cover; brawl.Open = false; brawl.Walls = w.Obstacles as ICover; things = w.Food.Count; for (int i = 0; i < things; i++) if (w.Food.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) FoodAtStart += w.Food.Mass[i];
        Built(w); if (s.Army) Army = new Combat.Army(w, brawl, cover); if (s.Hunters) Hunters = new Combat.Hunters(w, brawl); if (!host) return; w.Systems.Add(brawl); if (Army != null) w.Systems.Add(Army); w.Systems.Add(new Combat.Collateral(brawl, Army)); if (Hunters != null) w.Systems.Add(Hunters); w.Systems.Add(this);
    }
    internal Monster Rival(RivalSetup v, float x, float z, float yaw)
    {
        var k = Skill.Of(v.Level); var m = World.Add(new Monster(v.Species, x, z, Setup.StartR * v.Size, yaw)); m.SpeedMul = k.Speed * v.Speed; Arm(m, v.Powers); Brawl.Enter(m, k, true); Minds.Add(new Mind(this, m, k, v)); return m;
    }
    internal static void Arm(Monster m, int level) { if (level > 0) { m.Powers.SetLevel(Power.Dash, level); m.Powers.SetLevel(Power.Sweep, level); m.Powers.SetLevel(Power.Ray, level); } }
    /// <summary>The hero of a match that begins in a later world: before the nearest island bigger than itself, or in space, as the late chapters do it (core/Story/Voyage.cs, Heavens.cs).</summary>
    static Monster Late(World w, Setup s)
    {
        bool space = s.StartStage >= 4, last = s.StartStage == 5; var (x, z, yaw) = space ? Story.Heavens.Start(w, s.StartR, last) : Story.Voyage.Start(w, s.StartR); var m = w.Add(new Monster(s.Hero, x, z, s.StartR, yaw)); if (!space) return m;
        m.Y = m.PrevY = 0; w.Isles.Skies.Step(w); if (last) foreach (var o in w.Isles.Skies.Orbs) if (o.X * o.X + o.Z * o.Z < Skies.Reach4 * Skies.Reach4) w.Food.Remove(o.Food); return m;
    }
    readonly float giants;
    Monster Place(Species k, float angle, float r) { float d = giants > 0 ? giants : World.Island.CoastAt(angle) - 10 - r; return World.Add(new Monster(k, MathF.Cos(angle) * d, MathF.Sin(angle) * d, r, angle + MathF.PI)); }

    /// <summary>Giants start in the open, in a half circle before the hero, 16 of its sizes away and farther than that from each other.</summary>
    Monster Round(Species k, float a0, int i, int n, float r) { float a = Hero.Yaw + (n == 1 ? 0 : (i / (n - 1f) - 0.5f) * MathF.Min(MathF.PI, 1.1f * (n - 1))), d = MathF.Max(Setup.Apart, 16 * Setup.StartR); return World.Add(new Monster(k, Hero.X + MathF.Sin(a) * d, Hero.Z + MathF.Cos(a) * d, r, a + MathF.PI)); }

    public void Tell(News n, int who = -1, int whom = -1, float value = 0) { if (Notices.Count < 1024) Notices.Add(new Notice(Elapsed, n, who, whom, value)); }

    /// <summary>So many falls of the hero do not make it easier to swallow (story, chapter 9).</summary>
    public int Spared; /// <summary>Whom nobody swallows (story, chapter 11: the one that leaves the Earth with the hero), or -1.</summary>
    public int Kept = -1; /// <summary>The rivals do not swallow each other (story, chapter 11: one of the two has to be left).</summary>
    public bool Apart;
    public float NeedToSwallow(int id) => !Brawl.Down(id) || Spared > 0 && (id == Hero.Id || id == Second?.Id) && Falls[id] <= Spared ? Swallow : Setup.Kind == ModeKind.Duel ? DuelNeed(Falls[id]) : Wide && (id == Hero.Id || id == Second?.Id) ? WideSwallow : DownSwallow;

    public static float DuelNeed(int falls) => falls <= DuelSpared ? Swallow : MathF.Max(FallLeast, Swallow - FallStep * falls);

    public void Step(World w, float dt)
    {
        if (Ending != Ending.None) return; if (Finale != null) { Elapsed += dt; Brawl.Open = false; foreach (var q in Minds) q.M.In = default; if (Finale.Step(dt)) End(Ending.Won); return; } if (Party && !Running) { Brawl.Open = false; return; } Elapsed += dt; Brawl.Open = Open; if (Open && !told) { told = true; if (Minds.Count > 0) Tell(News.FightingOpen); }
        foreach (var m in w.Monsters) { bool d = m.Alive && Brawl.Down(m.Id); if (d && !wasDown[m.Id]) { Falls[m.Id]++; if (Wide && m == Hero) foreach (var q in Minds) if (q.M.Alive) q.Content(); if (Setup.Kind == ModeKind.Duel) Brawl.Stay(m.Id, MathF.Min(StayMost, StayDown * (Falls[m.Id] - 1))); Tell(News.Down, m.Id, Brawl.HurtBy(m.Id), NeedToSwallow(m.Id)); } wasDown[m.Id] = d; }
        if (Wide) Turns(w); if (Open) Swallows(w);
        for (int i = 0; i < Minds.Count; i++) { Minds[i].Step(w, dt); if (Minds[i].M.Alive && !Minds[i].AtGrips && !Minds[i].AtHouse) Minds[i].Way.Bend(w, Minds[i].M); }   // whoever set the command, the mind or the fight: round the houses
        Happenings?.Step(w, dt); if (Wide && (menu || Happenings != null)) { if (Happenings == null) Hero.GrowthMul = 1; /* with events they set it anew in every step; without them one grew a quarter slower */ Hero.GrowthMul *= Hurry; } /* half an hour is meant for the whole way: the last third of the city took too much of it */ if (Setup.Kind == ModeKind.Feast) foreach (var m in w.Monsters) if (m.Alive) m.GrowthMul = (Happenings != null ? m.GrowthMul : 1) * Sated(m.R); Judge(w, dt);
    }

    void Swallows(World w)
    {
        var L = w.Monsters; for (int i = 0; i < L.Count; i++) for (int j = 0; j < L.Count; j++)
            {
                var a = L[i]; var b = L[j]; if (i == j || !a.Alive || !b.Alive || b.God || Brawl.Down(i) || Brawl.Falling(j) || j == Kept || Apart && !a.IsPlayer && !b.IsPlayer || w.Mates && a.IsPlayer && b.IsPlayer) continue; bool has = Brawl.Seizes(i, j); if (!has && a.R < NeedToSwallow(j) * b.R) continue; b.Toward(a.X, a.Z, out float dx, out float dz);
                if (!has && (MathF.Abs(a.Y - b.Y) > 1.6f * a.R || dx * dx + dz * dz > MathF.Pow(1.15f * a.R + 0.6f * b.R, 2) || MathF.Abs(Num.AngDiff(a.Yaw, MathF.Atan2(dx, dz))) > 1.1f)) continue; if (!Brawl.Seize(i, j)) continue;
                b.Alive = false; if (w.Mates && b.IsPlayer) foreach (var q in Minds) if (q.M.Alive) q.Content(); /* a chapter for two: whoever hatches again is small, and the friend stands alone. Two rivals had both of them three times in two minutes and the chapter was lost */ { float meal = 0.9f * b.Mass; if (Wide && i != Hero.Id && Hero.Alive) foreach (var q in Minds) if (q.M == a) meal = MathF.Min(meal, MathF.Max(0, Growth.MassOf(q.Ahead * Hero.R) - a.Mass - a.Stomach) / MathF.Max(0.01f, a.GrowthMul)); /* one rival that eats the other does not leap past the player */ a.Gain(meal); } Kills[i]++; By[j] = i + 1; Brawl.Rest(i); w.Emit(EventKind.Death, b.X, b.Y, b.Z, b.R, j, i); Tell(News.Swallowed, i, j, b.R); if (Wide && !alone && Alone) { alone = true; Tell(News.Alone, i); }
            }
    }

    /// <summary>Free Play in the wide world: nobody is the last one standing there, the way itself has an end.</summary>
    public bool Wide => !Party && Setup.Far && Setup.Kind == ModeKind.Free;
    /// <summary>No rival is left. Whoever was swallowed is gone for the whole match (the owner's word, FEEDBACK36 no. 20: one came back after two minutes, larger than whoever had eaten it); food, army, hunters and the way up to space go on.</summary>
    public bool Alone => !Party && Minds.Count > 0 && Array.TrueForAll(due, static r => r <= 0) && !Minds.Exists(static q => q.M.Alive);
    /// <summary>In turn: the player's size at which each one comes; 0: it is there or has been.</summary>
    readonly float[] due = new float[16];
    void Turns(World w)
    {
        for (int i = 0; i < Minds.Count; i++)
        {
            if (due[i] <= 0 || Hero.R < due[i] || !Hero.Alive || Brawl.Down(Hero.Id)) continue; due[i] = 0; var q = Minds[i]; var m = q.M; float r = 0.85f * Hero.R, a = w.Rng.Range(0, Num.Tau), x = Hero.X + MathF.Cos(a) * 30 * Hero.R, z = Hero.Z + MathF.Sin(a) * 30 * Hero.R;
            m.R = m.PrevR = m.PeakR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; m.Form = Growth.Form(r); m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = w.Isles?.Skies is { Out: true } ? 0 : MathF.Max(w.Isles?.HeightAt(x, z) ?? w.Island.HeightAt(x, z), -1.25f * r); m.Yaw = m.PrevYaw = MathF.Atan2(Hero.X - x, Hero.Z - z); m.Alive = true; q.Hidden = false; Brawl.Enter(m, q.Skill, true); m.Powers.Fit(r); Tell(News.Arrives, m.Id, -1, r);
        }
    }
    /// <summary>How much faster everybody grows in the wide world, the rivals too: half an hour is meant for the whole way, and the last third of the city took too much of it. When only the player did, the rivals were half as large two minutes after the truce.</summary>
    internal float Hurry => WideGrowth * (1 + 0.45f * Num.Smooth(6, 20, Hero.R) * (1 - Num.Smooth(100, 200, Hero.R)));
    /// <summary>The end of the way has begun: star, supernova, hole.</summary>
    public Finale Finale { get; private set; }
    /// <summary>a guest: that one turns into a star, so many seconds ago; what falls in is the host's word</summary>
    public void TellFinale(Monster who, float t) { Finale ??= new Finale(World, who); Finale.Tell(t); }
    /// <summary>Everything there is has been climbed.</summary>
    public bool AtTheTop => Setup.Earth && Big.R >= Ladder.Stages[3].To || Big.R >= Ladder.Stages[^1].To || World.Isles?.Skies?.Eaten >= 0.8f;

    /// <summary>A Feast is about the island, not about size: from 25 m of height on the body makes less and less of what it eats, or the last minutes are played by a giant of 240 m who finds nothing his size.</summary>
    static float Sated(float r) => Num.Lerp(1, 0.04f, Num.Smooth(11, 34, r));
    /// <summary>What the houses are worth as food. They are most of the island: without them who had eaten half the city was told 30 %.</summary>
    float houses; void Built(World w) { if (w.Town == null || w.Breaking == null) return; double all = 0; foreach (var b in w.Town.Buildings) all += (double)b.W * b.D * b.H; houses = (float)(all / (House.Room * House.Room * House.Room) * Breaking.RoomMass * Breaking.Feeds); FoodAtStart += houses; }
    void Judge(World w, float dt)
    {
        if (!Party && !Hero.Alive && Second is not { Alive: true }) { End(Ending.Lost); return; }
        if (Wide) { if (AtTheTop) { if (!Setup.Earth && Big.R >= Skies.Leaves && w.Isles?.Skies != null) { Finale = new Finale(w, Big); Brawl.Open = false; } else End(Ending.Won); return; } } else if (!Party && Minds.Count > 0) { bool any = false; foreach (var q in Minds) any |= q.M.Alive; if (!any && !Vacant) { End(Ending.Won); return; } }
        if ((sweep -= dt) <= 0) { sweep = 2; float left = 0; var f = w.Food; for (int i = 0; i < things; i++) if (f.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) left += f.Mass[i]; if (houses > 0) left += MathF.Max(0, houses - (float)w.Breaking.Wrecked * Breaking.Feeds); Devoured = Num.Clamp01(1 - left / MathF.Max(1, FoodAtStart)); if (!Party && Devoured >= 0.9f && (Setup.Kind == ModeKind.Feast || Setup.Kind == ModeKind.Free && menu && !Wide && (Minds.Count == 0 || Setup.Truce > 1e9f)) /* only the city, nobody to beat and no clock: it had no end at all */) { End(Ending.Won); return; } }
        if (Party || Left > 0) return; if (Minds.Count == 0) { End(Ending.Time); return; }
        float most = 0; foreach (var q in Minds) if (q.M.Alive) most = MathF.Max(most, q.M.Mass); End(Hero.Mass >= most ? Ending.Won : Ending.Lost);
    }
    void End(Ending e) { Ending = e; Tell(News.End, Hero.Id, -1, (int)e); }
}
