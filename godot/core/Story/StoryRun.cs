using System; using System.Collections.Generic; using System.Numerics; using Deepmaw.Core.Modes; using Deepmaw.Core.Progress;
namespace Deepmaw.Core.Story;

public enum Act { Scene, Play, Won, Lost }
/// <summary>What the difficulty of the story changes (web: js/story_diff.js): what a blow costs, how many falls before the chapter is lost.</summary>
public readonly record struct Rigour(float Harm, int Falls) { public static Rigour Of(Level l) => l switch { Level.Easy => new(0.6f, 6), Level.Hard or Level.Brutal => new(1.3f, 2), _ => new(1, 3) }; }
/// <summary>Something said now: the line, how long its words stay.</summary>
public readonly record struct Spoken(Line Line, float Secs);

/// <summary>
/// One chapter of the story being played: opening scenes, goals, small scenes in the middle, checkpoints, the end, and what the hero takes along (web: class Story in js/story.js, js/story_carry.js, js/story_check.js).
/// It is a system of the World and knows no engine. The caller moves it with Frame (real seconds) and the world at the speed of Slow; it reads Spoken, Cues, View and Goals and shows them.
/// </summary>
public sealed class StoryRun : ISystem
{
    /// <summary>The size goal is at least this much above the size the hero came with; growth fades to nothing at this much above the goal (web: STEP, FULL).</summary>
    public const float Step_ = 1.2f, Full = 1.2f;

    public readonly World World; public readonly Chapter Chapter; public readonly Profile Profile; public readonly Monster Hero; public readonly Voice Voice; public readonly ShoreLife Shore; public readonly Places Places; public readonly Life Entry; public readonly Rigour Rigour; public readonly Police Police; public readonly Hospital Hospital; public readonly Garrison Army; public Cordon Cordon => Army as Cordon; public Fort Fort => Army as Fort; /// <summary>Chapter 7: the sea and the machine that hunts there.</summary>
    public readonly Abyss Abyss; /// <summary>The other monster of this chapter, or null.</summary>
    public Monster Rival => Fort?.Proto ?? Abyss?.Proto ?? Reactor?.Boss ?? Titans?.Ape ?? Voyage?.Ape ?? Heavens?.Rival; /// <summary>Chapter 8: the machine, finished.</summary>
    public readonly Reactor Reactor; /// <summary>Chapter 9: three at the same city.</summary>
    public readonly Titans Titans; /// <summary>Chapter 10: the seas.</summary>
    public readonly Voyage Voyage; /// <summary>The match with rivals this chapter is played in, or null.</summary>
    public Match Match => Titans?.Match ?? Voyage?.Match ?? Heavens?.Match; /// <summary>Chapters 12 and 13: space.</summary>
    public readonly Heavens Heavens; /// <summary>The kaiju that left the Earth with the hero.</summary>
    public Species Other { get { foreach (var q in Entry.Gone) if (q is Species.Gormaul or Species.Skritch) return q == Species.Gormaul ? Species.Skritch : Species.Gormaul; return Species.Gormaul; } }
    /// <summary>The other monsters the caller has to draw (the machines of chapters 6 and 7 have views of their own); it may grow.</summary>
    public IEnumerable<Monster> Giants { get { if (Reactor is { } r) { yield return r.Boss; if (r.Ape != null) { yield return r.Ape; yield return r.Rat; } } if (Titans is { } t) { yield return t.Ape; yield return t.Rat; } if (Voyage is { } v) { yield return v.Ape; yield return v.Rat; } if (Heavens != null) yield return Heavens.Rival; } } public readonly ICover Town; public readonly Crossings Net; public readonly Checkpoint From;
    readonly ChapterTexts texts; readonly int[] counts; readonly bool[] got, told; readonly double[] height; readonly Rng rnd; readonly Queue<Scene> soon = new();
    /// <summary>A second player's monster (online), or null: what both eat counts, a size is reached when one of them has it, falls are shared.</summary>
    public Monster Friend { get; private set; }
    /// <summary>Online, on a guest: the host's word moves the chapter (core/Net/StoryNet.cs), nothing is judged here.</summary>
    public bool Follows;
    public Act Act { get; private set; } = Act.Scene; public SceneRun Scene { get; private set; } public float Seconds { get; private set; } public Life Leaves { get; private set; } public List<Reward> Rewards { get; private set; }
    /// <summary>Cues that came due and lines that are spoken now; the caller empties both.</summary>
    public readonly List<Cue> Cues = new(); public readonly List<Spoken> Spoken = new(); public Checkpoint Checked { get; private set; }

    public StoryRun(World w, Chapter c, Profile p, Voice voice, Checkpoint from = null, bool scenes = true, Func<string, string> words = null)
    {
        if (words != null) Words = words;
        World = w; Chapter = c; Profile = p; Voice = voice ?? new Voice(); From = from?.Chapter == c.Id ? from : null; Entry = From?.Hero ?? StoryMap.Entry(p, c); texts = StoryTexts.Of(c.Id); Rigour = Rigour.Of(p.StoryLevel); if (p.StoryLevel >= Level.Hard) Rigour = c.Id switch { "cordon" => Rigour with { Harm = 1.8f }, "fort" => Rigour with { Harm = 2.2f }, "deep" => Rigour with { Harm = 2.85f }, _ => Rigour }; /* measured over 225 lives: with 1.3 a newcomer won 85, 99 and 98 % on Hard */ rnd = new Rng(w.Setup.Seed * 31 + (uint)c.N);
        int n = c.Goals.Length; counts = new int[n]; got = new bool[n]; told = new bool[n]; height = new double[n]; float r = Ladder.RadiusOf(Entry.HeightM), a = Core.Story.Shore.Place(w.Island), d = w.Island.CoastAt(a) + (c.N == 1 ? 1.2f : c.Id == "deep" ? 190 : c.Id is "fission" or "titans" ? -50 : 3); double came = p.Enter.TryGetValue(c.Id, out var e) && c.N > 1 ? StoryMap.Entry(p, c).HeightM : c.EnterM;
        for (int i = 0; i < n; i++) { var g = c.Goals[i]; height[i] = g.HeightM > 0 ? Math.Max(g.HeightM, Step_ * came) : 0; if (From != null) { counts[i] = From.Counts.GetValueOrDefault(g.Id); told[i] = got[i] = From.Got.Contains(g.Id); } }
        float hx = MathF.Cos(a) * d, hz = MathF.Sin(a) * d, yaw = c.Id == "fission" ? MathF.Atan2(hx, hz) : MathF.Atan2(-hx, -hz); (float X, float Z, float Dx, float Dz) at = default; Lot lot = default; bool ownLot = true; if (c.Id == "mercy") { Net = Crossings.Of(w.Town); lot = Hospital.At(w.Town, Net, a, out ownLot); Town = w.Town; float f = MathF.Cos(lot.Turn); at = (net0(lot.X, lot.Z + f * lot.Front).X, lot.Z + f * lot.Front, 0, -f); hx = lot.X; hz = lot.Z + f * (lot.Front + 9.6f); yaw = lot.Turn + MathF.PI; } if (c.Id == "wanted") { Net = w.Town != null ? Crossings.Of(w.Town) : Crossings.Grid(w); at = Downtown.Start(w.Island, a, Net); Town = w.Town ?? (ICover)new BlockTown(w.Island); w.Obstacles ??= new TownWalls(Town); float kerb = w.Town != null ? 9.6f : 8.6f; hx = at.X + kerb * (at.Dx != 0 ? at.Dx : 1); hz = at.Z + kerb * (at.Dz != 0 ? at.Dz : 1); yaw = MathF.Atan2(at.Dx, at.Dz); }   // out of the alley onto a back street
        bool war = c.Id is "cordon" or "fort"; if (war) { Net = Crossings.Of(w.Town); Town = w.Town; }
        if (c.Id is "isles" or "world") (hx, hz, yaw) = Voyage.Start(w, r); bool space = c.Id is "solar" or "horizon"; if (space) { r = MathF.Max(r, Heavens.Least(c.Id == "horizon")); (hx, hz, yaw) = Heavens.Start(w, r, c.Id == "horizon"); }
        Hero = w.Add(new Monster(w.Setup.Hero, hx, hz, r, yaw) { IsPlayer = true }); for (int i = 0; i < 5; i++) { Hero.Powers.SetLevel((Power)i, Entry.Levels[i]); Hero.Powers.SetHave((Power)i, (int)Math.Min(1e9, Entry.Counts[i])); }
        Hero.Powers.Allowed = q => q != Power.Atomic || c.N >= 8;   /* the Atomic Breath is FISSION's */
        Shore = c.Id is "deep" or "fission" or "titans" or "isles" or "world" or "solar" or "horizon" ? new ShoreLife(w, w.Setup.Seed) : war ? new ShoreLife(w, w.Setup.Seed) { Cover = Town } : w.Town != null && Town != null ? Downtown.Fill(w, Net, at.X, at.Z, w.Setup.Seed, w.Town) : Town != null ? Downtown.Fill(w, at.X, at.Z, w.Setup.Seed, Town) : Core.Story.Shore.Fill(w, a, w.Setup.Seed, 2, c.N == 2); Shore.Hero = Hero; Shore.Harm = c.Id == "beach" ? p.StoryLevel switch { Level.Easy => 0.5f, Level.Normal => 0.75f, Level.Hard => 0.95f, _ => 1.2f } : c.Id == "spawn" && p.StoryLevel >= Level.Hard ? 2.5f : Rigour.Harm; Shore.Keen = p.StoryLevel switch { Level.Hard => 1.2f, Level.Brutal => 1.6f, _ => 1 }; w.Systems.Add(Shore);
        if (c.Id == "mercy") { Hospital = new Hospital(w, w.Town, Net, Shore, Hero, lot, Core.Story.Hospital.FloorsFor((float)(StoryMap.Entry(p, c).HeightM / Growth.ModelHeight)), w.Setup.Seed) { Harm = Rigour.Harm, Own = ownLot }; Town = Hospital; w.Obstacles = Hospital; Shore.Cover = Hospital; Hospital.Said += Hear; }
        if (war)
        {
            var b = new Combat.Brawl { Walls = Town }; b.Enter(Hero, Own, false); w.Systems.Add(b); w.Fights = b; var army = new Combat.Army(w, b, w.Town) { Might = p.StoryLevel switch { Level.Easy => 0.4f, Level.Normal => 1, _ => 2.9f } }; w.Systems.Add(army); w.Troops = army; w.Systems.Add(new Combat.Collateral(b, army));
            if (c.Id == "fort") { float full = Growth.MassOf((float)(height[Array.FindIndex(c.Goals, g => g.HeightM > 0)] / Growth.ModelHeight)); var f = new Fort(w, Hero, Shore, Net, w.Setup.Seed) { Harm = Rigour.Harm, Feast = 0.95f * MathF.Max(full - Hero.Mass, 0.2f * full) }; Army = f; Town = f; w.Obstacles = f; Shore.Cover = f; b.Walls = f; army.Within(f); army.Friend = f.Proto; army.Might = 0.18f * Rigour.Harm; if (From != null) for (int i = 0; i < n; i++) if (Work(c.Goals[i].Id) is { } k) f.Restore(k, counts[i]); }
            else Army = new Cordon(w, Hero, Shore, Town, Net, w.Setup.Seed, (float)(StoryMap.Entry(p, c).HeightM / Growth.ModelHeight)) { Harm = Rigour.Harm };
            if (Cordon is { Blocks.Count: > 0 } line)
            {
                /* not from the beach, 370 m of meadow away: up a street, with the sandbags in sight */
                var b0 = line.Nearest(Hero.X, Hero.Z); for (float far = 110; far <= 200; far += 8) { float bx = b0.X + far * b0.IntoX, bz = b0.Z + far * b0.IntoZ, by = w.Island.HeightAt(bx, bz); if (by < 0.3f || Town.Solid(bx, by + 2, bz) || Town.Solid(bx + 3, by + 2, bz) || Town.Solid(bx - 3, by + 2, bz) || Town.Solid(bx, by + 2, bz + 3) || Town.Solid(bx, by + 2, bz - 3)) continue; Hero.X = Hero.PrevX = bx; Hero.Z = Hero.PrevZ = bz; Hero.Y = Hero.PrevY = by; Hero.Yaw = Hero.PrevYaw = MathF.Atan2(-b0.IntoX, -b0.IntoZ); break; }
            }
            Army.Said += Hear; w.Systems.Add(Army);
        }
        else if (Town != null) { Police = new Police(w, Hero, Shore, Town, w.Setup.Seed, Net) { Harm = p.StoryLevel >= Level.Hard ? 1.1f : 0.7f * Rigour.Harm }; Police.Said += Hear; w.Systems.Add(Police); } if (Hospital != null) { Police.Cold(); Police.Most = 2 + Hospital.Floors / 2; Hospital.Police = Police; Police.Harm = 2.4f * Rigour.Harm; /* after chapter 3 they have brought bigger guns: with pistols nobody was ever in danger here */ w.Systems.Add(Hospital); }
        if (c.Id == "deep")
        {
            var b = new Combat.Brawl { Walls = w.Town }; b.Enter(Hero, Own, false); w.Systems.Add(b); w.Fights = b; float full = Growth.MassOf((float)(height[2] / Growth.ModelHeight));
            Abyss = new Abyss(w, Hero, Shore, w.Setup.Seed, a, MathF.Max(1.42f * Hero.R, 37)) { Harm = Rigour.Harm, Feast = 2.5f * MathF.Max(full - Hero.Mass, 0.2f * full) }; Hero.Haul = 0; Abyss.Launch(); Abyss.Said += Hear; w.Systems.Add(Abyss); if (From != null) Abyss.Restore(counts[0], counts[1]);
        }
        if (c.Id == "fission")
        {
            var b = new Combat.Brawl { Walls = w.Town }; Own = new Skill(1, 1, 0, 0.3f, 0.12f, 0, 1, 2f); b.Enter(Hero, Own, false); w.Systems.Add(b); w.Fights = b; w.Systems.Add(new Combat.Collateral(b, null)); Net = Crossings.Of(w.Town);
            Reactor = new Reactor(w, Hero, b, Shore, p.StoryLevel, w.Setup.Seed, a); Hero.Haul = 0; Reactor.Said += Hear; w.Systems.Add(Reactor); if (From != null) Reactor.Restore(1 + counts[0]);
        }
        if (c.Id == "titans")
        {
            Titans.Rebuild(w.Food); var b = new Combat.Brawl(); var m = new Match(w, Titans.Rules(w.Setup.Seed, r, p.StoryLevel), b, w.Town, Hero); w.Fights = b; w.Troops = m.Army; m.Army.Might *= Rigour.Harm; m.Spared = Rigour.Falls - 1; m.Lives = Rigour.Falls; Titans.Temper(b, m, p.StoryLevel); Own = b[Hero.Id].Skill; Net = Crossings.Of(w.Town);
            Titans = new Titans(w, m, Shore, p.StoryLevel, Pace); Titans.Said += Hear; w.Systems.Add(Titans);
        }
        if (c.Id is "isles" or "world")
        {
            var b = new Combat.Brawl(); var m = new Match(w, Voyage.Rules(w.Setup.Seed, r, p.StoryLevel), b, w.Town, Hero); m.Spared = Rigour.Falls - 1; m.Lives = Rigour.Falls; Titans.Temper(b, m, p.StoryLevel); Own = b[Hero.Id].Skill; w.Fights = b; Voyage = new Voyage(w, m, Shore, c.Id == "world", p.StoryLevel >= Level.Hard); Voyage.Said += News; w.Systems.Add(Voyage); if (c.Id == "world" && From != null && From.Got.Contains("kill")) Voyage.Restore(Entry.Gone);
        }
        if (space)
        {
            bool last = c.Id == "horizon"; var b = new Combat.Brawl(); var m = new Match(w, Heavens.Rules(w.Setup.Seed, r, p.StoryLevel, Other, last), b, null, Hero); m.Spared = Rigour.Falls - 1; m.Lives = Rigour.Falls; Titans.Temper(b, m, p.StoryLevel); Own = b[Hero.Id].Skill; w.Fights = b; Heavens = new Heavens(w, m, Shore, last, p.StoryLevel >= Level.Hard); Heavens.Said += s => Say(s); w.Systems.Add(Heavens);
        }
        w.Systems.Add(this); Places = new Places(w, Hero, a) { Town = Town }; if (Rival != null) Places.Rival = Rival; if (Fort is { } fo) { var (u, v) = fo.Hangar(0); var q = fo.At(u, v); Places.Lay(q.X, fo.Nine.Y, q.Z, fo.Yaw, 1); Places.Rival = fo.Proto; } if (Cordon is { Blocks.Count: > 0 } ring) { var q = ring.Nearest(Hero.X, Hero.Z); Places.Lay(q.X, q.Y, q.Z, q.Yaw, 1); } if (Town != null) Places.Streets(at.X, at.Z, at.Dx, at.Dz, w.Town != null); if (Hospital != null) Places.Lay(lot.X, lot.Y, lot.Z, lot.Turn, lot.Bay); beatAt = 12;
        (float X, float Z) net0(float x, float z) => (Net.X(Net.Column(x)), z);
        if (!scenes) { Begin(); return; }
        if (From != null) { Say(From.Name); Begin(); return; }
        if (c.N == 1 && !p.SeenIntro) soon.Enqueue(Scenes.Newsreel(Voice)); soon.Enqueue(Opening()); Next();
    }
    /// <summary>Keys and heights stand in the texts as {dive}, {height}: the caller may fill in its own words.</summary>
    /// <summary>The same on the host and on a guest. Who was swallowed in chapter 9 or 10 is there again, and the card says why (web: js/story_carry.js).</summary>
    Scene Opening() { bool sick = Chapter.Id is "isles" or "world" && Entry.Back.Count > 0; return Scenes.Opening(Chapter, Voice, Fill(Chapter.SinceAgain?.Length > 0 && Entry.Gone.Contains(Other) /* swallowed in chapter 12 */ ? Chapter.SinceAgain : Chapter.Since), Fill(Chapter.Tip), !sick ? null : Entry.Back.Count > 1 ? "You had swallowed them both. Neither agreed with you." : $"You had swallowed {Entry.Back[0].ToString().ToUpperInvariant()}. It did not agree with you."); }
    readonly Func<string, string> Words = s => s; string Fill(string s) => Words((s ?? "").Replace("{rival}", Other.ToString().ToUpperInvariant()));

    // ------------------------------------------------------------------ scenes
    /// <summary>How fast the world runs now.</summary>
    public float Slow => Act switch { Act.Scene => Scene?.Slow ?? 1, Act.Play => 1, _ => 0.4f }; public bool Playing => Act == Act.Play;
    /// <summary>0..1: how far the hero has still to rise out of the water (chapter 1).</summary>
    public float Under => riseT < 0 ? 1 : Num.Clamp01(1 - riseT / 2.4f); float riseT = 99; bool ending;
    void Next() { if (soon.Count == 0) { Begin(); return; } var s = soon.Dequeue(); Show(s); if (s.Id == "newsreel" || Chapter.N == 1 && s.Id == "opening" && !risen) riseT = -1; }
    bool risen;
    void Show(Scene s) { Places.Choose(); Scene = new SceneRun(s); Act = Act.Scene; Hold(true); }
    void Begin() { Scene = null; Act = Act.Play; Places.Sunk = false; riseT = MathF.Max(riseT, 0); Hold(false); }
    /// <summary>While a scene runs the hero stands, eats nothing and cannot be hurt.</summary>
    void Hold(bool on) { Shore.Safe = Hero.Fasts = on; if (Friend != null) Friend.Fasts = on; if (on) { Hero.In = default; Hero.GrowthMul = 0; } else Hero.GrowthMul = Pace; if (Friend != null) { if (on) Friend.In = default; Friend.GrowthMul = Hero.GrowthMul; } }
    /// <summary>Somebody comes to play along: as big as the hero is now, beside it.</summary>
    public Monster Join()
    {
        var h = Hero; var (a, d) = Free(); Friend = World.Add(new Monster(h.Species, h.X + MathF.Sin(a) * d, h.Z + MathF.Cos(a) * d, h.R, h.Yaw) { IsPlayer = true, GrowthMul = h.GrowthMul, Haul = h.Haul }); for (int i = 0; i < 5; i++) { Friend.Powers.SetLevel((Power)i, h.Powers.Level((Power)i)); Friend.Powers.SetHave((Power)i, h.Powers.Have((Power)i)); } Friend.Powers.Allowed = h.Powers.Allowed; Shore.Friend = Friend; World.Mates = true; if (World.Fights is { } fights) fights.Enter(Friend, Own, false); if (Match != null) Match.Second = Friend; return Friend;
    }
    /// <summary>On a guest: that monster is the friend.</summary>
    /* how a player fights in this chapter */ public Skill Own { get; private set; } = new(1, 1, 0, 0.3f, 0.12f, 0, 1, 1);
    /// <summary>Beside the hero, on the side where no house stands.</summary>
    (float a, float d) Free() { var h = Hero; float d = 1.4f * h.R + 0.3f; if (Town != null) for (int k = 0; k < 8; k++) { float a = h.Yaw + MathF.PI / 2 + k * MathF.PI / 4 * 3; if (!Town.Solid(h.X + MathF.Sin(a) * d, h.Y + 1, h.Z + MathF.Cos(a) * d)) return (a, d); } return (h.Yaw + MathF.PI / 2, d); }
    public void Take(Monster m) { Friend = m; m.Haul = Hero.Haul; Shore.Friend = m; World.Mates = true; if (Match != null) Match.Second = m; }
    /// <summary>The bigger of the two.</summary>
    float Best => Friend is { Alive: true } f ? MathF.Max(f.R, Hero.R) : Hero.R;
    /// <summary>How fast a meal becomes size. Chapter 4 would be over in 50 s.</summary>
    float Pace => Chapter.Id == "spawn" ? 0.62f : Chapter.Id == "beach" ? 0.52f : Chapter.Id == "wanted" ? 0.6f : Chapter.Id == "mercy" ? 0.6f : Chapter.Id == "cordon" ? 0.65f : Chapter.Id is "isles" or "world" ? 1.3f : 1;

    /// <summary>Once per picture, in real seconds, before the world's steps.</summary>
    public void Frame(float dt)
    {
        if (riseT >= 0) riseT += dt; if (speaking > 0) speaking -= dt; else if (later.Count > 0 && Act == Act.Play && Scene == null) Say(later.Dequeue()); if (Scene == null) return; if (Match != null && Scene.Scene.Id == "opening") Places.Rival = Match.Minds[Scene.Index == 2 && Match.Minds.Count > 1 ? 1 : 0].M; if (Reactor != null) { if (Scene.Scene.Id == "fallout") { Reactor.Fallout(Scene.Index, Scene.T); Places.Rival = Scene.Index == 2 ? Reactor.Rat : Reactor.Ape; } else Reactor.Rise = MathF.Min(1, Reactor.Rise + dt / 6); /* it comes up behind the hero in the first picture and is up in the second */ } int was = Cues.Count, view = Scene.Index; Scene.Step(dt, Cues); if (Chapter.Id == "wanted" && Scene.Index != view && !Scene.Over) Sweep(70); /* no car before the lens that stands on the street */ Hear(was); if (Scene.Over) After();
    }
    /// <summary>False: nothing to skip, or too early (the first 0.4 s).</summary>
    public bool Skip() { if (Scene == null) return false; int was = Cues.Count; if (!Scene.Skip(Cues)) return false; bool reel = Scene.Scene.Id == "newsreel"; Hear(was); speaking = 0; if (Scene.Over) After(); if (reel && Act == Act.Scene) Say("Newsreel skipped. History happened anyway."); return true; }
    void After() { string id = Scene.Scene.Id; Scene = null; if (Follows) { if (id == "newsreel") Places.Sunk = false; return; } if (id == "newsreel") { Profile.SeenIntro = true; Places.Sunk = false; } if (ending) { Act = Act.Won; return; } if (soon.Count > 0) Next(); else Begin(); }
    void Hear(int from)
    {
        for (int i = from; i < Cues.Count; i++) switch (Cues[i].Kind)
            {
                case CueKind.Say: { var l = Voice.Find(Cues[i].Text); Spoken.Add(new(l, Cues[i].Dur)); speaking = l.Dur; break; }
                case CueKind.Sink: Places.Sunk = true; break; case CueKind.Rise: Places.Sunk = false; if (riseT < 0) riseT = 0; risen = true; break; case CueKind.Scare: Shore.Scare = Cues[i].Value; break; case CueKind.Place: Fort?.Stage(); break; case CueKind.Open: Fort?.Open(); break; case CueKind.Loose: Fort?.Loose(); break;
            }
    }
    // ---- online: what the host tells its guest (core/Net/StoryNet.cs)
    /// <summary>A line outside of the scenes was said.</summary>
    public event Action<string> Uttered; public static readonly string[] SceneIds = { "newsreel", "opening", "gull", "lifeguard", "closing", "reveal", "fallout", "nothing" };
    void Born() { Reactor.Birth(Net); var q = Reactor.Site; Places.Lay(q.X, 0, q.Z, MathF.Atan2(-q.X, -q.Z), 1); Places.Rival = Reactor.Ape; }
    public void TellScene(string id) { if (id == "fallout") { if (Reactor == null) return; Born(); } var s = id switch { "newsreel" => Scenes.Newsreel(Voice), "opening" => Opening(), "gull" => Scenes.Gull(Voice), "lifeguard" => Scenes.Lifeguard(Voice), "reveal" => Scenes.Reveal(Voice), "fallout" => Scenes.Fallout(Voice), "nothing" => Scenes.Nothing(Voice), _ => Chapter.Id == "world" ? Scenes.StepOff(Voice) : Fort != null ? Scenes.AtSea(Voice) : Scenes.Closing(Last(Chapter), texts.Second, Voice) }; if (id == "lifeguard") Bystander(true); Show(s); if (id == "newsreel" || Chapter.N == 1 && id == "opening" && !risen) riseT = -1; }
    /// <summary>Nothing has begun yet.</summary>
    public void TellWait() { Act = Act.Scene; Hold(true); }
    /// <summary>a guest: the chapter's clock as the host has it, however slow the own pictures are</summary>
    public void TellClock(float seconds) { if (Act == Act.Play) Seconds = seconds; }
    public void TellPlay(float seconds) { if (Scene != null || Act != Act.Play) Begin(); Seconds = seconds; }
    public void TellGoal(int i, int count, bool done) { if ((uint)i >= (uint)counts.Length) return; counts[i] = count; if (done && !told[i]) { told[i] = true; if (height[i] > 0) got[i] = true; GoalMet?.Invoke(i); } }
    public void TellEnd(Act a) { Scene = null; Act = a; Hold(true); } public void TellLine(string text) { var l = Voice.Find(text); Spoken.Add(new(l, l.Dur + 0.25f)); }
    public bool Told(int i) => told[i];
    /// <summary>The friend has gone, or is back beside the hero.</summary>
    public void Part(bool away) { if (Friend == null) return; Friend.Alive = !away; Shore.Friend = away ? null : Friend; if (!away) { var h = Hero; var (a, d) = Free(); Friend.X = Friend.PrevX = h.X + MathF.Sin(a) * d; Friend.Z = Friend.PrevZ = h.Z + MathF.Cos(a) * d; Friend.Y = Friend.PrevY = h.Y; Friend.Downed = 0; } }
    public (Vector3 Eye, Vector3 Look, float Fov) View() => Places.Set(Scene.Now());

    // ------------------------------------------------------------------ goals
    public int GoalCount => Chapter.Goals.Length; public int Count(int i) => counts[i]; public double HeightOf(int i) => height[i];
    /// <summary>Is a goal met? A size once reached stays reached, whatever the hero loses after it.</summary>
    public bool Met(int i) { var g = Chapter.Goals[i]; if (g.Id == "escape") return got[i] |= Shore.Escaped; if (g.Id == "shake") return Police.Clear && Others(i); if (g.Id == "empty") return got[i] |= Hospital.Empty; if (g.Id == "kill" && Reactor != null) return got[i] |= Reactor.Over; if (g.Id == "leave") return got[i] |= Voyage.Left; if (g.Id == "planets" && Heavens.SunEaten) return got[i] = true; /* the Sun is the end of it, whatever the other one has left */ if (g.Id == "sun") return got[i] |= Heavens.SunEaten; if (g.Id == "pct") return got[i] |= Match.Ending == Ending.Won; if (g.Id == "size" && Heavens != null) return got[i] |= Best >= Heavens.ForSun || Heavens.SunEaten; if (g.Id == "out") return got[i] |= Cordon.Out; if (g.Id == "sea" && Fort != null) return got[i] |= Fort.AtSea; return height[i] > 0 ? got[i] : got[i] || counts[i] >= Need(i); }
    /// <summary>How many a goal asks for; some depend on how big the hero came in.</summary>
    public int Need(int i) => Chapter.Goals[i].Id switch { "staff" => Hospital.NeedStaff, "pats" => Hospital.NeedPatients, "rb" => Cordon.Need, "armour" => 2, "radar" or "fuel" or "barracks" or "hangar" => Fort.Total(Work(Chapter.Goals[i].Id).Value), _ => Math.Max(1, Chapter.Goals[i].Count) };
    bool Others(int but) { for (int i = 0; i < counts.Length; i++) if (i != but && !Chapter.Goals[i].Bonus && !Met(i)) return false; return true; }
    /// <summary>Everything is done but losing the police.</summary>
    public bool OnlyShake { get { for (int i = 0; i < counts.Length; i++) if (Chapter.Goals[i].Id == "shake") return Others(i); return false; } }
    /// <summary>The chapter's other way out: so big that nobody can stop it.</summary>
    public bool Outgrown => Chapter.Or != null && Growth.ModelHeight * Best >= OrHeight; public double OrHeight => Chapter.Or is { HeightM: > 0 } o ? o.HeightM : Abyss != null ? Growth.ModelHeight * Abyss.Proto.R : 1e9;
    /// <summary>0..1 of the way.</summary>
    public float Share(int i) => Heavens != null && Chapter.Goals[i].Id == "pct" ? Heavens.Share : Heavens != null && Chapter.Goals[i].Id == "size" ? got[i] ? 1 : MathF.Min(0.99f, Best / Heavens.ForSun) : height[i] > 0 ? got[i] ? 1 : (float)Math.Min(1, Growth.ModelHeight * Best / height[i]) : Chapter.Goals[i].Id == "out" ? got[i] ? 1 : Num.Clamp01(Cordon.FromMiddle / (Cordon.Radius + 25)) : Chapter.Goals[i].Id == "empty" ? got[i] ? 1 : 1 - Num.Clamp01((Hospital.Within + Hospital.Above) / (20f + 6 * Hospital.Floors)) : Num.Clamp01(counts[i] / (float)Need(i));
    /// <summary>What counts for a goal. Chapter 2 asks for what lives on the sand: with the fish its marks led out to sea and nobody saw the beach.</summary>
    static bool Counts(string chapter, string goal, int kind) { var t = Core.Story.Shore.TribeOf(kind); return goal switch { "sea" when chapter == "fort" => false, "sea" => chapter == "beach" ? (t & Tribe.Sand) != 0 : (t & Tribe.Life) != 0 && (t & (Tribe.Dog | Tribe.Person)) == 0, "dog" => (t & Tribe.Dog) != 0, "people" => (t & Tribe.Person) != 0 && (t & Tribe.Officer) == 0, "cops" => (t & Tribe.Officer) != 0, "pats" => Named(kind) == "patient", "staff" => Named(kind) is "doctor" or "nurse" or "surgeon" or "guard" or "medic", "medic" => Named(kind) == "medic", "sold" => Named(kind) == "soldier", "armor" => Named(kind) == "jeep" || (FoodKind)kind is FoodKind.Tank or FoodKind.Police, "empty" => Named(kind) is "patient" or "doctor" or "nurse" or "surgeon" or "guard", _ => false }; }
    static string Named(int kind) => Core.Story.Shore.Is(kind) ? Core.Story.Shore.Of(kind).Name : ""; public bool Wanted(int kind) { for (int i = 0; i < counts.Length; i++) if (!Met(i) && Counts(Chapter.Id, Chapter.Goals[i].Id, kind)) return true; return false; }

    // ------------------------------------------------------------------ the rules, 60 times a second
    int read; SimEvent last; float look, beatAt, quiet, speaking; int ambient, stander; bool beaten; readonly HashSet<string> said = new();
    public void Step(World w, float dt)
    {
        if (Follows) return; /* the list is emptied by the caller, not in every step: go on behind the last one seen */
        var E = w.Events; int i0 = read > 0 && E.Count >= read && E[read - 1] == last ? read : 0; for (int i = i0; i < E.Count; i++) { var e = E[i]; if (e.Kind == EventKind.Eat && e.Target >= 0 && (e.Actor == Hero.Id || Friend != null && e.Actor == Friend.Id)) Ate(e.Target, e.Actor == Hero.Id ? Hero : Friend); else if (Heavens != null && e.Kind == EventKind.Eat && e.Target >= 0) Heavens.Ate(e.Target, false); } read = E.Count; if (read > 0) last = E[read - 1];
        if (Act != Act.Play) return; Seconds += dt; quiet += dt; float h = Growth.ModelHeight * Best; if (Hero.Downed > 0) Hero.In = default; if (Friend is { Downed: > 0 }) Friend.In = default;
        for (int i = 0; i < height.Length; i++) if (height[i] > 0 && !got[i] && h >= height[i] - 1e-4) got[i] = true; if (Titans is { Finished: true }) got[0] = true;
        for (int i = 0; i < told.Length; i++) if (!told[i] && Met(i) && !Chapter.Goals[i].Last) { told[i] = true; Reached(i); }
        if (Fort != null) { for (int i = 0; i < counts.Length; i++) if (Work(Chapter.Goals[i].Id) is { } k) counts[i] = Fort.Gone(k); if (!Fort.Revealed && Calm && Others(counts.Length - 1)) { Show(Scenes.Reveal(Voice)); return; } } if (Cordon != null) counts[0] = Had(0) + Cordon.Down; if (Police != null) { Police.Wanted = false; for (int i = 0; i < counts.Length; i++) if (Chapter.Goals[i].Id == "cops") Police.Wanted = !Met(i); }
        if (Abyss != null) { counts[0] = Math.Max(counts[0], Abyss.Ambushes); counts[1] = Math.Max(counts[1], Abyss.Rams); } if (Reactor != null) counts[0] = Math.Max(counts[0], Reactor.Phase - 1); if (Titans != null) counts[1] = Titans.Swallowed; if (Heavens != null) { if (Heavens.Last) counts[1] = Match.Taken; else counts[0] = Had(0) + Heavens.Planets; } if (Voyage != null) { if (Chapter.Id == "world") counts[0] = Voyage.Killed; else counts[2] = Voyage.Swallowed; } if (Hospital != null) Hospital.Short = !(Met(0) && Met(1)); Appetite(); if (Match == null ? Shore.Falls >= Rigour.Falls : Match.Ending == Ending.Lost /* here a fall is only a danger: who lies there is swallowed */) { Lose(); return; } if (Police is { Captured: true }) { Lose(); return; }
        News(dt); Turn(); if (Calm || given) { if (given || (AllMet() || Outgrown) && news.Count == 0) { Win(); return; } if (want != null) { Save(want); want = null; } }
        if ((look -= dt) > 0) return; look = 0.5f; Beat(); Remarks();
    }
    /// <summary>One turn in each of the first three chapters: a big fish comes for the hatchling; on the beach it is the hero's turn to frighten; in town a wound heals only out of the police's sight.</summary>
    void Turn()
    {
        if (Chapter.N > 3) return; Shore.Healing = Police == null ? Chapter.Id == "spawn" ? Shore.Big >= 0 && !Shore.Escaped ? 0.12f : 0.45f /* the fish's bites were healed twenty seconds later: it was no danger */ : 1.25f : Police.Level > 0 ? 0.25f : 0.9f; if (Chapter.Id == "beach") counts[3] = Had(3) + Shore.Frightened;
        if (Chapter.Id == "spawn" && Shore.Big < 0 && !Shore.Escaped && (counts[0] >= 16 || Hero.R > 0.2f) && Calm && (World.Island.HeightAt(Hero.X, Hero.Z) < -0.05f || Others(2)) /* not while it stands on dry sand */) { Shore.Send(); Say("The big fish has noticed you.", true); }
    }
    void Ate(int f, Monster by) { Heavens?.Ate(f, true); Voyage?.Ate(f); Shore.Ate(f, by); int k = World.Food.Kind[f]; if (Act != Act.Play) return; Police?.Ate(f, by); Army?.Ate(f, by); if (Hospital != null) { string q = Hospital.Ate(f); for (int i = 0; i < counts.Length; i++) { string id = Chapter.Goals[i].Id; if (q != null && (id == q || q == "medic" && id == "staff")) counts[i]++; } if (q == "pats" && speaking <= 0) Say("It took the patient and the bed."); return; } for (int i = 0; i < counts.Length; i++) if (Counts(Chapter.Id, Chapter.Goals[i].Id, k)) counts[i]++; }
    public event Action<int> GoalMet; string want;
    void Reached(int i)
    {
        GoalMet?.Invoke(i); var g = Chapter.Goals[i]; if (g.Id is "staff" or "pats" && !(Met(0) && Met(1))) { } else if (i < texts.Goal.Length && (height[i] <= 0 || height[i] <= g.HeightM * 1.001)) Told(Titans is { Finished: true } && i == 0 && Growth.ModelHeight * Hero.R < height[0] - 0.01 ? "The city is finished. Ascend." : texts.Goal[i]);   /* a raised size has no recorded line with its number */
        if (!g.Bonus && !AllMet()) want = Fill(g.Text).Replace("{height}", Size(height[i]));
    }
    /// <summary>A height in the player's own units: the caller is asked for {length 3.7}; without an answer, metres.</summary>
    string Size(double m) { string q = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{length {m}}}"), a = Words(q); return a == q ? $"{m:0.##} m" : a; }
    bool AllMet() { for (int i = 0; i < counts.Length; i++) if (!Chapter.Goals[i].Bonus && !Met(i)) return false; return true; }
    /// <summary>A moment in which nobody minds a scene.</summary>
    bool Calm => Match is { Finale: not null } /* one of two became the star, and the other fell in */ || Hero.Alive && Hero.Downed <= 0 && !Hero.Air && Hero.Health >= 0.35f;
    /// <summary>Two together where everybody swallows whoever is much smaller (chapters 9 and 10): a meal makes more of the smaller one, so that it keeps up.</summary>
    float Catch(Monster m, Monster o) => Match != null && o is { Alive: true } && o.R > m.R ? MathF.Min(6, MathF.Pow(o.R / m.R, 3)) : 1;
    /// <summary>Once its size is reached the hero fills up, so that a long stay does not finish the next chapter in advance (web: appetite).</summary>
    void Appetite() { if (Heavens != null || Chapter.Id == "world") { float k = Heavens != null ? Heavens.Last ? 1.3f : 1 : Voyage.Held ? 0 : Voyage.Killed > 0 ? 1.5f : 1; Hero.GrowthMul = k * Catch(Hero, Friend); if (Friend != null) Friend.GrowthMul = k * Catch(Friend, Hero); return; } if (Chapter.Or != null) return; /* growing on is a way out here */ for (int i = height.Length - 1; i >= 0; i--) /* the last size: chapter 10 has two */ if (height[i] > 0) { float g = (float)height[i]; float more = Titans?.Scraps ?? 1; Hero.GrowthMul = more * Catch(Hero, Friend) * Pace * (1 - Num.Clamp01((Growth.ModelHeight * Hero.R - g) / ((Full - 1) * g))); if (Friend != null) Friend.GrowthMul = more * Catch(Friend, Hero) * Pace * (1 - Num.Clamp01((Growth.ModelHeight * Friend.R - g) / ((Full - 1) * g))); return; } }

    void Beat()
    {
        if (beaten || Seconds < beatAt || !Calm || From != null) return; Scene s = null;
        if (Chapter.Id == "spawn" && counts[0] >= 12) s = Scenes.Gull(Voice);
        else if (Chapter.Id == "beach" && Hero.R >= 0.5f && Hero.R < 0.72f && Bystander(Hero.R < 0.66f)) { s = Scenes.Lifeguard(Voice); Hero.Yaw = Hero.PrevYaw = MathF.Atan2(Places.Witness.X - Hero.X, Places.Witness.Z - Hero.Z); }   // they look at each other
        if (s != null) { beaten = true; Show(s); }
    }
    bool Bystander(bool clear = false)
    {
        float best = clear ? 15 * 15 : 55 * 55; int b = -1; var F = World.Food; for (int i = 0; i < Shore.Count; i++) { int f = Shore.Index(i); if (!F.Alive[f] || (Core.Story.Shore.TribeOf(F.Kind[f]) & Tribe.Person) == 0) continue; float dx = F.X[f] - Hero.X, dz = F.Z[f] - Hero.Z, q = dx * dx + dz * dz; if (q > (clear ? 25 : 16) && q < best && (!clear || Places.Sees(new(F.X[f], F.Y[f], F.Z[f])))) { best = q; b = f; } }
        if (b < 0) return false; Places.Witness = new(F.X[b], F.Y[b], F.Z[b]); stander = b; return true;
    }
    public int Stander => stander;

    // ------------------------------------------------------------------ voices
    /// <summary>Goals speak at once; everything else waits until nobody speaks, and each line is said once.</summary>
    readonly Queue<string> news = new(); float newsFor;
    /// <summary>The line of a goal: at once over anything else, but two goals reached together speak one after the other, before the chapter ends.</summary>
    void Told(string text) { if (text != null) news.Enqueue(text); }
    void News(float dt) { if ((newsFor -= dt) > 0 || news.Count == 0) return; var text = news.Dequeue(); newsFor = Voice.Find(text).Dur + 0.4f; Say(text, true); }
    /// <summary>A headline that comes while somebody speaks waits for the end of the sentence: it used to be lost for good.</summary>
    void News(string text) { if (speaking > 0 && text == text.ToUpperInvariant() && !said.Contains(text) && !later.Contains(text)) later.Enqueue(text); else Say(text); } readonly Queue<string> later = new();
    void Say(string text, bool now = false) { if (text == null || !said.Add(text) || speaking > 0 && !now) return; var l = Voice.Find(text); Spoken.Add(new(l, l.Dur + 0.25f)); speaking = l.Dur + 0.6f; quiet = 0; Uttered?.Invoke(text); }
    void Remarks()
    {
        if (speaking > 0) return; var F = World.Food;
        if (quiet > 5) foreach (var m in texts.Remarks) if (!said.Contains(m.Line)) for (int i = 0; i < Shore.Count; i++) { int f = Shore.Index(i); if (!F.Alive[f] || Core.Story.Shore.Of(F.Kind[f]).Name != m.Kind) continue; float dx = F.X[f] - Hero.X, dz = F.Z[f] - Hero.Z, d = m.Within + 4 * Hero.R; if (dx * dx + dz * dz < d * d) { Say(m.Line); return; } }
        if (quiet < 14) return; var a = texts.Ambient; var b = texts.Bystanders; bool near = b.Length > 0 && Bystander(); if (near && stander >= 0 && (ambient & 1) == 0 || a.Length == 0) { if (b.Length > 0) Say(b[(ambient / 2) % b.Length]); } else Say(a[(ambient / 2) % a.Length]); ambient++; quiet = 0;
    }

    /// <summary>The police radio, in the recorded words; two versions where there are two.</summary>
    void Hear(Radio r) { var a = StoryTexts.Radio(r); foreach (var s in a) if (!said.Contains(s)) { Say(s, r is Radio.OfficerDown or Radio.Lost); return; } }

    /// <summary>The army's radio.</summary>
    void Hear(Order o) { foreach (var s in StoryTexts.Orders(Chapter.Id, o)) if (!said.Contains(s)) { Say(s, o is Order.Breach or Order.Out); return; } }
    /// <summary>The sonar crew on the radio, a trawler, and the narrator about the machine.</summary>
    void Hear(Sonar e)
    {
        Say(e switch { Sonar.Surface => "Contact bearing zero-four-zero. Large. Organic.", Sonar.Dived => "Contact lost. It went under the cold layer.", Sonar.Sweep => "FERROX, sweep the bay. Slowly. It bites.", Sonar.Wading => "Unit is wading. Water to the knee joints.", Sonar.Pong => "Ping. Ping. Ping. Sir, something pinged back.", Sonar.Rising => "Contact rising fast under the ferry. Brace, ferry.",
            Sonar.Reef => "I have it. No. That is a reef. I have a reef.", Sonar.Growing => "It is growing. Somebody tell it to stop growing.", Sonar.Nets => "The nets were full. Now there are no nets.", Sonar.Lost => said.Contains("Target lost. The unit seems annoyed.") ? "FERROX lost you. It is questioning a lighthouse." : "Target lost. The unit seems annoyed.", _ => null });
    }
    /// <summary>The machine speaks for itself; the narrator when it lies open.</summary>
    void Hear(Machine e)
    {
        if (e == Machine.Melt) { Say("CORE BREACH. THIS UNIT REGRETS THE ERROR.", true); return; } if (e == Machine.Open) { Say(said.Contains("FERROX is down. Charge the breath. All of it.") ? "GYRO FAULT. UNIT IS HORIZONTAL. STAND BY." : "FERROX is down. Charge the breath. All of it.", true); return; }
        Say(e switch { Machine.Begin => "TARGET ACQUIRED. THREAT LEVEL: REVISED UPWARD.", Machine.Hit => "ARMOR 82 PERCENT. WITHIN TOLERANCE.", Machine.Arm => "LEFT ARM OFFLINE. REROUTING TO RIGHT ARM.", Machine.Two => "PHASE TWO. SAFETY LIMITERS: DISENGAGED.", Machine.Heat => "COOLANT LOW. REACTOR TEMPERATURE: IMPOLITE.", Machine.Low => "ARMOR 31 PERCENT. REQUESTING NEW ARMOR.", Machine.Three => "OPTICS CRACKED. TARGET IS NOW TWO TARGETS.",
            Machine.Down => said.Contains("GYRO FAULT. UNIT IS HORIZONTAL. STAND BY.") ? null : "GYRO FAULT. UNIT IS HORIZONTAL. STAND BY.", Machine.Charge => "WARNING. RADIATION SOURCE CHARGING NEARBY.", Machine.Up => "RIGHTING. UNIT IS VERTICAL. THREAT RESUMES.", _ => null }, e is Machine.Two or Machine.Three or Machine.Charge);
    }
    /// <summary>The newspapers of the city.</summary>
    void Hear(Press e) => Say(e switch { Press.Start => "THREE MONSTERS NOW. MAYOR \"DISAPPOINTED\".", Press.Tower => "GIANT APE CLIMBS TOWER, FINDS IT SHORT, EATS IT.", Press.Subway => "GIANT RAT SEEN IN SUBWAY. SUBWAY NOT SEEN SINCE.", Press.Insurers => "INSURERS RECLASSIFY CITY AS \"ACT OF MONSTERS\".", Press.Army => "ARMY ASKS PUBLIC FOR IDEAS. \"ANY IDEAS,\" IT ADDS.", Press.Property => "PROPERTY PRICES DOWN. PROPERTY ALSO DOWN.",
        Press.Zoo => "ZOO OFFERS REWARD FOR APE. ZOO WITHDRAWS OFFER.", Press.Order => "EVACUATION IS ORDERLY, SAYS MAN RUNNING.", Press.Overcast => "OVERCAST. CAUSE OF OVERCAST: THE TALL ONE.", Press.Large => "SCIENTISTS CONFIRM THE MONSTERS ARE \"LARGE\".", _ => "Bigger than both rivals. They have noticed." });
    /// <summary>Where the next open goal is to be found, for the map and the test player; false: anywhere.</summary>
    public bool Next(out float x, out float z, Monster me = null)
    {
        me ??= Hero; x = z = 0; if (Heavens is { Last: false, SunEaten: false } sky && me.R >= sky.ForSun) { (x, z) = sky.Due(me, Had(0)); return true; } if (Hospital is { Seen: false } h) { x = h.Lot.X; z = h.Lot.Z; return true; }
        if (Chapter.Id == "spawn" && Shore.Big >= 0 && !Shore.Hunted && !Shore.Escaped && Others(2)) { x = World.Food.X[Shore.Big]; z = World.Food.Z[Shore.Big]; return true; }   /* it waits off the beach, and nobody gets away from what he has not met */
        if (Cordon is { } k) { if (!Met(0)) { var b = k.Nearest(me.X, me.Z, true); if (b != null) { x = b.X; z = b.Z; return true; } } for (int i = 0; i < counts.Length; i++) if (Chapter.Goals[i].Id == "out" && !Met(i)) { (x, z) = k.Exit; return true; } }
        if (Abyss is { } sea && !Met(0)) { int f0 = sea.Prey(me.X, me.Z, true); if (f0 >= 0) { x = World.Food.X[f0]; z = World.Food.Z[f0]; return true; } }
        if (Fort is { } f) { if (f.Chase) { (x, z) = f.SeaFor(me); return true; } Structure b = null; float bd = 1e9f; for (int i = 0; i < counts.Length; i++) if (Work(Chapter.Goals[i].Id) is { } w && !Met(i) && f.Nearest(w, me.X, me.Z) is { } q) { float d = MathF.Abs(q.X - me.X) + MathF.Abs(q.Z - me.Z); if (d < bd) { bd = d; b = q; } } if (b != null) { x = b.X; z = b.Z; return true; } }
        return false;
    }
    /// <summary>The hospital's loudspeakers and its people.</summary>
    void Hear(Ward e, int floor)
    {
        switch (e) { case Ward.CodeBlack: Say("Code Grey, ground floor. Code Grey is not a drill.", true); break; case Ward.Admit: Say("Bay 2, unloading now. Why is everyone leaving?"); break; case Ward.Taser or Ward.Lost: Say("Front desk to anyone. It's in Reception. It's big."); break; case Ward.Floor: Say(said.Contains("All staff to the stairwells. Quietly. Do not run.") ? "Correction. Run." : "All staff to the stairwells. Quietly. Do not run."); break; }
    }

    // ------------------------------------------------------------------ the end
    /// <summary>The hero as the next chapter will find it.</summary>
    public Life Now() { var l = new Life { HeightM = Ladder.Height(Hero.R), Eaten = Entry.Eaten + Hero.Eaten, Seconds = Entry.Seconds + Seconds }; l.Gone.AddRange(Entry.Gone); if (Voyage is { } v11 && Match.Kept >= 0) foreach (var q in Match.Minds) if (q.M.Id != Match.Kept) l.Gone.Add(q.M.Species); if (Heavens is { Rival.Alive: false }) l.Gone.Add(Other); if ((Titans != null || Voyage != null) && Match != null) foreach (var n in Match.Notices) if (n.What == Modes.News.Swallowed && (n.Who == Hero.Id || Friend != null && n.Who == Friend.Id) && n.Whom >= 0 && World.Monsters[n.Whom].Species is var sp && !l.Back.Contains(sp)) l.Back.Add(sp); for (int i = 0; i < 5; i++) { l.Levels[i] = Hero.Powers.Level((Power)i); l.Counts[i] = Hero.Powers.Have((Power)i); } return l; }
    /// <summary>What the checkpoint had counted already: the roadblocks, planets and bathers of a new try begin at nought.</summary>
    int Had(int goal) => From != null && From.Counts.TryGetValue(Chapter.Goals[goal].Id, out int n) ? n : 0;
    void Save(string name)
    {
        if (World.Cheated) return; var c = new Checkpoint { Chapter = Chapter.Id, Name = name, Hero = Now(), Tries = From?.Tries ?? 0 }; for (int i = 0; i < counts.Length; i++) { if (counts[i] > 0) c.Counts[Chapter.Goals[i].Id] = counts[i]; if (told[i]) c.Got.Add(Chapter.Goals[i].Id); } Checked = c; if (Profile.Check == null || Profile.Check.Chapter == Chapter.Id || !Profile.Done.Contains(Chapter.Id)) Profile.Check = c;   /* an old chapter played again leaves the place in the one that is not done yet alone */
    }
    /// <summary>No bus before the lens in the last picture. The police's cars and what a chapter itself put there stay.</summary>
    void Sweep(float r) { var F = World.Food; for (int i = 0; i < F.Count; i++) if (F.Alive[i] && (FoodKind)F.Kind[i] is (FoodKind.Car or FoodKind.Truck) && !Shore.Owns(i) && (F.X[i] - Hero.X) * (F.X[i] - Hero.X) + (F.Z[i] - Hero.Z) * (F.Z[i] - Hero.Z) < r * r) F.Remove(i); }
    /// <summary>The chapter counts as done (core/Play/Cheats.cs).</summary>
    public void Give() => given = true; bool given;
    void Win() { if (Chapter.Id is "wanted" or "mercy" or "cordon") Sweep(16 * Hero.R + 10); Leaves = Now(); Rewards = World.Cheated ? new() : Progress.Rewards.Finish(Profile, Chapter.Id, Leaves); ending = true; if (Hospital is { } h && h.Inside(Hero.X, Hero.Z, 2)) { /* the end is filmed on the street before the doors: indoors there is no room for a lens */ var (x, z) = h.Of(0, -h.Lot.Front); Hero.X = Hero.PrevX = x; Hero.Z = Hero.PrevZ = z; Hero.Y = Hero.PrevY = World.Island.HeightAt(x, z); Hero.Yaw = Hero.PrevYaw = h.Lot.Turn + 0.9f; } if (Reactor != null) Born(); Show(Reactor != null ? Scenes.Fallout(Voice) : Heavens is { Last: true } ? Scenes.Nothing(Voice) : Chapter.Id == "world" ? Scenes.StepOff(Voice) : Fort != null ? Scenes.AtSea(Voice) : Scenes.Closing(Last(Chapter), texts.Second, Voice)); }
    static Works? Work(string goal) => goal switch { "radar" => Works.Radar, "fuel" => Works.Fuel, "barracks" => Works.Barracks, "hangar" => Works.Hangar, _ => null };
    /// <summary>The chapter's last line as it was recorded: without its second sentence where that is a line of its own.</summary>
    public static string Last(Chapter c) { if (StoryTexts.Of(c.Id).Close is { } own) return own; string s = c.After, t = StoryTexts.Of(c.Id).Second; return t != null && s.EndsWith(t) ? s[..^t.Length].TrimEnd() : s; }
    void Lose() { Act = Act.Lost; Hold(true); if (Profile.Check?.Chapter == Chapter.Id) Profile.Check.Tries++; speaking = 0; Say(texts.Fail ?? "", true); }
}
