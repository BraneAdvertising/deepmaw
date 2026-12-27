using System;
using System.Collections.Generic;
using System.Globalization;

namespace Deepmaw.Core.Modes;

/// <summary>One thing the player can choose before a match: its values, and where in the rules it goes. Pages, the memory of the last choice, online rooms and the checks (test/ChoiceChecks.cs) all read this list; whoever adds a line here has it everywhere.</summary>
public sealed class Option
{
    public string Id, Label, Group, Hint = ""; /// <summary>Text null: the value is a size, told as a height.</summary>
    public (float Value, string Text)[] Of; public Func<MatchSetup, float> Get; public Action<MatchSetup, float> Set; /// <summary>Which rival it belongs to, or -1.</summary>
    public int Rival = -1; /// <summary>Asked on the first page; everything else is under Customize.</summary>
    public bool Quick; /// <summary>The host of an online room can choose it too.</summary>
    public bool Online; /// <summary>Only there: alone the same is asked in more detail.</summary>
    public bool Room; public bool Sized;
    /// <summary>The value nearest to this one, as a place in Of.</summary>
    public int At(float v) { int b = 0; float d = float.MaxValue; for (int i = 0; i < Of.Length; i++) { float q = MathF.Abs(MathF.Min(Of[i].Value, 1e6f) - MathF.Min(v, 1e6f)); if (q < d) { d = q; b = i; } } return b; }
}

/// <summary>What the player has chosen for one mode. Only what was really chosen is kept: everything else follows the mode's own rules (Setup.Duel ...), also when those change later.</summary>
public sealed class Choices
{
    public const float Never = float.MaxValue, Anyone = -1;
    public readonly ModeKind Mode; public Species Hero = Species.Deepmaw; /// <summary>0: another island every time.</summary>
    public uint Seed; public readonly Option[] Options; readonly Dictionary<string, float> mine = new(); readonly Func<MatchSetup> rules;
    /// <summary>rules: what to start from instead of the mode's own (online rooms).</summary>
    public Choices(ModeKind mode, Func<MatchSetup> rules = null, bool makes = false) { Mode = mode; this.rules = rules; Makes = makes; Options = makes ? Maker() : List(mode); }
    /// <summary>The second way to play Survival: things are made by typing them (Setup.Making).</summary>
    public readonly bool Makes;
    static Option[] Maker()
    {
        var l = new List<Option>(); Option A(string group, string id, string label, (float, string)[] of, Func<MatchSetup, float> get, Action<MatchSetup, float> set, bool quick, int rival = -1) { var o = new Option { Group = group, Id = id, Label = label, Of = of, Get = get, Set = set, Quick = quick, Rival = rival }; l.Add(o); return o; }
        A("Monsters", "rivals", "Monsters", new (float, string)[] { (0, "None, just build"), (1, "1"), (2, "2"), (3, "3") }, m => m.Rules.Peace ? 0 : m.Rules.Rivals.Count, (m, v) => { m.Rules.Peace = v < 1; Count(m.Rules, Math.Max(1, (int)v)); }, true).Hint = "None: no clock and no limit to what you make";
        A("Monsters", "young", "At the start they are", new (float, string)[] { (1, "Small, and grow"), (0, "Large already") }, m => m.Rules.Grows ? 1 : 0, (m, v) => { if (v > 0.5f) m.Rules.Young(); else { var s = Setup.Making(1); m.Rules.Grows = false; m.Rules.StartR = s.StartR; m.Rules.Truce = s.Truce; m.Rules.Length = s.Length; m.Rules.MonsterGrowth = s.MonsterGrowth; } }, true);
        A("The match", "length", "The helicopter comes", Clock(4, 6, 8, 12, 20), m => m.Rules.Length, (m, v) => m.Rules.Length = v, false);
        for (int k = 0; k < 3; k++) { int i = k; A("Monsters", $"r{i}.kind", i == 0 ? "Monster" : $"Monster {i + 1}", new (float, string)[] { (Anyone, "Random"), ((float)Species.Deepmaw, "Deepmaw"), ((float)Species.Gormaul, "Gormaul"), ((float)Species.Skritch, "Skritch"), ((float)Species.Ferrox, "Ferrox") }, m => i < m.Rules.Rivals.Count ? (float)m.Rules.Rivals[i].Species : float.NaN, (m, v) => { if (v >= 0 && i < m.Rules.Rivals.Count) m.Rules.Rivals[i].Species = (Species)(int)v; }, i == 0, i); }
        A("The world", "quarter", "Where", new (float, string)[] { (0, "Near the shore"), (1, "Middle of the town") }, m => m.Rules.Quarter, (m, v) => m.Rules.Quarter = (int)v, true);
        A("The world", "hour", "Time of day", new[] { (8, "Morning"), (13, "Day"), (17.5f, "Sunset"), (23, "Night") }, m => m.Hour, (m, v) => m.Hour = v, true); A("The world", "weather", "Weather", new (float, string)[] { ((float)Weather.Clear, "Clear"), ((float)Weather.Rain, "Rain"), ((float)Weather.Storm, "Storm"), ((float)Weather.Mist, "Mist"), ((float)Weather.Snow, "Snow"), ((float)Weather.Changing, "Changing") }, m => (float)m.Weather, (m, v) => m.Weather = (Weather)(int)v, false); return l.ToArray();
    }

    static readonly (float, string)[] OnOff = { (1, "On"), (0, "Off") }, Claws = { (0, "By size"), (1, "Level 1"), (2, "Level 2"), (3, "Level 3") };
    static (float, string)[] Steps(float from, float to, float step) { var l = new List<(float, string)>(); for (int i = 0; from + i * step <= to + 1e-3f; i++) { float v = MathF.Round((from + i * step) * 100) / 100; l.Add((v, v.ToString("0.##", CultureInfo.InvariantCulture) + "\u00d7")); } return l.ToArray(); }
    static (float, string)[] Clock(params int[] minutes) { var l = new List<(float, string)>(); foreach (int m in minutes) l.Add((60 * m, m == 0 ? "None" : m + ":00")); return l.ToArray(); }

    static Option[] List(ModeKind mode)
    {
        var l = new List<Option>(); bool duel = mode == ModeKind.Duel, free = mode == ModeKind.Free, feast = mode == ModeKind.Feast, foot = mode == ModeKind.Survival;
        Option A(string group, string id, string label, (float, string)[] of, Func<MatchSetup, float> get, Action<MatchSetup, float> set, bool online = true) { var o = new Option { Group = group, Id = id, Label = label, Of = of, Get = get, Set = set, Online = online }; l.Add(o); return o; }
        void Q(Option o) => o.Quick = true; Option Flag(string group, string id, string label, Func<Setup, bool> get, Action<Setup, bool> set, bool online = true) => A(group, id, label, OnOff, m => get(m.Rules) ? 1 : 0, (m, v) => set(m.Rules, v > 0.5f), online);
        // ---- first how many and how good: the rest is laid over it
        if (free) Q(A("Rivals", "rivals", "Rivals", new (float, string)[] { (0, "0"), (1, "1"), (2, "2"), (3, "3") }, m => m.Rules.Rivals.Count, (m, v) => Count(m.Rules, (int)v), false)); if (foot) Q(A("Monsters", "rivals", "Monsters", new (float, string)[] { (1, "1"), (2, "2"), (3, "3"), (4, "4") }, m => m.Rules.Rivals.Count, (m, v) => Count(m.Rules, (int)v), false));
        if (duel || free) Q(A("Rivals", "level", "Difficulty", Levels, m => m.Rules.Rivals.Count > 0 ? (float)m.Rules.Rivals[0].Level : 1, (m, v) => { foreach (var r in m.Rules.Rivals) r.Level = (Level)(int)v; if (duel) m.Rules.Army = Setup.Duel(1, Species.Gormaul, (Level)(int)v).Army; }, false));
        if (foot) { Q(A("The match", "length", "Survive for", Clock(3, 5, 8, 12, 20), m => m.Rules.Length, (m, v) => m.Rules.Length = v, false)); Q(A("Monsters", "appetite", "Monsters are", new[] { (0.25f, "Wary"), (0.55f, "Hungry"), (0.9f, "Relentless") }, m => m.Rules.Appetite, (m, v) => m.Rules.Appetite = v, false)); }
        // ---- you
        if (!foot)
        {
            var size = A("You", "size", "Starting size", free ? new[] { (0.05f, "Mite"), (0.1f, "Hatchling"), (0.4f, "Small"), (1.1f, "Person"), (5, "Huge"), (20, "Titan"), (60, "Colossus") } : duel ? new (float, string)[] { (0.1f, ""), (1.1f, ""), (2.18f, ""), (5, ""), (20, "") } : new (float, string)[] { (0.1f, ""), (1.1f, ""), (2.18f, ""), (5, "") }, m => m.Rules.StartR, (m, v) => m.Rules.StartR = v); size.Sized = true; size.Quick = free || feast;
            A("You", "growth", "Your growth", Steps(0.25f, 4, 0.25f), m => m.Rules.Growth, (m, v) => m.Rules.Growth = v); A("You", "claws", "Your powers", Claws, m => m.Rules.Powers, (m, v) => m.Rules.Powers = (int)v).Hint = "Dash, tail sweep and heat ray at the start";
        }
        // ---- the others
        if (free || duel)
        {
            var t = A("Rivals", "truce", "Fighting starts", new[] { (0, "At once"), (30, "After 0:30"), (60, "After 1:00"), (120, "After 2:00"), (240, "After 4:00"), (Never, "Never") }, m => m.Rules.Truce, (m, v) => { m.Rules.Truce = v; if (free && v <= 0) m.Rules.Apart = 90; }); if (free) t.Hint = "At once: your rivals begin close to you";
            if (free) Flag("Rivals", "turns", "Rivals arrive", s => s.InTurn, (s, v) => s.InTurn = v, false).Of = new (float, string)[] { (0, "Together"), (1, "One after the other") };
            Flag("Rivals", "catchup", "Rivals keep pace", s => s.Catchup, (s, v) => s.Catchup = v, free).Hint = "On: they ease off when far ahead of you and hurry when far behind";
        }
        for (int k = 0; k < (free ? 3 : foot ? 4 : duel ? 1 : 0); k++)
        {
            int i = k; string g = duel ? "Your rival" : foot ? $"Monster {i + 1}" : $"Rival {i + 1}"; Option R(string id, string label, (float, string)[] of, Func<RivalSetup, float> get, Action<RivalSetup, float> set) { var o = A(g, $"r{i}.{id}", label, of, m => i < m.Rules.Rivals.Count ? get(m.Rules.Rivals[i]) : float.NaN, (m, v) => { if (i < m.Rules.Rivals.Count) set(m.Rules.Rivals[i], v); }); o.Rival = i; o.Online = free; return o; }
            var kind = R("kind", duel ? "Rival" : "Monster", new (float, string)[] { (Anyone, "Random"), ((float)Species.Deepmaw, "Deepmaw"), ((float)Species.Gormaul, "Gormaul"), ((float)Species.Skritch, "Skritch"), ((float)Species.Ferrox, "Ferrox") }, r => (float)r.Species, (r, v) => { if (v >= 0) r.Species = (Species)(int)v; }); if (duel) Q(kind); if (foot) continue;
            if (free) R("level", "Difficulty", Levels, r => (float)r.Level, (r, v) => r.Level = (Level)(int)v); R("size", "Size at the start", new[] { (0.5f, "Half of yours"), (1, "Like yours"), (2, "Twice yours"), (4, "4 times yours") }, r => r.Size, (r, v) => r.Size = v); R("growth", "Growth", Steps(0.25f, 4, 0.25f), r => r.Growth, (r, v) => r.Growth = v); R("speed", "Speed", Steps(0.5f, 1.5f, 0.05f), r => r.Speed, (r, v) => r.Speed = v); R("claws", "Powers", Claws, r => r.Powers, (r, v) => r.Powers = (int)v);
        }
        if (foot) { A("Monsters", "msize", "Size at the start", new[] { (0.4f, "Small"), (1.2f, "Your size"), (3, "Big"), (8, "Huge") }, m => m.Rules.StartR, (m, v) => m.Rules.StartR = v); A("Monsters", "mgrowth", "Growth", new (float, string)[] { (1, "Normal"), (2, "Fast"), (4, "Frenzy") }, m => m.Rules.MonsterGrowth, (m, v) => m.Rules.MonsterGrowth = v); }
        // ---- the match and the world
        if (!foot) A("The match", "length", "Time limit", feast ? Clock(5, 10, 20, 27, 40, 60, 90, 0) : Clock(5, 8, 12, 15, 20, 30, 40, 45, 60, 0), m => m.Rules.Length, (m, v) => m.Rules.Length = v).Quick = feast;
        Q(A("The world", "hour", "Time of day", new[] { (8, "Morning"), (13, "Day"), (17.5f, "Sunset"), (23, "Night") }, m => m.Hour, (m, v) => m.Hour = v, false)); A("The world", "weather", "Weather", new (float, string)[] { ((float)Weather.Clear, "Clear"), ((float)Weather.Rain, "Rain"), ((float)Weather.Storm, "Storm"), ((float)Weather.Mist, "Mist"), ((float)Weather.Snow, "Snow"), ((float)Weather.Changing, "Changing") }, m => (float)m.Weather, (m, v) => m.Weather = (Weather)(int)v, false); if (foot) return l.ToArray();
        var far = Flag("The world", "far", "World", s => s.Far, (s, v) => s.Far = v, free); far.Of = new (float, string)[] { (0, "The first island"), (1, "On to the stars") }; far.Room = true;
        A("The world", "reach", "World", new (float, string)[] { (0, "The first island"), (1, "All of the Earth"), (2, "On to the stars") }, m => !m.Rules.Far ? 0 : m.Rules.Earth ? 1 : 2, (m, v) => { m.Rules.Far = v > 0; m.Rules.Earth = v == 1; }, false).Hint = "Where the way ends";
        A("The world", "land", "Island size", new[] { (0.75f, "Small"), (1, "Medium"), (1.2f, "Large") }, m => m.Rules.Land, (m, v) => m.Rules.Land = v); A("The world", "dense", "People and cars", new[] { (0.7f, "Few"), (1, "Normal"), (1.25f, "Many") }, m => m.Rules.Density, (m, v) => m.Rules.Density = v); if (free) A("The world", "stage", "Begins in", new (float, string)[] { (0, "The city"), (1, "Isles"), (2, "Archipelago"), (3, "Continents"), (4, "Solar system"), (5, "Cosmos") }, m => m.Rules.StartStage, (m, v) => { if (v > 0) m.Rules.BeginIn((int)v); }, false).Hint = "A later world brings its own starting size";
        Flag("The world", "forces", "Army and sea hunters", s => s.Army, (s, v) => s.Army = s.Hunters = v).Room = true; Flag("The world", "army", "Police and army", s => s.Army, (s, v) => s.Army = v, false); Flag("The world", "sharks", "Hunters in the sea", s => s.Hunters, (s, v) => s.Hunters = v, false); Flag("The match", "events", "Events", s => s.Events, (s, v) => s.Events = v, false).Hint = "Glowing cores, bounties and dares"; return l.ToArray();
    }
    static readonly (float, string)[] Levels = { (0, "Easy"), (1, "Normal"), (2, "Hard"), (3, "Brutal") };
    static void Count(Setup s, int n) { while (s.Rivals.Count > n) s.Rivals.RemoveAt(s.Rivals.Count - 1); while (s.Rivals.Count < n) s.Rivals.Add(new RivalSetup { Level = s.Rivals.Count > 0 ? s.Rivals[0].Level : Level.Normal }); }

    MatchSetup Rules(uint seed) => rules?.Invoke() ?? new MatchSetup { Rules = Mode switch { ModeKind.Duel => Setup.Duel(seed), ModeKind.Feast => Setup.Feast(seed), ModeKind.Survival => Makes ? Setup.Making(seed).Young() : Setup.Survival(seed), _ => Setup.Free(seed) }, Hour = Mode == ModeKind.Free ? 13 : 17.5f };
    Option Of(string id) => Array.Find(Options, o => o.Id == id);
    public bool Chosen(string id) => mine.ContainsKey(id); public int Count_ => mine.Count + (Seed != 0 ? 1 : 0);
    public void Forget() { mine.Clear(); Seed = 0; }
    /// <summary>What is on the page: the own choice, or what the mode has (for a species: Random).</summary>
    public float this[string id]
    {
        get { if (mine.TryGetValue(id, out float v)) return v; if (id.EndsWith(".kind")) return Anyone; var m = Rules(1); foreach (var o in Options) if ((o.Id is "rivals" or "level") && mine.TryGetValue(o.Id, out float q)) o.Set(m, q); return Of(id).Get(m); }
        set => mine[id] = value;
    }
    /// <summary>The rules of a match with all that was chosen.</summary>
    public MatchSetup Make(uint seed) { if (Seed != 0) seed = Seed; var m = Rules(seed); m.Rules.Seed = seed; m.Rules.Hero = Hero; Over(m); return m; }
    /// <summary>Lays the choices over these rules, in the order of the list.</summary>
    public void Over(MatchSetup m)
    {
        foreach (var o in Options) if (mine.TryGetValue(o.Id, out float v)) o.Set(m, v); var s = m.Rules; if (s.StartStage > 0) s.BeginIn(s.StartStage); /* whatever else was chosen: a later world has its own size */
        /* whoever is left to chance is somebody not there yet */ var free = new List<Species>(); foreach (var k in new[] { Species.Deepmaw, Species.Gormaul, Species.Skritch, Species.Ferrox }) { bool taken = Mode != ModeKind.Survival && k == s.Hero; for (int i = 0; i < s.Rivals.Count; i++) taken |= mine.TryGetValue($"r{i}.kind", out float v) && v == (float)k; if (!taken) free.Add(k); }
        for (int i = 0, n = 0; i < s.Rivals.Count; i++) if (!mine.TryGetValue($"r{i}.kind", out float v) || v < 0) s.Rivals[i].Species = free.Count > 0 ? free[(int)((s.Seed + n++) % free.Count)] : s.Hero;
    }

    // ---- kept between two starts of the game, and sent to the guests of a room
    public string Text { get { var l = new List<string> { "hero=" + (int)Hero }; if (Seed != 0) l.Add("seed=" + Seed); foreach (var o in Options) if (!o.Room && mine.TryGetValue(o.Id, out float v)) l.Add(o.Id + "=" + o.At(v)); return string.Join(";", l); } }
    /// <summary>Whatever is not understood (an older or newer game) is left out.</summary>
    public void Read(string text)
    {
        Forget(); foreach (var part in (text ?? "").Split(';')) { int e = part.IndexOf('='); if (e < 1 || !uint.TryParse(part[(e + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out uint v)) continue; string id = part[..e]; if (id == "far") { mine["reach"] = v == 0 ? 0 : 2; continue; } /* as it was called up to version 10 */ if (id == "hero") { if (v < 4) Hero = (Species)v; } else if (id == "seed") Seed = v; else if (Of(id) is { } o && v < o.Of.Length) mine[id] = o.Of[v].Value; }
    }
    /// <summary>One byte for each option of an online room: 0 not chosen, else its place in the list and one.</summary>
    public byte[] Bytes() { var b = new List<byte>(); foreach (var o in Options) if (o.Online) b.Add((byte)(mine.TryGetValue(o.Id, out float v) ? o.At(v) + 1 : 0)); return b.ToArray(); }
    public void Read(ReadOnlySpan<byte> b) { mine.Clear(); int i = 0; foreach (var o in Options) if (o.Online) { if (i >= b.Length) return; int k = b[i++] - 1; if (k >= 0 && k < o.Of.Length) mine[o.Id] = o.Of[k].Value; } }
}
