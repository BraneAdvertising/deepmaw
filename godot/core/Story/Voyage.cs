using System; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>
/// Chapter 10 (web: js/story_late.js, isles): islands to the horizon, then whole seas of them. The rules are those of Free Play in the wide world (core/Modes/Match.cs, core/Scale/Isles.cs): the rivals follow up from size to size, and one that was eaten has a successor.
/// Chapter 11 (web: world) is the rest of the Earth by the same rules: one rival has to die, swallowed or by the Atomic Breath while it lies there; until then the Earth holds the hero.
/// This lays out the start in the sea before the nearest town, keeps everybody still while a scene runs, and hands over the headlines.
/// </summary>
public sealed class Voyage : ISystem
{
    readonly World w; readonly Monster hero; readonly ShoreLife life; public readonly Match Match; public event Action<string> Said; float t, next = 9, told = -99, had, since; int page; bool lost; readonly bool last; readonly string[] pages;
    static readonly string[] Pages = { "ALL AREAS. MONSTER. ROUGH, BECOMING VERY ROUGH.", "FERRY SERVICE SUSPENDED. FERRY ALSO SUSPENDED.", "GIANT RAT CAN SWIM. EXPERTS: \"OF COURSE IT CAN.\"", "LIGHTHOUSE KEEPER FILES NOISE COMPLAINT.", "MAPMAKERS WORK OVERTIME, MOSTLY ERASING.", "NAVY \"MONITORING SITUATION\" FROM ANOTHER OCEAN.", "VOLCANO ERUPTS. GIANT APE UNIMPRESSED.", "WORLD LEADERS AGREE TO MEET SOMEWHERE INLAND." };
    public Monster Ape => Match.Minds[0].M; public Monster Rat => Match.Minds[1].M; public bool Eaten => Match.Ending == Ending.Lost; public int Swallowed => Match.Taken; int burnt; /// <summary>Rivals the hero has killed, either way.</summary>
    public int Killed => Swallowed + burnt; /// <summary>Big enough to leave, but nobody has died yet.</summary>
    public bool Held { get; private set; } public bool Left => w.Isles.Skies is { Out: true };
    static readonly string[] Late = { "ALL THREE NOW VISIBLE FROM THE MOON.", "CONTINENT DOWNGRADED TO \"LARGE ISLAND\".", "WORLD GOVERNMENTS VOTE 97 TO 0 TO PANIC.", "MOUNTAIN RANGE EATEN. SKIING CANCELLED.", "SCIENTISTS URGE CALM, BOARD ROCKET.", "WEATHER CANCELLED UNTIL FURTHER NOTICE.", "THIS STATION NOW BROADCASTS FROM A BOAT." };
    readonly bool hard; public Voyage(World world, Match m, ShoreLife shore, bool last = false, bool hard = false) { this.hard = hard; this.last = last; pages = last ? Late : Pages; w = world; Match = m; m.Apart = last; hero = m.Hero; life = shore; float s = MathF.Sin(hero.Yaw), c = MathF.Cos(hero.Yaw); Beside(Ape, -15 * hero.R, 5 * hero.R); Beside(Rat, 15 * hero.R, 3 * hero.R); void Beside(Monster q, float a, float d) { q.X = q.PrevX = hero.X + s * d + c * a; q.Z = q.PrevZ = hero.Z + c * d - s * a; q.Y = q.PrevY = MathF.Max(w.Island.HeightAt(q.X, q.Z), -1.25f * q.R); q.Yaw = q.PrevYaw = hero.Yaw; } }
    /// <summary>Where the hero swims first: before the nearest town but one's own, on the side of the old island (which is gone), looking at it.</summary>
    public static (float X, float Z, float Yaw) Start(World w, float r)
    {
        w.Isles ??= new Isles(w, true); var I = w.Isles; if (I.Home >= 0) w.Food.Remove(I.Home); Isle b = null; float bd = 1e30f; foreach (var o in I.All) if (o.Food >= 0 && o.R0 > 1.2f * r && (o.Town || r > 400)) { float d = o.X * o.X + o.Z * o.Z; if (d < bd) { bd = d; b = o; } }
        b ??= I.All[0]; bd = MathF.Sqrt(bd < 1e29f ? bd : b.X * b.X + b.Z * b.Z); float ux = b.X / bd, uz = b.Z / bd, off = b.R0 * 1.3f + 7 * r; return (b.X - ux * off, b.Z - uz * off, MathF.Atan2(ux, uz));
    }
    public static Setup Rules(uint seed, float r, Level level)
    {
        var up = level switch { Level.Easy => Level.Easy, Level.Normal => Level.Normal, _ => Level.Hard }; var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = r, Length = 0, Truce = 30, Events = false, Hunters = r < 950 /* the great squid and its kind: the sea defends itself up to 2 km */, Army = false, Far = true };
        s.Rivals.Add(new RivalSetup { Species = Species.Gormaul, Level = up, Size = 0.88f, Growth = 1.15f, Powers = 2 }); s.Rivals.Add(new RivalSetup { Species = Species.Skritch, Level = up, Size = 0.84f, Growth = 1.2f, Powers = 2 }); return s;
    }
    /// <summary>A meal of the hero's: the first whole island is news.</summary>
    public void Ate(int f) { if (last || lost || w.Food.Kind[f] != (byte)Isles.IsleKind) return; lost = true; next = MathF.Max(next, 7); Said?.Invoke("ISLAND NATION REPORTED MISSING, PRESUMED LUNCH."); }
    public void Step(World _, float dt)
    {
        if (life.Safe) { Match.Elapsed = 0; foreach (var q in Match.Minds) { q.M.In = default; q.M.GrowthMul = 0; } return; } t += dt; Match.Mates(dt, life.Friend != null); if (last) Earth(dt); else Ambush(dt);
        if ((next -= dt) <= 0) { next = 26; Said?.Invoke(pages[page++ % pages.Length]); }
    }
    /// <summary>Chapter 10: once in each sea (Hard: twice) one of the two has grown on something big, comes up from below beside the hero and wants it: a third bigger, and at it for half a minute. Who runs lives, who is felled is swallowed.</summary>
    int raids; float raid = -1; Monster raider; public bool Raided => raid >= 0; public Monster Raider => raider;
    void Ambush(float dt)
    {
        var b = (Combat.Brawl)Match.Brawl; float h = hero.R / 435 /* 1 km */; int due = h < 1 ? 0 : h < 20 ? 1 : h < 40 || !hard ? 2 : 3;
        if (raid >= 0) { if ((raid -= dt) <= 0 || !raider.Alive || Match.Ending != Ending.None) { raid = -1; return; } if (raider.R < 1.34f * hero.R) { raider.Mass += (Growth.MassOf(1.36f * hero.R) - raider.Mass) * MathF.Min(1, 0.11f * dt); raider.R = Growth.RadiusOf(raider.Mass); raider.PeakR = MathF.Max(raider.PeakR, raider.R); } if (b[raider.Id].Foe != hero.Id && hero.Alive) b.Fight(raider.Id, hero.Id); return; }
        if (raids >= due || !Match.Open || b.Down(hero.Id) || hero.Health < 0.6f) return; raider = null; foreach (var q in Match.Minds) if (q.M.Alive && !b.Down(q.M.Id) && (raider == null || q.M.R > raider.R)) raider = q.M; if (raider == null) return;
        raids++; raid = hard ? 17 : 18; float a = hero.Yaw + (raids % 2 == 0 ? 1.1f : -1.1f), d = 13 * hero.R; raider.X = raider.PrevX = hero.X + MathF.Sin(a) * d; raider.Z = raider.PrevZ = hero.Z + MathF.Cos(a) * d; raider.Y = raider.PrevY = MathF.Max(w.Island.HeightAt(raider.X, raider.Z), -1.25f * raider.R); raider.Yaw = raider.PrevYaw = MathF.Atan2(hero.X - raider.X, hero.Z - raider.Z); raider.Health = 1; b[raider.Id].Health = 1;
        w.Emit(EventKind.Splash, raider.X, 0, raider.Z, 2 * hero.R, raider.Id); Match.Tell(News.Ambush, raider.Id, hero.Id);
    }
    /// <summary>From a checkpoint of chapter 11 after the first death: who is gone stays gone and the other one keeps its peace, or the ticked goal would have to be met again before the Earth lets go.</summary>
    public void Restore(System.Collections.Generic.List<Species> gone) { foreach (var k in Match.Minds) if (gone.Contains(k.M.Species)) { k.M.Alive = false; burnt = 1; foreach (var o in Match.Minds) if (o.M.Alive) Match.Kept = o.M.Id; Match.Setup.Truce = float.MaxValue; break; } }
    /// <summary>Chapter 11: the breath kills who lies there; after the first death nobody comes in its place; without one nobody leaves.</summary>
    public void TellHeld(bool killed) => Held = last && !killed && Match.Big.R > 1.02f * Ladder.Stages[4].From; /* a guest */
    void Earth(float dt)
    {
        var b = (Combat.Brawl)Match.Brawl; var hero = Match.Big; /* two together: the bigger one is the measure */
        for (int i = 0; i < b.Waves; i++) { ref readonly var q = ref b.WaveAt(i); if (Killed > 0 || q.Ground || q.By != this.hero.Id && q.By != Match.Second?.Id || q.R < 3.5f * w.Monsters[q.By].R) continue; foreach (var k in Match.Minds) { var m = k.M; if (!m.Alive || b[m.Id].Down <= 0) continue; float dx = q.X - m.X, dy = q.Y - m.Y - 0.6f * m.R, dz = q.Z - m.Z; if (dx * dx + dy * dy + dz * dz > MathF.Pow(0.4f * q.R + 0.5f * m.R, 2)) continue; m.Alive = false; burnt++; b.Rest(m.Id); w.Emit(EventKind.Death, m.X, m.Y, m.Z, m.R, m.Id, q.By); break; /* one of the two only */ } }
        /* they keep up with the hero (web: follow): too big to be swallowed standing, 1.3 times, so one of them has to be felled; the one that is left comes along to the edge of the world and is out of reach even lying */
        /* and none runs far ahead, as in chapter 9: since the continents are eaten in bites a rival outgrew the hero and swallowed it standing (Hard: 33 % won) */
        float cap = hard ? 1.3f : 1.18f; for (int i = 0; i < Match.Minds.Count && i < Match.Setup.Rivals.Count; i++) if (Match.Minds[i].M is { Alive: true } q) q.GrowthMul = MathF.Min(q.GrowthMul, Match.Setup.Rivals[i].Growth * (1 - 0.92f * Num.Smooth(0.9f * cap, cap, q.R / hero.R)));
        float keep = Killed > 0 ? 0.92f : 0.82f; foreach (var k in Match.Minds) { var m = k.M; if (!m.Alive || m.R >= keep * hero.R) continue; m.Mass += (Growth.MassOf((keep + 0.01f) * hero.R) - m.Mass) * MathF.Min(1, 0.7f * dt); m.R = Growth.RadiusOf(m.Mass); m.PeakR = MathF.Max(m.PeakR, m.R); }
        if (Killed > 0) { if (Match.Kept < 0) foreach (var k in Match.Minds) if (k.M.Alive) { Match.Kept = k.M.Id; Match.Setup.Truce = float.MaxValue; /* the two that are left let each other be: they want off this planet */ Said?.Invoke("TWO MONSTERS REMAIN. OFFICIALS CALL IT PROGRESS."); break; } Held = false;
            /* two have eaten the Earth bare before one of them was big enough: then the rest of it, ground and sea, does it slowly */ int eaten = this.hero.Eaten + (Match.Second?.Eaten ?? 0); if (eaten > had) { had = eaten; since = t; } if (t - since > 40) { hero.Gain(0.03f * hero.Mass * dt); } return;
        }
        Held = hero.R > 1.02f * Ladder.Stages[4].From; if (Held && t - told > 40) { told = t; Said?.Invoke("Big enough. Pick a rival. Either will do."); } foreach (var k in Match.Minds) if (k.M.Alive && b[k.M.Id].Down > 0) Said?.Invoke("Rival down. Charge the breath. Do not miss.");
    }
}
