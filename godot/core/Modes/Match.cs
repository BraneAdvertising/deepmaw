using System;
using System.Collections.Generic;

namespace Deepmaw.Core.Modes;

/// <summary>Something the player should be told. Words belong to the interface; the rules only say what happened, to whom, and one number.</summary>
public enum News { FightingOpen, Down, Swallowed, Grudge, Revenge, Ambush, CoreLies, CoreEaten, CoreCold, Bounty, BountyPaid, BountyLost, Dare, DareDone, DareLost, Spotted, Lost, Lured, Rescue, End, /* on foot together: somebody is helped up, or was not in time */ Up, Died }
public readonly record struct Notice(float At, News What, int Who, int Whom, float Value);

/// <summary>One match of Duel, Feast or Free Play: who starts where, when fighting opens, who swallows whom, and how it ends (web: Game.resetSession and checkEnd in js/game.js). Survival is in Survival.cs.</summary>
public sealed class Match : ISystem
{
    /// <summary>A monster swallows another that is this much smaller.</summary>
    public const float Swallow = Growth.Swallow;
    /// <summary>In a duel every fall makes the loser easier to swallow: 1.3 standing, then 1.15, 1.0 and so on when it lies there. One mistake does not end the match, and it cannot go on for ever either
    /// (the web version kept 1.3 for ever: a beaten rival ran about until the clock was out).</summary>
    public const float FallStep = 0.15f, FallLeast = 0.7f, DownSwallow = 1.12f;

    /// <summary>Seconds a duellist stays down longer for every fall it has had before, and the most: a beaten one that is felled from afar was up again before the winner came, up to fifteen times.</summary>
    public const float StayDown = 2.5f, StayMost = 10;

    public readonly World World; public readonly Setup Setup; public readonly IBrawl Brawl; public readonly ICover Cover;
    public Monster Hero { get; internal set; }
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
    public readonly int[] Falls = new int[16], Kills = new int[16]; readonly int things; readonly bool[] wasDown = new bool[16]; bool told; float sweep;

    /// <summary>Everybody comes ashore on both sides of the boulevard, where the town meets the sea. From anywhere on the coast most fights took place on the meadows and the city was only their backdrop.</summary>
    public static bool ByTown = true;
    /* hero: one who stands there already (story, chapter 9) */ public Match(World w, Setup s, IBrawl brawl, ICover cover = null, Monster hero = null)
    {
        World = w; Setup = s; Brawl = brawl; brawl.Open = Open; Cover = cover; var I = w.Island; float a0 = w.Rng.Range(0, Num.Tau); if (w.Town != null && ByTown) a0 = MathF.PI / 2 + w.Rng.Range(-0.12f, 0.12f) - (s.Rivals.Count > 0 ? 0.5f * MathF.Max(s.Apart, 16 * s.StartR) / I.CoastAt(MathF.PI / 2) : 0);
        if (hero != null) a0 = MathF.Atan2(hero.Z, hero.X); Hero = hero ?? Place(s.Hero, a0, s.StartR); Hero.IsPlayer = true; Arm(Hero, s.Powers); brawl.Enter(Hero, new Skill(1, 1, 0, 0.3f, 0.12f, 0, 1, 1), false);
        for (int i = 0; i < s.Rivals.Count; i++)
        {
            var v = s.Rivals[i]; float r = s.StartR * v.Size, away = MathF.Max(s.Apart, 16 * s.StartR) * (i / 2 + 1) * (i % 2 == 0 ? 1 : -1); var k = Skill.Of(v.Level);
            var m = Place(v.Species, a0 + away / I.CoastAt(a0), r); m.SpeedMul = k.Speed * v.Speed; Arm(m, v.Powers); brawl.Enter(m, k, true); Minds.Add(new Mind(this, m, k, v));
        }
        things = w.Food.Count; /* what is laid down later, rubble and tanks, is no part of the island: with it "devoured" went back to nothing */ for (int i = 0; i < things; i++) if (w.Food.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) FoodAtStart += w.Food.Mass[i];
        if (s.Events) Happenings = new Happenings(this); w.Systems.Add(brawl); if (brawl is Combat.Brawl fights) { fights.Walls = w.Obstacles as ICover; /* what stops a body stops a ray */ if (s.Army) w.Systems.Add(Army = new Combat.Army(w, fights, cover) { March = true }); w.Systems.Add(new Combat.Collateral(fights, Army)); if (s.Hunters) w.Systems.Add(Hunters = new Combat.Hunters(w, fights)); } w.Systems.Add(this);
    }
    /// <summary>Online (core/Net/PartyNet.cs): several players. Who comes in, who returns and how it ends is decided there; this one keeps the clock, the swallowing, the rivals' minds, police and hunters. On a guest it only carries what the host tells, for the same pictures.</summary>
    public readonly bool Party; public bool Running;
    public Match(World w, Setup s, Combat.Brawl brawl, ICover cover, bool host)
    {
        Party = true; World = w; Setup = s; Brawl = brawl; Cover = cover; brawl.Open = false; brawl.Walls = w.Obstacles as ICover; things = w.Food.Count; for (int i = 0; i < things; i++) if (w.Food.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) FoodAtStart += w.Food.Mass[i];
        if (s.Army) Army = new Combat.Army(w, brawl, cover); if (s.Hunters) Hunters = new Combat.Hunters(w, brawl); if (!host) return; w.Systems.Add(brawl); if (Army != null) w.Systems.Add(Army); w.Systems.Add(new Combat.Collateral(brawl, Army)); if (Hunters != null) w.Systems.Add(Hunters); w.Systems.Add(this);
    }
    internal Monster Rival(RivalSetup v, float x, float z, float yaw)
    {
        var k = Skill.Of(v.Level); var m = World.Add(new Monster(v.Species, x, z, Setup.StartR * v.Size, yaw)); m.SpeedMul = k.Speed * v.Speed; Arm(m, v.Powers); Brawl.Enter(m, k, true); Minds.Add(new Mind(this, m, k, v)); return m;
    }
    internal static void Arm(Monster m, int level) { if (level > 0) { m.Powers.SetLevel(Power.Dash, level); m.Powers.SetLevel(Power.Sweep, level); m.Powers.SetLevel(Power.Ray, level); } }
    Monster Place(Species k, float angle, float r) { float d = World.Island.CoastAt(angle) - 10 - r; return World.Add(new Monster(k, MathF.Cos(angle) * d, MathF.Sin(angle) * d, r, angle + MathF.PI)); }

    public void Tell(News n, int who = -1, int whom = -1, float value = 0) { if (Notices.Count < 1024) Notices.Add(new Notice(Elapsed, n, who, whom, value)); }

    /// <summary>So many falls of the hero do not make it easier to swallow (story, chapter 9).</summary>
    public int Spared;
    public float NeedToSwallow(int id) => !Brawl.Down(id) || Spared > 0 && id == Hero.Id && Falls[id] <= Spared ? Swallow : Setup.Kind == ModeKind.Duel ? MathF.Max(FallLeast, Swallow - FallStep * Falls[id]) : DownSwallow;

    public void Step(World w, float dt)
    {
        if (Ending != Ending.None) return; if (Party && !Running) { Brawl.Open = false; return; } Elapsed += dt; Brawl.Open = Open; if (Open && !told) { told = true; if (Minds.Count > 0) Tell(News.FightingOpen); }
        foreach (var m in w.Monsters) { bool d = m.Alive && Brawl.Down(m.Id); if (d && !wasDown[m.Id]) { Falls[m.Id]++; if (Setup.Kind == ModeKind.Duel) Brawl.Stay(m.Id, MathF.Min(StayMost, StayDown * (Falls[m.Id] - 1))); Tell(News.Down, m.Id, Brawl.HurtBy(m.Id)); } wasDown[m.Id] = d; }
        if (Open) Swallows(w);
        for (int i = 0; i < Minds.Count; i++) { Minds[i].Step(w, dt); if (Minds[i].M.Alive && !Minds[i].AtGrips) Minds[i].Way.Bend(w, Minds[i].M); }   // whoever set the command, the mind or the fight: round the houses
        Happenings?.Step(w, dt); Judge(w, dt);
    }

    void Swallows(World w)
    {
        var L = w.Monsters; for (int i = 0; i < L.Count; i++) for (int j = 0; j < L.Count; j++)
            {
                var a = L[i]; var b = L[j]; if (i == j || !a.Alive || !b.Alive || Brawl.Down(i) || Brawl.Falling(j)) continue; bool has = Brawl.Seizes(i, j); if (!has && a.R < NeedToSwallow(j) * b.R) continue; b.Toward(a.X, a.Z, out float dx, out float dz);
                if (!has && (MathF.Abs(a.Y - b.Y) > 1.6f * a.R || dx * dx + dz * dz > MathF.Pow(1.15f * a.R + 0.6f * b.R, 2) || MathF.Abs(Num.AngDiff(a.Yaw, MathF.Atan2(dx, dz))) > 1.1f)) continue; if (!Brawl.Seize(i, j)) continue;
                b.Alive = false; a.Gain(0.9f * b.Mass); Kills[i]++; Brawl.Rest(i); w.Emit(EventKind.Death, b.X, b.Y, b.Z, b.R, j, i); Tell(News.Swallowed, i, j, b.R);
            }
    }

    void Judge(World w, float dt)
    {
        if (!Party && !Hero.Alive) { End(Ending.Lost); return; }
        if (!Party && Minds.Count > 0) { bool any = false; foreach (var q in Minds) any |= q.M.Alive; if (!any) { End(Ending.Won); return; } }
        if ((sweep -= dt) <= 0) { sweep = 2; float left = 0; var f = w.Food; for (int i = 0; i < things; i++) if (f.Alive[i] && !(w.Isles?.OfSea(i) ?? false)) left += f.Mass[i]; Devoured = Num.Clamp01(1 - left / MathF.Max(1, FoodAtStart)); if (!Party && Setup.Kind == ModeKind.Feast && Devoured >= 0.9f) { End(Ending.Won); return; } }
        if (Party || Left > 0) return; if (Minds.Count == 0) { End(Ending.Time); return; }
        float most = 0; foreach (var q in Minds) if (q.M.Alive) most = MathF.Max(most, q.M.Mass); End(Hero.Mass >= most ? Ending.Won : Ending.Lost);
    }
    void End(Ending e) { Ending = e; Tell(News.End, Hero.Id, -1, (int)e); }
}
