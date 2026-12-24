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

    public readonly World World; public readonly Chapter Chapter; public readonly Profile Profile; public readonly Monster Hero; public readonly Voice Voice; public readonly ShoreLife Shore; public readonly Places Places; public readonly Life Entry; public readonly Rigour Rigour; public readonly Police Police; public readonly ICover Town; public readonly Crossings Net; public readonly Checkpoint From;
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
        World = w; Chapter = c; Profile = p; Voice = voice ?? new Voice(); From = from?.Chapter == c.Id ? from : null; Entry = From?.Hero ?? StoryMap.Entry(p, c); texts = StoryTexts.Of(c.Id); Rigour = Rigour.Of(p.StoryLevel); rnd = new Rng(w.Setup.Seed * 31 + (uint)c.N);
        int n = c.Goals.Length; counts = new int[n]; got = new bool[n]; told = new bool[n]; height = new double[n]; float r = (float)(Entry.HeightM / Growth.ModelHeight), a = Core.Story.Shore.Place(w.Island), d = w.Island.CoastAt(a) + (c.N == 1 ? 1.2f : 3); double came = p.Enter.TryGetValue(c.Id, out var e) && c.N > 1 ? StoryMap.Entry(p, c).HeightM : c.EnterM;
        for (int i = 0; i < n; i++) { var g = c.Goals[i]; height[i] = g.HeightM > 0 ? Math.Max(g.HeightM, Step_ * came) : 0; if (From != null) { counts[i] = From.Counts.GetValueOrDefault(g.Id); told[i] = got[i] = From.Got.Contains(g.Id); } }
        float hx = MathF.Cos(a) * d, hz = MathF.Sin(a) * d, yaw = MathF.Atan2(-hx, -hz); (float X, float Z, float Dx, float Dz) at = default; if (c.Id == "wanted") { Net = w.Town != null ? Crossings.Of(w.Town) : Crossings.Grid(w); at = Downtown.Start(w.Island, a, Net); Town = w.Town ?? (ICover)new BlockTown(w.Island); w.Obstacles ??= new TownWalls(Town); float kerb = w.Town != null ? 9.6f : 8.6f; hx = at.X + kerb * (at.Dx != 0 ? at.Dx : 1); hz = at.Z + kerb * (at.Dz != 0 ? at.Dz : 1); yaw = MathF.Atan2(at.Dx, at.Dz); }   // out of the alley onto a back street
        Hero = w.Add(new Monster(w.Setup.Hero, hx, hz, r, yaw) { IsPlayer = true }); for (int i = 0; i < 5; i++) { Hero.Powers.SetLevel((Power)i, Entry.Levels[i]); Hero.Powers.SetHave((Power)i, (int)Math.Min(1e9, Entry.Counts[i])); }
        Hero.Powers.Allowed = q => q != Power.Atomic || c.N >= 8;   /* the Atomic Breath is FISSION's */
        Shore = w.Town != null && Town != null ? Downtown.Fill(w, Net, at.X, at.Z, w.Setup.Seed, w.Town) : Town != null ? Downtown.Fill(w, at.X, at.Z, w.Setup.Seed, Town) : Core.Story.Shore.Fill(w, a, w.Setup.Seed, 2, c.N == 2); Shore.Hero = Hero; Shore.Harm = Rigour.Harm; w.Systems.Add(Shore);
        if (Town != null) { Police = new Police(w, Hero, Shore, Town, w.Setup.Seed, Net) { Harm = Rigour.Harm }; Police.Said += Hear; w.Systems.Add(Police); }
        w.Systems.Add(this); Places = new Places(w, Hero, a) { Town = Town }; if (Town != null) Places.Streets(at.X, at.Z, at.Dx, at.Dz, w.Town != null); beatAt = 12;
        if (!scenes) { Begin(); return; }
        if (From != null) { Say(From.Name); Begin(); return; }
        if (c.N == 1 && !p.SeenIntro) soon.Enqueue(Scenes.Newsreel(Voice)); soon.Enqueue(Scenes.Opening(c, Voice, Fill(c.Since), Fill(c.Tip))); Next();
    }
    /// <summary>Keys and heights stand in the texts as {dive}, {height}: the caller may fill in its own words.</summary>
    readonly Func<string, string> Words = s => s; string Fill(string s) => Words(s ?? "");
    /// <summary>A height in the player's own units: the caller is asked for {length 3.7}; without an answer, metres.</summary>
    string Size(double m) { string q = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{length {m}}}"), a = Words(q); return a == q ? $"{m:0.##} m" : a; }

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
    void Hold(bool on) { Shore.Safe = on; if (on) { Hero.In = default; Hero.GrowthMul = 0; } else Hero.GrowthMul = 1; if (Friend != null) { if (on) Friend.In = default; Friend.GrowthMul = Hero.GrowthMul; } }
    /// <summary>Somebody comes to play along: as big as the hero is now, beside it.</summary>
    public Monster Join()
    {
        var h = Hero; float a = h.Yaw + MathF.PI / 2, d = 1.4f * h.R + 0.3f; Friend = World.Add(new Monster(h.Species, h.X + MathF.Sin(a) * d, h.Z + MathF.Cos(a) * d, h.R, h.Yaw) { IsPlayer = true, GrowthMul = h.GrowthMul }); for (int i = 0; i < 5; i++) { Friend.Powers.SetLevel((Power)i, h.Powers.Level((Power)i)); Friend.Powers.SetHave((Power)i, h.Powers.Have((Power)i)); } Friend.Powers.Allowed = h.Powers.Allowed; Shore.Friend = Friend; return Friend;
    }
    /// <summary>On a guest: that monster is the friend.</summary>
    public void Take(Monster m) { Friend = m; Shore.Friend = m; }
    /// <summary>The bigger of the two.</summary>
    float Best => Friend is { Alive: true } f ? MathF.Max(f.R, Hero.R) : Hero.R;

    /// <summary>Once per picture, in real seconds, before the world's steps.</summary>
    public void Frame(float dt)
    {
        if (riseT >= 0) riseT += dt; if (speaking > 0) speaking -= dt; if (Scene == null) return; int was = Cues.Count; Scene.Step(dt, Cues); Hear(was); if (Scene.Over) After();
    }
    public void Skip() { if (Scene == null) return; int was = Cues.Count; if (!Scene.Skip(Cues)) return; bool reel = Scene.Scene.Id == "newsreel"; Hear(was); speaking = 0; if (Scene.Over) After(); if (reel && Act == Act.Scene) Say("Newsreel skipped. History happened anyway."); }
    void After() { string id = Scene.Scene.Id; Scene = null; if (Follows) { if (id == "newsreel") Places.Sunk = false; return; } if (id == "newsreel") { Profile.SeenIntro = true; Places.Sunk = false; } if (ending) { Act = Act.Won; return; } if (soon.Count > 0) Next(); else Begin(); }
    void Hear(int from)
    {
        for (int i = from; i < Cues.Count; i++) switch (Cues[i].Kind)
            {
                case CueKind.Say: { var l = Voice.Find(Cues[i].Text); Spoken.Add(new(l, Cues[i].Dur)); speaking = l.Dur; break; }
                case CueKind.Sink: Places.Sunk = true; break; case CueKind.Rise: Places.Sunk = false; if (riseT < 0) riseT = 0; risen = true; break; case CueKind.Scare: Shore.Scare = Cues[i].Value; break;
            }
    }
    // ---- online: what the host tells its guest (core/Net/StoryNet.cs)
    /// <summary>A line outside of the scenes was said.</summary>
    public event Action<string> Uttered; public static readonly string[] SceneIds = { "newsreel", "opening", "gull", "lifeguard", "closing" };
    public void TellScene(string id) { var s = id switch { "newsreel" => Scenes.Newsreel(Voice), "opening" => Scenes.Opening(Chapter, Voice, Fill(Chapter.Since), Fill(Chapter.Tip)), "gull" => Scenes.Gull(Voice), "lifeguard" => Scenes.Lifeguard(Voice), _ => Scenes.Closing(Last(Chapter), texts.Second, Voice) }; if (id == "lifeguard") Bystander(true); Show(s); if (id == "newsreel" || Chapter.N == 1 && id == "opening" && !risen) riseT = -1; }
    /// <summary>Nothing has begun yet.</summary>
    public void TellWait() { Act = Act.Scene; Hold(true); }
    public void TellPlay(float seconds) { if (Scene != null || Act != Act.Play) Begin(); Seconds = seconds; }
    public void TellGoal(int i, int count, bool done) { if ((uint)i >= (uint)counts.Length) return; counts[i] = count; if (done && !told[i]) { told[i] = true; if (height[i] > 0) got[i] = true; GoalMet?.Invoke(i); } }
    public void TellEnd(Act a) { Scene = null; Act = a; Hold(true); } public void TellLine(string text) { var l = Voice.Find(text); Spoken.Add(new(l, l.Dur + 0.25f)); }
    public bool Told(int i) => told[i];
    /// <summary>The friend has gone, or is back beside the hero.</summary>
    public void Part(bool away) { if (Friend == null) return; Friend.Alive = !away; Shore.Friend = away ? null : Friend; if (!away) { var h = Hero; float a = h.Yaw + MathF.PI / 2, d = 1.4f * h.R + 0.3f; Friend.X = Friend.PrevX = h.X + MathF.Sin(a) * d; Friend.Z = Friend.PrevZ = h.Z + MathF.Cos(a) * d; Friend.Y = Friend.PrevY = h.Y; Friend.Downed = 0; } }
    public (Vector3 Eye, Vector3 Look, float Fov) View() => Places.Set(Scene.Now());

    // ------------------------------------------------------------------ goals
    public int GoalCount => Chapter.Goals.Length; public int Count(int i) => counts[i]; public double HeightOf(int i) => height[i];
    /// <summary>Is a goal met? A size once reached stays reached, whatever the hero loses after it.</summary>
    public bool Met(int i) { var g = Chapter.Goals[i]; if (g.Id == "shake") return Police.Clear && Others(i); return height[i] > 0 ? got[i] : counts[i] >= Math.Max(1, g.Count); }
    bool Others(int but) { for (int i = 0; i < counts.Length; i++) if (i != but && !Chapter.Goals[i].Bonus && !Met(i)) return false; return true; }
    /// <summary>Everything is done but losing the police.</summary>
    public bool OnlyShake { get { for (int i = 0; i < counts.Length; i++) if (Chapter.Goals[i].Id == "shake") return Others(i); return false; } }
    /// <summary>The chapter's other way out: so big that nobody can stop it.</summary>
    public bool Outgrown => Chapter.Or is { HeightM: > 0 } o && Growth.ModelHeight * Best >= o.HeightM;
    /// <summary>0..1 of the way.</summary>
    public float Share(int i) => height[i] > 0 ? got[i] ? 1 : (float)Math.Min(1, Growth.ModelHeight * Best / height[i]) : Num.Clamp01(counts[i] / (float)Math.Max(1, Chapter.Goals[i].Count));
    /// <summary>What counts for a goal. Chapter 2 asks for what lives on the sand: with the fish its marks led out to sea and nobody saw the beach.</summary>
    static bool Counts(string chapter, string goal, int kind) { var t = Core.Story.Shore.TribeOf(kind); return goal switch { "sea" => chapter == "beach" ? (t & Tribe.Sand) != 0 : (t & Tribe.Life) != 0 && (t & (Tribe.Dog | Tribe.Person)) == 0, "dog" => (t & Tribe.Dog) != 0, "people" => (t & Tribe.Person) != 0 && (t & Tribe.Officer) == 0, "cops" => (t & Tribe.Officer) != 0, _ => false }; }
    public bool Wanted(int kind) { for (int i = 0; i < counts.Length; i++) if (!Met(i) && Counts(Chapter.Id, Chapter.Goals[i].Id, kind)) return true; return false; }

    // ------------------------------------------------------------------ the rules, 60 times a second
    int read; SimEvent last; float look, beatAt, quiet, speaking; int ambient, stander; bool beaten; readonly HashSet<string> said = new();
    public void Step(World w, float dt)
    {
        if (Follows) return; /* the list is emptied by the caller, not in every step: go on behind the last one seen */
        var E = w.Events; int i0 = read > 0 && E.Count >= read && E[read - 1] == last ? read : 0; for (int i = i0; i < E.Count; i++) { var e = E[i]; if (e.Kind == EventKind.Eat && e.Target >= 0 && (e.Actor == Hero.Id || Friend != null && e.Actor == Friend.Id)) Ate(e.Target, e.Actor == Hero.Id ? Hero : Friend); } read = E.Count; if (read > 0) last = E[read - 1];
        if (Act != Act.Play) return; Seconds += dt; quiet += dt; float h = Growth.ModelHeight * Best; if (Hero.Downed > 0) Hero.In = default; if (Friend is { Downed: > 0 }) Friend.In = default;
        for (int i = 0; i < height.Length; i++) if (height[i] > 0 && !got[i] && h >= height[i] - 1e-4) got[i] = true;
        for (int i = 0; i < told.Length; i++) if (!told[i] && Met(i) && !Chapter.Goals[i].Last) { told[i] = true; Reached(i); }
        if (Police != null) { Police.Wanted = false; for (int i = 0; i < counts.Length; i++) if (Chapter.Goals[i].Id == "cops") Police.Wanted = !Met(i); }
        Appetite(); if (Shore.Falls >= Rigour.Falls || Police is { Captured: true }) { Lose(); return; }
        if (Calm) { if (AllMet() || Outgrown) { Win(); return; } if (want != null) { Save(want); want = null; } }
        if ((look -= dt) > 0) return; look = 0.5f; Beat(); Remarks();
    }
    void Ate(int f, Monster by) { Shore.Ate(f, by); int k = World.Food.Kind[f]; if (Act != Act.Play) return; Police?.Ate(f); for (int i = 0; i < counts.Length; i++) if (Counts(Chapter.Id, Chapter.Goals[i].Id, k)) counts[i]++; }
    public event Action<int> GoalMet; string want;
    void Reached(int i)
    {
        GoalMet?.Invoke(i); var g = Chapter.Goals[i]; if (i < texts.Goal.Length && (height[i] <= 0 || height[i] <= g.HeightM * 1.001)) Say(texts.Goal[i], true);   /* a raised size has no recorded line with its number */
        if (!g.Bonus && !AllMet()) want = Fill(g.Text).Replace("{height}", Size(height[i]));
    }
    bool AllMet() { for (int i = 0; i < counts.Length; i++) if (!Chapter.Goals[i].Bonus && !Met(i)) return false; return true; }
    /// <summary>A moment in which nobody minds a scene.</summary>
    bool Calm => Hero.Alive && Hero.Downed <= 0 && !Hero.Air && Hero.Health >= 0.35f;
    /// <summary>Once its size is reached the hero fills up, so that a long stay does not finish the next chapter in advance (web: appetite).</summary>
    void Appetite() { if (Chapter.Or != null) return; /* growing on is a way out here */ for (int i = 0; i < height.Length; i++) if (height[i] > 0) { float g = (float)height[i]; Hero.GrowthMul = 1 - Num.Clamp01((Growth.ModelHeight * Hero.R - g) / ((Full - 1) * g)); if (Friend != null) Friend.GrowthMul = 1 - Num.Clamp01((Growth.ModelHeight * Friend.R - g) / ((Full - 1) * g)); return; } }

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
    void Say(string text, bool now = false) { if (text == null || !said.Add(text) || speaking > 0 && !now) return; var l = Voice.Find(text); Spoken.Add(new(l, l.Dur + 0.25f)); speaking = l.Dur + 0.6f; quiet = 0; Uttered?.Invoke(text); }
    void Remarks()
    {
        if (speaking > 0) return; var F = World.Food;
        if (quiet > 5) foreach (var m in texts.Remarks) if (!said.Contains(m.Line)) for (int i = 0; i < Shore.Count; i++) { int f = Shore.Index(i); if (!F.Alive[f] || Core.Story.Shore.Of(F.Kind[f]).Name != m.Kind) continue; float dx = F.X[f] - Hero.X, dz = F.Z[f] - Hero.Z, d = m.Within + 4 * Hero.R; if (dx * dx + dz * dz < d * d) { Say(m.Line); return; } }
        if (quiet < 14) return; var a = texts.Ambient; var b = texts.Bystanders; bool near = b.Length > 0 && Bystander(); if (near && stander >= 0 && (ambient & 1) == 0 || a.Length == 0) { if (b.Length > 0) Say(b[(ambient / 2) % b.Length]); } else Say(a[(ambient / 2) % a.Length]); ambient++; quiet = 0;
    }

    /// <summary>The police radio, in the recorded words; two versions where there are two.</summary>
    void Hear(Radio r) { var a = StoryTexts.Radio(r); foreach (var s in a) if (!said.Contains(s)) { Say(s, r is Radio.OfficerDown or Radio.Lost); return; } }

    // ------------------------------------------------------------------ the end
    /// <summary>The hero as the next chapter will find it.</summary>
    public Life Now() { var l = new Life { HeightM = Growth.ModelHeight * Hero.R, Eaten = Entry.Eaten + Hero.Eaten, Seconds = Entry.Seconds + Seconds }; l.Gone.AddRange(Entry.Gone); for (int i = 0; i < 5; i++) { l.Levels[i] = Hero.Powers.Level((Power)i); l.Counts[i] = Hero.Powers.Have((Power)i); } return l; }
    void Save(string name)
    {
        var c = new Checkpoint { Chapter = Chapter.Id, Name = name, Hero = Now(), Tries = From?.Tries ?? 0 }; for (int i = 0; i < counts.Length; i++) { if (counts[i] > 0) c.Counts[Chapter.Goals[i].Id] = counts[i]; if (told[i]) c.Got.Add(Chapter.Goals[i].Id); } Profile.Check = Checked = c;
    }
    void Win() { Leaves = Now(); Rewards = Progress.Rewards.Finish(Profile, Chapter.Id, Leaves); ending = true; Show(Scenes.Closing(Last(Chapter), texts.Second, Voice)); }
    /// <summary>The chapter's last line as it was recorded: without its second sentence where that is a line of its own.</summary>
    public static string Last(Chapter c) { string s = c.After, t = StoryTexts.Of(c.Id).Second; return t != null && s.EndsWith(t) ? s[..^t.Length].TrimEnd() : s; }
    void Lose() { Act = Act.Lost; Hold(true); if (Profile.Check?.Chapter == Chapter.Id) Profile.Check.Tries++; speaking = 0; Say(texts.Fail ?? "", true); }
}
