using System; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>
/// Chapter 10 (web: js/story_late.js, isles): islands to the horizon, then whole seas of them. The rules are those of Free Play in the wide world (core/Modes/Match.cs, core/Scale/Isles.cs): the rivals follow up from size to size, and one that was eaten has a successor.
/// This lays out the start in the sea before the nearest town, keeps everybody still while a scene runs, and hands over the headlines.
/// </summary>
public sealed class Voyage : ISystem
{
    readonly World w; readonly Monster hero; readonly ShoreLife life; public readonly Match Match; public event Action<string> Said; float t, next = 9; int page, read; bool lost;
    static readonly string[] Pages = { "ALL AREAS. MONSTER. ROUGH, BECOMING VERY ROUGH.", "FERRY SERVICE SUSPENDED. FERRY ALSO SUSPENDED.", "GIANT RAT CAN SWIM. EXPERTS: \"OF COURSE IT CAN.\"", "LIGHTHOUSE KEEPER FILES NOISE COMPLAINT.", "MAPMAKERS WORK OVERTIME, MOSTLY ERASING.", "NAVY \"MONITORING SITUATION\" FROM ANOTHER OCEAN.", "VOLCANO ERUPTS. GIANT APE UNIMPRESSED.", "WORLD LEADERS AGREE TO MEET SOMEWHERE INLAND." };
    public Monster Ape => Match.Minds[0].M; public Monster Rat => Match.Minds[1].M; public bool Eaten => Match.Ending == Ending.Lost; public int Swallowed => Match.Taken;
    public Voyage(World world, Match m, ShoreLife shore) { w = world; Match = m; hero = m.Hero; life = shore; float s = MathF.Sin(hero.Yaw), c = MathF.Cos(hero.Yaw); Beside(Ape, -15 * hero.R, 5 * hero.R); Beside(Rat, 15 * hero.R, 3 * hero.R); void Beside(Monster q, float a, float d) { q.X = q.PrevX = hero.X + s * d + c * a; q.Z = q.PrevZ = hero.Z + c * d - s * a; q.Y = q.PrevY = MathF.Max(w.Island.HeightAt(q.X, q.Z), -1.25f * q.R); q.Yaw = q.PrevYaw = hero.Yaw; } }
    /// <summary>Where the hero swims first: before the nearest town but one's own, on the side of the old island (which is gone), looking at it.</summary>
    public static (float X, float Z, float Yaw) Start(World w, float r)
    {
        w.Isles ??= new Isles(w, true); var I = w.Isles; if (I.Home >= 0) w.Food.Remove(I.Home); Isle b = null; float bd = 1e30f; foreach (var o in I.All) if (o.Food >= 0 && o.R0 > 1.2f * r && (o.Town || r > 400)) { float d = o.X * o.X + o.Z * o.Z; if (d < bd) { bd = d; b = o; } }
        b ??= I.All[0]; bd = MathF.Sqrt(bd < 1e29f ? bd : b.X * b.X + b.Z * b.Z); float ux = b.X / bd, uz = b.Z / bd, off = b.R0 * 1.3f + 7 * r; return (b.X - ux * off, b.Z - uz * off, MathF.Atan2(ux, uz));
    }
    public static Setup Rules(uint seed, float r, Level level)
    {
        var up = level switch { Level.Easy => Level.Easy, Level.Normal => Level.Normal, _ => Level.Hard }; var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = r, Length = 0, Truce = 30, Events = false, Hunters = false, Army = false, Far = true, Again = 60 };
        s.Rivals.Add(new RivalSetup { Species = Species.Gormaul, Level = up, Size = 0.88f, Growth = 1.15f, Powers = 2 }); s.Rivals.Add(new RivalSetup { Species = Species.Skritch, Level = up, Size = 0.84f, Growth = 1.2f, Powers = 2 }); return s;
    }
    public void Step(World _, float dt)
    {
        if (life.Safe) { Match.Elapsed = 0; foreach (var q in Match.Minds) { q.M.In = default; q.M.GrowthMul = 0; } read = w.Events.Count; return; } t += dt; Match.Mates(dt, life.Friend != null);
        if (!lost) for (int i = Math.Min(read, w.Events.Count); i < w.Events.Count; i++) { var e = w.Events[i]; if (e.Kind == EventKind.Eat && (e.Actor == hero.Id || e.Actor == Match.Second?.Id) && e.Target >= 0 && w.Food.Kind[e.Target] == (byte)Isles.IsleKind) { lost = true; next = MathF.Max(next, 7); Said?.Invoke("ISLAND NATION REPORTED MISSING, PRESUMED LUNCH."); break; } } read = w.Events.Count;
        if ((next -= dt) <= 0) { next = 26; Said?.Invoke(Pages[page++ % Pages.Length]); }
    }
}
