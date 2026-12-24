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
    static float CapOf(Level l) => l switch { Level.Easy => 1.05f, Level.Normal => 1.18f, _ => 1.3f };
    /// <summary>A house of the new city feeds this many times what it did: with the old ones the whole island ended at 175 m; here three eat until one has 276, and at 200 m most of the island is only crushed.</summary>
    public const float Rich = 22, Leash = 1100;
    readonly World w; readonly Monster hero; readonly ShoreLife life; readonly float cap, pace; public readonly Match Match; public event Action<Press> Said; float t, next = 16; int page; bool bigger, tower, subway; static readonly Press[] Pages = { Press.Insurers, Press.Army, Press.Property, Press.Zoo, Press.Order, Press.Large };
    public Monster Ape => Match.Minds[0].M; public Monster Rat => Match.Minds[1].M; public bool Eaten => Match.Ending == Ending.Lost || Lost >= Lives; public int Swallowed => Match.Kills[hero.Id] + (Match.Second is { } o ? Match.Kills[o.Id] : 0);
    /// <summary>Two together: how often one of them was swallowed, and how often that may happen; it comes back beside the other one, smaller, after Back seconds.</summary>
    public int Lost { get; private set; } public int Lives = 3; public const float Back = 6; float away0, away1;
    Monster Big => Match.Second is { Alive: true } f && (!hero.Alive || f.R > hero.R) ? f : hero;
    void Return(Monster m, Monster o, ref float gone, float dt)
    {
        if (m.Alive || !o.Alive) { gone = 0; return; } if (gone == 0) Lost++; if (Lost >= Lives || (gone += dt) < Back || o.Downed > 0) return; gone = 0;
        float r = MathF.Min(m.R, 0.7f * o.R), a = o.Yaw + MathF.PI, x = o.X + MathF.Sin(a) * (o.R + r) * 1.3f, z = o.Z + MathF.Cos(a) * (o.R + r) * 1.3f; m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = MathF.Max(w.Island.HeightAt(x, z), -0.72f * r); m.Yaw = m.PrevYaw = o.Yaw; m.Vx = m.Vy = m.Vz = m.KnockX = m.KnockZ = m.RootedFor = 0; m.GuardYaw = float.NaN; m.MoveK = m.TurnK = m.Health = 1; m.Downed = 0; m.Air = false; m.In = default; m.Alive = true;
        if (w.Fights is { } b) { var skill = b[m.Id].Skill; b.Enter(m, skill, false); b[m.Id].Safe = 4; } Match.Falls[m.Id] = 0; Match.Tell(News.Arrives, m.Id, -1, r);
    }
    /// <summary>Nothing is left that would feed the hero, and nobody alive is bigger: that is the end of the city too, whatever its size.</summary>
    public bool Finished { get; private set; } float look = 5, had, since;
    public Titans(World world, Match m, ShoreLife shore, Level level, float pace) { w = world; Match = m; hero = m.Hero; life = shore; cap = CapOf(level); this.pace = pace; }
    /// <summary>Before the match is made. Trees stay as they are: what they weigh decides who can push them over.</summary>
    public static void Rebuild(Food f) { for (int i = 0; i < f.Count; i++) if ((FoodKind)f.Kind[i] != FoodKind.Tree) f.Mass[i] *= Rich; }
    /// <summary>Two against one: their blows count less than in a match, the hero's a little more.</summary>
    public static void Temper(Combat.Brawl b, Match m, Level level) { float k = level switch { Level.Easy => 0.45f, Level.Normal => 0.55f, _ => 0.64f }; foreach (var q in m.Minds) { var f = b[q.M.Id]; f.Skill = f.Skill with { Damage = k }; } var h = b[m.Hero.Id]; h.Skill = h.Skill with { Damage = level == Level.Easy ? 1.5f : 1.25f }; }
    public static Setup Rules(uint seed, float r, Level level)
    {
        var up = level switch { Level.Easy => Level.Easy, Level.Normal => Level.Normal, _ => Level.Hard }; var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = r, Length = 0, Truce = 20, Apart = 460, Events = false, Hunters = false, Far = false };
        s.Rivals.Add(new RivalSetup { Species = Species.Gormaul, Level = up, Size = 0.82f, Growth = 1.25f, Powers = 2 }); s.Rivals.Add(new RivalSetup { Species = Species.Skritch, Level = up, Size = 0.79f, Growth = 1.35f, Powers = 2 }); return s;
    }
    public void Step(World _, float dt)
    {
        if (life.Safe) { Match.Elapsed = 0; foreach (var q in Match.Minds) { q.M.In = default; q.M.GrowthMul = 0; } return; } if (Match.Second is { } mate) { Return(this.hero, mate, ref away0, dt); if (life.Friend != null) Return(mate, this.hero, ref away1, dt); } var hero = Big; t += dt; if (t <= dt) Said?.Invoke(Press.Start); if (hero.R > 1.01f * had) { had = hero.R; since = t; } /* who has stopped growing is left behind */ float most = 0, cap = this.cap + 0.005f * MathF.Max(0, t - since - 40);
        for (int i = 0; i < 2; i++) if (Match.Minds[i] is { M.Alive: true } q) { float k = q.M.R / hero.R; most = MathF.Max(most, k); q.M.GrowthMul = pace * Match.Setup.Rivals[i].Growth * (1 - 0.92f * Num.Smooth(0.9f * cap, cap, k)); float far = MathF.Sqrt(q.M.X * q.M.X + q.M.Z * q.M.Z); if (far > Leash && q.M.R < 1.1f * hero.R && q.M.X * q.M.In.MoveX + q.M.Z * q.M.In.MoveZ > 0) { q.M.In.MoveX = -q.M.X / far; q.M.In.MoveZ = -q.M.Z / far; } /* whoever runs away does not swim off to the horizon: the story is about this city */ }
        if (!bigger && t > 20 && most < 0.9f) { bigger = true; Said?.Invoke(Press.Bigger); } if (!tower && Ape.R > 42) { tower = true; Said?.Invoke(Press.Tower); } if (!subway && Rat.R > 48) { subway = true; Said?.Invoke(Press.Subway); }
        if ((look -= dt) <= 0)
        {
            look = 2; float left = 0; var F = w.Food; for (int i = 0; i < F.Count; i++) if (F.Alive[i] && (FoodKind)F.Kind[i] != FoodKind.Lamp && F.Size[i] >= Growth.EatMin * hero.R && w.Island.HeightAt(F.X[i], F.Z[i]) > -1) left += F.Mass[i];
            if (w.Town is { } T) for (int i = 0; i < T.Here; i++) { var b = T.Buildings[i]; if (b.H > 0 && b.Down <= 0) left += Breaking.RoomMass * Breaking.Feeds * (w.Breaking != null && w.Breaking.Houses.TryGetValue(i, out var h) ? h.Count : b.W * b.D * b.H / 27); }
            /* alone, and a minute and a half without a worthwhile meal: what is left stands in corners nobody finds */ bool idle = most <= 0 && t - since > 90;
            Finished = hero.Alive && most <= 1 && hero.R > 60 && (idle || left * Growth.LateBonus(hero.R) + hero.Stomach < 0.15f * hero.Mass);
        }
        if ((next -= dt) <= 0) { next = 24; Said?.Invoke(hero.R > 100 ? Press.Overcast : Pages[page++ % Pages.Length]); }
    }
}
