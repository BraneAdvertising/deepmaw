using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>What the papers print.</summary>
public enum Press { Start, Tower, Subway, Insurers, Army, Property, Zoo, Order, Large, Overcast, Bigger }

/// <summary>
/// Chapter 9 (web: js/story_late.js, titans): the city rebuilt and three who eat it. It is a match by the rules of core/Modes/Match.cs (minds, fights, swallowing, the army); this adds what the story needs: nobody moves while a scene runs,
/// a rival that has left the hero far behind hardly grows on, and the headlines.
/// </summary>
public sealed class Titans : ISystem
{
    /// <summary>Past this many times the hero's size a rival hardly grows any more, by difficulty.</summary>
    static float CapOf(Level l) => l switch { Level.Easy => 1.05f, Level.Normal => 1.12f, _ => 1.2f };
    /// <summary>A house of the new city feeds this many times what it did: with the old ones the whole island ended at 175 m; here three eat until one has 276, and at 200 m most of the island is only crushed.</summary>
    public const float Rich = 27 /* 22 ended at 266 m once houses that are bitten counted fully (modes lane) */, Leash = 1100;
    readonly World w; readonly Monster hero; readonly ShoreLife life; readonly float cap, pace; public readonly Match Match; public event Action<Press> Said; float t, next = 16; int page; bool bigger, tower, subway; static readonly Press[] Pages = { Press.Insurers, Press.Army, Press.Property, Press.Zoo, Press.Order, Press.Large };
    public Monster Ape => Match.Minds[0].M; public Monster Rat => Match.Minds[1].M; public bool Eaten => Match.Ending == Ending.Lost; public int Swallowed => Match.Taken;
    /// <summary>Nothing is left that would feed the hero, and nobody alive is bigger: that is the end of the city too, whatever its size.</summary>
    public bool Finished { get; private set; }
    /// <summary>How many times more the hero grows from a meal: 1, and more once nobody is bigger and what is left of the city would not bring it to the size the chapter promises (276 m).</summary>
    public float Scraps { get; private set; } = 1; float look = 5, had, since;
    public Titans(World world, Match m, ShoreLife shore, Level level, float pace) { w = world; Match = m; hero = m.Hero; life = shore; cap = CapOf(level); this.pace = pace; }
    /// <summary>Before the match is made. Trees stay as they are: what they weigh decides who can push them over.</summary>
    public static void Rebuild(Food f) { for (int i = 0; i < f.Count; i++) if ((FoodKind)f.Kind[i] != FoodKind.Tree) f.Mass[i] *= Rich; }
    /// <summary>Two against one: their blows count less than in a match, the hero's a little more.</summary>
    /// <remarks>Shaken: 30 body lengths at the size the chapter begins with. At R 114 they were 3400 m, but a rival turns back at Leash: a wounded hero waited out at sea, the rival at its leash, neither healed, and the chapter never ended (seed 36, Normal).</remarks>
    public static void Temper(Combat.Brawl b, Match m, Level level) { b.Shaken = 900; float k = level switch { Level.Easy => 0.45f, Level.Normal => 0.55f, _ => 0.56f }; foreach (var q in m.Minds) { var f = b[q.M.Id]; f.Skill = f.Skill with { Damage = k }; } var h = b[m.Hero.Id]; h.Skill = h.Skill with { Damage = level == Level.Easy ? 1.5f : 1.25f }; }
    public static Setup Rules(uint seed, float r, Level level)
    {
        var up = level switch { Level.Easy => Level.Easy, Level.Normal => Level.Normal, _ => Level.Hard }; var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = r, Length = 0, Truce = 20, Apart = 460, Events = false, Hunters = false, Far = false };
        s.Rivals.Add(new RivalSetup { Species = Species.Gormaul, Level = up, Size = 0.82f, Growth = 1.25f, Powers = 2 }); s.Rivals.Add(new RivalSetup { Species = Species.Skritch, Level = up, Size = 0.79f, Growth = 1.35f, Powers = 2 }); return s;
    }
    /// <summary>At about 130 and 190 m the nearer of the two has had enough of sharing: it eats itself a little bigger than the hero and goes for it, for half a minute at most. Without this nine of twelve players never lost a third of their health here.</summary>
    static readonly float[] Rushes = { 56, 82 }; public const float RushFor = 30; int rushed; float rush; Monster raider; public bool Rushing => rush > 0;
    void Rush(float dt)
    {
        var b = (Combat.Brawl)Match.Brawl;
        if (rush > 0)
        {
            if ((rush -= dt) <= 0 || !raider.Alive || !hero.Alive || b.Down(hero.Id) || b.Down(raider.Id) || Match.Ending != Ending.None) { rush = 0; return; }
            if (raider.R < 1.1f * hero.R) { raider.Mass += (Growth.MassOf(1.12f * hero.R) - raider.Mass) * MathF.Min(1, 0.2f * dt); raider.R = Growth.RadiusOf(raider.Mass); raider.PeakR = MathF.Max(raider.PeakR, raider.R); }
            if (b[raider.Id].Foe != hero.Id) b.Fight(raider.Id, hero.Id); return;
        }
        if (rushed >= Rushes.Length || hero.R < Rushes[rushed] || !Match.Open || !hero.Alive || b.Down(hero.Id) || hero.Health < 0.6f) return; raider = null; float best = 1e18f; foreach (var q in Match.Minds) if (q.M.Alive && !b.Down(q.M.Id) && q.M.R > 0.6f * hero.R) { float dx = q.M.X - hero.X, dz = q.M.Z - hero.Z, d = dx * dx + dz * dz; if (d < best) { best = d; raider = q.M; } }
        if (raider == null) return; rushed++; rush = RushFor; w.Emit(EventKind.Siren, raider.X, raider.ChestY, raider.Z, raider.R, raider.Id, hero.Id);
    }
    public void Step(World _, float dt)
    {
        if (life.Safe) { Match.Elapsed = 0; foreach (var q in Match.Minds) { q.M.In = default; q.M.GrowthMul = 0; } return; } Match.Mates(dt, life.Friend != null); var hero = Match.Big; t += dt; if (t <= dt) Said?.Invoke(Press.Start); if (hero.R > 1.01f * had) { had = hero.R; since = t; } /* who has stopped growing is left behind */ float most = 0, cap = this.cap + 0.005f * MathF.Max(0, t - since - 40);
        for (int i = 0; i < 2; i++) if (Match.Minds[i] is { M.Alive: true } q) { float k = q.M.R / hero.R; most = MathF.Max(most, k); q.M.GrowthMul = pace * Match.Setup.Rivals[i].Growth * (1 - 0.92f * Num.Smooth(0.9f * cap, cap, k)); float far = MathF.Sqrt(q.M.X * q.M.X + q.M.Z * q.M.Z); if (far > Leash && q.M.R < 1.1f * hero.R && q.M.X * q.M.In.MoveX + q.M.Z * q.M.In.MoveZ > 0) { q.M.In.MoveX = -q.M.X / far; q.M.In.MoveZ = -q.M.Z / far; } /* whoever runs away does not swim off to the horizon: the story is about this city */ }
        Rush(dt);
        if (!bigger && t > 20 && most < 0.9f) { bigger = true; Said?.Invoke(Press.Bigger); } if (!tower && Ape.R > 42) { tower = true; Said?.Invoke(Press.Tower); } if (!subway && Rat.R > 48) { subway = true; Said?.Invoke(Press.Subway); }
        if ((look -= dt) <= 0)
        {
            look = 2; float left = 0; var F = w.Food; for (int i = 0; i < F.Count; i++) if (F.Alive[i] && (FoodKind)F.Kind[i] != FoodKind.Lamp && F.Size[i] >= Growth.EatMin * hero.R && w.Island.HeightAt(F.X[i], F.Z[i]) > -1) left += F.Mass[i];
            if (w.Town is { } T) for (int i = 0; i < T.Here; i++) { var b = T.Buildings[i]; if (b.H > 0 && b.Down <= 0) left += Breaking.RoomMass * Breaking.Feeds * (w.Breaking != null && w.Breaking.Houses.TryGetValue(i, out var h) ? h.Count : b.W * b.D * b.H / 27); }
            /* nobody bigger, and a minute and a half without a worthwhile meal: what is left stands in corners nobody finds. A small rival who hides does not hold up the end */ bool idle = most <= 1 && t - since > 90;
            float food = left * Growth.LateBonus(hero.R), need = Growth.MassOf(120.5f) - hero.Mass - hero.Stomach; Scraps = most <= 1 && need > 0 ? Math.Clamp(1.25f * need / MathF.Max(food, 1), 1, 6) : 1;
            Finished = hero.Alive && most <= 1 && hero.R > 60 && (idle || food * Scraps < need && food * Scraps + hero.Stomach < 0.15f * hero.Mass);
        }
        if ((next -= dt) <= 0) { next = 24; Said?.Invoke(hero.R > 100 ? Press.Overcast : Pages[page++ % Pages.Length]); }
    }
}
